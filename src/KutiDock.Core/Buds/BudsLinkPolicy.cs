using System;

namespace KutiDock.Core.Buds;

public static class BudsLinkPolicy
{
	public const int ImmediateRemoteClose = 0;

	public const int WsaEacces = 10013;

	public const int WsaEaddrInUse = 10048;

	public const int WsaEconnAborted = 10053;

	public const int WsaEconnReset = 10054;

	public const int WsaEtimedOut = 10060;

	public const int WsaEconnRefused = 10061;

	private static readonly string[] OfficialAppTokens = new string[3] { "GalaxyBudsClient", "GalaxyBuds", "Galaxy Buds" };

	public static bool IsOfficialAppProcessName(string? processName)
	{
		if (string.IsNullOrWhiteSpace(processName))
		{
			return false;
		}
		string[] officialAppTokens = OfficialAppTokens;
		foreach (string value in officialAppTokens)
		{
			if (processName.Contains(value, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	public static BudsSppState Classify(int wsaError, bool officialAppRunning)
	{
		if (officialAppRunning && IsContentionError(wsaError))
		{
			return BudsSppState.OfficialAppConnected;
		}
		return BudsSppState.ControlUnavailable;
	}

	private static bool IsContentionError(int wsaError)
	{
		switch (wsaError)
		{
		case 0:
		case 10013:
		case 10048:
		case 10053:
		case 10054:
		case 10060:
		case 10061:
			return true;
		default:
			return false;
		}
	}

	public static TimeSpan RetryDelay(BudsSppState state, int consecutiveFailures)
	{
		if (state == BudsSppState.OfficialAppConnected)
		{
			return TimeSpan.FromSeconds(30.0);
		}
		int num = Math.Clamp(consecutiveFailures, 0, 3);
		return TimeSpan.FromSeconds(Math.Min(5 << num, 30));
	}
}
