using FluentAssertions;

using Skating.Core;

namespace Skating.Tests
{
    public sealed class ScheduleConflictCalculatorTests
    {
        [Theory]
        [InlineData(0, 2, true)]
        [InlineData(2, 2, true)]
        [InlineData(3, 2, false)]
        [InlineData(3, 3, true)]
        [InlineData(4, 3, false)]
        public void Calculate_WhenAthleteRepeats_UsesInterposedPositionsNotSheetNumbers(int interposed, int threshold, bool expected)
        {
            // Arrange
            var athlete = Guid.NewGuid();
            var catalog = Guid.NewGuid();
            var first = new Choreography(Guid.NewGuid(), "Prima", catalog, catalog, catalog, catalog, CompositionKind.Solo, 100, [athlete]);
            var second = new Choreography(Guid.NewGuid(), "Seconda", Guid.NewGuid(), catalog, catalog, catalog, CompositionKind.Solo, 100, [athlete]);
            Performance[] performances = [new(second.Id, 1, 1, interposed + 2, false), new(first.Id, 99, 7, 1, false)];

            // Act
            var result = ScheduleConflictCalculator.Calculate(performances, new Dictionary<Guid, Choreography> { [first.Id] = first, [second.Id] = second }, threshold);

            // Assert
            result.Count.Should().Be(expected ? 1 : 0);
            if (expected)
            {
                result[0].InterposedPerformances.Should().Be(interposed);
                result[0].AthleteIds.Should().Equal(athlete);
            }
        }

        [Fact]
        public void Calculate_WhenAthletesHaveDistinctIdentities_DoesNotWarn()
        {
            // Arrange
            var catalog = Guid.NewGuid();
            var first = new Choreography(Guid.NewGuid(), "Prima", catalog, catalog, catalog, catalog, CompositionKind.Solo, 100, [Guid.NewGuid()]);
            var second = new Choreography(Guid.NewGuid(), "Seconda", catalog, catalog, catalog, catalog, CompositionKind.Solo, 100, [Guid.NewGuid()]);

            // Act
            var result = ScheduleConflictCalculator.Calculate([new(first.Id, 1, 1, 1, false), new(second.Id, 2, 1, 2, false)],
                new Dictionary<Guid, Choreography> { [first.Id] = first, [second.Id] = second }, 3);

            // Assert
            result.Should().BeEmpty();
        }
    }
}
