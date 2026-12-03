using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal abstract class AcrylicWindow : Window
{
	private readonly bool _rounded;

	private RECT _bounds;

	public nint Handle { get; private set; }

	protected virtual uint AcrylicFallbackTintAbgr
	{
		get
		{
			if (!Theme.IsDark)
			{
				return 3505780730u;
			}
			return 3457423394u;
		}
	}

	protected AcrylicWindow(bool rounded)
	{
		_rounded = rounded;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.Topmost = true;
		base.ResizeMode = ResizeMode.NoResize;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Left = -32000.0;
		base.Top = -32000.0;
		base.Width = 10.0;
		base.Height = 10.0;
		base.Background = Brushes.Transparent;
		WindowChrome.SetWindowChrome(this, new WindowChrome
		{
			CaptionHeight = 0.0,
			GlassFrameThickness = new Thickness(-1.0),
			ResizeBorderThickness = new Thickness(0.0),
			CornerRadius = new CornerRadius(0.0),
			UseAeroCaptionButtons = false
		});
	}

	public void SetBounds(RECT r)
	{
		if (Handle != IntPtr.Zero && !r.Equals(_bounds))
		{
			_bounds = r;
			NativeMethods.SetWindowPos(Handle, IntPtr.Zero, r.Left, r.Top, Math.Max(1, r.Width), Math.Max(1, r.Height), 532u);
		}
	}

	public void Reactivate()
	{
		if (Handle != IntPtr.Zero)
		{
			NativeMethods.SendMessage(Handle, 134, 1, IntPtr.Zero);
		}
	}

	protected override void OnSourceInitialized(EventArgs e)
	{
		base.OnSourceInitialized(e);
		Handle = new WindowInteropHelper(this).Handle;
		base.DpiChanged += delegate
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				RECT bounds = _bounds;
				_bounds = default(RECT);
				if (bounds.Width > 0)
				{
					SetBounds(bounds);
				}
			});
		};
		NativeMethods.MakeToolWindow(Handle);
		long num = NativeMethods.GetWindowLongPtr(Handle, -16);
		NativeMethods.SetWindowLongPtr(Handle, -16, (nint)(num & -720897));
		HwndSource hwndSource = HwndSource.FromHwnd(Handle);
		hwndSource.CompositionTarget.BackgroundColor = Colors.Transparent;
		hwndSource.AddHook(AcrylicWndProc);
		MARGINS margins = new MARGINS
		{
			Left = -1,
			Right = -1,
			Top = -1,
			Bottom = -1
		};
		NativeMethods.DwmExtendFrameIntoClientArea(Handle, ref margins);
		int value = ((!_rounded) ? 1 : 2);
		NativeMethods.DwmSetWindowAttribute(Handle, 33, ref value, 4);
		ApplyTheme();
	}

	protected override void OnContentRendered(EventArgs e)
	{
		base.OnContentRendered(e);
		NativeMethods.SendMessage(Handle, 134, 1, IntPtr.Zero);
	}

	protected void ApplyGlassTheme(int border)
	{
		if (Handle == IntPtr.Zero)
		{
			return;
		}
		int value = (Theme.IsDark ? 1 : 0);
		NativeMethods.DwmSetWindowAttribute(Handle, 20, ref value, 4);
		NativeMethods.DwmSetWindowAttribute(Handle, 34, ref border, 4);
		if (Theme.TransparencyEnabled)
		{
			if (GlassInterop.SetSystemBackdrop(Handle, 3) != 0)
			{
				GlassInterop.SetBlur(Handle, on: true, AcrylicFallbackTintAbgr);
			}
			else
			{
				GlassInterop.SetBlur(Handle, on: false);
			}
		}
		else
		{
			GlassInterop.SetSystemBackdrop(Handle, 1);
			GlassInterop.SetBlur(Handle, on: false);
		}
	}

	public abstract void ApplyTheme();

	private nint AcrylicWndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		switch (msg)
		{
		case 33:
			handled = true;
			return 3;
		case 134:
			if (wParam == IntPtr.Zero)
			{
				handled = true;
				return NativeMethods.DefWindowProc(hwnd, msg, 1, lParam);
			}
			break;
		case 70:
			handled = true;
			return IntPtr.Zero;
		case 36:
		{
			MINMAXINFO structure = Marshal.PtrToStructure<MINMAXINFO>(lParam);
			structure.ptMinTrackSize = new POINT
			{
				X = 1,
				Y = 1
			};
			Marshal.StructureToPtr(structure, lParam, fDeleteOld: false);
			handled = true;
			return IntPtr.Zero;
		}
		}
		return IntPtr.Zero;
	}
}
