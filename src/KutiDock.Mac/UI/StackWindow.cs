using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.UI;

internal sealed class StackWindow : Window
{
	private const int MaxItems = 12;

	private const double TileWidth = 96.0;

	private readonly DockItem _item;

	private readonly DispatcherTimer _outsideClickWatch = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(40.0)
	};

	private readonly FrameworkElement _root;

	private readonly DockEdge _edge;

	private readonly string _view;

	private nint _hwnd;

	private bool _closed;

	private bool _byOutsideClick;

	public DockItem Item => _item;

	public StackWindow(DockItem item, RECT anchor, double scale, DockEdge edge, string folderStackView, Action<bool> closed)
	{
		StackWindow stackWindow = this;
		_item = item;
		_edge = edge;
		_view = NormalizeView(folderStackView);
		base.Closed += delegate
		{
			closed(stackWindow._byOutsideClick);
		};
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ShowInTaskbar = false;
		base.ShowActivated = false;
		base.ResizeMode = ResizeMode.NoResize;
		base.Topmost = true;
		base.SizeToContent = SizeToContent.WidthAndHeight;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		_root = BuildContent(item);
		base.Content = new Border
		{
			Padding = new Thickness(12.0),
			Child = _root
		};
		FrameworkElement obj = base.Content as FrameworkElement;
		obj.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
		double num = obj.DesiredSize.Width * scale;
		double num2 = obj.DesiredSize.Height * scale;
		RECT rECT = MonitorFromRect(anchor);
		double num3 = (double)(anchor.Left + anchor.Right) / 2.0;
		double num4 = (double)(anchor.Top + anchor.Bottom) / 2.0;
		double num5 = 2.0 * scale;
		double x;
		double y;
		switch (edge)
		{
		case DockEdge.Left:
			x = (double)anchor.Right + num5;
			y = num4 - num2 / 2.0;
			break;
		case DockEdge.Right:
			x = (double)anchor.Left - num - num5;
			y = num4 - num2 / 2.0;
			break;
		default:
			x = num3 - num / 2.0;
			y = (double)anchor.Top - num2 - num5;
			break;
		}
		x = Math.Clamp(x, rECT.Left, Math.Max(rECT.Left, (double)rECT.Right - num));
		y = Math.Clamp(y, rECT.Top, Math.Max(rECT.Top, (double)rECT.Bottom - num2));
		base.Left = -32000.0;
		base.Top = -32000.0;
		_outsideClickWatch.Tick += delegate
		{
			stackWindow.CloseOnOutsideClick();
		};
		base.SourceInitialized += delegate
		{
			stackWindow._hwnd = new WindowInteropHelper(stackWindow).Handle;
			NativeMethods.MakeToolWindow(stackWindow._hwnd);
			NativeMethods.SetWindowPos(stackWindow._hwnd, IntPtr.Zero, (int)Math.Round(x), (int)Math.Round(y), 0, 0, 21u);
		};
		base.Loaded += delegate
		{
			stackWindow._outsideClickWatch.Start();
		};
	}

	public new void Close()
	{
		if (!_closed)
		{
			_closed = true;
			_outsideClickWatch.Stop();
			base.Close();
		}
	}

	private static RECT MonitorFromRect(RECT r)
	{
		nint hMonitor = NativeMethods.MonitorFromPoint(new POINT
		{
			X = (r.Left + r.Right) / 2,
			Y = (r.Top + r.Bottom) / 2
		}, 1u);
		MONITORINFO info = new MONITORINFO
		{
			cbSize = Marshal.SizeOf<MONITORINFO>()
		};
		if (!NativeMethods.GetMonitorInfo(hMonitor, ref info))
		{
			return r;
		}
		return info.rcWork;
	}

	private void CloseOnOutsideClick()
	{
		if (!_closed && ((NativeMethods.GetAsyncKeyState(1) & 0x8000) != 0 || (NativeMethods.GetAsyncKeyState(2) & 0x8000) != 0 || (NativeMethods.GetAsyncKeyState(4) & 0x8000) != 0) && NativeMethods.GetCursorPos(out var point) && NativeMethods.GetWindowRect(_hwnd, out var rect) && (point.X < rect.Left || point.X > rect.Right || point.Y < rect.Top || point.Y > rect.Bottom))
		{
			_byOutsideClick = true;
			Close();
		}
	}

	private FrameworkElement BuildContent(DockItem item)
	{
		bool isDark = Theme.IsDark;
		SolidColorBrush text = new SolidColorBrush(isDark ? Color.FromRgb(245, 245, 247) : Color.FromRgb(29, 29, 31));
		SolidColorBrush subtle = new SolidColorBrush(isDark ? Color.FromRgb(180, 180, 184) : Color.FromRgb(92, 92, 96));
		SolidColorBrush hover = new SolidColorBrush(isDark ? Color.FromArgb(46, byte.MaxValue, byte.MaxValue, byte.MaxValue) : Color.FromArgb(31, 0, 0, 0));
		FontFamily fontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
		List<string> list = ReadEntries(Environment.ExpandEnvironmentVariables(item.Target));
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Vertical
		};
		if (list.Count == 0)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = Loc.T("This folder is empty"),
				Foreground = subtle,
				FontFamily = fontFamily,
				FontSize = 13.0,
				Margin = new Thickness(24.0, 20.0, 24.0, 20.0)
			});
		}
		else
		{
			switch (_view)
			{
			case "list":
				stackPanel.Children.Add(BuildList(list, text, hover, fontFamily));
				break;
			case "fan":
				stackPanel.Children.Add(BuildFan(list, text, hover, fontFamily));
				break;
			default:
				stackPanel.Children.Add(BuildGrid(list, text, hover, fontFamily));
				break;
			}
		}
		TextBlock open = new TextBlock
		{
			Text = Loc.T("Open \"{0}\" in File Explorer", item.Name),
			Foreground = subtle,
			FontFamily = fontFamily,
			FontSize = 12.0,
			Margin = new Thickness(0.0, 6.0, 0.0, 8.0),
			HorizontalAlignment = HorizontalAlignment.Center,
			Cursor = Cursors.Hand
		};
		open.MouseEnter += delegate
		{
			open.Foreground = text;
		};
		open.MouseLeave += delegate
		{
			open.Foreground = subtle;
		};
		open.MouseLeftButtonUp += delegate
		{
			Open(Environment.ExpandEnvironmentVariables(item.Target));
		};
		stackPanel.Children.Add(open);
		return new Border
		{
			CornerRadius = new CornerRadius(14.0),
			Background = new SolidColorBrush(isDark ? Color.FromArgb(238, 38, 38, 40) : Color.FromArgb(240, 243, 243, 245)),
			BorderBrush = new SolidColorBrush(isDark ? Color.FromArgb(64, byte.MaxValue, byte.MaxValue, byte.MaxValue) : Color.FromArgb(38, 0, 0, 0)),
			BorderThickness = new Thickness(1.0),
			Effect = new DropShadowEffect
			{
				BlurRadius = 18.0,
				ShadowDepth = 3.0,
				Opacity = 0.32,
				Direction = 270.0
			},
			Child = stackPanel
		};
	}

	private UniformGrid BuildGrid(List<string> entries, Brush text, Brush hover, FontFamily font)
	{
		UniformGrid uniformGrid = new UniformGrid
		{
			Columns = Math.Min(4, entries.Count),
			Margin = new Thickness(8.0, 8.0, 8.0, 2.0)
		};
		foreach (string entry in entries)
		{
			uniformGrid.Children.Add(Tile(entry, text, hover, font));
		}
		return uniformGrid;
	}

	private FrameworkElement BuildList(List<string> entries, Brush text, Brush hover, FontFamily font)
	{
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(8.0, 8.0, 8.0, 2.0)
		};
		foreach (string entry in entries)
		{
			Image image = new Image
			{
				Source = ShellItems.Icon(entry),
				Width = 20.0,
				Height = 20.0,
				Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
			TextBlock textBlock = new TextBlock
			{
				Text = Path.GetFileName(entry),
				Foreground = text,
				FontFamily = font,
				FontSize = 12.5,
				VerticalAlignment = VerticalAlignment.Center,
				TextTrimming = TextTrimming.CharacterEllipsis
			};
			StackPanel stackPanel2 = new StackPanel
			{
				Orientation = Orientation.Horizontal
			};
			stackPanel2.Children.Add(image);
			stackPanel2.Children.Add(textBlock);
			Border row = new Border
			{
				CornerRadius = new CornerRadius(6.0),
				Padding = new Thickness(8.0, 4.0, 12.0, 4.0),
				Background = Brushes.Transparent,
				Child = stackPanel2,
				Cursor = Cursors.Hand,
				ToolTip = entry
			};
			row.MouseEnter += delegate
			{
				row.Background = hover;
			};
			row.MouseLeave += delegate
			{
				row.Background = Brushes.Transparent;
			};
			row.MouseLeftButtonUp += delegate
			{
				Open(entry);
				Close();
			};
			stackPanel.Children.Add(row);
		}
		return stackPanel;
	}


private FrameworkElement BuildFan(List<string> entries, Brush text, Brush hover, FontFamily font)
	{
		Canvas canvas = new Canvas();
		int n = entries.Count;
		double tileW = 84.0;
		double tileH = 88.0;
		double pad = 12.0;
		double maxX = 0.0;
		double maxY = 0.0;
		if (n == 1)
		{
			FrameworkElement single = Tile(entries[0], text, hover, font);
			Canvas.SetLeft(single, pad);
			Canvas.SetTop(single, pad);
			canvas.Children.Add(single);
			maxX = pad + tileW;
			maxY = pad + tileH;
		}
		else
		{
			double radius = 140.0;
			double spread = 90.0;
			double angleStart = 0.0;
			double angleEnd = 0.0;
			switch (_edge)
			{
			case DockEdge.Left:
				angleStart = -spread / 2.0;
				angleEnd = spread / 2.0;
				break;
			case DockEdge.Right:
				angleStart = spread / 2.0;
				angleEnd = -spread / 2.0;
				break;
			default:
				angleStart = -spread / 2.0;
				angleEnd = spread / 2.0;
				break;
			}
			double fanH = tileH + 2.0 * radius;
			for (int i = 0; i < n; i++)
			{
				double t = (double)i / (double)(n - 1);
				double angle = angleStart + (angleEnd - angleStart) * t;
				double sin = Math.Sin(angle * Math.PI / 180.0);
				double cos = Math.Cos(angle * Math.PI / 180.0);
				double dx = 0.0;
				double dy = 0.0;
				switch (_edge)
				{
				case DockEdge.Left:
					dx = cos * radius;
					dy = sin * radius;
					break;
				case DockEdge.Right:
					dx = -cos * radius;
					dy = sin * radius;
					break;
				default:
					dx = sin * radius;
					dy = -cos * radius;
					break;
				}
				FrameworkElement tile = Tile(entries[i], text, hover, font);
				Canvas.SetLeft(tile, pad + dx - tileW / 2.0);
				Canvas.SetTop(tile, pad + fanH / 2.0 - dy - tileH / 2.0);
				canvas.Children.Add(tile);
				maxX = Math.Max(maxX, pad + dx + tileW / 2.0);
				maxY = Math.Max(maxY, pad + fanH / 2.0 - dy + tileH / 2.0);
			}
		}
		double minL = double.MaxValue, minT = double.MaxValue, maxR = 0.0, maxB = 0.0;
		foreach (UIElement c in canvas.Children)
		{
			double l = Canvas.GetLeft(c), tp = Canvas.GetTop(c);
			minL = Math.Min(minL, l); minT = Math.Min(minT, tp);
			maxR = Math.Max(maxR, l + tileW); maxB = Math.Max(maxB, tp + tileH);
		}
		double sx = pad - minL, sy = pad - minT;
		foreach (UIElement c in canvas.Children)
		{
			Canvas.SetLeft(c, Canvas.GetLeft(c) + sx);
			Canvas.SetTop(c, Canvas.GetTop(c) + sy);
		}
		canvas.Width = maxR + sx + pad;
		canvas.Height = maxB + sy + pad;
		return canvas;
	}

	private static string NormalizeView(string folderStackView)
	{
		if (string.Equals(folderStackView, "fan", StringComparison.OrdinalIgnoreCase))
		{
			return "fan";
		}
		if (string.Equals(folderStackView, "list", StringComparison.OrdinalIgnoreCase))
		{
			return "list";
		}
		return "grid";
	}

	private FrameworkElement Tile(string path, Brush text, Brush hover, FontFamily font)
	{
		Image image = new Image
		{
			Source = ShellItems.Icon(path),
			Width = 56.0,
			Height = 56.0,
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		TextBlock element = new TextBlock
		{
			Text = Path.GetFileName(path),
			Foreground = text,
			FontFamily = font,
			FontSize = 11.5,
			TextAlignment = TextAlignment.Center,
			TextWrapping = TextWrapping.Wrap,
			TextTrimming = TextTrimming.CharacterEllipsis,
			MaxHeight = 32.0
		};
		StackPanel stackPanel = new StackPanel
		{
			Width = 84.0,
			Margin = new Thickness(6.0, 6.0, 6.0, 6.0)
		};
		stackPanel.Children.Add(image);
		stackPanel.Children.Add(element);
		Border tile = new Border
		{
			CornerRadius = new CornerRadius(8.0),
			Background = Brushes.Transparent,
			Child = stackPanel,
			Cursor = Cursors.Hand,
			ToolTip = path
		};
		tile.MouseEnter += delegate
		{
			tile.Background = hover;
		};
		tile.MouseLeave += delegate
		{
			tile.Background = Brushes.Transparent;
		};
		tile.MouseLeftButtonUp += delegate
		{
			Open(path);
			Close();
		};
		return tile;
	}

	private static List<string> ReadEntries(string folder)
	{
		try
		{
			return (from e in (from e in new DirectoryInfo(folder).EnumerateFileSystemInfos()
					where (e.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0
					orderby e.LastWriteTimeUtc descending
					select e).Take(12)
				select e.FullName).ToList();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Reading " + folder);
			return new List<string>();
		}
	}

	private static void Open(string path)
	{
		try
		{
			Process.Start(new ProcessStartInfo(path)
			{
				UseShellExecute = true
			})?.Dispose();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Opening " + path);
		}
	}
}
