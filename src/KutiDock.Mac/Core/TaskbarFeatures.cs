using System;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class TaskbarFeatures
{
	private const byte VK_TAB = 9;

	private const byte VK_D = 68;

	private const byte VK_W = 87;

	private const byte VK_S = 83;

	private const byte VK_I = 73;

	private const byte VK_SPACE = 32;

	private const byte VK_SHIFT = 16;

	public static void TaskView()
	{
		Press(91, 9);
	}

	public static void ShowDesktop()
	{
		Press(91, 68);
	}

	public static void Widgets()
	{
		Press(91, 87);
	}

	public static void Search()
	{
		Press(91, 83);
	}

	public static void Snip()
	{
		Press(91, 16, 83);
	}

	public static void Settings()
	{
		Press(91, 73);
	}

	public static void NextInputLanguage()
	{
		Press(91, 32);
	}

	private static void Press(params byte[] keys)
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
