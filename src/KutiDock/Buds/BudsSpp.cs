using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;
using KutiDock.Core.Buds;

namespace KutiDock.Buds;

internal sealed class BudsSpp : IDisposable
{
	[StructLayout(LayoutKind.Sequential, Size = 408)]
	private struct WSADATA
	{
	}

	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct SOCKADDR_BTH
	{
		public ushort addressFamily;

		public ulong btAddr;

		public Guid serviceClassId;

		public uint port;
	}

	private struct FD_SET
	{
		public uint fd_count;

		[MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
		public nint[] fd_array;
	}

	private struct TIMEVAL
	{
		public int tv_sec;

		public int tv_usec;
	}

	private const int AfBth = 32;

	private const int SockStream = 1;

	private const int BthProtoRfcomm = 3;

	private const int FionBio = -2147195266;

	private const int SolSocket = 65535;

	private const int SoError = 4103;

	private const int WsaEwouldBlock = 10035;

	private static readonly nint InvalidSocket = new IntPtr(-1);

	private static readonly Guid SppServiceClassId = new Guid("2e73a4ad-332d-41fc-90e2-16bef06523f2");

	private static readonly object WsaInitLock = new object();

	private static bool _wsaReady;

	private readonly object _lock = new object();

	private readonly object _sendLock = new object();

	private readonly AutoResetEvent _wake = new AutoResetEvent(initialState: false);

	private readonly BudsFrameReader _reader = new BudsFrameReader();

	private readonly Thread _thread;

	private ulong _targetAddress;

	private bool _audioConnected;

	private bool _disposed;

	private nint _sock = InvalidSocket;

	public BudsSppState State { get; private set; }

	public BudsStatus Status { get; private set; } = BudsStatus.Empty;

	public event Action<BudsSppState, BudsStatus> Changed;

	[DllImport("ws2_32.dll")]
	private static extern int WSAStartup(ushort wVersionRequested, out WSADATA lpWSAData);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern nint socket(int af, int type, int protocol);

	[DllImport("ws2_32.dll")]
	private static extern int closesocket(nint s);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int connect(nint s, ref SOCKADDR_BTH name, int namelen);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int ioctlsocket(nint s, int cmd, ref uint argp);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int getsockopt(nint s, int level, int optname, out int optval, ref int optlen);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int select(int nfds, ref FD_SET readfds, nint writefds, nint exceptfds, ref TIMEVAL timeout);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int select(int nfds, nint readfds, ref FD_SET writefds, ref FD_SET exceptfds, ref TIMEVAL timeout);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int recv(nint s, byte[] buf, int len, int flags);

	[DllImport("ws2_32.dll", SetLastError = true)]
	private static extern int send(nint s, byte[] buf, int len, int flags);

	[DllImport("ws2_32.dll")]
	private static extern int WSAGetLastError();

	private static bool EnsureWsa()
	{
		lock (WsaInitLock)
		{
			if (_wsaReady)
			{
				return true;
			}
			try
			{
				_wsaReady = WSAStartup(514, out var _) == 0;
			}
			catch (Exception)
			{
				_wsaReady = false;
			}
			return _wsaReady;
		}
	}

	public BudsSpp()
	{
		_thread = new Thread(RunLoop)
		{
			IsBackground = true,
			Name = "Kuti Dock buds spp"
		};
		_thread.Start();
	}

	public void SetTarget(ulong address, bool audioConnected)
	{
		bool flag = false;
		lock (_lock)
		{
			if (_disposed || (_targetAddress == address && _audioConnected == audioConnected))
			{
				return;
			}
			_targetAddress = address;
			_audioConnected = audioConnected;
			if (!audioConnected || address == 0L)
			{
				CloseActiveSocketLocked();
			}
			flag = true;
		}
		if (flag)
		{
			_wake.Set();
		}
	}

	public Task<bool> SendAsync(byte[] data)
	{
		return Task.Run(() => Send(data));
	}

	public bool Send(byte[] data)
	{
		if (data == null || data.Length == 0)
		{
			return false;
		}
		bool result;
		lock (_sendLock)
		{
			nint num;
			lock (_lock)
			{
				num = (_disposed ? InvalidSocket : _sock);
			}
			if (num == InvalidSocket)
			{
				result = false;
			}
			else
			{
				int num2 = 0;
				while (true)
				{
					if (num2 < data.Length)
					{
						byte[] array = ((num2 == 0) ? data : data[num2..]);
						int num3 = send(num, array, array.Length, 0);
						if (num3 <= 0)
						{
							result = false;
							break;
						}
						num2 += num3;
						continue;
					}
					result = true;
					break;
				}
			}
		}
		return result;
	}

	private void RunLoop()
	{
		int num = 0;
		ulong num2 = 0uL;
		while (true)
		{
			ulong targetAddress;
			bool flag;
			lock (_lock)
			{
				if (_disposed)
				{
					break;
				}
				targetAddress = _targetAddress;
				flag = targetAddress != 0L && _audioConnected;
				goto IL_0048;
			}
			IL_0048:
			if (!flag)
			{
				num = 0;
				num2 = 0uL;
				_reader.Reset();
				Emit(BudsSppState.Disconnected, BudsStatus.Empty);
				_wake.WaitOne();
				continue;
			}
			if (targetAddress != num2)
			{
				num = 0;
				_reader.Reset();
				Emit(BudsSppState.Connecting, BudsStatus.Empty);
			}
			if (!EnsureWsa())
			{
				Emit(BudsSppState.ControlUnavailable, BudsStatus.Empty);
				_wake.WaitOne(TimeSpan.FromSeconds(15.0));
				continue;
			}
			var (num3, wsaError) = ConnectWithTimeout(targetAddress, 5000);
			if (num3 == InvalidSocket)
			{
				if (StillMatches(targetAddress))
				{
					BudsSppState state = BudsLinkPolicy.Classify(wsaError, IsOfficialAppRunning());
					Emit(state, BudsStatus.Empty);
					TimeSpan timeout = BudsLinkPolicy.RetryDelay(state, num++);
					_wake.WaitOne(timeout);
				}
				continue;
			}
			lock (_lock)
			{
				if (_disposed || !_audioConnected || _targetAddress != targetAddress)
				{
					try
					{
						closesocket(num3);
					}
					catch (Exception)
					{
					}
					continue;
				}
				_sock = num3;
			}
			num2 = targetAddress;
			num = 0;
			_reader.Reset();
			DateTime utcNow = DateTime.UtcNow;
			bool receivedAnyFrame = false;
			Emit(BudsSppState.Connected, Status);
			int num4 = ReadLoop(num3, targetAddress, ref receivedAnyFrame);
			lock (_lock)
			{
				if (_sock == num3)
				{
					_sock = InvalidSocket;
				}
			}
			try
			{
				closesocket(num3);
			}
			catch (Exception)
			{
			}
			if (StillMatches(targetAddress))
			{
				BudsSppState state2 = BudsLinkPolicy.Classify((receivedAnyFrame || !((DateTime.UtcNow - utcNow).TotalMilliseconds < 2000.0) || num4 != 0) ? num4 : 0, IsOfficialAppRunning());
				Emit(state2, BudsStatus.Empty);
				_wake.WaitOne(BudsLinkPolicy.RetryDelay(state2, num++));
			}
		}
		lock (_lock)
		{
			CloseActiveSocketLocked();
		}
	}

	private (nint Socket, int WsaError) ConnectWithTimeout(ulong addr, int timeoutMs)
	{
		nint num = InvalidSocket;
		try
		{
			num = socket(32, 1, 3);
			if (num == InvalidSocket)
			{
				return (Socket: InvalidSocket, WsaError: Marshal.GetLastPInvokeError());
			}
			uint argp = 1u;
			if (ioctlsocket(num, -2147195266, ref argp) != 0)
			{
				int lastPInvokeError = Marshal.GetLastPInvokeError();
				closesocket(num);
				return (Socket: InvalidSocket, WsaError: lastPInvokeError);
			}
			SOCKADDR_BTH name = new SOCKADDR_BTH
			{
				addressFamily = 32,
				btAddr = addr,
				serviceClassId = SppServiceClassId,
				port = 0u
			};
			if (connect(num, ref name, Marshal.SizeOf<SOCKADDR_BTH>()) != 0)
			{
				int lastPInvokeError2 = Marshal.GetLastPInvokeError();
				if (lastPInvokeError2 != 10035)
				{
					closesocket(num);
					return (Socket: InvalidSocket, WsaError: lastPInvokeError2);
				}
				DateTime dateTime = DateTime.UtcNow.AddMilliseconds(timeoutMs);
				while (true)
				{
					if (!StillMatches(addr))
					{
						closesocket(num);
						return (Socket: InvalidSocket, WsaError: 0);
					}
					int num2 = (int)(dateTime - DateTime.UtcNow).TotalMilliseconds;
					if (num2 <= 0)
					{
						closesocket(num);
						return (Socket: InvalidSocket, WsaError: 10060);
					}
					FD_SET writefds = MakeSet(num);
					FD_SET exceptfds = MakeSet(num);
					TIMEVAL timeout = new TIMEVAL
					{
						tv_sec = 0,
						tv_usec = Math.Min(num2, 200) * 1000
					};
					int num3 = select(0, IntPtr.Zero, ref writefds, ref exceptfds, ref timeout);
					if (num3 < 0)
					{
						int lastPInvokeError3 = Marshal.GetLastPInvokeError();
						closesocket(num);
						return (Socket: InvalidSocket, WsaError: lastPInvokeError3);
					}
					if (num3 != 0)
					{
						int optval = 0;
						int optlen = 4;
						getsockopt(num, 65535, 4103, out optval, ref optlen);
						if (exceptfds.fd_count != 0 || optval != 0)
						{
							closesocket(num);
							return (Socket: InvalidSocket, WsaError: (optval != 0) ? optval : 10061);
						}
						if (writefds.fd_count != 0)
						{
							break;
						}
					}
				}
			}
			uint argp2 = 0u;
			ioctlsocket(num, -2147195266, ref argp2);
			return (Socket: num, WsaError: 0);
		}
		catch (Exception ex)
		{
			Log("ConnectWithTimeout: " + ex.GetType().Name);
			if (num != InvalidSocket)
			{
				try
				{
					closesocket(num);
				}
				catch (Exception)
				{
				}
			}
			return (Socket: InvalidSocket, WsaError: 10061);
		}
	}

	private int ReadLoop(nint sock, ulong addr, ref bool receivedAnyFrame)
	{
		byte[] array = new byte[2048];
		while (StillMatches(addr))
		{
			FD_SET readfds = MakeSet(sock);
			TIMEVAL timeout = new TIMEVAL
			{
				tv_sec = 0,
				tv_usec = 400000
			};
			int num = select(0, ref readfds, IntPtr.Zero, IntPtr.Zero, ref timeout);
			if (num < 0)
			{
				return Marshal.GetLastPInvokeError();
			}
			if (num == 0)
			{
				continue;
			}
			int num2 = recv(sock, array, array.Length, 0);
			if (num2 == 0)
			{
				return 0;
			}
			if (num2 < 0)
			{
				int lastPInvokeError = Marshal.GetLastPInvokeError();
				if (lastPInvokeError != 10035)
				{
					return lastPInvokeError;
				}
				continue;
			}
			IReadOnlyList<BudsFrame> readOnlyList = _reader.Push(array.AsSpan(0, num2));
			if (readOnlyList.Count == 0)
			{
				continue;
			}
			BudsStatus budsStatus = Status;
			foreach (BudsFrame item in readOnlyList)
			{
				receivedAnyFrame = true;
				budsStatus = BudsStatusParser.Apply(budsStatus, item);
			}
			if (budsStatus != Status)
			{
				Emit(BudsSppState.Connected, budsStatus);
			}
		}
		return 0;
	}

	private static FD_SET MakeSet(nint s)
	{
		nint[] array = new nint[64];
		array[0] = s;
		return new FD_SET
		{
			fd_count = 1u,
			fd_array = array
		};
	}

	private bool StillMatches(ulong addr)
	{
		lock (_lock)
		{
			return !_disposed && _audioConnected && _targetAddress == addr;
		}
	}

	private void Emit(BudsSppState state, BudsStatus status)
	{
		if (State != state || !(Status == status))
		{
			State = state;
			Status = status;
			this.Changed?.Invoke(state, status);
		}
	}

	private void CloseActiveSocketLocked()
	{
		if (_sock == InvalidSocket)
		{
			return;
		}
		nint sock = _sock;
		_sock = InvalidSocket;
		try
		{
			closesocket(sock);
		}
		catch (Exception)
		{
		}
	}

	private static bool IsOfficialAppRunning()
	{
		try
		{
			Process[] processes = Process.GetProcesses();
			foreach (Process process in processes)
			{
				using (process)
				{
					if (BudsLinkPolicy.IsOfficialAppProcessName(process.ProcessName))
					{
						return true;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	private static void Log(string msg)
	{
		try
		{
			RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} BudsSpp {msg}\n", 1048576L);
		}
		catch (Exception)
		{
		}
	}

	public void Dispose()
	{
		lock (_lock)
		{
			if (_disposed)
			{
				return;
			}
			_disposed = true;
			CloseActiveSocketLocked();
		}
		_wake.Set();
	}
}
