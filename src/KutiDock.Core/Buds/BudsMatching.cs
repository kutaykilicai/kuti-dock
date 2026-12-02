namespace KutiDock.Core.Buds;

/// <summary>Core Audio uç noktası özeti.</summary>
public sealed record AudioEndpointInfo(string Id, Guid ContainerId, string FriendlyName, bool Active);

/// <summary>Aynı fiziksel aygıta (ContainerId) bağlı uç noktalar grubu.</summary>
public sealed record AudioDeviceGroup(Guid ContainerId, IReadOnlyList<AudioEndpointInfo> Endpoints, bool Connected);

/// <summary>Ayarlardaki eşleştirilmiş Bluetooth aygıt listesi öğesi.</summary>
public sealed record BudsPairedDevice(ulong Address, string Name, bool Connected)
{
    public string AddressText => BudsAddress.Format(Address);
}

/// <summary>
/// Core Audio uç noktalarını ContainerId'ye göre gruplama, Bluetooth adresinden PnP instance id eşleme
/// ve ada göre yedek eşleştirme kuralları (platformdan bağımsız, test edilebilir).
/// </summary>
public static class BudsMatching
{
    public static IReadOnlyList<AudioDeviceGroup> GroupByContainer(IEnumerable<AudioEndpointInfo> endpoints)
    {
        var groups = new List<AudioDeviceGroup>();
        foreach (var g in endpoints.Where(e => e.ContainerId != Guid.Empty).GroupBy(e => e.ContainerId))
        {
            var list = g.ToList();
            groups.Add(new AudioDeviceGroup(g.Key, list, list.Any(x => x.Active)));
        }
        return groups;
    }

    /// <summary>
    /// Hedef Bluetooth aygıtının tüm ses uç noktalarını (A2DP + Hands-Free) bulur.
    /// Önce bilinen ContainerId ile arar; yoksa aygıt adına göre eşleştirip o uç noktanın kapsayıcısındaki tüm uç noktaları döndürür.
    /// </summary>
    public static IReadOnlyList<AudioEndpointInfo> FindTargetEndpoints(
        IEnumerable<AudioEndpointInfo> endpoints,
        Guid? knownContainerId,
        string? deviceName)
    {
        var all = endpoints.ToList();
        if (all.Count == 0) return Array.Empty<AudioEndpointInfo>();

        var groups = GroupByContainer(all);
        if (knownContainerId is { } cid && cid != Guid.Empty)
        {
            var match = groups.FirstOrDefault(g => g.ContainerId == cid);
            if (match != null) return match.Endpoints;
        }

        if (string.IsNullOrWhiteSpace(deviceName))
            return Array.Empty<AudioEndpointInfo>();

        var needle = deviceName.Trim();
        var scored = all
            .Select(e => (Endpoint: e, Score: NameMatchScore(e.FriendlyName, needle)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Endpoint.Active)
            .ToList();

        if (scored.Count == 0)
            return Array.Empty<AudioEndpointInfo>();

        var best = scored[0].Endpoint;
        if (best.ContainerId != Guid.Empty)
        {
            var group = groups.FirstOrDefault(g => g.ContainerId == best.ContainerId);
            if (group != null) return group.Endpoints;
        }

        return scored.Select(x => x.Endpoint).ToList();
    }

    static int NameMatchScore(string friendlyName, string deviceName)
    {
        if (string.IsNullOrWhiteSpace(friendlyName)) return 0;
        var fn = friendlyName.Trim();
        if (fn.Equals(deviceName, StringComparison.OrdinalIgnoreCase)) return 100;
        if (fn.StartsWith(deviceName, StringComparison.OrdinalIgnoreCase)) return 90;
        if (fn.Contains("(" + deviceName + ")", StringComparison.OrdinalIgnoreCase)) return 85;
        if (fn.Contains("(" + deviceName, StringComparison.OrdinalIgnoreCase)) return 75;
        if (fn.Contains(deviceName, StringComparison.OrdinalIgnoreCase)) return 60;
        return 0;
    }

    /// <summary>PnP Device Instance Id (ör. BTHENUM\Dev_AABBCCDDEEFF\...) hedef adresi içeriyor mu.</summary>
    public static bool InstanceIdHasAddress(string? instanceId, ulong address)
    {
        if (string.IsNullOrWhiteSpace(instanceId) || address == 0 || (address >> 48) != 0)
            return false;

        var hex = BudsAddress.FormatCompact(address);
        return instanceId.Contains("DEV_" + hex, StringComparison.OrdinalIgnoreCase)
            || instanceId.Contains("_" + hex, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Ayarlar açılır kutusu için: adında "Buds" geçenler en üste, sonra bağlılar, sonra ada göre.</summary>
    public static List<BudsPairedDevice> SortPairedDevices(IEnumerable<BudsPairedDevice> devices)
    {
        return devices
            .GroupBy(d => d.Address)
            .Select(g => g.OrderByDescending(x => x.Connected).First())
            .OrderByDescending(d => d.Name.Contains("Buds", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(d => d.Connected)
            .ThenBy(d => d.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
