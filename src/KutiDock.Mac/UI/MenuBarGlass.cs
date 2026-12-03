using System;
using System.Windows.Controls;
using System.Windows.Media;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class MenuBarGlass : AcrylicWindow
{
	private readonly Border _tint = new Border();

	private bool _visible = true;

	protected override uint AcrylicFallbackTintAbgr => MenuBarGlassTheme.CurrentSpec().FallbackAcrylicTintAbgr;

	public MenuBarGlass()
		: base(rounded: false)
	{
		base.Title = "Kuti Dock Menu Bar Glass";
		base.Content = _tint;
	}

	public override void ApplyTheme()
	{
		ApplyGlassTheme(-2);
		MenuBarGlassSpec menuBarGlassSpec = MenuBarGlassTheme.CurrentSpec();
		SolidColorBrush background = MenuBarGlassTheme.FrozenBrush(menuBarGlassSpec.Acrylic ? menuBarGlassSpec.GlassTintArgb : menuBarGlassSpec.OpaqueFillArgb);
		_tint.Background = background;
		base.Background = background;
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
