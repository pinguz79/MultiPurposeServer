using FluentAssertions;

using Skating.Core;
using Skating.Persistence;

namespace Skating.Tests.Integration
{
    [Trait("Category", "Integration")]
    public sealed class AthleteWithdrawalTests
    {
        [Theory]
        [InlineData(2)]
        [InlineData(3)]
        public void RemoveAthleteFromChoreographies_WhenStartedAndSheetPrepared_ChangesOnlySelectionAndKeepsBackup(int count)
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            var entry = new Choreography(Guid.NewGuid(), "Prima", archive.SchoolId, archive.DisciplineId, archive.CategoryId, archive.LevelId,
                count == 2 ? CompositionKind.Duo : CompositionKind.Group, 120, archive.Athletes.Take(count));
            var other = archive.Entry("Altra");
            archive.Store.AddChoreography(entry);
            archive.Store.AddChoreography(other);
            var performances = Start(archive);
            performances.OpenPage(1);
            var schedule = performances.GetSchedule();
            var preview = archive.Registry.PreviewAthleteWithdrawal(archive.Athletes[0]);

            // Act
            var backup = archive.Registry.RemoveAthleteFromChoreographies(preview, [entry.Id]);

            // Assert
            archive.Registry.GetAthletes().Should().HaveCount(3);
            var entries = archive.Store.GetChoreographies();
            entries.Single(item => item.Id == entry.Id).Composition.Should().Be(count == 2 ? CompositionKind.Solo : CompositionKind.Duo);
            entries.Single(item => item.Id == entry.Id).AthleteIds.Should().NotContain(archive.Athletes[0]);
            entries.Single(item => item.Id == other.Id).AthleteIds.Should().BeEquivalentTo(other.AthleteIds);
            performances.GetSchedule().Should().BeEquivalentTo(schedule);
            new SqliteChoreographyStore(backup).GetChoreographies().Single(item => item.Id == entry.Id).AthleteIds.Should().BeEquivalentTo(entry.AthleteIds);
        }

        [Fact]
        public void RemoveAthleteFromChoreographies_WhenZeroVoteAddedAfterPreview_RejectsWholeSelection()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            var first = archive.Entry("Prima");
            var second = archive.Entry("Seconda");
            archive.Store.AddChoreography(first);
            archive.Store.AddChoreography(second);
            var performances = Start(archive);
            performances.OpenPage(1);
            var preview = archive.Registry.PreviewAthleteWithdrawal(archive.Athletes[0]);
            performances.SaveScore(second.Id, archive.Registry.GetJudges()[0].Id, archive.Registry.GetCriteria()[0].Id, 0);

            // Act
            var action = () => archive.Registry.RemoveAthleteFromChoreographies(preview, [first.Id, second.Id]);

            // Assert
            action.Should().Throw<InvalidOperationException>();
            archive.Store.GetChoreographies().Should().OnlyContain(item => item.AthleteIds.Contains(archive.Athletes[0]));
            archive.Registry.PreviewAthleteWithdrawal(archive.Athletes[0]).Impacts.Single(item => item.Participation.ChoreographyId == second.Id).CanRemove.Should().BeFalse();
        }

        [Fact]
        public void PreviewAthleteWithdrawal_WhenSolo_IsProtectedWithExplanation()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            archive.Store.AddChoreography(new Choreography(Guid.NewGuid(), "Solo", archive.SchoolId, archive.DisciplineId, archive.CategoryId, archive.LevelId, CompositionKind.Solo, 120, [archive.Athletes[0]]));

            // Act
            var preview = archive.Registry.PreviewAthleteWithdrawal(archive.Athletes[0]);

            // Assert
            preview.Impacts.Should().ContainSingle().Which.BlockReason.Should().Contain("Non presentata");
        }

        [Fact]
        public void RemoveAthleteFromChoreographies_WhenResultDuplicatesExistingEntry_RollsBack()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            var duo = archive.Entry("Identico");
            archive.Store.AddChoreography(duo);
            archive.Store.AddChoreography(new Choreography(Guid.NewGuid(), "Identico", archive.SchoolId, archive.DisciplineId, archive.CategoryId, archive.LevelId,
                CompositionKind.Solo, 120, [archive.Athletes[1]]));
            var preview = archive.Registry.PreviewAthleteWithdrawal(archive.Athletes[0]);

            // Act
            var action = () => archive.Registry.RemoveAthleteFromChoreographies(preview, [duo.Id]);

            // Assert
            action.Should().Throw<InvalidOperationException>().WithMessage("*duplicata*");
            archive.Store.GetChoreographies().Single(item => item.Id == duo.Id).AthleteIds.Should().BeEquivalentTo(duo.AthleteIds);
            archive.Registry.GetAthletes().Should().HaveCount(3);
        }

        private static SqlitePerformanceStore Start(ChoreographyArchive archive)
        {
            for (var index = 0; index < 3; index++)
            {
                archive.Registry.AddJudge(new Judge(Guid.NewGuid(), $"Giudice {index}", false));
            }
            var store = new SqlitePerformanceStore(archive.DatabasePath);
            store.Prepare(5);
            store.ConfirmBlocks();
            store.Start();
            return store;
        }
    }
}
