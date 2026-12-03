using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Media;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using KutiDock.Mac.UI;
using KutiDock.Tiles;
using Microsoft.Win32;

namespace KutiDock;

public partial class App : System.Windows.Application
{
	private static Mutex _single;

	private static int _selfRestart;

	private Services _services;

	private WallpaperGuard _wallpaperGuard;

	private DockWindow _dock;

	private DockWindow _dockRight;

	private KutiDock.Mac.UI.DockWindow _mac;

	private DockConfig _macConfig;

	private MenuBars _classicBar;

	private bool _barEvents;

	private NotifyIcon _tray;

	private SettingsWindow _settingsWindow;

	private GlobalHotkeyHost _paletteHotkey;


	private static string SettingsPath => Path.Combine(Services.DataDir, "ayarlar.json");

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		if (e.Args.Length != 0 && e.Args[0] == "--gorev-cubugu-bekci")
		{
			Shutdown(TaskbarRemover.RunGuard(e.Args));
			return;
		}
		if (e.Args.Length != 0 && e.Args[0] == "--yonetici-optimizasyon")
		{
			Shutdown(Optimizer.RunAdmin(e.Args));
			return;
		}
		switch (e.Args.FirstOrDefault())
		{
		case "--guard-spawn":
			Shutdown(Guard.RunSpawner(e.Args));
			return;
		case "--guard":
			Shutdown(Guard.RunGuard(e.Args));
			return;
		case "--ses-tani":
			SesTani();
			Shutdown(0);
			return;
		case "--everything-tani":
			EverythingTani(e.Args);
			return;
		case "--sabitleme-testi":
			Shutdown(PinSelfTest.Run(e.Args));
			return;
		case "--pencere-secici-testi":
			Shutdown(PickerSelfTest.Run(e.Args));
			return;
		case "--tam-ekran-testi":
			Shutdown(V170SelfTest.Fullscreen());
			return;
		case "--arama-testi":
			if (V180SelfTest.IsJsonSearchTest(e.Args))
			{
				V180SelfTest.RunSearchJsonAsync(e.Args).ContinueWith(delegate(Task<int> t)
				{
					base.Dispatcher.Invoke(delegate
					{
						Shutdown((!t.IsCompletedSuccessfully) ? 1 : t.Result);
					});
				});
				return;
			}
			V170SelfTest.Search(e.Args).ContinueWith(delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					Shutdown(0);
				});
			});
			return;
		case "--ekran-goruntusu-180":
			V180SelfTest.RunScreenshotsAsync(e.Args).ContinueWith(delegate(Task<int> t)
			{
				base.Dispatcher.Invoke(delegate
				{
					Shutdown((!t.IsCompletedSuccessfully) ? 1 : t.Result);
				});
			});
			return;
		case "--menu-testi":
			V170SelfTest.Menu().ContinueWith(delegate
			{
				base.Dispatcher.Invoke(delegate
				{
					Shutdown(0);
				});
			});
			return;
		case "--restore-taskbar":
			TaskbarState.Restore(null, force: true);
			Shutdown(0);
			return;
		case "--restore-taskbar-if-orphaned":
			TaskbarState.RestoreIfOrphaned();
			Shutdown(0);
			return;
		}
		_single = new Mutex(initiallyOwned: true, "KutiDock.TekKopya", out var createdNew);
		if (!createdNew)
		{
			Shutdown();
			return;
		}
		base.DispatcherUnhandledException += delegate(object _, DispatcherUnhandledExceptionEventArgs e2)
		{
			Log(e2.Exception);
			e2.Handled = true;
			if (RenderRestartPolicy.IsRenderFailure(e2.Exception))
			{
				TrySelfRestart();
			}
		};
		GenieRenderer.DeviceLost = (Action)Delegate.Combine(GenieRenderer.DeviceLost, (Action)delegate
		{
			Dispatcher dispatcher = System.Windows.Application.Current?.Dispatcher;
			if (dispatcher == null)
			{
				TrySelfRestart();
			}
			else if (dispatcher.CheckAccess())
			{
				TrySelfRestart();
			}
			else
			{
				dispatcher.BeginInvoke(new Action(TrySelfRestart));
			}
		});
		AppDomain.CurrentDomain.UnhandledException += delegate(object _, UnhandledExceptionEventArgs e2)
		{
			Log(e2.ExceptionObject as Exception);
			if (Volatile.Read(in _selfRestart) != 2)
			{
				AppBar.RestoreTaskbar();
				TaskbarRemover.SetEnabled(on: false);
				try
				{
					LaunchGenie.RevealAll();
				}
				catch (Exception)
				{
				}
				TaskbarState.Restore(Environment.ProcessId);
			}
		};
		AppDomain.CurrentDomain.ProcessExit += delegate
		{
			if (Volatile.Read(in _selfRestart) != 2)
			{
				TaskbarState.Restore(Environment.ProcessId);
			}
		};
		if (e.Args.Contains("--autostart"))
		{
			WaitForExplorer();
		}
		try
		{
			DataMigration.Run(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KutayDock"), Services.DataDir);
		}
		catch (Exception)
		{
		}
		TaskbarRemover.RestoreOrphaned();
		AppBar.ShowAllTaskbars();
		Settings settings = Settings.Load(SettingsPath);
		if (!File.Exists(SettingsPath))
		{
			try
			{
				settings.Save(SettingsPath);
			}
			catch (Exception)
			{
			}
		}
		CoreAudio.Error = delegate(string w, Exception innerException)
		{
			Log(new Exception("Ses: " + w, innerException));
		};
		_services = new Services(settings);
		AppMenus.Decorate = delegate(ContextMenu m)
		{
			OutsideCloser.Attach(m, KutiDock.Core.DockEdge.Ust);
		};
		if (settings.MacDock)
		{
			StartMac();
		}
		else
		{
			StartClassicMenuBar();
		}
		BuildStrips();
		_paletteHotkey = new GlobalHotkeyHost(settings.CommandPaletteHotkey);
		_paletteHotkey.Pressed += delegate
		{
			CommandPaletteWindow.Toggle(_services);
		};
		if (_mac == null)
		{
			if (settings.RemoveWindowsTaskbar)
			{
				TaskbarRemover.SetEnabled(on: true);
			}
			else if (settings.AutoHideWindowsTaskbar)
			{
				AppBar.SetTaskbarAutoHide(on: true);
			}
		}
		CreateTray();
		_wallpaperGuard = new WallpaperGuard(base.Dispatcher);
		_wallpaperGuard.Start();
		KutiDock.Mac.UI.DockWindow.DisplayOn += delegate
		{
			_wallpaperGuard.Wake("ekran açıldı");
		};
		if (!EverythingPolicy.StartWithDock(settings.SearchWithEverything))
		{
			return;
		}
		Task.Delay(8000).ContinueWith((Task _) => base.Dispatcher.BeginInvoke((Action)async delegate
		{
			if (settings.SearchWithEverything)
			{
				await EverythingLauncher.EnsureRunning(waitForDb: false);
			}
		}));
	}

	private void StartMac()
	{
		try
		{
			KutiDock.Mac.Core.Theme.Refresh();
			_macConfig = DockConfig.LoadOrCreate();
			if (AutoStart.IsEnabled && !_macConfig.Settings.StartWithWindows)
			{
				_macConfig.Settings.StartWithWindows = true;
				_macConfig.Save();
			}
			Loc.Init(_macConfig.Settings.Language);
			KutiDock.Mac.UI.DockWindow.WindowPreviewRequested = delegate(IReadOnlyList<nint> wins, ImageSource? icon, FrameworkElement anchor, KutiDock.Mac.Core.DockEdge edge)
			{
				ImageSource icon2 = icon ?? ShellIcons.Generic;
				WindowPreview.Open(wins, wins, icon2, anchor, edge switch
				{
					KutiDock.Mac.Core.DockEdge.Left => KutiDock.Core.DockEdge.Sol, 
					KutiDock.Mac.Core.DockEdge.Right => KutiDock.Core.DockEdge.Sag, 
					_ => KutiDock.Core.DockEdge.Alt, 
				});
			};
			KutiDock.Mac.UI.DockWindow.WindowPreviewDismissed = WindowPreview.CloseCurrent;
			KutiDock.Mac.UI.DockWindow.KutiSettingsRequested = OpenSettings;
			KutiDock.Mac.UI.DockWindow.SideRequest = (double scale) => (Left: _dock?.NaturalPx(scale) ?? 0.0, Right: _dockRight?.NaturalPx(scale) ?? 0.0);
			KutiDock.Mac.UI.DockWindow.SidesPlaced = delegate(RECT bounds, double l, double r, double mid, double bottom, double scale)
			{
				_dock?.PlaceAt(bounds.Left, bounds.Right, l, mid, bottom, scale);
				_dockRight?.PlaceAt(bounds.Left, bounds.Right, r, mid, bottom, scale);
			};
			BackdropWindow backdropWindow = new BackdropWindow();
			backdropWindow.Show();
			_mac = new KutiDock.Mac.UI.DockWindow(_macConfig, backdropWindow);
			_mac.Show();
		}
		catch (Exception ex)
		{
			Log(ex);
			_mac = null;
		}
	}

	private void BuildStrips()
	{
		_dock?.Close();
		_dockRight?.Close();
		_dock = (_dockRight = null);
		Settings settings = _services.Settings;
		if (_mac == null)
		{
			List<string> list = ((_classicBar != null) ? settings.Widgets.Where((string id) => id != "tray").ToList() : null);
			_dock = ((list == null) ? new DockWindow(_services, OpenSettings, ExitApp, Notify) : new DockWindow(_services, OpenSettings, ExitApp, Notify, list, StripAnchor.Kenar));
			_dock.Show();
			return;
		}
		bool menuBar = _macConfig.Settings.MenuBar;
		if (settings.Edge == KutiDock.Core.DockEdge.Alt && _macConfig.Settings.Edge == KutiDock.Mac.Core.DockEdge.Bottom)
		{
			int num = settings.Widgets.IndexOf("apps");
			List<string> list2 = ((num < 0) ? new List<string>() : settings.Widgets.Take(num).Where(Keep).ToList());
			IEnumerable<string> source;
			if (num >= 0)
			{
				source = settings.Widgets.Skip(num + 1);
			}
			else
			{
				IEnumerable<string> widgets = settings.Widgets;
				source = widgets;
			}
			List<string> list3 = source.Where(Keep).ToList();
			if (list2.Count > 0)
			{
				_dock = new DockWindow(_services, OpenSettings, ExitApp, Notify, list2, StripAnchor.SolAlt);
				_dock.Show();
			}
			if (list3.Count > 0)
			{
				_dockRight = new DockWindow(_services, OpenSettings, ExitApp, Notify, list3, StripAnchor.SagAlt);
				_dockRight.Show();
			}
			DockWindow[] array = new DockWindow[2] { _dock, _dockRight };
			foreach (DockWindow dockWindow in array)
			{
				if (dockWindow != null)
				{
					dockWindow.NaturalChanged = delegate
					{
						_mac?.RequestPlace();
					};
				}
			}
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				_mac?.RequestPlace();
			}, DispatcherPriority.Loaded);
		}
		else
		{
			_dock = new DockWindow(_services, OpenSettings, ExitApp, Notify, settings.Widgets.Where(Keep).ToList(), StripAnchor.Kenar);
			_dock.Show();
		}
		bool Keep(string id)
		{
			if (id != "apps")
			{
				if (menuBar)
				{
					return !(id == "tray");
				}
				return true;
			}
			return false;
		}
	}

	private void StartClassicMenuBar()
	{
		if (_mac != null || _classicBar != null)
		{
			return;
		}
		try
		{
			KutiDock.Mac.Core.Theme.Refresh();
			if (_macConfig == null)
			{
				_macConfig = DockConfig.LoadOrCreate();
			}
			Loc.Init(_macConfig.Settings.Language);
			if (!_macConfig.Settings.MenuBar)
			{
				return;
			}
			_classicBar = new MenuBars((nint _) => (string?)null, _macConfig.Settings.MenuBarOnAllDisplays);
			if (_barEvents)
			{
				return;
			}
			_barEvents = true;
			SystemEvents.DisplaySettingsChanged += delegate
			{
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					_classicBar?.Sync();
				});
			};
			SystemEvents.PowerModeChanged += delegate(object _, PowerModeChangedEventArgs ev)
			{
				if (ev.Mode == PowerModes.Resume)
				{
					base.Dispatcher.BeginInvoke((Action)delegate
					{
						_classicBar?.Refresh();
					});
				}
			};
			SystemEvents.SessionSwitch += delegate(object _, SessionSwitchEventArgs ev)
			{
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					if (ev.Reason == SessionSwitchReason.SessionLock)
					{
						_classicBar?.SetPaused(paused: true);
					}
					else
					{
						SessionSwitchReason reason = ev.Reason;
						if ((reason == SessionSwitchReason.ConsoleConnect || reason == SessionSwitchReason.SessionUnlock) ? true : false)
						{
							_classicBar?.SetPaused(paused: false);
							_classicBar?.Refresh();
						}
					}
				});
			};
			SystemEvents.TimeChanged += delegate
			{
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					_classicBar?.UpdateClock();
				});
			};
			SystemEvents.UserPreferenceChanged += delegate
			{
				base.Dispatcher.BeginInvoke((Action)delegate
				{
					KutiDock.Mac.Core.Theme.Refresh();
					_classicBar?.ApplyTheme();
				});
			};
		}
		catch (Exception ex)
		{
			Log(ex);
			_classicBar = null;
		}
	}

	private void StopClassicMenuBar()
	{
		try
		{
			_classicBar?.Dispose();
		}
		catch (Exception ex)
		{
			Log(ex);
		}
		_classicBar = null;
	}

	private static void WaitForExplorer()
	{
		DateTime dateTime = DateTime.UtcNow.AddSeconds(45.0);
		while (TaskbarState.FindExplorerTray() == IntPtr.Zero && DateTime.UtcNow < dateTime)
		{
			Thread.Sleep(200);
		}
		Thread.Sleep(500);
	}

	private void CreateTray()
	{
		Icon icon;
		try
		{
			icon = new Icon(System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/KutiDock;component/Assets/app.ico")).Stream);
		}
		catch (Exception)
		{
			icon = SystemIcons.Application;
		}
		_tray = new NotifyIcon
		{
			Icon = icon,
			Text = "Kuti Dock",
			Visible = true
		};
		ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
		contextMenuStrip.Items.Add("Ayarlar…", null, delegate
		{
			OpenSettings();
		});
		contextMenuStrip.Items.Add("Widget şeridini gizle / göster", null, delegate
		{
			_dock?.ToggleUserHidden();
			_dockRight?.ToggleUserHidden();
		});
		contextMenuStrip.Items.Add("Ayar klasörünü aç", null, delegate
		{
			Directory.CreateDirectory(Services.DataDir);
			Process.Start(new ProcessStartInfo(Services.DataDir)
			{
				UseShellExecute = true
			});
		});
		contextMenuStrip.Items.Add(new ToolStripSeparator());
		contextMenuStrip.Items.Add("Çıkış", null, delegate
		{
			ExitApp();
		});
		_tray.ContextMenuStrip = contextMenuStrip;
		_tray.MouseClick += delegate(object? _, MouseEventArgs ev)
		{
			if (ev.Button == MouseButtons.Left)
			{
				OpenSettings();
			}
		};
	}

	private void Notify(string title, string body)
	{
		try
		{
			_tray?.ShowBalloonTip(6000, title, string.IsNullOrEmpty(body) ? " " : body, ToolTipIcon.None);
		}
		catch (Exception)
		{
		}
	}

	private void OpenSettings()
	{
		if (_settingsWindow != null)
		{
			_settingsWindow.Activate();
			return;
		}
		_settingsWindow = new SettingsWindow(_services.Settings, Apply, _services.Cursor, delegate
		{
			OpenMacSettings();
		}, _services.Balances, _paletteHotkey?.LastError);
		_settingsWindow.Closed += delegate
		{
			_settingsWindow = null;
		};
		_settingsWindow.Show();
		_settingsWindow.Activate();
	}

	private void Apply(Settings s)
	{
		bool flag = s.AutoHideWindowsTaskbar != _services.Settings.AutoHideWindowsTaskbar || s.RemoveWindowsTaskbar != _services.Settings.RemoveWindowsTaskbar;
		bool flag2 = s.MacDock != _services.Settings.MacDock;
		bool flag3 = CommandPalette.NormalizeHotkey(s.CommandPaletteHotkey) != CommandPalette.NormalizeHotkey(_services.Settings.CommandPaletteHotkey);
		try
		{
			s.Save(SettingsPath);
		}
		catch (Exception ex)
		{
			Log(ex);
		}
		_services.Settings = s;
		_services.InvalidateData();
		if (flag3)
		{
			_paletteHotkey?.Register(s.CommandPaletteHotkey);
		}
		if (flag2)
		{
			if (s.MacDock)
			{
				TaskbarRemover.SetEnabled(on: false);
				AppBar.SetTaskbarAutoHide(on: false);
				StopClassicMenuBar();
				StartMac();
			}
			else
			{
				StopMac();
				flag = true;
				StartClassicMenuBar();
			}
		}
		if (flag && _mac == null)
		{
			TaskbarRemover.SetEnabled(on: false);
			AppBar.SetTaskbarAutoHide(on: false);
			if (s.RemoveWindowsTaskbar)
			{
				TaskbarRemover.SetEnabled(on: true);
			}
			else if (s.AutoHideWindowsTaskbar)
			{
				AppBar.SetTaskbarAutoHide(on: true);
			}
		}
		BuildStrips();
	}

	private void StopMac()
	{
		if (_mac != null)
		{
			try
			{
				_mac.ReleaseShell();
				_mac.Close();
			}
			catch (Exception ex)
			{
				Log(ex);
			}
			_mac = null;
		}
	}

	private void OpenMacSettings()
	{
		if (_mac != null)
		{
			_mac.OpenSettings();
		}
	}

	private void ExitApp()
	{
		try
		{
			_paletteHotkey?.Dispose();
		}
		catch (Exception)
		{
		}
		try
		{
			_services?.Dispose();
		}
		catch (Exception)
		{
		}
		AppBar.RestoreTaskbar();
		TaskbarRemover.SetEnabled(on: false);
		StopMac();
		StopClassicMenuBar();
		if (_tray != null)
		{
			_tray.Visible = false;
			_tray.Dispose();
		}
		_dock?.Close();
		_dockRight?.Close();
		Shutdown();
	}

	protected override void OnExit(ExitEventArgs e)
	{
		try
		{
			_paletteHotkey?.Dispose();
			_paletteHotkey = null;
		}
		catch (Exception)
		{
		}
		try
		{
			_mac?.ReleaseShell();
		}
		catch (Exception)
		{
		}
		StopClassicMenuBar();
		if (_tray != null)
		{
			_tray.Visible = false;
			_tray.Dispose();
			_tray = null;
		}
		if (Volatile.Read(in _selfRestart) != 2)
		{
			AppBar.RestoreTaskbar();
			TaskbarRemover.SetEnabled(on: false);
		}
		base.OnExit(e);
	}

	private static void TrySelfRestart()
	{
		if (Interlocked.CompareExchange(ref _selfRestart, 1, 0) != 0)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Services.DataDir);
			string path = Path.Combine(Services.DataDir, "cizim-yeniden.json");
			IReadOnlyList<DateTime> previous = RenderRestartPolicy.Parse(File.Exists(path) ? File.ReadAllText(path) : null);
			DateTime utcNow = DateTime.UtcNow;
			if (!RenderRestartPolicy.ShouldRestart(previous, utcNow))
			{
				Interlocked.Exchange(ref _selfRestart, 0);
				return;
			}
			File.WriteAllText(path, RenderRestartPolicy.Serialize(RenderRestartPolicy.Record(previous, utcNow)));
			LogLine("Çizim motoru çöktü, dock yeniden başlatılıyor");
			string processPath = Environment.ProcessPath;
			if (string.IsNullOrEmpty(processPath) || !File.Exists(processPath))
			{
				Interlocked.Exchange(ref _selfRestart, 0);
				return;
			}
			try
			{
				_single?.ReleaseMutex();
			}
			catch (Exception)
			{
			}
			try
			{
				_single?.Dispose();
			}
			catch (Exception)
			{
			}
			_single = null;
			Process process = Process.Start(new ProcessStartInfo(processPath)
			{
				UseShellExecute = false,
				ArgumentList = { "--autostart" }
			});
			if (process == null)
			{
				Interlocked.Exchange(ref _selfRestart, 0);
				return;
			}
			TaskbarRemover.TransferOwner(process.Id);
			TaskbarState.TransferOwner(process.Id);
			Interlocked.Exchange(ref _selfRestart, 2);
			System.Windows.Application.Current.Shutdown();
		}
		catch (Exception ex3)
		{
			Log(ex3);
			Interlocked.Exchange(ref _selfRestart, 0);
		}
	}

	private static void LogLine(string line)
	{
		try
		{
			Directory.CreateDirectory(Services.DataDir);
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	private async void EverythingTani(string[] args)
	{
		StringBuilder sb = new StringBuilder();
		string text = ((args.Length > 1) ? args[1] : "ac");
		string q = ((args.Length > 2) ? args[2] : "kutay");
		try
		{
			if (text == "kapat")
			{
				EverythingLauncher.StopIfStartedByDock();
				sb.AppendLine("kapat: istendi");
			}
			else
			{
				sb.AppendLine("calisiyordu: " + EverythingClient.Running);
				Stopwatch t = Stopwatch.StartNew();
				bool value = await EverythingLauncher.EnsureRunning();
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(35, 4, stringBuilder);
				handler.AppendLiteral("hazir: ");
				handler.AppendFormatted(value);
				handler.AppendLiteral(" (");
				handler.AppendFormatted(t.ElapsedMilliseconds);
				handler.AppendLiteral(" ms), db: ");
				handler.AppendFormatted(EverythingLauncher.DbLoaded());
				handler.AppendLiteral(", pencere acik: ");
				handler.AppendFormatted(EverythingLauncher.MainWindowVisible());
				stringBuilder2.AppendLine(ref handler);
				using EverythingClient c = new EverythingClient();
				List<string> roots = WindowsSearch.UserRoots();
				List<SearchHit> list = await c.Search(WinSearch.EverythingQuery(q, roots), 40);
				List<SearchHit> list2 = list?.Where((SearchHit h) => WinSearch.AllowedFile(h.FullPath, roots)).Take(8).ToList();
				stringBuilder = sb;
				StringBuilder stringBuilder3 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(10, 2, stringBuilder);
				handler.AppendLiteral("arama '");
				handler.AppendFormatted(q);
				handler.AppendLiteral("': ");
				handler.AppendFormatted((list == null) ? "yanit yok" : (list.Count + " sonuc, gosterilecek " + list2.Count));
				stringBuilder3.AppendLine(ref handler);
			}
		}
		catch (Exception ex)
		{
			sb.AppendLine("HATA: " + ex.GetType().Name + " " + ex.Message);
		}
		try
		{
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "kutidock-everything-tani.txt"), sb.ToString());
		}
		catch (Exception)
		{
		}
		Shutdown(0);
	}

	private static void SesTani()
	{
		StringBuilder sb = new StringBuilder();
		CoreAudio.Error = delegate(string w, Exception ex2)
		{
			StringBuilder stringBuilder = sb;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(8, 3, stringBuilder);
			handler.AppendFormatted(w);
			handler.AppendLiteral(" HATA: ");
			handler.AppendFormatted(ex2.GetType().Name);
			handler.AppendLiteral(" ");
			handler.AppendFormatted(ex2.Message);
			stringBuilder.AppendLine(ref handler);
		};
		CoreAudio coreAudio = new CoreAudio();
		sb.AppendLine("apartment: " + Thread.CurrentThread.GetApartmentState());
		List<CoreAudio.Device> list = coreAudio.Outputs();
		sb.AppendLine("aygit: " + list.Count + ", varsayilan: " + list.Count((CoreAudio.Device d) => d.IsDefault));
		(float, bool)? tuple = coreAudio.Read();
		sb.AppendLine("okuma: " + ((!tuple.HasValue) ? "yok" : $"{tuple.Value.Item1:0.00} sessiz={tuple.Value.Item2}"));
		try
		{
			File.WriteAllText(Path.Combine(Path.GetTempPath(), "kutidock-ses-tani.txt"), sb.ToString());
		}
		catch (Exception)
		{
		}
	}

	private static void Log(Exception ex)
	{
		if (ex == null)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Services.DataDir);
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ex}\n\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}
}
