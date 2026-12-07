using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using KutiDock.Mac.Core;

namespace KutiDock.Mac.UI;

internal sealed class SettingsWindow : Window
{
	private readonly DockSettings _settings;

	private readonly Action _apply;

	private readonly Brush _text;

	private readonly Brush _subtle;

	private readonly FontFamily _font = new FontFamily("Segoe UI Variable Text, Segoe UI");

	private bool _loading = true;

	public SettingsWindow(DockSettings settings, Action apply)
	{
		_settings = settings;
		_apply = apply;
		bool isDark = Theme.IsDark;
		_text = new SolidColorBrush(isDark ? Color.FromRgb(245, 245, 247) : Color.FromRgb(29, 29, 31));
		_subtle = new SolidColorBrush(isDark ? Color.FromRgb(180, 180, 184) : Color.FromRgb(92, 92, 96));
		base.Title = Loc.T("{0} Settings", "Kuti Dock");
		base.Width = 460.0;
		base.SizeToContent = SizeToContent.Height;
		base.ResizeMode = ResizeMode.NoResize;
		base.WindowStartupLocation = WindowStartupLocation.CenterScreen;
		base.Background = new SolidColorBrush(isDark ? Color.FromRgb(32, 32, 34) : Color.FromRgb(246, 246, 248));
		base.FontFamily = _font;
		base.Foreground = _text;
		StackPanel stackPanel = new StackPanel
		{
			Margin = new Thickness(24.0, 8.0, 24.0, 20.0)
		};
		stackPanel.Children.Add(Heading(Loc.T("Appearance")));
		stackPanel.Children.Add(SliderRow(Loc.T("Icon size"), 24.0, 96.0, _settings.IconSize, delegate(double v)
		{
			_settings.IconSize = v;
		}));
		stackPanel.Children.Add(Check(Loc.T("Magnify icons under the pointer"), _settings.Magnification, delegate(bool v)
		{
			_settings.Magnification = v;
		}));
		stackPanel.Children.Add(SliderRow(Loc.T("Magnified size"), 48.0, 160.0, _settings.MagnifiedSize, delegate(double v)
		{
			_settings.MagnifiedSize = v;
		}));
		stackPanel.Children.Add(Check(Loc.T("Genie effect when minimizing and restoring"), _settings.Genie, delegate(bool v)
		{
			_settings.Genie = v;
		}));
		stackPanel.Children.Add(FolderStackViewRow());
		stackPanel.Children.Add(Heading(Loc.T("Position")));
		stackPanel.Children.Add(EdgeRow());
		stackPanel.Children.Add(Check(Loc.T("Hide automatically"), _settings.AutoHide, delegate(bool v)
		{
			_settings.AutoHide = v;
		}));
		stackPanel.Children.Add(DisplayRow());
		stackPanel.Children.Add(Check(Loc.T("Follow the pointer to the bottom edge of another display"), _settings.FollowPointer, delegate(bool v)
		{
			_settings.FollowPointer = v;
		}));
		stackPanel.Children.Add(Heading(Loc.T("System")));
		stackPanel.Children.Add(Check(Loc.T("Replace the Windows taskbar"), _settings.ReplaceTaskbar, delegate(bool v)
		{
			_settings.ReplaceTaskbar = v;
		}));
		stackPanel.Children.Add(Check(Loc.T("Menu bar on top"), _settings.MenuBar, delegate(bool v)
		{
			_settings.MenuBar = v;
		}));
		stackPanel.Children.Add(Check(Loc.T("Menu bar on every display"), _settings.MenuBarOnAllDisplays, delegate(bool v)
		{
			_settings.MenuBarOnAllDisplays = v;
		}));
		stackPanel.Children.Add(Check(Loc.T("Start with Windows"), _settings.StartWithWindows, delegate(bool v)
		{
			_settings.StartWithWindows = v;
		}));
		stackPanel.Children.Add(Check(Loc.T("Win+1 … Win+9 open the Dock's apps"), _settings.NumberShortcuts, delegate(bool v)
		{
			_settings.NumberShortcuts = v;
		}));
		stackPanel.Children.Add(LanguageRow());
		stackPanel.Children.Add(Heading(Loc.T("Glass")));
		stackPanel.Children.Add(GlassPresetRow());
		stackPanel.Children.Add(SliderRow(Loc.T("Glass intensity"), 0.0, 100.0, _settings.GlassIntensity, delegate(double v)
		{
			_settings.GlassIntensity = (int)v;
		}));
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T("Show or hide the Windows taskbar: {0}", _settings.TaskbarHotkey.Replace("+", " + ")),
			Foreground = _subtle,
			FontSize = 12.0,
			Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
			TextWrapping = TextWrapping.Wrap
		});
		base.Content = stackPanel;
		_loading = false;
	}

	private TextBlock Heading(string text)
	{
		return new TextBlock
		{
			Text = text,
			FontSize = 15.0,
			FontWeight = FontWeights.SemiBold,
			Foreground = _text,
			Margin = new Thickness(0.0, 14.0, 0.0, 6.0)
		};
	}

	private CheckBox Check(string text, bool value, Action<bool> set)
	{
		CheckBox box = new CheckBox
		{
			Content = text,
			IsChecked = value,
			Foreground = _text,
			Margin = new Thickness(0.0, 5.0, 0.0, 5.0)
		};
		box.Checked += Changed;
		box.Unchecked += Changed;
		return box;
		void Changed(object? sender, RoutedEventArgs e)
		{
			if (!_loading)
			{
				set(box.IsChecked == true);
				_apply();
			}
		}
	}

	private UIElement SliderRow(string label, double min, double max, double value, Action<double> set)
	{
		Grid obj = new Grid
		{
			Margin = new Thickness(0.0, 5.0, 0.0, 5.0),
			ColumnDefinitions = 
			{
				new ColumnDefinition
				{
					Width = new GridLength(190.0)
				},
				new ColumnDefinition
				{
					Width = new GridLength(1.0, GridUnitType.Star)
				},
				new ColumnDefinition
				{
					Width = new GridLength(40.0)
				}
			}
		};
		TextBlock element = new TextBlock
		{
			Text = label,
			Foreground = _text,
			VerticalAlignment = VerticalAlignment.Center
		};
		Slider slider = new Slider
		{
			Minimum = min,
			Maximum = max,
			Value = Math.Clamp(value, min, max),
			SmallChange = 1.0,
			LargeChange = 8.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		TextBlock number = new TextBlock
		{
			Text = ((int)slider.Value).ToString(),
			Foreground = _subtle,
			TextAlignment = TextAlignment.Right,
			VerticalAlignment = VerticalAlignment.Center
		};
		slider.ValueChanged += delegate(object _, RoutedPropertyChangedEventArgs<double> e)
		{
			number.Text = ((int)Math.Round(e.NewValue)).ToString();
			if (!_loading)
			{
				set(Math.Round(e.NewValue));
				_apply();
			}
		};
		Grid.SetColumn(slider, 1);
		Grid.SetColumn(number, 2);
		obj.Children.Add(element);
		obj.Children.Add(slider);
		obj.Children.Add(number);
		return obj;
	}

	private UIElement LanguageRow()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 8.0, 0.0, 5.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T("Language"),
			Foreground = _text,
			Width = 190.0,
			VerticalAlignment = VerticalAlignment.Center
		});
		string[] obj = new string[3]
		{
			Loc.T("Same as Windows"),
			"English",
			"Türkçe"
		};
		ComboBox combo = new ComboBox
		{
			Width = 210.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		string[] array = obj;
		foreach (string newItem in array)
		{
			combo.Items.Add(newItem);
		}
		combo.SelectedIndex = Math.Max(0, Array.IndexOf(Loc.Languages, _settings.Language ?? ""));
		combo.SelectionChanged += delegate
		{
			if (!_loading && combo.SelectedIndex >= 0)
			{
				_settings.Language = Loc.Languages[combo.SelectedIndex];
				_apply();
			}
		};
		stackPanel.Children.Add(combo);
		return stackPanel;
	}

	private UIElement FolderStackViewRow()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 5.0, 0.0, 5.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T("Folder stack"),
			Foreground = _text,
			Width = 190.0,
			VerticalAlignment = VerticalAlignment.Center
		});
		string[] array = new string[3]
		{
			Loc.T("Grid"),
			Loc.T("Fan"),
			Loc.T("List")
		};
		ComboBox combo = new ComboBox
		{
			Width = 210.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		foreach (string newItem in array)
		{
			combo.Items.Add(newItem);
		}
		string[] values = new string[3] { "grid", "fan", "list" };
		combo.SelectedIndex = Math.Max(0, Array.FindIndex(values, delegate(string s)
		{
			return string.Equals(s, _settings.FolderStackView, StringComparison.OrdinalIgnoreCase);
		}));
		combo.SelectionChanged += delegate
		{
			if (!_loading && combo.SelectedIndex >= 0)
			{
				_settings.FolderStackView = combo.SelectedIndex switch
				{
					0 => "grid",
					1 => "fan",
					_ => "list"
				};
				_apply();
			}
		};
		stackPanel.Children.Add(combo);
		return stackPanel;
	}

	private UIElement DisplayRow()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 5.0, 0.0, 5.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T("Dock display"),
			Foreground = _text,
			Width = 190.0,
			VerticalAlignment = VerticalAlignment.Center
		});
		List<(string Label, string Device)> choices = new List<(string, string)> { (Loc.T("Primary"), "") };
		List<Display> list = Displays.All();
		for (int i = 0; i < list.Count; i++)
		{
			choices.Add((Displays.FriendlyName(list[i], i), list[i].DeviceName));
		}
		if (_settings.Display.Length > 0 && !choices.Any<(string, string)>(((string Label, string Device) c) => string.Equals(c.Device, _settings.Display, StringComparison.OrdinalIgnoreCase)))
		{
			choices.Add((Loc.T("{0} (disconnected)", _settings.Display), _settings.Display));
		}
		ComboBox combo = new ComboBox
		{
			Width = 210.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		foreach (var item2 in choices)
		{
			string item = item2.Label;
			combo.Items.Add(item);
		}
		combo.SelectedIndex = Math.Max(0, choices.FindIndex(((string Label, string Device) c) => string.Equals(c.Device, _settings.Display, StringComparison.OrdinalIgnoreCase)));
		combo.SelectionChanged += delegate
		{
			if (!_loading && combo.SelectedIndex >= 0)
			{
				_settings.Display = choices[combo.SelectedIndex].Device;
				_apply();
			}
		};
		stackPanel.Children.Add(combo);
		return stackPanel;
	}

	private UIElement GlassPresetRow()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 5.0, 0.0, 5.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T("Glass style"),
			Foreground = _text,
			Width = 190.0,
			VerticalAlignment = VerticalAlignment.Center
		});
		ComboBox combo = new ComboBox
		{
			Width = 210.0,
			VerticalAlignment = VerticalAlignment.Center
		};
		string[] array = new string[9]
		{
			Loc.T("Off (acrylic)"),
			"Obsidian",
			"iOS Bubble",
			"Crystal",
			"Hydro",
			"Burgundy",
			"Frosted",
			"Daylight",
			"Feather Eco"
		};
		foreach (string newItem in array)
		{
			combo.Items.Add(newItem);
		}
		string current = _settings.GlassPreset;
		combo.SelectedIndex = Math.Max(0, Array.FindIndex(array, (string s) => string.Equals(s, current, StringComparison.OrdinalIgnoreCase)));
		if (combo.SelectedIndex < 0)
		{
			combo.SelectedIndex = 6;
		}
		combo.SelectionChanged += delegate
		{
			if (!_loading && combo.SelectedIndex >= 0)
			{
				_settings.GlassPreset = combo.SelectedIndex switch
				{
					0 => "off",
					1 => "obsidian",
					2 => "ios26",
					3 => "crown",
					4 => "hydro",
					5 => "burgundy",
					6 => "frosted",
					7 => "daylight",
					_ => "eco"
				};
				_apply();
			}
		};
		stackPanel.Children.Add(combo);
		return stackPanel;
	}

	private UIElement EdgeRow()
	{
		StackPanel stackPanel = new StackPanel
		{
			Orientation = Orientation.Horizontal,
			Margin = new Thickness(0.0, 5.0, 0.0, 5.0)
		};
		stackPanel.Children.Add(new TextBlock
		{
			Text = Loc.T("Position on screen"),
			Foreground = _text,
			Width = 190.0,
			VerticalAlignment = VerticalAlignment.Center
		});
		(string, DockEdge)[] array = new(string, DockEdge)[3]
		{
			(Loc.T("Bottom"), DockEdge.Bottom),
			(Loc.T("Left"), DockEdge.Left),
			(Loc.T("Right"), DockEdge.Right)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, DockEdge) tuple = array[i];
			string item = tuple.Item1;
			DockEdge edge = tuple.Item2;
			RadioButton radioButton = new RadioButton
			{
				Content = item,
				GroupName = "edge",
				IsChecked = (_settings.Edge == edge),
				Foreground = _text,
				Margin = new Thickness(0.0, 0.0, 14.0, 0.0),
				VerticalAlignment = VerticalAlignment.Center
			};
			radioButton.Checked += delegate
			{
				if (!_loading)
				{
					_settings.Edge = edge;
					_apply();
				}
			};
			stackPanel.Children.Add(radioButton);
		}
		return stackPanel;
	}
}
