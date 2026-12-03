using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class DockMenu
{
	public sealed class Section(DockMenu owner, ItemCollection items)
	{
		public void Add(string header, Action action, bool isChecked = false, bool enabled = true, string? gesture = null)
		{
			MenuItem menuItem = new MenuItem
			{
				Header = header.Replace("_", "__"),
				IsChecked = isChecked,
				IsEnabled = enabled,
				InputGestureText = (gesture ?? "")
			};
			menuItem.Click += delegate
			{
				owner._actionTaken = true;
				action();
			};
			items.Add(menuItem);
		}

		public void AddSeparator()
		{
			if (items.Count > 0)
			{
				ItemCollection itemCollection = items;
				if (!(itemCollection[itemCollection.Count - 1] is Separator))
				{
					items.Add(new Separator());
				}
			}
		}

		public void AddHeader(string text)
		{
			items.Add(new MenuItem
			{
				Header = text.Replace("_", "__"),
				IsEnabled = false,
				FontSize = 11.0
			});
		}

		public Section AddSubmenu(string header)
		{
			MenuItem menuItem = new MenuItem
			{
				Header = header.Replace("_", "__")
			};
			items.Add(menuItem);
			return new Section(owner, menuItem.Items);
		}
	}

	private readonly ContextMenu _menu = new ContextMenu
	{
		Placement = PlacementMode.MousePoint
	};

	private readonly DispatcherTimer _outsideClickWatch = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(40.0)
	};

	private nint _ownerHwnd;

	private nint _previousForeground;

	private bool _actionTaken;

	private Section? _root;

	private Section Root => _root ?? (_root = new Section(this, _menu.Items));

	public event Action? Closed;

	public DockMenu()
	{
		_outsideClickWatch.Tick += delegate
		{
			CloseOnOutsideClick();
		};
		_menu.Closed += delegate
		{
			_outsideClickWatch.Stop();
			if (!_actionTaken && NativeMethods.GetForegroundWindow() == _ownerHwnd && _previousForeground != IntPtr.Zero)
			{
				NativeMethods.SetForegroundWindow(_previousForeground);
			}
			this.Closed?.Invoke();
		};
	}

	public void Add(string header, Action action, bool isChecked = false, bool enabled = true, string? gesture = null)
	{
		Root.Add(header, action, isChecked, enabled, gesture);
	}

	public void AddSeparator()
	{
		Root.AddSeparator();
	}

	public void AddHeader(string text)
	{
		Root.AddHeader(text);
	}

	public Section AddSubmenu(string header)
	{
		return Root.AddSubmenu(header);
	}

	public void Show(Window owner, nint ownerHwnd, nint previousForeground)
	{
		if (_menu.Items.Count > 0)
		{
			ItemCollection items = _menu.Items;
			if (items[items.Count - 1] is Separator)
			{
				_menu.Items.RemoveAt(_menu.Items.Count - 1);
			}
		}
		_ownerHwnd = ownerHwnd;
		_previousForeground = previousForeground;
		NativeMethods.SetForegroundWindow(ownerHwnd);
		_menu.PlacementTarget = owner;
		_menu.IsOpen = true;
		_outsideClickWatch.Start();
	}

	private void CloseOnOutsideClick()
	{
		if (_menu.IsOpen && ((NativeMethods.GetAsyncKeyState(1) & 0x8000) != 0 || (NativeMethods.GetAsyncKeyState(2) & 0x8000) != 0 || (NativeMethods.GetAsyncKeyState(4) & 0x8000) != 0) && NativeMethods.GetCursorPos(out var point) && !IsOverMenu(point))
		{
			_menu.IsOpen = false;
		}
	}

	private bool IsOverMenu(POINT p)
	{
		return IsOver(_menu, _menu.Items, p);
	}

	private static bool IsOver(FrameworkElement popupContent, ItemCollection items, POINT p)
	{
		if (popupContent.IsLoaded && PresentationSource.FromVisual(popupContent) != null)
		{
			Point point = popupContent.PointToScreen(new Point(0.0, 0.0));
			Point point2 = popupContent.PointToScreen(new Point(popupContent.ActualWidth, popupContent.ActualHeight));
			if ((double)p.X >= point.X && (double)p.X <= point2.X && (double)p.Y >= point.Y && (double)p.Y <= point2.Y)
			{
				return true;
			}
		}
		foreach (object item in (IEnumerable)items)
		{
			if (item is MenuItem { HasItems: not false, IsSubmenuOpen: not false } menuItem && (menuItem.Template?.FindName("PART_Popup", menuItem) as Popup)?.Child is FrameworkElement popupContent2 && IsOver(popupContent2, menuItem.Items, p))
			{
				return true;
			}
		}
		return false;
	}
}
