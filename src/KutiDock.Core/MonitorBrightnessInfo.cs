namespace KutiDock.Core;

public sealed record MonitorBrightnessInfo(string Id, string DisplayName, string GdiDevice, int Percent, bool Supported, MonitorBrightnessSource Source);
