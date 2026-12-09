namespace Skating.Core
{
    /// <summary>Avvisi calcolati sulle posizioni operative, indipendenti da numero scheda e blocco.</summary>
    public static class ScheduleConflictCalculator
    {
        /// <summary>Restituisce le coppie attive con atleti comuni entro la soglia inclusiva di esibizioni interposte; non modifica la scaletta.</summary>
        public static IReadOnlyList<ScheduleConflict> Calculate(IEnumerable<Performance> performances, IReadOnlyDictionary<Guid, Choreography> choreographies, int maximumInterposed)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(maximumInterposed);
            var ordered = performances.Where(item => item.Status == PerformanceStatus.Active).OrderBy(item => item.Order).ToArray();
            List<ScheduleConflict> conflicts = [];
            for (var first = 0; first < ordered.Length; first++)
            {
                for (var second = first + 1; second < ordered.Length; second++)
                {
                    var gap = ordered[second].Order - ordered[first].Order - 1;
                    if (gap > maximumInterposed)
                    {
                        break;
                    }
                    Guid[] shared = [.. choreographies[ordered[first].ChoreographyId].AthleteIds.Intersect(choreographies[ordered[second].ChoreographyId].AthleteIds)];
                    if (shared.Length > 0)
                    {
                        conflicts.Add(new ScheduleConflict(ordered[first].ChoreographyId, ordered[second].ChoreographyId, gap, shared));
                    }
                }
            }
            return conflicts;
        }
    }
}
