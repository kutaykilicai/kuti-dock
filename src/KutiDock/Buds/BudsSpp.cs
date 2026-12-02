using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;
using KutiDock.Core.Buds;

namespace KutiDock.Buds
{
    /// <summary>
    /// Galaxy Buds SPP (RFCOMM) denetim kanalı: yalnızca Win32 Winsock P/Invoke (WinRT yok).
    /// Arka plan iş parçacığında okur, Core'daki BudsFrameReader'ı besler ve durum olayları yayımlar.
    /// Resmi uygulama kanalı tutuyorsa (OfficialAppConnected) 30 sn'de bir kibarca yeniden dener.
    /// </summary>
    internal sealed class BudsSpp : IDisposable
    {
        const int AfBth = 32;
        const int SockStream = 1;
        const int BthProtoRfcomm = 3;
        const int FionBio = unchecked((int)0x8004667E);
        const int SolSocket = 0xFFFF;
        const int SoError = 0x1007;
        const int WsaEwouldBlock = 10035;
        static readonly IntPtr InvalidSocket = new(-1);
        static readonly Guid SppServiceClassId = new("2e73a4ad-332d-41fc-90e2-16bef06523f2");

        [StructLayout(LayoutKind.Sequential, Size = 408)]
        struct WSADATA { }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct SOCKADDR_BTH
        {
            public ushort addressFamily;
            public ulong btAddr;
            public Guid serviceClassId;
            public uint port;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct FD_SET
        {
            public uint fd_count;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public IntPtr[] fd_array;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct TIMEVAL
        {
            public int tv_sec;
            public int tv_usec;
        }

        [DllImport("ws2_32.dll")]
        static extern int WSAStartup(ushort wVersionRequested, out WSADATA lpWSAData);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern IntPtr socket(int af, int type, int protocol);

        [DllImport("ws2_32.dll")]
        static extern int closesocket(IntPtr s);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int connect(IntPtr s, ref SOCKADDR_BTH name, int namelen);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int ioctlsocket(IntPtr s, int cmd, ref uint argp);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int getsockopt(IntPtr s, int level, int optname, out int optval, ref int optlen);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int select(int nfds, ref FD_SET readfds, IntPtr writefds, IntPtr exceptfds, ref TIMEVAL timeout);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int select(int nfds, IntPtr readfds, ref FD_SET writefds, ref FD_SET exceptfds, ref TIMEVAL timeout);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int recv(IntPtr s, byte[] buf, int len, int flags);

        [DllImport("ws2_32.dll", SetLastError = true)]
        static extern int send(IntPtr s, byte[] buf, int len, int flags);

        [DllImport("ws2_32.dll")]
        static extern int WSAGetLastError();

        static readonly object WsaInitLock = new();
        static bool _wsaReady;

        static bool EnsureWsa()
        {
            lock (WsaInitLock)
            {
                if (_wsaReady) return true;
                try
                {
                    _wsaReady = WSAStartup(0x0202, out _) == 0;
                }
                catch (Exception) { _wsaReady = false; }
                return _wsaReady;
            }
        }

        readonly object _lock = new();
        readonly object _sendLock = new();
        readonly AutoResetEvent _wake = new(false);
        readonly BudsFrameReader _reader = new();
        readonly Thread _thread;

        ulong _targetAddress;
        bool _audioConnected;
        bool _disposed;
        IntPtr _sock = InvalidSocket;

        public BudsSppState State { get; private set; } = BudsSppState.Disconnected;
        public BudsStatus Status { get; private set; } = BudsStatus.Empty;

        public event Action<BudsSppState, BudsStatus> Changed;

        public BudsSpp()
        {
            _thread = new Thread(RunLoop) { IsBackground = true, Name = "Kuti Dock buds spp" };
            _thread.Start();
        }

        public void SetTarget(ulong address, bool audioConnected)
        {
            bool wake = false;
            lock (_lock)
            {
                if (_disposed) return;
                if (_targetAddress == address && _audioConnected == audioConnected) return;
                _targetAddress = address;
                _audioConnected = audioConnected;
                if (!audioConnected || address == 0)
                    CloseActiveSocketLocked();
                wake = true;
            }
            if (wake) _wake.Set();
        }

        public Task<bool> SendAsync(byte[] data) => Task.Run(() => Send(data));

        public bool Send(byte[] data)
        {
            if (data == null || data.Length == 0) return false;
            lock (_sendLock)
            {
                IntPtr s;
                lock (_lock) s = _disposed ? InvalidSocket : _sock;
                if (s == InvalidSocket) return false;
                int offset = 0;
                while (offset < data.Length)
                {
                    var chunk = offset == 0 ? data : data[offset..];
                    int sent = send(s, chunk, chunk.Length, 0);
                    if (sent <= 0) return false;
                    offset += sent;
                }
                return true;
            }
        }

        void RunLoop()
        {
            int consecutiveFailures = 0;
            ulong connectedAddr = 0;

            while (true)
            {
                ulong addr;
                bool wantConnect;
                lock (_lock)
                {
                    if (_disposed) break;
                    addr = _targetAddress;
                    wantConnect = addr != 0 && _audioConnected;
                }

                if (!wantConnect)
                {
                    consecutiveFailures = 0;
                    connectedAddr = 0;
                    _reader.Reset();
                    Emit(BudsSppState.Disconnected, BudsStatus.Empty);
                    _wake.WaitOne();
                    continue;
                }

                if (addr != connectedAddr)
                {
                    consecutiveFailures = 0;
                    _reader.Reset();
                    Emit(BudsSppState.Connecting, BudsStatus.Empty);
                }

                if (!EnsureWsa())
                {
                    Emit(BudsSppState.ControlUnavailable, BudsStatus.Empty);
                    _wake.WaitOne(TimeSpan.FromSeconds(15));
                    continue;
                }

                var (sock, connectErr) = ConnectWithTimeout(addr, timeoutMs: 5000);
                if (sock == InvalidSocket)
                {
                    if (!StillMatches(addr)) continue;
                    var failState = BudsLinkPolicy.Classify(connectErr, IsOfficialAppRunning());
                    Emit(failState, BudsStatus.Empty);
                    var wait = BudsLinkPolicy.RetryDelay(failState, consecutiveFailures++);
                    _wake.WaitOne(wait);
                    continue;
                }

                lock (_lock)
                {
                    if (_disposed || !_audioConnected || _targetAddress != addr)
                    {
                        try { closesocket(sock); } catch (Exception) { }
                        continue;
                    }
                    _sock = sock;
                }

                connectedAddr = addr;
                consecutiveFailures = 0;
                _reader.Reset();
                var connectedAt = DateTime.UtcNow;
                bool receivedAnyFrame = false;
                Emit(BudsSppState.Connected, Status);

                int closeErr = ReadLoop(sock, addr, ref receivedAnyFrame);

                lock (_lock)
                {
                    if (_sock == sock) _sock = InvalidSocket;
                }
                try { closesocket(sock); } catch (Exception) { }

                if (!StillMatches(addr)) continue;

                // Bağlandıktan hemen sonra karşı taraf kapattıysa (ve hiç çerçeve gelmediyse) resmi uygulama tutuyor olabilir.
                int errForPolicy = !receivedAnyFrame && (DateTime.UtcNow - connectedAt).TotalMilliseconds < 2000 && closeErr == 0
                    ? BudsLinkPolicy.ImmediateRemoteClose
                    : closeErr;
                var nextState = BudsLinkPolicy.Classify(errForPolicy, IsOfficialAppRunning());
                Emit(nextState, BudsStatus.Empty);
                _wake.WaitOne(BudsLinkPolicy.RetryDelay(nextState, consecutiveFailures++));
            }

            lock (_lock) CloseActiveSocketLocked();
        }

        (IntPtr Socket, int WsaError) ConnectWithTimeout(ulong addr, int timeoutMs)
        {
            IntPtr s = InvalidSocket;
            try
            {
                s = socket(AfBth, SockStream, BthProtoRfcomm);
                if (s == InvalidSocket) return (InvalidSocket, Marshal.GetLastPInvokeError());

                uint nonBlock = 1;
                if (ioctlsocket(s, FionBio, ref nonBlock) != 0)
                {
                    int err = Marshal.GetLastPInvokeError();
                    closesocket(s);
                    return (InvalidSocket, err);
                }

                var sa = new SOCKADDR_BTH
                {
                    addressFamily = AfBth,
                    btAddr = addr,
                    serviceClassId = SppServiceClassId,
                    port = 0,
                };

                int rc = connect(s, ref sa, Marshal.SizeOf<SOCKADDR_BTH>());
                if (rc != 0)
                {
                    int err = Marshal.GetLastPInvokeError();
                    if (err != WsaEwouldBlock)
                    {
                        closesocket(s);
                        return (InvalidSocket, err);
                    }

                    var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                    while (true)
                    {
                        if (!StillMatches(addr))
                        {
                            closesocket(s);
                            return (InvalidSocket, 0);
                        }

                        var remainMs = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
                        if (remainMs <= 0)
                        {
                            closesocket(s);
                            return (InvalidSocket, BudsLinkPolicy.WsaEtimedOut);
                        }

                        var writeSet = MakeSet(s);
                        var exceptSet = MakeSet(s);
                        var tv = new TIMEVAL { tv_sec = 0, tv_usec = Math.Min(remainMs, 200) * 1000 };
                        int sel = select(0, IntPtr.Zero, ref writeSet, ref exceptSet, ref tv);
                        if (sel < 0)
                        {
                            int selErr = Marshal.GetLastPInvokeError();
                            closesocket(s);
                            return (InvalidSocket, selErr);
                        }
                        if (sel == 0) continue;

                        int soErr = 0;
                        int len = sizeof(int);
                        getsockopt(s, SolSocket, SoError, out soErr, ref len);
                        if (exceptSet.fd_count > 0 || soErr != 0)
                        {
                            closesocket(s);
                            return (InvalidSocket, soErr != 0 ? soErr : BudsLinkPolicy.WsaEconnRefused);
                        }
                        if (writeSet.fd_count > 0) break;
                    }
                }

                uint block = 0;
                ioctlsocket(s, FionBio, ref block);
                return (s, 0);
            }
            catch (Exception ex)
            {
                Log("ConnectWithTimeout: " + ex.GetType().Name);
                if (s != InvalidSocket) { try { closesocket(s); } catch (Exception) { } }
                return (InvalidSocket, BudsLinkPolicy.WsaEconnRefused);
            }
        }

        int ReadLoop(IntPtr sock, ulong addr, ref bool receivedAnyFrame)
        {
            var buf = new byte[2048];
            while (StillMatches(addr))
            {
                var readSet = MakeSet(sock);
                var tv = new TIMEVAL { tv_sec = 0, tv_usec = 400_000 };
                int sel = select(0, ref readSet, IntPtr.Zero, IntPtr.Zero, ref tv);
                if (sel < 0) return Marshal.GetLastPInvokeError();
                if (sel == 0) continue;

                int n = recv(sock, buf, buf.Length, 0);
                if (n == 0) return BudsLinkPolicy.ImmediateRemoteClose;
                if (n < 0)
                {
                    int err = Marshal.GetLastPInvokeError();
                    if (err == WsaEwouldBlock) continue;
                    return err;
                }

                var frames = _reader.Push(buf.AsSpan(0, n));
                if (frames.Count == 0) continue;

                var st = Status;
                foreach (var frame in frames)
                {
                    receivedAnyFrame = true;
                    st = BudsStatusParser.Apply(st, frame);
                }
                if (st != Status)
                    Emit(BudsSppState.Connected, st);
            }
            return 0;
        }

        static FD_SET MakeSet(IntPtr s)
        {
            var arr = new IntPtr[64];
            arr[0] = s;
            return new FD_SET { fd_count = 1, fd_array = arr };
        }

        bool StillMatches(ulong addr)
        {
            lock (_lock) return !_disposed && _audioConnected && _targetAddress == addr;
        }

        void Emit(BudsSppState state, BudsStatus status)
        {
            if (State == state && Status == status) return;
            State = state;
            Status = status;
            Changed?.Invoke(state, status);
        }

        void CloseActiveSocketLocked()
        {
            if (_sock == InvalidSocket) return;
            var s = _sock;
            _sock = InvalidSocket;
            try { closesocket(s); } catch (Exception) { }
        }

        static bool IsOfficialAppRunning()
        {
            try
            {
                foreach (var p in Process.GetProcesses())
                {
                    using (p)
                    {
                        if (BudsLinkPolicy.IsOfficialAppProcessName(p.ProcessName))
                            return true;
                    }
                }
            }
            catch (Exception) { }
            return false;
        }

        static void Log(string msg)
        {
            try { RotatingLog.Append(Path.Combine(Services.DataDir, "hata.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} BudsSpp {msg}\n"); }
            catch (Exception) { }
        }

        public void Dispose()
        {
            lock (_lock)
            {
                if (_disposed) return;
                _disposed = true;
                CloseActiveSocketLocked();
            }
            _wake.Set();
        }
    }
}
