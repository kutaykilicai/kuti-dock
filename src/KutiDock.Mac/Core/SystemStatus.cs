using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Threading;
using KutiDock.Core;
using KutiDock.Mac.Interop;
using KutiDock.Mac.UI;

namespace KutiDock.Mac.Core;

internal sealed class SystemStatus : IDisposable
{
	private readonly DispatcherTimer _timer = new DispatcherTimer
	{
		Interval = TimeSpan.FromSeconds(1.0)
	};

	private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

	private readonly AgyUsageService _agy = new AgyUsageService();

	private IMMDeviceEnumerator? _audio;

	private Guid? _wifiInterface;

	private int _ticks;

	private bool _barsVisible = true;

	private bool _paused;

	private long _lastMetricsMs = long.MinValue;

	private bool _hasCpuBaseline;

	private ulong _idle0;

	private ulong _kernel0;

	private ulong _user0;

	private bool _disposed;

	private nint _wlan;

	public double? Volume { get; private set; }

	public bool Muted { get; private set; }

	public NetworkKind Network { get; private set; }

	public int WifiSignal { get; private set; }

	public bool HasBattery { get; private set; }

	public int? BatteryPercent { get; private set; }

	public bool Charging { get; private set; }

	public int? CpuPercent { get; private set; }

	public int? RamPercent { get; private set; }

	public ulong RamUsedBytes { get; private set; }

	public ulong RamTotalBytes { get; private set; }

	public AgyUsageReport? Agy => _agy.Report;

	public AgyUsageService AgyService => _agy;

	public event Action? Changed;

	public SystemStatus()
	{
		try
		{
			_audio = (IMMDeviceEnumerator)new MMDeviceEnumerator();
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Accessing the volume");
		}
		_agy.Changed += delegate
		{
			_dispatcher.BeginInvoke((Action)delegate
			{
				if (!_disposed)
				{
					this.Changed?.Invoke();
				}
			});
		};
		_agy.ReadCache(force: true);
		NetworkChange.NetworkAddressChanged += OnNetworkChanged;
		NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
		_timer.Tick += delegate
		{
			Poll();
		};
		RefreshNetwork();
		Poll();
		_timer.Start();
	}

	public void Dispose()
	{
		_disposed = true;
		_timer.Stop();
		NetworkChange.NetworkAddressChanged -= OnNetworkChanged;
		NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
		if (_audio != null)
		{
			Marshal.ReleaseComObject(_audio);
		}
		_audio = null;
		if (_wlan != IntPtr.Zero)
		{
			NativeMethods.WlanCloseHandle(_wlan, IntPtr.Zero);
		}
		_wlan = IntPtr.Zero;
	}

	public void SetPaused(bool paused)
	{
		if (!_disposed)
		{
			_paused = paused;
			if (paused)
			{
				_hasCpuBaseline = false;
				_timer.Stop();
			}
			else if (!_timer.IsEnabled)
			{
				_timer.Start();
			}
		}
	}

	public void SetBarsVisible(bool visible)
	{
		if (!_disposed && _barsVisible != visible)
		{
			_barsVisible = visible;
			if (!visible)
			{
				_hasCpuBaseline = false;
			}
		}
	}

	public Task<AgyUsageReport?> RefreshAgyForPanelAsync()
	{
		return _agy.RefreshForPanelAsync(forceIfMissing: true);
	}

	private void OnNetworkChanged(object? sender, EventArgs e)
	{
		_dispatcher.BeginInvoke((Action)delegate
		{
			if (!_disposed)
			{
				RefreshNetwork();
				this.Changed?.Invoke();
			}
		});
	}

	public void Poll(bool force)
	{
		if (!_disposed)
		{
			if (force)
			{
				RefreshNetwork();
			}
			Poll();
			if (force)
			{
				this.Changed?.Invoke();
			}
		}
	}

	private void Poll()
	{
		(double?, bool, int, bool, int?, bool, int?, int?, AgyUsageReport?) valueTuple = (Volume, Muted, WifiSignal, HasBattery, BatteryPercent, Charging, CpuPercent, RamPercent, Agy);
		ReadVolume();
		ReadBattery();
		if (Network == NetworkKind.Wifi && _ticks++ % 5 == 0)
		{
			WifiSignal = ReadWifiSignal();
		}
		SampleMetricsIfAllowed();
		PollAgyIfVisible();
		(double?, bool, int, bool, int?, bool, int?, int?, AgyUsageReport) tuple = valueTuple;
		double? volume = Volume;
		bool muted = Muted;
		int wifiSignal = WifiSignal;
		bool hasBattery = HasBattery;
		int? batteryPercent = BatteryPercent;
		bool charging = Charging;
		int? cpuPercent = CpuPercent;
		int? ramPercent = RamPercent;
		AgyUsageReport agy = Agy;
		if (tuple.Item1 != volume || tuple.Item2 != muted || tuple.Item3 != wifiSignal || tuple.Item4 != hasBattery || tuple.Item5 != batteryPercent || tuple.Item6 != charging || tuple.Item7 != cpuPercent || tuple.Rest.Item1 != ramPercent || tuple.Rest.Item2 != agy)
		{
			this.Changed?.Invoke();
		}
	}

	private void PollAgyIfVisible()
	{
		bool isOpen = ControlPanelWindow.IsOpen;
		bool pillVisible = _barsVisible && !_paused && (_agy.Report?.HasData ?? false);
		if (!_paused && (isOpen || _barsVisible))
		{
			_agy.ReadCache();
			_agy.MaybeRefreshCliInBackground(isOpen, pillVisible, _paused);
		}
	}

	private void SampleMetricsIfAllowed()
	{
		long tickCount = Environment.TickCount64;
		if (!SystemMetricsPolicy.ShouldSample(_barsVisible, _paused, tickCount, _lastMetricsMs))
		{
			return;
		}
		_lastMetricsMs = tickCount;
		try
		{
			if (NativeMethods.GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
			{
				ulong value = idleTime.Value;
				ulong value2 = kernelTime.Value;
				ulong value3 = userTime.Value;
				if (_hasCpuBaseline)
				{
					double a = Format.CpuPercent(_idle0, _kernel0, _user0, value, value2, value3);
					CpuPercent = Math.Clamp((int)Math.Round(a), 0, 100);
				}
				_idle0 = value;
				_kernel0 = value2;
				_user0 = value3;
				_hasCpuBaseline = true;
			}
			NativeMethods.MEMORYSTATUSEX buffer = new NativeMethods.MEMORYSTATUSEX
			{
				dwLength = (uint)Marshal.SizeOf<NativeMethods.MEMORYSTATUSEX>()
			};
			if (NativeMethods.GlobalMemoryStatusEx(ref buffer))
			{
				RamPercent = (int)Math.Clamp(buffer.dwMemoryLoad, 0u, 100u);
				RamTotalBytes = buffer.ullTotalPhys;
				RamUsedBytes = ((buffer.ullTotalPhys >= buffer.ullAvailPhys) ? (buffer.ullTotalPhys - buffer.ullAvailPhys) : 0);
			}
		}
		catch (Exception)
		{
		}
	}

	private void ReadVolume()
	{
		IMMDevice device = null;
		object endpoint = null;
		try
		{
			if (_audio == null || _audio.GetDefaultAudioEndpoint(0, 1, out device) != 0)
			{
				Volume = null;
				return;
			}
			Guid iid = typeof(IAudioEndpointVolume).GUID;
			if (device.Activate(ref iid, 23, IntPtr.Zero, out endpoint) == 0)
			{
				IAudioEndpointVolume obj = (IAudioEndpointVolume)endpoint;
				if (obj.GetMasterVolumeLevelScalar(out var level) == 0)
				{
					Volume = level;
				}
				if (obj.GetMute(out var mute) == 0)
				{
					Muted = mute;
				}
			}
		}
		catch (Exception)
		{
			Volume = null;
		}
		finally
		{
			if (endpoint != null)
			{
				Marshal.ReleaseComObject(endpoint);
			}
			if (device != null)
			{
				Marshal.ReleaseComObject(device);
			}
		}
	}

	private void ReadBattery()
	{
		if (!NativeMethods.GetSystemPowerStatus(out var status) || status.BatteryFlag == 128 || status.BatteryFlag == byte.MaxValue)
		{
			HasBattery = false;
			return;
		}
		HasBattery = true;
		BatteryPercent = ((status.BatteryLifePercent <= 100) ? new int?(status.BatteryLifePercent) : ((int?)null));
		Charging = status.ACLineStatus == 1;
	}

	private void RefreshNetwork()
	{
		NetworkKind networkKind = NetworkKind.None;
		try
		{
			NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
			foreach (NetworkInterface networkInterface in allNetworkInterfaces)
			{
				if (networkInterface.OperationalStatus != OperationalStatus.Up)
				{
					continue;
				}
				NetworkInterfaceType networkInterfaceType = networkInterface.NetworkInterfaceType;
				bool flag = ((networkInterfaceType == NetworkInterfaceType.Loopback || networkInterfaceType == NetworkInterfaceType.Tunnel) ? true : false);
				if (flag || !networkInterface.GetIPProperties().GatewayAddresses.Any((GatewayIPAddressInformation g) => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(IPAddress.Any)))
				{
					continue;
				}
				if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
				{
					if (networkKind == NetworkKind.None)
					{
						networkKind = NetworkKind.Wifi;
					}
				}
				else
				{
					networkKind = NetworkKind.Ethernet;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Reading network connections");
		}
		Network = networkKind;
		_wifiInterface = null;
		WifiSignal = ((networkKind == NetworkKind.Wifi) ? ReadWifiSignal() : 0);
	}

	private int ReadWifiSignal()
	{
		if (_wlan == IntPtr.Zero && NativeMethods.WlanOpenHandle(2u, IntPtr.Zero, out var _, out _wlan) != 0)
		{
			_wlan = IntPtr.Zero;
			return 100;
		}
		Guid? wifiInterface = _wifiInterface;
		if (!wifiInterface.HasValue)
		{
			_wifiInterface = ConnectedWifiInterface(_wlan);
		}
		wifiInterface = _wifiInterface;
		if (wifiInterface.HasValue)
		{
			Guid interfaceGuid = wifiInterface.GetValueOrDefault();
			if (NativeMethods.WlanQueryInterface(_wlan, ref interfaceGuid, 7, IntPtr.Zero, out var dataSize, out var data, IntPtr.Zero) != 0)
			{
				_wifiInterface = null;
				NativeMethods.WlanCloseHandle(_wlan, IntPtr.Zero);
				_wlan = IntPtr.Zero;
				return 100;
			}
			try
			{
				return (dataSize > 576) ? Math.Clamp(Marshal.ReadInt32(data, 576), 0, 100) : 100;
			}
			finally
			{
				NativeMethods.WlanFreeMemory(data);
			}
		}
		return 100;
	}

	private static Guid? ConnectedWifiInterface(nint handle)
	{
		if (NativeMethods.WlanEnumInterfaces(handle, IntPtr.Zero, out var interfaceList) != 0)
		{
			return null;
		}
		try
		{
			int num = Marshal.ReadInt32(interfaceList);
			for (int i = 0; i < num; i++)
			{
				nint ptr = interfaceList + 8 + i * 532;
				if (Marshal.ReadInt32(ptr, 528) == 1)
				{
					return Marshal.PtrToStructure<Guid>(ptr);
				}
			}
			return null;
		}
		finally
		{
			NativeMethods.WlanFreeMemory(interfaceList);
		}
	}
}
