using FluentAssertions;

using Skating.Core;

namespace Skating.Tests
{
    [Trait("Category", "Unit")]
    public sealed class ProgressCountsTests
    {
        [Theory]
        [InlineData(false, false, PerformanceStatus.Active, 0)]
        [InlineData(true, false, PerformanceStatus.Active, 0)]
        [InlineData(true, true, PerformanceStatus.Active, 1)]
        [InlineData(false, true, PerformanceStatus.Active, 0)]
        [InlineData(false, false, PerformanceStatus.NotPresented, 1)]
        [InlineData(false, false, PerformanceStatus.Disqualified, 1)]
        public void FromRankings_WhenEntryStateChanges_CountsOnlyHandledSheets(bool complete, bool confirmed, PerformanceStatus status, int handled)
        {
            // Arrange
            var entry = new RankingEntry(Guid.NewGuid(), 1, 1, 1, confirmed, status, complete, null, null, false, [], []);
            var ranking = new RaceRanking(new RaceKey(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), false, [entry]);

            // Act
            var counts = ProgressCounts.FromRankings([ranking]);

            // Assert
            counts.HandledEntries.Should().Be(handled);
            counts.PendingEntries.Should().Be(1 - handled);
            counts.SheetsCompleted.Should().Be(handled == 1);
            counts.ClosedRaces.Should().Be(0);
            counts.IsConcluded.Should().BeFalse();
        }

        [Fact]
        public void FromRankings_WhenEmpty_DoesNotDeclareCompletion()
        {
            // Arrange
            RaceRanking[] rankings = [];

            // Act
            var counts = ProgressCounts.FromRankings(rankings);

            // Assert
            counts.Should().Be(new ProgressCounts(0, 0, 0, 0));
            counts.IsConcluded.Should().BeFalse();
            counts.SheetsCompleted.Should().BeFalse();
        }

        [Fact]
        public void FromRankings_WhenOneRaceReopened_KeepsHandledSheetsButRevokesConclusion()
        {
            // Arrange
            var entry = new RankingEntry(Guid.NewGuid(), 1, 1, 1, true, PerformanceStatus.Active, true, 1, 80, false, [], []);
            var closed = new RaceRanking(new RaceKey(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()), true, [entry]);
            var reopened = closed with { IsClosed = false, Key = new RaceKey(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()) };

            // Act
            var counts = ProgressCounts.FromRankings([closed, reopened]);

            // Assert
            counts.Should().Be(new ProgressCounts(2, 2, 2, 1));
            counts.SheetsCompleted.Should().BeTrue();
            counts.IsConcluded.Should().BeFalse();
        }
    }
}
