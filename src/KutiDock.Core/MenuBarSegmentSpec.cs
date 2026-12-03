namespace KutiDock.Core;

public sealed record MenuBarSegmentSpec(MenuBarSegmentKind Kind, string Label, string AutomationName, bool IsPillGrouped = false);
