using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace KutiDock.Tiles;

internal sealed class BatteryTile : Tile
{
	private readonly TextBlock _pct;

	private readonly FrameworkElement _bolt;

	private readonly Border _fill;

	private static readonly Brush Blue = MakeBlue();

	public override string Id => "battery";

	public override bool Wanted => S.HasBattery;

	private static Brush MakeBlue()
	{
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(Color.FromRgb(77, 168, byte.MaxValue), Color.FromRgb(10, 108, 224), 90.0);
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	public BatteryTile(Services s, Theme t)
		: base(s, t, card: false)
	{
		base.Width = 48.0 * K;
		base.CornerRadius = new CornerRadius(14.0 * K);
		base.ClipToBounds = true;
		base.Background = Theme.B("#1F2C3A");
		_fill = new Border
		{
			VerticalAlignment = VerticalAlignment.Bottom,
			Background = Blue
		};
		_pct = Ui.Text("", 14.0 * K, Brushes.White, FontWeights.SemiBold);
		_bolt = Ui.Glyph("M11,0L2,12H9L7,20L17,7H10Z", Brushes.White, 10.0 * K);
		Child = new Grid
		{
			Children = 
			{
				(UIElement)_fill,
				(UIElement)new StackPanel
				{
					Orientation = Orientation.Horizontal,
					HorizontalAlignment = HorizontalAlignment.Center,
					VerticalAlignment = VerticalAlignment.Center,
					Children = 
					{
						(UIElement)_bolt,
						(UIElement)_pct
					}
				}
			}
		};
		OnClick(delegate
		{
			Tile.Run("ms-settings:batterysaver");
		});
		Refresh();
	}

	public override void Refresh()
	{
		int valueOrDefault = S.Battery.GetValueOrDefault();
		_pct.Text = " " + valueOrDefault;
		_bolt.Visibility = ((!S.Charging) ? Visibility.Collapsed : Visibility.Visible);
		_fill.Height = Math.Max(0.0, base.Height * (double)valueOrDefault / 100.0);
		_fill.Background = ((valueOrDefault <= S.Settings.BatteryAlertPercent && !S.Charging) ? Theme.Red : Blue);
		base.ToolTip = $"Pil %{valueOrDefault}" + (S.Charging ? " · şarj oluyor" : "");
	}
}
