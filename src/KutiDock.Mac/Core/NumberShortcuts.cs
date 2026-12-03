using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace KutiDock.Mac.Core;

internal sealed class NumberShortcuts : IDisposable
{
	private delegate nint HookProc(int code, nint wParam, nint lParam);

	private struct KBDLLHOOKSTRUCT
	{
		public uint vkCode;

		public uint scanCode;

		public uint flags;

		public uint time;

		public nuint extra;
	}

	private struct INPUT
	{
		public uint type;

		public ushort vk;

		public ushort scan;

		public uint flags;

		public uint time;

		public nuint extra;

		public uint pad1;

		public uint pad2;
	}

	private struct MSG
	{
		public nint hwnd;

		public int message;

		public nint wParam;

		public nint lParam;

		public uint time;

		public int x;

		public int y;
	}

	private const int WH_KEYBOARD_LL = 13;

	private const int WM_KEYDOWN = 256;

	private const int WM_KEYUP = 257;

	private const int WM_SYSKEYDOWN = 260;

	private const int WM_SYSKEYUP = 261;

	private const int VK_SHIFT = 16;

	private const int VK_CONTROL = 17;

	private const int VK_MENU = 18;

	private const int VK_LWIN = 91;

	private const int VK_RWIN = 92;

	private const ushort VK_UNASSIGNED = 232;

	private const int WM_QUIT = 18;

	private readonly HookProc _proc;

	private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

	private readonly Action<int> _pressed;

	private readonly HashSet<uint> _swallowed = new HashSet<uint>();

	private readonly Thread _thread;

	private uint _threadId;

	private nint _hook;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint thread);

	[DllImport("user32.dll")]
	private static extern bool UnhookWindowsHookEx(nint hook);

	[DllImport("user32.dll")]
	private static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int key);

	[DllImport("user32.dll")]
	private static extern uint SendInput(uint count, INPUT[] inputs, int size);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandle(string? name);

	[DllImport("user32.dll")]
	private static extern int GetMessage(out MSG msg, nint hwnd, uint min, uint max);

	[DllImport("user32.dll")]
	private static extern bool PostThreadMessage(uint threadId, int msg, nint wParam, nint lParam);

	[DllImport("kernel32.dll")]
	private static extern uint GetCurrentThreadId();

	public NumberShortcuts(Action<int> pressed)
	{
		NumberShortcuts numberShortcuts = this;
		_pressed = pressed;
		_proc = OnKey;
		ManualResetEventSlim ready = new ManualResetEventSlim();
		_thread = new Thread((ThreadStart)delegate
		{
			numberShortcuts._threadId = GetCurrentThreadId();
			numberShortcuts._hook = SetWindowsHookEx(13, numberShortcuts._proc, GetModuleHandle(null), 0u);
			ready.Set();
			if (numberShortcuts._hook == IntPtr.Zero)
			{
				Log.Info("Win+1…9: keyboard hook not installed");
			}
			else
			{
				MSG msg;
				while (GetMessage(out msg, IntPtr.Zero, 0u, 0u) > 0)
				{
				}
				UnhookWindowsHookEx(numberShortcuts._hook);
				numberShortcuts._hook = IntPtr.Zero;
			}
		})
		{
			IsBackground = true,
			Name = "Kuti Dock Win+number",
			Priority = ThreadPriority.AboveNormal
		};
		_thread.Start();
		ready.Wait(TimeSpan.FromSeconds(2.0));
	}

	private nint OnKey(int code, nint wParam, nint lParam)
	{
		if (code >= 0)
		{
			KBDLLHOOKSTRUCT kBDLLHOOKSTRUCT = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
			if (kBDLLHOOKSTRUCT.vkCode != 232)
			{
				int num = (int)wParam;
				if (num == 256 || num == 260)
				{
					uint vkCode = kBDLLHOOKSTRUCT.vkCode;
					if (vkCode >= 49 && vkCode <= 57 && WinOnly())
					{
						_swallowed.Add(kBDLLHOOKSTRUCT.vkCode);
						SendUnassignedKey();
						int number = (int)(kBDLLHOOKSTRUCT.vkCode - 48);
						_dispatcher.BeginInvoke((Action)delegate
						{
							_pressed(number);
						});
						return 1;
					}
				}
				if ((num == 257 || num == 261) && _swallowed.Remove(kBDLLHOOKSTRUCT.vkCode))
				{
					return 1;
				}
			}
		}
		return CallNextHookEx(_hook, code, wParam, lParam);
	}

	private static bool WinOnly()
	{
		if (((GetAsyncKeyState(91) | GetAsyncKeyState(92)) & 0x8000) != 0 && (GetAsyncKeyState(16) & 0x8000) == 0 && (GetAsyncKeyState(17) & 0x8000) == 0)
		{
			return (GetAsyncKeyState(18) & 0x8000) == 0;
		}
		return false;
	}

	private static void SendUnassignedKey()
	{
		SendInput(2u, new INPUT[2]
		{
			new INPUT
			{
				type = 1u,
				vk = 232
			},
			new INPUT
			{
				type = 1u,
				vk = 232,
				flags = 2u
			}
		}, Marshal.SizeOf<INPUT>());
	}

	public void Dispose()
	{
		if (_threadId != 0)
		{
			PostThreadMessage(_threadId, 18, IntPtr.Zero, IntPtr.Zero);
		}
		_thread.Join(TimeSpan.FromSeconds(1.0));
	}
}
