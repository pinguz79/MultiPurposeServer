using FluentAssertions;

using Microsoft.Data.Sqlite;

using Skating.Core;
using Skating.Persistence;

namespace Skating.Tests.Integration
{
    [Trait("Category", "Integration")]
    public sealed class AthleteDeletionTests
    {
        [Fact]
        public void DeleteAthleteWithChoreographies_WhenResultDuplicatesExistingEntry_RollsBack()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            archive.Store.AddChoreography(archive.Entry("Identico"));
            archive.Store.AddChoreography(new Choreography(Guid.NewGuid(), "Identico", archive.SchoolId, archive.DisciplineId, archive.CategoryId, archive.LevelId,
                CompositionKind.Solo, 120, [archive.Athletes[1]]));
            var preview = archive.Registry.PreviewAthleteDeletion(archive.Athletes[0]);

            // Act
            var action = () => archive.Registry.DeleteAthleteWithChoreographies(preview);

            // Assert
            action.Should().Throw<InvalidOperationException>().WithMessage("*duplicata*");
            archive.Registry.GetAthletes().Should().HaveCount(3);
            archive.Store.GetChoreographies().Should().Contain(entry => entry.Composition == CompositionKind.Duo && entry.AthleteIds.Contains(archive.Athletes[0]));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void DeleteAthleteWithChoreographies_WhenApproved_TransformsCompositionAndKeepsRestorableBackup(int count)
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            var extra = new Athlete(Guid.NewGuid(), "Quarto", "Atleta");
            archive.Registry.AddAthlete(extra);
            var members = archive.Athletes.Append(extra.Id).Take(count).ToArray();
            var entry = new Choreography(Guid.NewGuid(), "Prova", archive.SchoolId, archive.DisciplineId, archive.CategoryId, archive.LevelId,
                count == 1 ? CompositionKind.Solo : count == 2 ? CompositionKind.Duo : CompositionKind.Group, 120, members);
            archive.Store.AddChoreography(entry);
            var performances = new SqlitePerformanceStore(archive.DatabasePath);
            performances.Prepare(5);
            performances.ConfirmBlocks();
            var preview = archive.Registry.PreviewAthleteDeletion(members[0]);

            // Act
            var backup = archive.Registry.DeleteAthleteWithChoreographies(preview);

            // Assert
            archive.Registry.GetAthletes().Should().HaveCount(3).And.NotContain(athlete => athlete.Id == members[0]);
            var remaining = archive.Store.GetChoreographies();
            if (count == 1)
            {
                remaining.Should().BeEmpty();
                new SqliteRaceStore(archive.DatabasePath).GetRaces().Should().BeEmpty();
            }
            else
            {
                var updated = remaining.Should().ContainSingle().Subject;
                updated.Composition.Should().Be(count == 2 ? CompositionKind.Solo : count == 3 ? CompositionKind.Duo : CompositionKind.Group);
                updated.AthleteIds.Should().BeEquivalentTo(members.Skip(1));
                updated.DisciplineId.Should().Be(entry.DisciplineId);
                updated.CategoryId.Should().Be(entry.CategoryId);
                updated.LevelId.Should().Be(entry.LevelId);
            }

            performances.GetSchedule().ConfirmedBlocks.Should().BeEmpty();
            File.Exists(backup).Should().BeTrue();
            new SqliteRegistryStore(backup).GetAthletes().Should().HaveCount(4);
            new SqliteChoreographyStore(backup).GetChoreographies().Should().ContainSingle().Which.AthleteIds.Should().BeEquivalentTo(members);
        }

        [Fact]
        public void DeleteAthleteWithChoreographies_WhenPreviewStale_RejectsWithoutDeletingAnything()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            var preview = archive.Registry.PreviewAthleteDeletion(archive.Athletes[0]);
            archive.Store.AddChoreography(archive.Entry());

            // Act
            var action = () => archive.Registry.DeleteAthleteWithChoreographies(preview);

            // Assert
            action.Should().Throw<InvalidOperationException>();
            archive.Registry.GetAthletes().Should().HaveCount(3);
            archive.Store.GetChoreographies().Should().ContainSingle();
            Directory.GetFiles(Path.GetDirectoryName(archive.DatabasePath) ?? throw new InvalidOperationException(), "*.bak").Should().BeEmpty();
        }

        [Fact]
        public void DeleteAthleteWithChoreographies_WhenStartedAfterPreview_RejectsWithoutChangingSchedule()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            archive.Store.AddChoreography(archive.Entry());
            for (var index = 0; index < 3; index++)
            {
                archive.Registry.AddJudge(new Judge(Guid.NewGuid(), $"Giudice {index}", false));
            }

            var preview = archive.Registry.PreviewAthleteDeletion(archive.Athletes[0]);
            var performances = new SqlitePerformanceStore(archive.DatabasePath);
            performances.Prepare(5);
            performances.ConfirmBlocks();
            performances.Start();
            var schedule = performances.GetSchedule();

            // Act
            var action = () => archive.Registry.DeleteAthleteWithChoreographies(preview);

            // Assert
            action.Should().Throw<InvalidOperationException>();
            archive.Registry.GetAthletes().Should().HaveCount(3);
            performances.GetSchedule().Should().BeEquivalentTo(schedule);
        }

        [Fact]
        public void DeleteAthleteWithChoreographies_WhenDatabaseRejectsFinalDelete_RollsBackAllChoreographies()
        {
            // Arrange
            using var archive = new ChoreographyArchive();
            archive.Store.AddChoreography(archive.Entry("Uno"));
            archive.Store.AddChoreography(archive.Entry("Due"));
            var preview = archive.Registry.PreviewAthleteDeletion(archive.Athletes[0]);
            using var connection = new SqliteConnection($"Data Source={archive.DatabasePath};Pooling=False");
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "CREATE TRIGGER RejectAthleteDelete BEFORE DELETE ON Athlete BEGIN SELECT RAISE(ABORT, 'Test rollback'); END;";
            command.ExecuteNonQuery();

            // Act
            var action = () => archive.Registry.DeleteAthleteWithChoreographies(preview);

            // Assert
            action.Should().Throw<SqliteException>();
            archive.Registry.GetAthletes().Should().HaveCount(3);
            archive.Store.GetChoreographies().Should().HaveCount(2).And.OnlyContain(entry => entry.Composition == CompositionKind.Duo && entry.AthleteIds.Contains(archive.Athletes[0]));
        }
    }
}
