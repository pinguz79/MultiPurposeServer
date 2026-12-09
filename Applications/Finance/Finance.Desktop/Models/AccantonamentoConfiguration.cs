namespace Finance.Desktop.Models
{
    public sealed record AccantonamentoConfiguration(DateOnly SnapshotDate, decimal InitialBalance, decimal InitialExpected,
        int? DayOfMonth, IReadOnlyList<QuotaAccantonamento> Quotas);
}
