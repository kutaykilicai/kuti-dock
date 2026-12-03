using System;
using System.Windows.Input;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class Hotkey : IDisposable
{
	private readonly nint _hwnd;

	public int Id { get; }

	public string Text { get; }

	private Hotkey(nint hwnd, int id, string text)
	{
		_hwnd = hwnd;
		Id = id;
		Text = text;
	}

	public static Hotkey? Register(nint hwnd, int id, string? text)
	{
		if (string.IsNullOrWhiteSpace(text))
		{
			return null;
		}
		uint num = 16384u;
		Key result = Key.None;
		string[] array = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach (string text2 in array)
		{
			switch (text2.ToLowerInvariant())
			{
			case "ctrl":
			case "control":
				num |= 2;
				continue;
			case "alt":
				num |= 1;
				continue;
			case "shift":
				num |= 4;
				continue;
			case "win":
				num |= 8;
				continue;
			}
			if (!Enum.TryParse<Key>(text2, ignoreCase: true, out result))
			{
				result = Key.None;
			}
		}
		int num2 = ((result != Key.None) ? KeyInterop.VirtualKeyFromKey(result) : 0);
		if (num2 == 0)
		{
			Log.Info("Invalid shortcut: " + text);
			return null;
		}
		if (!NativeMethods.RegisterHotKey(hwnd, id, num, (uint)num2))
		{
			Log.Info("Shortcut " + text + " is already used by another app");
			return null;
		}
		return new Hotkey(hwnd, id, text);
	}

	public void Dispose()
	{
		NativeMethods.UnregisterHotKey(_hwnd, Id);
	}
}
