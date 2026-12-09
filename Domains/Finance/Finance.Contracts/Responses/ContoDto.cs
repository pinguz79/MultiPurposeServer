using Finance.DataModel.Models;

namespace Finance.Contracts.Responses
{
    public class ContoDto(
        Conto conto,
        decimal balance,
        DateOnly? firstNegativeBalanceDate = null,
        decimal? firstNegativeBalance = null,
        CycleIndicatorsDto? cycleIndicators = null,
        RevolvingIndicatorsDto? revolvingIndicators = null,
        decimal? previousPeriodBalance = null,
        AccantonamentoIndicatorsDto? accantonamento = null)
    {
        public Guid Id { get; set; } = conto.Id;
        public bool IsAccantonamento { get; set; } = conto.Accantonamento is not null;
        public DateOnly? SnapshotDate { get; set; } = conto.Accantonamento?.SnapshotDate;
        public AccantonamentoIndicatorsDto? Accantonamento { get; set; } = accantonamento;
        public string Name { get; set; } = conto.Name;
        public string DisplayName { get; set; } = conto.DisplayName;
        public bool HasBillingCycle { get; set; } = conto.Parametri.OrderBy(parametro => parametro.Index).FirstOrDefault(parametro =>
            string.Equals(parametro.Name, "ChiusuraCiclo", StringComparison.OrdinalIgnoreCase)
            && (parametro.ValidFrom is null || parametro.ValidFrom <= DateOnly.FromDateTime(DateTime.Today))
            && (parametro.ValidTo is null || parametro.ValidTo >= DateOnly.FromDateTime(DateTime.Today))) is { Type: TipoParametroConto.Intero, Value: >= 1m and <= 31m };
        public bool AbilitaPedaggi { get; set; } = conto.Parametri.OrderBy(parametro => parametro.Index).FirstOrDefault(parametro =>
            string.Equals(parametro.Name, "AbilitaPedaggi", StringComparison.OrdinalIgnoreCase)
            && (parametro.ValidFrom is null || parametro.ValidFrom <= DateOnly.FromDateTime(DateTime.Today))
            && (parametro.ValidTo is null || parametro.ValidTo >= DateOnly.FromDateTime(DateTime.Today))) is { Type: TipoParametroConto.Booleano, Value: 1m };
        public decimal Balance { get; set; } = balance;
        public decimal? PreviousPeriodBalance { get; set; } = previousPeriodBalance;
        public DateOnly? FirstNegativeBalanceDate { get; set; } = firstNegativeBalanceDate;
        public decimal? FirstNegativeBalance { get; set; } = firstNegativeBalance;
        public CycleIndicatorsDto? CycleIndicators { get; set; } = cycleIndicators;
        public RevolvingIndicatorsDto? RevolvingIndicators { get; set; } = revolvingIndicators;
    }
}
