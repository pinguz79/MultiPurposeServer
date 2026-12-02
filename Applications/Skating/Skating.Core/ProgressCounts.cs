namespace Skating.Core
{
    /// <summary>Avanzamento delle schede e delle chiusure, non delle esibizioni fisiche sul palco.</summary>
    public sealed record ProgressCounts(int TotalEntries, int HandledEntries, int TotalRaces, int ClosedRaces)
    {
        public int PendingEntries => TotalEntries - HandledEntries;

        public bool SheetsCompleted => TotalEntries > 0 && PendingEntries == 0;

        public bool IsConcluded => TotalRaces > 0 && ClosedRaces == TotalRaces;

        public static ProgressCounts FromRankings(IEnumerable<RaceRanking> rankings)
        {
            var races = rankings.ToArray();
            var entries = races.SelectMany(race => race.Entries).ToArray();
            return new ProgressCounts(entries.Length,
                entries.Count(entry => entry.Status != PerformanceStatus.Active || entry.IsComplete && entry.IsConfirmed),
                races.Length, races.Count(race => race.IsClosed));
        }
    }
}
