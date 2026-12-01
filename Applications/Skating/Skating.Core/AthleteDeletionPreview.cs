namespace Skating.Core
{
    /// <summary>Snapshot da approvare prima della cancellazione; eventuali modifiche successive lo invalidano.</summary>
    public sealed record AthleteDeletionPreview(Guid AthleteId, string AthleteName, IReadOnlyList<AthleteDeletionImpact> Impacts);
}
