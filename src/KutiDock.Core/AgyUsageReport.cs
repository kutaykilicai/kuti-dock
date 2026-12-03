using System;

namespace KutiDock.Core;

public sealed record AgyUsageReport(string GroupName, AgyQuotaBucket? FiveHour, AgyQuotaBucket? Weekly, DateTimeOffset FetchedAtUtc)
{
	public bool HasData
	{
		get
		{
			if ((object)FiveHour == null)
			{
				return (object)Weekly != null;
			}
			return true;
		}
	}

	public bool IsStale(DateTimeOffset now)
	{
		return now - FetchedAtUtc > AgyUsage.StaleAfter;
	}
}
