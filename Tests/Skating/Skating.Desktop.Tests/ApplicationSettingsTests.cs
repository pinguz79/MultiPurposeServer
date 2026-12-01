using System.Text.Json;

using FluentAssertions;

using Skating.Core;
using Skating.Desktop.Configuration;
using Skating.Desktop.Manifestations;
using Skating.Desktop.Shell;
using Skating.Persistence;

namespace Skating.Desktop.Tests
{
    [Trait("Category", "Integration")]
    public sealed class ApplicationSettingsTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData(AwardAggregation.Discipline)]
        [InlineData(AwardAggregation.Category)]
        public void Save_WhenExistingJson_PreservesOtherSettingsAndActiveOptions(AwardAggregation? mode)
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("skating-settings-");
            var path = Path.Combine(directory.FullName, "settings.json");
            try
            {
                File.WriteAllText(path, """{"IntermediateAwardAggregation":"Discipline","FutureSetting":{"Enabled":true}}""");
                var active = AwardOptions.Load(path);

                // Act
                new AwardOptions(mode).Save(path);

                // Assert
                AwardOptions.Load(path).IntermediateAwardAggregation.Should().Be(mode);
                active.IntermediateAwardAggregation.Should().Be(AwardAggregation.Discipline);
                using var json = JsonDocument.Parse(File.ReadAllText(path));
                json.RootElement.GetProperty("FutureSetting").GetProperty("Enabled").GetBoolean().Should().BeTrue();
                Directory.GetFiles(directory.FullName, "*.tmp").Should().BeEmpty();
            }
            finally
            {
                directory.Delete(true);
            }
        }

        [Fact]
        public void Save_WhenDestinationLocked_PreservesOriginalAndRemovesTemporary()
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("skating-settings-");
            var path = Path.Combine(directory.FullName, "settings.json");
            try
            {
                File.WriteAllText(path, """{"IntermediateAwardAggregation":"Discipline"}""");
                var original = File.ReadAllText(path);
                using var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

                // Act
                var action = () => new AwardOptions(AwardAggregation.Category).Save(path);

                // Assert
                action.Should().Throw<IOException>();
                File.ReadAllText(path).Should().Be(original);
                Directory.GetFiles(directory.FullName, "*.tmp").Should().BeEmpty();
            }
            finally
            {
                directory.Delete(true);
            }
        }

        [Fact]
        public void Save_WhenMissing_CreatesConfiguration()
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("skating-settings-");
            var path = Path.Combine(directory.FullName, "settings.json");
            try
            {
                // Act
                new AwardOptions(AwardAggregation.Category).Save(path);

                // Assert
                AwardOptions.Load(path).IntermediateAwardAggregation.Should().Be(AwardAggregation.Category);
            }
            finally
            {
                directory.Delete(true);
            }
        }

        [Fact]
        public Task ConfigurationMenu_ContainsOnlyManifestationSettings() => WinFormsTest.Run(() =>
        {
            // Arrange
            var directory = Directory.CreateTempSubdirectory("skating-settings-menu-");
            try
            {
                using var form = new MainForm(
                    path => new SqliteManifestationStore(path),
                    path => new SqliteRegistryStore(path),
                    path => new SqliteChoreographyStore(path),
                    path => new SqliteRaceStore(path),
                    new RecentManifestationStore(Path.Combine(directory.FullName, "recent.json")),
                    path => new SqlitePerformanceStore(path),
                    new ScorePreferencesStore(Path.Combine(directory.FullName, "scores.json")));

                // Act
                var configuration = form.Controls.OfType<MenuStrip>().Single().Items
                    .OfType<ToolStripMenuItem>().Single(item => item.Text == "Configurazione");

                // Assert
                configuration.DropDownItems.OfType<ToolStripMenuItem>().Select(item => item.Text)
                    .Should().Equal("Premi della manifestazione...", "Colori e legenda delle gare...");
            }
            finally
            {
                directory.Delete(true);
            }
        });
    }
}
