using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace KutiDock.Core;

public sealed class ComWorker
{
	private readonly BlockingCollection<Action> _work = new BlockingCollection<Action>();

	private readonly Thread _thread;

	private readonly int _timeoutMs;

	public bool IsWorkerThread => Thread.CurrentThread == _thread;

	public ComWorker(string name, int timeoutMs = 1500)
	{
		_timeoutMs = timeoutMs;
		_thread = new Thread((ThreadStart)delegate
		{
			foreach (Action item in _work.GetConsumingEnumerable())
			{
				item();
			}
		})
		{
			IsBackground = true,
			Name = name
		};
		if (OperatingSystem.IsWindows())
		{
			_thread.SetApartmentState(ApartmentState.MTA);
		}
		_thread.Start();
	}

	public T Run<T>(Func<T> f, T fallback, Action<Exception>? onError = null)
	{
		if (IsWorkerThread)
		{
			return f();
		}
		TaskCompletionSource<T> done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		_work.Add(delegate
		{
			try
			{
				done.SetResult(f());
			}
			catch (Exception obj)
			{
				try
				{
					onError?.Invoke(obj);
				}
				catch (Exception)
				{
				}
				done.SetResult(fallback);
			}
		});
		if (!done.Task.Wait(_timeoutMs))
		{
			return fallback;
		}
		return done.Task.Result;
	}
}
