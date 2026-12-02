using FluentAssertions;

using Skating.Core;
using Skating.Desktop.Progress;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class ManifestationProgressFormTests
    {
        [Fact]
        public Task Grouping_WhenChanged_RegroupsRacesWithoutWritingArchive() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            var level = new Level(Guid.NewGuid(), "Pro", true);
            archive.Registry.AddLevel(level);
            var entry = archive.Choreographies.GetChoreographies()[0];
            archive.Choreographies.AddChoreography(new Choreography(Guid.NewGuid(), "Altra", entry.SchoolId, entry.DisciplineId, entry.CategoryId,
                level.Id, CompositionKind.Solo, 120, entry.AthleteIds));
            var schedule = archive.Performances.GetSchedule();
            using var form = new ManifestationProgressForm(archive.Races, archive.Registry, _ => { });
            Show(form);
            var grouping = (ComboBox)form.Controls.Find("groupingComboBox", true).Single();
            var groups = (DataGridView)form.Controls.Find("groupsGrid", true).Single();

            // Act
            grouping.SelectedIndex = 2;

            // Assert
            groups.Rows.Count.Should().Be(2);
            groups.Rows.Cast<DataGridViewRow>().Select(row => row.Cells["Voce"].Value).Should().Equal("Open", "Pro");
            archive.Performances.GetSchedule().Should().BeEquivalentTo(schedule);
        });

        [Fact]
        public Task OpenRanking_WhenRaceClosed_RefreshesProgressAfterNavigation() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive();
            foreach (var entry in archive.Choreographies.GetChoreographies())
            {
                archive.Races.SetStatus(entry.Id, PerformanceStatus.NotPresented);
            }
            RaceKey? opened = null;
            var expected = archive.Races.GetRaces()[0].Key;
            using var form = new ManifestationProgressForm(archive.Races, archive.Registry, key => { opened = key; archive.Races.Close(key); });
            Show(form);
            var groups = (DataGridView)form.Controls.Find("groupsGrid", true).Single();
            groups.Rows[0].Cells["Stato"].Value.Should().Be("Schede completate — gare da chiudere");

            // Act
            ((Button)form.Controls.Find("openRankingButton", true).Single()).PerformClick();

            // Assert
            opened.Should().Be(expected);
            groups.Rows[0].Cells["Stato"].Value.Should().Be("Concluso");
            groups.Rows[0].Cells["Schede gestite / totale"].Value.Should().Be("2 / 2");
        });

        [Fact]
        public Task Form_WhenNoRaces_ShowsEmptyStateAndDisablesNavigation() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            foreach (var entry in archive.Choreographies.GetChoreographies())
            {
                archive.Choreographies.DeleteChoreography(entry.Id);
            }

            // Act
            using var form = new ManifestationProgressForm(archive.Races, archive.Registry, _ => throw new InvalidOperationException());

            // Assert
            form.Controls.Find("summaryLabel", true).Single().Text.Should().Contain("Nessuna gara");
            ((DataGridView)form.Controls.Find("groupsGrid", true).Single()).Rows.Count.Should().Be(0);
            form.Controls.Find("openRankingButton", true).Single().Enabled.Should().BeFalse();
        });

        private static void Show(Form form)
        {
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-30000, -30000);
            form.Show();
            Application.DoEvents();
            var directory = Environment.GetEnvironmentVariable("SKATING_PREVIEW_DIRECTORY");
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
                using var bitmap = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(directory, "avanzamento.png"));
            }
        }
    }
}
