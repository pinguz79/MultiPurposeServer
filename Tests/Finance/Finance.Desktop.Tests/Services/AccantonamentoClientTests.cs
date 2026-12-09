using System.Net;
using System.Text.Json;

using Finance.Desktop.Configuration;
using Finance.Desktop.Models;
using Finance.Desktop.Services;
using Finance.Desktop.Tests.Infrastructure;

using FluentAssertions;

namespace Finance.Desktop.Tests.Services
{
    public sealed class AccantonamentoClientTests
    {
        [Fact]
        public async Task SaveAccantonamento_WhenServerFails_DoesNotRetry()
        {
            // Arrange
            var handler = new RecordingHttpMessageHandler { ResponseStatusCode = HttpStatusCode.ServiceUnavailable, ResponseContent = "<html>error</html>" };
            using var http = new HttpClient(handler);
            var client = new FinanceApiClient(http, new ApiConfiguration { BaseUrl = "https://localhost/" });
            var date = new DateOnly(2026, 12, 31);
            var configuration = new AccantonamentoConfiguration(date, 400m, 900m, null, [new(date, 300m)]);

            // Act
            var action = () => client.SaveAccantonamento(Guid.NewGuid(), configuration);

            // Assert
            await action.Should().ThrowAsync<FinanceApiException>();
            handler.Requests.Should().ContainSingle().Which.Method.Should().Be(HttpMethod.Put);
            using var payload = JsonDocument.Parse(handler.RequestContent!);
            payload.RootElement.GetProperty("dayOfMonth").ValueKind.Should().Be(JsonValueKind.Null);
            payload.RootElement.GetProperty("quotas").GetArrayLength().Should().Be(1);
        }

        [Fact]
        public async Task GetAccantonamento_WhenNotConfigured_ReturnsNull()
        {
            // Arrange
            var handler = new RecordingHttpMessageHandler { ResponseStatusCode = HttpStatusCode.NotFound };
            using var http = new HttpClient(handler);
            var client = new FinanceApiClient(http, new ApiConfiguration { BaseUrl = "https://localhost/" });

            // Act
            AccantonamentoConfiguration? result = await client.GetAccantonamento(Guid.NewGuid());

            // Assert
            result.Should().BeNull();
        }
    }
}
