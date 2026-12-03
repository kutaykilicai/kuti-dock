namespace KutiDock.Core;

public sealed record FolderEntry(string Name, string FullPath, long Bytes, bool IsFolder, int Files);
