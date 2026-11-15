using System.Net.Http;
using System.Text.Json;
using PcStatDisplay.Models;

namespace PcStatDisplay.Services;

/// <summary>
/// Polls LM Studio's local REST API (GET /api/v0/models) every 5 s with a 2 s timeout and reports the first loaded
/// LLM/VLM, "no model" (server up, nothing loaded) or "offline" (unreachable, timeout, HTTP error, bad JSON).
/// </summary>
public sealed class LmStudioClient : IDisposable
{
    public static readonly Uri DefaultEndpoint = new("http://127.0.0.1:1234/api/v0/models");
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(2);

    readonly HttpClient _http;
    readonly Uri _endpoint;
    readonly CancellationTokenSource _cts = new();
    Task? _loop;

    public LmStudioClient(HttpMessageHandler? handler = null, Uri? endpoint = null)
    {
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.Timeout = RequestTimeout;
        _endpoint = endpoint ?? DefaultEndpoint;
    }

    /// <summary>Raised on the polling thread after every poll.</summary>
    public event Action<LmStudioState>? StateChanged;

    public LmStudioState Current { get; private set; } = new LmStudioState.Offline();

    public void Start() => _loop ??= Task.Run(() => RunAsync(_cts.Token));

    async Task RunAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(PollInterval);
        do
        {
            Current = await PollAsync(ct);
            StateChanged?.Invoke(Current);
        }
        while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false));
    }

    public async Task<LmStudioState> PollAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.GetAsync(_endpoint, ct).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) return new LmStudioState.Offline();
            string json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            return Parse(json);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException && !ct.IsCancellationRequested)
        {
            return new LmStudioState.Offline();
        }
    }

    /// <summary>Picks the first entry with state "loaded" and type "llm" or "vlm" (embedding models are ignored).</summary>
    public static LmStudioState Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            throw new JsonException("LM Studio response has no \"data\" array.");

        foreach (var m in data.EnumerateArray())
        {
            if (Str(m, "state") != "loaded") continue;
            if (Str(m, "type") is not ("llm" or "vlm")) continue;
            if (Str(m, "id") is not { Length: > 0 } id) continue;
            int? ctx = Int(m, "loaded_context_length") ?? Int(m, "max_context_length");
            return new LmStudioState.Loaded(id, Str(m, "quantization"), ctx);
        }
        return new LmStudioState.NoModel();
    }

    static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    static int? Int(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out int i) ? i : null;

    public void Dispose()
    {
        _cts.Cancel();
        _http.Dispose();
    }
}
