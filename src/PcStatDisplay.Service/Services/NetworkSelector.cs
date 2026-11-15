using System.Net.NetworkInformation;

namespace PcStatDisplay.Services;

/// <summary>A LibreHardwareMonitor network adapter with its current rates (bytes/s).</summary>
public sealed record NicRates(string Id, string Name, double? DownBps, double? UpBps)
{
    public double Total => (DownBps ?? 0) + (UpBps ?? 0);
}

/// <summary>
/// Picks the adapter for the NETWORK row: the pinned one (`network.adapter`) when it exists, otherwise the busiest
/// adapter whose Windows interface is Up, is not loopback or tunnel, and has an IP address. The filter-driver layers
/// ("Ethernet-QoS Packet Scheduler-0000", "…-WFP … LightWeight Filter-0000") are reported Up with the same traffic
/// as their adapter but have no address, so the address check keeps the row on the real adapter.
/// </summary>
public static class NetworkSelector
{
    /// <summary>Windows interface IDs ("{GUID}") that may carry the panel's traffic.</summary>
    public static HashSet<string> ActiveInterfaceIds()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up
                            && n.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel)
                            && n.GetIPProperties().UnicastAddresses.Count > 0)
                .Select(n => n.Id)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
        catch (NetworkInformationException)
        {
            return [];
        }
    }

    /// <summary>LHM network identifiers look like "/nic/%7BGUID%7D"; returns "{GUID}".</summary>
    public static string InterfaceId(string lhmIdentifier) =>
        Uri.UnescapeDataString(lhmIdentifier.StartsWith("/nic/", StringComparison.Ordinal) ? lhmIdentifier[5..] : lhmIdentifier);

    /// <summary>Another adapter must beat the current pick by this much (bytes/s) before the row switches to it.</summary>
    public const double SwitchMargin = 10 * 1024;

    /// <param name="previousId">Last pick; kept unless another adapter is clearly busier, so the row doesn't jump around.</param>
    public static NicRates? Select(IReadOnlyList<NicRates> nics, ISet<string> activeIds, string? pinned, string? previousId)
    {
        if (pinned is not null)
        {
            var pin = nics.FirstOrDefault(n => string.Equals(n.Name, pinned, StringComparison.OrdinalIgnoreCase)
                                               || string.Equals(InterfaceId(n.Id), pinned, StringComparison.OrdinalIgnoreCase));
            if (pin is not null) return pin;
        }

        var candidates = nics.Where(n => activeIds.Contains(InterfaceId(n.Id))).ToList();
        if (candidates.Count == 0) return null;

        var busiest = candidates.MaxBy(n => n.Total)!;
        if (candidates.FirstOrDefault(n => n.Id == previousId) is { } prev && busiest.Total <= prev.Total + SwitchMargin) return prev;
        return busiest;
    }
}
