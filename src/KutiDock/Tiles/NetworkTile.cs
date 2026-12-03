using System.Windows;
using System.Windows.Controls;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class NetworkTile : Tile
{
	private readonly TextBlock _d;

	private readonly TextBlock _u;

	private readonly Spark _spark;

	public override string Id => "network";

	public NetworkTile(Services s, Theme t)
		: base(s, t)
	{
		_d = Txt("", 11.0, dim: false, FontWeights.SemiBold);
		_u = Txt("", 10.0, dim: true);
		StackPanel stackPanel = Tile.Row(Ui.Glyph("M8,0H12V12H17L10,20L3,12H8Z", Theme.Accent, 9.0 * K), _d);
		_d.Margin = new Thickness(4.0 * K, 0.0, 0.0, 0.0);
		StackPanel stackPanel2 = Tile.Row(Ui.Glyph("M8,20H12V8H17L10,0L3,8H8Z", t.FgDim, 9.0 * K), _u);
		_u.Margin = new Thickness(4.0 * K, 0.0, 0.0, 0.0);
		StackPanel stackPanel3 = Tile.Col(stackPanel, stackPanel2);
		stackPanel3.Width = 74.0 * K;
		_spark = new Spark
		{
			Width = 56.0 * K,
			Height = 24.0 * K,
			Margin = new Thickness(6.0 * K, 0.0, 0.0, 0.0)
		};
		Child = Tile.Row(stackPanel3, _spark);
		OnClick(delegate
		{
			Tile.Run("ms-settings:network-status");
		});
	}

	public override void Refresh()
	{
		_d.Text = Format.Rate(S.Down);
		_u.Text = Format.Rate(S.Up);
		_spark.Values = S.DownHistory.ToArray();
		_spark.InvalidateVisual();
	}
}
