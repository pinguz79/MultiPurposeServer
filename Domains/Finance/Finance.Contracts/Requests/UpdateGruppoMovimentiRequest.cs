using MultiPurposeServer.Shared.Contracts.Abstractions;

namespace Finance.Contracts.Requests
{
    public sealed record UpdateGruppoMovimentiRequest(IReadOnlyList<UpdateMovimentoCorrelatoItem> Items, bool Confirm = false) : IRequest;
}
