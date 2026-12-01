namespace Skating.Core
{
    /// <summary>Effetto della rimozione di un atleta su una singola iscrizione.</summary>
    public sealed record AthleteDeletionImpact(Guid ChoreographyId, string Name, string School, string Discipline, string Category, string Level, int Members, CompositionKind Composition,
        string MemberIds)
    {
        public CompositionKind? ResultComposition => Members == 1 ? null : Members == 2 ? CompositionKind.Solo : Members == 3 ? CompositionKind.Duo : CompositionKind.Group;

        public string Effect => Members == 1 ? "Eliminazione assolo" : Members == 2 ? "Duo → assolo" : Members == 3 ? "Gruppo → duo" : $"Gruppo: {Members} → {Members - 1} atleti";
    }
}
