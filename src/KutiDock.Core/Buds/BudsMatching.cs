using System;
using System.Collections.Generic;
using System.Linq;

namespace KutiDock.Core.Buds;

public static class BudsMatching
{
	public static IReadOnlyList<AudioDeviceGroup> GroupByContainer(IEnumerable<AudioEndpointInfo> endpoints)
	{
		List<AudioDeviceGroup> list = new List<AudioDeviceGroup>();
		foreach (IGrouping<Guid, AudioEndpointInfo> item in from e in endpoints
			where e.ContainerId != Guid.Empty
			group e by e.ContainerId)
		{
			List<AudioEndpointInfo> list2 = item.ToList();
			list.Add(new AudioDeviceGroup(item.Key, list2, list2.Any((AudioEndpointInfo x) => x.Active)));
		}
		return list;
	}

	public static IReadOnlyList<AudioEndpointInfo> FindTargetEndpoints(IEnumerable<AudioEndpointInfo> endpoints, Guid? knownContainerId, string? deviceName)
	{
		List<AudioEndpointInfo> list = endpoints.ToList();
		if (list.Count == 0)
		{
			return Array.Empty<AudioEndpointInfo>();
		}
		IReadOnlyList<AudioDeviceGroup> source = GroupByContainer(list);
		if (knownContainerId.HasValue)
		{
			Guid cid = knownContainerId.GetValueOrDefault();
			if (cid != Guid.Empty)
			{
				AudioDeviceGroup audioDeviceGroup = source.FirstOrDefault((AudioDeviceGroup g) => g.ContainerId == cid);
				if (audioDeviceGroup != null)
				{
					return audioDeviceGroup.Endpoints;
				}
			}
		}
		if (string.IsNullOrWhiteSpace(deviceName))
		{
			return Array.Empty<AudioEndpointInfo>();
		}
		string needle = deviceName.Trim();
		List<(AudioEndpointInfo, int)> list2 = (from e in list
			select (Endpoint: e, Score: NameMatchScore(e.FriendlyName, needle)) into x
			where x.Score > 0
			orderby x.Score descending, x.Endpoint.Active descending
			select x).ToList();
		if (list2.Count == 0)
		{
			return Array.Empty<AudioEndpointInfo>();
		}
		AudioEndpointInfo best = list2[0].Item1;
		if (best.ContainerId != Guid.Empty)
		{
			AudioDeviceGroup audioDeviceGroup2 = source.FirstOrDefault((AudioDeviceGroup g) => g.ContainerId == best.ContainerId);
			if (audioDeviceGroup2 != null)
			{
				return audioDeviceGroup2.Endpoints;
			}
		}
		return list2.Select<(AudioEndpointInfo, int), AudioEndpointInfo>(((AudioEndpointInfo Endpoint, int Score) x) => x.Endpoint).ToList();
	}

	private static int NameMatchScore(string friendlyName, string deviceName)
	{
		if (string.IsNullOrWhiteSpace(friendlyName))
		{
			return 0;
		}
		string text = friendlyName.Trim();
		if (text.Equals(deviceName, StringComparison.OrdinalIgnoreCase))
		{
			return 100;
		}
		if (text.StartsWith(deviceName, StringComparison.OrdinalIgnoreCase))
		{
			return 90;
		}
		if (text.Contains("(" + deviceName + ")", StringComparison.OrdinalIgnoreCase))
		{
			return 85;
		}
		if (text.Contains("(" + deviceName, StringComparison.OrdinalIgnoreCase))
		{
			return 75;
		}
		if (text.Contains(deviceName, StringComparison.OrdinalIgnoreCase))
		{
			return 60;
		}
		return 0;
	}

	public static bool InstanceIdHasAddress(string? instanceId, ulong address)
	{
		if (string.IsNullOrWhiteSpace(instanceId) || address == 0L || address >> 48 != 0L)
		{
			return false;
		}
		string text = BudsAddress.FormatCompact(address);
		if (!instanceId.Contains("DEV_" + text, StringComparison.OrdinalIgnoreCase))
		{
			return instanceId.Contains("_" + text, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static List<BudsPairedDevice> SortPairedDevices(IEnumerable<BudsPairedDevice> devices)
	{
		return (from d in devices
			group d by d.Address into g
			select g.OrderByDescending((BudsPairedDevice x) => x.Connected).First() into d
			orderby d.Name.Contains("Buds", StringComparison.OrdinalIgnoreCase) descending, d.Connected descending
			select d).ThenBy<BudsPairedDevice, string>((BudsPairedDevice d) => d.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
	}
}
