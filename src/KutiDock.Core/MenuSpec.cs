using System.Collections.Generic;

namespace KutiDock.Core;

public sealed record MenuSpec(string Title, IReadOnlyList<MenuEntry> Items);
