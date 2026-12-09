namespace Skating.Core
{
    /// <summary>Atleti comuni a due esibizioni vicine nella scaletta, senza effetti sull'ordine.</summary>
    public sealed record ScheduleConflict(Guid FirstChoreographyId, Guid SecondChoreographyId, int InterposedPerformances, IReadOnlyList<Guid> AthleteIds);
}
