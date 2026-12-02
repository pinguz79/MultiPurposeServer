using FluentAssertions;

using Skating.Core;
using Skating.Desktop.Choreographies;
using Skating.Desktop.Common;
using Skating.Desktop.Rankings;
using Skating.Desktop.Registry;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class QuickSearchTests
    {
        [Fact]
        public Task Athletes_WhenSearchingAndSelectingSchool_FiltersMembershipWithoutChangingData() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            var other = new School(Guid.NewGuid(), "Seconda scuola");
            archive.Registry.AddSchool(other);
            archive.Registry.AddAthlete(new Athlete(Guid.NewGuid(), "Mario", "Verdi"));
            var original = archive.Choreographies.GetChoreographies()[0];
            archive.Choreographies.AddChoreography(new Choreography(Guid.NewGuid(), "Altra", other.Id, original.DisciplineId, original.CategoryId,
                original.LevelId, CompositionKind.Solo, 120, original.AthleteIds));
            using var form = new RegistryForm(archive.Registry, RegistryKind.Athlete, choreographies: archive.Choreographies);
            Show(form);
            var grid = (DataGridView)form.Controls.Find("entriesGrid", true).Single();
            var search = (TextBox)form.Controls.Find("quickSearchTextBox", true).Single();
            var school = (ComboBox)form.Controls.Find("schoolFilterComboBox", true).Single();

            // Act
            search.Text = "ROSS an";
            school.SelectedItem = school.Items.Cast<SearchSchoolChoice>().Single(choice => choice.Id == other.Id);

            // Assert
            grid.Rows.Count.Should().Be(1);
            grid.Rows[0].Cells[0].Value.Should().Be("Anna");
            search.Text = "nessuno";
            grid.Rows.Count.Should().Be(0);
            search.Clear();
            school.SelectedItem = school.Items.Cast<SearchSchoolChoice>().Single(choice => choice.Id == Guid.Empty);
            grid.Rows.Count.Should().Be(1);
            grid.Rows[0].Cells[0].Value.Should().Be("Mario");
            archive.Registry.GetAthletes().Should().HaveCount(2);
            archive.Choreographies.GetChoreographies().Should().HaveCount(3);
        });

        [Fact]
        public Task Schools_WhenSearchingLiteralText_CanResetEmptyResult() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive();
            using var form = new RegistryForm(archive.Registry, RegistryKind.School);
            Show(form);
            var grid = (DataGridView)form.Controls.Find("entriesGrid", true).Single();
            var search = (TextBox)form.Controls.Find("quickSearchTextBox", true).Single();

            // Act
            search.Text = "'[%]";

            // Assert
            grid.Rows.Count.Should().Be(0);
            ((Button)form.Controls.Find("clearSearchButton", true).Single()).PerformClick();
            grid.Rows.Count.Should().Be(1);
            search.Text = "CUO";
            grid.Rows.Count.Should().Be(1);
        });

        [Fact]
        public Task Choreographies_WhenFiltered_KeepsSearchAfterRefreshAndResets() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(choreographyCount: 4);
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies);
            Show(form);
            var grid = (DataGridView)form.Controls.Find("entriesGrid", true).Single();
            var search = (TextBox)form.Controls.Find("quickSearchTextBox", true).Single();
            var school = (ComboBox)form.Controls.Find("schoolFilterComboBox", true).Single();

            // Act
            school.SelectedIndex = 1;
            search.Text = "proVA 2";
            ((Button)form.Controls.Find("refreshButton", true).Single()).PerformClick();

            // Assert
            grid.Rows.Count.Should().Be(1);
            grid.Rows[0].Cells[0].Value.Should().Be("Prova 2");
            school.SelectedIndex.Should().Be(1);
            ((Button)form.Controls.Find("clearSearchButton", true).Single()).PerformClick();
            grid.Rows.Count.Should().Be(4);
            archive.Choreographies.GetChoreographies().Should().HaveCount(4);
        });

        [Fact]
        public Task Ranking_WhenSearching_DoesNotChangeFullRanking() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(choreographyCount: 4);
            var key = archive.Races.GetRaces()[0].Key;
            var before = archive.Races.GetRanking(key);
            using var form = new RankingForm(archive.Races, archive.Registry, archive.Choreographies, key, "Prova");
            Show(form);
            var search = (TextBox)form.Controls.Find("quickSearchTextBox", true).Single();
            var grid = form.Controls.OfType<SplitContainer>().Single().Panel1.Controls.OfType<DataGridView>().Single();

            // Act
            search.Text = "Prova 3";

            // Assert
            grid.Rows.Count.Should().Be(1);
            grid.Rows[0].Cells["Name"].Value.Should().Be("Prova 3");
            archive.Races.GetRanking(key).Should().BeEquivalentTo(before);
            search.Text = "inesistente";
            grid.Rows.Count.Should().Be(0);
            search.Clear();
            grid.Rows.Count.Should().Be(4);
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
                bitmap.Save(Path.Combine(directory, $"ricerca-{form.GetType().Name}-{form.Text.Replace('—', '-')}.png"));
            }
        }
    }
}
