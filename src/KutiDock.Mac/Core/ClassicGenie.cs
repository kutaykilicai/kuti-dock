using System;
using System.Collections.Generic;
using System.Linq;
using KutiDock.Core;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class ClassicGenie
{
	private static readonly Dictionary<nint, GenieCapture> Cache = new Dictionary<nint, GenieCapture>();

	private static readonly List<nint> Order = new List<nint>();

	private static GenieAnimation? _running;

	private static readonly HashSet<nint> OwnMinimize = new HashSet<nint>();

	private static (nint Hwnd, GenieCapture Capture, DateTime At)? _fresh;

	private static readonly CaptureBuffer Spare = new CaptureBuffer();

	private const int CacheMax = 5;

	private static bool Ready
	{
		get
		{
			if (_running == null)
			{
				return GenieRenderer.Instance.Available;
			}
			return false;
		}
	}

	private static void SetTransitions(nint hwnd, bool disabled)
	{
		int value = (disabled ? 1 : 0);
		NativeMethods.DwmSetWindowAttribute(hwnd, 3, ref value, 4);
	}

	public static bool HasCapture(nint hwnd)
	{
		return Cache.ContainsKey(hwnd);
	}

	public static bool Minimize(nint hwnd, RECT icon, DockEdge edge, nint dock)
	{
		try
		{
			Prune();
			if (!Ready)
			{
				return Skip("minimize", (_running != null) ? "another animation is running" : "graphics card not usable");
			}
			if (NativeMethods.IsIconic(hwnd) || !NativeMethods.IsWindowVisible(hwnd) || NativeMethods.IsCloaked(hwnd))
			{
				return Skip("minimize", "window already minimized, hidden or on another desktop");
			}
			GenieCapture genieCapture = GenieCapture.From(hwnd);
			if (genieCapture == null)
			{
				return Skip("minimize", GenieCapture.LastFailure);
			}
			Remember(hwnd, genieCapture);
			SetTransitions(hwnd, disabled: true);
			OwnMinimize.Add(hwnd);
			GenieAnimation genieAnimation = new GenieAnimation(genieCapture, icon, edge, expand: false, delegate
			{
				WindowActions.Minimize(hwnd);
			}, delegate
			{
			}, 520, 0);
			genieAnimation.Ended += delegate
			{
				SetTransitions(hwnd, disabled: false);
				_running = null;
				OwnMinimize.Remove(hwnd);
				if (!NativeMethods.IsIconic(hwnd))
				{
					Cache.Remove(hwnd);
				}
			};
			_running = genieAnimation;
			if (genieAnimation.Start(dock))
			{
				return true;
			}
			_running = null;
			SetTransitions(hwnd, disabled: false);
			return Skip("minimize", "overlay could not start");
		}
		catch (Exception ex)
		{
			_running = null;
			Log.Error(ex, "Classic genie");
		}
		return false;
	}

	public static bool Restore(nint hwnd, RECT icon, DockEdge edge, nint dock)
	{
		try
		{
			if (!Ready)
			{
				return Skip("restore", (_running != null) ? "another animation is running" : "graphics card not usable");
			}
			if (!NativeMethods.IsIconic(hwnd))
			{
				return false;
			}
			if (!Cache.TryGetValue(hwnd, out GenieCapture value))
			{
				return Skip("restore", "no captured image: the window was not minimized from the Dock");
			}
			SetTransitions(hwnd, disabled: true);
			GenieAnimation genieAnimation = new GenieAnimation(value, icon, edge, expand: true, null, delegate
			{
				WindowActions.Activate(hwnd);
			}, 460, 140);
			genieAnimation.Ended += delegate
			{
				SetTransitions(hwnd, disabled: false);
				Cache.Remove(hwnd);
				Order.Remove(hwnd);
				_running = null;
			};
			_running = genieAnimation;
			if (genieAnimation.Start(dock))
			{
				return true;
			}
			_running = null;
			SetTransitions(hwnd, disabled: false);
			return Skip("restore", "overlay could not start");
		}
		catch (Exception ex)
		{
			_running = null;
			Log.Error(ex, "Classic genie");
		}
		return false;
	}

	public static bool PlayLaunch(nint hwnd, GenieCapture capture, RECT icon, DockEdge edge, nint dock, Action reveal)
	{
		try
		{
			if (!Ready)
			{
				return Skip("launch", (_running != null) ? "another animation is running" : "graphics card not usable");
			}
			SetTransitions(hwnd, disabled: true);
			GenieAnimation genieAnimation = new GenieAnimation(capture, icon, edge, expand: true, null, reveal, 460, 120);
			genieAnimation.Ended += delegate
			{
				SetTransitions(hwnd, disabled: false);
				_running = null;
			};
			_running = genieAnimation;
			if (genieAnimation.Start(dock))
			{
				return true;
			}
			_running = null;
			SetTransitions(hwnd, disabled: false);
			return Skip("launch", "overlay could not start");
		}
		catch (Exception ex)
		{
			_running = null;
			Log.Error(ex, "Classic genie");
		}
		return false;
	}

	public static void Hold(nint hwnd)
	{
		SetTransitions(hwnd, disabled: true);
	}

	public static void Release(nint hwnd)
	{
		if (hwnd != IntPtr.Zero && NativeMethods.IsWindow(hwnd) && (!NativeMethods.IsIconic(hwnd) || !Cache.ContainsKey(hwnd)))
		{
			SetTransitions(hwnd, disabled: false);
		}
	}

	public static void SetFresh(nint hwnd, GenieCapture capture)
	{
		(nint, GenieCapture, DateTime)? fresh = _fresh;
		if (fresh.HasValue)
		{
			(nint, GenieCapture, DateTime) valueOrDefault = fresh.GetValueOrDefault();
			if (valueOrDefault.Item2.Pixels != capture.Pixels)
			{
				Spare.Give(valueOrDefault.Item2.Pixels);
			}
		}
		_fresh = (hwnd, capture, DateTime.UtcNow);
	}

	public static uint[]? TakeSpare()
	{
		return Spare.Take();
	}

	public static void ReturnSpare(uint[]? pixels)
	{
		Spare.Give(pixels);
	}

	public static GenieCapture? Capture(nint hwnd, ref uint[]? buffer)
	{
		try
		{
			return (NativeMethods.IsWindow(hwnd) && !NativeMethods.IsIconic(hwnd) && NativeMethods.IsWindowVisible(hwnd)) ? GenieCapture.From(hwnd, ref buffer) : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	public static bool PlayMinimizing(nint hwnd, RECT icon, DockEdge edge, nint dock)
	{
		try
		{
			if (OwnMinimize.Contains(hwnd))
			{
				return false;
			}
			(nint, GenieCapture, DateTime)? fresh = _fresh;
			if (fresh.HasValue)
			{
				(nint, GenieCapture, DateTime) valueOrDefault = fresh.GetValueOrDefault();
				if (valueOrDefault.Item1 == hwnd && !(DateTime.UtcNow - valueOrDefault.Item3 > TimeSpan.FromSeconds(30.0)))
				{
					if (!Ready)
					{
						return Skip("minimize button", (_running != null) ? "another animation is running" : "graphics card not usable");
					}
					_fresh = null;
					Remember(hwnd, valueOrDefault.Item2);
					GenieAnimation genieAnimation = new GenieAnimation(valueOrDefault.Item2, icon, edge, expand: false, null, delegate
					{
					}, 520, 0);
					genieAnimation.Ended += delegate
					{
						_running = null;
						if (!NativeMethods.IsIconic(hwnd))
						{
							Cache.Remove(hwnd);
							SetTransitions(hwnd, disabled: false);
						}
					};
					_running = genieAnimation;
					if (genieAnimation.Start(dock))
					{
						return true;
					}
					_running = null;
					return Skip("minimize button", "overlay could not start");
				}
			}
			return Skip("minimize button", "no recent image of the window");
		}
		catch (Exception ex)
		{
			_running = null;
			Log.Error(ex, "Classic genie");
			return false;
		}
	}

	private static bool Skip(string action, string why)
	{
		Log.Info("Classic genie skipped (" + action + "): " + why);
		return false;
	}

	private static void Remember(nint hwnd, GenieCapture c)
	{
		Cache[hwnd] = c;
		Order.Remove(hwnd);
		Order.Add(hwnd);
		while (Order.Count > 5)
		{
			Cache.Remove(Order[0]);
			Order.RemoveAt(0);
		}
	}

	private static void Prune()
	{
		foreach (nint item in Order.Where((nint h) => !NativeMethods.IsWindow(h) || !NativeMethods.IsIconic(h)).ToList())
		{
			Cache.Remove(item);
			Order.Remove(item);
		}
	}
}
