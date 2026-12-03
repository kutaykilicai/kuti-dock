using System.Runtime.InteropServices;

namespace KutiDock.Mac.Interop;

internal static class MonitorInterop
{
	public const uint EDD_GET_DEVICE_INTERFACE_NAME = 1u;

	public const uint MC_CAPS_BRIGHTNESS = 2u;

	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "EnumDisplayDevicesW")]
	public static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(nint hMonitor, out uint pdwNumberOfPhysicalMonitors);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool GetPhysicalMonitorsFromHMONITOR(nint hMonitor, uint dwPhysicalMonitorArraySize, [Out] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool DestroyPhysicalMonitors(uint dwPhysicalMonitorArraySize, [In] PHYSICAL_MONITOR[] pPhysicalMonitorArray);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool DestroyPhysicalMonitor(nint hMonitor);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool GetMonitorCapabilities(nint hMonitor, out uint pdwMonitorCapabilities, out uint pdwSupportedColorTemperatures);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool GetMonitorBrightness(nint hMonitor, out uint pdwMinimumBrightness, out uint pdwCurrentBrightness, out uint pdwMaximumBrightness);

	[DllImport("dxva2.dll", SetLastError = true)]
	public static extern bool SetMonitorBrightness(nint hMonitor, uint dwNewBrightness);
}
