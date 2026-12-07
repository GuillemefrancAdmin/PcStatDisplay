using System.Text.Json;
using System.Text.Json.Serialization;
using PcStatDisplay.Models;

namespace PcStatDisplay.Protocol;

/// <summary>
/// One message on the sensor pipe: a protocol version, a sequence number, the UTC time it was taken and the snapshot.
/// Written by the service as one line of JSON (NDJSON), read by the panel.
/// </summary>
public sealed record SnapshotEnvelope(int V, long Seq, DateTimeOffset At, PanelSnapshot Snapshot);

/// <summary>What a received line turned out to be.</summary>
public abstract record EnvelopeResult
{
    public sealed record Ok(SnapshotEnvelope Envelope) : EnvelopeResult;
    /// <summary>A well-formed message from a service speaking another protocol version.</summary>
    public sealed record VersionMismatch(int Version) : EnvelopeResult;
    public sealed record Invalid(string Error) : EnvelopeResult;
}

/// <summary>The contract between PcStatDisplay.Service and the panel.</summary>
public static class SensorProtocol
{
    /// <summary>Bump when the snapshot shape changes; the panel refuses other versions instead of misreading them.</summary>
    public const int Version = 2;   // v2: clock frequency (GHz), per-core CPU load and CCD1/CCD2 temperatures added

    /// <summary>Local named pipe (\.\pipe\PcStatDisplay.Sensors).</summary>
    public const string PipeName = "PcStatDisplay.Sensors";

    /// <summary>Windows service name; the panel checks the pipe server's PID against it.</summary>
    public const string ServiceName = "PcStatDisplaySensors";

    public static string Serialize(SnapshotEnvelope envelope) =>
        JsonSerializer.Serialize(envelope, ProtocolJson.Default.SnapshotEnvelope);

    public static EnvelopeResult Parse(string line)
    {
        try
        {
            // Read the version first: a newer service may send a shape this build can't deserialize.
            using (var doc = JsonDocument.Parse(line))
            {
                if (!doc.RootElement.TryGetProperty("v", out var v) || !v.TryGetInt32(out int version))
                    return new EnvelopeResult.Invalid("missing protocol version");
                if (version != Version) return new EnvelopeResult.VersionMismatch(version);
            }
            var envelope = JsonSerializer.Deserialize(line, ProtocolJson.Default.SnapshotEnvelope);
            return envelope?.Snapshot is null
                ? new EnvelopeResult.Invalid("empty message")
                : new EnvelopeResult.Ok(envelope);
        }
        catch (JsonException ex)
        {
            return new EnvelopeResult.Invalid(ex.Message);
        }
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(SnapshotEnvelope))]
internal partial class ProtocolJson : JsonSerializerContext;
