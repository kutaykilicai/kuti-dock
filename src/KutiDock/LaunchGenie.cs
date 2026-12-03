using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock;

internal static class LaunchGenie
{
	private delegate void WinEventProc(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time);

	private sealed class Pending
	{
		public string Key;

		public Func<(RECT Icon, KutiDock.Mac.Core.DockEdge Edge, nint Dock)?> Target;

		public DateTime Until;
	}

	private const uint EVENT_OBJECT_SHOW = 32770u;

	private const uint WINEVENT_OUTOFCONTEXT = 0u;

	private const uint WINEVENT_SKIPOWNPROCESS = 2u;

	private const long WS_EX_LAYERED = 524288L;

	private const long WS_EX_TOOLWINDOW = 128L;

	private const long WS_CAPTION = 12582912L;

	private const long WS_THICKFRAME = 262144L;

	private const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;

	private const int DWMWA_CLOAK = 13;

	private const uint LWA_ALPHA = 2u;

	public static Func<string, string, bool, string> ResolveKey = (string k, string _, bool _) => k;

	public static Func<string, nint, bool> HasOpenWindows = (string _, nint _) => true;

	public static Func<string, Func<(RECT, KutiDock.Mac.Core.DockEdge, nint)?>> IconFor = (string _) => () => ((RECT, KutiDock.Mac.Core.DockEdge, nint)?)null;

	public static Func<bool> Enabled = () => false;

	public static Func<bool> Peek = () => false;

	private static DateTime _armed = DateTime.MaxValue;

	private static readonly WinEventProc Proc = OnShow;

	private static nint _hook;

	private static readonly List<Pending> Waiting = new List<Pending>();

	private static readonly Dictionary<nint, LaunchGeniePolicy.HideHow> Hidden = new Dictionary<nint, LaunchGeniePolicy.HideHow>();

	private static readonly HashSet<nint> Done = new HashSet<nint>();

	private static readonly List<LaunchGeniePolicy.LaunchPlay> Played = new List<LaunchGeniePolicy.LaunchPlay>();

	private static DispatcherTimer _expire;

	[DllImport("user32.dll")]
	private static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEventProc proc, uint pid, uint tid, uint flags);

	[DllImport("user32.dll")]
	private static extern bool UnhookWinEvent(nint hook);

	[DllImport("user32.dll")]
	private static extern nint GetAncestor(nint h, uint flags);

	[DllImport("user32.dll")]
	private static extern bool IsWindow(nint h);

	[DllImport("user32.dll")]
	private static extern bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags);

	[DllImport("dwmapi.dll")]
	private static extern int DwmSetWindowAttribute(nint h, int attr, ref int value, int size);

	public static void Start()
	{
		if (_hook == IntPtr.Zero)
		{
			_armed = DateTime.UtcNow.AddSeconds(6.0);
			_hook = SetWinEventHook(32770u, 32770u, IntPtr.Zero, Proc, 0u, 0u, 2u);
			_expire = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(500.0)
			};
			_expire.Tick += delegate
			{
				Prune();
			};
			AppDomain.CurrentDomain.ProcessExit += delegate
			{
				RevealAll();
			};
			Trace("başladı (sistem geneli)");
		}
	}

	private static void Trace(string line)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} İlk açılış Genie: {line}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	public static void Expect(string key, Func<(RECT, KutiDock.Mac.Core.DockEdge, nint)?> target)
	{
		try
		{
			(RECT, KutiDock.Mac.Core.DockEdge, nint)? tuple = target();
			if (!tuple.HasValue)
			{
				Trace("atlandı: dock simgesi yok ya da dock üstte");
				return;
			}
			if (!LaunchGeniePolicy.Watch(animations: true, Native.ForegroundIsFullscreen(tuple.Value.Item3)))
			{
				Trace("atlandı: tam ekran");
				return;
			}
			Waiting.RemoveAll((Pending p) => p.Key == key);
			Waiting.Add(new Pending
			{
				Key = (key ?? ""),
				Target = target,
				Until = DateTime.UtcNow.AddMilliseconds(5000.0)
			});
			if (_hook == IntPtr.Zero)
			{
				Start();
			}
			_expire.Start();
		}
		catch (Exception)
		{
		}
	}

	private static void Prune()
	{
		foreach (Pending item in Waiting.FindAll((Pending p) => DateTime.UtcNow > p.Until))
		{
			_ = item;
			Trace($"zaman aşımı: dock'tan başlatılan uygulamanın penceresi {5} sn'de gelmedi; normal açılış");
		}
		Waiting.RemoveAll((Pending p) => DateTime.UtcNow > p.Until);
		if (Waiting.Count == 0)
		{
			_expire?.Stop();
		}
	}

	private static void OnShow(nint hook, uint ev, nint hwnd, int obj, int child, uint thread, uint time)
	{
		if (obj != 0 || child != 0 || hwnd == IntPtr.Zero)
		{
			return;
		}
		try
		{
			if (GetAncestor(hwnd, 2u) != hwnd)
			{
				return;
			}
			long num = ((IntPtr)Native.GetWindowLongPtr(hwnd, -16)).ToInt64();
			long num2 = ((IntPtr)Native.GetWindowLongPtr(hwnd, -20)).ToInt64();
			bool toolOrOwned = (num2 & 0x80) != 0L || Native.GetWindow(hwnd, 4u) != IntPtr.Zero;
			bool hasFrame = (num & 0xC00000) == 12582912 || (num & 0x40000) != 0;
			Native.GetWindowRect(hwnd, out var r);
			if (!LaunchGeniePolicy.MainWindowShape(toolOrOwned, hasFrame, r.Right - r.Left, r.Bottom - r.Top, Native.ClassName(hwnd)) || (num & 0x20000000) != 0L || Hidden.ContainsKey(hwnd) || Done.Contains(hwnd) || (Waiting.Count <= 0 && (DateTime.UtcNow < _armed || !Enabled())))
			{
				return;
			}
			Native.GetWindowThreadProcessId(hwnd, out var pid);
			string text = Native.ProcessPath(pid) ?? "";
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text);
			bool flag = text.Length > 0 && OptimizeRules.IsGame(fileNameWithoutExtension, text);
			string text2 = Native.ClassName(hwnd);
			if (!LaunchGeniePolicy.Candidate(pid == (uint)Environment.ProcessId, toolOrOwned, hasFrame, r.Right - r.Left, r.Bottom - r.Top, text2, fileNameWithoutExtension, flag))
			{
				if (flag || LaunchGeniePolicy.IsUac(text2, fileNameWithoutExtension))
				{
					Trace("atlandı (" + fileNameWithoutExtension + "): " + (flag ? "oyun" : "UAC"));
				}
				return;
			}
			if ((num2 & 0x80000) != 0L)
			{
				Trace("atlandı (" + fileNameWithoutExtension + "): pencere kendi saydamlığını yönetiyor");
				return;
			}
			bool packaged = fileNameWithoutExtension.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase) || text.Contains("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase);
			string key = AppGrouping.WindowKey(text, Native.AppUserModelId(hwnd), packaged);
			key = ResolveKey(key, Native.WindowTitle(hwnd), text2.StartsWith("Chrome_WidgetWin", StringComparison.Ordinal));
			Pending p = Waiting.Find((Pending w) => LaunchGeniePolicy.Matches(w.Key, key));
			bool flag2 = p != null;
			if (p != null)
			{
				Waiting.Remove(p);
				Prune();
			}
			else
			{
				if (DateTime.UtcNow < _armed || !Enabled() || HasOpenWindows(key, hwnd))
				{
					return;
				}
				p = new Pending
				{
					Key = key,
					Target = IconFor(key),
					Until = DateTime.UtcNow
				};
			}
			if (Done.Count > 500)
			{
				Done.Clear();
			}
			Done.Add(hwnd);
			Func<(RECT, KutiDock.Mac.Core.DockEdge, nint)?> func = () => p.Target() ?? IconFor(p.Key)() ?? IconFor(key)();
			if (Native.ForegroundIsFullscreen(func()?.Item3 ?? IntPtr.Zero))
			{
				Trace("atlandı (" + fileNameWithoutExtension + "): tam ekran");
				return;
			}
			DateTime now = DateTime.UtcNow;
			Played.RemoveAll((LaunchGeniePolicy.LaunchPlay x) => now - x.AtUtc > TimeSpan.FromMilliseconds(43200000.0));
			bool freshLaunch = flag2 && !HasOpenWindows(key, hwnd);
			if (LaunchGeniePolicy.AlreadyPlayed(Played, key, (int)pid, now, freshLaunch))
			{
				Trace("atlandı (" + fileNameWithoutExtension + "): aynı süreçte veya birkaç saniye içinde zaten oynatıldı");
				return;
			}
			Played.Add(new LaunchGeniePolicy.LaunchPlay(key, (int)pid, now));
			Trace("bulundu (" + fileNameWithoutExtension + "): " + (flag2 ? "dock'tan başlatıldı" : "sistem geneli ilk pencere"));
			if (Peek())
			{
				Trace("dock kısa süre gösterildi (" + fileNameWithoutExtension + ")");
			}
			Play(hwnd, func, fileNameWithoutExtension);
		}
		catch (Exception)
		{
		}
	}

	private static void Play(nint hwnd, Func<(RECT Icon, KutiDock.Mac.Core.DockEdge Edge, nint Dock)?> live, string exe)
	{
		int value = 1;
		DwmSetWindowAttribute(hwnd, 3, ref value, 4);
		LaunchGeniePolicy.HideHow hideHow = HideWindow(hwnd);
		if (hideHow == LaunchGeniePolicy.HideHow.None)
		{
			int value2 = 0;
			DwmSetWindowAttribute(hwnd, 3, ref value2, 4);
			Trace("atlandı (" + exe + "): pencere başka süreçten gizlenemiyor; çift görüntü olmasın diye normal açılış");
			return;
		}
		Hidden[hwnd] = hideHow;
		Dispatcher ui = Dispatcher.CurrentDispatcher;
		DateTime started = DateTime.UtcNow;
		DateTime until = started.AddMilliseconds(4000.0);
		DispatcherTimer guard = new DispatcherTimer
		{
			Interval = TimeSpan.FromMilliseconds(5500.0)
		};
		guard.Tick += delegate
		{
			guard.Stop();
			Reveal(hwnd);
		};
		guard.Start();
		uint[] buffer = null;
		Delay(Poll);
		static void Delay(Action a)
		{
			DispatcherTimer d = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(70.0)
			};
			d.Tick += delegate
			{
				d.Stop();
				a();
			};
			d.Start();
		}
		void Poll()
		{
			Task.Run(delegate
			{
				GenieCapture genieCapture = (IsWindow(hwnd) ? GenieCapture.From(hwnd, ref buffer) : null);
				double totalMilliseconds = (DateTime.UtcNow - started).TotalMilliseconds;
				return (genieCapture == null || !FrameCheck.AcceptFrame(genieCapture.Pixels, genieCapture.Width, genieCapture.Height, totalMilliseconds)) ? null : genieCapture;
			}).ContinueWith((Task<GenieCapture> t) => ui.BeginInvoke((Action)delegate
			{
				try
				{
					if (!IsWindow(hwnd))
					{
						Hidden.Remove(hwnd);
						guard.Stop();
					}
					else
					{
						GenieCapture genieCapture = ((t.Status == TaskStatus.RanToCompletion) ? t.Result : null);
						if (genieCapture == null)
						{
							if (DateTime.UtcNow < until)
							{
								Delay(Poll);
							}
							else
							{
								Trace($"atlandı ({exe}): {4.0:0.#} sn'de dolu kare çizilmedi; normal gösterildi");
								guard.Stop();
								Reveal(hwnd);
							}
						}
						else
						{
							Peek();
							(RECT, KutiDock.Mac.Core.DockEdge, nint)? tuple = live();
							if (!tuple.HasValue || Native.IsIconic(hwnd) || !ClassicGenie.PlayLaunch(hwnd, genieCapture, tuple.Value.Item1, tuple.Value.Item2, tuple.Value.Item3, delegate
							{
								guard.Stop();
								Reveal(hwnd);
							}))
							{
								guard.Stop();
								Reveal(hwnd);
								Trace("atlandı (" + exe + "): " + ((!tuple.HasValue) ? "simge hedefi yok" : "Genie oynatılamadı (başka animasyon ya da ekran kartı)"));
							}
							else
							{
								Trace("oynatıldı (" + exe + ")");
							}
						}
					}
				}
				catch (Exception)
				{
					guard.Stop();
					Reveal(hwnd);
				}
			}));
		}
	}

	private static LaunchGeniePolicy.HideHow HideWindow(nint hwnd)
	{
		int value = 1;
		int num = DwmSetWindowAttribute(hwnd, 13, ref value, 4);
		long num2 = ((IntPtr)Native.GetWindowLongPtr(hwnd, -20)).ToInt64();
		bool flag = false;
		bool flag2 = false;
		if (num != 0)
		{
			Native.SetWindowLongPtr(hwnd, -20, new IntPtr(num2 | 0x80000));
			flag = (((IntPtr)Native.GetWindowLongPtr(hwnd, -20)).ToInt64() & 0x80000) != 0;
			flag2 = flag && SetLayeredWindowAttributes(hwnd, 0u, 0, 2u);
			if (flag && !flag2)
			{
				Native.SetWindowLongPtr(hwnd, -20, new IntPtr(num2));
			}
		}
		return LaunchGeniePolicy.Hide(num, flag, flag2);
	}

	private static void Reveal(nint hwnd)
	{
		if (!Hidden.Remove(hwnd, out var value) || !IsWindow(hwnd))
		{
			return;
		}
		try
		{
			if (value == LaunchGeniePolicy.HideHow.Cloak)
			{
				int value2 = 0;
				DwmSetWindowAttribute(hwnd, 13, ref value2, 4);
			}
			else
			{
				SetLayeredWindowAttributes(hwnd, 0u, byte.MaxValue, 2u);
				long num = ((IntPtr)Native.GetWindowLongPtr(hwnd, -20)).ToInt64();
				Native.SetWindowLongPtr(hwnd, -20, new IntPtr(num & -524289));
			}
			int value3 = 0;
			DwmSetWindowAttribute(hwnd, 3, ref value3, 4);
			DispatcherTimer t = new DispatcherTimer
			{
				Interval = TimeSpan.FromMilliseconds(400.0)
			};
			t.Tick += delegate
			{
				t.Stop();
				if (Native.GetForegroundWindow() == hwnd && MinimizeGenie.Enabled())
				{
					ClassicGenie.Hold(hwnd);
				}
			};
			t.Start();
		}
		catch (Exception)
		{
		}
	}

	public static void RevealAll()
	{
		foreach (nint item in new List<nint>(Hidden.Keys))
		{
			Reveal(item);
		}
	}
}
