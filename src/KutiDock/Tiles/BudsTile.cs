using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Shapes;
using KutiDock.Buds;
using KutiDock.Core.Buds;

namespace KutiDock.Tiles;

internal sealed class BudsTile : Tile, IDisposable
{
	private static readonly ConditionalWeakTable<Services, BudsTile> ActiveByServices = new ConditionalWeakTable<Services, BudsTile>();

	private readonly Action _openSettings;

	private readonly Ellipse _dot;

	private readonly TextBlock _state;

	private readonly BudsAudio _audio = new BudsAudio();

	private readonly BudsSpp _spp = new BudsSpp();

	private BudsPanel _panel;

	private Window _ownerWindow;

	private DateTime _nextPoll = DateTime.MinValue;

	private bool _pollBusy;

	private bool _actionBusy;

	private bool _disconnecting;

	private bool _disposed;

	private bool _audioFound;

	private bool _audioConnected;

	private bool _ringing;

	private bool _lastDisconnectFailed;

	private BudsSppState _sppState;

	private BudsStatus _status = BudsStatus.Empty;

	public override string Id => "buds";

	public BudsTile(Services s, Theme t, Action openSettings)
		: base(s, t)
	{
		_openSettings = openSettings;
		if (ActiveByServices.TryGetValue(s, out var value) && value != this)
		{
			try
			{
				value.Dispose();
			}
			catch (Exception)
			{
			}
		}
		ActiveByServices.AddOrUpdate(s, this);
		_dot = new Ellipse
		{
			Width = 8.0 * K,
			Height = 8.0 * K,
			Fill = t.FgDim,
			Margin = new Thickness(0.0, 0.0, 6.0 * K, 0.0),
			VerticalAlignment = VerticalAlignment.Center
		};
		_state = Txt("", 10.0, dim: true);
		Child = Tile.Row(_dot, Tile.Col(Txt("Buds", 11.0, dim: false, FontWeights.SemiBold), _state));
		OnClick(OnLeftClick);
		Ui.PressEffect(this);
		base.ContextMenu = BuildMenu();
		_spp.Changed += OnSppChanged;
		base.Loaded += OnLoaded;
		base.Dispatcher.ShutdownStarted += OnShutdownStarted;
		Render();
		Refresh();
	}

	private ContextMenu BuildMenu()
	{
		ContextMenu contextMenu = new ContextMenu();
		OutsideCloser.Attach(contextMenu, S.Settings.Edge);
		MenuItem openPanel = new MenuItem
		{
			Header = "Paneli aç"
		};
		openPanel.Click += delegate
		{
			OpenPanel();
		};
		MenuItem connect = new MenuItem
		{
			Header = "Bağlan"
		};
		connect.Click += delegate
		{
			ConnectAsync();
		};
		MenuItem disconnect = new MenuItem
		{
			Header = "Bağlantıyı kes"
		};
		disconnect.Click += delegate
		{
			DisconnectAsync();
		};
		MenuItem menuItem = new MenuItem
		{
			Header = "Galaxy Buds ayarları…"
		};
		menuItem.Click += delegate
		{
			_openSettings();
		};
		contextMenu.Opened += delegate
		{
			ulong addr;
			string name;
			bool flag = TryConfiguredDevice(out addr, out name);
			openPanel.IsEnabled = flag && _audioConnected;
			connect.IsEnabled = flag && !_audioConnected && !_actionBusy;
			disconnect.IsEnabled = flag && _audioConnected && !_actionBusy;
		};
		contextMenu.Items.Add(openPanel);
		contextMenu.Items.Add(connect);
		contextMenu.Items.Add(disconnect);
		contextMenu.Items.Add(new Separator());
		contextMenu.Items.Add(menuItem);
		return contextMenu;
	}

	private void OnLoaded(object sender, RoutedEventArgs e)
	{
		if (!_disposed && _ownerWindow == null)
		{
			_ownerWindow = Window.GetWindow(this);
			if (_ownerWindow != null)
			{
				_ownerWindow.Closed += OnOwnerClosed;
			}
		}
	}

	private void OnOwnerClosed(object sender, EventArgs e)
	{
		Dispose();
	}

	private void OnShutdownStarted(object sender, EventArgs e)
	{
		Dispose();
	}

	public override void Refresh()
	{
		if (!_disposed && !_pollBusy && !_actionBusy && !(DateTime.UtcNow < _nextPoll))
		{
			_nextPoll = DateTime.UtcNow.AddSeconds(3.0);
			PollAsync();
		}
	}

	private async Task PollAsync()
	{
		if (_disposed)
		{
			return;
		}
		if (!TryConfiguredDevice(out var addr, out var name))
		{
			_audioFound = false;
			_audioConnected = false;
			_spp.SetTarget(0uL, audioConnected: false);
			Render();
			return;
		}
		_pollBusy = true;
		try
		{
			BudsAudioState budsAudioState = await Task.Run(() => _audio.Query(addr, name));
			if (!_disposed)
			{
				_audioFound = budsAudioState.Found;
				_audioConnected = budsAudioState.Connected;
				if (!_audioConnected)
				{
					_lastDisconnectFailed = false;
				}
				if (!budsAudioState.Connected)
				{
					_ringing = false;
				}
				_spp.SetTarget(addr, budsAudioState.Connected);
				Render();
			}
		}
		catch (Exception)
		{
		}
		finally
		{
			_pollBusy = false;
		}
	}

	private void OnSppChanged(BudsSppState sppState, BudsStatus status)
	{
		if (_disposed)
		{
			return;
		}
		try
		{
			base.Dispatcher.BeginInvoke((Action)delegate
			{
				if (!_disposed)
				{
					_sppState = sppState;
					_status = status;
					if (sppState != BudsSppState.Connected)
					{
						_ringing = false;
					}
					Render();
					BudsPanel panel = _panel;
					if (panel != null && panel.Popup.IsOpen)
					{
						_panel.Update(_sppState, _status, _ringing);
					}
				}
			});
		}
		catch (Exception)
		{
		}
	}

	private void OnLeftClick()
	{
		if (_disposed)
		{
			return;
		}
		if (!TryConfiguredDevice(out var _, out var _))
		{
			_openSettings();
		}
		else if (!_actionBusy)
		{
			if (_audioConnected)
			{
				TogglePanel();
			}
			else
			{
				ConnectAsync();
			}
		}
	}

	private void TogglePanel()
	{
		BudsPanel panel = _panel;
		if (panel != null && panel.Popup.IsOpen)
		{
			_panel.Popup.IsOpen = false;
		}
		else
		{
			OpenPanel();
		}
	}

	private void OpenPanel()
	{
		if (_disposed || !TryConfiguredDevice(out var _, out var name))
		{
			return;
		}
		if (_panel?.Popup != null)
		{
			_panel.Popup.IsOpen = false;
		}
		_panel = new BudsPanel(this, S.Settings.Edge, name, S.Settings.BudsAdaptiveExperimental, _sppState, _status, _ringing, delegate(BudsNoiseMode mode)
		{
			_spp.SendAsync(BudsCommands.SetNoiseControl(mode));
		}, delegate(bool ring)
		{
			_ringing = ring;
			_spp.SendAsync(ring ? BudsCommands.FindStart() : BudsCommands.FindStop());
			_panel?.Update(_sppState, _status, _ringing);
		}, delegate
		{
			if (_panel?.Popup != null)
			{
				_panel.Popup.IsOpen = false;
			}
			DisconnectAsync();
		});
		_panel.Popup.IsOpen = true;
	}

	private async Task ConnectAsync()
	{
		if (_disposed || _actionBusy)
		{
			return;
		}
		if (!TryConfiguredDevice(out var addr, out var name))
		{
			_openSettings();
			return;
		}
		_actionBusy = true;
		Render();
		try
		{
			await Task.Run(() => _audio.Connect(addr, name));
			await Task.Delay(1200);
		}
		catch (Exception)
		{
		}
		finally
		{
			_actionBusy = false;
			_nextPoll = DateTime.MinValue;
		}
		await PollAsync();
	}

	private async Task DisconnectAsync()
	{
		if (_disposed || _actionBusy || !TryConfiguredDevice(out var addr, out var name))
		{
			return;
		}
		_actionBusy = true;
		_disconnecting = true;
		_lastDisconnectFailed = false;
		_ringing = false;
		if (_panel?.Popup != null)
		{
			_panel.Popup.IsOpen = false;
		}
		_spp.SetTarget(addr, audioConnected: false);
		Render();
		try
		{
			await Task.Delay(200);
			bool ok = await Task.Run(() => _audio.Disconnect(addr, name));
			await Task.Delay(400);
			_lastDisconnectFailed = !ok;
		}
		catch (Exception)
		{
		}
		finally
		{
			_actionBusy = false;
			_disconnecting = false;
			_nextPoll = DateTime.MinValue;
		}
		await PollAsync();
	}

	private bool TryConfiguredDevice(out ulong addr, out string name)
	{
		name = S.Settings.BudsName ?? "";
		if (BudsAddress.TryParse(S.Settings.BudsAddress, out addr) && addr != 0L)
		{
			return true;
		}
		addr = 0uL;
		return false;
	}

	private void Render()
	{
		ulong addr;
		string name;
		bool flag = TryConfiguredDevice(out addr, out name);
		string text = (_disconnecting ? "Kesiliyor…" : ((_lastDisconnectFailed && _audioConnected) ? "Kesilemedi" : BudsStatusFormat.TileStateText(flag, _audioFound, _actionBusy, _audioConnected, _sppState, _status)));
		_state.Text = text;
		if (!flag)
		{
			_dot.Fill = T.FgDim;
			_state.Foreground = T.FgDim;
			base.ToolTip = "Galaxy Buds: aygıt seçilmedi. Tıkla: ayarlar";
		}
		else if (_actionBusy)
		{
			_dot.Fill = Theme.Orange;
			_state.Foreground = T.FgDim;
			base.ToolTip = (string.IsNullOrWhiteSpace(name) ? "Galaxy Buds" : name) + ": işlem yapılıyor…";
		}
		else
		{
			_dot.Fill = (_audioConnected ? Theme.Green : T.FgDim);
			_state.Foreground = T.FgDim;
			string text2 = (string.IsNullOrWhiteSpace(name) ? "Galaxy Buds" : name);
			base.ToolTip = ((!_audioFound) ? (text2 + ": ses aygıtı bulunamadı") : ((_lastDisconnectFailed && _audioConnected) ? (text2 + ": bağlantı kesilemedi") : ((!_audioConnected) ? (text2 + ": Bağlı değil. Tıkla: bağlan") : (text2 + ": " + text + ". Tıkla: denetim paneli"))));
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_disposed = true;
			_spp.Changed -= OnSppChanged;
			base.Loaded -= OnLoaded;
			base.Dispatcher.ShutdownStarted -= OnShutdownStarted;
			if (_ownerWindow != null)
			{
				_ownerWindow.Closed -= OnOwnerClosed;
			}
			if (_panel?.Popup != null)
			{
				_panel.Popup.IsOpen = false;
			}
			_spp.Dispose();
		}
	}
}
