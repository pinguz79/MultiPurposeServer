using MultiPurposeServer.Shared.Contracts.Abstractions;

namespace Finance.Contracts.Requests
{
    public sealed record SaveAccantonamentoRequest(DateOnly SnapshotDate, decimal InitialBalance, decimal InitialExpected,
        int? DayOfMonth, IReadOnlyList<QuotaAccantonamentoRequest> Quotas) : IRequest;
}
