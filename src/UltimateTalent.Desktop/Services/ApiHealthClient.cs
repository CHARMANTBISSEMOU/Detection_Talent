using System.Net.Http.Json;
using System.Text.Json;
using UltimateTalent.Shared.Contracts;

namespace UltimateTalent.Desktop.Services;

public interface IApiHealthClient
{
    Task<HealthResponse?> GetHealthAsync(CancellationToken cancellationToken = default);
}

public sealed class ApiHealthClient : IApiHealthClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;

    public ApiHealthClient(Uri baseAddress)
    {
        _http = new HttpClient { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(10) };
    }

    public Task<HealthResponse?> GetHealthAsync(CancellationToken cancellationToken = default) =>
        _http.GetFromJsonAsync<HealthResponse>(ApiRoutes.Health, JsonOptions, cancellationToken);
}
