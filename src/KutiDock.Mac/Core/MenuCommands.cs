using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class MenuCommands
{
	private struct GUITHREADINFO
	{
		public int cbSize;

		public uint flags;

		public nint hwndActive;

		public nint hwndFocus;

		public nint hwndCapture;

		public nint hwndMenuOwner;

		public nint hwndMoveSize;

		public nint hwndCaret;

		public RECT rcCaret;
	}

	private struct KEYBDINPUT
	{
		public ushort wVk;

		public ushort wScan;

		public uint dwFlags;

		public uint time;

		public nint dwExtraInfo;
	}

	private struct MOUSEINPUT
	{
		public int dx;

		public int dy;

		public uint mouseData;

		public uint dwFlags;

		public uint time;

		public nint dwExtraInfo;
	}

	[StructLayout(LayoutKind.Explicit)]
	private struct InputUnion
	{
		[FieldOffset(0)]
		public KEYBDINPUT ki;

		[FieldOffset(0)]
		public MOUSEINPUT mi;
	}

	private struct INPUT
	{
		public uint type;

		public InputUnion u;
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode)]
	private static extern int SHParseDisplayName(string name, nint bindingContext, out nint pidl, uint sfgaoIn, out uint sfgaoOut);

	[DllImport("shell32.dll")]
	private static extern int SHOpenFolderAndSelectItems(nint pidlFolder, uint cidl, nint[]? apidl, uint flags);

	[DllImport("ole32.dll")]
	private static extern void CoTaskMemFree(nint p);

	public static bool Reveal(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			Log.Info("Reveal: no path");
			return false;
		}
		try
		{
			if (Directory.Exists(path))
			{
				Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"")
				{
					UseShellExecute = true
				})?.Dispose();
				return true;
			}
			if (!File.Exists(path))
			{
				Log.Info("Reveal: not found " + path);
				return false;
			}
			nint pidl;
			uint sfgaoOut;
			int num = SHParseDisplayName(path, IntPtr.Zero, out pidl, 0u, out sfgaoOut);
			if (num == 0 && pidl != IntPtr.Zero)
			{
				try
				{
					num = SHOpenFolderAndSelectItems(pidl, 0u, null, 0u);
					if (num == 0)
					{
						Log.Info("Reveal: selected " + path);
						return true;
					}
				}
				finally
				{
					CoTaskMemFree(pidl);
				}
			}
			Log.Info($"Reveal: shell call failed (0x{num:X8}), falling back to explorer /select");
			Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"")
			{
				UseShellExecute = true
			})?.Dispose();
			return true;
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Reveal");
			return false;
		}
	}

	public static AboutInfo About(nint hwnd, string appName)
	{
		string text = null;
		string aumid = null;
		int? num = null;
		try
		{
			if (hwnd != IntPtr.Zero && IsWindow(hwnd))
			{
				AppIdentity appIdentity = AppIdentity.FromWindow(hwnd, NativeMethods.GetClassName(hwnd));
				text = appIdentity.ExePath;
				aumid = appIdentity.Aumid;
				NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
				num = (int)processId;
				if (text == null && num > 0)
				{
					try
					{
						using Process process = Process.GetProcessById(num.Value);
						text = process.MainModule?.FileName;
					}
					catch (Exception)
					{
					}
				}
			}
		}
		catch (Exception ex2)
		{
			Log.Error(ex2, "About: identity");
		}
		string version = null;
		string publisher = null;
		string description = null;
		if (text != null && File.Exists(text))
		{
			try
			{
				FileVersionInfo versionInfo = FileVersionInfo.GetVersionInfo(text);
				version = FirstText(versionInfo.ProductVersion, versionInfo.FileVersion);
				publisher = FirstText(versionInfo.CompanyName);
				description = FirstText(versionInfo.FileDescription);
			}
			catch (Exception)
			{
			}
		}
		bool elevated = text == null && num > 0 && num != Environment.ProcessId && !CanQuery(num.Value);
		return new AboutInfo(AboutInfo.DisplayName(appName, text, null), version, publisher, description, text, aumid, num, elevated);
	}

	private static string? FirstText(params string?[] values)
	{
		return values.FirstOrDefault((string v) => !string.IsNullOrWhiteSpace(v));
	}

	private static bool CanQuery(int pid)
	{
		nint num = NativeMethods.OpenProcess(4096u, inherit: false, (uint)pid);
		if (num == IntPtr.Zero)
		{
			return false;
		}
		NativeMethods.CloseHandle(num);
		return true;
	}

	[DllImport("user32.dll")]
	private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);

	[DllImport("user32.dll")]
	private static extern nint SendMessageTimeout(nint h, uint msg, nint w, nint l, uint flags, uint timeout, out nint result);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(nint h);

	[DllImport("user32.dll")]
	private static extern nint GetAncestor(nint h, uint flags);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint SendInput(uint n, INPUT[] inputs, int size);

	public static nint FocusedControl(nint top)
	{
		if (top == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		uint processId;
		uint windowThreadProcessId = NativeMethods.GetWindowThreadProcessId(top, out processId);
		GUITHREADINFO info = new GUITHREADINFO
		{
			cbSize = Marshal.SizeOf<GUITHREADINFO>()
		};
		if (!GetGUIThreadInfo(windowThreadProcessId, ref info) || info.hwndFocus == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		return info.hwndFocus;
	}

	public static async Task<bool> SendShortcutAsync(nint target, string? shortcut, bool desktop)
	{
		ushort[] vks = Shortcut.VirtualKeys(shortcut);
		if (vks == null)
		{
			Log.Info("Shortcut '" + shortcut + "': not understood");
			return false;
		}
		nint front = NativeMethods.GetForegroundWindow();
		if (!desktop && target != IntPtr.Zero)
		{
			if (!IsWindow(target))
			{
				Log.Info("Shortcut " + shortcut + ": target window is gone");
				return false;
			}
			WindowActions.Activate(target);
			int waited = 0;
			while (true)
			{
				front = NativeMethods.GetForegroundWindow();
				if (MenuActions.ReadyToSend(front == target || (front != IntPtr.Zero && GetAncestor(front, 3u) == target), waited))
				{
					break;
				}
				await Task.Delay(20);
				waited += 20;
			}
			await Task.Delay(40);
			front = NativeMethods.GetForegroundWindow();
		}
		uint num = MenuActions.EditMessage(shortcut);
		if (num != 0)
		{
			nint num2 = FocusedControl((front != IntPtr.Zero) ? front : target);
			string text = ((num2 != IntPtr.Zero) ? NativeMethods.GetClassName(num2) : "");
			if (num2 != IntPtr.Zero && MenuActions.UnderstandsEditMessages(text))
			{
				nint zero = IntPtr.Zero;
				nint l = IntPtr.Zero;
				if (num == 177)
				{
					l = new IntPtr(-1);
				}
				nint result;
				bool flag = SendMessageTimeout(num2, num, zero, l, 2u, 800u, out result) != IntPtr.Zero;
				Log.Info($"Shortcut {shortcut}: sent to the {text} control directly ({(flag ? "ok" : "no answer")})");
				if (flag)
				{
					return true;
				}
			}
		}
		int main = vks.Length - 1;
		for (int i = 0; i < main; i++)
		{
			Press(vks[i], up: false);
		}
		if (main > 0)
		{
			await Task.Delay(12);
		}
		Press(vks[main], up: false);
		await Task.Delay(12);
		Press(vks[main], up: true);
		for (int num3 = main - 1; num3 >= 0; num3--)
		{
			Press(vks[num3], up: true);
		}
		Log.Info("Shortcut " + shortcut + ": keys sent to " + NativeMethods.GetClassName(front));
		return true;
	}

	private static void Press(ushort vk, bool up)
	{
		SendInput(1u, new INPUT[1]
		{
			new INPUT
			{
				type = 1u,
				u = new InputUnion
				{
					ki = new KEYBDINPUT
					{
						wVk = vk,
						dwFlags = ((uint)(up ? 2 : 0) | (Shortcut.Extended(vk) ? 1u : 0u))
					}
				}
			}
		}, Marshal.SizeOf<INPUT>());
	}
}
