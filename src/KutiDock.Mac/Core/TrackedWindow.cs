namespace KutiDock.Mac.Core;

internal sealed class TrackedWindow(nint handle, AppIdentity identity)
{
	public nint Handle { get; } = handle;

	public AppIdentity Identity { get; } = identity;

	public string Title { get; set; } = "";

	public long LastActivated { get; set; }
}
