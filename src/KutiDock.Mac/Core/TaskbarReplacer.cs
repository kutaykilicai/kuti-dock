using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Threading;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal sealed class TaskbarReplacer : IDisposable
{
	private static readonly TimeSpan GuardRetryDelay = TimeSpan.FromSeconds(30.0);

	private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

	private readonly DispatcherTimer _enforceTimer;

	private readonly NativeMethods.WinEventProc _winEventProc;

	private nint _hook;

	private uint _hookedPid;

	private Process? _guard;

	private bool _guardStarting;

	private DateTime _nextGuardAttempt;

	private bool _disposed;

	private bool _sessionEnding;

	public bool Enabled { get; private set; }

	public bool TemporarilyShown { get; private set; }

	private bool Active
	{
		get
		{
			if (Enabled && !TemporarilyShown && !_sessionEnding)
			{
				return !_disposed;
			}
			return false;
		}
	}

	public TaskbarReplacer(bool enabled)
	{
		Enabled = enabled;
		_winEventProc = OnWinEvent;
		_enforceTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(1.0)
		};
		_enforceTimer.Tick += delegate
		{
			Enforce();
		};
	}

	public void Start()
	{
		if (Active)
		{
			Apply();
		}
		else
		{
			TaskbarState.Restore();
		}
	}

	public void SetEnabled(bool enabled)
	{
		Enabled = enabled;
		TemporarilyShown = false;
		Update();
	}

	public void ToggleTemporarilyShown()
	{
		if (Enabled)
		{
			TemporarilyShown = !TemporarilyShown;
			Update();
		}
	}

	public void SetSessionEnding(bool ending)
	{
		if (_sessionEnding != ending)
		{
			_sessionEnding = ending;
			Update();
		}
	}

	public void OnTaskbarCreated()
	{
		if (Active)
		{
			Unhook();
			Apply();
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			Release();
		}
	}

	private void Update()
	{
		if (Active)
		{
			Apply();
		}
		else
		{
			Release();
		}
	}

	private void Apply()
	{
		TaskbarState.Hide();
		Hook();
		_enforceTimer.Start();
		EnsureGuard();
	}

	private void Release()
	{
		_enforceTimer.Stop();
		Unhook();
		TaskbarState.Restore();
	}

	private void Enforce()
	{
		if (Active)
		{
			TaskbarState.Enforce();
			if (TaskbarState.ExplorerProcessId() != _hookedPid)
			{
				Unhook();
				Hook();
			}
			EnsureGuard();
		}
	}

	private void Hook()
	{
		uint num = TaskbarState.ExplorerProcessId();
		if (num != 0 && _hook == IntPtr.Zero)
		{
			_hook = NativeMethods.SetWinEventHook(32770u, 32770u, IntPtr.Zero, _winEventProc, num, 0u, 0u);
			_hookedPid = ((_hook != IntPtr.Zero) ? num : 0u);
		}
	}

	private void Unhook()
	{
		if (_hook != IntPtr.Zero)
		{
			NativeMethods.UnhookWinEvent(_hook);
		}
		_hook = IntPtr.Zero;
		_hookedPid = 0u;
	}

	private void OnWinEvent(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time)
	{
		if (idObject == 0 && idChild == 0 && Active && TaskbarState.IsTaskbarWindow(hwnd))
		{
			NativeMethods.ShowWindow(hwnd, 0);
		}
	}

	private void EnsureGuard()
	{
		if (_guardStarting || DateTime.UtcNow < _nextGuardAttempt || (_guard != null && !HasExited(_guard)))
		{
			return;
		}
		if (_guard != null)
		{
			Log.Info("Guard ended: starting another");
		}
		_guardStarting = true;
		Task.Run((Func<Process>)Guard.Start).ContinueWith((Task<Process> t) => _dispatcher.BeginInvoke((Action)delegate
		{
			_guardStarting = false;
			_guard?.Dispose();
			_guard = t.Result;
			if (_guard == null)
			{
				_nextGuardAttempt = DateTime.UtcNow + GuardRetryDelay;
			}
		}));
	}

	private static bool HasExited(Process process)
	{
		try
		{
			return process.HasExited;
		}
		catch (Exception)
		{
			return true;
		}
	}
}
