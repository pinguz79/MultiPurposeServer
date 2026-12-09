using System.Net;
using System.Net.Http.Json;

using Finance.Api.Application;
using Finance.Api.Tests.Infrastructure;
using Finance.Contracts.Requests;
using Finance.Contracts.Responses;
using Finance.DataModel.Models;

using FluentAssertions;

using Moq;

namespace Finance.Api.Tests.Pipeline
{
    public sealed class AccantonamentoPipelineTests
    {
        [Fact]
        public async Task Save_WhenUnauthenticated_ReturnsUnauthorizedWithoutWrites()
        {
            // Arrange
            await using var host = new FinanceApiTestHost();
            var date = new DateOnly(2026, 12, 31);
            var request = new SaveAccantonamentoRequest(date, 400m, 900m, null, [new(date, 300m)]);

            // Act
            HttpResponseMessage response = await host.Client.PutAsJsonAsync($"/Finance/BackEnd/Conto/{Guid.NewGuid()}/Accantonamento", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            host.AccantonamentoService.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(true, HttpStatusCode.NotFound)]
        [InlineData(false, HttpStatusCode.BadRequest)]
        public async Task Get_WhenServiceRejectsRequest_ReturnsExpectedStatus(bool missing, HttpStatusCode expected)
        {
            // Arrange
            await using var host = new FinanceApiTestHost();
            host.Authenticate();
            Guid id = Guid.NewGuid();
            Exception error = missing ? new KeyNotFoundException() : new ArgumentOutOfRangeException("date");
            host.AccantonamentoService.Setup(item => item.GetIndicators(id, It.IsAny<DateOnly>())).ThrowsAsync(error);

            // Act
            HttpResponseMessage response = await host.Client.GetAsync($"/Finance/FrontEnd/Conto/{id}/Accantonamento?date=2027-01-31");

            // Assert
            response.StatusCode.Should().Be(expected);
        }

        [Theory]
        [InlineData("BackEnd")]
        [InlineData("FrontEnd")]
        public async Task Get_WhenUnauthenticated_ReturnsUnauthorized(string surface)
        {
            // Arrange
            await using var host = new FinanceApiTestHost();

            // Act
            HttpResponseMessage response = await host.Client.GetAsync($"/Finance/{surface}/Conto/{Guid.NewGuid()}/Accantonamento");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            host.AccantonamentoService.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Save_WhenAuthenticated_MapsConfiguration()
        {
            // Arrange
            await using var host = new FinanceApiTestHost();
            host.Authenticate();
            Guid id = Guid.NewGuid();
            var date = new DateOnly(2026, 12, 31);
            var request = new SaveAccantonamentoRequest(date, 400m, 900m, null, [new(date, 300m)]);
            host.AccantonamentoService.Setup(item => item.Save(id, It.Is<AccantonamentoConfiguration>(value => value.SnapshotDate == date
                && value.InitialBalance == 400m && value.InitialExpected == 900m && value.DayOfMonth == null && value.Quotas.Single().Amount == 300m)))
                .ReturnsAsync(new FondoAccantonamento { ContoId = id, SnapshotDate = date, InitialBalance = 400m, InitialExpected = 900m });

            // Act
            HttpResponseMessage response = await host.Client.PutAsJsonAsync($"/Finance/BackEnd/Conto/{id}/Accantonamento", request);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Get_WhenExplicitDate_ReturnsDatedIndicators()
        {
            // Arrange
            await using var host = new FinanceApiTestHost();
            host.Authenticate();
            Guid id = Guid.NewGuid();
            var date = new DateOnly(2027, 1, 31);
            host.AccantonamentoService.Setup(item => item.GetIndicators(id, date)).ReturnsAsync(new AccantonamentoIndicators(400m, 1200m));

            // Act
            HttpResponseMessage response = await host.Client.GetAsync($"/Finance/FrontEnd/Conto/{id}/Accantonamento?date=2027-01-31");
            AccantonamentoIndicatorsDto? result = await response.Content.ReadFromJsonAsync<AccantonamentoIndicatorsDto>();

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            result!.Difference.Should().Be(-800m);
            result.Date.Should().Be(date);
        }
    }
}
