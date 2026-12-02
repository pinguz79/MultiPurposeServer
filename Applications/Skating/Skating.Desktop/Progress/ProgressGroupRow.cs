using Skating.Core;

namespace Skating.Desktop.Progress
{
    internal sealed record ProgressGroupRow(Guid Id, string Name, IReadOnlyList<RaceProgressRow> Races)
    {
        public ProgressCounts Counts => ProgressCounts.FromRankings(Races.Select(race => race.Ranking));
    }
}
