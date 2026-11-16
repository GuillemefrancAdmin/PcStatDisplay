using System.Text.Json.Serialization;

namespace PcStatDisplay.Layout;

/// <summary>How a card draws its gauges (load gauges, percentage readings): a ring (the default) or a horizontal bar.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<GaugeShape>))]
public enum GaugeShape { Ring, Bar }
