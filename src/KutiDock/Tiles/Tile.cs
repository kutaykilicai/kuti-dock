using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal abstract class Tile : Border
{
	protected readonly Services S;

	protected readonly Theme T;

	protected readonly double K;

	public abstract string Id { get; }

	public virtual bool Wanted => true;

	protected Tile(Services s, Theme t, bool card = true)
	{
		Tile tile = this;
		S = s;
		T = t;
		K = s.Settings.Scale;
		base.Height = 48.0 * K;
		base.Margin = (DockLayout.Vertical(s.Settings.Edge) ? new Thickness(0.0, 2.0 * K, 0.0, 2.0 * K) : new Thickness(2.0 * K, 0.0, 2.0 * K, 0.0));
		base.VerticalAlignment = VerticalAlignment.Center;
		base.HorizontalAlignment = HorizontalAlignment.Center;
		if (card)
		{
			base.CornerRadius = new CornerRadius(16.0 * K);
			base.Background = t.TileBg;
			base.BorderBrush = t.TileBorder;
			base.BorderThickness = new Thickness(1.0);
			base.Padding = new Thickness(10.0 * K, 0.0, 10.0 * K, 0.0);
			base.MouseEnter += delegate
			{
				tile.Background = t.TileHover;
			};
			base.MouseLeave += delegate
			{
				tile.Background = t.TileBg;
			};
		}
	}

	public abstract void Refresh();

	protected TextBlock Txt(string s, double size, bool dim = false, FontWeight? w = null, double maxW = double.PositiveInfinity)
	{
		return Ui.Text(s, size * K, dim ? T.FgDim : T.Fg, w, maxW * K);
	}

	protected static StackPanel Row(params UIElement[] items)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		foreach (UIElement element in items)
		{
			stackPanel.Children.Add(element);
		}
		return stackPanel;
	}

	protected static StackPanel Col(params UIElement[] items)
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Vertical,
			VerticalAlignment = VerticalAlignment.Center
		};
		foreach (UIElement element in items)
		{
			stackPanel.Children.Add(element);
		}
		return stackPanel;
	}

	protected void OnClick(Action a)
	{
		base.Cursor = Cursors.Hand;
		base.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			a();
			e.Handled = true;
		};
	}

	protected static void Run(string file, string args = null)
	{
		try
		{
			Process.Start(new ProcessStartInfo(file, args ?? "")
			{
				UseShellExecute = true
			});
		}
		catch (Exception)
		{
		}
	}
}
