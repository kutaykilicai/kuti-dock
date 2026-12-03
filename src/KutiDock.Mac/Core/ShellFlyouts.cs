using System;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class ShellFlyouts
{
	private const byte VK_A = 65;

	private const byte VK_N = 78;

	public static void QuickSettings()
	{
		PressKeys(91, 65);
	}

	public static void NotificationCenter()
	{
		PressKeys(91, 78);
	}

	private static void PressKeys(params byte[] keys)
	{
		for (int i = 0; i < keys.Length; i++)
		{
			NativeMethods.keybd_event(keys[i], 0, 0u, UIntPtr.Zero);
		}
		for (int num = keys.Length - 1; num >= 0; num--)
		{
			NativeMethods.keybd_event(keys[num], 0, 2u, UIntPtr.Zero);
		}
	}
}
