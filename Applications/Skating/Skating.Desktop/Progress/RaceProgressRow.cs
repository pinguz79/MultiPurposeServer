using Skating.Core;

namespace Skating.Desktop.Progress
{
    internal sealed record RaceProgressRow(RaceRanking Ranking, string Discipline, string Category, string Level)
    {
        public string Name => $"{Discipline} / {Category} / {Level}";

        public ProgressCounts Counts => ProgressCounts.FromRankings([Ranking]);
    }
}
