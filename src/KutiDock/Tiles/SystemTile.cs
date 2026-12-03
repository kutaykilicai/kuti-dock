using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class SystemTile : Tile
{
	private readonly Ring _cpu;

	private readonly Ring _ram;

	private readonly Ring _gpu;

	private Popup _popup;

	public override string Id => "system";

	public SystemTile(Services s, Theme t)
		: base(s, t)
	{
		SystemTile systemTile = this;
		_cpu = R("CPU");
		_ram = R("RAM");
		_gpu = R("GPU");
		Child = Tile.Row(_cpu, _ram, _gpu);
		OnClick(ShowOptimize);
		Ring R(string cap)
		{
			return new Ring
			{
				Width = 36.0 * K,
				Height = 36.0 * K,
				Caption = cap,
				Fg = t.Fg,
				Dim = t.FgDim,
				Track = t.Track,
				Margin = new Thickness(2.0 * K, 0.0, 2.0 * K, 0.0)
			};
		}
	}

	private void ShowOptimize()
	{
		string game = Optimizer.RunningGame();
		SolidColorBrush solidColorBrush = Theme.B("#99F5F5F7");
		StackPanel stackPanel = new StackPanel
		{
			Width = 300.0
		};
		stackPanel.Children.Add(Ui.Text("Windows optimizasyonu", 15.0, Brushes.White, FontWeights.SemiBold));
		TextBlock textBlock = Ui.Text($"RAM {(double)S.RamUsed / 1073741824.0:0.0}/{(double)S.RamTotal / 1073741824.0:0.0} GB · CPU %{S.Cpu:0}" + ((S.Gpu >= 0.0) ? $" · GPU %{S.Gpu:0}" : ""), 11.0, solidColorBrush);
		textBlock.Margin = new Thickness(0.0, 4.0, 0.0, 0.0);
		stackPanel.Children.Add(textBlock);
		TextBlock status = new TextBlock
		{
			Foreground = solidColorBrush,
			FontSize = 11.0,
			FontFamily = Theme.Font,
			TextWrapping = TextWrapping.Wrap,
			Margin = new Thickness(0.0, 8.0, 0.0, 0.0)
		};
		if (game != null)
		{
			status.Text = "Oyun açık (" + game + "): temizlik düğmeleri pasif.";
		}
		Button ram = Btn("RAM'i boşalt (çalışma kümeleri + bekleme listesi)");
		Button scan = Btn("Geçici dosyaları tara");
		Button clean = Btn("Temizle");
		clean.Visibility = Visibility.Collapsed;
		clean.Background = Theme.B("#0A84FF");
		Button button = Btn("DNS önbelleğini temizle");
		Optimizer.TempScan found = null;
		ram.Click += async delegate
		{
			ram.IsEnabled = false;
			status.Text = "RAM boşaltılıyor…";
			long before = UsedRam();
			int n = await Task.Run((Func<int>)Optimizer.TrimWorkingSets);
			bool standby = await Optimizer.PurgeStandbyAsync();
			await Task.Delay(1200);
			long b = Math.Max(0L, before - UsedRam());
			status.Text = $"{n} sürecin çalışma kümesi küçültüldü" + (standby ? ", bekleme listesi boşaltıldı" : ", bekleme listesi için yönetici izni alınamadı") + ". Kullanılan RAM ~" + Format.Bytes(b) + " azaldı.";
			ram.IsEnabled = Optimizer.RunningGame() == null;
		};
		scan.Click += async delegate
		{
			scan.IsEnabled = false;
			clean.Visibility = Visibility.Collapsed;
			status.Text = "Taranıyor…";
			found = await Optimizer.ScanAsync();
			status.Text = $"Silinebilir (24 saatten eski): kullanıcı Temp {Format.Bytes(found.UserBytes)} ({found.UserFiles} dosya), Windows\\Temp {Format.Bytes(found.WinBytes)} ({found.WinFiles} dosya). Toplam {Format.Bytes(found.Total)}. Tarayıcı verisine dokunulmaz.";
			clean.Content = "Onayla: " + Format.Bytes(found.Total) + " sil";
			clean.Visibility = ((found.Total <= 0) ? Visibility.Collapsed : Visibility.Visible);
			scan.IsEnabled = true;
		};
		clean.Click += async delegate
		{
			string text = Optimizer.RunningGame();
			if (text != null)
			{
				status.Text = "Oyun açık (" + text + "): temizlik yapılmadı.";
			}
			else
			{
				clean.IsEnabled = false;
				scan.IsEnabled = false;
				status.Text = "Siliniyor…";
				long b = await Optimizer.CleanAsync(found != null && found.WinFiles > 0);
				status.Text = "Kullanıcı Temp: " + Format.Bytes(b) + " silindi" + (((object)found != null && found.WinFiles > 0) ? ", Windows\\Temp yönetici olarak temizlendi" : "") + ". Kullanımdaki dosyalar atlandı; DNS önbelleği temizlendi.";
				clean.Visibility = Visibility.Collapsed;
				clean.IsEnabled = true;
				scan.IsEnabled = true;
			}
		};
		button.Click += delegate
		{
			status.Text = (Optimizer.FlushDns() ? "DNS önbelleği temizlendi." : "DNS önbelleği temizlenemedi.");
		};
		UIElement[] array = new UIElement[5] { ram, scan, clean, button, status };
		foreach (UIElement element in array)
		{
			stackPanel.Children.Add(element);
		}
		stackPanel.Children.Add(Pop.Link("Görev Yöneticisi", delegate
		{
			_popup.IsOpen = false;
			Tile.Run("taskmgr.exe");
		}));
		if (_popup != null)
		{
			_popup.IsOpen = false;
		}
		_popup = Pop.Make(this, stackPanel, S.Settings.Edge);
		_popup.IsOpen = true;
		Button Btn(string text)
		{
			return new Button
			{
				Content = text,
				Margin = new Thickness(0.0, 8.0, 0.0, 0.0),
				Padding = new Thickness(10.0, 6.0, 10.0, 6.0),
				IsEnabled = (game == null),
				Foreground = Brushes.White,
				Background = Theme.B("#2C2C30"),
				BorderBrush = Theme.B("#33FFFFFF"),
				HorizontalContentAlignment = HorizontalAlignment.Left,
				FontFamily = Theme.Font,
				FontSize = 12.0,
				Cursor = Cursors.Hand
			};
		}
	}

	private static long UsedRam()
	{
		Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX
		{
			dwLength = (uint)Marshal.SizeOf<Native.MEMORYSTATUSEX>()
		};
		if (!Native.GlobalMemoryStatusEx(ref m))
		{
			return 0L;
		}
		return (long)(m.ullTotalPhys - m.ullAvailPhys);
	}

	public override void Refresh()
	{
		Set(_cpu, S.Cpu);
		Set(_ram, S.Ram);
		_gpu.Visibility = ((S.Gpu < 0.0) ? Visibility.Collapsed : Visibility.Visible);
		if (S.Gpu >= 0.0)
		{
			Set(_gpu, S.Gpu);
		}
		base.ToolTip = $"CPU %{S.Cpu:0} · RAM {(double)S.RamUsed / 1073741824.0:0.0}/{(double)S.RamTotal / 1073741824.0:0.0} GB" + ((S.Gpu >= 0.0) ? $" · GPU %{S.Gpu:0}" : "");
	}

	private static void Set(Ring r, double v)
	{
		r.Value = v / 100.0;
		r.Label = Math.Round(v).ToString();
		r.Stroke = ((v >= 90.0) ? Theme.Red : ((v >= 70.0) ? Theme.Orange : Theme.Accent));
		r.InvalidateVisual();
	}
}
