using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock;

internal sealed class Services : IDisposable
{
	public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KutiDock");

	public static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20.0)
	};

	public Settings Settings;

	public readonly CoreAudio Audio = new CoreAudio();

	public double Cpu;

	public double Ram;

	public double Gpu = -1.0;

	public ulong RamUsed;

	public ulong RamTotal;

	public double Down;

	public double Up;

	public readonly List<double> DownHistory = new List<double>();

	public int? Battery;

	public bool Charging;

	public bool HasBattery;

	private Native.FILETIME _i0;

	private Native.FILETIME _k0;

	private Native.FILETIME _u0;

	private long _rx0 = -1L;

	private long _tx0;

	private DateTime _net0;

	public WeatherNow Weather;

	private DateTime _weatherAt = DateTime.MinValue;

	public List<DriveInfo> Drives = new List<DriveInfo>();

	private DateTime _drivesAt = DateTime.MinValue;

	public string CursorTier;

	private DateTime _tierAt = DateTime.MinValue;

	public readonly CursorAccount Cursor = new CursorAccount();

	public readonly AiBalanceService Balances = new AiBalanceService();

	public readonly GeminiBridge Gemini = new GeminiBridge();

	private PerformanceCounterHelper _gpu;

	private bool _busyWeather;

	private bool _busyTier;

	private volatile bool _busyGpu;

	private DateTime _lastTick;

	private static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public (ManualLimit Limit, bool Live) GrokBotLimit()
	{
		CursorAccount cursor = Cursor;
		if (cursor.SignedIn && !cursor.NeedsRelogin)
		{
			SandUsage sand = cursor.Sand;
			if ((object)sand != null && sand.Enabled && sand.Percent.HasValue)
			{
				DateTimeOffset? sandAt = cursor.SandAt;
				if (sandAt.HasValue)
				{
					DateTimeOffset valueOrDefault = sandAt.GetValueOrDefault();
					if (DateTimeOffset.Now - valueOrDefault < TimeSpan.FromMinutes(30.0))
					{
						return (Limit: new ManualLimit
						{
							Percent = sand.Percent,
							ResetsAt = sand.ResetsAt,
							UpdatedAt = valueOrDefault
						}, Live: true);
					}
				}
			}
		}
		return (Limit: Settings.GrokBot, Live: false);
	}

	public Services(Settings s)
	{
		Settings = s;
		Http.DefaultRequestHeaders.UserAgent.ParseAdd("KutiDock/1.0");
		Native.GetSystemTimes(out _i0, out _k0, out _u0);
		_gpu = new PerformanceCounterHelper();
		Gemini.Start();
	}

	public void Tick()
	{
		if ((DateTime.UtcNow - _lastTick).TotalMilliseconds < 700.0)
		{
			return;
		}
		_lastTick = DateTime.UtcNow;
		Native.GetSystemTimes(out var idle, out var kernel, out var user);
		Cpu = Format.CpuPercent(_i0.Value, _k0.Value, _u0.Value, idle.Value, kernel.Value, user.Value);
		_i0 = idle;
		_k0 = kernel;
		_u0 = user;
		Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX
		{
			dwLength = (uint)Marshal.SizeOf<Native.MEMORYSTATUSEX>()
		};
		if (Native.GlobalMemoryStatusEx(ref m))
		{
			Ram = m.dwMemoryLoad;
			RamTotal = m.ullTotalPhys;
			RamUsed = m.ullTotalPhys - m.ullAvailPhys;
		}
		if (DateTime.Now.Second % 2 == 0 && !_busyGpu)
		{
			_busyGpu = true;
			Task.Run(delegate
			{
				Gpu = _gpu.Read();
				_busyGpu = false;
			});
		}
		long num = 0L;
		long num2 = 0L;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus == OperationalStatus.Up && networkInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
				{
					IPInterfaceStatistics iPStatistics = networkInterface.GetIPStatistics();
					num += iPStatistics.BytesReceived;
					num2 += iPStatistics.BytesSent;
				}
			}
		}
		catch (Exception)
		{
		}
		DateTime utcNow = DateTime.UtcNow;
		if (_rx0 >= 0)
		{
			double num4 = Math.Max(0.2, (utcNow - _net0).TotalSeconds);
			Down = Math.Max(0.0, (double)(num - _rx0) / num4);
			Up = Math.Max(0.0, (double)(num2 - _tx0) / num4);
			DownHistory.Add(Down);
			if (DownHistory.Count > 40)
			{
				DownHistory.RemoveAt(0);
			}
		}
		_rx0 = num;
		_tx0 = num2;
		_net0 = utcNow;
		if (Native.GetSystemPowerStatus(out var s))
		{
			HasBattery = (s.BatteryFlag & 0x80) == 0 && s.BatteryLifePercent <= 100;
			Battery = (HasBattery ? new int?(s.BatteryLifePercent) : ((int?)null));
			Charging = s.ACLineStatus == 1;
		}
		RefreshSlowData();
	}

	public static string AppName(string path)
	{
		if (Names.TryGetValue(path, out var value))
		{
			return value;
		}
		try
		{
			value = FileVersionInfo.GetVersionInfo(path).FileDescription;
		}
		catch (Exception)
		{
		}
		if (string.IsNullOrWhiteSpace(value))
		{
			value = Path.GetFileNameWithoutExtension(path);
		}
		return Names[path] = value.Trim();
	}

	private void RefreshSlowData()
	{
		DateTime now = DateTime.Now;
		if (!_busyWeather && (now - _weatherAt).TotalMinutes >= 30.0)
		{
			_busyWeather = true;
			LoadWeather();
		}
		if ((now - _drivesAt).TotalSeconds >= 30.0)
		{
			_drivesAt = now;
			try
			{
				Drives = DriveInfo.GetDrives().Where(delegate(DriveInfo d)
				{
					bool flag = d.IsReady;
					if (flag)
					{
						DriveType driveType = d.DriveType;
						bool flag2 = (uint)(driveType - 2) <= 1u;
						flag = flag2;
					}
					return flag && d.TotalSize > 0;
				}).ToList();
			}
			catch (Exception)
			{
			}
		}
		if (!_busyTier && (now - _tierAt).TotalHours >= 6.0)
		{
			_busyTier = true;
			LoadCursorTier();
		}
		Cursor.RefreshSand();
		Balances.Refresh(force: false);
	}

	public void InvalidateData()
	{
		_weatherAt = DateTime.MinValue;
		_drivesAt = DateTime.MinValue;
	}

	private async Task LoadWeather()
	{
		try
		{
			Weather = KutiDock.Core.Weather.Parse(await Http.GetStringAsync(KutiDock.Core.Weather.Url(Settings.Latitude, Settings.Longitude)));
		}
		catch (Exception)
		{
		}
		finally
		{
			_weatherAt = DateTime.Now;
			_busyWeather = false;
		}
	}

	private async Task LoadCursorTier()
	{
		_ = 1;
		try
		{
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "cursor-agent", "agent.cmd");
			if (!File.Exists(text))
			{
				return;
			}
			ProcessStartInfo startInfo = new ProcessStartInfo(text, "about --format json")
			{
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				WindowStyle = ProcessWindowStyle.Hidden
			};
			Process p = Process.Start(startInfo);
			try
			{
				Task<string> outTask = p.StandardOutput.ReadToEndAsync();
				if (!(await Task.Run(() => p.WaitForExit(30000))))
				{
					try
					{
						p.Kill(entireProcessTree: true);
						return;
					}
					catch (Exception)
					{
						return;
					}
				}
				CursorTier = Limits.ParseCursorTier(await outTask) ?? CursorTier;
			}
			finally
			{
				if (p != null)
				{
					((IDisposable)p).Dispose();
				}
			}
		}
		catch (Exception)
		{
		}
		finally
		{
			_tierAt = DateTime.Now;
			_busyTier = false;
		}
	}

	public void Dispose()
	{
		_gpu?.Dispose();
		Gemini.Dispose();
	}
}
