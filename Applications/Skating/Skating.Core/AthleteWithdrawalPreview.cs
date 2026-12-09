namespace Skating.Core
{
    /// <summary>Snapshot delle partecipazioni prima di una rimozione selettiva che conserva l'anagrafica.</summary>
    public sealed record AthleteWithdrawalPreview(Guid AthleteId, string AthleteName, IReadOnlyList<AthleteWithdrawalImpact> Impacts);
}
