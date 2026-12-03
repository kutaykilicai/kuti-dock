namespace KutiDock.Mac.Interop;

internal struct SYSTEM_POWER_STATUS
{
	public byte ACLineStatus;

	public byte BatteryFlag;

	public byte BatteryLifePercent;

	public byte SystemStatusFlag;

	public uint BatteryLifeTime;

	public uint BatteryFullLifeTime;
}
