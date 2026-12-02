using System.Data;
using System.Reflection;

using FluentAssertions;

using Skating.Desktop.Choreographies;
using Skating.Desktop.Common;

using Zuby.ADGV;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class AdvancedChoreographyGridTests
    {
        [Fact]
        public Task ShowMenuStrip_WhenGridShown_OpensColumnFilterMenu() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(choreographyCount: 8);
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies);
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-30000, -30000);
            form.Show();
            Application.DoEvents();
            var grid = form.Controls.OfType<AdvancedDataGridView>().Single();
            var column = grid.Columns["schoolColumn"] ?? throw new InvalidOperationException();

            // Act
            grid.ShowMenuStrip(column);

            // Assert
            column.HeaderCell.GetType().Namespace.Should().Be("Zuby.ADGV");
            grid.Rows.Count.Should().Be(8);
            var directory = Environment.GetEnvironmentVariable("SKATING_PREVIEW_DIRECTORY");
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
                using var bitmap = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(directory, "coreografie-advanced-grid.png"));
            }
        });

        [Fact]
        public Task LoadFilterAndSort_WhenCombined_ChangesOnlyVisibleRowsAndUpdatesCounter() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(choreographyCount: 4);
            var schedule = archive.Performances.GetSchedule();
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies);
            var grid = Prepare(form);

            // Act
            grid.LoadFilterAndSort("[Name] <> 'Prova 0' AND [Level] = 'Open'", "[School] ASC, [Name] DESC");

            // Assert
            Names(grid).Should().Equal("Prova 3", "Prova 2", "Prova 1");
            form.Controls.Find("summaryLabel", true).Single().Text.Should().StartWith("3 visibili / 4 coreografie");
            archive.Performances.GetSchedule().Should().BeEquivalentTo(schedule);
        });

        [Fact]
        public Task RefreshRows_WhenFilteredAndSorted_KeepsViewAndSelectedIdentity() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(choreographyCount: 4);
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies);
            var grid = Prepare(form);
            grid.LoadFilterAndSort("[Name] <> 'Prova 0'", "[Name] DESC");
            grid.CurrentCell = grid.Rows[1].Cells[0];
            var selected = Id(grid.CurrentRow);

            // Act
            Invoke(form, "RefreshRows");

            // Assert
            Names(grid).Should().Equal("Prova 3", "Prova 2", "Prova 1");
            Id(grid.CurrentRow).Should().Be(selected);
            grid.FilterString.Should().NotBeEmpty();
            grid.SortString.Should().NotBeEmpty();
        });

        [Fact]
        public Task ResetViewButtonClick_WhenNoMatchingRows_RestoresAllRows() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive();
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies);
            var grid = Prepare(form);
            grid.LoadFilterAndSort("[Name] = 'Assente'", "[Name] DESC");
            grid.Rows.Count.Should().Be(0);

            // Act
            Invoke(form, "ResetViewButtonClick", null, EventArgs.Empty);

            // Assert
            Names(grid).Should().Equal("Prova 0", "Prova 1");
            grid.FilterString.Should().BeEmpty();
            grid.SortString.Should().BeEmpty();
        });

        [Fact]
        public Task DeleteButtonClick_WhenFiltered_DeletesVisibleChoreographyOnly() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies, confirmDelete: _ => true);
            var grid = Prepare(form);
            grid.LoadFilterAndSort("[Name] = 'Prova 1'", "[Name] DESC");
            grid.CurrentCell = grid.Rows[0].Cells[0];

            // Act
            Invoke(form, "DeleteButtonClick", null, EventArgs.Empty);

            // Assert
            archive.Choreographies.GetChoreographies().Select(entry => entry.Name).Should().Equal("Prova 0");
            grid.Rows.Count.Should().Be(0);
        });

        [Fact]
        public Task EntriesGridCellDoubleClick_WhenSorted_OpensVisibleChoreographyScores() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive();
            Guid? requested = null;
            using var form = new ChoreographyForm(archive.Registry, archive.Choreographies, OperatingMode.Competition, id => requested = id);
            var grid = Prepare(form);
            grid.SortDESC(grid.Columns["nameColumn"]);
            var expected = archive.Choreographies.GetChoreographies().Single(entry => entry.Name == "Prova 1").Id;

            // Act
            Invoke(form, "EntriesGridCellDoubleClick", grid, new DataGridViewCellEventArgs(0, 0));

            // Assert
            requested.Should().Be(expected);
        });

        private static AdvancedDataGridView Prepare(Form form)
        {
            var grid = form.Controls.OfType<AdvancedDataGridView>().Single();
            grid.BindingContext = new BindingContext();
            Invoke(form, "RefreshRows");
            return grid;
        }

        private static IEnumerable<string?> Names(DataGridView grid) => grid.Rows.Cast<DataGridViewRow>().Select(row => row.Cells[0].Value as string);

        private static Guid Id(DataGridViewRow? row) => (row?.DataBoundItem as DataRowView ?? throw new InvalidOperationException()).Row.Field<Guid>("Id");

        private static void Invoke(Form form, string method, params object?[] arguments)
        {
            var handler = form.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException();
            handler.Invoke(form, arguments);
        }
    }
}
