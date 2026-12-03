using System.Windows;
using System.Windows.Media;

namespace KutiDock.Tiles;

internal sealed class StartTile : Tile
{
	public override string Id => "start";

	public StartTile(Services s, Theme t)
		: base(s, t, card: false)
	{
		StartTile startTile = this;
		base.Width = 42.0 * K;
		base.Height = 42.0 * K;
		base.CornerRadius = new CornerRadius(10.0 * K);
		base.Background = Brushes.Transparent;
		Child = Ui.Glyph("M0,0H9V9H0Z M11,0H20V9H11Z M0,11H9V20H0Z M11,11H20V20H11Z", Theme.Accent, 22.0 * K);
		base.ToolTip = "Başlat";
		base.MouseEnter += delegate
		{
			startTile.Background = t.TileHover;
		};
		base.MouseLeave += delegate
		{
			startTile.Background = Brushes.Transparent;
		};
		FrameworkElement glyph = (FrameworkElement)Child;
		OnClick(delegate
		{
			Anim.Hop(glyph, s.Settings.Edge, 6.0 * startTile.K);
			TaskbarRemover.OpenStart();
		});
		Ui.PressEffect(this);
	}

	public override void Refresh()
	{
	}
}
