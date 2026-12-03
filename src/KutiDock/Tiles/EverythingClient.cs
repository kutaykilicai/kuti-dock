using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Interop;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class EverythingClient : IDisposable
{
	private struct COPYDATASTRUCT
	{
		public nint dwData;

		public int cbData;

		public nint lpData;
	}

	private const int WM_COPYDATA = 74;

	private readonly HwndSource _sink;

	private uint _id = 1000u;

	private readonly Dictionary<uint, TaskCompletionSource<byte[]>> _waiting = new Dictionary<uint, TaskCompletionSource<byte[]>>();

	public static bool Running => FindWindow("EVERYTHING_TASKBAR_NOTIFICATION", null) != IntPtr.Zero;

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern nint FindWindow(string cls, string name);

	[DllImport("user32.dll")]
	private static extern nint SendMessage(nint h, int msg, nint w, ref COPYDATASTRUCT l);

	public EverythingClient()
	{
		_sink = new HwndSource(new HwndSourceParameters("KutiDockEverything")
		{
			ParentWindow = new IntPtr(-3),
			WindowStyle = 0
		});
		_sink.AddHook(Hook);
	}

	public async Task<List<SearchHit>> Search(string text, int max = 20, uint flags = 0u)
	{
		byte[] array = await Send(2, (uint id) => EverythingIpc.BuildQuery((uint)((IntPtr)_sink.Handle).ToInt64(), id, text, max, flags), latestOnly: true);
		return (array == null) ? null : EverythingIpc.ParseList(array);
	}

	public static EverythingIniSettings ReadIniSettings()
	{
		try
		{
			string path = EverythingIni.DefaultIniPath();
			if (!File.Exists(path))
			{
				string exePath = EverythingLauncher.ExePath;
				if (exePath != null)
				{
					string text = Path.Combine(Path.GetDirectoryName(exePath) ?? "", "Everything.ini");
					if (File.Exists(text))
					{
						path = text;
					}
				}
			}
			if (File.Exists(path))
			{
				return EverythingIni.Parse(File.ReadAllText(path));
			}
		}
		catch (Exception)
		{
		}
		return EverythingIniSettings.Default;
	}

	public async Task<List<SearchHit>> SearchExactAsync(string text, EverythingIniSettings ini, int max = 50)
	{
		if ((object)ini == null)
		{
			ini = EverythingIniSettings.Default;
		}
		byte[] array = await Send(18, (uint id) => EverythingIpc.BuildQuery2((uint)((IntPtr)_sink.Handle).ToInt64(), id, text, max, 3u, ini.SortIpcCode, ini.SearchFlags), latestOnly: true);
		if (array != null)
		{
			return (from x in EverythingIpc.ParseList2(array)
				select new SearchHit(x.Name, x.Folder, x.IsFolder)).ToList();
		}
		return await Search(text, max, ini.SearchFlags);
	}

	public async Task<List<(string Name, string Folder, long Size, bool IsFolder)>> Sized(string text, int max)
	{
		byte[] array = await Send(18, (uint id) => EverythingIpc.BuildQuery2((uint)((IntPtr)_sink.Handle).ToInt64(), id, text, max, 19u, 6u), latestOnly: false);
		return (array == null) ? null : EverythingIpc.ParseList2(array);
	}

	private Task<byte[]> Send(int type, Func<uint, byte[]> build, bool latestOnly)
	{
		nint num = FindWindow("EVERYTHING_TASKBAR_NOTIFICATION", null);
		if (num == IntPtr.Zero)
		{
			return Task.FromResult<byte[]>(null);
		}
		uint num2 = ++_id;
		if (latestOnly)
		{
			foreach (TaskCompletionSource<byte[]> value in _waiting.Values)
			{
				value.TrySetResult(null);
			}
			_waiting.Clear();
		}
		TaskCompletionSource<byte[]> tcs = new TaskCompletionSource<byte[]>();
		_waiting[num2] = tcs;
		byte[] array = build(num2);
		nint num3 = Marshal.AllocHGlobal(array.Length);
		try
		{
			Marshal.Copy(array, 0, num3, array.Length);
			COPYDATASTRUCT l = new COPYDATASTRUCT
			{
				dwData = new IntPtr(type),
				cbData = array.Length,
				lpData = num3
			};
			if (SendMessage(num, 74, _sink.Handle, ref l) == IntPtr.Zero)
			{
				_waiting.Remove(num2);
				return Task.FromResult<byte[]>(null);
			}
		}
		finally
		{
			Marshal.FreeHGlobal(num3);
		}
		Task.Delay(10000).ContinueWith((Task _) => tcs.TrySetResult(null));
		return tcs.Task;
	}

	private nint Hook(nint hwnd, int msg, nint w, nint l, ref bool handled)
	{
		if (msg != 74)
		{
			return IntPtr.Zero;
		}
		COPYDATASTRUCT cOPYDATASTRUCT = Marshal.PtrToStructure<COPYDATASTRUCT>(l);
		uint key = (uint)((IntPtr)cOPYDATASTRUCT.dwData).ToInt64();
		handled = true;
		if (_waiting.Remove(key, out var value))
		{
			byte[] array = new byte[cOPYDATASTRUCT.cbData];
			Marshal.Copy(cOPYDATASTRUCT.lpData, array, 0, cOPYDATASTRUCT.cbData);
			value.TrySetResult(array);
		}
		return new IntPtr(1);
	}

	public void Dispose()
	{
		foreach (TaskCompletionSource<byte[]> value in _waiting.Values)
		{
			value.TrySetResult(null);
		}
		_sink.Dispose();
	}
}
