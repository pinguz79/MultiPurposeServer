using Finance.Api.Infrastructure.Persistence;
using Finance.DataModel.Models;

namespace Finance.Api.Application
{
    public class AccantonamentoService(
        IAccantonamentoRepository repository,
        IContoRepository conti,
        IMovimentoRepository movimenti,
        IFormulaEvaluator evaluator) : IAccantonamentoService
    {
        public async Task<FondoAccantonamento> Get(Guid contoId) => await repository.Get(contoId) ?? throw new KeyNotFoundException("Fondo di accantonamento non trovato.");

        public async Task<FondoAccantonamento> Save(Guid contoId, AccantonamentoConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(configuration.Quotas);
            ValidateMoney(configuration.InitialBalance);
            ValidateMoney(configuration.InitialExpected);
            if (configuration.InitialExpected < 0 || configuration.Quotas.Count == 0
                || configuration.Quotas.Any(item => item is null || item.Amount < 0)
                || !configuration.Quotas.Any(item => item.ValidFrom <= configuration.SnapshotDate))
            {
                throw new ArgumentException("Specificare un previsto non negativo e quote non negative con una decorrenza non successiva alla fotografia.");
            }
            foreach (QuotaAccantonamento quota in configuration.Quotas)
            {
                ValidateMoney(quota.Amount);
            }
            AccantonamentoCalculator.Calculate(configuration, configuration.SnapshotDate, []);
            Conto conto = await conti.GetById(contoId) ?? throw new KeyNotFoundException("Conto non trovato.");
            if (conto.Parametri.Any(item => string.Equals(item.Name, "ChiusuraCiclo", StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException("Un conto con ciclo di fatturazione non può essere configurato come fondo di accantonamento.");
            }
            var candidate = new FondoAccantonamento
            {
                Id = Guid.NewGuid(), ContoId = contoId, SnapshotDate = configuration.SnapshotDate,
                InitialBalance = configuration.InitialBalance, InitialExpected = configuration.InitialExpected, DayOfMonth = configuration.DayOfMonth,
                Quote = [.. configuration.Quotas.Select(item => new QuotaFondo { Id = Guid.NewGuid(), ValidFrom = item.ValidFrom, Amount = item.Amount })],
            };
            return await repository.Save(candidate);
        }

        public async Task<AccantonamentoIndicators> GetIndicators(Guid contoId, DateOnly date)
        {
            FondoAccantonamento fondo = await Get(contoId);
            var configuration = new AccantonamentoConfiguration(fondo.SnapshotDate, fondo.InitialBalance, fondo.InitialExpected,
                fondo.DayOfMonth, [.. fondo.Quote.Select(item => new QuotaAccantonamento(item.ValidFrom, item.Amount))]);
            if (date < fondo.SnapshotDate)
            {
                throw new ArgumentOutOfRangeException(nameof(date), "La data precede la fotografia iniziale.");
            }
            var evaluated = new List<(Movimento Movement, decimal Amount)>();
            foreach (Movimento movement in (await movimenti.GetByContoThrough(contoId, date)).Where(item => item.IsConfirmed && item.Date > fondo.SnapshotDate))
            {
                FormulaEvaluationResult result = await evaluator.Evaluate(movement.Formula, movement.Date);
                if (result.Error is not null)
                {
                    throw new FormulaEvaluationException(movement, new InvalidOperationException(result.Error));
                }
                evaluated.Add((movement, result.Value!.Value));
            }
            return AccantonamentoCalculator.Calculate(configuration, date, evaluated);
        }

        private static void ValidateMoney(decimal value)
        {
            if (decimal.Round(value, 2) != value || value > long.MaxValue / 100m || value < long.MinValue / 100m)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "L'importo deve avere al massimo due decimali ed essere rappresentabile in centesimi.");
            }
        }
    }
}
