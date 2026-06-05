using System.Net.Http;
using System.Text;
using System.Text.Json;
using PokemonAnilTracker.Models;

namespace PokemonAnilTracker.Services;

public sealed class ProgressApiClient : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public ProgressApiClient(string apiBaseUrl, string apiKey)
    {
        _apiKey = apiKey;
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(apiBaseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    public async Task PostProgressWithRetryAsync(ProgressPayload payload)
    {
        var json = JsonSerializer.Serialize(payload, JsonOptions.Default);
        var delay = TimeSpan.FromSeconds(1);
        Exception? lastError = null;

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/progress");
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                AddApiKey(request);

                using var response = await _httpClient.SendAsync(request);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }

                var body = await response.Content.ReadAsStringAsync();
                lastError = new HttpRequestException($"HTTP {(int)response.StatusCode}: {body}");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                lastError = ex;
            }

            await Task.Delay(delay + RandomJitter());
            delay = TimeSpan.FromSeconds(Math.Min(delay.TotalSeconds * 2, 16));
        }

        throw new InvalidOperationException("No se pudo enviar el progreso despues de varios intentos.", lastError);
    }

    public async Task<GroupProgressResponse> GetGroupProgressAsync(string groupId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/groups/{Uri.EscapeDataString(groupId)}/progress");
        AddApiKey(request);

        using var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        return await JsonSerializer.DeserializeAsync<GroupProgressResponse>(stream, JsonOptions.Default) ?? new GroupProgressResponse();
    }

    private void AddApiKey(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            request.Headers.TryAddWithoutValidation("X-API-Key", _apiKey);
        }
    }

    private static TimeSpan RandomJitter()
    {
        return TimeSpan.FromMilliseconds(Random.Shared.Next(50, 350));
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}

