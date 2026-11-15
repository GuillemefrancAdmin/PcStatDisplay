namespace PcStatDisplay.Models;

/// <summary>What LM Studio reports: a loaded model, no model, or unreachable.</summary>
public abstract record LmStudioState
{
    public sealed record Loaded(string Id, string? Quantization, int? ContextLength) : LmStudioState;
    public sealed record NoModel : LmStudioState;
    public sealed record Offline : LmStudioState;

    /// <summary>The MODEL line text.</summary>
    public string ModelLine => this switch
    {
        Loaded l when !string.IsNullOrEmpty(l.Quantization) => $"{l.Id}  ·  {l.Quantization}",
        Loaded l => l.Id,
        NoModel => "No model loaded",
        _ => "LM Studio offline",
    };
}
