using System;
using System.Windows.Controls;
using System.Windows.Media;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class BackdropWindow : AcrylicWindow
{
	private readonly Border _tint = new Border();

	private readonly Glass.LiquidGlassLayer _glass;

	private bool _visible = true;

	public BackdropWindow()
		: base(rounded: true)
	{
		base.Title = "Kuti Dock Backdrop";
		_glass = new Glass.LiquidGlassLayer(this, isMenuBar: false);
		Grid grid = new Grid();
		grid.Children.Add(_glass);
		grid.Children.Add(_tint);
		base.Content = grid;
	}

	public void ApplyGlass(LiquidGlassPreset? preset, int intensity)
	{
		_glass.Apply(preset, intensity, Theme.IsDark);
	}

	public override void ApplyTheme()
	{
		ApplyGlassTheme(Theme.IsDark ? 5526612 : 14079702);
		_tint.Background = new SolidColorBrush(Theme.IsDark ? Color.FromArgb(38, 16, 16, 16) : Color.FromArgb(51, byte.MaxValue, byte.MaxValue, byte.MaxValue));
	}

	public void SetVisible(bool visible)
	{
		if (base.Handle != IntPtr.Zero && visible != _visible)
		{
			_visible = visible;
			NativeMethods.ShowWindow(base.Handle, visible ? 4 : 0);
		}
	}
}
