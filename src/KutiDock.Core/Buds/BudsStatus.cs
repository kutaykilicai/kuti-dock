using System.Runtime.CompilerServices;

namespace KutiDock.Core.Buds;

public sealed record BudsStatus(int? BatteryLeft, int? BatteryRight, int? BatteryCase, BudsPlacement PlacementLeft, BudsPlacement PlacementRight, BudsNoiseMode? NoiseMode)
{
	public static readonly BudsStatus Empty = new BudsStatus(null, null, null, BudsPlacement.Unknown, BudsPlacement.Unknown, null);

	[CompilerGenerated]
	private BudsStatus(BudsStatus original)
	{
		BatteryLeft = original.BatteryLeft;
		BatteryRight = original.BatteryRight;
		BatteryCase = original.BatteryCase;
		PlacementLeft = original.PlacementLeft;
		PlacementRight = original.PlacementRight;
		NoiseMode = original.NoiseMode;
	}
}
