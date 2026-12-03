using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace KutiDock.Tiles;

internal sealed class SearchTile : Tile
{
	public override string Id => "search";

	public SearchTile(Services s, Theme t)
		: base(s, t, card: false)
	{
		SearchTile searchTile = this;
		base.Width = 42.0 * K;
		base.Height = 42.0 * K;
		base.CornerRadius = new CornerRadius(10.0 * K);
		base.Background = Brushes.Transparent;
		Child = Ui.Glyph("M9.5,3A6.5,6.5 0 0,1 16,9.5C16,11.11 15.41,12.59 14.44,13.73L14.71,14H15.5L20.5,19L19,20.5L14,15.5V14.71L13.73,14.44C12.59,15.41 11.11,16 9.5,16A6.5,6.5 0 0,1 3,9.5A6.5,6.5 0 0,1 9.5,3M9.5,5C7,5 5,7 5,9.5C5,12 7,14 9.5,14C12,14 14,12 14,9.5C14,7 12,5 9.5,5Z", t.Fg, 20.0 * K);
		base.ToolTip = "Ara";
		base.MouseEnter += delegate
		{
			searchTile.Background = t.TileHover;
		};
		base.MouseLeave += delegate
		{
			searchTile.Background = Brushes.Transparent;
		};
		OnClick(delegate
		{
			SearchPanel.Toggle(searchTile, searchTile.S.Settings.Edge, searchTile.S.Settings.SearchWithEverything, delegate(bool v)
			{
				searchTile.S.Settings.SearchWithEverything = v;
				try
				{
					searchTile.S.Settings.Save(Path.Combine(Services.DataDir, "ayarlar.json"));
				}
				catch (Exception)
				{
				}
			});
		});
		Ui.PressEffect(this);
	}

	public override void Refresh()
	{
	}
}
