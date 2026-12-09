using FluentAssertions;

using Skating.Core;
using Skating.Desktop.Registry;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class AthleteWithdrawalDialogTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task Apply_WhenParticipationSelected_RequiresConsentAndKeepsAthlete(bool consent) => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            var original = archive.Choreographies.GetChoreographies()[0];
            var partner = new Athlete(Guid.NewGuid(), "Bruno", "Bianchi");
            archive.Registry.AddAthlete(partner);
            archive.Choreographies.UpdateChoreography(new Choreography(original.Id, original.Name, original.SchoolId, original.DisciplineId, original.CategoryId,
                original.LevelId, CompositionKind.Duo, original.DurationSeconds, [.. original.AthleteIds, partner.Id]));
            var athleteId = original.AthleteIds[0];
            using var dialog = new AthleteWithdrawalDialog(archive.Registry, athleteId, _ => consent);
            var grid = dialog.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<DataGridView>().Single();
            var row = grid.Rows.Cast<DataGridViewRow>().Single(item => ((AthleteWithdrawalImpact)item.Tag!).Participation.ChoreographyId == original.Id);
            row.Cells[0].Value = true;

            // Act
            dialog.Apply();

            // Assert
            archive.Registry.GetAthletes().Should().HaveCount(2);
            archive.Choreographies.GetChoreographies().Single(item => item.Id == original.Id).AthleteIds.Contains(athleteId).Should().Be(!consent);
            archive.Choreographies.GetChoreographies().Single(item => item.Id != original.Id).AthleteIds.Should().Contain(athleteId);
            dialog.DialogResult.Should().Be(consent ? DialogResult.OK : DialogResult.None);
        });

        [Fact]
        public Task AthleteWithdrawalDialog_WhenOpened_HasNoSelectionAndExplainsProtectedSolos() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive();

            // Act
            using var dialog = new AthleteWithdrawalDialog(archive.Registry, archive.Registry.GetAthletes()[0].Id);

            // Assert
            dialog.SelectedIds.Should().BeEmpty();
            var grid = dialog.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<DataGridView>().Single();
            grid.Rows.Cast<DataGridViewRow>().Should().OnlyContain(row => row.Cells[0].ReadOnly && (row.Cells[4].Value as string ?? string.Empty).Contains("Non presentata", StringComparison.Ordinal));
            var directory = Environment.GetEnvironmentVariable("SKATING_PREVIEW_DIRECTORY");
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
                dialog.ShowInTaskbar = false;
                dialog.Opacity = 0;
                dialog.StartPosition = FormStartPosition.Manual;
                dialog.Location = new Point(-30000, -30000);
                dialog.Show();
                Application.DoEvents();
                using var bitmap = new Bitmap(dialog.Width, dialog.Height);
                dialog.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(directory, "ritiro-atleta.png"));
            }
        });
    }
}
