using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using KutiDock.Buds;
using KutiDock.Core;
using KutiDock.Core.Buds;
using KutiDock.Tiles;

namespace KutiDock;

internal sealed class SettingsWindow : Window
{
	private sealed record BudsChoice(string Address, string Name, string Display)
	{
		public override string ToString()
		{
			return Display;
		}
	}

	private readonly Settings _orig;

	private readonly Settings _s;

	private readonly Action<Settings> _apply;

	private readonly CursorAccount _cursor;

	private readonly AiBalanceService _balances;

	private static readonly (string id, string name)[] AllWidgets = new(string, string)[14]
	{
		("start", "Başlat düğmesi"),
		("search", "Ara (Windows araması; ayarda Everything)"),
		("apps", "Uygulamalar (sabitlenenler + açık pencereler)"),
		("ai", "Limitler (Grok Bot; tıklayınca Cursor)"),
		("volume", "Ses"),
		("system", "Sistem (CPU / RAM / GPU)"),
		("network", "Ağ hızı"),
		("warp", "Cloudflare WARP bağlan / kes"),
		("buds", "Galaxy Buds (bağla / kes, pil, ses modu)"),
		("storage", "Depolama (disk boş alanı)"),
		("screenshot", "Ekran görüntüsü (ShareX)"),
		("battery", "Pil (yalnızca dizüstü)"),
		("tray", "Gizli tepsi simgeleri (^)"),
		("clock", "Saat, tarih ve hava durumu")
	};

	private readonly Action _openMac;

	private readonly string _paletteHotkeyStatus;

	public SettingsWindow(Settings current, Action<Settings> apply, CursorAccount cursor, Action openMac = null, AiBalanceService balances = null, string paletteHotkeyStatus = null)
	{
		_openMac = openMac;
		_paletteHotkeyStatus = paletteHotkeyStatus;
		_orig = current;
		_apply = apply;
		_cursor = cursor;
		_balances = balances;
		_s = Settings.Deserialize<Settings>(Settings.Serialize(current));
		base.Title = "Kuti Dock · Ayarlar";
		base.Width = 620.0;
		base.Height = 760.0;
		base.MinWidth = 520.0;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.Background = new SolidColorBrush(Color.FromRgb(22, 22, 24));
		base.FontFamily = Theme.Font;
		base.Resources.MergedDictionaries.Add(new ResourceDictionary
		{
			Source = new Uri("pack://application:,,,/KutiDock;component/SettingsStyles.xaml")
		});
		base.SourceInitialized += delegate
		{
			DarkFrame();
		};
		base.Content = BuildUi();
	}

	private void DarkFrame()
	{
		try
		{
			nint handle = new WindowInteropHelper(this).Handle;
			int v = 1;
			DwmSetWindowAttribute(handle, 20, ref v, 4);
			int v2 = 2;
			DwmSetWindowAttribute(handle, 33, ref v2, 4);
		}
		catch (Exception)
		{
		}
	}

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int s);

	private UIElement BuildUi()
	{
		DockPanel dockPanel = new DockPanel();
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(20.0, 12.0, 20.0, 16.0)
		};
		Button button = new Button
		{
			Content = "Vazgeç",
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0),
			IsCancel = true
		};
		button.Click += delegate
		{
			Close();
		};
		Button button2 = new Button
		{
			Content = "Kaydet",
			IsDefault = true
		};
		button2.Click += delegate
		{
			_apply(_s);
			Close();
		};
		stackPanel.Children.Add(button);
		stackPanel.Children.Add(button2);
		DockPanel.SetDock(stackPanel, Dock.Bottom);
		dockPanel.Children.Add(stackPanel);
		StackPanel stackPanel2 = new StackPanel
		{
			Margin = new Thickness(20.0, 16.0, 20.0, 0.0)
		};
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Kuti Dock",
			FontSize = 24.0,
			FontWeight = FontWeights.SemiBold
		});
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Değişiklikler Kaydet'e basınca uygulanır.",
			Foreground = Brush("#9A9AA0"),
			Margin = new Thickness(0.0, 2.0, 0.0, 8.0)
		});
		StackPanel stackPanel3 = Card(stackPanel2, "Görünüm");
		stackPanel3.Children.Add(Label("Stil"));
		stackPanel3.Children.Add(Pills(new(string, DockStyle)[4]
		{
			("Cam", DockStyle.Cam),
			("Siyah", DockStyle.Siyah),
			("Gece", DockStyle.Gece),
			("Beyaz", DockStyle.Beyaz)
		}, _s.Style, delegate(DockStyle v)
		{
			_s.Style = v;
		}));
		stackPanel3.Children.Add(Label("Konum"));
		stackPanel3.Children.Add(Pills(new(string, DockEdge)[4]
		{
			("Altta", DockEdge.Alt),
			("Üstte", DockEdge.Ust),
			("Solda", DockEdge.Sol),
			("Sağda", DockEdge.Sag)
		}, _s.Edge, delegate(DockEdge v)
		{
			_s.Edge = v;
		}));
		stackPanel3.Children.Add(Label("Boyut"));
		stackPanel3.Children.Add(Pills(new(string, double)[3]
		{
			("Küçük", 0.85),
			("Orta", 1.0),
			("Büyük", 1.15)
		}, _s.Scale, delegate(double v)
		{
			_s.Scale = v;
		}));
		stackPanel3.Children.Add(Toggle("Tam genişlik", _s.FullWidth, delegate(bool v)
		{
			_s.FullWidth = v;
		}));
		stackPanel3.Children.Add(Toggle("24 saat biçimi", _s.Use24Hour, delegate(bool v)
		{
			_s.Use24Hour = v;
		}));
		StackPanel stackPanel4 = Card(stackPanel2, "Mac dock");
		stackPanel4.Children.Add(Toggle("Ayrı Mac dock katmanı (akrilik plaka, yığınlar, Geri Dönüşüm Kutusu)", _s.MacDock, delegate(bool v)
		{
			_s.MacDock = v;
		}));
		stackPanel4.Children.Add(new TextBlock
		{
			Text = "Kapalıyken (varsayılan) klasik dock: simgeler Mac gibi dalga hâlinde büyür, tıklayınca sıçrama ve Genie; menü çubuğu üstte. Açıkken uygulamalar Mac dock'ta durur, Başlat ve Ara solda, widget'lar sağda (tek şerit, asla üst üste binmez); Windows görev çubuğunu Mac dock yönetir. Menü çubuğu, Genie, büyütme, ekran ve görev çubuğu ayarları Mac dock ayarlarında (dock'a sağ tık).",
			Foreground = Brush("#9A9AA0"),
			TextWrapping = TextWrapping.Wrap,
			FontSize = 11.0,
			Margin = new Thickness(0.0, 2.0, 0.0, 6.0)
		});
		if (_openMac != null)
		{
			Button button3 = new Button
			{
				Content = "Mac dock ayarları…",
				HorizontalAlignment = HorizontalAlignment.Left
			};
			button3.Click += delegate
			{
				_openMac();
			};
			stackPanel4.Children.Add(button3);
		}
		StackPanel stackPanel5 = Card(stackPanel2, "Davranış");
		stackPanel5.Children.Add(Toggle("Ekranda dock için yer ayır (pencereler altına girmez)", _s.ReserveSpace, delegate(bool v)
		{
			_s.ReserveSpace = v;
		}));
		stackPanel5.Children.Add(Toggle("Dock'u ekran kenarında sakla (fare kenara gelince belirir)", _s.AutoHideDock, delegate(bool v)
		{
			_s.AutoHideDock = v;
		}));
		stackPanel5.Children.Add(Toggle("Dock fareyi takip etsin (hangi ekranın kenarına gidersen orada belirir)", _s.FollowMouse, delegate(bool v)
		{
			_s.FollowMouse = v;
		}));
		stackPanel5.Children.Add(Toggle("Yalnızca ana ekran", _s.PrimaryOnly, delegate(bool v)
		{
			_s.PrimaryOnly = v;
		}));
		stackPanel5.Children.Add(Toggle("Tam ekran oyun/videoda dock'u gizle", _s.HideOnFullscreen, delegate(bool v)
		{
			_s.HideOnFullscreen = v;
		}));
		stackPanel5.Children.Add(Toggle("Windows görev çubuğunu otomatik gizle (çıkınca geri gelir)", _s.AutoHideWindowsTaskbar, delegate(bool v)
		{
			_s.AutoHideWindowsTaskbar = v;
		}));
		stackPanel5.Children.Add(Toggle("Windows görev çubuğunu tamamen kaldır (dock kapanınca/çökünce geri gelir)", _s.RemoveWindowsTaskbar, delegate(bool v)
		{
			_s.RemoveWindowsTaskbar = v;
		}));
		stackPanel5.Children.Add(Toggle("Aramada Everything da kullan (Başlat sonuçlarına ek kaynak; kapalıyken Windows araması gibi)", _s.SearchWithEverything, delegate(bool v)
		{
			_s.SearchWithEverything = v;
			if (v)
			{
				EverythingLauncher.EnsureRunning(waitForDb: false);
			}
			else
			{
				EverythingLauncher.StopIfStartedByDock();
			}
		}));
		stackPanel5.Children.Add(Toggle("macOS büyütmesi (simgeler imlecin çevresinde büyür)", _s.Magnification, delegate(bool v)
		{
			_s.Magnification = v;
		}));
		stackPanel5.Children.Add(Toggle("Animasyonlar (açılış sıçraması, açılma/kapanma)", _s.Animations, delegate(bool v)
		{
			_s.Animations = v;
		}));
		stackPanel5.Children.Add(Label("Komut paleti kısayolu"));
		stackPanel5.Children.Add(Pills(new(string, string)[2]
		{
			("Alt+Space (varsayılan)", "Alt+Space"),
			("Ctrl+Space", "Ctrl+Space")
		}, CommandPalette.NormalizeHotkey(_s.CommandPaletteHotkey), delegate(string v)
		{
			_s.CommandPaletteHotkey = v;
		}));
		if (!string.IsNullOrWhiteSpace(_paletteHotkeyStatus))
		{
			stackPanel5.Children.Add(new TextBlock
			{
				Text = _paletteHotkeyStatus,
				Foreground = Theme.Orange,
				FontSize = 11.0,
				TextWrapping = TextWrapping.Wrap,
				Margin = new Thickness(0.0, 2.0, 0.0, 4.0)
			});
		}
		StackPanel stackPanel6 = Card(stackPanel2, "Widget'lar");
		stackPanel6.Children.Add(new TextBlock
		{
			Text = "Sırayı oklarla değiştir. Açık olanlar dock'ta soldan sağa bu sırayla durur.",
			Foreground = Brush("#9A9AA0"),
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		});
		StackPanel list = new StackPanel();
		stackPanel6.Children.Add(list);
		List<string> order = _s.Widgets.Concat(from w in AllWidgets
			select w.id into id
			where !_s.Widgets.Contains(id)
			select id).ToList();
		HashSet<string> enabled = new HashSet<string>(_s.Widgets);
		Render();
		StackPanel stackPanel7 = Card(stackPanel2, "Hava durumu (Open-Meteo, anahtarsız)");
		stackPanel7.Children.Add(TextField("Şehir adı", _s.City, delegate(string v)
		{
			_s.City = v;
		}));
		stackPanel7.Children.Add(Number("Enlem", _s.Latitude, delegate(double v)
		{
			_s.Latitude = v;
		}));
		stackPanel7.Children.Add(Number("Boylam", _s.Longitude, delegate(double v)
		{
			_s.Longitude = v;
		}));
		StackPanel stackPanel8 = Card(stackPanel2, "Limitler");
		stackPanel8.Children.Add(new TextBlock
		{
			Text = "İstersen Cursor hesabınla giriş yap: Grok Bot yüzdesi ve sıfırlanma zamanı 5 dakikada bir Cursor'dan okunur. Yoksa ya da okunamazsa aşağıdaki elle girilen değerler kullanılır (boş = kaynak yok). Cursor planı (ör. Pro+) Cursor CLI'nin \"agent about\" komutundan okunur. Tarih biçimi: 17.11.2026 13:07",
			Foreground = Brush("#9A9AA0"),
			TextWrapping = TextWrapping.Wrap
		});
		CursorLogin(stackPanel8);
		LimitFields(stackPanel8, "Grok Bot (elle; giriş yoksa ya da okunamazsa kullanılır)", _s.GrokBot);
		LimitFields(stackPanel8, "Cursor", _s.Cursor);
		if (_balances != null)
		{
			ApiKeyFields(stackPanel8);
		}
		StackPanel stackPanel9 = Card(stackPanel2, "Ekran görüntüsü (ShareX)");
		stackPanel9.Children.Add(new TextBlock
		{
			Text = "Boş bırakırsan ShareX.exe otomatik bulunur (Program Files, kullanıcı klasörü, kayıt defteri).",
			Foreground = Brush("#9A9AA0"),
			TextWrapping = TextWrapping.Wrap
		});
		stackPanel9.Children.Add(TextField("ShareX.exe yolu", _s.ShareXPath, delegate(string v)
		{
			_s.ShareXPath = v;
		}));
		BudsSettingsCard(stackPanel2);
		StackPanel stackPanel10 = Card(stackPanel2, "Akıllı uyarılar");
		stackPanel10.Children.Add(Toggle("Grok Bot / Cursor limiti eşiği geçince uyar", _s.AlertAiLimit, delegate(bool v)
		{
			_s.AlertAiLimit = v;
		}));
		stackPanel10.Children.Add(Number("Uyarı eşiği (%)", _s.AiAlertPercent, delegate(double v)
		{
			_s.AiAlertPercent = Math.Clamp((int)v, 1, 100);
		}));
		stackPanel10.Children.Add(Toggle("Pil azalınca uyar", _s.AlertBattery, delegate(bool v)
		{
			_s.AlertBattery = v;
		}));
		stackPanel10.Children.Add(Number("Pil eşiği (%)", _s.BatteryAlertPercent, delegate(double v)
		{
			_s.BatteryAlertPercent = Math.Clamp((int)v, 1, 100);
		}));
		stackPanel10.Children.Add(Toggle("Sessiz saatler (bildirimler bekletilir)", _s.QuietHoursEnabled, delegate(bool v)
		{
			_s.QuietHoursEnabled = v;
		}));
		stackPanel10.Children.Add(Number("Sessiz saat başlangıcı (0-23)", _s.QuietStartHour, delegate(double v)
		{
			_s.QuietStartHour = Math.Clamp((int)v, 0, 23);
		}));
		stackPanel10.Children.Add(Number("Sessiz saat bitişi (0-23)", _s.QuietEndHour, delegate(double v)
		{
			_s.QuietEndHour = Math.Clamp((int)v, 0, 23);
		}));
		stackPanel2.Children.Add(new TextBlock
		{
			Text = "Kuti Dock 1.6.10 · MIT · Mac dock motoru: Gravitone (MIT, Stefano Lupano) · hesap yok, telemetri yok. Veriler: %APPDATA%\\KutiDock",
			Foreground = Brush("#6A6A70"),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 8.0, 0.0, 16.0)
		});
		dockPanel.Children.Add(new ScrollViewer
		{
			Content = stackPanel2,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto
		});
		return dockPanel;
		void Render()
		{
			list.Children.Clear();
			for (int i = 0; i < order.Count; i++)
			{
				int idx = i;
				string id = order[i];
				string text = AllWidgets.FirstOrDefault(((string id, string name) w) => w.id == id).name ?? id;
				DockPanel dockPanel2 = new DockPanel
				{
					Margin = new Thickness(0.0, 1.0, 0.0, 1.0)
				};
				Button element = Small("▲", delegate
				{
					if (idx > 0)
					{
						List<string> list2 = order;
						int index = idx - 1;
						List<string> list3 = order;
						int index2 = idx;
						string value = order[idx];
						string value2 = order[idx - 1];
						list2[index] = value;
						list3[index2] = value2;
						Sync();
						Render();
					}
				});
				Button element2 = Small("▼", delegate
				{
					if (idx < order.Count - 1)
					{
						List<string> list2 = order;
						int index = idx + 1;
						List<string> list3 = order;
						int index2 = idx;
						string value = order[idx];
						string value2 = order[idx + 1];
						list2[index] = value;
						list3[index2] = value2;
						Sync();
						Render();
					}
				});
				DockPanel.SetDock(element, Dock.Left);
				DockPanel.SetDock(element2, Dock.Left);
				dockPanel2.Children.Add(element);
				dockPanel2.Children.Add(element2);
				dockPanel2.Children.Add(Toggle(text, enabled.Contains(id), delegate(bool v)
				{
					if (v)
					{
						enabled.Add(id);
					}
					else
					{
						enabled.Remove(id);
					}
					Sync();
				}));
				list.Children.Add(dockPanel2);
			}
		}
		void Sync()
		{
			_s.Widgets = order.Where(enabled.Contains).ToList();
		}
	}

	private static SolidColorBrush Brush(string hex)
	{
		return Theme.B(hex);
	}

	private void CursorLogin(Panel parent)
	{
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(0.0, 8.0, 0.0, 4.0)
		};
		TextBlock status = new TextBlock
		{
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		};
		Button login = new Button
		{
			Content = "Cursor ile giriş yap",
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		};
		Button logout = new Button
		{
			Content = "Çıkış yap"
		};
		StackPanel stackPanel2 = new StackPanel
		{
			Orientation = Orientation.Horizontal
		};
		stackPanel2.Children.Add(login);
		stackPanel2.Children.Add(logout);
		stackPanel.Children.Add(status);
		stackPanel.Children.Add(stackPanel2);
		stackPanel.Children.Add(new TextBlock
		{
			Text = "Risk: Cursor'un belgelenmemiş dahili API'si kullanılır; Cursor değiştirirse çalışmayabilir. Oturum belirteci tüm Cursor hesabına erişir; yalnızca bu PC'de, Windows'un kullanıcıya özel şifrelemesiyle (DPAPI) saklanır. \"Çıkış yap\" belirteci siler.",
			Foreground = Brush("#9A9AA0"),
			FontSize = 11.0,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		});
		string message = null;
		_cursor.Changed += OnChanged;
		base.Closed += delegate
		{
			_cursor.Changed -= OnChanged;
		};
		login.Click += async delegate
		{
			if (_cursor.LoggingIn)
			{
				_cursor.CancelLogin();
			}
			else
			{
				message = null;
				Render();
				message = await _cursor.LoginAsync();
				Render();
				message = null;
			}
		};
		logout.Click += delegate
		{
			_cursor.Logout();
			message = "Çıkış yapıldı, belirteç silindi.";
			Render();
			message = null;
		};
		Render();
		parent.Children.Add(stackPanel);
		void OnChanged()
		{
			base.Dispatcher.BeginInvoke(new Action(Render));
		}
		void Render()
		{
			TextBlock textBlock = status;
			object obj = message;
			if (obj == null)
			{
				if (!_cursor.LoggingIn)
				{
					if (_cursor.SignedIn)
					{
						if (!_cursor.NeedsRelogin)
						{
							DateTimeOffset? sandAt = _cursor.SandAt;
							if (sandAt.HasValue)
							{
								DateTimeOffset valueOrDefault = sandAt.GetValueOrDefault();
								obj = $"Girişli. Grok Bot son okuma: {valueOrDefault.ToLocalTime():HH:mm}";
							}
							else
							{
								obj = "Girişli. Grok Bot kullanımı okunuyor…";
							}
						}
						else
						{
							obj = "Oturum geçersiz: yeniden giriş yap.";
						}
					}
					else
					{
						obj = "Cursor girişi yok (elle girilen değerler kullanılıyor).";
					}
				}
				else
				{
					obj = "Tarayıcıda Cursor girişini onayla… (15 dk)";
				}
			}
			textBlock.Text = (string)obj;
			status.Foreground = ((_cursor.SignedIn && _cursor.NeedsRelogin) ? Theme.Orange : Brushes.White);
			login.Content = (_cursor.LoggingIn ? "Girişi iptal et" : (_cursor.SignedIn ? "Yeniden giriş yap" : "Cursor ile giriş yap"));
			logout.IsEnabled = _cursor.SignedIn;
		}
	}

	private void ApiKeyFields(Panel parent)
	{
		parent.Children.Add(Label("Diğer yapay zekâ bakiyeleri (resmi API anahtarlarıyla)"));
		parent.Children.Add(new TextBlock
		{
			Text = "Anahtarlar yalnızca bu PC'de, Windows'un kullanıcıya özel şifrelemesiyle (DPAPI) saklanır; ekranda ve log'da gösterilmez. Boş bırakılan alan değişmez, silmek için \"-\" yaz. OpenRouter'da sayfadaki \"Total available\" değeri için yönetim (management) anahtarı gerekir; normal anahtarla yalnızca o anahtarın kalan limiti okunur. Gemini uygulama limiti için resmi API yok.",
			Foreground = Brush("#9A9AA0"),
			FontSize = 11.0,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		});
		Dictionary<string, PasswordBox> boxes = new Dictionary<string, PasswordBox>();
		AiProvider[] array = new AiProvider[3]
		{
			AiProvider.AllModels,
			AiProvider.OpenRouter,
			AiProvider.Kimi
		};
		foreach (AiProvider p in array)
		{
			DockPanel dockPanel = new DockPanel
			{
				Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
			};
			PasswordBox passwordBox = new PasswordBox
			{
				Width = 220.0
			};
			DockPanel.SetDock(passwordBox, Dock.Right);
			dockPanel.Children.Add(passwordBox);
			dockPanel.Children.Add(new TextBlock
			{
				Text = AiBalances.Name(p) + (_balances.HasKey(p) ? " (kayıtlı)" : " (yok)"),
				VerticalAlignment = VerticalAlignment.Center
			});
			boxes[AiBalances.KeyName(p)] = passwordBox;
			parent.Children.Add(dockPanel);
		}
		Button save = new Button
		{
			Content = "Anahtarları kaydet",
			HorizontalAlignment = HorizontalAlignment.Left,
			Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
		};
		save.Click += delegate
		{
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			foreach (KeyValuePair<string, PasswordBox> item in boxes)
			{
				dictionary[item.Key] = item.Value.Password;
				item.Value.Clear();
			}
			_balances.SetKeys(dictionary);
			save.Content = "Kaydedildi";
		};
		parent.Children.Add(save);
	}

	private static void LimitFields(Panel parent, string name, ManualLimit l)
	{
		parent.Children.Add(Label(name));
		CultureInfo tr = Format.Tr;
		DockPanel element = Free("Kullanılan (%)", l.Percent?.ToString("0.#", tr) ?? "", delegate(string t)
		{
			if (t.Length == 0)
			{
				l.Percent = null;
				return true;
			}
			if (!double.TryParse(t.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || result < 0.0 || result > 100.0)
			{
				return false;
			}
			l.Percent = result;
			return true;
		}, delegate
		{
			l.UpdatedAt = DateTimeOffset.Now;
		});
		DockPanel element2 = Free("Sıfırlanma (gg.aa.yyyy ss:dd)", l.ResetsAt?.ToLocalTime().ToString("dd.MM.yyyy HH:mm", tr) ?? "", delegate(string t)
		{
			if (t.Length == 0)
			{
				l.ResetsAt = null;
				return true;
			}
			if (!DateTime.TryParseExact(t, new string[3] { "dd.MM.yyyy HH:mm", "d.M.yyyy H:mm", "dd.MM.yyyy" }, tr, DateTimeStyles.AssumeLocal, out var result))
			{
				return false;
			}
			l.ResetsAt = new DateTimeOffset(result);
			return true;
		}, delegate
		{
			l.UpdatedAt = DateTimeOffset.Now;
		});
		parent.Children.Add(element);
		parent.Children.Add(element2);
	}

	private static DockPanel Free(string label, string value, Func<string, bool> tryset, Action changed)
	{
		DockPanel obj = new DockPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		TextBox tb = new TextBox
		{
			Text = value,
			Width = 180.0
		};
		tb.TextChanged += delegate
		{
			if (tryset(tb.Text.Trim()))
			{
				tb.BorderBrush = Brush("#3A3A40");
				changed();
			}
			else
			{
				tb.BorderBrush = Theme.Red;
			}
		};
		DockPanel.SetDock(tb, Dock.Right);
		obj.Children.Add(tb);
		obj.Children.Add(new TextBlock
		{
			Text = label,
			VerticalAlignment = VerticalAlignment.Center
		});
		return obj;
	}

	private static StackPanel Card(Panel parent, string title)
	{
		StackPanel stackPanel = new StackPanel();
		Border border = new Border
		{
			Background = Brush("#C81F1F22"),
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(16.0, 12.0, 16.0, 12.0),
			Margin = new Thickness(0.0, 6.0, 0.0, 6.0),
			BorderBrush = Brush("#2E2E33"),
			BorderThickness = new Thickness(1.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = title,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0)
		});
		border.Child = stackPanel;
		parent.Children.Add(border);
		return stackPanel;
	}

	private static TextBlock Label(string s)
	{
		return new TextBlock
		{
			Text = s,
			Foreground = Brush("#9A9AA0"),
			Margin = new Thickness(0.0, 8.0, 0.0, 4.0)
		};
	}

	private static CheckBox Toggle(string text, bool value, Action<bool> set)
	{
		CheckBox checkBox = new CheckBox();
		checkBox.Content = new TextBlock
		{
			Text = text,
			TextWrapping = TextWrapping.Wrap
		};
		checkBox.IsChecked = value;
		checkBox.Checked += delegate
		{
			set(obj: true);
		};
		checkBox.Unchecked += delegate
		{
			set(obj: false);
		};
		return checkBox;
	}

	private static WrapPanel Pills<T>((string label, T value)[] options, T current, Action<T> set)
	{
		WrapPanel wrapPanel = new WrapPanel();
		string groupName = Guid.NewGuid().ToString();
		for (int i = 0; i < options.Length; i++)
		{
			(string label, T value) tuple = options[i];
			string item = tuple.label;
			T item2 = tuple.value;
			RadioButton radioButton = new RadioButton
			{
				Content = new TextBlock
				{
					Text = item
				},
				GroupName = groupName,
				IsChecked = EqualityComparer<T>.Default.Equals(item2, current),
				Margin = new Thickness(0.0, 0.0, 6.0, 4.0)
			};
			T v = item2;
			radioButton.Checked += delegate
			{
				set(v);
			};
			wrapPanel.Children.Add(radioButton);
		}
		return wrapPanel;
	}

	private static Button Small(string s, Action a)
	{
		Button button = new Button();
		button.Content = new TextBlock
		{
			Text = s,
			FontSize = 10.0
		};
		button.Width = 28.0;
		button.Height = 26.0;
		button.Margin = new Thickness(0.0, 0.0, 4.0, 0.0);
		button.Padding = new Thickness(0.0);
		button.Click += delegate
		{
			a();
		};
		return button;
	}

	private static DockPanel Number(string label, double value, Action<double> set)
	{
		DockPanel obj = new DockPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		TextBox tb = new TextBox
		{
			Text = value.ToString(CultureInfo.InvariantCulture),
			Width = 140.0
		};
		tb.TextChanged += delegate
		{
			if (double.TryParse(tb.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				set(result);
				tb.BorderBrush = Brush("#3A3A40");
			}
			else
			{
				tb.BorderBrush = Theme.Red;
			}
		};
		DockPanel.SetDock(tb, Dock.Right);
		obj.Children.Add(tb);
		obj.Children.Add(new TextBlock
		{
			Text = label,
			VerticalAlignment = VerticalAlignment.Center
		});
		return obj;
	}

	private static DockPanel TextField(string label, string value, Action<string> set)
	{
		DockPanel obj = new DockPanel
		{
			Margin = new Thickness(0.0, 4.0, 0.0, 4.0)
		};
		TextBox tb = new TextBox
		{
			Text = value,
			Width = 220.0
		};
		tb.TextChanged += delegate
		{
			set(tb.Text.Trim());
		};
		DockPanel.SetDock(tb, Dock.Right);
		obj.Children.Add(tb);
		obj.Children.Add(new TextBlock
		{
			Text = label,
			VerticalAlignment = VerticalAlignment.Center
		});
		return obj;
	}

	private void BudsSettingsCard(Panel parent)
	{
		StackPanel stackPanel = Card(parent, "Galaxy Buds");
		stackPanel.Children.Add(Label("Eşleştirilmiş Bluetooth aygıtı"));
		ComboBox combo = new ComboBox
		{
			MinWidth = 260.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		StyleBudsCombo(combo);
		Button refresh = new Button
		{
			Content = "Yenile",
			Margin = new Thickness(8.0, 0.0, 0.0, 0.0)
		};
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(0.0, 0.0, 0.0, 4.0)
		};
		DockPanel.SetDock(refresh, Dock.Right);
		dockPanel.Children.Add(refresh);
		dockPanel.Children.Add(combo);
		stackPanel.Children.Add(dockPanel);
		TextBlock status = new TextBlock
		{
			Text = "Eşleştirilmiş aygıtlar yükleniyor…",
			Foreground = Brush("#9A9AA0"),
			FontSize = 11.0,
			Margin = new Thickness(0.0, 2.0, 0.0, 4.0)
		};
		stackPanel.Children.Add(status);
		stackPanel.Children.Add(Toggle("Uyarlanabilir gürültü denetimi (deneysel)", _s.BudsAdaptiveExperimental, delegate(bool v)
		{
			_s.BudsAdaptiveExperimental = v;
		}));
		bool loading = false;
		bool closed = false;
		base.Closed += delegate
		{
			closed = true;
		};
		List<BudsChoice> choices = new List<BudsChoice>();
		combo.SelectionChanged += delegate
		{
			if (!loading && combo.SelectedIndex >= 0 && combo.SelectedIndex < choices.Count)
			{
				BudsChoice budsChoice = choices[combo.SelectedIndex];
				_s.BudsAddress = budsChoice.Address;
				_s.BudsName = budsChoice.Name;
			}
		};
		refresh.Click += delegate
		{
			LoadAsync();
		};
		LoadAsync();
		async Task LoadAsync()
		{
			refresh.IsEnabled = false;
			status.Text = "Eşleştirilmiş aygıtlar yükleniyor…";
			List<BudsPairedDevice> paired;
			try
			{
				paired = await Task.Run((Func<List<BudsPairedDevice>>)BudsDevices.ListPaired);
			}
			catch (Exception)
			{
				paired = new List<BudsPairedDevice>();
			}
			if (!closed)
			{
				Populate(paired);
				refresh.IsEnabled = true;
			}
		}
		void Populate(List<BudsPairedDevice> paired)
		{
			if (closed)
			{
				return;
			}
			loading = true;
			try
			{
				choices.Clear();
				choices.Add(new BudsChoice("", "", "Seçilmedi"));
				foreach (BudsPairedDevice item in paired)
				{
					choices.Add(new BudsChoice(item.AddressText, item.Name, $"{item.Name} ({item.AddressText}){(item.Connected ? " · Bağlı" : "")}"));
				}
				if (!string.IsNullOrWhiteSpace(_s.BudsAddress) && !choices.Any((BudsChoice c) => string.Equals(c.Address, _s.BudsAddress, StringComparison.OrdinalIgnoreCase)))
				{
					string text = (string.IsNullOrWhiteSpace(_s.BudsName) ? _s.BudsAddress : _s.BudsName);
					choices.Add(new BudsChoice(_s.BudsAddress, _s.BudsName ?? "", text + " (" + _s.BudsAddress + ") · listede yok"));
				}
				combo.Items.Clear();
				foreach (BudsChoice item2 in choices)
				{
					combo.Items.Add(item2);
				}
				int num = choices.FindIndex((BudsChoice c) => string.Equals(c.Address, _s.BudsAddress ?? "", StringComparison.OrdinalIgnoreCase));
				combo.SelectedIndex = ((num >= 0) ? num : 0);
				status.Text = ((paired.Count == 0) ? "Eşleştirilmiş Bluetooth aygıtı bulunamadı." : $"{paired.Count} eşleştirilmiş aygıt bulundu.");
			}
			finally
			{
				loading = false;
			}
		}
	}

	private static void StyleBudsCombo(ComboBox combo)
	{
		try
		{
			combo.ItemContainerStyle = (Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBoxItem'>\n  <Setter Property='Foreground' Value='#F5F5F7'/>\n  <Setter Property='Background' Value='Transparent'/>\n  <Setter Property='Padding' Value='10,6'/>\n  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>\n    <Border x:Name='b' Background='{TemplateBinding Background}' CornerRadius='6' Padding='{TemplateBinding Padding}'>\n      <ContentPresenter/>\n    </Border>\n    <ControlTemplate.Triggers>\n      <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='b' Property='Background' Value='#0A84FF'/></Trigger>\n      <Trigger Property='IsSelected' Value='True'><Setter TargetName='b' Property='Background' Value='#330A84FF'/></Trigger>\n    </ControlTemplate.Triggers>\n  </ControlTemplate></Setter.Value></Setter>\n</Style>");
			combo.Style = (Style)XamlReader.Parse("<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ComboBox'>\n  <Setter Property='Foreground' Value='#F5F5F7'/>\n  <Setter Property='Background' Value='#2A2A2E'/>\n  <Setter Property='BorderBrush' Value='#3A3A40'/>\n  <Setter Property='Padding' Value='10,6'/>\n  <Setter Property='Cursor' Value='Hand'/>\n  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>\n    <Grid>\n      <ToggleButton Focusable='False' IsChecked='{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}' ClickMode='Press'>\n        <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'>\n          <Border x:Name='b' CornerRadius='8' Background='#2A2A2E' BorderBrush='#3A3A40' BorderThickness='1' Padding='10,6'>\n            <Path HorizontalAlignment='Right' Data='M0,0L4,4L8,0' Stroke='#9A9AA0' StrokeThickness='1.5' VerticalAlignment='Center'/>\n          </Border>\n          <ControlTemplate.Triggers>\n            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#5A5A62'/></Trigger>\n            <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#0A84FF'/></Trigger>\n          </ControlTemplate.Triggers>\n        </ControlTemplate></ToggleButton.Template>\n      </ToggleButton>\n      <ContentPresenter IsHitTestVisible='False' Content='{TemplateBinding SelectionBoxItem}' ContentTemplate='{TemplateBinding SelectionBoxItemTemplate}' Margin='10,6,26,6' VerticalAlignment='Center' HorizontalAlignment='Left'/>\n      <Popup IsOpen='{TemplateBinding IsDropDownOpen}' Placement='Bottom' AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>\n        <Border Margin='0,4,0,0' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' MaxHeight='260' Background='#222226' BorderBrush='#3A3A40' BorderThickness='1' CornerRadius='10' Padding='4'>\n          <ScrollViewer VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer>\n        </Border>\n      </Popup>\n    </Grid>\n  </ControlTemplate></Setter.Value></Setter>\n</Style>");
		}
		catch (Exception)
		{
			Style style = new Style(typeof(TextBlock));
			style.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.Black));
			combo.Resources[typeof(TextBlock)] = style;
			combo.Foreground = Brushes.Black;
		}
	}
}
