using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using PcStatDisplay.Models;
using PcStatDisplay.Services;

namespace PcStatDisplay.Tests;

public class PeakTrackerTests
{
    static PanelSnapshot Cpu(double? load) => new() { CpuLoad = load };

    [Fact]
    public void Peak_holds_after_spike_then_drop()
    {
        var t = new PeakTracker();
        t.Update(Cpu(20));
        t.Update(Cpu(96));
        var p = t.Update(Cpu(10));
        Assert.Equal(96, p.CpuLoad);
    }

    [Fact]
    public void New_maximum_raises_peak()
    {
        var t = new PeakTracker();
        t.Update(new PanelSnapshot { Gpu1 = new GpuReading(Load: 40) });
        var p = t.Update(new PanelSnapshot { Gpu1 = new GpuReading(Load: 81) });
        Assert.Equal(81, p.Gpu1Load);
    }

    [Fact]
    public void Null_reading_leaves_peak_unchanged()
    {
        var t = new PeakTracker();
        t.Update(new PanelSnapshot { MemoryUsedMb = 0.61 * PanelSnapshot.MemoryTotalMb });
        var p = t.Update(new PanelSnapshot { MemoryUsedMb = null });
        Assert.Equal(61, p.MemoryPercent!.Value, 6);
    }

    [Fact]
    public void Fresh_tracker_starts_from_first_reading()
    {
        Assert.Null(new PeakTracker().Current.CpuLoad);
        Assert.Equal(12, new PeakTracker().Update(Cpu(12)).CpuLoad);
    }

    [Fact]
    public void Tracks_all_six_metrics()
    {
        var p = new PeakTracker().Update(new PanelSnapshot
        {
            CpuLoad = 1,
            MemoryUsedMb = 6553.6,
            Gpu1 = new GpuReading(Load: 2, VramUsedMb: 1638.4),
            Gpu2 = new GpuReading(Load: 3, VramUsedMb: 8192),
        });
        Assert.Equal((1, 2, 3), (p.CpuLoad, p.Gpu1Load, p.Gpu2Load));
        Assert.Equal(10, p.MemoryPercent!.Value, 6);
        Assert.Equal(10, p.Gpu1VramPercent!.Value, 6);
        Assert.Equal(50, p.Gpu2VramPercent!.Value, 6);
    }
}

public class LmStudioClientTests
{
    const string Loaded = """
        { "object": "list", "data": [
          { "id": "text-embedding-nomic-embed-text-v1.5", "object": "model", "type": "embeddings", "state": "loaded", "max_context_length": 2048 },
          { "id": "gemma-4-26b-a4b-it", "object": "model", "type": "llm", "quantization": "Q4_K_M", "state": "loaded",
            "max_context_length": 131072, "loaded_context_length": 32768 },
          { "id": "qwen2-vl-7b-instruct", "object": "model", "type": "vlm", "quantization": "4bit", "state": "loaded", "max_context_length": 32768 }
        ] }
        """;

    sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => respond(request, ct);
    }

    static LmStudioClient Client(HttpStatusCode code, string body) =>
        new(new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") })));

    [Fact]
    public async Task Loaded_model_shows_id_and_quantization()
    {
        var state = await Client(HttpStatusCode.OK, Loaded).PollAsync();
        var loaded = Assert.IsType<LmStudioState.Loaded>(state);
        Assert.Equal("gemma-4-26b-a4b-it", loaded.Id);
        Assert.Equal(32768, loaded.ContextLength);
        Assert.Equal("gemma-4-26b-a4b-it  ·  Q4_K_M", state.ModelLine);
    }

    [Fact]
    public void Several_loaded_picks_first_llm_or_vlm()
    {
        const string json = """
            { "data": [
              { "id": "embed", "type": "embeddings", "state": "loaded" },
              { "id": "vision", "type": "vlm", "quantization": "4bit", "state": "loaded" },
              { "id": "chat", "type": "llm", "quantization": "Q8_0", "state": "loaded" }
            ] }
            """;
        Assert.Equal("vision  ·  4bit", LmStudioClient.Parse(json).ModelLine);
    }

    [Fact]
    public void Embedding_only_counts_as_no_model()
    {
        const string json = """{ "data": [ { "id": "embed", "type": "embeddings", "state": "loaded" } ] }""";
        Assert.IsType<LmStudioState.NoModel>(LmStudioClient.Parse(json));
        Assert.Equal("No model loaded", LmStudioClient.Parse(json).ModelLine);
    }

    [Fact]
    public async Task None_loaded_counts_as_no_model()
    {
        const string json = """{ "data": [ { "id": "chat", "type": "llm", "state": "not-loaded", "max_context_length": 8192 } ] }""";
        Assert.IsType<LmStudioState.NoModel>(await Client(HttpStatusCode.OK, json).PollAsync());
    }

    [Fact]
    public async Task Http_error_counts_as_offline()
    {
        var state = await Client(HttpStatusCode.InternalServerError, "oops").PollAsync();
        Assert.IsType<LmStudioState.Offline>(state);
        Assert.Equal("LM Studio offline", state.ModelLine);
    }

    [Fact]
    public async Task Malformed_json_counts_as_offline() =>
        Assert.IsType<LmStudioState.Offline>(await Client(HttpStatusCode.OK, "<html>").PollAsync());

    [Fact]
    public async Task Connection_refused_counts_as_offline()
    {
        var client = new LmStudioClient(new StubHandler((_, _) => throw new HttpRequestException("refused")));
        Assert.IsType<LmStudioState.Offline>(await client.PollAsync());
    }

    [Fact]
    public async Task Timeout_after_two_seconds_counts_as_offline()
    {
        var client = new LmStudioClient(new StubHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var state = await client.PollAsync();
        Assert.IsType<LmStudioState.Offline>(state);
        Assert.InRange(sw.Elapsed.TotalSeconds, 1.5, 4);
    }

    [Fact]
    public void Poll_cadence_and_timeout_match_spec()
    {
        Assert.True(LmStudioClient.PollInterval >= TimeSpan.FromSeconds(5));
        Assert.True(LmStudioClient.RequestTimeout <= TimeSpan.FromSeconds(2));
    }
}
