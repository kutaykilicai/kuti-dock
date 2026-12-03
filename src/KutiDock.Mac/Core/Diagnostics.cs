using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KutiDock.Mac.Core;

internal static class Diagnostics
{
	[DllImport("user32.dll")]
	private static extern uint GetGuiResources(nint process, uint flags);

	public static string Resources()
	{
		using Process process = Process.GetCurrentProcess();
		return $"privata {process.PrivateMemorySize64 / 1048576} MB, gestita {GC.GetTotalMemory(forceFullCollection: false) / 1048576} MB, handle {process.HandleCount}, GDI {GetGuiResources(process.Handle, 0u)}, USER {GetGuiResources(process.Handle, 1u)}, thread {process.Threads.Count}, CPU {process.TotalProcessorTime.TotalSeconds:0.0} s";
	}
}
