using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using KutiDock.Core;

namespace KutiDock.Mac.Core;

internal sealed class AgyUsageService
{
	private readonly string _cachePath;

	private DateTime _lastFileWriteUtc = DateTime.MinValue;

	private bool _fileChecked;

	private DateTimeOffset _lastStatCheckUtc = DateTimeOffset.MinValue;

	private DateTimeOffset _lastCliAttemptUtc = DateTimeOffset.MinValue;

	private string? _cachedCliPath;

	private DateTimeOffset _cliLookupAtUtc = DateTimeOffset.MinValue;

	private int _cliRunning;

	public AgyUsageReport? Report { get; private set; }

	public event Action? Changed;

	public AgyUsageService(string? cachePath = null)
	{
		_cachePath = (string.IsNullOrWhiteSpace(cachePath) ? AgyUsage.DefaultCachePath() : cachePath);
	}

	public bool ReadCache(bool force = false)
	{
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		if (!force && _fileChecked && utcNow - _lastStatCheckUtc < TimeSpan.FromSeconds(5.0))
		{
			return false;
		}
		_lastStatCheckUtc = utcNow;
		_fileChecked = true;
		try
		{
			if (!File.Exists(_cachePath))
			{
				if ((object)Report != null)
				{
					Report = null;
					_lastFileWriteUtc = DateTime.MinValue;
					this.Changed?.Invoke();
					return true;
				}
				return false;
			}
			DateTime lastWriteTimeUtc = File.GetLastWriteTimeUtc(_cachePath);
			if (!force && lastWriteTimeUtc == _lastFileWriteUtc && (object)Report != null)
			{
				return false;
			}
			AgyUsageReport agyUsageReport = AgyUsage.Parse(File.ReadAllText(_cachePath), new DateTimeOffset(lastWriteTimeUtc, TimeSpan.Zero));
			_lastFileWriteUtc = lastWriteTimeUtc;
			if (!object.Equals(Report, agyUsageReport))
			{
				Report = agyUsageReport;
				this.Changed?.Invoke();
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "Reading agy-usage.json");
		}
		return false;
	}

	public void MaybeRefreshCliInBackground(bool controlCenterOpen, bool pillVisible, bool paused)
	{
		if (paused || (!controlCenterOpen && !pillVisible))
		{
			return;
		}
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		if ((object)Report == null || !(utcNow - Report.FetchedAtUtc < AgyUsage.CliRefreshInterval))
		{
			string text = ResolveCliPath(utcNow);
			if (AgyUsage.ShouldRunCli(text != null, controlCenterOpen, pillVisible, paused, utcNow, _lastCliAttemptUtc))
			{
				RunCliAndSaveAsync(text);
			}
		}
	}

	public async Task<AgyUsageReport?> RefreshForPanelAsync(bool forceIfMissing = false)
	{
		ReadCache(force: true);
		DateTimeOffset utcNow = DateTimeOffset.UtcNow;
		if ((object)Report != null && utcNow - Report.FetchedAtUtc < AgyUsage.CliRefreshInterval)
		{
			return Report;
		}
		string text = ResolveCliPath(utcNow);
		if (text == null)
		{
			return Report;
		}
		if (!((!forceIfMissing || (object)Report != null) ? AgyUsage.ShouldRunCli(cliAvailable: true, controlCenterOpen: true, Report?.HasData ?? false, paused: false, utcNow, _lastCliAttemptUtc) : (_lastCliAttemptUtc == DateTimeOffset.MinValue || utcNow - _lastCliAttemptUtc >= AgyUsage.CliRefreshInterval)))
		{
			return Report;
		}
		await RunCliAndSaveAsync(text);
		return Report;
	}

	private async Task RunCliAndSaveAsync(string cliPath)
	{
		if (Interlocked.CompareExchange(ref _cliRunning, 1, 0) != 0)
		{
			return;
		}
		_lastCliAttemptUtc = DateTimeOffset.UtcNow;
		try
		{
			string text = await Task.Run(() => ExecuteHidden(cliPath));
			if (string.IsNullOrWhiteSpace(text))
			{
				return;
			}
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			AgyUsageReport agyUsageReport = AgyUsage.Parse(text, utcNow);
			if ((object)agyUsageReport == null)
			{
				return;
			}
			try
			{
				string directoryName = Path.GetDirectoryName(_cachePath);
				if (!string.IsNullOrEmpty(directoryName))
				{
					Directory.CreateDirectory(directoryName);
				}
				string text2 = _cachePath + ".tmp";
				File.WriteAllText(text2, text);
				File.Move(text2, _cachePath, overwrite: true);
				_lastFileWriteUtc = File.GetLastWriteTimeUtc(_cachePath);
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Writing agy-usage.json");
			}
			Report = agyUsageReport;
			this.Changed?.Invoke();
		}
		catch (Exception ex2)
		{
			Log.Error(ex2, "Running agy CLI");
		}
		finally
		{
			Interlocked.Exchange(ref _cliRunning, 0);
		}
	}

	private static string? ExecuteHidden(string cliPath)
	{
		try
		{
			bool flag = cliPath.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || cliPath.EndsWith(".bat", StringComparison.OrdinalIgnoreCase);
			ProcessStartInfo processStartInfo = new ProcessStartInfo
			{
				FileName = (flag ? "cmd.exe" : cliPath),
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				WindowStyle = ProcessWindowStyle.Hidden
			};
			if (flag)
			{
				processStartInfo.ArgumentList.Add("/d");
				processStartInfo.ArgumentList.Add("/s");
				processStartInfo.ArgumentList.Add("/c");
				processStartInfo.ArgumentList.Add("\"" + cliPath + "\" usage --json");
			}
			else
			{
				processStartInfo.ArgumentList.Add("usage");
				processStartInfo.ArgumentList.Add("--json");
			}
			using Process process = Process.Start(processStartInfo);
			if (process == null)
			{
				return null;
			}
			Task<string> task = process.StandardOutput.ReadToEndAsync();
			Task<string> task2 = process.StandardError.ReadToEndAsync();
			if (!process.WaitForExit(12000))
			{
				try
				{
					process.Kill(entireProcessTree: true);
				}
				catch (Exception)
				{
				}
				return null;
			}
			string result = task.GetAwaiter().GetResult();
			task2.GetAwaiter().GetResult();
			return (process.ExitCode == 0) ? result : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private string? ResolveCliPath(DateTimeOffset nowUtc)
	{
		if (nowUtc - _cliLookupAtUtc < TimeSpan.FromMinutes(10.0))
		{
			return _cachedCliPath;
		}
		_cliLookupAtUtc = nowUtc;
		_cachedCliPath = FindAgyInPath();
		return _cachedCliPath;
	}

	private static string? FindAgyInPath()
	{
		try
		{
			string environmentVariable = Environment.GetEnvironmentVariable("PATH");
			if (string.IsNullOrWhiteSpace(environmentVariable))
			{
				return null;
			}
			string[] array = ((!OperatingSystem.IsWindows()) ? new string[1] { "agy" } : new string[4] { "agy.exe", "agy.cmd", "agy.bat", "agy" });
			string[] array2 = environmentVariable.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < array2.Length; i++)
			{
				string text = array2[i].Trim().Trim('"');
				if (text.Length == 0 || !Directory.Exists(text))
				{
					continue;
				}
				string[] array3 = array;
				foreach (string path in array3)
				{
					string text2 = Path.Combine(text, path);
					if (File.Exists(text2))
					{
						return text2;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}
}
