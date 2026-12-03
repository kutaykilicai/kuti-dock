using System;
using System.Globalization;

namespace KutiDock.Core;

public sealed record OwnedEverything(int Pid, DateTime StartUtc)
{
	public string Serialize()
	{
		return Pid.ToString(CultureInfo.InvariantCulture) + "|" + StartUtc.Ticks.ToString(CultureInfo.InvariantCulture);
	}

	public static OwnedEverything? Parse(string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		string[] array = text.Trim().Split('|');
		if (array.Length != 2)
		{
			return null;
		}
		if (!int.TryParse(array[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0)
		{
			return null;
		}
		if (!long.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2) || result2 <= 0)
		{
			return null;
		}
		return new OwnedEverything(result, new DateTime(result2, DateTimeKind.Utc));
	}
}
