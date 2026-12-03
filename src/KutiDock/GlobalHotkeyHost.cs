using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using KutiDock.Core;

namespace KutiDock;

internal sealed class GlobalHotkeyHost : IDisposable
{
	private const int WM_HOTKEY = 786;

	private const int HotkeyId = 6145;

	private const uint MOD_ALT = 1u;

	private const uint MOD_CONTROL = 2u;

	private const uint MOD_NOREPEAT = 16384u;

	private const uint VK_SPACE = 32u;

	private readonly HwndSource _sink;

	private bool _disposed;

	public bool Registered { get; private set; }

	public string ActiveHotkey { get; private set; } = "Alt+Space";

	public string LastError { get; private set; }

	public event Action Pressed;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool RegisterHotKey(nint hWnd, int id, uint fsModifiers, uint vk);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern bool UnregisterHotKey(nint hWnd, int id);

	public GlobalHotkeyHost(string hotkey)
	{
		_sink = new HwndSource(new HwndSourceParameters("KutiDockCommandPaletteHotkey")
		{
			ParentWindow = new IntPtr(-3),
			WindowStyle = 0
		});
		_sink.AddHook(WndProc);
		Register(hotkey);
	}

	public bool Register(string hotkey)
	{
		if (_disposed)
		{
			return false;
		}
		if (Registered)
		{
			try
			{
				UnregisterHotKey(_sink.Handle, 6145);
			}
			catch (Exception)
			{
			}
			Registered = false;
		}
		string text = (ActiveHotkey = CommandPalette.NormalizeHotkey(hotkey));
		uint fsModifiers = (uint)(((!(text == "Ctrl+Space")) ? 1 : 2) | 0x4000);
		if (RegisterHotKey(_sink.Handle, 6145, fsModifiers, 32u))
		{
			Registered = true;
			LastError = null;
			return true;
		}
		int lastWin32Error = Marshal.GetLastWin32Error();
		LastError = $"{text} kaydedilemedi (hata {lastWin32Error}); Ayarlar'dan alternatif kısayol (Ctrl+Space) seçilebilir.";
		LogFailure(LastError);
		return false;
	}

	private nint WndProc(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
	{
		if (msg == 786 && ((IntPtr)wParam).ToInt32() == 6145)
		{
			handled = true;
			this.Pressed?.Invoke();
		}
		return IntPtr.Zero;
	}

	private static void LogFailure(string message)
	{
		try
		{
			Directory.CreateDirectory(Services.DataDir);
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Komut paleti: {message}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	public void Dispose()
	{
		if (_disposed)
		{
			return;
		}
		_disposed = true;
		if (Registered)
		{
			try
			{
				UnregisterHotKey(_sink.Handle, 6145);
			}
			catch (Exception)
			{
			}
			Registered = false;
		}
		try
		{
			_sink.RemoveHook(WndProc);
		}
		catch (Exception)
		{
		}
		try
		{
			_sink.Dispose();
		}
		catch (Exception)
		{
		}
	}
}
