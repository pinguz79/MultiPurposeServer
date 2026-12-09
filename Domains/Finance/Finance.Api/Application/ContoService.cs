using System.Globalization;
using System.Text;

using Finance.Api.Infrastructure.Persistence;
using Finance.DataModel.Models;

namespace Finance.Api.Application
{
    public class ContoService(
        IContoRepository contoRepository,
        IMovimentoRepository movimentoRepository,
        IFormulaEvaluator formulaEvaluator,
        ICycleIndicatorsService cycleIndicatorsService,
        IRevolvingIndicatorsService revolvingIndicatorsService) : IContoService
    {
        public async Task<Conto> CreateConto(string name, string displayName, decimal initialBalance)
        {
            var normalizedName = NormalizeName(name);
            var normalizedDisplayName = NormalizeDisplayName(displayName);
            ValidateAmount(initialBalance, nameof(initialBalance));

            return await contoRepository.NameExists(normalizedName) ? throw new DuplicateNameException(normalizedName)
                : await contoRepository.CreateConto(normalizedName, normalizedDisplayName, initialBalance);
        }

        public Task<Conto?> GetById(Guid id) => contoRepository.GetById(id);

        public async Task<decimal> GetBalance(Conto conto)
        {
            if (conto.Accantonamento is not null)
            {
                return (await GetAccantonamentoStatus(conto)).Balance;
            }
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            IReadOnlyList<Movimento> movements = await movimentoRepository.GetByContoThrough(conto.Id, today);
            decimal balance = conto.InitialBalance;

            foreach (Movimento movimento in movements)
            {
                FormulaEvaluationResult result = await formulaEvaluator.Evaluate(movimento.Formula, movimento.Date);

                if (result.Error is not null)
                {
                    throw new FormulaEvaluationException(movimento, new InvalidOperationException(result.Error));
                }

                balance += result.Value!.Value;
            }

            return balance;
        }

        public async Task<ContoStatus> GetStatus(Conto conto)
        {
            if (conto.Accantonamento is not null)
            {
                return await GetAccantonamentoStatus(conto);
            }
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            IReadOnlyList<Movimento> currentMovements = await movimentoRepository.GetByContoThrough(conto.Id, today);
            var evaluated = new List<(Movimento Movement, decimal Amount)>();
            decimal currentBalance = conto.InitialBalance;
            foreach (Movimento movement in currentMovements)
            {
                FormulaEvaluationResult result = await formulaEvaluator.Evaluate(movement.Formula, movement.Date);
                if (result.Error is not null)
                {
                    throw new FormulaEvaluationException(movement, new InvalidOperationException(result.Error));
                }

                decimal amount = result.Value!.Value;
                currentBalance += amount;
                evaluated.Add((movement, amount));
            }

            CycleIndicators? cycleIndicators = await cycleIndicatorsService.Get(conto, currentBalance, today);
            RevolvingIndicators? revolvingIndicators = await revolvingIndicatorsService.Get(conto, currentBalance, today);
            decimal previousBalance = GetPreviousPeriodBalance(conto, today, cycleIndicators, revolvingIndicators, evaluated);

            if (revolvingIndicators is not null)
            {
                return new ContoStatus(currentBalance, null, null, RevolvingIndicators: revolvingIndicators, PreviousPeriodBalance: previousBalance);
            }

            if (currentBalance < 0)
            {
                return new ContoStatus(currentBalance, null, null, cycleIndicators, PreviousPeriodBalance: previousBalance);
            }

            IReadOnlyList<Movimento> movements = await movimentoRepository.GetByContoAfter(conto.Id, today);
            decimal balance = currentBalance;

            foreach (IGrouping<DateOnly, Movimento> dailyMovements in movements.GroupBy(movement => movement.Date))
            {
                foreach (Movimento movement in dailyMovements)
                {
                    FormulaEvaluationResult result = await formulaEvaluator.Evaluate(movement.Formula, movement.Date);

                    if (result.Error is not null)
                    {
                        throw new FormulaEvaluationException(movement, new InvalidOperationException(result.Error));
                    }

                    balance += result.Value!.Value;
                }

                if (balance < 0)
                {
                    return new ContoStatus(currentBalance, dailyMovements.Key, balance, cycleIndicators, PreviousPeriodBalance: previousBalance);
                }
            }

            return new ContoStatus(currentBalance, null, null, cycleIndicators, PreviousPeriodBalance: previousBalance);
        }

        private async Task<ContoStatus> GetAccantonamentoStatus(Conto conto)
        {
            FondoAccantonamento fondo = conto.Accantonamento!;
            DateOnly today = DateOnly.FromDateTime(DateTime.Today);
            if (today < fondo.SnapshotDate)
            {
                return new ContoStatus(0m, null, null);
            }
            var evaluated = new List<(Movimento Movement, decimal Amount)>();
            foreach (Movimento movement in (await movimentoRepository.GetByContoThrough(conto.Id, today))
                .Where(item => item.IsConfirmed && item.Date > fondo.SnapshotDate))
            {
                FormulaEvaluationResult result = await formulaEvaluator.Evaluate(movement.Formula, movement.Date);
                if (result.Error is not null)
                {
                    throw new FormulaEvaluationException(movement, new InvalidOperationException(result.Error));
                }
                evaluated.Add((movement, result.Value!.Value));
            }
            var configuration = new AccantonamentoConfiguration(fondo.SnapshotDate, fondo.InitialBalance, fondo.InitialExpected,
                fondo.DayOfMonth, [.. fondo.Quote.Select(item => new QuotaAccantonamento(item.ValidFrom, item.Amount))]);
            AccantonamentoIndicators indicators = AccantonamentoCalculator.Calculate(configuration, today, evaluated);
            DateOnly previousEnd = new DateOnly(today.Year, today.Month, 1).AddDays(-1);
            decimal? previous = previousEnd < fondo.SnapshotDate ? null : AccantonamentoCalculator.Calculate(configuration, previousEnd, evaluated).ActualBalance;
            return new ContoStatus(indicators.ActualBalance, null, null, PreviousPeriodBalance: previous, Accantonamento: indicators);
        }

        private static decimal GetPreviousPeriodBalance(Conto conto, DateOnly today, CycleIndicators? cycle, RevolvingIndicators? revolving,
            IReadOnlyList<(Movimento Movement, decimal Amount)> movements)
        {
            ParametroConto? closing = conto.Parametri.OrderBy(parameter => parameter.Index).FirstOrDefault(parameter =>
                string.Equals(parameter.Name, "ChiusuraCiclo", StringComparison.OrdinalIgnoreCase)
                && (parameter.ValidFrom is null || parameter.ValidFrom <= today) && (parameter.ValidTo is null || parameter.ValidTo >= today));
            int day = closing is { Type: TipoParametroConto.Intero, Value: >= 1m and <= 31m } ? decimal.ToInt32(closing.Value) : 31;
            var month = new DateOnly(today.Year, today.Month, 1);
            DateOnly end = ClosingDate(month, day);
            end = today <= end ? ClosingDate(month.AddMonths(-1), day) : end;

            if (cycle is not null && revolving is null)
            {
                end = cycle.From.AddDays(-1);
                DateOnly from = ClosingDate(new DateOnly(end.Year, end.Month, 1).AddMonths(-1), day).AddDays(1);
                return movements.Where(item => item.Movement.Date >= from && item.Movement.Date <= end
                    && !string.Equals(item.Movement.Categoria?.Name, "Tecnico", StringComparison.OrdinalIgnoreCase)).Sum(item => item.Amount);
            }

            return conto.InitialBalance + movements.Where(item => item.Movement.Date <= end).Sum(item => item.Amount);
        }

        private static DateOnly ClosingDate(DateOnly month, int day) => new(month.Year, month.Month, Math.Min(day, DateTime.DaysInMonth(month.Year, month.Month)));

        public async Task<IReadOnlyList<Conto>> GetConti()
        {
            var conti = await contoRepository.GetConti();

            return [.. conti.OrderBy(conto => conto.DisplayName, StringComparer.CurrentCultureIgnoreCase).ThenBy(conto => conto.Name, StringComparer.OrdinalIgnoreCase)];
        }

        public async Task<Conto> UpdateConto(Guid id, string? name, string? displayName, decimal? initialBalance)
        {
            if (name is null && displayName is null && initialBalance is null)
            {
                throw new ArgumentException("At least one field must be provided.");
            }

            name = name is null ? null : NormalizeName(name);
            displayName = displayName is null ? null : NormalizeDisplayName(displayName);

            if (name is not null && await contoRepository.NameExists(name, id))
            {
                throw new DuplicateNameException(name);
            }

            if (initialBalance is not null)
            {
                if ((await contoRepository.GetById(id))?.Accantonamento is not null)
                {
                    throw new ArgumentException("Modificare il saldo iniziale tramite la fotografia del fondo di accantonamento.");
                }
                ValidateAmount(initialBalance.Value, nameof(initialBalance));
            }

            return await contoRepository.UpdateConto(id, name, displayName, initialBalance);
        }

        public static string NormalizeName(string value)
        {
            var tokens = SplitTokens(value);

            return tokens.Count == 0 || !char.IsLetter(tokens[0][0]) ? throw new ArgumentException("Name must start with a letter and contain letters or numbers.", nameof(value))
                : string.Concat(tokens.Select(token => char.ToUpper(token[0], CultureInfo.InvariantCulture) + token[1..].ToLowerInvariant()));
        }

        private static List<string> SplitTokens(string value)
        {
            var tokens = new List<string>();
            var token = new StringBuilder();

            foreach (var character in value.Trim())
            {
                if (char.IsLetterOrDigit(character))
                {
                    if (char.IsUpper(character) && token.Length > 0 && char.IsLower(token[^1]))
                    {
                        tokens.Add(token.ToString());
                        token.Clear();
                    }

                    token.Append(character);
                }
                else if (token.Length > 0)
                {
                    tokens.Add(token.ToString());
                    token.Clear();
                }
            }

            if (token.Length > 0)
            {
                tokens.Add(token.ToString());
            }

            return tokens;
        }

        private static string NormalizeDisplayName(string value)
        {
            var normalized = value.Trim();

            return normalized.Length == 0 ? throw new ArgumentException("DisplayName cannot be empty.", nameof(value)) : normalized;
        }

        private static void ValidateAmount(decimal value, string parameterName)
        {
            if (decimal.Round(value, 2, MidpointRounding.AwayFromZero) != value)
            {
                throw new ArgumentException("Monetary amounts cannot contain more than two decimal places.", parameterName);
            }
        }
    }
}
