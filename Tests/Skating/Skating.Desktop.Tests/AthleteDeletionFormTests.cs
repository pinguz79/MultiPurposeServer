using System.Reflection;

using FluentAssertions;

using Skating.Desktop.Registry;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class AthleteDeletionFormTests
    {
        [Fact]
        public Task AthleteDeletionDialog_WhenOpened_DefaultsToCancelAndShowsScrollableEffects() => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            var preview = archive.Registry.PreviewAthleteDeletion(archive.Registry.GetAthletes()[0].Id);

            // Act
            using var dialog = new AthleteDeletionDialog(preview);

            // Assert
            dialog.AcceptButton.Should().BeSameAs(dialog.CancelButton);
            var details = dialog.Controls.Find("detailsTextBox", true).OfType<TextBox>().Single();
            details.ReadOnly.Should().BeTrue();
            details.ScrollBars.Should().Be(ScrollBars.Vertical);
            details.Text.Should().Contain("Prova 0").And.Contain("Prova 1");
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
                bitmap.Save(Path.Combine(directory, "eliminazione-atleta.png"));
            }
        });

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public Task DeleteButtonClick_WhenAthleteHasSolos_ShowsImpactsAndRequiresConsent(bool consent) => WinFormsTest.Run(() =>
        {
            // Arrange
            using var archive = new ScoreFormArchive(start: false);
            string? prompt = null;
            using var form = new RegistryForm(archive.Registry, RegistryKind.Athlete, message => { prompt = message; return consent; });
            var grid = form.Controls.Find("entriesGrid", true).OfType<DataGridView>().Single();
            grid.BindingContext = new BindingContext();
            Invoke(form, "RefreshRows");
            grid.CurrentCell = grid.Rows[0].Cells[0];

            // Act
            Invoke(form, "DeleteButtonClick", null, EventArgs.Empty);

            // Assert
            prompt.Should().Contain("Prova 0").And.Contain("Prova 1").And.Contain("Eliminazione assolo").And.Contain("backup");
            archive.Registry.GetAthletes().Should().HaveCount(consent ? 0 : 1);
            archive.Choreographies.GetChoreographies().Should().HaveCount(consent ? 0 : 2);
        });

        private static void Invoke(Form form, string name, params object?[] arguments)
        {
            var method = form.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new InvalidOperationException();
            method.Invoke(form, arguments);
        }
    }
}
