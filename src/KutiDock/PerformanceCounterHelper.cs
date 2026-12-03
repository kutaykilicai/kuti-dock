using System;
using System.Collections.Generic;
using System.Diagnostics;
using KutiDock.Core;

namespace KutiDock;

internal sealed class PerformanceCounterHelper : IDisposable
{
	private readonly PerformanceCounterCategory _category = new PerformanceCounterCategory("GPU Engine");

	private Dictionary<string, (long Raw, long Time)> _previous;

	private bool _unavailable;

	public double Read()
	{
		if (_unavailable)
		{
			return -1.0;
		}
		try
		{
			Dictionary<string, (long, long)> dictionary = new Dictionary<string, (long, long)>();
			InstanceDataCollection instanceDataCollection = _category.ReadCategory()["utilization percentage"];
			if (instanceDataCollection == null)
			{
				_unavailable = true;
				return -1.0;
			}
			foreach (InstanceData value in instanceDataCollection.Values)
			{
				if (GpuUsage.Is3D(value.InstanceName))
				{
					dictionary[value.InstanceName] = (value.Sample.RawValue, value.Sample.TimeStamp100nSec);
				}
			}
			Dictionary<string, (long, long)> previous = _previous;
			_previous = dictionary;
			return (previous == null) ? 0.0 : GpuUsage.Percent(previous, dictionary);
		}
		catch (Exception)
		{
			_unavailable = true;
			return -1.0;
		}
	}

	public void Dispose()
	{
	}
}
