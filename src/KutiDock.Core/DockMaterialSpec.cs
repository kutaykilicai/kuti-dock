namespace KutiDock.Core;

public sealed record DockMaterialSpec(bool Acrylic, uint AcrylicTintAbgr, (double Offset, uint Argb)[] PlateFillStops, uint HairlineArgb, (double Offset, uint Argb)[] RimStops, uint TileFillArgb, uint TileHoverArgb, uint FgArgb, uint FgDimArgb, uint TrackArgb)
{
	public uint RimTopArgb
	{
		get
		{
			if (RimStops.Length == 0)
			{
				return 0u;
			}
			return RimStops[0].Argb;
		}
	}

	public uint RimBottomArgb
	{
		get
		{
			if (RimStops.Length == 0)
			{
				return 0u;
			}
			return RimStops[^1].Argb;
		}
	}
}
