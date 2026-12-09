using System.Net;
using System.Text.Json;

using Finance.Desktop.Configuration;
using Finance.Desktop.Models;
using Finance.Desktop.Services;
using Finance.Desktop.Tests.Infrastructure;

using FluentAssertions;

namespace Finance.Desktop.Tests.Presentation
{
    public sealed class MovimentoGroupDialogTests
    {
        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public Task Save_WhenScopeSelected_SendsOneAtomicRequest(bool save, bool related) => WinFormsTest.Run(async () =>
        {
            // Arrange
            Guid groupId = Guid.NewGuid();
            var source = new MovimentoEdit(Guid.NewGuid(), new DateOnly(2026, 12, 4), "Prima", "10.00", "A", false, null, 10, null, GruppoMovimentiId: groupId);
            var target = source with { Id = Guid.NewGuid(), ContoName = "B" };
            var change = new SaveMovimento("A", source.Date.AddDays(1), "Dopo", "20.00", false, null);
            var handler = new RecordingHttpMessageHandler { ResponseStatusCode = HttpStatusCode.NoContent, ResponseContent = "" };
            handler.Responses.Enqueue((HttpStatusCode.OK, JsonSerializer.Serialize(new GruppoMovimenti(groupId, [source, target]))));
            handler.Responses.Enqueue((HttpStatusCode.OK, JsonSerializer.Serialize(new[] { new Conto(Guid.NewGuid(), "A", "A", 0), new Conto(Guid.NewGuid(), "B", "B", 0) })));
            using var http = new HttpClient(handler);
            var client = new FinanceApiClient(http, new ApiConfiguration { BaseUrl = "https://localhost/", HeaderName = "X-Key", ApiKey = "test" });
            using var dialog = new MovimentoGroupDialog(client, source, change);
            await dialog.LoadPreview();
            var layout = dialog.Controls.OfType<TableLayoutPanel>().Single();
            layout.Controls.OfType<FlowLayoutPanel>().SelectMany(panel => panel.Controls.OfType<RadioButton>()).Single(radio => radio.Text.StartsWith("Anche", StringComparison.Ordinal)).Checked = related;

            // Act
            if (save)
            {
                await dialog.Save();
            }
            else
            {
                dialog.Close();
            }

            // Assert
            handler.Requests.Count(request => request.Method != HttpMethod.Get).Should().Be(save ? 1 : 0);
            if (save)
            {
                handler.Request!.Method.Should().Be(HttpMethod.Patch);
                handler.Request.RequestUri!.AbsolutePath.Should().Be($"/Finance/BackEnd/GruppoMovimenti/{groupId}");
                using var payload = JsonDocument.Parse(handler.RequestContent!);
                payload.RootElement.GetProperty("items").GetArrayLength().Should().Be(related ? 2 : 1);
                dialog.DialogResult.Should().Be(DialogResult.OK);
            }
        });
    }
}
