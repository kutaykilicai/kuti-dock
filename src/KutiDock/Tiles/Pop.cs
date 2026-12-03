using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal static class Pop
{
	public static Popup Make(FrameworkElement target, UIElement content, DockEdge edge)
	{
		Popup popup = new Popup();
		popup.PlacementTarget = target;
		popup.Placement = Placement(edge);
		popup.StaysOpen = false;
		popup.AllowsTransparency = true;
		popup.PopupAnimation = PopupAnimation.Fade;
		Popup popup2 = popup;
		popup2.VerticalOffset = edge switch
		{
			DockEdge.Ust => 8, 
			DockEdge.Alt => -8, 
			_ => 0, 
		};
		Popup popup3 = popup;
		popup3.HorizontalOffset = edge switch
		{
			DockEdge.Sol => 8, 
			DockEdge.Sag => -8, 
			_ => 0, 
		};
		popup.Child = new Border
		{
			Background = Theme.B("#F21C1C1F"),
			BorderBrush = Theme.B("#33FFFFFF"),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(14.0, 12.0, 14.0, 12.0),
			Child = content,
			MinWidth = 260.0
		};
		Popup p = popup;
		p.Opened += delegate
		{
			Anim.PopIn(p.Child, edge);
		};
		OutsideCloser.Attach(p);
		return p;
	}

	public static PlacementMode Placement(DockEdge edge)
	{
		return edge switch
		{
			DockEdge.Ust => PlacementMode.Bottom, 
			DockEdge.Sol => PlacementMode.Right, 
			DockEdge.Sag => PlacementMode.Left, 
			_ => PlacementMode.Top, 
		};
	}

	public static Border Link(string text, Action a)
	{
		TextBlock child = Ui.Text(text, 12.0, Theme.Accent, FontWeights.SemiBold);
		Border border = new Border();
		border.Child = child;
		border.Cursor = Cursors.Hand;
		border.Background = Brushes.Transparent;
		border.Margin = new Thickness(0.0, 8.0, 14.0, 0.0);
		border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			a();
			e.Handled = true;
		};
		return border;
	}
}
