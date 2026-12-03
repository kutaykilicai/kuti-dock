using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;

namespace KutiDock.Mac.UI;

internal sealed class AppMenus
{
	public enum Source
	{
		Generic,
		Win32,
		Automation
	}

	private struct MENUITEMINFO
	{
		public uint cbSize;

		public uint fMask;

		public uint fType;

		public uint fState;

		public uint wID;

		public nint hSubMenu;

		public nint hbmpChecked;

		public nint hbmpUnchecked;

		public nint dwItemData;

		public nint dwTypeData;

		public uint cch;

		public nint hbmpItem;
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

	private delegate bool EnumProc(nint h, nint l);

	public static Action<ContextMenu>? Decorate;

	private readonly bool _desktop;

	private List<string> _titles = new List<string>();

	private List<MenuSpec> _generic = new List<MenuSpec>();

	private nint _hmenu;

	private List<AutomationElement> _uia = new List<AutomationElement>();

	private const uint WM_COMMAND = 273u;

	private const uint WM_SYSCOMMAND = 274u;

	private const uint WM_INITMENUPOPUP = 279u;

	private const uint SMTO_ABORTIFHUNG = 2u;

	private const uint SC_MAXIMIZE = 61488u;

	private const uint SC_RESTORE = 61728u;

	private const uint MF_BYPOSITION = 1024u;

	private const uint MIIM_STATE = 1u;

	private const uint MIIM_ID = 2u;

	private const uint MIIM_SUBMENU = 4u;

	private const uint MIIM_FTYPE = 256u;

	private const uint MFT_SEPARATOR = 2048u;

	private const uint MFS_GRAYED = 3u;

	private const uint MFS_DISABLED = 3u;

	private const uint MFS_CHECKED = 8u;

	public nint Target { get; }

	public string AppName { get; }

	public Source Kind { get; private set; }

	public IReadOnlyList<string> Titles => _titles;

	public event Action? TitlesChanged;

	public AppMenus(nint target, string appName, string className, bool desktop)
	{
		AppMenus appMenus = this;
		Target = target;
		AppName = appName;
		_desktop = desktop;
		_generic = GenericMenus.For(appName, desktop, className == "CabinetWClass");
		_titles = _generic.Select((MenuSpec m) => m.Title).ToList();
		if (desktop || target == IntPtr.Zero)
		{
			return;
		}
		_hmenu = GetMenu(target);
		if (_hmenu != IntPtr.Zero && GetMenuItemCount(_hmenu) > 0)
		{
			List<string> list = new List<string>();
			for (int num = 0; num < GetMenuItemCount(_hmenu); num++)
			{
				list.Add(GenericMenus.SplitWin32(ItemText(_hmenu, num)).Text.Replace("_", ""));
			}
			if (list.Any((string s) => s.Length > 0))
			{
				Kind = Source.Win32;
				_titles = list;
				return;
			}
			_hmenu = IntPtr.Zero;
		}
		bool flag = className.StartsWith("Chrome_WidgetWin");
		if (!flag)
		{
			bool flag2;
			switch (className)
			{
			case "ApplicationFrameWindow":
			case "CabinetWClass":
			case "MozillaWindowClass":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		if (flag)
		{
			return;
		}
		Dispatcher ui = Dispatcher.CurrentDispatcher;
		Task.Run(delegate
		{
			List<(AutomationElement El, string Name)> items = FindAutomationMenu(target);
			if (items.Count != 0)
			{
				ui.BeginInvoke((Action)delegate
				{
					appMenus._uia = items.Select<(AutomationElement, string), AutomationElement>(((AutomationElement El, string Name) i) => i.El).ToList();
					appMenus._titles = items.Select<(AutomationElement, string), string>(((AutomationElement El, string Name) i) => i.Name).ToList();
					appMenus.Kind = Source.Automation;
					appMenus.TitlesChanged?.Invoke();
				});
			}
		});
	}

	private static List<(AutomationElement El, string Name)> FindAutomationMenu(nint hwnd)
	{
		List<(AutomationElement, string)> list = new List<(AutomationElement, string)>();
		try
		{
			AutomationElement automationElement = AutomationElement.FromHandle(hwnd);
			PropertyCondition condition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuBar);
			AutomationElement automationElement2 = automationElement.FindFirst(TreeScope.Children, condition);
			if (automationElement2 == null)
			{
				{
					IEnumerator enumerator = automationElement.FindAll(TreeScope.Children, System.Windows.Automation.Condition.TrueCondition).GetEnumerator();
					try
					{
						while (enumerator.MoveNext() && !((automationElement2 = ((AutomationElement)enumerator.Current).FindFirst(TreeScope.Children, condition)) != null))
						{
						}
					}
					finally
					{
						IDisposable disposable = enumerator as IDisposable;
						if (disposable != null)
						{
							disposable.Dispose();
						}
					}
				}
			}
			if (automationElement2 == null)
			{
				return list;
			}
			foreach (AutomationElement item in automationElement2.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)))
			{
				string name = item.Current.Name;
				if (!string.IsNullOrWhiteSpace(name) && !item.Current.IsOffscreen)
				{
					list.Add((item, name));
				}
			}
		}
		catch (Exception)
		{
			list.Clear();
		}
		return list;
	}

	public void OpenAppMenu(FrameworkElement anchor)
	{
		Show(anchor, Build(GenericMenus.AppMenu(AppName).Items));
	}

	public void Open(int index, FrameworkElement anchor)
	{
		if (index < 0 || index >= _titles.Count)
		{
			return;
		}
		switch (Kind)
		{
		case Source.Win32:
		{
			nint subMenu = GetSubMenu(_hmenu, index);
			if (subMenu == IntPtr.Zero)
			{
				Post(GetMenuItemID(_hmenu, index));
				break;
			}
			SendMessageTimeout(Target, 279u, subMenu, index, 2u, 150u, out var _);
			Show(anchor, Win32Items(subMenu, 0));
			break;
		}
		case Source.Automation:
		{
			AutomationElement el = _uia[index];
			Activate();
			Task.Run(delegate
			{
				try
				{
					object patternObject2;
					if (el.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var patternObject))
					{
						((ExpandCollapsePattern)patternObject).Expand();
					}
					else if (el.TryGetCurrentPattern(InvokePattern.Pattern, out patternObject2))
					{
						((InvokePattern)patternObject2).Invoke();
					}
				}
				catch (Exception)
				{
				}
			});
			break;
		}
		default:
			Show(anchor, Build(_generic[index].Items));
			break;
		}
	}

	private static void Show(FrameworkElement anchor, IEnumerable<object> items)
	{
		ContextMenu contextMenu = new ContextMenu
		{
			PlacementTarget = anchor,
			Placement = PlacementMode.Bottom
		};
		foreach (object item in items)
		{
			contextMenu.Items.Add(item);
		}
		if (contextMenu.Items.Count != 0)
		{
			Decorate?.Invoke(contextMenu);
			contextMenu.IsOpen = true;
		}
	}

	private List<object> Build(IReadOnlyList<MenuEntry> entries)
	{
		List<object> list = new List<object>();
		foreach (MenuEntry entry2 in entries)
		{
			if (entry2.IsSeparator)
			{
				list.Add(new Separator());
				continue;
			}
			MenuItem menuItem = new MenuItem
			{
				Header = entry2.Text,
				InputGestureText = (entry2.Shortcut ?? "")
			};
			MenuEntry entry = entry2;
			menuItem.Click += delegate
			{
				Later(delegate
				{
					Run(entry);
				});
			};
			list.Add(menuItem);
		}
		return list;
	}

	private List<object> Win32Items(nint menu, int depth)
	{
		List<object> list = new List<object>();
		int menuItemCount = GetMenuItemCount(menu);
		for (int i = 0; i < menuItemCount; i++)
		{
			if (depth >= 4)
			{
				break;
			}
			MENUITEMINFO info = new MENUITEMINFO
			{
				cbSize = (uint)Marshal.SizeOf<MENUITEMINFO>(),
				fMask = 263u
			};
			if (!GetMenuItemInfo(menu, (uint)i, byPos: true, ref info))
			{
				continue;
			}
			if ((info.fType & 0x800) != 0)
			{
				list.Add(new Separator());
				continue;
			}
			var (text, text2) = GenericMenus.SplitWin32(ItemText(menu, i));
			if (text.Length == 0)
			{
				continue;
			}
			MenuItem menuItem = new MenuItem
			{
				Header = text,
				InputGestureText = (text2 ?? ""),
				IsEnabled = ((info.fState & 3) == 0),
				IsChecked = ((info.fState & 8) != 0)
			};
			if (info.hSubMenu != IntPtr.Zero)
			{
				SendMessageTimeout(Target, 279u, info.hSubMenu, i, 2u, 100u, out var _);
				foreach (object item in Win32Items(info.hSubMenu, depth + 1))
				{
					menuItem.Items.Add(item);
				}
			}
			else
			{
				uint id = info.wID;
				menuItem.Click += delegate
				{
					Later(delegate
					{
						Post(id);
					});
				};
			}
			list.Add(menuItem);
		}
		return list;
	}

	private static string ItemText(nint menu, int index)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		if (GetMenuString(menu, (uint)index, stringBuilder, stringBuilder.Capacity, 1024u) <= 0)
		{
			return "";
		}
		return stringBuilder.ToString();
	}

	private static void Later(Action a)
	{
		DispatcherTimer t = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(90.0)
		};
		t.Tick += delegate
		{
			t.Stop();
			try
			{
				a();
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Menu command");
			}
		};
		t.Start();
	}

	private void Activate()
	{
		if (Target != IntPtr.Zero && IsWindow(Target))
		{
			WindowActions.Activate(Target);
		}
	}

	private void Post(uint id)
	{
		if (IsWindow(Target))
		{
			Activate();
			PostMessage(Target, 273u, (nint)id, IntPtr.Zero);
		}
	}

	private void Run(MenuEntry e)
	{
		switch (e.Command)
		{
		case MenuCommand.Keys:
			DeliverAsync(e.Arg);
			break;
		case MenuCommand.Open:
			Shell((e.Arg == "explorer") ? "explorer.exe" : e.Arg);
			break;
		case MenuCommand.About:
			AboutWindow.Show(MenuCommands.About(Target, AppName));
			break;
		case MenuCommand.Reveal:
		{
			AboutInfo aboutInfo = MenuCommands.About(Target, AppName);
			if (!aboutInfo.CanReveal(exists) || !MenuCommands.Reveal(aboutInfo.ExePath))
			{
				AboutWindow.Show(aboutInfo);
			}
			break;
		}
		case MenuCommand.Hide:
		{
			foreach (nint item in AppWindows(same: true))
			{
				WindowActions.Minimize(item);
			}
			break;
		}
		case MenuCommand.HideOthers:
		{
			foreach (nint item2 in AppWindows(same: false))
			{
				WindowActions.Minimize(item2);
			}
			break;
		}
		case MenuCommand.Quit:
		{
			foreach (nint item3 in AppWindows(same: true))
			{
				WindowActions.Close(item3);
			}
			break;
		}
		case MenuCommand.CloseWindow:
			if (IsWindow(Target))
			{
				WindowActions.Close(Target);
			}
			break;
		case MenuCommand.Minimize:
			if (IsWindow(Target))
			{
				WindowActions.Minimize(Target);
			}
			break;
		case MenuCommand.Zoom:
			if (IsWindow(Target))
			{
				PostMessage(Target, 274u, (nint)(uint)(IsZoomed(Target) ? 61728 : 61488), IntPtr.Zero);
			}
			break;
		case MenuCommand.BringAllToFront:
			foreach (nint item4 in AppWindows(same: true).AsEnumerable().Reverse())
			{
				WindowActions.Activate(item4);
			}
			Activate();
			break;
		}
		static bool exists(string p)
		{
			if (!File.Exists(p))
			{
				return Directory.Exists(p);
			}
			return true;
		}
	}

	private async Task DeliverAsync(string? shortcut)
	{
		try
		{
			await MenuCommands.SendShortcutAsync(Target, shortcut, _desktop);
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Menu shortcut " + shortcut);
		}
	}

	private static void Shell(string file, string? args = null)
	{
		try
		{
			Process.Start(new ProcessStartInfo(file, args ?? "")
			{
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Menu open");
		}
	}

	private List<nint> AppWindows(bool same)
	{
		List<nint> list = new List<nint>();
		if (!IsWindow(Target))
		{
			return list;
		}
		AppIdentity me = AppIdentity.FromWindow(Target, ClassOf(Target));
		uint own = (uint)Environment.ProcessId;
		EnumWindows(delegate(nint h, nint _)
		{
			if (!IsWindowVisible(h) || GetWindow(h, 4u) != IntPtr.Zero || GetWindowTextLength(h) == 0)
			{
				return true;
			}
			if (((ulong)GetWindowLongPtr(h, -20) & 0x80uL) != 0L)
			{
				return true;
			}
			GetWindowThreadProcessId(h, out var pid);
			if (pid == own)
			{
				return true;
			}
			string text = ClassOf(h);
			bool flag;
			switch (text)
			{
			case "Progman":
			case "WorkerW":
			case "Shell_TrayWnd":
			case "Shell_SecondaryTrayWnd":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				return true;
			}
			if (AppIdentity.FromWindow(h, text).Matches(me) == same)
			{
				list.Add(h);
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}

	private static string ClassOf(nint h)
	{
		StringBuilder stringBuilder = new StringBuilder(256);
		GetClassName(h, stringBuilder, stringBuilder.Capacity);
		return stringBuilder.ToString();
	}

	public static bool SendKeys(string? shortcut)
	{
		ushort[] array = Shortcut.VirtualKeys(shortcut);
		if (array == null)
		{
			return false;
		}
		INPUT[] array2 = new INPUT[array.Length * 2];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = Key(array[i], up: false);
			array2[array.Length * 2 - 1 - i] = Key(array[i], up: true);
		}
		return SendInput((uint)array2.Length, array2, Marshal.SizeOf<INPUT>()) == array2.Length;
	}

	private static INPUT Key(ushort vk, bool up)
	{
		return new INPUT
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
		};
	}

	[DllImport("user32.dll")]
	private static extern nint GetMenu(nint hwnd);

	[DllImport("user32.dll")]
	private static extern int GetMenuItemCount(nint menu);

	[DllImport("user32.dll")]
	private static extern nint GetSubMenu(nint menu, int pos);

	[DllImport("user32.dll")]
	private static extern uint GetMenuItemID(nint menu, int pos);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetMenuString(nint menu, uint item, StringBuilder sb, int max, uint flags);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool GetMenuItemInfo(nint menu, uint item, bool byPos, ref MENUITEMINFO info);

	[DllImport("user32.dll")]
	private static extern nint SendMessageTimeout(nint h, uint msg, nint w, nint l, uint flags, uint timeout, out nint result);

	[DllImport("user32.dll")]
	private static extern bool PostMessage(nint h, uint msg, nint w, nint l);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(nint h);

	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(nint h);

	[DllImport("user32.dll")]
	private static extern bool IsZoomed(nint h);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumProc p, nint l);

	[DllImport("user32.dll")]
	private static extern nint GetWindow(nint h, uint cmd);

	[DllImport("user32.dll")]
	private static extern int GetWindowTextLength(nint h);

	[DllImport("user32.dll")]
	private static extern nint GetWindowLongPtr(nint h, int i);

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint h, out uint pid);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(nint h, StringBuilder sb, int max);

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint SendInput(uint n, INPUT[] inputs, int size);
}
