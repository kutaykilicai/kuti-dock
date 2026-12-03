using System;

namespace KutiDock.Core;

public sealed record IndexedDocument(string Path, string Name, string? Kind, int Rank, DateTime DateModifiedUtc);
