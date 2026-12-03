using System.Collections.Generic;

namespace KutiDock.Core;

public sealed record WindowGroup(string AppKey, string AppName, IReadOnlyList<OpenWindow> Windows);
