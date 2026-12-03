namespace KutiDock.Core;

public static class ZoomLayerPolicy
{
	public static bool LayerAllowed(bool dockVisible, bool dockHiding, double dockOpacity)
	{
		if (dockVisible && !dockHiding)
		{
			return dockOpacity >= 0.98;
		}
		return false;
	}

	public static bool Magnify(bool mouseOver, bool setting, bool dragging, bool layerAllowed)
	{
		return mouseOver && setting && !dragging && layerAllowed;
	}

	public static bool KeepLayer(bool lifted, bool layerAllowed, bool drawn)
	{
		return lifted && layerAllowed && drawn;
	}
}
