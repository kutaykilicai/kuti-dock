using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal sealed record AppIdentity(string? Aumid, string? ExePath)
{
	public string? Key => Aumid ?? ExePath;

	public static readonly AppIdentity None = new AppIdentity(null, null);

	private const string ExplorerAumid = "Microsoft.Windows.Explorer";

	public bool Matches(AppIdentity other)
	{
		if (Aumid != null && other.Aumid != null)
		{
			return string.Equals(Aumid, other.Aumid, StringComparison.OrdinalIgnoreCase);
		}
		if (ExePath != null)
		{
			return string.Equals(ExePath, other.ExePath, StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static AppIdentity FromTarget(string target)
	{
		string text = Environment.ExpandEnvironmentVariables(target);
		if (text.StartsWith("shell:AppsFolder\\", StringComparison.OrdinalIgnoreCase))
		{
			string text2 = text;
			int length = "shell:AppsFolder\\".Length;
			return new AppIdentity(text2.Substring(length, text2.Length - length), NormalizePath(ShellItems.GetString(text, NativeMethods.PKEY_Link_TargetParsingPath)));
		}
		if (text.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
		{
			return new AppIdentity(ShellItems.GetString(text, NativeMethods.PKEY_AppUserModel_ID), NormalizePath(ShellItems.GetString(text, NativeMethods.PKEY_Link_TargetParsingPath)));
		}
		if (!text.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
		{
			return None;
		}
		return new AppIdentity(null, NormalizePath(text));
	}

	public static AppIdentity FromWindow(nint hwnd, string className)
	{
		NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
		string text = ProcessPath(processId);
		string text2 = WindowAumid(hwnd) ?? PackageAumid(processId);
		if (text2 == null && className == "ApplicationFrameWindow")
		{
			uint num = HostedCoreWindowProcess(hwnd, processId);
			if (num != 0)
			{
				text2 = PackageAumid(num);
				text = ProcessPath(num) ?? text;
			}
		}
		if (text2 == null && className == "CabinetWClass" && text != null && text.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase))
		{
			text2 = "Microsoft.Windows.Explorer";
		}
		return new AppIdentity(text2, text);
	}

	private static string? NormalizePath(string? path)
	{
		if (string.IsNullOrWhiteSpace(path))
		{
			return null;
		}
		path = Environment.ExpandEnvironmentVariables(path);
		if (!Path.IsPathFullyQualified(path))
		{
			return null;
		}
		try
		{
			return Path.GetFullPath(path);
		}
		catch (Exception)
		{
			return path;
		}
	}

	private static string? WindowAumid(nint hwnd)
	{
		IPropertyStore store = null;
		try
		{
			Guid riid = typeof(IPropertyStore).GUID;
			NativeMethods.SHGetPropertyStoreForWindow(hwnd, ref riid, out store);
			PROPERTYKEY key = NativeMethods.PKEY_AppUserModel_ID;
			if (store.GetValue(ref key, out var value) < 0)
			{
				return null;
			}
			try
			{
				return (value.vt == 31) ? Marshal.PtrToStringUni(value.p) : null;
			}
			finally
			{
				NativeMethods.PropVariantClear(ref value);
			}
		}
		catch (Exception)
		{
			return null;
		}
		finally
		{
			if (store != null)
			{
				Marshal.ReleaseComObject(store);
			}
		}
	}

	private static string? ProcessPath(uint pid)
	{
		nint num = NativeMethods.OpenProcess(4096u, inherit: false, pid);
		if (num == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			StringBuilder stringBuilder = new StringBuilder(1024);
			uint size = (uint)stringBuilder.Capacity;
			return NativeMethods.QueryFullProcessImageName(num, 0u, stringBuilder, ref size) ? NormalizePath(stringBuilder.ToString()) : null;
		}
		finally
		{
			NativeMethods.CloseHandle(num);
		}
	}

	private static string? PackageAumid(uint pid)
	{
		nint num = NativeMethods.OpenProcess(4096u, inherit: false, pid);
		if (num == IntPtr.Zero)
		{
			return null;
		}
		try
		{
			uint length = 0u;
			NativeMethods.GetApplicationUserModelId(num, ref length, null);
			if (length == 0)
			{
				return null;
			}
			StringBuilder stringBuilder = new StringBuilder((int)length);
			return (NativeMethods.GetApplicationUserModelId(num, ref length, stringBuilder) == 0) ? stringBuilder.ToString() : null;
		}
		finally
		{
			NativeMethods.CloseHandle(num);
		}
	}

	private static uint HostedCoreWindowProcess(nint frame, uint framePid)
	{
		uint found = 0u;
		NativeMethods.EnumChildWindows(frame, delegate(nint child, nint _)
		{
			if (NativeMethods.GetClassName(child) != "Windows.UI.Core.CoreWindow")
			{
				return true;
			}
			NativeMethods.GetWindowThreadProcessId(child, out var processId);
			if (processId == framePid)
			{
				return true;
			}
			found = processId;
			return false;
		}, IntPtr.Zero);
		return found;
	}

	[CompilerGenerated]
	private AppIdentity(AppIdentity original)
	{
		Aumid = original.Aumid;
		ExePath = original.ExePath;
	}
}
