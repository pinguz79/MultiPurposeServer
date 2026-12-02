using System.Data;
using System.Reflection;

using FluentAssertions;

using Skating.Core;
using Skating.Desktop.Common;
using Skating.Desktop.Races;
using Skating.Desktop.Rankings;

using Zuby.ADGV;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class AdvancedRaceGridTests
    {
        [Fact]
        public Task LoadFilterAndSort_WhenNumericCounts_UsesNumericOrderAndPreservesSchedule() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = CreateArchive();
            var schedule = archive.Performances.GetSchedule();
            using var form = new RacesForm(archive.Registry, archive.Choreographies, archive.Races);
            var grid = Prepare(form);

            // Act
            grid.LoadFilterAndSort("[Choreographies] >= 2 AND [Level] = 'Open'", "[Choreographies] DESC, [Category] ASC");

            // Assert
            grid.Rows.Cast<DataGridViewRow>().Select(row => row.Cells["countColumn"].Value).Should().Equal(10, 2);
            form.Controls.Find("summaryLabel", true).Single().Text.Should().StartWith("2 visibili / 2 gare");
            archive.Performances.GetSchedule().Should().BeEquivalentTo(schedule);
        });

        [Fact]
        public Task RefreshRows_WhenFiltered_PreservesSelectionAndRaceColor() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = CreateArchive();
            var key = archive.Races.GetRaces().Single(race => race.ChoreographyIds.Count == 10).Key;
            archive.Races.SetColor(key, "Rosa");
            using var form = new RacesForm(archive.Registry, archive.Choreographies, archive.Races);
            var grid = Prepare(form);
            grid.LoadFilterAndSort("[Category] = 'Senior'", "[Category] DESC");
            grid.CurrentCell = grid.Rows[0].Cells[0];

            // Act
            Invoke(form, "RefreshRows");

            // Assert
            grid.Rows.Count.Should().Be(1);
            var selected = (grid.CurrentRow?.DataBoundItem as DataRowView ?? throw new InvalidOperationException()).Row.Field<RaceRow>("Entry");
            selected.Should().NotBeNull();
            selected?.Key.Should().Be(key);
            grid.Rows[0].Cells[0].Style.BackColor.Should().Be(RaceColorAppearance.Resolve("Rosa"));
            grid.FilterString.Should().NotBeEmpty();
            grid.SortString.Should().NotBeEmpty();
        });

        [Fact]
        public Task ResetView_WhenNoMatches_RestoresAllRaces() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = CreateArchive();
            using var form = new RacesForm(archive.Registry, archive.Choreographies, archive.Races);
            var grid = Prepare(form);
            grid.LoadFilterAndSort("[Judges] > 99", "[Category] DESC");
            grid.Rows.Count.Should().Be(0);

            // Act
            grid.CleanFilterAndSort();

            // Assert
            grid.Rows.Count.Should().Be(2);
            grid.FilterString.Should().BeEmpty();
            grid.SortString.Should().BeEmpty();
        });

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task EntriesGridCellDoubleClick_WhenFiltered_OpensSelectedRace(bool competition) => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = CreateArchive();
            using var form = new RacesForm(archive.Registry, archive.Choreographies, archive.Races, mode: competition ? OperatingMode.Competition : OperatingMode.Registry);
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-30000, -30000);
            form.Show();
            Application.DoEvents();
            var grid = form.Controls.OfType<AdvancedDataGridView>().Single();
            grid.LoadFilterAndSort("[Category] = 'Senior'", "[Category] DESC");
            Type? openedType = null;
            string? title = null;
            form.BeginInvoke(() =>
            {
                var dialog = form.OwnedForms.Single();
                openedType = dialog.GetType();
                title = dialog.Text;
                dialog.Close();
            });

            // Act
            Invoke(form, "EntriesGridCellDoubleClick", grid, new DataGridViewCellEventArgs(0, 0));

            // Assert
            openedType.Should().Be(competition ? typeof(RankingForm) : typeof(JuryDialog));
            title.Should().Contain("Senior");
        });

        private static ScoreFormArchive CreateArchive()
        {
            var archive = new ScoreFormArchive(start: false);
            var category = new Category(Guid.NewGuid(), "Senior");
            archive.Registry.AddCategory(category);
            var template = archive.Choreographies.GetChoreographies()[0];
            for (var index = 0; index < 10; index++)
            {
                archive.Choreographies.AddChoreography(new Choreography(Guid.NewGuid(), $"Senior {index}", template.SchoolId, template.DisciplineId, category.Id, template.LevelId,
                    template.Composition, template.DurationSeconds, template.AthleteIds));
            }

            return archive;
        }

        private static AdvancedDataGridView Prepare(Form form)
        {
            var grid = form.Controls.OfType<AdvancedDataGridView>().Single();
            grid.BindingContext = new BindingContext();
            Invoke(form, "RefreshRows");
            return grid;
        }

        private static void Invoke(Form form, string method, params object?[] arguments)
        {
            var handler = form.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException();
            handler.Invoke(form, arguments);
        }
    }
}
