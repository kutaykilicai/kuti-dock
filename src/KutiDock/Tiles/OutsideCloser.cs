using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Threading;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal static class OutsideCloser
{
	private sealed class Entry
	{
		public Action Close;

		public FrameworkElement Anchor;
	}

	private delegate nint HookProc(int code, nint w, nint l);

	private static readonly List<Entry> Open = new List<Entry>();

	private static readonly HookProc MouseProc = OnMouse;

	private static readonly HookProc KeyProc = OnKey;

	private static nint _mouse;

	private static nint _key;

	[DllImport("user32.dll", SetLastError = true)]
	private static extern nint SetWindowsHookEx(int id, HookProc proc, nint mod, uint tid);

	[DllImport("user32.dll")]
	private static extern bool UnhookWindowsHookEx(nint h);

	[DllImport("user32.dll")]
	private static extern nint CallNextHookEx(nint h, int code, nint w, nint l);

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern nint GetModuleHandle(string name);

	[DllImport("user32.dll")]
	private static extern nint WindowFromPoint(Native.POINT p);

	[DllImport("user32.dll")]
	private static extern nint GetAncestor(nint h, uint flags);

	public static void Attach(Popup p)
	{
		Entry e = null;
		p.Opened += delegate
		{
			Remove(e);
			e = new Entry
			{
				Close = delegate
				{
					Anim.PopOut(p.Child, delegate
					{
						p.IsOpen = false;
					});
				},
				Anchor = (p.PlacementTarget as FrameworkElement)
			};
			Add(e);
		};
		p.Closed += delegate
		{
			Remove(e);
		};
	}

	public static void Attach(ContextMenu m, DockEdge edge)
	{
		Entry e = null;
		m.Opened += delegate
		{
			Anim.PopIn(m, edge, menu: true);
		};
		m.Opened += delegate
		{
			Remove(e);
			e = new Entry
			{
				Close = delegate
				{
					Anim.PopOut(m, delegate
					{
						m.IsOpen = false;
					});
				},
				Anchor = (m.PlacementTarget as FrameworkElement)
			};
			Add(e);
		};
		m.Closed += delegate
		{
			Remove(e);
		};
	}

	private static void Add(Entry e)
	{
		Open.Add(e);
		if (_mouse == IntPtr.Zero)
		{
			nint moduleHandle = GetModuleHandle(null);
			_mouse = SetWindowsHookEx(14, MouseProc, moduleHandle, 0u);
			_key = SetWindowsHookEx(13, KeyProc, moduleHandle, 0u);
		}
	}

	private static void Remove(Entry e)
	{
		if (e != null && Open.Remove(e) && Open.Count <= 0)
		{
			if (_mouse != IntPtr.Zero)
			{
				UnhookWindowsHookEx(_mouse);
			}
			if (_key != IntPtr.Zero)
			{
				UnhookWindowsHookEx(_key);
			}
			_mouse = (_key = IntPtr.Zero);
		}
	}

	private static nint OnMouse(int code, nint w, nint l)
	{
		try
		{
			if (code >= 0 && OutsideClick.IsPress((int)w) && Open.Count > 0)
			{
				nint ancestor = GetAncestor(WindowFromPoint(new Native.POINT
				{
					X = Marshal.ReadInt32(l),
					Y = Marshal.ReadInt32(l, 4)
				}), 2u);
				bool overOwnPopup = false;
				Native.GetWindowThreadProcessId(ancestor, out var pid);
				if (pid == (uint)Environment.ProcessId)
				{
					overOwnPopup = HwndSource.FromHwnd(ancestor)?.RootVisual?.GetType().Name == "PopupRoot";
				}
				Entry[] array = Open.ToArray();
				foreach (Entry entry in array)
				{
					bool overAnchorDock = entry.Anchor != null && PresentationSource.FromVisual(entry.Anchor) is HwndSource hwndSource && hwndSource.Handle == ancestor;
					if (OutsideClick.Closes((int)w, overOwnPopup, overAnchorDock))
					{
						Later(entry.Close);
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return CallNextHookEx(_mouse, code, w, l);
	}

	private static nint OnKey(int code, nint w, nint l)
	{
		try
		{
			if (code >= 0 && Open.Count > 0 && OutsideClick.IsEscape((int)w, Marshal.ReadInt32(l)))
			{
				Entry[] array = Open.ToArray();
				for (int i = 0; i < array.Length; i++)
				{
					Later(array[i].Close);
				}
			}
		}
		catch (Exception)
		{
		}
		return CallNextHookEx(_key, code, w, l);
	}

	private static void Later(Action a)
	{
		Dispatcher.CurrentDispatcher.BeginInvoke(a, DispatcherPriority.Input);
	}
}
