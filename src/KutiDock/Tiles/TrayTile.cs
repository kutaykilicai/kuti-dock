using System.Windows;

namespace KutiDock.Tiles;

internal sealed class TrayTile : Tile
{
	public override string Id => "tray";

	public TrayTile(Services s, Theme t)
		: base(s, t)
	{
		base.Width = 50.0 * K;
		base.Padding = new Thickness(0.0);
		Child = Ui.Glyph("M2,9L8,3L14,9L12.6,10.4L8,5.8L3.4,10.4Z", t.FgDim, 12.0 * K);
		base.ToolTip = "Gizli simgeler";
		OnClick(delegate
		{
			Native.PressKeys(91, 66);
			Native.PressKeys(13);
		});
		Ui.PressEffect(this);
	}

	public override void Refresh()
	{
	}
}
