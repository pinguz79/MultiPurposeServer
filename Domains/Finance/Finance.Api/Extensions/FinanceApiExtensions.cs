using Finance.Api.Application;
using Finance.Api.Authentication;
using Finance.Api.Infrastructure.Caching;
using Finance.Api.Infrastructure.Persistence;
using Finance.DataModel;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using MultiPurposeServer.Shared.Persistence.EntityFramework;

namespace Finance.Api.Extensions
{
    public static class FinanceApiExtensions
    {
        public static void AddFinance(this IServiceCollection services, IConfigurationSection configuration, IHostEnvironment environment)
        {
            AddAuthentication(services, configuration, environment);
            services.AddDbContext<FinanceContext>(options => options.UseLazyLoadingProxies().UseSqlite(configuration.GetConnectionString("Database")));
            services.AddScoped<EntityFrameworkPersistenceCoordinator<FinanceContext>>();
            services.AddScoped<FormulaEvaluationCache>();
            services.AddScoped<IAccantonamentoRepository, AccantonamentoRepository>();
            services.AddScoped<IAccantonamentoService, AccantonamentoService>();
            services.AddScoped<IFinanziamentoRepository, FinanziamentoRepository>();
            services.AddScoped<IFinanziamentoService, FinanziamentoService>();
            services.AddScoped<ITariffarioRepository, TariffarioRepository>();
            services.AddScoped<ITariffarioService, TariffarioService>();
            services.AddScoped<IPedaggioRepository, PedaggioRepository>();
            services.AddScoped<IPedaggioService, PedaggioService>();
            services.AddScoped<ICategoriaRepository, CategoriaRepository>();
            services.AddScoped<ICartaASaldoRepository, CartaASaldoRepository>();
            services.AddScoped<ICartaRevolvingRepository, CartaRevolvingRepository>();
            services.AddScoped<IContoRepository, ContoRepository>();
            services.AddScoped<IMovimentoRepository, MovimentoRepository>();
            services.AddScoped<IGruppoMovimentiRepository, GruppoMovimentiRepository>();
            services.AddScoped<ITrasferimentoService, TrasferimentoService>();
            services.AddScoped<IParametroContoRepository, ParametroContoRepository>();
            services.AddScoped<IVoceRicorrenteRepository, VoceRicorrenteRepository>();
            services.AddScoped<IPianificazioneRepository, PianificazioneRepository>();
            services.AddScoped<IFormulaResolver, FormulaResolver>();
            services.AddScoped<IFormulaEvaluator, FormulaEvaluator>();
            services.AddScoped<ICycleIndicatorsService, CycleIndicatorsService>();
            services.AddScoped<IRevolvingIndicatorsService, RevolvingIndicatorsService>();
            services.AddScoped<ICategoriaService, CategoriaService>();
            services.AddScoped<ICartaASaldoService, CartaASaldoService>();
            services.AddScoped<ICartaRevolvingService, CartaRevolvingService>();
            services.AddScoped<IContoService, ContoService>();
            services.AddScoped<IMovimentoService, MovimentoService>();
            services.AddScoped<IParametroContoService, ParametroContoService>();
            services.AddScoped<IVoceRicorrenteService, VoceRicorrenteService>();
            services.AddScoped<IPianificazioneService, PianificazioneService>();
        }

        private static void AddAuthentication(IServiceCollection services, IConfigurationSection configuration, IHostEnvironment environment)
        {
            services.AddOptions<FinanceAuthenticationOptions>()
                .Bind(configuration.GetSection(FinanceAuthenticationOptions.SectionName))
                .Validate(options => !string.IsNullOrWhiteSpace(options.HeaderName), "Finance:Authentication:HeaderName is required.")
                .Validate(options => environment.IsDevelopment() || !string.IsNullOrWhiteSpace(options.DesktopKey),
                    "Finance:Authentication:DesktopKey is required outside Development.")
                .ValidateOnStart();

            services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, FinanceApiKeyAuthenticationHandler>(FinanceApiKeyAuthenticationDefaults.AuthenticationScheme, _ => { });
            services.AddAuthorizationBuilder().AddPolicy(FinancePolicies.Desktop, policy =>
            {
                if (environment.IsDevelopment())
                {
                    policy.RequireAssertion(_ => true);
                    return;
                }

                policy.AddAuthenticationSchemes(FinanceApiKeyAuthenticationDefaults.AuthenticationScheme);
                policy.RequireAuthenticatedUser();
            });
        }

        public static void UseFinance(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<FinanceContext>();

            context.Database.Migrate();
        }
    }
}
