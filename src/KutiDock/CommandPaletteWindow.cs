using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using KutiDock.Mac.UI;
using KutiDock.Tiles;

namespace KutiDock;

internal sealed class CommandPaletteWindow : Window
{
	private static CommandPaletteWindow _open;

	private readonly Services _services;

	private readonly bool _interactive;

	private readonly DispatcherTimer _debounce = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(120.0)
	};

	private readonly MenuBarGlassTheme.GlassPlate _panel;

	private readonly TextBox _box;

	private readonly TextBlock _placeholder;

	private readonly TextBlock _searchGlyph;

	private readonly Border _modeChip;

	private readonly TextBlock _modeText;

	private readonly Border _divider;

	private readonly ScrollViewer _scroll;

	private readonly StackPanel _rowsHost = new StackPanel();

	private readonly List<(PaletteItem Item, Border Row, Border Hover, TextBlock Title, TextBlock Sub, TextBlock Hint)> _rowVisuals = new List<(PaletteItem, Border, Border, TextBlock, TextBlock, TextBlock)>();

	private MenuBarGlassSpec _spec;

	private EverythingClient _ev;

	private nint _hwnd;

	private double _scale = 1.0;

	private double _baseTopDip;

	private double _baseLeftDip;

	private double _workBottomDip = 1080.0;

	private bool _settled;

	private bool _closing;

	private bool _renderedOnce;

	private int _seq;

	private int _retry;

	private int _selectedIndex = -1;

	private List<PaletteItem> _items = new List<PaletteItem>();

	[DllImport("user32.dll")]
	private static extern bool SetForegroundWindow(nint hWnd);

	[DllImport("user32.dll")]
	private static extern bool GetCursorPos(out POINT pt);

	public static void Toggle(Services services)
	{
		if (_open != null)
		{
			_open.Close();
			return;
		}
		KutiDock.Mac.Core.Theme.Refresh();
		CommandPaletteWindow commandPaletteWindow = (_open = new CommandPaletteWindow(services, interactive: true));
		commandPaletteWindow.Show();
		commandPaletteWindow.Activate();
	}

	private CommandPaletteWindow(Services services, bool interactive)
	{
		_services = services;
		_interactive = interactive;
		_spec = MenuBarGlassTheme.CurrentSpec();
		base.Title = "Kuti Dock Komut Paleti";
		AutomationProperties.SetName(this, "Kuti Dock Komut Paleti");
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ShowInTaskbar = false;
		base.Topmost = true;
		base.ResizeMode = ResizeMode.NoResize;
		base.Width = 680.0;
		base.SizeToContent = SizeToContent.Height;
		base.WindowStartupLocation = WindowStartupLocation.Manual;
		base.Left = -32000.0;
		base.Top = -32000.0;
		FontFamily fontFamily = new FontFamily("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");
		_searchGlyph = new TextBlock
		{
			Text = "\ue721",
			FontFamily = MenuBarGlassTheme.Icons,
			FontSize = 18.0,
			VerticalAlignment = VerticalAlignment.Center,
			Margin = new Thickness(4.0, 0.0, 12.0, 0.0)
		};
		_modeText = new TextBlock
		{
			FontFamily = MenuBarGlassTheme.Font,
			FontSize = 11.5,
			FontWeight = FontWeights.SemiBold,
			VerticalAlignment = VerticalAlignment.Center
		};
		_modeChip = new Border
		{
			CornerRadius = new CornerRadius(999.0),
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(9.0, 3.0, 9.0, 3.0),
			Margin = new Thickness(10.0, 0.0, 2.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			Child = _modeText
		};
		_placeholder = new TextBlock
		{
			Text = "Uygulama, belge, =hesap, >komut, <pencere…",
			FontFamily = fontFamily,
			FontSize = 22.0,
			VerticalAlignment = VerticalAlignment.Center,
			IsHitTestVisible = false,
			Margin = new Thickness(2.0, 0.0, 0.0, 0.0),
			Opacity = 0.55
		};
		_box = new TextBox
		{
			FontFamily = fontFamily,
			FontSize = 22.0,
			Background = Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			Padding = new Thickness(0.0),
			VerticalContentAlignment = VerticalAlignment.Center,
			AcceptsReturn = false
		};
		AutomationProperties.SetName(_box, "Komut paleti araması");
		Grid grid = new Grid
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		grid.Children.Add(_placeholder);
		grid.Children.Add(_box);
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(16.0, 13.0, 16.0, 11.0),
			LastChildFill = true
		};
		DockPanel.SetDock(_searchGlyph, Dock.Left);
		DockPanel.SetDock(_modeChip, Dock.Right);
		dockPanel.Children.Add(_searchGlyph);
		dockPanel.Children.Add(_modeChip);
		dockPanel.Children.Add(grid);
		_divider = new Border
		{
			Height = 1.0,
			Visibility = Visibility.Collapsed
		};
		_scroll = new ScrollViewer
		{
			Content = _rowsHost,
			MaxHeight = 420.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
			Margin = new Thickness(8.0, 6.0, 8.0, 8.0),
			Visibility = Visibility.Collapsed
		};
		AutomationProperties.SetName(_scroll, "Arama sonuçları");
		StackPanel stackPanel = new StackPanel
		{
			Width = 680.0
		};
		stackPanel.Children.Add(dockPanel);
		stackPanel.Children.Add(_divider);
		stackPanel.Children.Add(_scroll);
		double num = (interactive ? MenuBarMotionSpec.FlyoutInitialScale(MenuBarGlassTheme.AnimationsEnabled) : 1.0);
		_panel = new MenuBarGlassTheme.GlassPlate
		{
			Child = stackPanel,
			Width = 680.0,
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(18.0),
			ClipToBounds = true,
			RenderTransformOrigin = new Point(0.5, 0.0),
			RenderTransform = new ScaleTransform(num, num)
		};
		base.Content = _panel;
		ApplyTheme();
		UpdateModeBadge(CommandPalette.Parse(""));
		if (!interactive)
		{
			return;
		}
		ComputePlacement();
		_box.TextChanged += delegate
		{
			_placeholder.Visibility = ((!string.IsNullOrEmpty(_box.Text)) ? Visibility.Collapsed : Visibility.Visible);
			_retry = 0;
			_debounce.Stop();
			_debounce.Start();
		};
		_debounce.Tick += delegate
		{
			_debounce.Stop();
			RunQueryAsync(_box.Text);
		};
		base.PreviewKeyDown += OnPaletteKeyDown;
		base.Deactivated += delegate
		{
			if (_renderedOnce && !_closing)
			{
				Close();
			}
		};
		base.SourceInitialized += delegate
		{
			_hwnd = new WindowInteropHelper(this).Handle;
			base.Left = _baseLeftDip;
			base.Top = _baseTopDip;
			MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 18.0, _scale, _spec, settled: false);
		};
		base.SizeChanged += delegate
		{
			ClampHeightOnScreen();
			if (_hwnd != IntPtr.Zero && !_closing)
			{
				MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 18.0, _scale, _spec, _settled);
			}
		};
		base.Loaded += delegate
		{
			if (_hwnd != IntPtr.Zero)
			{
				SetForegroundWindow(_hwnd);
			}
			_box.Focus();
			MenuBarGlassTheme.AnimateFlyoutOpen(this, _panel, delegate
			{
				_settled = true;
				if (!_closing && _hwnd != IntPtr.Zero)
				{
					MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 18.0, _scale, _spec, settled: true);
				}
			});
		};
		base.ContentRendered += delegate
		{
			_renderedOnce = true;
			_box.Focus();
		};
	}

	private void ComputePlacement()
	{
		try
		{
			POINT pt = default(POINT);
			if (!GetCursorPos(out pt))
			{
				pt = default(POINT);
			}
			Display display = Displays.FromPoint(pt);
			_scale = ((display.Scale > 0.0) ? display.Scale : 1.0);
			double num = (double)display.Work.Left / _scale;
			double num2 = (double)display.Work.Top / _scale;
			double num3 = (double)display.Work.Width / _scale;
			double num4 = (double)display.Work.Height / _scale;
			_workBottomDip = num2 + num4;
			_baseLeftDip = num + Math.Max(12.0, (num3 - 680.0) / 2.0);
			_baseTopDip = num2 + Math.Max(42.0, num4 * 0.21);
		}
		catch (Exception)
		{
			_baseLeftDip = 200.0;
			_baseTopDip = 180.0;
		}
	}

	private void ClampHeightOnScreen()
	{
		if (!(base.ActualHeight <= 0.0))
		{
			double num = _workBottomDip - 16.0;
			if (_baseTopDip + base.ActualHeight > num)
			{
				base.Top = Math.Max(24.0, num - base.ActualHeight);
			}
			else
			{
				base.Top = _baseTopDip;
			}
		}
	}

	private void ApplyTheme()
	{
		_spec = MenuBarGlassTheme.CurrentSpec();
		SolidColorBrush solidColorBrush = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush solidColorBrush2 = MenuBarGlassTheme.FrozenBrush(_spec.PopupBorderArgb);
		SolidColorBrush background = MenuBarGlassTheme.FrozenBrush(_spec.PopupTileFillArgb);
		_panel.BorderBrush = solidColorBrush2;
		_panel.RimBrush = MenuBarGlassTheme.PopupRimBrush(_spec);
		_searchGlyph.Foreground = foreground;
		_box.Foreground = solidColorBrush;
		_box.CaretBrush = solidColorBrush;
		_placeholder.Foreground = foreground;
		_divider.Background = solidColorBrush2;
		_modeChip.Background = background;
		_modeChip.BorderBrush = solidColorBrush2;
		_modeText.Foreground = foreground;
		if (_hwnd != IntPtr.Zero && !_closing)
		{
			MenuBarGlassTheme.ApplyPopupBackdrop(_hwnd, _panel, 18.0, _scale, _spec, _settled);
		}
	}

	private void UpdateModeBadge(PaletteQuery q)
	{
		string text = q.Mode switch
		{
			PaletteMode.Calculator => "= Hesap makinesi", 
			PaletteMode.RunCommand => "> Komut çalıştır", 
			PaletteMode.SwitchWindow => "< Açık pencereler", 
			_ => _services?.Settings?.CommandPaletteHotkey ?? "Alt+Space", 
		};
		_modeText.Text = text;
	}

	private async Task RunQueryAsync(string rawText)
	{
		int seq = ++_seq;
		PaletteQuery parsed = CommandPalette.Parse(rawText);
		UpdateModeBadge(parsed);
		switch (parsed.Mode)
		{
		case PaletteMode.Calculator:
			ShowItems(CommandPalette.BuildCalculatorItems(parsed.Body));
			return;
		case PaletteMode.RunCommand:
			ShowItems(CommandPalette.BuildCommandItems(parsed.Body));
			return;
		case PaletteMode.SwitchWindow:
		{
			List<OpenWindow> windows;
			try
			{
				windows = OpenWindows.Enumerate();
			}
			catch (Exception)
			{
				windows = new List<OpenWindow>();
			}
			if (seq == _seq && !_closing)
			{
				ShowItems(CommandPalette.BuildWindowItems(parsed.Body, windows));
			}
			return;
		}
		}
		if (string.IsNullOrWhiteSpace(parsed.Body))
		{
			ShowItems(new List<PaletteItem>());
			return;
		}
		Services services = _services;
		bool num = services != null && services.Settings?.SearchWithEverything == true;
		List<QuickHit> apps = WindowsSearch.Apps(parsed.Body, 16).ToList();
		List<QuickHit> settings = WindowsSearch.Settings(parsed.Body, 16).ToList();
		if (!num)
		{
			GroupedSearchResult grouped = WinSearch.BuildGroupedResults(parsed.Body, apps, settings, Array.Empty<IndexedDocument>());
			ShowItems(CommandPalette.BuildSearchItems(parsed.Body, grouped));
			List<IndexedDocument> list = await WindowsSearch.DocumentsAsync(parsed.Body);
			if (seq == _seq && !_closing)
			{
				GroupedSearchResult grouped2 = WinSearch.BuildGroupedResults(parsed.Body, apps, settings, list, list.Any((IndexedDocument d) => !string.IsNullOrWhiteSpace(d.Kind)));
				ShowItems(CommandPalette.BuildSearchItems(parsed.Body, grouped2));
			}
			return;
		}
		ShowItems(CommandPalette.BuildEverythingItems(parsed.Body, apps, settings, Array.Empty<SearchHit>()));
		if (!EverythingClient.Running && (!(await EverythingLauncher.EnsureRunning()) || seq != _seq || _closing))
		{
			return;
		}
		if (_ev == null)
		{
			_ev = new EverythingClient();
		}
		EverythingIniSettings ini = EverythingClient.ReadIniSettings();
		List<SearchHit> list2 = await _ev.SearchExactAsync(parsed.Body, ini);
		if (seq != _seq || _closing || list2 == null)
		{
			return;
		}
		if (EverythingPolicy.ShouldRetry(EverythingLauncher.DbLoaded(), list2.Count, _retry))
		{
			await Task.Delay(EverythingPolicy.RetryDelaysMs[_retry++]);
			if (seq == _seq && !_closing)
			{
				await RunQueryAsync(_box.Text);
			}
		}
		else
		{
			_retry = 0;
			ShowItems(CommandPalette.BuildEverythingItems(parsed.Body, apps, settings, list2));
		}
	}

	private void ShowItems(List<PaletteItem> items)
	{
		_items = items;
		_rowsHost.Children.Clear();
		_rowVisuals.Clear();
		bool flag = items.Count > 0;
		_divider.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		_scroll.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		if (!flag)
		{
			_selectedIndex = -1;
			return;
		}
		SolidColorBrush foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush foreground2 = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush background = MenuBarGlassTheme.FrozenBrush(_spec.PopupRowHoverArgb);
		string b = null;
		for (int i = 0; i < items.Count; i++)
		{
			PaletteItem paletteItem = items[i];
			if (!string.Equals(paletteItem.GroupTitle, b, StringComparison.Ordinal))
			{
				_rowsHost.Children.Add(new TextBlock
				{
					Text = paletteItem.GroupTitle,
					FontFamily = MenuBarGlassTheme.Font,
					FontSize = 11.5,
					FontWeight = FontWeights.SemiBold,
					Foreground = foreground2,
					Margin = new Thickness(10.0, (i == 0) ? 2 : 8, 10.0, 3.0)
				});
				b = paletteItem.GroupTitle;
			}
			int rowIdx = i;
			Border hoverLayer = new Border
			{
				CornerRadius = new CornerRadius(10.0),
				Background = background,
				Opacity = 0.0,
				IsHitTestVisible = false
			};
			UIElement element = BuildRowIcon(paletteItem);
			TextBlock textBlock = new TextBlock
			{
				Text = paletteItem.Title,
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 14.0,
				FontWeight = FontWeights.Medium,
				Foreground = foreground,
				TextTrimming = TextTrimming.CharacterEllipsis
			};
			TextBlock textBlock2 = new TextBlock
			{
				Text = paletteItem.Subtitle,
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.5,
				Foreground = foreground2,
				TextTrimming = TextTrimming.CharacterEllipsis,
				Visibility = (string.IsNullOrEmpty(paletteItem.Subtitle) ? Visibility.Collapsed : Visibility.Visible)
			};
			StackPanel stackPanel = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center
			};
			stackPanel.Children.Add(textBlock);
			stackPanel.Children.Add(textBlock2);
			TextBlock textBlock3 = new TextBlock
			{
				Text = RowHint(paletteItem),
				FontFamily = MenuBarGlassTheme.Font,
				FontSize = 11.0,
				Foreground = Brushes.White,
				VerticalAlignment = VerticalAlignment.Center,
				Margin = new Thickness(10.0, 0.0, 2.0, 0.0),
				Visibility = Visibility.Collapsed
			};
			DockPanel dockPanel = new DockPanel
			{
				Margin = new Thickness(10.0, 7.0, 10.0, 7.0),
				LastChildFill = true
			};
			DockPanel.SetDock(element, Dock.Left);
			DockPanel.SetDock(textBlock3, Dock.Right);
			dockPanel.Children.Add(element);
			dockPanel.Children.Add(textBlock3);
			dockPanel.Children.Add(stackPanel);
			Grid grid = new Grid();
			grid.Children.Add(hoverLayer);
			grid.Children.Add(dockPanel);
			Border border = new Border
			{
				Child = grid,
				CornerRadius = new CornerRadius(10.0),
				Background = Brushes.Transparent,
				Margin = new Thickness(2.0, 1.0, 2.0, 1.0),
				Cursor = (paletteItem.Selectable ? Cursors.Hand : Cursors.Arrow),
				ClipToBounds = true
			};
			AutomationProperties.SetName(border, paletteItem.GroupTitle + ": " + paletteItem.Title);
			if (paletteItem.Selectable && _interactive)
			{
				border.MouseEnter += delegate
				{
					if (_selectedIndex != rowIdx)
					{
						MenuBarGlassTheme.AnimateHoverOpacity(hoverLayer, show: true);
					}
				};
				border.MouseLeave += delegate
				{
					MenuBarGlassTheme.AnimateHoverOpacity(hoverLayer, show: false);
				};
				border.MouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
				{
					SetSelectedIndex(rowIdx);
					e.Handled = true;
				};
				border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					SetSelectedIndex(rowIdx);
					ExecuteSelected(Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
					e.Handled = true;
				};
			}
			_rowsHost.Children.Add(border);
			_rowVisuals.Add((paletteItem, border, hoverLayer, textBlock, textBlock2, textBlock3));
		}
		int selectedIndex = items.FindIndex((PaletteItem x) => x.Selectable);
		SetSelectedIndex(selectedIndex);
	}

	private UIElement BuildRowIcon(PaletteItem item)
	{
		PaletteItemKind kind = item.Kind;
		bool flag = (((uint)(kind - 3) <= 1u || kind == PaletteItemKind.File) ? true : false);
		if (flag && !item.Target.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase) && !item.Target.Equals("windowsdefender:", StringComparison.OrdinalIgnoreCase))
		{
			ImageSource imageSource = ShellIcons.Get(item.Target, 32) ?? MenuBarProviders.IconFor(item.Target);
			if (imageSource != null)
			{
				Image obj = new Image
				{
					Source = imageSource,
					Width = 22.0,
					Height = 22.0,
					Margin = new Thickness(0.0, 0.0, 12.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center
				};
				RenderOptions.SetBitmapScalingMode(obj, BitmapScalingMode.HighQuality);
				return obj;
			}
		}
		if (item.Kind == PaletteItemKind.Window && item.WindowHandle != 0L)
		{
			ImageSource imageSource2 = MenuBarProviders.IconForWindow(new OpenWindow(item.WindowHandle, item.Target, item.Title, item.Title, Minimized: false, Foreground: false));
			if (imageSource2 != null)
			{
				Image obj2 = new Image
				{
					Source = imageSource2,
					Width = 20.0,
					Height = 20.0,
					Margin = new Thickness(0.0, 0.0, 12.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center
				};
				RenderOptions.SetBitmapScalingMode(obj2, BitmapScalingMode.HighQuality);
				return obj2;
			}
		}
		string text;
		switch (item.Kind)
		{
		case PaletteItemKind.Calculator:
			text = "\ue8ef";
			break;
		case PaletteItemKind.Command:
			text = "\ue756";
			break;
		case PaletteItemKind.Window:
			text = "\ue737";
			break;
		case PaletteItemKind.Setting:
			text = "\ue713";
			break;
		case PaletteItemKind.BestMatch:
			if (item.Target.StartsWith("ms-settings:", StringComparison.OrdinalIgnoreCase))
			{
				text = "\ue713";
				break;
			}
			goto default;
		case PaletteItemKind.WebSearch:
			text = "\ue774";
			break;
		case PaletteItemKind.File:
			text = "\ue8a5";
			break;
		default:
			text = "\ue71d";
			break;
		}
		string text2 = text;
		return new Border
		{
			Width = 24.0,
			Height = 24.0,
			CornerRadius = new CornerRadius(6.0),
			Background = MenuBarGlassTheme.FrozenBrush(_spec.PopupTileFillArgb),
			Margin = new Thickness(0.0, 0.0, 11.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			Child = new TextBlock
			{
				Text = text2,
				FontFamily = MenuBarGlassTheme.Icons,
				FontSize = 13.0,
				Foreground = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center
			}
		};
	}

	private static string RowHint(PaletteItem item)
	{
		switch (item.Kind)
		{
		case PaletteItemKind.Calculator:
			return "Kopyala";
		case PaletteItemKind.Command:
			return "Çalıştır";
		case PaletteItemKind.Window:
			return "Geç";
		case PaletteItemKind.WebSearch:
			return "Tarayıcı";
		default:
			if (item.IsFile)
			{
				return "Aç · Ctrl+Enter Konum";
			}
			return "Aç";
		}
	}

	private void SetSelectedIndex(int idx)
	{
		_selectedIndex = idx;
		SolidColorBrush solidColorBrush = MenuBarGlassTheme.FrozenBrush(4278879487u);
		SolidColorBrush solidColorBrush2 = MenuBarGlassTheme.FrozenBrush(_spec.FgArgb);
		SolidColorBrush solidColorBrush3 = MenuBarGlassTheme.FrozenBrush(_spec.FgMutedArgb);
		SolidColorBrush solidColorBrush4 = MenuBarGlassTheme.FrozenBrush(4043309055u);
		for (int i = 0; i < _rowVisuals.Count; i++)
		{
			(PaletteItem Item, Border Row, Border Hover, TextBlock Title, TextBlock Sub, TextBlock Hint) tuple = _rowVisuals[i];
			Border item = tuple.Row;
			Border item2 = tuple.Hover;
			TextBlock item3 = tuple.Title;
			TextBlock item4 = tuple.Sub;
			TextBlock item5 = tuple.Hint;
			bool flag = i == idx;
			item.Background = (flag ? solidColorBrush : Brushes.Transparent);
			if (flag)
			{
				item2.BeginAnimation(UIElement.OpacityProperty, null);
				item2.Opacity = 0.0;
			}
			item3.Foreground = (flag ? Brushes.White : solidColorBrush2);
			item4.Foreground = (flag ? solidColorBrush4 : solidColorBrush3);
			item5.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
			if (flag && _interactive)
			{
				item.BringIntoView();
			}
		}
	}

	private void MoveSelection(int delta)
	{
		if (_items.Count == 0)
		{
			return;
		}
		int count = _items.Count;
		int num = ((_selectedIndex >= 0) ? _selectedIndex : ((delta > 0) ? (-1) : 0));
		for (int i = 0; i < count; i++)
		{
			num = (num + delta + count) % count;
			if (_items[num].Selectable)
			{
				SetSelectedIndex(num);
				break;
			}
		}
	}

	private void OnPaletteKeyDown(object sender, KeyEventArgs e)
	{
		switch (e.Key)
		{
		case Key.Escape:
			Close();
			e.Handled = true;
			break;
		case Key.Down:
			MoveSelection(1);
			e.Handled = true;
			break;
		case Key.Up:
			MoveSelection(-1);
			e.Handled = true;
			break;
		case Key.Tab:
		{
			int num = CommandPalette.JumpGroup(_items, _selectedIndex, Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
			if (num >= 0)
			{
				SetSelectedIndex(num);
			}
			e.Handled = true;
			break;
		}
		case Key.Return:
			ExecuteSelected(Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
			e.Handled = true;
			break;
		}
	}

	private void ExecuteSelected(bool inFolder)
	{
		if (_selectedIndex < 0 || _selectedIndex >= _items.Count)
		{
			return;
		}
		PaletteItem paletteItem = _items[_selectedIndex];
		if (!paletteItem.Selectable)
		{
			return;
		}
		try
		{
			switch (paletteItem.Kind)
			{
			case PaletteItemKind.Calculator:
				if (!string.IsNullOrEmpty(paletteItem.CopyText))
				{
					Clipboard.SetText(paletteItem.CopyText);
				}
				break;
			case PaletteItemKind.Command:
				RunUserCommand(paletteItem.Target);
				break;
			case PaletteItemKind.Window:
				if (paletteItem.WindowHandle != 0L)
				{
					nint hwnd = new IntPtr(paletteItem.WindowHandle);
					Close();
					WindowActions.Activate(hwnd);
					return;
				}
				break;
			case PaletteItemKind.WebSearch:
				Process.Start(new ProcessStartInfo(paletteItem.Target)
				{
					UseShellExecute = true
				})?.Dispose();
				break;
			default:
				if (inFolder && paletteItem.IsFile)
				{
					MenuCommands.Reveal(paletteItem.Target);
				}
				else
				{
					Launcher.LaunchTarget(paletteItem.Target, null, paletteItem.Title);
				}
				break;
			}
		}
		catch (Exception)
		{
		}
		Close();
	}

	private static void RunUserCommand(string cmdLine)
	{
		if (string.IsNullOrWhiteSpace(cmdLine))
		{
			return;
		}
		string text = cmdLine.Trim();
		string fileName = text;
		string arguments = "";
		if (text.StartsWith('"'))
		{
			int num = text.IndexOf('"', 1);
			if (num > 1)
			{
				fileName = text.Substring(1, num - 1);
				string text2 = text;
				int num2 = num + 1;
				arguments = text2.Substring(num2, text2.Length - num2).Trim();
			}
		}
		else
		{
			int num3 = text.IndexOf(' ');
			if (num3 > 0)
			{
				fileName = text.Substring(0, num3);
				string text2 = text;
				int num2 = num3 + 1;
				arguments = text2.Substring(num2, text2.Length - num2).Trim();
			}
		}
		try
		{
			Process.Start(new ProcessStartInfo(fileName, arguments)
			{
				UseShellExecute = true,
				WindowStyle = ProcessWindowStyle.Normal
			})?.Dispose();
		}
		catch (Exception)
		{
			try
			{
				Process.Start(new ProcessStartInfo("cmd.exe", "/k " + text)
				{
					UseShellExecute = true,
					WindowStyle = ProcessWindowStyle.Normal
				})?.Dispose();
			}
			catch (Exception)
			{
			}
		}
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		_closing = true;
		_debounce.Stop();
		if (_hwnd != IntPtr.Zero)
		{
			GlassInterop.SetBlur(_hwnd, on: false);
		}
		base.OnClosing(e);
	}

	protected override void OnClosed(EventArgs e)
	{
		_ev?.Dispose();
		if (_open == this)
		{
			_open = null;
		}
		base.OnClosed(e);
	}

	public static async Task<RenderTargetBitmap> RenderOffscreenAsync(string query, double scale = 1.0)
	{
		KutiDock.Mac.Core.Theme.Refresh();
		CommandPaletteWindow win = new CommandPaletteWindow(null, interactive: false);
		try
		{
			win._box.Text = query ?? "";
			win._placeholder.Visibility = ((!string.IsNullOrEmpty(win._box.Text)) ? Visibility.Collapsed : Visibility.Visible);
			await win.RunQueryAsync(win._box.Text);
			win._panel.Background = (win._spec.Acrylic ? ((Brush)MenuBarGlassTheme.VerticalGradient(win._spec.PopupSlideFillStops, ensureHitTest: true)) : ((Brush)MenuBarGlassTheme.FrozenBrush(win._spec.PopupOpaqueFillArgb)));
			win._panel.RenderTransform = Transform.Identity;
			win._box.ApplyTemplate();
			win._panel.Measure(new Size(680.0, double.PositiveInfinity));
			Size desiredSize = win._panel.DesiredSize;
			win._panel.Arrange(new Rect(0.0, 0.0, desiredSize.Width, desiredSize.Height));
			win._panel.UpdateLayout();
			int pixelWidth = Math.Max(1, (int)Math.Ceiling(desiredSize.Width * scale));
			int pixelHeight = Math.Max(1, (int)Math.Ceiling(desiredSize.Height * scale));
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, 96.0 * scale, 96.0 * scale, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(win._panel);
			return renderTargetBitmap;
		}
		finally
		{
			win._closing = true;
			win._ev?.Dispose();
		}
	}
}
