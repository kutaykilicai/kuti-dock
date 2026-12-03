using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class WarpTile : Tile
{
	private static readonly string Cli = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Cloudflare", "Cloudflare WARP", "warp-cli.exe");

	private static readonly string Gui = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Cli), "Cloudflare WARP.exe");

	private readonly TextBlock _state;

	private readonly Ellipse _dot;

	private WarpState _now;

	private DateTime _next;

	private bool _busy;

	public override string Id => "warp";

	public WarpTile(Services s, Theme t)
		: base(s, t)
	{
		_dot = new Ellipse
		{
			Width = 8.0 * K,
			Height = 8.0 * K,
			Fill = t.FgDim,
			Margin = new Thickness(0.0, 0.0, 6.0 * K, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		_state = Txt("", 10.0, dim: true);
		Child = Tile.Row(_dot, Tile.Col(Txt("WARP", 11.0, dim: false, FontWeights.SemiBold), _state));
		OnClick(Toggle);
		Ui.PressEffect(this);
		Refresh();
	}

	public override void Refresh()
	{
		if (!_busy && !(DateTime.Now < _next))
		{
			_next = DateTime.Now.AddSeconds(10.0);
			Poll();
		}
	}

	private async Task Poll()
	{
		_busy = true;
		WarpState warpState = ((!File.Exists(Cli)) ? WarpState.NotInstalled : Warp.Parse(await RunCli("status")));
		WarpState st = warpState;
		_busy = false;
		Show(st);
	}

	private void Show(WarpState st)
	{
		_now = st;
		_state.Text = Warp.Label(st);
		Ellipse dot = _dot;
		dot.Fill = st switch
		{
			WarpState.Connected => Theme.Green, 
			WarpState.Connecting => Theme.Orange, 
			_ => T.FgDim, 
		};
		base.ToolTip = ((st == WarpState.NotInstalled) ? "Cloudflare WARP kurulu değil" : ("Cloudflare WARP: " + Warp.Label(st) + ". Tıkla: " + ((st == WarpState.Connected) ? "bağlantıyı kes" : "bağlan")));
	}

	private async void Toggle()
	{
		if (_busy || _now == WarpState.NotInstalled)
		{
			return;
		}
		_busy = true;
		bool connect = _now != WarpState.Connected;
		Show(WarpState.Connecting);
		if (!connect)
		{
			_state.Text = "Kesiliyor…";
		}
		if (Warp.ShouldLaunchGui(connect, Process.GetProcessesByName("Cloudflare WARP").Length != 0) && File.Exists(Gui))
		{
			try
			{
				Process.Start(new ProcessStartInfo(Gui)
				{
					UseShellExecute = true,
					WorkingDirectory = System.IO.Path.GetDirectoryName(Gui)
				})?.Dispose();
			}
			catch (Exception)
			{
			}
			await Task.Delay(2500);
		}
		await RunCli(connect ? "connect" : "disconnect");
		await Task.Delay(1500);
		_busy = false;
		_next = DateTime.MinValue;
		await Poll();
	}

	private static Task<string> RunCli(string args)
	{
		return Task.Run(delegate
		{
			try
			{
				using Process process = Process.Start(new ProcessStartInfo(Cli, args)
				{
					UseShellExecute = false,
					CreateNoWindow = true,
					WindowStyle = ProcessWindowStyle.Hidden,
					RedirectStandardOutput = true,
					RedirectStandardError = true,
					RedirectStandardInput = true
				});
				process.StandardInput.Close();
				Task<string> task = process.StandardOutput.ReadToEndAsync();
				if (!process.WaitForExit(8000))
				{
					try
					{
						process.Kill();
					}
					catch (Exception)
					{
					}
					return (string)null;
				}
				return task.Result;
			}
			catch (Exception)
			{
				return (string)null;
			}
		});
	}
}
