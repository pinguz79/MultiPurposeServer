namespace Finance.Api.Application
{
    public sealed record AccantonamentoConfiguration(DateOnly SnapshotDate, decimal InitialBalance, decimal InitialExpected,
        int? DayOfMonth, IReadOnlyList<QuotaAccantonamento> Quotas);
}
