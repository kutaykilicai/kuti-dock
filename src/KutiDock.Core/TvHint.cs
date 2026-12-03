using System.Runtime.CompilerServices;
using System.Text.Json;

namespace KutiDock.Core;

public sealed record TvHint(string? FriendlyName, string? DevicePathContains)
{
	public static readonly TvHint None = new TvHint(null, null);

	public static TvHint Parse(string? json)
	{
		if (string.IsNullOrWhiteSpace(json))
		{
			return None;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			JsonElement root = jsonDocument.RootElement;
			return new TvHint(Str("friendlyName"), Str("devicePathContains"));
			string? Str(string name)
			{
				if (!root.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
				{
					return null;
				}
				return value.GetString();
			}
		}
		catch (JsonException)
		{
			return None;
		}
	}

	[CompilerGenerated]
	private TvHint(TvHint original)
	{
		FriendlyName = original.FriendlyName;
		DevicePathContains = original.DevicePathContains;
	}
}
