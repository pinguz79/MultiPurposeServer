using System.Reflection;

using FluentAssertions;

using Skating.Desktop.Scheduling;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class ScheduleFormTests
    {
        [Fact]
        public Task ScheduleForm_WhenAthleteRepeats_ShowsWarningsWithoutBlockingStart() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            archive.Performances.ConfirmBlocks();
            var before = archive.Performances.GetSchedule();

            // Act
            using var form = new ScheduleForm(archive.Performances, archive.Registry, archive.Choreographies, archive.Preferences);

            // Assert
            var grid = form.Controls.OfType<DataGridView>().Single();
            grid.Rows[0].Cells["Atleti"].Value.Should().Be("Rossi Anna");
            grid.Rows[0].Cells["Avvisi vicinanza"].Value?.ToString().Should().Contain("0 interposte").And.Contain("Rossi Anna");
            var toolbar = form.Controls.OfType<FlowLayoutPanel>().Single();
            toolbar.Controls.OfType<Button>().Single(button => button.Text == "Avvia manifestazione").Enabled.Should().BeTrue();
            archive.Performances.GetSchedule().Should().BeEquivalentTo(before);
            var directory = Environment.GetEnvironmentVariable("SKATING_PREVIEW_DIRECTORY");
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
                form.ShowInTaskbar = false;
                form.Opacity = 0;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-30000, -30000);
                form.Show();
                Application.DoEvents();
                using var bitmap = new Bitmap(form.Width, form.Height);
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                bitmap.Save(Path.Combine(directory, "scaletta-avvisi.png"));
            }
        });

        [Fact]
        public Task ScheduleForm_WhenOrderChanged_ShowsPositionAndDisablesConfirmation() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            archive.Performances.Move(archive.Performances.GetSchedule().Performances[0].ChoreographyId, 1);

            // Act
            using var form = new ScheduleForm(archive.Performances, archive.Registry, archive.Choreographies, archive.Preferences);

            // Assert
            var buttons = form.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().ToArray();
            buttons.Should().NotContain(button => button.Text == "Assegna blocco");
            buttons.Single(button => button.Text == "Conferma blocchi").Enabled.Should().BeFalse();
            buttons.Single(button => button.Text == "Avvia manifestazione").Enabled.Should().BeFalse();
            var grid = form.Controls.OfType<DataGridView>().Single();
            grid.Rows[0].Cells["Posizione scaletta"].Value.Should().Be(1);
            grid.Rows[0].Cells["Numero scheda"].Value.Should().Be(2);
            grid.Rows[0].Cells["Stato blocco"].Value.Should().Be("Da rigenerare");
        });

        [Fact]
        public Task ScheduleForm_WhenStarted_DisablesRegenerationButKeepsOperationalMoves() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive();

            // Act
            using var form = new ScheduleForm(archive.Performances, archive.Registry, archive.Choreographies, archive.Preferences);

            // Assert
            var toolbar = form.Controls.OfType<FlowLayoutPanel>().Single();
            toolbar.Controls.OfType<NumericUpDown>().Single().Enabled.Should().BeFalse();
            toolbar.Controls.OfType<Button>().Single(button => button.Text == "Prepara blocchi").Enabled.Should().BeFalse();
            toolbar.Controls.OfType<Button>().Single(button => button.Text == "↓").Enabled.Should().BeTrue();
        });

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task PrepareBlocks_WhenAlreadyPrepared_RequiresConsentAndUsesSelectedCapacity(bool consent) => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(choreographyCount: 12, start: false);
            var original = archive.Performances.GetSchedule();
            var prompts = 0;
            using var form = new ScheduleForm(archive.Performances, archive.Registry, archive.Choreographies, archive.Preferences,
                confirm: _ => { prompts++; return consent; });
            var size = form.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<NumericUpDown>().First();
            size.Value = 5;
            var prepare = typeof(ScheduleForm).GetMethod("PrepareBlocks", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException();

            // Act
            prepare.Invoke(form, null);

            // Assert
            prompts.Should().Be(1);
            var schedule = archive.Performances.GetSchedule();
            if (consent)
            {
                schedule.Performances.GroupBy(entry => entry.Block).Select(group => group.Count()).Should().Equal(5, 5, 2);
                schedule.BlockSize.Should().Be(5);
            }
            else
            {
                schedule.Should().BeEquivalentTo(original);
            }
        });

        [Fact]
        public Task ScheduleForm_WhenReopened_ShowsSavedCapacity() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            archive.Performances.Prepare(7);

            // Act
            using var form = new ScheduleForm(archive.Performances, archive.Registry, archive.Choreographies, archive.Preferences);

            // Assert
            form.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<NumericUpDown>().First().Value.Should().Be(7);
        });
    }
}
