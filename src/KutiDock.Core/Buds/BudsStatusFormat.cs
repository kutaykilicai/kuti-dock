namespace KutiDock.Core.Buds;

public static class BudsStatusFormat
{
	public enum BatteryTier
	{
		Unknown,
		Red,
		Orange,
		Green
	}

	public static BatteryTier GetBatteryTier(int? percent)
	{
		if (percent.HasValue)
		{
			int valueOrDefault = percent.GetValueOrDefault();
			if (valueOrDefault > 10)
			{
				if (valueOrDefault <= 20)
				{
					return BatteryTier.Orange;
				}
				return BatteryTier.Green;
			}
			return BatteryTier.Red;
		}
		return BatteryTier.Unknown;
	}

	public static string? TileBatteryText(BudsStatus status)
	{
		int? batteryLeft = status.BatteryLeft;
		if (batteryLeft.HasValue)
		{
			int valueOrDefault = batteryLeft.GetValueOrDefault();
			batteryLeft = status.BatteryRight;
			if (batteryLeft.HasValue)
			{
				int valueOrDefault2 = batteryLeft.GetValueOrDefault();
				return $"L {valueOrDefault} · R {valueOrDefault2}";
			}
		}
		batteryLeft = status.BatteryLeft;
		if (batteryLeft.HasValue)
		{
			int valueOrDefault3 = batteryLeft.GetValueOrDefault();
			return $"L {valueOrDefault3}";
		}
		batteryLeft = status.BatteryRight;
		if (batteryLeft.HasValue)
		{
			int valueOrDefault4 = batteryLeft.GetValueOrDefault();
			return $"R {valueOrDefault4}";
		}
		return null;
	}

	public static string TileStateText(bool configured, bool found, bool busyConnecting, bool audioConnected, BudsSppState sppState, BudsStatus status)
	{
		if (!configured)
		{
			return "Seçilmedi";
		}
		if (busyConnecting)
		{
			return "Bağlanıyor…";
		}
		if (!found)
		{
			return "Bulunamadı";
		}
		if (!audioConnected)
		{
			return "Bağlı değil";
		}
		if (sppState == BudsSppState.OfficialAppConnected)
		{
			return "Resmi uygulama bağlı";
		}
		return TileBatteryText(status) ?? "Bağlı";
	}

	public static string ChannelStatusText(BudsSppState sppState)
	{
		return sppState switch
		{
			BudsSppState.Connected => "Bağlı", 
			BudsSppState.Connecting => "Denetim kanalı bağlanıyor…", 
			BudsSppState.OfficialAppConnected => "Resmi uygulama bağlı", 
			_ => "Denetim kanalı yok", 
		};
	}

	public static string? PlacementHint(BudsPlacement placement)
	{
		switch (placement)
		{
		case BudsPlacement.InCase:
		case BudsPlacement.InClosedCase:
			return "Kutuda";
		case BudsPlacement.Wearing:
			return "Kulakta";
		case BudsPlacement.NotWearing:
			return "Dışarıda";
		default:
			return null;
		}
	}
}
