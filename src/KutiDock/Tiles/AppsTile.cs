using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using KutiDock.Mac.UI;

namespace KutiDock.Tiles;

internal sealed class AppsTile : Tile
{
	private sealed class Slot
	{
		public FrameworkElement Outer;

		public ScaleTransform Scale;

		public TranslateTransform Lift;

		public Image Img;

		public string Key;

		public double Cur = 1.0;

		public double Vel;

		public TranslateTransform Shift;

		public TranslateTransform Spread;

		public ScaleTransform Poof;
	}

	private sealed class AppItem
	{
		public string Key;

		public string Name;

		public string Launch;

		public string IconPath;

		public bool Pinned;

		public string TvTool;

		public bool? Tv;

		public List<nint> Windows = new List<nint>();
	}

	private readonly StackPanel _panel = new StackPanel
	{
		Orientation = Orientation.Horizontal,
		VerticalAlignment = VerticalAlignment.Center
	};

	private readonly Func<nint> _self;

	private string _signature = "";

	private ZoomLayer _zoom;

	private readonly List<Slot> _slots = new List<Slot>();

	private readonly Dictionary<string, KutiDock.Core.Bouncer> _bounce = new Dictionary<string, KutiDock.Core.Bouncer>();

	private readonly Stopwatch _clock = Stopwatch.StartNew();

	private double _last;

	private bool _looping;

	private double _lastFrameAt;

	private int _healCount;

	private readonly DispatcherTimer _guard = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(1000.0)
	};

	private List<AppItem> _pinnedCache;

	private DateTime _pinnedAt;

	private nint _fgAtPress;

	private static readonly Brush TvOnBrush = Frozen(Color.FromRgb(48, 209, 88));

	private static readonly Brush TvOffBrush = Frozen(Color.FromRgb(142, 142, 147));

	private readonly Canvas _overlay = new Canvas
	{
		IsHitTestVisible = false
	};

	private Rectangle _marker;

	private FrameworkElement _press;

	private FrameworkElement _drag;

	private Point _pressAt;

	private int _dragFrom;

	private int _dragTo;

	private bool _dragOff;

	private bool _dragEnding;

	private static readonly IEasingFunction Ease = new CubicEase
	{
		EasingMode = EasingMode.EaseOut
	};

	private static readonly Brush KillBrush = Frozen(Color.FromRgb(byte.MaxValue, 69, 58));

	public override string Id => "apps";

	private static string PinnedDir => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Internet Explorer\\Quick Launch\\User Pinned\\TaskBar");

	private static string RemovedDir => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KutiDock", "kaldirilan-sabitler");

	private static PinFolder Pins => new PinFolder(PinnedDir, RemovedDir);

	public static bool Dragging { get; private set; }

	private bool Vertical => KutiDock.Core.DockLayout.Vertical(S.Settings.Edge);

	private DependencyProperty ShiftProp
	{
		get
		{
			if (!Vertical)
			{
				return TranslateTransform.XProperty;
			}
			return TranslateTransform.YProperty;
		}
	}

	public AppsTile(Services s, Theme t, Func<nint> self)
		: base(s, t, card: false)
	{
		_self = self;
		base.Height = 48.0 * K;
		Child = new Grid
		{
			Children = 
			{
				(UIElement)_panel,
				(UIElement)_overlay
			}
		};
		_panel.Background = Brushes.Transparent;
		base.AllowDrop = true;
		base.DragEnter += OnDragOver;
		base.DragOver += OnDragOver;
		base.DragLeave += OnDragLeave;
		base.Drop += OnDrop;
		if (KutiDock.Core.DockLayout.Vertical(s.Settings.Edge))
		{
			_panel.Orientation = Orientation.Vertical;
			_panel.HorizontalAlignment = HorizontalAlignment.Center;
			base.Height = double.NaN;
			base.Width = 50.0 * K;
		}
		double num = SpreadReserve();
		_panel.Margin = (KutiDock.Core.DockLayout.Vertical(s.Settings.Edge) ? new Thickness(0.0, num, 0.0, num) : new Thickness(num, 0.0, num, 0.0));
		MinimizeGenie.Target = TargetFor;
		MinimizeGenie.Enabled = () => S.Settings.Animations;
		MinimizeGenie.Start();
		LaunchGenie.ResolveKey = ResolveKey;
		LaunchGenie.HasOpenWindows = (string key, nint except) => _slots.Any((Slot sl) => sl.Outer.Tag is AppItem appItem && AppGrouping.SameKey(appItem.Key, key) && appItem.Windows.Any((nint h) => h != except && Native.IsWindowVisible(h)));
		LaunchGenie.IconFor = (string key) => () => IconForKey(key);
		LaunchGenie.Enabled = () => S.Settings.Animations;
		LaunchGenie.Peek = () => Window.GetWindow(this) is DockWindow dockWindow && dockWindow.PeekForLaunch();
		LaunchGenie.Start();
		base.MouseMove += delegate
		{
			Loop(on: true);
		};
		base.MouseLeave += delegate
		{
			Loop(on: true);
		};
		_guard.Tick += delegate
		{
			try
			{
				Guard();
			}
			catch (Exception)
			{
			}
		};
		base.Loaded += delegate
		{
			_guard.Start();
		};
		base.Unloaded += delegate
		{
			_guard.Stop();
			try
			{
				ResetZoom();
			}
			catch (Exception)
			{
			}
		};
	}

	private void Loop(bool on)
	{
		if (on != _looping)
		{
			_looping = on;
			if (on)
			{
				_last = _clock.Elapsed.TotalSeconds;
				CompositionTarget.Rendering += Frame;
			}
			else
			{
				CompositionTarget.Rendering -= Frame;
			}
		}
	}

	private void Frame(object sender, EventArgs e)
	{
		try
		{
			FrameCore();
			_lastFrameAt = _clock.Elapsed.TotalSeconds;
		}
		catch (Exception ex)
		{
			try
			{
				ResetZoom();
			}
			catch (Exception)
			{
			}
			DiagLog("büyütme karesi hata verdi, simgeler geri yüklendi: " + ex.GetType().Name + " " + ex.Message);
		}
	}

	private static void DiagLog(string msg)
	{
		try
		{
			RotatingLog.Append(System.IO.Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} Dock simgeleri: {msg}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	private void Guard()
	{
		bool flag = false;
		foreach (Slot slot in _slots)
		{
			if (slot.Img.Opacity < 1.0)
			{
				flag = true;
				break;
			}
		}
		if (!flag)
		{
			return;
		}
		bool flag2 = !_looping || _clock.Elapsed.TotalSeconds - _lastFrameAt > 0.75;
		bool flag3 = _zoom == null || !_zoom.IsVisible || !_zoom.EnsureAbove(_self());
		if (flag2 || flag3)
		{
			ResetZoom();
			if (_healCount++ < 20)
			{
				DiagLog($"gizli kalmış simgeler geri getirildi (döngü durmuş={flag2}, katman görünmez/altta={flag3})");
			}
		}
	}

	private double SpreadReserve()
	{
		if (!S.Settings.Magnification)
		{
			return 0.0;
		}
		return DockSpread.Reserve(28.0 * K, 44.0 * K, 54.0 * K, 0.5);
	}

	private void FrameCore()
	{
		double totalSeconds = _clock.Elapsed.TotalSeconds;
		double dt = Math.Clamp(totalSeconds - _last, 0.0, 0.1);
		_last = totalSeconds;
		bool flag = KutiDock.Core.DockLayout.Vertical(S.Settings.Edge);
		KutiDock.Core.DockEdge edge = S.Settings.Edge;
		double iconSize = 28.0 * K;
		double maxSize = 44.0 * K;
		bool flag2 = ((Window.GetWindow(this) is DockWindow dockWindow) ? dockWindow.SteadyShown : base.IsVisible);
		bool flag3 = ZoomLayerPolicy.Magnify(base.IsMouseOver, S.Settings.Magnification, Dragging, flag2);
		Point position = Mouse.GetPosition(_panel);
		bool flag4 = flag3;
		(double X, double Y) tuple = KutiDock.Core.DockLayout.ZoomOrigin(edge);
		double item = tuple.X;
		double item2 = tuple.Y;
		List<ZoomLayer.Item> list = new List<ZoomLayer.Item>();
		List<Slot> list2 = new List<Slot>();
		List<double> list3 = new List<double>();
		foreach (Slot slot3 in _slots)
		{
			if (!slot3.Outer.IsLoaded)
			{
				continue;
			}
			Rect layoutSlot = LayoutInformation.GetLayoutSlot(slot3.Outer);
			double item3 = ((!flag) ? (layoutSlot.IsEmpty ? slot3.Outer.ActualWidth : layoutSlot.Width) : (layoutSlot.IsEmpty ? slot3.Outer.ActualHeight : layoutSlot.Height));
			double num = 1.0;
			if (!flag2)
			{
				slot3.Cur = 1.0;
				slot3.Vel = 0.0;
			}
			if (flag3 && !layoutSlot.IsEmpty)
			{
				double num2 = layoutSlot.Left + layoutSlot.Width / 2.0;
				double num3 = layoutSlot.Top + layoutSlot.Height / 2.0;
				num = Magnify.Scale(flag ? (position.Y - num3) : (position.X - num2), iconSize, maxSize, 1.0);
				if (double.IsNaN(num) || double.IsInfinity(num))
				{
					num = 1.0;
				}
			}
			(slot3.Cur, slot3.Vel) = Spring.Step(slot3.Cur, slot3.Vel, num, dt, (num > slot3.Cur) ? AppleMotion.MagnifyGrow : AppleMotion.MagnifyShrink);
			if (double.IsNaN(slot3.Cur) || double.IsInfinity(slot3.Cur) || double.IsNaN(slot3.Vel) || double.IsInfinity(slot3.Vel))
			{
				slot3.Cur = 1.0;
				slot3.Vel = 0.0;
			}
			if (slot3.Cur < 1.0)
			{
				slot3.Cur = 1.0;
				slot3.Vel = Math.Max(0.0, slot3.Vel);
			}
			if (Spring.Settled(slot3.Cur, slot3.Vel, num))
			{
				slot3.Cur = num;
				slot3.Vel = 0.0;
			}
			if (slot3.Cur != 1.0)
			{
				flag4 = true;
			}
			double num4 = 0.0;
			if (_bounce.TryGetValue(slot3.Key, out var value) && value.IsActive)
			{
				num4 = value.Offset(totalSeconds) * 18.0 * K;
				flag4 = true;
			}
			list.Add(new ZoomLayer.Item(slot3.Img, slot3.Img.Source, slot3.Cur, edge switch
			{
				KutiDock.Core.DockEdge.Sag => 0.0 - num4, 
				KutiDock.Core.DockEdge.Sol => num4, 
				_ => 0.0, 
			}, edge switch
			{
				KutiDock.Core.DockEdge.Ust => num4, 
				KutiDock.Core.DockEdge.Alt => 0.0 - num4, 
				_ => 0.0, 
			}, item, item2));
			list2.Add(slot3);
			list3.Add(item3);
		}
		double[] scales = list.Select((ZoomLayer.Item d) => d.Scale).ToArray();
		double[] array = ((!flag2 || Dragging) ? new double[list2.Count] : DockSpread.Offsets(scales, list3, 0.5));
		bool flag5 = false;
		for (int num5 = 0; num5 < list2.Count && num5 < array.Length; num5++)
		{
			double num6 = array[num5];
			list2[num5].Spread.X = (flag ? 0.0 : num6);
			list2[num5].Spread.Y = (flag ? num6 : 0.0);
			if (Math.Abs(num6) > 0.05)
			{
				flag5 = true;
				flag4 = true;
			}
		}
		foreach (Slot slot4 in _slots)
		{
			if (!list2.Contains(slot4))
			{
				TranslateTransform spread = slot4.Spread;
				double x = (slot4.Spread.Y = 0.0);
				spread.X = x;
			}
		}
		double pad = 46.0 * K + SpreadReserve();
		bool flag6 = flag5 || list.Exists((ZoomLayer.Item d) => d.Scale > 1.0005 || d.LiftX != 0.0 || d.LiftY != 0.0);
		bool drawn = flag6 && flag2 && (_zoom ?? (_zoom = new ZoomLayer())).Draw(this, list, pad, _self());
		if (ZoomLayerPolicy.KeepLayer(flag6, flag2, drawn))
		{
			foreach (Slot slot5 in _slots)
			{
				bool flag7 = _zoom.Drawn.Contains(slot5.Img);
				slot5.Img.Opacity = ((!flag7) ? 1 : 0);
				ScaleTransform scale = slot5.Scale;
				double x = (slot5.Scale.ScaleY = 1.0);
				scale.ScaleX = x;
				TranslateTransform lift = slot5.Lift;
				x = (slot5.Lift.Y = 0.0);
				lift.X = x;
			}
		}
		else
		{
			_zoom?.Clear();
			for (int num10 = 0; num10 < list2.Count; num10++)
			{
				Slot slot2 = list2[num10];
				slot2.Img.Opacity = 1.0;
				ScaleTransform scale2 = slot2.Scale;
				double x = (slot2.Scale.ScaleY = (flag6 ? slot2.Cur : 1.0));
				scale2.ScaleX = x;
				slot2.Lift.X = (flag6 ? list[num10].LiftX : 0.0);
				slot2.Lift.Y = (flag6 ? list[num10].LiftY : 0.0);
			}
			foreach (Slot slot6 in _slots)
			{
				if (!list2.Contains(slot6))
				{
					slot6.Img.Opacity = 1.0;
				}
			}
		}
		if (flag4)
		{
			return;
		}
		_zoom?.Clear();
		foreach (Slot slot7 in _slots)
		{
			slot7.Img.Opacity = 1.0;
			TranslateTransform spread2 = slot7.Spread;
			double x = (slot7.Spread.Y = 0.0);
			spread2.X = x;
		}
		Loop(on: false);
	}

	public void ResetZoom()
	{
		_zoom?.Clear();
		foreach (Slot slot in _slots)
		{
			slot.Cur = 1.0;
			slot.Vel = 0.0;
			slot.Img.Opacity = 1.0;
			ScaleTransform scale = slot.Scale;
			double scaleX = (slot.Scale.ScaleY = 1.0);
			scale.ScaleX = scaleX;
			TranslateTransform lift = slot.Lift;
			scaleX = (slot.Lift.Y = 0.0);
			lift.X = scaleX;
			TranslateTransform spread = slot.Spread;
			scaleX = (slot.Spread.Y = 0.0);
			spread.X = scaleX;
		}
		if (!_bounce.Values.Any((KutiDock.Core.Bouncer b) => b.IsActive))
		{
			Loop(on: false);
		}
	}

	private List<AppItem> Pinned()
	{
		if (_pinnedCache != null && (DateTime.Now - _pinnedAt).TotalSeconds < 30.0)
		{
			return _pinnedCache;
		}
		List<AppItem> list = new List<AppItem>();
		try
		{
			foreach (string item in Pins.Ordered())
			{
				var (key, text) = LinkInfo(item);
				list.Add(new AppItem
				{
					Key = key,
					Name = System.IO.Path.GetFileNameWithoutExtension(item),
					Launch = item,
					IconPath = item,
					Pinned = true,
					TvTool = (TvStatus.IsTvTool(text) ? text : null)
				});
			}
		}
		catch (Exception)
		{
		}
		_pinnedAt = DateTime.Now;
		return _pinnedCache = list;
	}

	private static (string Key, string Target) LinkInfo(string lnk)
	{
		string text = ShellIcons.LinkTarget(lnk);
		if (text != null && System.IO.Path.GetFileName(text).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase))
		{
			text = null;
		}
		(string Args, string Aumid) tuple = ShellIcons.LinkIdentity(lnk);
		string item = tuple.Args;
		string item2 = tuple.Aumid;
		string appsFolderAumid = ((text == null) ? ShellIcons.LinkAppsFolderAumid(lnk) : null);
		return (Key: AppGrouping.PinnedKey(lnk, text, item, item2, appsFolderAumid), Target: text);
	}

	public override void Refresh()
	{
		if (Dragging)
		{
			return;
		}
		List<AppItem> list = (from p in Pinned()
			select new AppItem
			{
				Key = p.Key,
				Name = p.Name,
				Launch = p.Launch,
				IconPath = p.IconPath,
				Pinned = true,
				TvTool = p.TvTool
			}).ToList();
		foreach (AppItem item in list)
		{
			if (item.TvTool != null)
			{
				item.Tv = TvDisplay.State(item.TvTool);
			}
		}
		Dictionary<string, AppItem> dictionary = list.ToDictionary((AppItem i) => i.Key, (AppItem i) => i);
		foreach (nint item2 in Native.TaskbarWindows(_self()))
		{
			Native.GetWindowThreadProcessId(item2, out var pid);
			string text = Native.ProcessPath(pid);
			if (text == null)
			{
				continue;
			}
			bool flag = System.IO.Path.GetFileName(text).Equals("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase);
			bool packaged = flag || text.Contains("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase);
			string text2 = Native.AppUserModelId(item2);
			string key = AppGrouping.WindowKey(text, text2, packaged);
			key = ResolveKey(key, Native.WindowTitle(item2), Native.ClassName(item2).StartsWith("Chrome_WidgetWin", StringComparison.Ordinal));
			string launch;
			string iconPath;
			string name;
			if (key.StartsWith("crx:"))
			{
				launch = (iconPath = "shell:AppsFolder\\" + text2);
				name = Native.WindowTitle(item2);
			}
			else if (key.StartsWith("aumid:"))
			{
				launch = (iconPath = "shell:AppsFolder\\" + text2);
				name = (flag ? Native.WindowTitle(item2) : Services.AppName(text));
			}
			else
			{
				if (flag)
				{
					continue;
				}
				launch = (iconPath = text);
				name = Services.AppName(text);
			}
			if (!dictionary.TryGetValue(key, out var value))
			{
				value = (dictionary[key] = new AppItem
				{
					Key = key,
					Name = name,
					Launch = launch,
					IconPath = iconPath
				});
				list.Add(value);
			}
			value.Windows.Add(item2);
		}
		foreach (AppItem item3 in list)
		{
			if (item3.Windows.Count > 0 && _bounce.TryGetValue(item3.Key, out var value2) && value2.IsActive)
			{
				value2.Stop(_clock.Elapsed.TotalSeconds);
			}
		}
		nint fg = Native.GetForegroundWindow();
		string text3 = string.Join("|", list.Select((AppItem i) => i.Key + ":" + i.Windows.Count + (i.Windows.Contains(fg) ? "*" : "") + ((i.TvTool != null) ? ("#tv" + (i.Tv?.ToString() ?? "?")) : "")));
		if (text3 == _signature)
		{
			UpdateHandles(list);
			return;
		}
		_signature = text3;
		_panel.Children.Clear();
		_slots.Clear();
		_zoom?.Clear();
		foreach (AppItem item4 in list)
		{
			_panel.Children.Add(MakeButton(item4, item4.Windows.Contains(fg)));
		}
		if (_bounce.Values.Any((KutiDock.Core.Bouncer b) => b.IsActive))
		{
			Loop(on: true);
		}
	}

	private void UpdateHandles(List<AppItem> items)
	{
		int num = 0;
		foreach (FrameworkElement child in _panel.Children)
		{
			if (num < items.Count)
			{
				child.Tag = items[num];
			}
			num++;
		}
	}

	private FrameworkElement MakeButton(AppItem item, bool active)
	{
		double width = 42.0 * K;
		ImageSource imageSource = ShellIcons.Get(item.IconPath) ?? ShellIcons.Generic;
		if (item.TvTool != null && item.Tv == false)
		{
			imageSource = Dimmed(imageSource);
		}
		Image image = new Image
		{
			Width = 28.0 * K,
			Height = 28.0 * K,
			Source = imageSource,
			SnapsToDevicePixels = true
		};
		RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
		UIElement child = image;
		ScaleTransform scaleTransform = new ScaleTransform(1.0, 1.0);
		TranslateTransform translateTransform = new TranslateTransform();
		FrameworkElement outer = null;
		KutiDock.Core.DockEdge edge = S.Settings.Edge;
		(double X, double Y) tuple = KutiDock.Core.DockLayout.ZoomOrigin(edge);
		double item2 = tuple.X;
		double item3 = tuple.Y;
		Border element = new Border
		{
			Child = child,
			RenderTransform = new TransformGroup
			{
				Children = 
				{
					(Transform)scaleTransform,
					(Transform)translateTransform
				}
			},
			RenderTransformOrigin = new Point(item2, item3)
		};
		Border border = new Border
		{
			Width = (double)(active ? 10 : 4) * K,
			Height = 4.0 * K,
			CornerRadius = new CornerRadius(2.0 * K),
			Background = Theme.Accent,
			VerticalAlignment = VerticalAlignment.Bottom,
			HorizontalAlignment = HorizontalAlignment.Center,
			Margin = new Thickness(0.0, 0.0, 0.0, 1.0 * K),
			Visibility = ((item.Windows.Count <= 0) ? Visibility.Hidden : Visibility.Visible)
		};
		if (KutiDock.Core.DockLayout.Vertical(edge))
		{
			border.Width = 4.0 * K;
			border.Height = (double)(active ? 10 : 4) * K;
			border.VerticalAlignment = VerticalAlignment.Center;
			border.HorizontalAlignment = ((edge != KutiDock.Core.DockEdge.Sol) ? HorizontalAlignment.Right : HorizontalAlignment.Left);
			border.Margin = ((edge == KutiDock.Core.DockEdge.Sol) ? new Thickness(1.0 * K, 0.0, 0.0, 0.0) : new Thickness(0.0, 0.0, 1.0 * K, 0.0));
		}
		bool flag = item.Windows.Count == 0;
		if (flag)
		{
			width = 39.0 * K;
		}
		Grid grid = new Grid
		{
			Width = width,
			Height = (double)(flag ? 39 : 46) * K
		};
		grid.Children.Add(element);
		grid.Children.Add(border);
		if (item.TvTool != null)
		{
			AddTvBadge(grid, item.Tv);
		}
		Border btn = new Border
		{
			Width = width,
			Height = (double)(flag ? 39 : 46) * K,
			CornerRadius = new CornerRadius((double)(flag ? 13 : 10) * K),
			Background = Brushes.Transparent,
			Child = grid,
			Tag = item,
			Cursor = Cursors.Hand,
			ToolTip = ((item.TvTool != null) ? TvStatus.Tooltip(item.Tv) : WindowPicker.Tooltip(item.Windows.Count, (item.Windows.Count > 0) ? Native.WindowTitle(item.Windows[0]) : null, item.Name))
		};
		outer = btn;
		if (flag)
		{
			outer = new Border
			{
				Width = 50.0 * K,
				Height = 48.0 * K,
				CornerRadius = new CornerRadius(16.0 * K),
				Background = (T.Glass ? Brushes.Transparent : T.TileBg),
				BorderBrush = (T.Glass ? null : T.TileBorder),
				BorderThickness = new Thickness(1.0),
				Child = btn,
				Tag = item,
				Margin = (KutiDock.Core.DockLayout.Vertical(edge) ? new Thickness(0.0, 2.0 * K, 0.0, 2.0 * K) : new Thickness(2.0 * K, 0.0, 2.0 * K, 0.0))
			};
		}
		TranslateTransform translateTransform2 = new TranslateTransform();
		ScaleTransform scaleTransform2 = new ScaleTransform(1.0, 1.0);
		TranslateTransform translateTransform3 = new TranslateTransform();
		outer.RenderTransform = new TransformGroup
		{
			Children = 
			{
				(Transform)scaleTransform2,
				(Transform)translateTransform2,
				(Transform)translateTransform3
			}
		};
		outer.RenderTransformOrigin = new Point(0.5, 0.5);
		_slots.Add(new Slot
		{
			Outer = outer,
			Scale = scaleTransform,
			Lift = translateTransform,
			Img = image,
			Key = item.Key,
			Shift = translateTransform2,
			Poof = scaleTransform2,
			Spread = translateTransform3
		});
		DispatcherTimer hover = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(450.0)
		};
		hover.Tick += delegate
		{
			hover.Stop();
			if (btn.IsMouseOver)
			{
				Preview((AppItem)outer.Tag, btn);
			}
		};
		btn.MouseEnter += delegate
		{
			btn.Background = T.TileHover;
			hover.Start();
		};
		btn.MouseLeave += delegate
		{
			btn.Background = Brushes.Transparent;
			hover.Stop();
		};
		btn.PreviewMouseLeftButtonDown += delegate(object _, MouseButtonEventArgs e)
		{
			_fgAtPress = Native.GetForegroundWindow();
			_press = outer;
			_pressAt = e.GetPosition(_panel);
		};
		btn.MouseMove += delegate(object _, MouseEventArgs e)
		{
			DragMove(outer, btn, e);
		};
		btn.LostMouseCapture += delegate
		{
			if (_drag != null && !_dragEnding)
			{
				CancelDrag();
			}
		};
		btn.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			e.Handled = true;
			if (!EndDrag(outer, btn, e))
			{
				Click((AppItem)outer.Tag, btn);
			}
		};
		btn.MouseRightButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			WindowPreview.CloseCurrent();
			Menu((AppItem)outer.Tag, btn);
			e.Handled = true;
		};
		return outer;
	}

	private static Brush Frozen(Color c)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(c);
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private void AddTvBadge(Grid grid, bool? on)
	{
		if (on == true)
		{
			grid.Children.Add(new Ellipse
			{
				Width = 9.0 * K,
				Height = 9.0 * K,
				Fill = TvOnBrush,
				Stroke = Frozen(Color.FromArgb(230, byte.MaxValue, byte.MaxValue, byte.MaxValue)),
				StrokeThickness = 1.3 * K,
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Top,
				Margin = new Thickness(0.0, 3.0 * K, 3.0 * K, 0.0),
				IsHitTestVisible = false
			});
			return;
		}
		string text = TvStatus.Badge(on);
		if (text != null)
		{
			grid.Children.Add(new Border
			{
				Background = TvOffBrush,
				CornerRadius = new CornerRadius(4.0 * K),
				Padding = new Thickness(3.5 * K, 0.0, 3.5 * K, 0.5 * K),
				HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Bottom,
				Margin = new Thickness(0.0, 0.0, 0.0, 0.5 * K),
				IsHitTestVisible = false,
				Child = new TextBlock
				{
					Text = text,
					FontSize = 7.5 * K,
					FontWeight = FontWeights.SemiBold,
					Foreground = Brushes.White
				}
			});
		}
	}

	private static ImageSource Dimmed(ImageSource src)
	{
		if (!(src is BitmapSource bitmapSource))
		{
			return src;
		}
		try
		{
			Rect rect = new Rect(0.0, 0.0, bitmapSource.Width, bitmapSource.Height);
			FormatConvertedBitmap imageSource = new FormatConvertedBitmap(bitmapSource, PixelFormats.Gray8, null, 0.0);
			DrawingImage drawingImage = new DrawingImage(new DrawingGroup
			{
				Opacity = 0.42,
				OpacityMask = new ImageBrush(bitmapSource),
				Children = { (Drawing)new ImageDrawing(imageSource, rect) }
			});
			drawingImage.Freeze();
			return drawingImage;
		}
		catch (Exception)
		{
			return src;
		}
	}

	private void ToggleTv(AppItem it)
	{
		try
		{
			Process.Start(new ProcessStartInfo(it.Launch)
			{
				UseShellExecute = true
			});
		}
		catch (Exception)
		{
			return;
		}
		int[] recheckAfterClickMs = TvStatus.RecheckAfterClickMs;
		foreach (int num in recheckAfterClickMs)
		{
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(num)
			};
			string tool = it.TvTool;
			t.Tick += delegate
			{
				t.Stop();
				TvDisplay.Read(tool);
				_signature = "";
				try
				{
					Refresh();
				}
				catch (Exception)
				{
				}
			};
			t.Start();
		}
	}

	private void Click(AppItem it, FrameworkElement target)
	{
		if (it.TvTool != null && it.Launch != null)
		{
			ToggleTv(it);
			return;
		}
		List<nint> list = it.Windows.Where(Native.IsWindowVisible).ToList();
		if (list.Count == 0)
		{
			Launch(it, target);
			return;
		}
		nint num = ((_fgAtPress != IntPtr.Zero) ? _fgAtPress : Native.GetForegroundWindow());
		_fgAtPress = IntPtr.Zero;
		int num2 = list.IndexOf(num);
		if (WindowPicker.Decide(list.Count, num2 >= 0) == AppClick.Picker)
		{
			Preview(it, target);
			return;
		}
		if (num2 >= 0)
		{
			WindowPreview.CloseCurrent();
			if (!Genie(num, target, restore: false))
			{
				Native.ShowWindow(num, 6);
			}
			_signature = "";
			return;
		}
		nint num3 = list.FirstOrDefault((nint h) => Native.IsIconic(h) && ClassicGenie.HasCapture(h));
		if (num3 != IntPtr.Zero && Genie(num3, target, restore: true))
		{
			WindowPreview.CloseCurrent();
			_signature = "";
			return;
		}
		WindowPreview.CloseCurrent();
		if (!Native.IsIconic(list[0]) || !Genie(list[0], target, restore: true))
		{
			Native.Activate(list[0]);
		}
		_signature = "";
	}

	private (RECT, KutiDock.Mac.Core.DockEdge, nint)? TargetFor(nint hwnd)
	{
		try
		{
			KutiDock.Mac.Core.DockEdge? dockEdge = S.Settings.Edge switch
			{
				KutiDock.Core.DockEdge.Alt => KutiDock.Mac.Core.DockEdge.Bottom, 
				KutiDock.Core.DockEdge.Sol => KutiDock.Mac.Core.DockEdge.Left, 
				KutiDock.Core.DockEdge.Sag => KutiDock.Mac.Core.DockEdge.Right, 
				_ => null, 
			};
			if (!dockEdge.HasValue || PresentationSource.FromVisual(this) == null)
			{
				return null;
			}
			FrameworkElement frameworkElement = ((hwnd == IntPtr.Zero) ? null : _slots.FirstOrDefault((Slot sl) => sl.Outer.Tag is AppItem appItem && appItem.Windows.Contains(hwnd))?.Outer);
			RECT? rECT = ((frameworkElement != null) ? ScreenRect(frameworkElement) : ((RECT?)null));
			RECT? rECT2 = rECT;
			if (!rECT2.HasValue)
			{
				rECT = NewSlotRect();
			}
			return (!rECT.HasValue) ? (((RECT, KutiDock.Mac.Core.DockEdge, nint)?)null) : new(RECT, KutiDock.Mac.Core.DockEdge, nint)?((rECT.Value, dockEdge.Value, _self()));
		}
		catch (Exception)
		{
			return null;
		}
	}

	private string ResolveKey(string key, string title, bool chromium)
	{
		return AppGrouping.Resolve(key, title, chromium, from p in Pinned()
			select (Key: p.Key, Name: p.Name));
	}

	private (RECT, KutiDock.Mac.Core.DockEdge, nint)? IconForKey(string key)
	{
		FrameworkElement frameworkElement = Find();
		if (frameworkElement == null)
		{
			try
			{
				Refresh();
				UpdateLayout();
			}
			catch (Exception)
			{
			}
			frameworkElement = Find();
		}
		if (frameworkElement == null)
		{
			return TargetFor(IntPtr.Zero);
		}
		return IconTarget(frameworkElement);
		FrameworkElement Find()
		{
			return _slots.FirstOrDefault((Slot sl) => sl.Outer.Tag is AppItem appItem && AppGrouping.SameKey(appItem.Key, key))?.Outer;
		}
	}

	private (RECT, KutiDock.Mac.Core.DockEdge, nint)? IconTarget(FrameworkElement target)
	{
		try
		{
			KutiDock.Mac.Core.DockEdge? dockEdge = S.Settings.Edge switch
			{
				KutiDock.Core.DockEdge.Alt => KutiDock.Mac.Core.DockEdge.Bottom, 
				KutiDock.Core.DockEdge.Sol => KutiDock.Mac.Core.DockEdge.Left, 
				KutiDock.Core.DockEdge.Sag => KutiDock.Mac.Core.DockEdge.Right, 
				_ => null, 
			};
			if (!dockEdge.HasValue)
			{
				return null;
			}
			RECT? rECT = ScreenRect(target);
			return (!rECT.HasValue) ? (((RECT, KutiDock.Mac.Core.DockEdge, nint)?)null) : new(RECT, KutiDock.Mac.Core.DockEdge, nint)?((rECT.Value, dockEdge.Value, _self()));
		}
		catch (Exception)
		{
			return null;
		}
	}

	private RECT? ScreenRect(FrameworkElement el)
	{
		if (el == null || el.ActualWidth <= 0.0 || PresentationSource.FromVisual(el) == null)
		{
			return null;
		}
		Window window = Window.GetWindow(el);
		if (window == null)
		{
			return null;
		}
		nint handle = new WindowInteropHelper(window).Handle;
		if (handle == IntPtr.Zero || !Native.GetWindowRect(handle, out var r))
		{
			return null;
		}
		Point point = el.TransformToVisual(window).Transform(new Point(0.0, 0.0));
		Point point2 = el.TransformToVisual(window).Transform(new Point(el.ActualWidth, el.ActualHeight));
		double slideX = 0.0;
		double slideY = 0.0;
		if (window is DockWindow dockWindow && dockWindow.SlideBody?.RenderTransform is TranslateTransform translateTransform && dockWindow.SlideBody.IsDescendantOf(window) && el.IsDescendantOf(dockWindow.SlideBody))
		{
			GeneralTransform generalTransform = dockWindow.SlideBody.TransformToVisual(window);
			Point point3 = generalTransform.Transform(new Point(0.0, 0.0));
			Point point4 = generalTransform.Transform(new Point(translateTransform.X, translateTransform.Y));
			slideX = point4.X - point3.X;
			slideY = point4.Y - point3.Y;
		}
		double dpiScaleX = VisualTreeHelper.GetDpi(window).DpiScaleX;
		Box box = LaunchTarget.ToScreen(r.Left, r.Top, Math.Min(point.X, point2.X), Math.Min(point.Y, point2.Y), Math.Abs(point2.X - point.X), Math.Abs(point2.Y - point.Y), dpiScaleX, slideX, slideY);
		return new RECT(box.Left, box.Top, box.Right, box.Bottom);
	}

	private RECT? NewSlotRect()
	{
		FrameworkElement frameworkElement = _slots.LastOrDefault()?.Outer;
		RECT? rECT = ((frameworkElement != null) ? ScreenRect(frameworkElement) : ((RECT?)null));
		RECT? rECT2 = ScreenRect(this);
		if (!rECT.HasValue && !rECT2.HasValue)
		{
			return null;
		}
		(double, double, double, double)? last;
		if (rECT.HasValue)
		{
			RECT valueOrDefault = rECT.GetValueOrDefault();
			last = (valueOrDefault.Left, valueOrDefault.Top, valueOrDefault.Right - valueOrDefault.Left, valueOrDefault.Bottom - valueOrDefault.Top);
		}
		else
		{
			last = null;
		}
		RECT rECT3 = rECT2 ?? rECT.Value;
		double num = 42.0 * K;
		Window window = Window.GetWindow(this);
		(double, double, double, double) tuple = LaunchTarget.NextSlot(size: num * ((window != null) ? VisualTreeHelper.GetDpi(window).DpiScaleX : 1.0), last: last, vertical: KutiDock.Core.DockLayout.Vertical(S.Settings.Edge), centerX: (double)(rECT3.Left + rECT3.Right) / 2.0, centerY: (double)(rECT3.Top + rECT3.Bottom) / 2.0);
		return new RECT((int)Math.Round(tuple.Item1), (int)Math.Round(tuple.Item2), (int)Math.Round(tuple.Item1 + tuple.Item3), (int)Math.Round(tuple.Item2 + tuple.Item4));
	}

	private bool Genie(nint hwnd, FrameworkElement target, bool restore)
	{
		if (!S.Settings.Animations)
		{
			return false;
		}
		try
		{
			KutiDock.Mac.Core.DockEdge? dockEdge = S.Settings.Edge switch
			{
				KutiDock.Core.DockEdge.Alt => KutiDock.Mac.Core.DockEdge.Bottom, 
				KutiDock.Core.DockEdge.Sol => KutiDock.Mac.Core.DockEdge.Left, 
				KutiDock.Core.DockEdge.Sag => KutiDock.Mac.Core.DockEdge.Right, 
				_ => null, 
			};
			if (!dockEdge.HasValue || !target.IsVisible)
			{
				return false;
			}
			Point point = target.PointToScreen(new Point(0.0, 0.0));
			Point point2 = target.PointToScreen(new Point(target.ActualWidth, target.ActualHeight));
			RECT icon = new RECT((int)Math.Min(point.X, point2.X), (int)Math.Min(point.Y, point2.Y), (int)Math.Max(point.X, point2.X), (int)Math.Max(point.Y, point2.Y));
			return restore ? ClassicGenie.Restore(hwnd, icon, dockEdge.Value, _self()) : ClassicGenie.Minimize(hwnd, icon, dockEdge.Value, _self());
		}
		catch (Exception)
		{
			return false;
		}
	}

	private void Preview(AppItem it, FrameworkElement anchor)
	{
		if (it.Windows.Count != 0)
		{
			WindowPreview.Open(it.Key, it.Windows, img(it) ?? ShellIcons.Generic, anchor, S.Settings.Edge);
		}
	}

	private void Launch(AppItem it, FrameworkElement anchor = null)
	{
		if (it.Launch == null)
		{
			return;
		}
		if (it.Windows.Count == 0 && S.Settings.Animations)
		{
			if (!_bounce.TryGetValue(it.Key, out var value))
			{
				value = (_bounce[it.Key] = new KutiDock.Core.Bouncer());
			}
			value.Start(KutiDock.Core.BounceKind.Launch, _clock.Elapsed.TotalSeconds);
			Loop(on: true);
			if (anchor != null)
			{
				LaunchGenie.Expect(it.Key, () => (anchor.IsVisible ? IconTarget(anchor) : (((RECT, KutiDock.Mac.Core.DockEdge, nint)?)null)) ?? IconForKey(it.Key));
			}
		}
		try
		{
			Process.Start(new ProcessStartInfo(it.Launch)
			{
				UseShellExecute = true
			});
		}
		catch (Exception)
		{
		}
	}

	private static string RevealPath(AppItem it)
	{
		foreach (nint window in it.Windows)
		{
			Native.GetWindowThreadProcessId(window, out var pid);
			string text = Native.ProcessPath(pid);
			if (!string.IsNullOrEmpty(text) && File.Exists(text))
			{
				return text;
			}
		}
		if (string.IsNullOrEmpty(it.Launch) || (!File.Exists(it.Launch) && !Directory.Exists(it.Launch)))
		{
			return null;
		}
		return it.Launch;
	}

	private void Menu(AppItem it, FrameworkElement target)
	{
		ContextMenu contextMenu = new ContextMenu();
		OutsideCloser.Attach(contextMenu, S.Settings.Edge);
		nint foregroundWindow = Native.GetForegroundWindow();
		foreach (nint h in it.Windows.Where(Native.IsWindowVisible).ToList())
		{
			string text = Native.WindowTitle(h);
			MenuItem menuItem = new MenuItem
			{
				Header = ((text.Length > 60) ? (text.Substring(0, 60) + "…") : text),
				FontWeight = ((h == foregroundWindow) ? FontWeights.SemiBold : FontWeights.Normal)
			};
			ImageSource imageSource = img(it);
			if (imageSource != null)
			{
				menuItem.Icon = new Image
				{
					Source = imageSource,
					Width = 16.0,
					Height = 16.0
				};
			}
			menuItem.Click += delegate
			{
				Native.Activate(h);
				_signature = "";
			};
			contextMenu.Items.Add(menuItem);
		}
		if (it.Windows.Count > 0)
		{
			contextMenu.Items.Add(new Separator());
		}
		if (it.Launch != null)
		{
			MenuItem menuItem2 = new MenuItem
			{
				Header = ((it.Windows.Count > 0) ? "Yeni pencere" : "Aç")
			};
			menuItem2.Click += delegate
			{
				Launch(it);
			};
			contextMenu.Items.Add(menuItem2);
		}
		if (it.Windows.Count > 0)
		{
			MenuItem menuItem3 = new MenuItem
			{
				Header = ((it.Windows.Count > 1) ? "Tüm pencereleri kapat" : "Pencereyi kapat")
			};
			menuItem3.Click += delegate
			{
				foreach (nint window in it.Windows)
				{
					Native.PostMessage(window, 16u, IntPtr.Zero, IntPtr.Zero);
				}
			};
			contextMenu.Items.Add(menuItem3);
		}
		string where = RevealPath(it);
		if (where != null || it.Windows.Count > 0)
		{
			if (contextMenu.Items.Count > 0)
			{
				ItemCollection items = contextMenu.Items;
				if (!(items[items.Count - 1] is Separator))
				{
					contextMenu.Items.Add(new Separator());
				}
			}
			if (where != null)
			{
				MenuItem menuItem4 = new MenuItem
				{
					Header = "Dosya konumunu göster"
				};
				menuItem4.Click += delegate
				{
					MenuCommands.Reveal(where);
				};
				contextMenu.Items.Add(menuItem4);
			}
			if (it.Windows.Count > 0)
			{
				MenuItem menuItem5 = new MenuItem
				{
					Header = it.Name + " hakkında…"
				};
				nint first = it.Windows[0];
				string nm = it.Name;
				menuItem5.Click += delegate
				{
					AboutWindow.Show(MenuCommands.About(first, nm));
				};
				contextMenu.Items.Add(menuItem5);
			}
		}
		if (it.Pinned || it.Launch != null)
		{
			if (contextMenu.Items.Count > 0)
			{
				ItemCollection items2 = contextMenu.Items;
				if (!(items2[items2.Count - 1] is Separator))
				{
					contextMenu.Items.Add(new Separator());
				}
			}
			MenuItem menuItem6 = new MenuItem
			{
				Header = (it.Pinned ? "Dock'tan kaldır" : "Dock'a sabitle")
			};
			menuItem6.Click += delegate
			{
				if (it.Pinned)
				{
					Unpin(it);
				}
				else
				{
					PinRunning(it);
				}
			};
			contextMenu.Items.Add(menuItem6);
		}
		if (it.Windows.Count > 0 && TaskKiller.Kind(it.Key, it.Windows) != KillKind.None)
		{
			contextMenu.Items.Add(new Separator());
			MenuItem menuItem7 = new MenuItem
			{
				Header = "Görevi sonlandır",
				Foreground = KillBrush
			};
			string key = it.Key;
			string name = it.Name;
			List<nint> allWins = it.Windows.ToList();
			menuItem7.Click += delegate
			{
				WindowPreview.CloseCurrent();
				TaskKiller.End(key, name, allWins);
				_signature = "";
			};
			contextMenu.Items.Add(menuItem7);
		}
		contextMenu.PlacementTarget = target;
		contextMenu.Placement = Pop.Placement(S.Settings.Edge);
		contextMenu.IsOpen = true;
	}

	private void PinsChanged()
	{
		_pinnedCache = null;
		_signature = "";
		try
		{
			Refresh();
		}
		catch (Exception)
		{
		}
	}

	private void Unpin(AppItem it)
	{
		if (it.Pinned && it.Launch != null)
		{
			try
			{
				Pins.Remove(it.Launch);
			}
			catch (Exception)
			{
			}
			PinsChanged();
		}
	}

	private static IEnumerable<string> ShortcutRoots()
	{
		return new string[4]
		{
			Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
			Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu),
			Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
			Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
		};
	}

	private void PinRunning(AppItem it, int index = int.MaxValue)
	{
		string key = it.Key;
		string name = it.Name;
		string target = it.Launch;
		Task.Run(delegate
		{
			try
			{
				string text = PinFolder.FindShortcut(key, PinFolder.Shortcuts(ShortcutRoots()), (string l) => LinkInfo(l).Key);
				if (text != null)
				{
					Pins.AddCopy(text, index);
				}
				else
				{
					Pins.AddNew(name, delegate(string path)
					{
						ShellIcons.CreateLink(path, target);
					}, index);
				}
			}
			catch (Exception)
			{
			}
			base.Dispatcher.BeginInvoke(new Action(PinsChanged));
		});
	}

	private int PinPath(string path, int index)
	{
		string text = System.IO.Path.GetExtension(path).ToLowerInvariant();
		bool flag = Directory.Exists(path);
		string key = (flag ? null : ((text == ".exe") ? path.ToLowerInvariant() : ((text == ".lnk") ? LinkInfo(path).Key : path.ToLowerInvariant())));
		List<AppItem> list = Pinned();
		int num = ((key == null) ? (-1) : list.FindIndex((AppItem p) => AppGrouping.SameKey(p.Key, key)));
		if (num >= 0)
		{
			int num2 = PinFolder.MoveTarget(num, index);
			Pins.Move(list[num].Launch, num2);
			_pinnedCache = null;
			return num2 + 1;
		}
		if (text == ".lnk" || text == ".url")
		{
			Pins.AddCopy(path, index);
		}
		else
		{
			object obj;
			if (!flag)
			{
				obj = Services.AppName(path);
			}
			else
			{
				string name = new DirectoryInfo(path).Name;
				obj = ((name != null && name.Length > 0) ? name : path);
			}
			string text2 = (string)obj;
			if (string.IsNullOrWhiteSpace(text2))
			{
				text2 = System.IO.Path.GetFileNameWithoutExtension(path);
			}
			Pins.AddNew(text2, delegate(string p)
			{
				ShellIcons.CreateLink(p, path);
			}, index);
		}
		_pinnedCache = null;
		return index + 1;
	}

	private static List<string> DroppedPaths(IDataObject data)
	{
		try
		{
			if (data.GetDataPresent(DataFormats.FileDrop) && data.GetData(DataFormats.FileDrop) is string[] source)
			{
				return source.Where(PinFolder.CanPin).ToList();
			}
		}
		catch (Exception)
		{
		}
		return new List<string>();
	}

	private double Along(Point p)
	{
		if (!Vertical)
		{
			return p.X;
		}
		return p.Y;
	}

	private List<(double Start, double Size)> PinnedSlots()
	{
		return (from sl in _slots
			where sl.Outer.Tag is AppItem appItem && appItem.Pinned
			select LayoutInformation.GetLayoutSlot(sl.Outer) into r
			select (!Vertical) ? (r.Left, r.Width) : (r.Top, r.Height)).ToList();
	}

	private void OnDragOver(object sender, DragEventArgs e)
	{
		e.Handled = true;
		if (_drag != null || DroppedPaths(e.Data).Count == 0)
		{
			e.Effects = DragDropEffects.None;
			return;
		}
		e.Effects = DragDropEffects.Link;
		Dragging = true;
		ShowGap(PinFolder.InsertIndex(PinnedSlots(), Along(e.GetPosition(_panel))));
	}

	private void OnDragLeave(object sender, DragEventArgs e)
	{
		e.Handled = true;
		Point position = e.GetPosition(this);
		if (!(position.X >= 0.0) || !(position.Y >= 0.0) || !(position.X < base.ActualWidth) || !(position.Y < base.ActualHeight))
		{
			ClearGap();
			Dragging = false;
		}
	}

	private void OnDrop(object sender, DragEventArgs e)
	{
		e.Handled = true;
		List<string> list = DroppedPaths(e.Data);
		int index = PinFolder.InsertIndex(PinnedSlots(), Along(e.GetPosition(_panel)));
		ClearGap();
		Dragging = false;
		if (list.Count == 0)
		{
			return;
		}
		e.Effects = DragDropEffects.Link;
		foreach (string item in list)
		{
			try
			{
				index = PinPath(item, index);
			}
			catch (Exception)
			{
			}
		}
		PinsChanged();
	}

	private static void Animate(DependencyObject o, DependencyProperty p, double to, double ms = 220.0)
	{
		((IAnimatable)o).BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms))
		{
			EasingFunction = Ease
		});
	}

	private void ShowGap(int index)
	{
		double num = 24.0 * K;
		for (int i = 0; i < _slots.Count; i++)
		{
			Animate(_slots[i].Shift, ShiftProp, (i < index) ? ((0.0 - num) / 2.0) : (num / 2.0));
		}
		List<(double, double)> list = PinnedSlots();
		double num2;
		if (list.Count != 0)
		{
			if (index != 0)
			{
				if (index < list.Count)
				{
					num2 = (list[index - 1].Item1 + list[index - 1].Item2 + list[index].Item1) / 2.0;
				}
				else
				{
					num2 = list[list.Count - 1].Item1 + list[list.Count - 1].Item2;
				}
			}
			else
			{
				num2 = list[0].Item1;
			}
		}
		else
		{
			num2 = 0.0;
		}
		double num3 = num2 + (Vertical ? _panel.Margin.Top : _panel.Margin.Left);
		if (_marker == null)
		{
			_marker = new Rectangle
			{
				Fill = Theme.Accent,
				RadiusX = 1.5 * K,
				RadiusY = 1.5 * K,
				Opacity = 0.0
			};
			_overlay.Children.Add(_marker);
		}
		double num4 = 30.0 * K;
		double num5 = 3.0 * K;
		_marker.Width = (Vertical ? num4 : num5);
		_marker.Height = (Vertical ? num5 : num4);
		if (Vertical)
		{
			Canvas.SetLeft(_marker, (_panel.ActualWidth - num4) / 2.0);
			Animate(_marker, Canvas.TopProperty, num3 - num5 / 2.0, 120.0);
		}
		else
		{
			Canvas.SetTop(_marker, (_panel.ActualHeight - num4) / 2.0);
			Animate(_marker, Canvas.LeftProperty, num3 - num5 / 2.0, 120.0);
		}
		Animate(_marker, UIElement.OpacityProperty, 1.0, 160.0);
	}

	private void ClearGap()
	{
		foreach (Slot slot in _slots)
		{
			Animate(slot.Shift, ShiftProp, 0.0);
		}
		if (_marker != null)
		{
			Animate(_marker, UIElement.OpacityProperty, 0.0, 160.0);
		}
	}

	private void DragMove(FrameworkElement outer, FrameworkElement btn, MouseEventArgs e)
	{
		if (e.LeftButton != MouseButtonState.Pressed)
		{
			_press = null;
			return;
		}
		Point position = e.GetPosition(_panel);
		if (_drag == null)
		{
			if (_press != outer || !(outer.Tag is AppItem { Pinned: not false }) || (Math.Abs(position.X - _pressAt.X) < 6.0 * K && Math.Abs(position.Y - _pressAt.Y) < 6.0 * K))
			{
				return;
			}
			_dragFrom = (_dragTo = _slots.FindIndex((Slot sl) => sl.Outer == outer));
			if (_dragFrom < 0)
			{
				return;
			}
			_drag = outer;
			_dragOff = false;
			Dragging = true;
			WindowPreview.CloseCurrent();
			_zoom?.Clear();
			Panel.SetZIndex(outer, 1);
			btn.CaptureMouse();
		}
		Slot slot = _slots[_dragFrom];
		slot.Shift.BeginAnimation(TranslateTransform.XProperty, null);
		slot.Shift.BeginAnimation(TranslateTransform.YProperty, null);
		slot.Shift.X = position.X - _pressAt.X;
		slot.Shift.Y = position.Y - _pressAt.Y;
		bool flag = S.Settings.Edge switch
		{
			KutiDock.Core.DockEdge.Alt => 0.0 - position.Y, 
			KutiDock.Core.DockEdge.Ust => position.Y - _panel.ActualHeight, 
			KutiDock.Core.DockEdge.Sol => position.X - _panel.ActualWidth, 
			_ => 0.0 - position.X, 
		} > 40.0 * K;
		if (flag != _dragOff)
		{
			_dragOff = flag;
			Animate(outer, UIElement.OpacityProperty, flag ? 0.35 : 1.0, 150.0);
		}
		List<(double, double)> list = PinnedSlots();
		_dragTo = (flag ? _dragFrom : PinFolder.MoveTarget(_dragFrom, PinFolder.InsertIndex(list, Along(position))));
		double item = list[_dragFrom].Item2;
		for (int num = 0; num < list.Count; num++)
		{
			if (num != _dragFrom)
			{
				double to = ((num > _dragFrom && num <= _dragTo) ? (0.0 - item) : ((num < _dragFrom && num >= _dragTo) ? item : 0.0));
				Animate(_slots[num].Shift, ShiftProp, to);
			}
		}
	}

	private bool EndDrag(FrameworkElement outer, FrameworkElement btn, MouseButtonEventArgs e)
	{
		_press = null;
		if (_drag == null)
		{
			return false;
		}
		AppItem it = _drag.Tag as AppItem;
		FrameworkElement drag = _drag;
		int dragFrom = _dragFrom;
		int dragTo = _dragTo;
		bool dragOff = _dragOff;
		_dragEnding = true;
		btn.ReleaseMouseCapture();
		_dragEnding = false;
		_drag = null;
		if (dragOff && it != null)
		{
			Slot slot = _slots[dragFrom];
			Animate(slot.Poof, ScaleTransform.ScaleXProperty, 1.4, 200.0);
			Animate(slot.Poof, ScaleTransform.ScaleYProperty, 1.4, 200.0);
			Animate(drag, UIElement.OpacityProperty, 0.0, 200.0);
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(220.0)
			};
			t.Tick += delegate
			{
				t.Stop();
				Dragging = false;
				Unpin(it);
			};
			t.Start();
			return true;
		}
		Dragging = false;
		if (it != null && dragTo != dragFrom)
		{
			try
			{
				Pins.Move(it.Launch, dragTo);
			}
			catch (Exception)
			{
			}
			PinsChanged();
			return true;
		}
		CancelDrag();
		return true;
	}

	private void CancelDrag()
	{
		FrameworkElement drag = _drag;
		_drag = null;
		_press = null;
		Dragging = false;
		foreach (Slot slot in _slots)
		{
			Animate(slot.Shift, TranslateTransform.XProperty, 0.0);
			Animate(slot.Shift, TranslateTransform.YProperty, 0.0);
		}
		if (drag != null)
		{
			Animate(drag, UIElement.OpacityProperty, 1.0, 150.0);
			Panel.SetZIndex(drag, 0);
		}
	}

	private static ImageSource img(AppItem it)
	{
		if (it.IconPath != null)
		{
			return ShellIcons.Get(it.IconPath);
		}
		return null;
	}
}
