using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Finance.Desktop.Configuration;
using Finance.Desktop.Models;

namespace Finance.Desktop.Services
{
    public sealed class FinanceApiClient
    {
        private readonly HttpClient _client;

        public FinanceApiClient(ApiConfiguration configuration) : this(new HttpClient(), configuration)
        {
        }

        public FinanceApiClient(HttpClient client, ApiConfiguration configuration)
        {
            _client = client;
            _client.BaseAddress ??= new Uri(configuration.BaseUrl);
            _client.DefaultRequestHeaders.Add(configuration.HeaderName, configuration.ApiKey);
        }

        public async Task<IReadOnlyList<Conto>> GetConti()
        {
            return await _client.GetFromJsonAsync<List<Conto>>("Finance/FrontEnd/Conto/List") ?? [];
        }

        public async Task CreateTrasferimento(SaveTrasferimento request)
        {
            using HttpResponseMessage response = await SendMovementRequest(() => new HttpRequestMessage(HttpMethod.Post, "Finance/BackEnd/Trasferimento")
            {
                Content = JsonContent.Create(request),
            });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<AccantonamentoConfiguration?> GetAccantonamento(Guid contoId)
        {
            using HttpResponseMessage response = await _client.GetAsync($"Finance/BackEnd/Conto/{contoId}/Accantonamento");
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<AccantonamentoConfiguration>()
                ?? throw new InvalidOperationException("Configurazione del fondo vuota.") : throw await CreateException(response);
        }

        public async Task SaveAccantonamento(Guid contoId, AccantonamentoConfiguration request)
        {
            using HttpResponseMessage response = await SendMovementRequest(() => new HttpRequestMessage(HttpMethod.Put, $"Finance/BackEnd/Conto/{contoId}/Accantonamento")
            {
                Content = JsonContent.Create(request),
            });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<IReadOnlyList<Finanziamento>> GetFinanziamenti()
        {
            using HttpResponseMessage response = await _client.GetAsync("Finance/FrontEnd/Finanziamento/List");
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<Finanziamento>>() ?? [] : throw await CreateException(response);
        }

        public async Task<PianoFinanziamento> GetPianoFinanziamento(string name)
        {
            using HttpResponseMessage response = await _client.GetAsync($"Finance/FrontEnd/Finanziamento/{Uri.EscapeDataString(name)}");
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<PianoFinanziamento>() ?? throw new InvalidOperationException("Risposta vuota.") : throw await CreateException(response);
        }

        public async Task SaveRiallineamento(string name, int number, decimal principal, bool create)
        {
            string route = $"Finance/BackEnd/Finanziamento/{Uri.EscapeDataString(name)}/Riallineamento/{number}";
            using HttpResponseMessage response = create ? await _client.PostAsJsonAsync(route, new { Principal = principal })
                : await _client.PatchAsJsonAsync(route, new { Principal = principal });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task DeleteRiallineamento(string name, int number)
        {
            using HttpResponseMessage response = await _client.DeleteAsync($"Finance/BackEnd/Finanziamento/{Uri.EscapeDataString(name)}/Riallineamento/{number}");
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<IReadOnlyList<Casello>> GetCaselli() => await _client.GetFromJsonAsync<List<Casello>>("Finance/BackEnd/Casello/List") ?? [];

        public async Task<IReadOnlyList<TariffaTratta>> GetTariffe() => await _client.GetFromJsonAsync<List<TariffaTratta>>("Finance/BackEnd/Tariffa/List") ?? [];

        public async Task<Casello> CreateCasello(string name)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync("Finance/BackEnd/Casello", new { Name = name });
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<Casello>() ?? throw new InvalidOperationException("Risposta vuota.") : throw await CreateException(response);
        }

        public async Task UpdateCasello(Guid id, string name)
        {
            using HttpResponseMessage response = await _client.PatchAsJsonAsync($"Finance/BackEnd/Casello/{id}", new { Name = name });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task DeleteCasello(Guid id)
        {
            using HttpResponseMessage response = await _client.DeleteAsync($"Finance/BackEnd/Casello/{id}");
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task UpdateTratta(Guid first, Guid second, IReadOnlyList<SaveTariffaDefinition> definitions)
        {
            using HttpResponseMessage response = await _client.PatchAsJsonAsync($"Finance/BackEnd/Tariffa/{first}/{second}", new { Definitions = definitions });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task DeleteTratta(Guid first, Guid second)
        {
            using HttpResponseMessage response = await _client.DeleteAsync($"Finance/BackEnd/Tariffa/{first}/{second}");
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task SavePedaggio(Guid? id, SavePedaggio request)
        {
            using HttpResponseMessage response = id is null ? await _client.PostAsJsonAsync("Finance/BackEnd/Pedaggio", request)
                : await _client.PatchAsJsonAsync($"Finance/BackEnd/Pedaggio/{id}", request);
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<IReadOnlyList<Conto>> Initialize()
        {
            using HttpResponseMessage response = await _client.GetAsync("Finance/FrontEnd/Conto/List");
            return !response.IsSuccessStatusCode
                ? throw await CreateException(response)
                : (IReadOnlyList<Conto>)(await response.Content.ReadFromJsonAsync<List<Conto>>() ?? []);
        }

        public async Task<IReadOnlyList<MovimentoEdit>> GetMovimentiForReview(string? contoName = null, DateOnly? from = null, DateOnly? to = null)
        {
            string route = $"Finance/BackEnd/Movimento/List?pendingOnly={(contoName is null ? "true" : "false")}";
            if (contoName is not null)
            {
                route += $"&contoName={Uri.EscapeDataString(contoName)}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}";
            }

            using HttpResponseMessage response = await SendMovementRequest(() => new HttpRequestMessage(HttpMethod.Get, route));
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<List<MovimentoEdit>>() ?? [] : throw await CreateException(response);
        }

        public async Task SaveMovimento(Guid? id, SaveMovimento request)
        {
            using HttpResponseMessage response = id is null ? await _client.PostAsJsonAsync("Finance/BackEnd/Movimento", request)
                : await _client.PatchAsJsonAsync($"Finance/BackEnd/Movimento/{id}", new { request.ContoName, request.Date, request.Description, request.Formula, request.CategoryName, ClearCategory = request.CategoryName is null ? (bool?)true : null, request.IsConfirmed });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task ConfirmMovimenti(IReadOnlyList<Guid> ids)
        {
            using HttpResponseMessage response = await SendMovementRequest(() => new HttpRequestMessage(HttpMethod.Post, "Finance/BackEnd/Movimento/Consolida") { Content = JsonContent.Create(new { Ids = ids }) });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task DeleteMovimento(Guid id)
        {
            using HttpResponseMessage response = await _client.DeleteAsync($"Finance/BackEnd/Movimento/{id}");
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<GruppoMovimenti> GetGruppoMovimenti(Guid id)
        {
            using HttpResponseMessage response = await _client.GetAsync($"Finance/BackEnd/GruppoMovimenti/{id}");
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<GruppoMovimenti>() ?? throw new InvalidOperationException("Gruppo non disponibile.")
                : throw await CreateException(response);
        }

        public async Task UpdateGruppoMovimenti(Guid id, IReadOnlyList<MovimentoGroupChange> items, bool confirm)
        {
            using HttpResponseMessage response = await SendMovementRequest(() => new HttpRequestMessage(HttpMethod.Patch, $"Finance/BackEnd/GruppoMovimenti/{id}")
            {
                Content = JsonContent.Create(new { Items = items, Confirm = confirm }),
            });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task DeleteGruppoMovimenti(Guid id, IReadOnlyList<Guid> ids)
        {
            using HttpResponseMessage response = await SendMovementRequest(() => new HttpRequestMessage(HttpMethod.Delete, $"Finance/BackEnd/GruppoMovimenti/{id}")
            {
                Content = JsonContent.Create(new { Ids = ids }),
            });
            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<ContoMovimenti> GetMovimenti(string contoName, int month, int year)
        {
            string route = $"Finance/FrontEnd/Conto/{Uri.EscapeDataString(contoName)}/Movimento/List?month={month}&year={year}";

            return await _client.GetFromJsonAsync<ContoMovimenti>(route) ?? throw new InvalidOperationException("The server returned an empty response.");
        }

        public async Task<ContoCicli> GetCicli(string contoName, int? month = null, int? year = null)
        {
            string route = $"Finance/FrontEnd/Conto/{Uri.EscapeDataString(contoName)}/Ciclo/List";
            var parameters = new List<string>();
            if (month is not null)
            {
                parameters.Add($"month={month}");
            }

            if (year is not null)
            {
                parameters.Add($"year={year}");
            }

            if (parameters.Count > 0)
            {
                route += $"?{string.Join("&", parameters)}";
            }

            return await _client.GetFromJsonAsync<ContoCicli>(route) ?? throw new InvalidOperationException("The server returned an empty response.");
        }

        public async Task<Conto> CreateConto(CreateConto request)
        {
            using var response = await _client.PostAsJsonAsync("Finance/BackEnd/Conto", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<Conto>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<IReadOnlyList<Categoria>> GetCategorie()
            => await _client.GetFromJsonAsync<List<Categoria>>("Finance/BackEnd/Categoria/List") ?? [];

        public async Task<IReadOnlyList<ParametroConto>> GetParametriConto(string contoName)
            => await _client.GetFromJsonAsync<List<ParametroConto>>(
                $"Finance/BackEnd/Conto/{Uri.EscapeDataString(contoName)}/Parametro/List") ?? [];

        public async Task<ParametroConto> CreateParametroConto(string contoName, CreateParametroConto request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync(
                $"Finance/BackEnd/Conto/{Uri.EscapeDataString(contoName)}/Parametro",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<ParametroConto>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<ParametroConto> UpdateParametroConto(string contoName, string name, UpdateParametroConto request)
        {
            using HttpResponseMessage response = await _client.PatchAsJsonAsync(
                $"Finance/BackEnd/Conto/{Uri.EscapeDataString(contoName)}/Parametro/{Uri.EscapeDataString(name)}",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<ParametroConto>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task DeleteParametroConto(string contoName, string name)
        {
            using HttpResponseMessage response = await _client.DeleteAsync(
                $"Finance/BackEnd/Conto/{Uri.EscapeDataString(contoName)}/Parametro/{Uri.EscapeDataString(name)}");

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<CartaRevolving> ConfigureCartaRevolving(string contoName, ConfigureCartaRevolving request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync($"Finance/BackEnd/Conto/{Uri.EscapeDataString(contoName)}/Configurazione/CartaRevolving", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<CartaRevolving>() ?? throw new InvalidOperationException("Il server ha restituito una risposta vuota.")
                : throw await CreateException(response);
        }

        public async Task<CartaASaldo> ConfigureCartaASaldo(string contoName, ConfigureCartaASaldo request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync(
                $"Finance/BackEnd/Conto/{Uri.EscapeDataString(contoName)}/Configurazione/CartaASaldo",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<CartaASaldo>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<Categoria> CreateCategoria(SaveCategoria request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync("Finance/BackEnd/Categoria", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<Categoria>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<Categoria> UpdateCategoria(string name, UpdateCategoria request)
        {
            using HttpResponseMessage response = await _client.PatchAsJsonAsync($"Finance/BackEnd/Categoria/{Uri.EscapeDataString(name)}", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<Categoria>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<CategoriaUsage?> DeleteCategoria(string name, bool confirmReferences)
        {
            string route = $"Finance/BackEnd/Categoria/{Uri.EscapeDataString(name)}?confirmReferences={confirmReferences.ToString().ToLowerInvariant()}";
            using HttpResponseMessage response = await _client.DeleteAsync(route);

            return response.IsSuccessStatusCode
                ? null
                : response.StatusCode == HttpStatusCode.Conflict
                ? await response.Content.ReadFromJsonAsync<CategoriaUsage>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<IReadOnlyList<VoceRicorrente>> GetVociRicorrenti()
            => await _client.GetFromJsonAsync<List<VoceRicorrente>>("Finance/BackEnd/VoceRicorrente/List") ?? [];

        public async Task<VoceRicorrente> CreateVoceRicorrente(SaveVoceRicorrente request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync("Finance/BackEnd/VoceRicorrente", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<VoceRicorrente>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<VoceRicorrente> UpdateVoceRicorrente(string currentName, SaveVoceRicorrente request)
        {
            using HttpResponseMessage response = await _client.PatchAsJsonAsync(
                $"Finance/BackEnd/VoceRicorrente/{Uri.EscapeDataString(currentName)}",
                request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<VoceRicorrente>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task DeleteVoceRicorrente(string name)
        {
            using HttpResponseMessage response = await _client.DeleteAsync($"Finance/BackEnd/VoceRicorrente/{Uri.EscapeDataString(name)}");

            if (!response.IsSuccessStatusCode)
            {
                throw await CreateException(response);
            }
        }

        public async Task<PianificazionePreview> PreviewPianificazione(CreatePianificazione request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync("Finance/FrontEnd/Pianificazione/Preview", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<PianificazionePreview>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        public async Task<Pianificazione> CreatePianificazione(CreatePianificazione request)
        {
            using HttpResponseMessage response = await _client.PostAsJsonAsync("Finance/FrontEnd/Pianificazione", request);

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<Pianificazione>() ?? throw new InvalidOperationException("The server returned an empty response.")
                : throw await CreateException(response);
        }

        private async Task<HttpResponseMessage> SendMovementRequest(Func<HttpRequestMessage> createRequest)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using HttpRequestMessage request = createRequest();
            try
            {
                return await _client.SendAsync(request, timeout.Token);
            }
            catch (OperationCanceledException exception)
            {
                throw new TimeoutException("Il server non ha risposto entro il tempo previsto. Aggiorna i movimenti prima di riprovare: l'operazione potrebbe essere già stata salvata.", exception);
            }
        }

        private static async Task<FinanceApiException> CreateException(HttpResponseMessage response)
        {
            var content = await response.Content.ReadAsStringAsync();
            var message = response.ReasonPhrase ?? "Finance request failed.";
            string? field = null;

            if (!string.IsNullOrWhiteSpace(content))
            {
                try
                {
                    using var problem = JsonDocument.Parse(content);
                    var root = problem.RootElement;
                    message = root.TryGetProperty("detail", out var detail) ? detail.GetString() ?? message : message;
                    field = root.TryGetProperty("field", out var fieldElement) ? fieldElement.GetString() : null;
                    if (root.TryGetProperty("errorCode", out var errorCode) && errorCode.GetString() == "FormulaEvaluationFailed")
                    {
                        string description = root.GetProperty("description").GetString() ?? string.Empty;
                        DateOnly date = root.GetProperty("date").Deserialize<DateOnly>();
                        string movementId = root.GetProperty("movimentoId").GetString() ?? string.Empty;
                        string formula = root.GetProperty("formula").GetString() ?? string.Empty;
                        string error = root.GetProperty("errorMessage").GetString() ?? message;
                        message = $"Movimento {description} del {date:dd/MM/yyyy} (ID {movementId}), formula {formula}: {error}";
                    }
                }
                catch (JsonException)
                {
                    message = $"Il server ha restituito un errore HTTP {(int)response.StatusCode} ({response.ReasonPhrase}) con una risposta non valida. Aggiorna i movimenti prima di riprovare: l'operazione potrebbe essere già stata salvata.";
                }
            }

            return new FinanceApiException(response.StatusCode, message, response.StatusCode == HttpStatusCode.Conflict ? field : null);
        }
    }
}
