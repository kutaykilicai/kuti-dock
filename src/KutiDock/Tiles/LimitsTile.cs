using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class LimitsTile : Tile
{
	private readonly Bar _bar;

	private readonly TextBlock _reset;

	private readonly TextBlock _pct;

	private readonly TextBlock _fresh;

	private readonly Action _openSettings;

	private Popup _popup;

	private StackPanel _ai;

	public override string Id => "ai";

	public LimitsTile(Services s, Theme t, Action openSettings)
		: base(s, t)
	{
		_openSettings = openSettings;
		Border border = new Border
		{
			Width = 36.0 * K,
			Height = 36.0 * K,
			CornerRadius = new CornerRadius(10.0 * K),
			Margin = new Thickness(0.0, 0.0, 10.0 * K, 0.0),
			Background = Theme.B("#FF0B0B0D"),
			BorderBrush = Theme.B("#33FFFFFF"),
			BorderThickness = new Thickness(1.0),
			Child = Ui.Glyph("M10,0C11,6 14,9 20,10C14,11 11,14 10,20C9,14 6,11 0,10C6,9 9,6 10,0Z", Brushes.White, 18.0 * K)
		};
		Grid g = new Grid
		{
			VerticalAlignment = VerticalAlignment.Center
		};
		double[] array = new double[4] { 58.0, 80.0, 62.0, 36.0 };
		foreach (double num in array)
		{
			g.ColumnDefinitions.Add(new ColumnDefinition
			{
				Width = new GridLength(num * K)
			});
		}
		g.RowDefinitions.Add(new RowDefinition());
		g.RowDefinitions.Add(new RowDefinition());
		_bar = new Bar
		{
			Height = 5.0 * K,
			Margin = new Thickness(0.0, 0.0, 6.0 * K, 0.0),
			VerticalAlignment = VerticalAlignment.Center,
			Track = t.Track
		};
		_reset = Txt("", 9.0, dim: true);
		_reset.HorizontalAlignment = HorizontalAlignment.Right;
		_pct = Txt("", 11.0, dim: false, FontWeights.SemiBold);
		_pct.HorizontalAlignment = HorizontalAlignment.Right;
		_fresh = Txt("", 9.0, dim: true);
		Put(Txt("Grok Bot", 10.0, dim: false, FontWeights.SemiBold), 0, 0);
		Put(_bar, 0, 1);
		Put(_reset, 0, 2);
		Put(_pct, 0, 3);
		Put(Txt("Haftalık", 10.0, dim: true), 1, 0);
		Put(_fresh, 1, 1, 3);
		Child = Tile.Row(border, g);
		base.ToolTip = "Tıkla: Cursor ve diğer yapay zekâ limitleri";
		OnClick(ShowCursor);
		S.Balances.Changed += OnBalances;
		S.Gemini.Changed += OnBalances;
		void Put(UIElement e, int r, int c, int span = 1)
		{
			Grid.SetRow(e, r);
			Grid.SetColumn(e, c);
			Grid.SetColumnSpan(e, span);
			g.Children.Add(e);
		}
	}

	public override void Refresh()
	{
		DateTimeOffset now = DateTimeOffset.Now;
		(ManualLimit Limit, bool Live) tuple = S.GrokBotLimit();
		ManualLimit item = tuple.Limit;
		bool item2 = tuple.Live;
		double? num = Limits.Fraction(item, now);
		_bar.Value = num.GetValueOrDefault();
		_bar.Fill = Color(num.GetValueOrDefault());
		_bar.InvalidateVisual();
		TextBlock pct = _pct;
		object text;
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			text = $"%{valueOrDefault * 100.0:0}";
		}
		else
		{
			text = "—";
		}
		pct.Text = (string)text;
		_reset.Text = Limits.ResetLabel(item, now);
		CursorAccount cursor = S.Cursor;
		TextBlock fresh = _fresh;
		object text2;
		if (!cursor.SignedIn || !cursor.NeedsRelogin)
		{
			if (!item2)
			{
				if (cursor.SignedIn)
				{
					SandUsage sand = cursor.Sand;
					if ((object)sand != null && !sand.Enabled)
					{
						text2 = "Grok Bot kotası yok";
						goto IL_013a;
					}
				}
				text2 = Limits.Freshness(item, now);
			}
			else
			{
				text2 = Limits.LiveFreshness(item.UpdatedAt ?? now, now);
			}
		}
		else
		{
			text2 = "yeniden giriş gerekli";
		}
		goto IL_013a;
		IL_013a:
		fresh.Text = (string)text2;
		_fresh.Foreground = ((cursor.SignedIn && cursor.NeedsRelogin) ? Theme.Orange : T.FgDim);
	}

	private void ShowCursor()
	{
		ShowCursor(fetch: true);
	}

	private void ShowCursor(bool fetch)
	{
		CursorAccount cursor = S.Cursor;
		if (fetch && cursor.SignedIn && !cursor.NeedsRelogin)
		{
			cursor.RefreshSummary().ContinueWith((Task _) => base.Dispatcher.BeginInvoke((Action)delegate
			{
				Popup popup = _popup;
				if (popup != null && popup.IsOpen)
				{
					ShowCursor(fetch: false);
				}
			}));
		}
		DateTimeOffset now = DateTimeOffset.Now;
		ManualLimit cursor2 = S.Settings.Cursor;
		double? num = Limits.Fraction(cursor2, now);
		StackPanel stackPanel = new StackPanel();
		DockPanel dockPanel = new DockPanel();
		TextBlock child = Ui.Text(S.CursorTier ?? "plan bilinmiyor", 11.0, Brushes.White, FontWeights.SemiBold);
		Border element = new Border
		{
			Background = Theme.Accent,
			CornerRadius = new CornerRadius(8.0),
			Padding = new Thickness(8.0, 2.0, 8.0, 2.0),
			Child = child
		};
		DockPanel.SetDock(element, Dock.Right);
		dockPanel.Children.Add(element);
		dockPanel.Children.Add(Ui.Text("Cursor", 15.0, Brushes.White, FontWeights.SemiBold));
		stackPanel.Children.Add(dockPanel);
		if (cursor.SignedIn)
		{
			UsageSummary summary = cursor.Summary;
			if ((object)summary != null)
			{
				AddSummary(stackPanel, summary, cursor.SummaryAt ?? now, now);
				goto IL_03f7;
			}
		}
		if (num.HasValue)
		{
			double valueOrDefault = num.GetValueOrDefault();
			DockPanel dockPanel2 = new DockPanel
			{
				Margin = new Thickness(0.0, 10.0, 0.0, 0.0)
			};
			TextBlock element2 = Ui.Text($"%{valueOrDefault * 100.0:0}", 13.0, Brushes.White, FontWeights.SemiBold);
			DockPanel.SetDock(element2, Dock.Right);
			dockPanel2.Children.Add(element2);
			dockPanel2.Children.Add(new Bar
			{
				Height = 6.0,
				Value = valueOrDefault,
				Fill = Color(valueOrDefault),
				Track = Theme.B("#33FFFFFF"),
				Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			});
			stackPanel.Children.Add(dockPanel2);
			stackPanel.Children.Add(Ui.Text("Sıfırlanma: " + Limits.ResetLabel(cursor2, now) + " · " + Limits.Freshness(cursor2, now), 11.0, Theme.B("#99F5F5F7")));
		}
		else
		{
			TextBlock textBlock = Ui.Text((cursor.SignedIn && cursor.NeedsRelogin) ? "Cursor oturumu geçersiz: Ayarlar > Limitler'den yeniden giriş yap. Şimdilik elle girilen değerler gösteriliyor." : (cursor.SignedIn ? "Cursor kullanım özeti alınıyor…" : "Kaynak yok: Ayarlar > Limitler'den \"Cursor ile giriş yap\" ya da değeri kullanım sayfasından bakıp elle gir."), 11.0, (cursor.SignedIn && cursor.NeedsRelogin) ? Theme.Orange : Theme.B("#99F5F5F7"));
			textBlock.TextWrapping = TextWrapping.Wrap;
			textBlock.MaxWidth = 280.0;
			textBlock.Margin = new Thickness(0.0, 8.0, 0.0, 0.0);
			stackPanel.Children.Add(textBlock);
		}
		goto IL_03f7;
		IL_03f7:
		(ManualLimit Limit, bool Live) tuple = S.GrokBotLimit();
		ManualLimit item = tuple.Limit;
		bool item2 = tuple.Live;
		UIElementCollection children = stackPanel.Children;
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(25, 3);
		defaultInterpolatedStringHandler.AppendLiteral("Grok Bot haftalık: ");
		double? num2 = Limits.Fraction(item, now);
		object value;
		if (num2.HasValue)
		{
			double valueOrDefault2 = num2.GetValueOrDefault();
			value = $"%{valueOrDefault2 * 100.0:0}";
		}
		else
		{
			value = "—";
		}
		defaultInterpolatedStringHandler.AppendFormatted((string?)value);
		defaultInterpolatedStringHandler.AppendLiteral(" · ");
		defaultInterpolatedStringHandler.AppendFormatted(Limits.ResetLabel(item, now));
		defaultInterpolatedStringHandler.AppendLiteral(" · ");
		defaultInterpolatedStringHandler.AppendFormatted(item2 ? "Cursor" : "elle");
		children.Add(Ui.Text(defaultInterpolatedStringHandler.ToStringAndClear(), 11.0, Theme.B("#99F5F5F7")));
		_ai = new StackPanel();
		FillAi(_ai);
		stackPanel.Children.Add(_ai);
		if (fetch)
		{
			S.Balances.Refresh(force: true);
		}
		WrapPanel wrapPanel = new WrapPanel();
		wrapPanel.Children.Add(Pop.Link("Kullanım sayfasını aç", delegate
		{
			_popup.IsOpen = false;
			Tile.Run("https://cursor.com/dashboard?tab=usage");
		}));
		wrapPanel.Children.Add(Pop.Link("Değerleri gir…", delegate
		{
			_popup.IsOpen = false;
			_openSettings();
		}));
		stackPanel.Children.Add(wrapPanel);
		if (_popup != null)
		{
			_popup.IsOpen = false;
		}
		_popup = Pop.Make(this, stackPanel, S.Settings.Edge);
		_popup.IsOpen = true;
	}

	private void OnBalances()
	{
		base.Dispatcher.BeginInvoke((Action)delegate
		{
			Popup popup = _popup;
			if (popup != null && popup.IsOpen && _ai != null)
			{
				FillAi(_ai);
			}
		});
	}

	private void FillAi(StackPanel host)
	{
		host.Children.Clear();
		DateTimeOffset now = DateTimeOffset.Now;
		SolidColorBrush solidColorBrush = Theme.B("#99F5F5F7");
		TextBlock textBlock = Ui.Text("DİĞER YAPAY ZEKÂ", 10.0, Theme.B("#8CF5F5F7"), FontWeights.SemiBold);
		textBlock.Margin = new Thickness(4.0, 14.0, 0.0, 6.0);
		host.Children.Add(textBlock);
		StackPanel stackPanel = new StackPanel();
		host.Children.Add(new Border
		{
			Background = Theme.B("#14FFFFFF"),
			CornerRadius = new CornerRadius(10.0),
			Child = stackPanel
		});
		bool flag = true;
		AiProvider[] order = AiBalances.Order;
		foreach (AiProvider aiProvider in order)
		{
			if (!flag)
			{
				stackPanel.Children.Add(new Border
				{
					Height = 1.0,
					Background = Theme.B("#1FFFFFFF"),
					Margin = new Thickness(12.0, 0.0, 0.0, 0.0)
				});
			}
			flag = false;
			AiBalance aiBalance = S.Balances.Get(aiProvider);
			StackPanel stackPanel2 = new StackPanel
			{
				Margin = new Thickness(12.0, 8.0, 12.0, 8.0)
			};
			DockPanel dockPanel = new DockPanel();
			object s;
			if (aiProvider != AiProvider.Gemini)
			{
				double? num = aiBalance?.Value;
				if (num.HasValue)
				{
					double valueOrDefault = num.GetValueOrDefault();
					s = AiBalances.Money(valueOrDefault);
				}
				else
				{
					s = "—";
				}
			}
			else
			{
				s = "Pro";
			}
			TextBlock element = Ui.Text((string)s, 13.0, Brushes.White, FontWeights.SemiBold);
			DockPanel.SetDock(element, Dock.Right);
			dockPanel.Children.Add(element);
			dockPanel.Children.Add(Ui.Text(AiBalances.Name(aiProvider), 13.0, Brushes.White));
			stackPanel2.Children.Add(dockPanel);
			DockPanel dockPanel2 = new DockPanel
			{
				Margin = new Thickness(0.0, 2.0, 0.0, 0.0)
			};
			string url = AiBalances.PageUrl(aiProvider);
			Border border = new Border
			{
				Child = Ui.Text("Sayfayı aç", 11.0, Theme.Accent),
				Cursor = Cursors.Hand,
				Background = Brushes.Transparent,
				Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
			};
			border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
			{
				_popup.IsOpen = false;
				Tile.Run(url);
				e.Handled = true;
			};
			DockPanel.SetDock(border, Dock.Right);
			dockPanel2.Children.Add(border);
			if (aiProvider == AiProvider.Gemini)
			{
				GeminiRows(stackPanel2, dockPanel2, border, now);
				stackPanel.Children.Add(stackPanel2);
				continue;
			}
			TextBlock textBlock2 = Ui.Text(AiBalances.Status(aiBalance, now), 11.0, (aiBalance?.Note == "güncellenemedi") ? Theme.Orange : solidColorBrush);
			textBlock2.TextTrimming = TextTrimming.CharacterEllipsis;
			textBlock2.MaxWidth = 250.0;
			textBlock2.ToolTip = textBlock2.Text;
			dockPanel2.Children.Add(textBlock2);
			stackPanel2.Children.Add(dockPanel2);
			stackPanel.Children.Add(stackPanel2);
		}
		stackPanel.Children.Add(new Border
		{
			Height = 1.0,
			Background = Theme.B("#1FFFFFFF"),
			Margin = new Thickness(12.0, 0.0, 0.0, 0.0)
		});
		stackPanel.Children.Add(AgyRow(now, solidColorBrush));
	}

	private StackPanel AgyRow(DateTimeOffset now, SolidColorBrush dim)
	{
		AgyUsageReport? report = null;
		try
		{
			string path = AgyUsage.DefaultCachePath();
			if (File.Exists(path))
				report = AgyUsage.Parse(File.ReadAllText(path), new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero));
		}
		catch
		{
		}
		StackPanel row = new StackPanel { Margin = new Thickness(12.0, 8.0, 12.0, 8.0) };
		DockPanel head = new DockPanel();
		string right = (report?.HasData == true && report.Weekly != null) ? ("%" + report.Weekly.RemainingPercent) : "—";
		TextBlock rightTb = Ui.Text(right, 13.0, Brushes.White, FontWeights.SemiBold);
		DockPanel.SetDock(rightTb, Dock.Right);
		head.Children.Add(rightTb);
		head.Children.Add(Ui.Text("Antigravity", 13.0, Brushes.White));
		row.Children.Add(head);
		if (report == null || !report.HasData)
		{
			row.Children.Add(Ui.Text("veri yok", 11.0, dim));
			return row;
		}
		void AddBar(string label, AgyQuotaBucket? bucket, bool fiveHour)
		{
			if (bucket == null) return;
			bool reset = fiveHour && bucket.IsResetPassed(now);
			double frac = reset ? 0.0 : Math.Clamp(bucket.RemainingFraction, 0.0, 1.0);
			DockPanel dp = new DockPanel { Margin = new Thickness(0.0, 4.0, 0.0, 0.0) };
			TextBlock pct = Ui.Text(AgyUsage.FormatBucketValue(bucket, fiveHour, now), 12.0, Brushes.White, FontWeights.SemiBold);
			DockPanel.SetDock(pct, Dock.Right);
			dp.Children.Add(pct);
			TextBlock lab = Ui.Text(label, 11.0, dim);
			lab.Width = 58.0;
			DockPanel.SetDock(lab, Dock.Left);
			dp.Children.Add(lab);
			dp.Children.Add(new Bar
			{
				Height = 5.0,
				Value = Format.Clamp01(frac),
				Fill = Color(frac),
				Track = Theme.B("#33FFFFFF"),
				Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			});
			row.Children.Add(dp);
			string resetLbl = AgyUsage.FormatResetTime(bucket.ResetTime, now);
			if (!string.IsNullOrEmpty(resetLbl))
			{
				TextBlock rt = Ui.Text(resetLbl, 10.0, dim);
				rt.Margin = new Thickness(58.0, 0.0, 0.0, 0.0);
				row.Children.Add(rt);
			}
		}
		AddBar("5 saatlik", report.FiveHour, true);
		AddBar("Haftalık", report.Weekly, false);
		string st = report.IsStale(now) ? "eski" : ("güncellendi " + report.FetchedAtUtc.ToLocalTime().ToString((report.FetchedAtUtc.ToLocalTime().Date == now.Date) ? "HH:mm" : "d MMM HH:mm", Format.Tr));
		TextBlock status = Ui.Text(st, 11.0, report.IsStale(now) ? Theme.Orange : dim);
		status.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		row.Children.Add(status);
		return row;
	}

	private void GeminiRows(StackPanel row, DockPanel bottom, Border link, DateTimeOffset now)
	{
		SolidColorBrush solidColorBrush = Theme.B("#99F5F5F7");
		GeminiBridge g = S.Gemini;
		GeminiUsageData data = g.Data;
		if (data != null)
		{
			DateTime localDateTime = now.LocalDateTime;
			(string, GeminiLimit)[] array = new(string, GeminiLimit)[2]
			{
				("Güncel", data.Current),
				("Haftalık", data.Weekly)
			};
			for (int i = 0; i < array.Length; i++)
			{
				(string, GeminiLimit) tuple = array[i];
				string item = tuple.Item1;
				GeminiLimit item2 = tuple.Item2;
				DockPanel dockPanel = new DockPanel
				{
					Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
				};
				double? num = item2?.Percent;
				TextBlock element = Ui.Text((!num.HasValue) ? "—" : ("%" + num.GetValueOrDefault().ToString("0.#", Format.Tr)), 12.0, Brushes.White, FontWeights.SemiBold);
				DockPanel.SetDock(element, Dock.Right);
				dockPanel.Children.Add(element);
				TextBlock textBlock = Ui.Text(item, 11.0, solidColorBrush);
				textBlock.Width = 58.0;
				DockPanel.SetDock(textBlock, Dock.Left);
				dockPanel.Children.Add(textBlock);
				double num2 = (item2?.Percent).GetValueOrDefault() / 100.0;
				dockPanel.Children.Add(new Bar
				{
					Height = 5.0,
					Value = Format.Clamp01(num2),
					Fill = Color(num2),
					Track = Theme.B("#33FFFFFF"),
					Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center
				});
				row.Children.Add(dockPanel);
				string[] array2 = GeminiUsage.Line("", item2, localDateTime).Split(" · ", 2);
				if (array2.Length == 2)
				{
					TextBlock textBlock2 = Ui.Text(array2[1], 10.0, solidColorBrush);
					textBlock2.Margin = new Thickness(58.0, 0.0, 0.0, 0.0);
					row.Children.Add(textBlock2);
				}
			}
		}
		DateTimeOffset? refreshRequestedAt = g.RefreshRequestedAt;
		object s;
		if (refreshRequestedAt.HasValue)
		{
			DateTimeOffset valueOrDefault = refreshRequestedAt.GetValueOrDefault();
			if (now - valueOrDefault < TimeSpan.FromMinutes(2.0) && (data == null || data.At < valueOrDefault))
			{
				s = "yenileniyor…";
				goto IL_03de;
			}
		}
		s = ((data == null) ? "Veri yok · Gemini kullanım sayfasını bir kez aç (eklenti gerekli)" : ((GeminiUsage.IsStale(data, now) ? "son güncelleme " : "güncellendi ") + data.At.ToLocalTime().ToString((data.At.Date == now.Date) ? "HH:mm" : "d MMM HH:mm", Format.Tr) + " · " + data.Source));
		goto IL_03de;
		IL_03de:
		TextBlock textBlock3 = Ui.Text((string)s, 11.0, (data != null && GeminiUsage.IsStale(data, now)) ? Theme.Orange : solidColorBrush);
		textBlock3.TextTrimming = TextTrimming.CharacterEllipsis;
		textBlock3.MaxWidth = 250.0;
		textBlock3.ToolTip = textBlock3.Text;
		bottom.Children.Add(textBlock3);
		bottom.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		row.Children.Add(bottom);
		row.Cursor = Cursors.Hand;
		row.Background = Brushes.Transparent;
		row.ToolTip = ((g.BackgroundOk == true) ? "Tıkla: yenile" : "Tıkla: Gemini kullanım sayfasını aç (eklenti oradan okur)");
		row.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			if (!e.Handled)
			{
				e.Handled = true;
				if (g.RequestRefresh())
				{
					if (_ai != null)
					{
						FillAi(_ai);
					}
				}
				else
				{
					_popup.IsOpen = false;
					Tile.Run(AiBalances.PageUrl(AiProvider.Gemini));
				}
			}
		};
	}

	private static void AddSummary(StackPanel p, UsageSummary u, DateTimeOffset at, DateTimeOffset now)
	{
		SolidColorBrush dim = Theme.B("#99F5F5F7");
		BarRow("Toplam", u.TotalPercent);
		BarRow("Auto", u.AutoPercent);
		BarRow("API", u.ApiPercent);
		CultureInfo tr = Format.Tr;
		double? usedDollars = u.UsedDollars;
		if (usedDollars.HasValue)
		{
			double valueOrDefault = usedDollars.GetValueOrDefault();
			usedDollars = u.LimitDollars;
			if (usedDollars.HasValue)
			{
				double valueOrDefault2 = usedDollars.GetValueOrDefault();
				p.Children.Add(Ui.Text("Dahil kullanım: $" + valueOrDefault.ToString("0.00", tr) + " / $" + valueOrDefault2.ToString("0.00", tr), 11.0, dim));
			}
		}
		if (u.OnDemandEnabled)
		{
			UIElementCollection children = p.Children;
			string text = u.OnDemandUsedDollars.GetValueOrDefault().ToString("0.00", tr);
			usedDollars = u.OnDemandLimitDollars;
			children.Add(Ui.Text("İsteğe bağlı: $" + text + ((!usedDollars.HasValue) ? "" : (" / $" + usedDollars.GetValueOrDefault().ToString("0.00", tr))), 11.0, dim));
		}
		DateTimeOffset? cycleEnd = u.CycleEnd;
		string text2 = ((!cycleEnd.HasValue) ? "" : ("Dönem sonu: " + cycleEnd.GetValueOrDefault().ToLocalTime().ToString("d MMM HH:mm", tr) + " · "));
		p.Children.Add(Ui.Text(text2 + Limits.LiveFreshness(at, now), 11.0, dim));
		void BarRow(string name, double? pct)
		{
			if (pct.HasValue)
			{
				double valueOrDefault3 = pct.GetValueOrDefault();
				DockPanel dockPanel = new DockPanel
				{
					Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
				};
				TextBlock element = Ui.Text($"%{valueOrDefault3:0}", 12.0, Brushes.White, FontWeights.SemiBold);
				DockPanel.SetDock(element, Dock.Right);
				dockPanel.Children.Add(element);
				TextBlock textBlock = Ui.Text(name, 11.0, dim);
				textBlock.Width = 60.0;
				DockPanel.SetDock(textBlock, Dock.Left);
				dockPanel.Children.Add(textBlock);
				dockPanel.Children.Add(new Bar
				{
					Height = 6.0,
					Value = Format.Clamp01(valueOrDefault3 / 100.0),
					Fill = Color(valueOrDefault3 / 100.0),
					Track = Theme.B("#33FFFFFF"),
					Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
					VerticalAlignment = VerticalAlignment.Center
				});
				p.Children.Add(dockPanel);
			}
		}
	}

	private static Brush Color(double f)
	{
		if (!(f >= 0.9))
		{
			if (!(f >= 0.75))
			{
				return Theme.Green;
			}
			return Theme.Orange;
		}
		return Theme.Red;
	}
}
