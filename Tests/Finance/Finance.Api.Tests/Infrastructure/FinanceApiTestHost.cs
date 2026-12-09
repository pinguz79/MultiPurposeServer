using Finance.Api.Application;
using Finance.Api.Authentication;
using Finance.Api.Infrastructure.Persistence;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Moq;

namespace Finance.Api.Tests.Infrastructure
{
    public sealed class FinanceApiTestHost : IAsyncDisposable
    {
        public const string ApiKey = "FinanceTestApiKey";

        private readonly IHost _host;

        public HttpClient Client { get; }
        public Mock<ICartaASaldoService> CartaASaldoService { get; } = new(MockBehavior.Strict);
        public Mock<ICartaRevolvingService> CartaRevolvingService { get; } = new(MockBehavior.Strict);
        public Mock<IContoService> ContoService { get; } = new(MockBehavior.Strict);
        public Mock<IAccantonamentoService> AccantonamentoService { get; } = new(MockBehavior.Strict);
        public Mock<ICategoriaService> CategoriaService { get; } = new(MockBehavior.Strict);
        public Mock<IFinanziamentoService> FinanziamentoService { get; } = new(MockBehavior.Strict);
        public Mock<ITariffarioService> TariffarioService { get; } = new(MockBehavior.Strict);
        public Mock<IPedaggioService> PedaggioService { get; } = new(MockBehavior.Strict);
        public Mock<IMovimentoService> MovimentoService { get; } = new(MockBehavior.Strict);
        public Mock<ITrasferimentoService> TrasferimentoService { get; } = new(MockBehavior.Strict);
        public Mock<IParametroContoService> ParametroContoService { get; } = new(MockBehavior.Strict);
        public Mock<IVoceRicorrenteService> VoceRicorrenteService { get; } = new(MockBehavior.Strict);
        public Mock<IContoRepository> ContoRepository { get; } = new(MockBehavior.Strict);

        public FinanceApiTestHost()
        {
            _host = new HostBuilder()
                .ConfigureWebHost(webHost => webHost
                    .UseTestServer()
                    .ConfigureServices(services =>
                    {
                        services.AddLogging();
                        services.AddOptions<FinanceAuthenticationOptions>().Configure(options =>
                        {
                            options.HeaderName = FinanceAuthenticationOptions.DefaultHeaderName;
                            options.DesktopKey = ApiKey;
                        });
                        services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, FinanceApiKeyAuthenticationHandler>(
                            FinanceApiKeyAuthenticationDefaults.AuthenticationScheme,
                            _ => { });
                        services.AddAuthorizationBuilder().AddPolicy(FinancePolicies.Desktop, policy =>
                        {
                            policy.AddAuthenticationSchemes(FinanceApiKeyAuthenticationDefaults.AuthenticationScheme);
                            policy.RequireAuthenticatedUser();
                        });
                        services.AddSingleton(CartaASaldoService.Object);
                        services.AddSingleton(CartaRevolvingService.Object);
                        services.AddSingleton(ContoService.Object);
                        services.AddSingleton(AccantonamentoService.Object);
                        services.AddSingleton(CategoriaService.Object);
                        services.AddSingleton(FinanziamentoService.Object);
                        services.AddSingleton(TariffarioService.Object);
                        services.AddSingleton(PedaggioService.Object);
                        services.AddSingleton(MovimentoService.Object);
                        services.AddSingleton(TrasferimentoService.Object);
                        services.AddSingleton(ParametroContoService.Object);
                        services.AddSingleton(VoceRicorrenteService.Object);
                        services.AddSingleton(ContoRepository.Object);
                        services.AddControllers()
                            .AddApplicationPart(typeof(AssemblyReference).Assembly)
                            .AddControllersAsServices();
                    })
                    .Configure(app =>
                    {
                        app.UseRouting();
                        app.UseAuthentication();
                        app.UseAuthorization();
                        app.UseEndpoints(endpoints => endpoints.MapControllers());
                    }))
                .Start();

            Client = _host.GetTestClient();
        }

        public void Authenticate() => Client.DefaultRequestHeaders.Add(FinanceAuthenticationOptions.DefaultHeaderName, ApiKey);

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();
            await _host.StopAsync();
            _host.Dispose();
        }
    }
}
