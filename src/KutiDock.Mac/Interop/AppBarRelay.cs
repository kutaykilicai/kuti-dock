using System;
using System.Runtime.InteropServices;
using KutiDock.Mac.Core;
using ManagedShell.Interop;

namespace KutiDock.Mac.Interop;

internal static class AppBarRelay
{
	private const int WM_COPYDATA = 74;

	public static nint Handle(ManagedShell.Interop.NativeMethods.APPBARMSGDATAV3 amd, ref bool handled)
	{
		ManagedShell.Interop.NativeMethods.ABMsg dwMessage = (ManagedShell.Interop.NativeMethods.ABMsg)amd.dwMessage;
		if (((uint)(dwMessage - 2) > 1u && dwMessage != ManagedShell.Interop.NativeMethods.ABMsg.ABM_GETTASKBARPOS) || 1 == 0)
		{
			return IntPtr.Zero;
		}
		nint num = TaskbarState.FindExplorerTray();
		if (num == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		NativeMethods.GetWindowThreadProcessId(num, out var processId);
		int dwSize = Marshal.SizeOf<ManagedShell.Interop.NativeMethods.APPBARDATAV2>();
		nint num2 = ManagedShell.Interop.NativeMethods.SHLockShared((nint)amd.hSharedMemory, (uint)amd.dwSourceProcessId);
		if (num2 == IntPtr.Zero)
		{
			return IntPtr.Zero;
		}
		nint num3 = ManagedShell.Interop.NativeMethods.SHAllocShared(IntPtr.Zero, (uint)dwSize, processId);
		nint num4 = IntPtr.Zero;
		nint num5 = IntPtr.Zero;
		try
		{
			nint num6 = ManagedShell.Interop.NativeMethods.SHLockShared(num3, processId);
			if (num6 == IntPtr.Zero)
			{
				return IntPtr.Zero;
			}
			Marshal.StructureToPtr(Marshal.PtrToStructure<ManagedShell.Interop.NativeMethods.APPBARDATAV2>(num2), num6, fDeleteOld: false);
			ManagedShell.Interop.NativeMethods.SHUnlockShared(num6);
			amd.hSharedMemory = num3;
			amd.dwSourceProcessId = (int)processId;
			num4 = Marshal.AllocHGlobal(Marshal.SizeOf<ManagedShell.Interop.NativeMethods.APPBARMSGDATAV3>());
			Marshal.StructureToPtr(amd, num4, fDeleteOld: false);
			ManagedShell.Interop.NativeMethods.COPYDATASTRUCT structure = new ManagedShell.Interop.NativeMethods.COPYDATASTRUCT
			{
				dwData = IntPtr.Zero,
				cbData = Marshal.SizeOf<ManagedShell.Interop.NativeMethods.APPBARMSGDATAV3>(),
				lpData = num4
			};
			num5 = Marshal.AllocHGlobal(Marshal.SizeOf<ManagedShell.Interop.NativeMethods.COPYDATASTRUCT>());
			Marshal.StructureToPtr(structure, num5, fDeleteOld: false);
			nint result = NativeMethods.SendMessage(num, 74, (nint)amd.abd.hWnd, num5);
			handled = true;
			nint num7 = ManagedShell.Interop.NativeMethods.SHLockShared(num3, processId);
			if (num7 != IntPtr.Zero)
			{
				Marshal.StructureToPtr(Marshal.PtrToStructure<ManagedShell.Interop.NativeMethods.APPBARDATAV2>(num7), num2, fDeleteOld: false);
				ManagedShell.Interop.NativeMethods.SHUnlockShared(num7);
			}
			return result;
		}
		finally
		{
			ManagedShell.Interop.NativeMethods.SHUnlockShared(num2);
			ManagedShell.Interop.NativeMethods.SHFreeShared(num3, processId);
			if (num4 != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(num4);
			}
			if (num5 != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(num5);
			}
		}
	}
}
