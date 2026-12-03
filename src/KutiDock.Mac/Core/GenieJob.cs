using System;
using System.Windows.Threading;
using KutiDock.Mac.Interop;
using Vortice.Direct3D11;

namespace KutiDock.Mac.Core;

internal sealed class GenieJob
{
	public required GenieCapture Capture;

	public required RECT Target;

	public required DockEdge Edge;

	public required bool Expand;

	public required int DurationMs;

	public required int LingerMs;

	public required nint Window;

	public required RECT Area;

	public required Dispatcher Dispatcher;

	public Action? Started;

	public Action? Finished;

	public Action? Ended;

	public ID3D11ShaderResourceView? View;

	public void Post(Action? action)
	{
		if (action != null)
		{
			Dispatcher.BeginInvoke(action);
		}
	}
}
