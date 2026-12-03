using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal sealed class MonitorBrightnessController : IDisposable
{
	private sealed class MonitorSlot
	{
		public required MonitorBrightnessInfo Info;

		public nint PhysicalHandle;

		public uint MinRaw;

		public uint MaxRaw;

		public string? WmiInstanceName;

		public long LastSentMs = long.MinValue;

		public int PendingPercent = -1;

		public bool Sending;
	}

	private readonly object _gate = new object();

	private readonly List<MonitorSlot> _slots = new List<MonitorSlot>();

	private bool _disposed;

	public IReadOnlyList<MonitorBrightnessInfo> Monitors
	{
		get
		{
			lock (_gate)
			{
				return _slots.Select((MonitorSlot s) => s.Info).ToList();
			}
		}
	}

	public Task<IReadOnlyList<MonitorBrightnessInfo>> LoadAsync()
	{
		return Task.Run((Func<IReadOnlyList<MonitorBrightnessInfo>>)delegate
		{
			if (_disposed)
			{
				return Array.Empty<MonitorBrightnessInfo>();
			}
			List<(string, string)> entries = QueryWmiMonitorIds();
			List<(string, int)> entries2 = QueryWmiBrightness();
			List<Display> list = Displays.All();
			List<MonitorSlot> list2 = new List<MonitorSlot>();
			HashSet<string> used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < list.Count; i++)
			{
				if (_disposed)
				{
					break;
				}
				Display display = list[i];
				string displayDeviceInterfaceId = GetDisplayDeviceInterfaceId(display.DeviceName);
				uint pdwNumberOfPhysicalMonitors = 0u;
				PHYSICAL_MONITOR[] array = null;
				if (MonitorInterop.GetNumberOfPhysicalMonitorsFromHMONITOR(display.Handle, out pdwNumberOfPhysicalMonitors) && pdwNumberOfPhysicalMonitors != 0)
				{
					array = new PHYSICAL_MONITOR[pdwNumberOfPhysicalMonitors];
					if (!MonitorInterop.GetPhysicalMonitorsFromHMONITOR(display.Handle, pdwNumberOfPhysicalMonitors, array))
					{
						array = null;
					}
				}
				if (array == null || array.Length == 0)
				{
					(string? FriendlyName, string? InstanceName) tuple = MatchWmiEntry(entries, displayDeviceInterfaceId, used, list.Count == 1);
					string item = tuple.FriendlyName;
					string item2 = tuple.InstanceName;
					(string, int)? tuple2 = MatchWmiBrightness(entries2, displayDeviceInterfaceId, item2, list.Count == 1);
					string displayName = MonitorBrightnessPolicy.ChooseDisplayName(null, item, display.DeviceName, i);
					bool hasValue = tuple2.HasValue;
					list2.Add(new MonitorSlot
					{
						Info = new MonitorBrightnessInfo(display.DeviceName + ":0", displayName, display.DeviceName, tuple2?.Item2 ?? 0, hasValue, hasValue ? MonitorBrightnessSource.Wmi : MonitorBrightnessSource.None),
						WmiInstanceName = (tuple2?.Item1 ?? item2)
					});
				}
				else
				{
					for (int j = 0; j < array.Length; j++)
					{
						PHYSICAL_MONITOR pHYSICAL_MONITOR = array[j];
						if (_disposed)
						{
							if (pHYSICAL_MONITOR.hPhysicalMonitor != IntPtr.Zero)
							{
								MonitorInterop.DestroyPhysicalMonitor(pHYSICAL_MONITOR.hPhysicalMonitor);
							}
						}
						else
						{
							(string? FriendlyName, string? InstanceName) tuple3 = MatchWmiEntry(entries, displayDeviceInterfaceId, used, list.Count == 1 && array.Length == 1);
							string item3 = tuple3.FriendlyName;
							string item4 = tuple3.InstanceName;
							string displayName2 = MonitorBrightnessPolicy.ChooseDisplayName(pHYSICAL_MONITOR.szPhysicalMonitorDescription, item3, display.DeviceName, list2.Count);
							bool flag = false;
							uint pdwMinimumBrightness = 0u;
							uint pdwCurrentBrightness = 0u;
							uint pdwMaximumBrightness = 100u;
							if (pHYSICAL_MONITOR.hPhysicalMonitor != IntPtr.Zero)
							{
								for (int attempt = 0; attempt < 4; attempt++)
								{
									if (_disposed)
									{
										break;
									}
									uint pdwMonitorCapabilities;
									uint pdwSupportedColorTemperatures;
									bool flag2 = MonitorInterop.GetMonitorCapabilities(pHYSICAL_MONITOR.hPhysicalMonitor, out pdwMonitorCapabilities, out pdwSupportedColorTemperatures) && (pdwMonitorCapabilities & 2) != 0;
									if (MonitorInterop.GetMonitorBrightness(pHYSICAL_MONITOR.hPhysicalMonitor, out pdwMinimumBrightness, out pdwCurrentBrightness, out pdwMaximumBrightness) && (flag2 || pdwMaximumBrightness > pdwMinimumBrightness))
									{
										flag = true;
										break;
									}
									if (attempt < 3)
									{
										Thread.Sleep(200);
									}
								}
								if (!flag)
								{
									MonitorInterop.DestroyPhysicalMonitor(pHYSICAL_MONITOR.hPhysicalMonitor);
									pHYSICAL_MONITOR.hPhysicalMonitor = IntPtr.Zero;
								}
							}
							if (flag)
							{
								int percent = MonitorBrightnessPolicy.ToPercent(pdwCurrentBrightness, pdwMinimumBrightness, pdwMaximumBrightness);
								list2.Add(new MonitorSlot
								{
									Info = new MonitorBrightnessInfo($"{display.DeviceName}:{j}", displayName2, display.DeviceName, percent, Supported: true, MonitorBrightnessSource.DdcCi),
									PhysicalHandle = pHYSICAL_MONITOR.hPhysicalMonitor,
									MinRaw = pdwMinimumBrightness,
									MaxRaw = pdwMaximumBrightness,
									WmiInstanceName = item4
								});
							}
							else
							{
								(string, int)? tuple4 = MatchWmiBrightness(entries2, displayDeviceInterfaceId, item4, list.Count == 1 && array.Length == 1);
								bool hasValue2 = tuple4.HasValue;
								list2.Add(new MonitorSlot
								{
									Info = new MonitorBrightnessInfo($"{display.DeviceName}:{j}", displayName2, display.DeviceName, tuple4?.Item2 ?? 0, hasValue2, hasValue2 ? MonitorBrightnessSource.Wmi : MonitorBrightnessSource.None),
									WmiInstanceName = (tuple4?.Item1 ?? item4)
								});
							}
						}
					}
				}
			}
			lock (_gate)
			{
				if (_disposed)
				{
					DestroySlotsLocked(list2);
					return Array.Empty<MonitorBrightnessInfo>();
				}
				DestroySlotsLocked(_slots);
				_slots.Clear();
				_slots.AddRange(list2);
				return _slots.Select((MonitorSlot s) => s.Info).ToList();
			}
		});
	}

	public void SetBrightness(string monitorId, int percent, bool isFinal)
	{
		int num = MonitorBrightnessPolicy.ClampPercent(percent);
		long tickCount = Environment.TickCount64;
		MonitorSlot target = null;
		bool flag = false;
		lock (_gate)
		{
			if (_disposed)
			{
				return;
			}
			target = _slots.FirstOrDefault((MonitorSlot s) => s.Info.Id == monitorId);
			if (target == null || !target.Info.Supported)
			{
				return;
			}
			target.Info = target.Info with
			{
				Percent = num
			};
			if (!MonitorBrightnessPolicy.ShouldSend(tickCount, target.LastSentMs, isFinal))
			{
				return;
			}
			target.LastSentMs = tickCount;
			target.PendingPercent = num;
			if (!target.Sending)
			{
				target.Sending = true;
				flag = true;
			}
		}
		if (flag && target != null)
		{
			Task.Run(delegate
			{
				DrainSlotWrites(target);
			});
		}
	}

	private void DrainSlotWrites(MonitorSlot slot)
	{
		while (true)
		{
			int pendingPercent;
			MonitorBrightnessSource source;
			nint physicalHandle;
			uint minRaw;
			uint maxRaw;
			string wmiInstanceName;
			lock (_gate)
			{
				if (_disposed || slot.PendingPercent < 0)
				{
					slot.Sending = false;
					break;
				}
				pendingPercent = slot.PendingPercent;
				slot.PendingPercent = -1;
				source = slot.Info.Source;
				physicalHandle = slot.PhysicalHandle;
				minRaw = slot.MinRaw;
				maxRaw = slot.MaxRaw;
				wmiInstanceName = slot.WmiInstanceName;
			}
			try
			{
				if (source == MonitorBrightnessSource.DdcCi && physicalHandle != IntPtr.Zero)
				{
					uint dwNewBrightness = MonitorBrightnessPolicy.FromPercent(pendingPercent, minRaw, maxRaw);
					for (int attempt = 0; attempt < 4; attempt++)
					{
						if (MonitorInterop.SetMonitorBrightness(physicalHandle, dwNewBrightness) || _disposed)
						{
							break;
						}
						if (attempt < 3)
						{
							Thread.Sleep(200);
						}
					}
				}
				else if (source == MonitorBrightnessSource.Wmi && !string.IsNullOrEmpty(wmiInstanceName))
				{
					SetWmiBrightness(wmiInstanceName, pendingPercent);
				}
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Setting monitor brightness");
			}
		}
	}

	public void Dispose()
	{
		List<MonitorSlot> snapshot;
		lock (_gate)
		{
			if (_disposed)
			{
				return;
			}
			_disposed = true;
			List<MonitorSlot> slots = _slots;
			int count = slots.Count;
			List<MonitorSlot> list = new List<MonitorSlot>(count);
			CollectionsMarshal.SetCount(list, count);
			Span<MonitorSlot> span = CollectionsMarshal.AsSpan(list);
			int num = 0;
			Span<MonitorSlot> span2 = CollectionsMarshal.AsSpan(slots);
			span2.CopyTo(span.Slice(num, span2.Length));
			num += span2.Length;
			snapshot = list;
			_slots.Clear();
		}
		Task.Run(delegate
		{
			DestroySlotsSafe(snapshot);
		});
	}

	private static void DestroySlotsLocked(List<MonitorSlot> slots)
	{
		foreach (MonitorSlot slot in slots)
		{
			if (slot.PhysicalHandle != IntPtr.Zero)
			{
				try
				{
					MonitorInterop.DestroyPhysicalMonitor(slot.PhysicalHandle);
				}
				catch (Exception)
				{
				}
				slot.PhysicalHandle = IntPtr.Zero;
			}
		}
	}

	private static void DestroySlotsSafe(List<MonitorSlot> slots)
	{
		foreach (MonitorSlot slot in slots)
		{
			if (slot.PhysicalHandle != IntPtr.Zero)
			{
				try
				{
					MonitorInterop.DestroyPhysicalMonitor(slot.PhysicalHandle);
				}
				catch (Exception)
				{
				}
				slot.PhysicalHandle = IntPtr.Zero;
			}
		}
	}

	private static string? GetDisplayDeviceInterfaceId(string gdiDeviceName)
	{
		try
		{
			string text = null;
			for (uint num = 0u; num < 4; num++)
			{
				DISPLAY_DEVICE lpDisplayDevice = new DISPLAY_DEVICE
				{
					cb = Marshal.SizeOf<DISPLAY_DEVICE>()
				};
				if (!MonitorInterop.EnumDisplayDevices(gdiDeviceName, num, ref lpDisplayDevice, 1u))
				{
					break;
				}
				if (!string.IsNullOrWhiteSpace(lpDisplayDevice.DeviceID))
				{
					if ((lpDisplayDevice.StateFlags & 1) != 0)
					{
						return lpDisplayDevice.DeviceID;
					}
					if (text == null)
					{
						text = lpDisplayDevice.DeviceID;
					}
				}
			}
			return text;
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static (string? FriendlyName, string? InstanceName) MatchWmiEntry(List<(string InstanceName, string FriendlyName)> entries, string? devInterface, HashSet<string> used, bool allowSingleFallback)
	{
		if (!string.IsNullOrWhiteSpace(devInterface))
		{
			foreach (var entry in entries)
			{
				if (MonitorBrightnessPolicy.MatchWmiInstance(devInterface, entry.InstanceName))
				{
					used.Add(entry.InstanceName);
					return (FriendlyName: entry.FriendlyName, InstanceName: entry.InstanceName);
				}
			}
		}
		if (allowSingleFallback && entries.Count == 1 && !used.Contains(entries[0].InstanceName))
		{
			used.Add(entries[0].InstanceName);
			return (FriendlyName: entries[0].FriendlyName, InstanceName: entries[0].InstanceName);
		}
		return (FriendlyName: null, InstanceName: null);
	}

	private static (string InstanceName, int Percent)? MatchWmiBrightness(List<(string InstanceName, int Percent)> entries, string? devInterface, string? wmiInstance, bool allowSingleFallback)
	{
		foreach (var entry in entries)
		{
			if ((!string.IsNullOrEmpty(wmiInstance) && MonitorBrightnessPolicy.MatchWmiInstance(wmiInstance, entry.InstanceName)) || (!string.IsNullOrEmpty(devInterface) && MonitorBrightnessPolicy.MatchWmiInstance(devInterface, entry.InstanceName)))
			{
				return entry;
			}
		}
		if (allowSingleFallback && entries.Count == 1)
		{
			return entries[0];
		}
		return null;
	}

	private static List<(string InstanceName, string FriendlyName)> QueryWmiMonitorIds()
	{
		List<(string, string)> list = new List<(string, string)>();
		try
		{
			foreach (object item2 in ExecWmiQuery("SELECT InstanceName, UserFriendlyName FROM WmiMonitorID"))
			{
				try
				{
					string text = GetWmiProp(item2, "InstanceName") as string;
					string item = "";
					if (GetWmiProp(item2, "UserFriendlyName") is Array array)
					{
						ushort[] array2 = new ushort[array.Length];
						for (int i = 0; i < array.Length; i++)
						{
							array2[i] = Convert.ToUInt16(array.GetValue(i));
						}
						item = MonitorBrightnessPolicy.DecodeWmiUserFriendlyName(array2);
					}
					if (!string.IsNullOrEmpty(text))
					{
						list.Add((text, item));
					}
				}
				finally
				{
					if (Marshal.IsComObject(item2))
					{
						Marshal.ReleaseComObject(item2);
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return list;
	}

	private static List<(string InstanceName, int Percent)> QueryWmiBrightness()
	{
		List<(string, int)> list = new List<(string, int)>();
		try
		{
			foreach (object item in ExecWmiQuery("SELECT InstanceName, CurrentBrightness FROM WmiMonitorBrightness"))
			{
				try
				{
					string text = GetWmiProp(item, "InstanceName") as string;
					object wmiProp = GetWmiProp(item, "CurrentBrightness");
					if (!string.IsNullOrEmpty(text) && wmiProp != null)
					{
						list.Add((text, MonitorBrightnessPolicy.ClampPercent(Convert.ToInt32(wmiProp))));
					}
				}
				finally
				{
					if (Marshal.IsComObject(item))
					{
						Marshal.ReleaseComObject(item);
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return list;
	}

	private static void SetWmiBrightness(string instanceName, int percent)
	{
		try
		{
			foreach (object item in ExecWmiQuery("SELECT InstanceName FROM WmiMonitorBrightnessMethods"))
			{
				try
				{
					string text = GetWmiProp(item, "InstanceName") as string;
					if (!string.IsNullOrEmpty(text) && MonitorBrightnessPolicy.MatchWmiInstance(instanceName, text))
					{
						item.GetType().InvokeMember("WmiSetBrightness", BindingFlags.InvokeMethod, null, item, new object[2]
						{
							1u,
							(byte)MonitorBrightnessPolicy.ClampPercent(percent)
						});
						break;
					}
				}
				finally
				{
					if (Marshal.IsComObject(item))
					{
						Marshal.ReleaseComObject(item);
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "WmiSetBrightness");
		}
	}

	private static IEnumerable<object> ExecWmiQuery(string wql)
	{
		Type typeFromProgID = Type.GetTypeFromProgID("WbemScripting.SWbemLocator");
		if ((object)typeFromProgID == null)
		{
			yield break;
		}
		object locator = null;
		object services = null;
		object resultSet = null;
		try
		{
			locator = Activator.CreateInstance(typeFromProgID);
			if (locator == null)
			{
				yield break;
			}
			services = typeFromProgID.InvokeMember("ConnectServer", BindingFlags.InvokeMethod, null, locator, new object[2] { ".", "root\\WMI" });
			if (services == null)
			{
				yield break;
			}
			resultSet = services.GetType().InvokeMember("ExecQuery", BindingFlags.InvokeMethod, null, services, new object[1] { wql });
			if (!(resultSet is IEnumerable enumerable))
			{
				yield break;
			}
			foreach (object item in enumerable)
			{
				if (item != null)
				{
					yield return item;
				}
			}
		}
		finally
		{
			if (resultSet != null && Marshal.IsComObject(resultSet))
			{
				Marshal.ReleaseComObject(resultSet);
			}
			if (services != null && Marshal.IsComObject(services))
			{
				Marshal.ReleaseComObject(services);
			}
			if (locator != null && Marshal.IsComObject(locator))
			{
				Marshal.ReleaseComObject(locator);
			}
		}
	}

	private static object? GetWmiProp(object wmiObj, string propName)
	{
		try
		{
			object obj = wmiObj.GetType().InvokeMember("Properties_", BindingFlags.GetProperty, null, wmiObj, null);
			if (obj == null)
			{
				return null;
			}
			try
			{
				object obj2 = obj.GetType().InvokeMember("Item", BindingFlags.InvokeMethod, null, obj, new object[1] { propName });
				if (obj2 == null)
				{
					return null;
				}
				try
				{
					return obj2.GetType().InvokeMember("Value", BindingFlags.GetProperty, null, obj2, null);
				}
				finally
				{
					if (Marshal.IsComObject(obj2))
					{
						Marshal.ReleaseComObject(obj2);
					}
				}
			}
			finally
			{
				if (Marshal.IsComObject(obj))
				{
					Marshal.ReleaseComObject(obj);
				}
			}
		}
		catch (Exception)
		{
			return null;
		}
	}
}
