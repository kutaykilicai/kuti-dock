using System;

namespace KutiDock.Core;

public sealed record AlertInput(DateTimeOffset Now, ManualLimit? GrokBot, ManualLimit? Cursor, int? BatteryPercent, bool Charging);
