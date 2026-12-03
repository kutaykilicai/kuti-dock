using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Core.Buds;
using KutiDock.Tiles;

namespace KutiDock.Buds;

internal sealed class BudsPanel
{
	private sealed class Palette
	{
		public Brush Bg;

		public Brush Card;

		public Brush Text;

		public Brush Border;

		public Brush Track;

		public Brush SegBg;

		public static Palette Current()
		{
			if (!Native.SystemDark())
			{
				return new Palette
				{
					Bg = Theme.B("#F2F2F7"),
					Card = Theme.B("#FFFFFF"),
					Text = Theme.B("#1C1C1E"),
					Border = Theme.B("#14000000"),
					Track = Theme.B("#1F787880"),
					SegBg = Theme.B("#E5E5EA")
				};
			}
			return new Palette
			{
				Bg = Theme.B("#1C1C1E"),
				Card = Theme.B("#2C2C2E"),
				Text = Theme.B("#FFFFFF"),
				Border = Theme.B("#26FFFFFF"),
				Track = Theme.B("#33FFFFFF"),
				SegBg = Theme.B("#1F1F21")
			};
		}
	}

	private static readonly FontFamily HigFont = new FontFamily("Segoe UI Variable Text, Segoe UI Variable Display, Segoe UI");

	private static readonly Brush Accent = Theme.B("#0A84FF");

	private static readonly Brush Green = Theme.B("#30D158");

	private static readonly Brush Orange = Theme.B("#FF9F0A");

	private static readonly Brush Red = Theme.B("#FF453A");

	private static readonly Brush Secondary = Theme.B("#8E8E93");

	private readonly Palette _p = Palette.Current();

	private readonly bool _adaptiveExperimental;

	private readonly Action<BudsNoiseMode> _onNoise;

	private readonly Action<bool> _onFindToggle;

	private readonly Action _onDisconnect;

	private readonly TextBlock _title;

	private readonly TextBlock _headStatus;

	private readonly (TextBlock Pct, TextBlock Hint, Bar Bar) _left;

	private readonly (TextBlock Pct, TextBlock Hint, Bar Bar) _right;

	private readonly (TextBlock Pct, TextBlock Hint, Bar Bar) _case;

	private readonly UIElement _controlsCard;

	private readonly UIElement _unavailableCard;

	private readonly TextBlock _unavailText;

	private readonly TextBlock _unavailHint;

	private readonly Dictionary<BudsNoiseMode, (Border Box, TextBlock Label, TextBlock Sub)> _segments = new Dictionary<BudsNoiseMode, (Border, TextBlock, TextBlock)>();

	private readonly Border _findBtn;

	private readonly TextBlock _findBtnText;

	private readonly DispatcherTimer _optimisticTimer;

	private BudsNoiseMode? _confirmedMode;

	private BudsNoiseMode? _optimisticMode;

	private bool _ringing;

	public Popup Popup { get; }

	public BudsPanel(FrameworkElement anchor, DockEdge edge, string deviceName, bool adaptiveExperimental, BudsSppState sppState, BudsStatus status, bool ringing, Action<BudsNoiseMode> onNoise, Action<bool> onFindToggle, Action onDisconnect)
	{
		_adaptiveExperimental = adaptiveExperimental;
		_onNoise = onNoise;
		_onFindToggle = onFindToggle;
		_onDisconnect = onDisconnect;
		_optimisticTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(1600.0)
		};
		_optimisticTimer.Tick += delegate
		{
			_optimisticTimer.Stop();
			_optimisticMode = null;
			RenderSegments();
		};
		StackPanel stackPanel = new StackPanel
		{
			Width = 304.0
		};
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 12.0)
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel2.Children.Add(new Ellipse
		{
			Width = 7.0,
			Height = 7.0,
			Fill = Green,
			Margin = new Thickness(0.0, 0.0, 5.0, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		});
		_headStatus = HigText("Bağlı", 12.0, Secondary, FontWeights.Medium);
		stackPanel2.Children.Add(_headStatus);
		DockPanel.SetDock(stackPanel2, Dock.Right);
		dockPanel.Children.Add(stackPanel2);
		_title = HigText(string.IsNullOrWhiteSpace(deviceName) ? "Galaxy Buds3 Pro" : deviceName, 16.0, _p.Text, FontWeights.SemiBold, 215.0);
		dockPanel.Children.Add(_title);
		stackPanel.Children.Add(dockPanel);
		Border border = Card();
		StackPanel stackPanel3 = new StackPanel();
		_left = BatteryRow("Sol");
		_right = BatteryRow("Sağ");
		_case = BatteryRow("Kutu");
		stackPanel3.Children.Add(WrapRow(_left, first: true));
		stackPanel3.Children.Add(WrapRow(_right, first: false));
		stackPanel3.Children.Add(WrapRow(_case, first: false));
		border.Child = stackPanel3;
		stackPanel.Children.Add(border);
		Border border2 = Card();
		StackPanel stackPanel4 = new StackPanel();
		_unavailText = HigText("", 13.0, Secondary, FontWeights.SemiBold);
		_unavailText.TextWrapping = TextWrapping.Wrap;
		_unavailHint = HigText("", 11.0, Secondary);
		_unavailHint.TextWrapping = TextWrapping.Wrap;
		_unavailHint.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		stackPanel4.Children.Add(_unavailText);
		stackPanel4.Children.Add(_unavailHint);
		border2.Child = stackPanel4;
		_unavailableCard = border2;
		stackPanel.Children.Add(_unavailableCard);
		Border border3 = Card();
		StackPanel stackPanel5 = new StackPanel();
		TextBlock textBlock = HigText("Gürültü denetimi", 12.0, Secondary, FontWeights.SemiBold);
		textBlock.Margin = new Thickness(0.0, 0.0, 0.0, 8.0);
		stackPanel5.Children.Add(textBlock);
		stackPanel5.Children.Add(BuildSegmentedControl());
		_findBtnText = HigText("Kulaklığı çaldır", 13.0, _p.Text, FontWeights.SemiBold);
		_findBtnText.HorizontalAlignment = HorizontalAlignment.Center;
		_findBtn = new Border
		{
			CornerRadius = new CornerRadius(10.0),
			Background = _p.SegBg,
			Padding = new Thickness(12.0, 9.0, 12.0, 9.0),
			Margin = new Thickness(0.0, 12.0, 0.0, 0.0),
			Cursor = Cursors.Hand,
			Child = _findBtnText
		};
		_findBtn.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			_onFindToggle(!_ringing);
			e.Handled = true;
		};
		stackPanel5.Children.Add(_findBtn);
		TextBlock textBlock2 = HigText("Kulaktaysa çıkarın — ses yüksek", 11.0, Secondary);
		textBlock2.Margin = new Thickness(2.0, 6.0, 2.0, 0.0);
		textBlock2.HorizontalAlignment = HorizontalAlignment.Center;
		stackPanel5.Children.Add(textBlock2);
		border3.Child = stackPanel5;
		_controlsCard = border3;
		stackPanel.Children.Add(_controlsCard);
		TextBlock textBlock3 = HigText("Bağlantıyı kes", 13.0, Red, FontWeights.SemiBold);
		textBlock3.HorizontalAlignment = HorizontalAlignment.Center;
		Border border4 = new Border
		{
			CornerRadius = new CornerRadius(12.0),
			Background = _p.Card,
			BorderBrush = _p.Border,
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(12.0, 10.0, 12.0, 10.0),
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
			Cursor = Cursors.Hand,
			Child = textBlock3
		};
		border4.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			_onDisconnect();
			e.Handled = true;
		};
		stackPanel.Children.Add(border4);
		Popup = Pop.Make(anchor, stackPanel, edge);
		if (Popup.Child is Border border5)
		{
			border5.Background = _p.Bg;
			border5.BorderBrush = _p.Border;
			border5.BorderThickness = new Thickness(1.0);
			border5.CornerRadius = new CornerRadius(12.0);
			border5.Padding = new Thickness(16.0);
		}
		Popup.Closed += delegate
		{
			_optimisticTimer.Stop();
		};
		Update(sppState, status, ringing);
	}

	public void Update(BudsSppState sppState, BudsStatus status, bool ringing)
	{
		_ringing = ringing;
		bool flag = sppState == BudsSppState.Connected;
		BudsStatus budsStatus = (flag ? status : BudsStatus.Empty);
		UpdateBatteryRow(_left, budsStatus.BatteryLeft, flag ? budsStatus.PlacementLeft : BudsPlacement.Unknown);
		UpdateBatteryRow(_right, budsStatus.BatteryRight, flag ? budsStatus.PlacementRight : BudsPlacement.Unknown);
		UpdateBatteryRow(_case, budsStatus.BatteryCase, BudsPlacement.Unknown);
		_controlsCard.Visibility = ((!flag) ? Visibility.Collapsed : Visibility.Visible);
		_unavailableCard.Visibility = (flag ? Visibility.Collapsed : Visibility.Visible);
		if (!flag)
		{
			_unavailText.Text = BudsStatusFormat.ChannelStatusText(sppState);
			_unavailHint.Text = sppState switch
			{
				BudsSppState.Connecting => "Kulaklıkla denetim bağlantısı kuruluyor…", 
				BudsSppState.OfficialAppConnected => "Pil ve ses modu denetimi için Samsung Galaxy Buds uygulamasını kapatın.", 
				_ => "Yalnızca ses bağlantısı (bağla / kes) kullanılabilir.", 
			};
			_optimisticMode = null;
			_optimisticTimer.Stop();
			return;
		}
		BudsNoiseMode? noiseMode = status.NoiseMode;
		if (noiseMode.HasValue)
		{
			BudsNoiseMode valueOrDefault = noiseMode.GetValueOrDefault();
			if (_optimisticMode.HasValue && valueOrDefault != _optimisticMode && _confirmedMode != valueOrDefault)
			{
				_optimisticMode = null;
				_optimisticTimer.Stop();
			}
			else if (_optimisticMode == valueOrDefault)
			{
				_optimisticMode = null;
				_optimisticTimer.Stop();
			}
			_confirmedMode = valueOrDefault;
		}
		RenderSegments();
		_findBtn.Background = (ringing ? Orange : _p.SegBg);
		_findBtnText.Text = (ringing ? "Durdur" : "Kulaklığı çaldır");
		_findBtnText.Foreground = (ringing ? Brushes.White : _p.Text);
	}

	private Border BuildSegmentedControl()
	{
		List<(BudsNoiseMode, string, string)> list = new List<(BudsNoiseMode, string, string)>
		{
			(BudsNoiseMode.Anc, "Gürültü engelleme", null),
			(BudsNoiseMode.Ambient, "Ortam sesi", null),
			(BudsNoiseMode.Off, "Kapalı", null)
		};
		if (_adaptiveExperimental)
		{
			list.Add((BudsNoiseMode.Adaptive, "Uyarlanabilir", "deneysel"));
		}
		UniformGrid uniformGrid = new UniformGrid
		{
			Rows = 1,
			Columns = list.Count
		};
		foreach (var item4 in list)
		{
			BudsNoiseMode item = item4.Item1;
			string item2 = item4.Item2;
			string item3 = item4.Item3;
			TextBlock textBlock = HigText(item2, 11.0, _p.Text, FontWeights.SemiBold);
			textBlock.HorizontalAlignment = HorizontalAlignment.Center;
			textBlock.TextWrapping = TextWrapping.Wrap;
			textBlock.TextAlignment = TextAlignment.Center;
			StackPanel stackPanel = new StackPanel
			{
				VerticalAlignment = VerticalAlignment.Center,
				HorizontalAlignment = HorizontalAlignment.Center
			};
			stackPanel.Children.Add(textBlock);
			TextBlock textBlock2 = null;
			if (item3 != null)
			{
				textBlock2 = HigText(item3, 9.0, Secondary);
				textBlock2.HorizontalAlignment = HorizontalAlignment.Center;
				stackPanel.Children.Add(textBlock2);
			}
			Border border = new Border
			{
				CornerRadius = new CornerRadius(8.0),
				Padding = new Thickness(4.0, 7.0, 4.0, 7.0),
				Margin = new Thickness(2.0),
				Background = Brushes.Transparent,
				Cursor = Cursors.Hand,
				Child = stackPanel
			};
			BudsNoiseMode captured = item;
			border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
			{
				_optimisticMode = captured;
				_optimisticTimer.Stop();
				_optimisticTimer.Start();
				RenderSegments();
				_onNoise(captured);
				e.Handled = true;
			};
			_segments[captured] = (border, textBlock, textBlock2);
			uniformGrid.Children.Add(border);
		}
		return new Border
		{
			CornerRadius = new CornerRadius(10.0),
			Background = _p.SegBg,
			Padding = new Thickness(2.0),
			Child = uniformGrid
		};
	}

	private void RenderSegments()
	{
		BudsNoiseMode? budsNoiseMode = _optimisticMode ?? _confirmedMode;
		foreach (KeyValuePair<BudsNoiseMode, (Border, TextBlock, TextBlock)> segment in _segments)
		{
			bool flag = budsNoiseMode == segment.Key;
			segment.Value.Item1.Background = (flag ? Accent : Brushes.Transparent);
			segment.Value.Item2.Foreground = (flag ? Brushes.White : _p.Text);
			if (segment.Value.Item3 != null)
			{
				segment.Value.Item3.Foreground = (flag ? Theme.B("#E5FFFFFF") : Secondary);
			}
		}
	}

	private Border Card()
	{
		return new Border
		{
			CornerRadius = new CornerRadius(12.0),
			Background = _p.Card,
			BorderBrush = _p.Border,
			BorderThickness = new Thickness(1.0),
			Padding = new Thickness(12.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 10.0)
		};
	}

	private (TextBlock Pct, TextBlock Hint, Bar Bar) BatteryRow(string name)
	{
		TextBlock item = HigText("—", 12.0, _p.Text, FontWeights.SemiBold);
		TextBlock textBlock = HigText("", 11.0, Secondary);
		textBlock.Margin = new Thickness(6.0, 0.0, 0.0, 0.0);
		Bar item2 = new Bar
		{
			Height = 5.0,
			Value = 0.0,
			Track = _p.Track,
			Fill = Green,
			Margin = new Thickness(0.0, 5.0, 0.0, 0.0)
		};
		return (Pct: item, Hint: textBlock, Bar: item2);
	}

	private UIElement WrapRow((TextBlock Pct, TextBlock Hint, Bar Bar) row, bool first)
	{
		TextBlock textBlock2;
		TextBlock textBlock;
		Bar bar;
		(textBlock, textBlock2, bar) = row;
		TextBlock textBlock4;
		TextBlock textBlock3;
		Bar bar2;
		(textBlock3, textBlock4, bar2) = _left;
		object obj;
		if (textBlock != textBlock3 || textBlock2 != textBlock4 || bar != bar2)
		{
			(TextBlock Pct, TextBlock Hint, Bar Bar) tuple3 = row;
			textBlock4 = tuple3.Pct;
			textBlock3 = tuple3.Hint;
			bar2 = tuple3.Bar;
			(TextBlock Pct, TextBlock Hint, Bar Bar) right = _right;
			textBlock2 = right.Pct;
			textBlock = right.Hint;
			bar = right.Bar;
			obj = ((textBlock4 == textBlock2 && textBlock3 == textBlock && bar2 == bar) ? "Sağ" : "Kutu");
		}
		else
		{
			obj = "Sol";
		}
		string text = (string)obj;
		DockPanel dockPanel = new DockPanel();
		DockPanel.SetDock(row.Pct, Dock.Right);
		dockPanel.Children.Add(row.Pct);
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			VerticalAlignment = VerticalAlignment.Center
		};
		stackPanel.Children.Add(HigText(text, 13.0, _p.Text, FontWeights.Medium));
		stackPanel.Children.Add(row.Hint);
		dockPanel.Children.Add(stackPanel);
		return new StackPanel
		{
			Margin = new Thickness(0.0, (!first) ? 9 : 0, 0.0, 0.0),
			Children = 
			{
				(UIElement)dockPanel,
				(UIElement)row.Bar
			}
		};
	}

	private void UpdateBatteryRow((TextBlock Pct, TextBlock Hint, Bar Bar) row, int? percent, BudsPlacement placement)
	{
		var (textBlock, _, _) = row;
		object text;
		if (percent.HasValue)
		{
			int valueOrDefault = percent.GetValueOrDefault();
			text = $"%{valueOrDefault}";
		}
		else
		{
			text = "—";
		}
		textBlock.Text = (string)text;
		Bar item = row.Bar;
		double value;
		if (percent.HasValue)
		{
			int valueOrDefault2 = percent.GetValueOrDefault();
			value = Format.Clamp01((double)valueOrDefault2 / 100.0);
		}
		else
		{
			value = 0.0;
		}
		item.Value = value;
		Bar item2 = row.Bar;
		item2.Fill = BudsStatusFormat.GetBatteryTier(percent) switch
		{
			BudsStatusFormat.BatteryTier.Red => Red, 
			BudsStatusFormat.BatteryTier.Orange => Orange, 
			BudsStatusFormat.BatteryTier.Green => Green, 
			_ => _p.Track, 
		};
		row.Bar.InvalidateVisual();
		if (placement - 3 <= BudsPlacement.Wearing)
		{
			row.Hint.Text = ((percent.HasValue && percent.GetValueOrDefault() < 100) ? "⚡ Kutuda" : "Kutuda");
			row.Hint.Foreground = ((percent.HasValue && percent.GetValueOrDefault() < 100) ? Green : Secondary);
		}
		else
		{
			row.Hint.Text = BudsStatusFormat.PlacementHint(placement) ?? "";
			row.Hint.Foreground = Secondary;
		}
	}

	private static TextBlock HigText(string text, double size, Brush fg, FontWeight? weight = null, double maxW = double.PositiveInfinity)
	{
		return new TextBlock
		{
			Text = text,
			FontSize = size,
			Foreground = fg,
			FontFamily = HigFont,
			FontWeight = (weight ?? FontWeights.Normal),
			MaxWidth = maxW,
			TextTrimming = TextTrimming.CharacterEllipsis,
			VerticalAlignment = VerticalAlignment.Center
		};
	}
}
