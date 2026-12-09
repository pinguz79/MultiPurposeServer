namespace Skating.Core
{
    /// <summary>Partecipazione selezionabile per il ritiro, oppure protetta con motivazione esplicita.</summary>
    public sealed record AthleteWithdrawalImpact(AthleteDeletionImpact Participation, string? BlockReason)
    {
        public bool CanRemove => BlockReason is null;
    }
}
