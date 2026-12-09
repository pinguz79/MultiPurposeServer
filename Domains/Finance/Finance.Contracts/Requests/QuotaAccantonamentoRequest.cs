namespace Finance.Contracts.Requests
{
    public sealed record QuotaAccantonamentoRequest(DateOnly ValidFrom, decimal Amount);
}
