namespace Finance.Desktop.Models
{
    public sealed record GruppoMovimenti(Guid Id, IReadOnlyList<MovimentoEdit> Items);
}
