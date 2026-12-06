using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KutiDock.Core;

public sealed class Settings
{
	private static readonly JsonSerializerOptions Opts = new JsonSerializerOptions
	{
		WriteIndented = true,
		Converters = { (JsonConverter)new JsonStringEnumConverter() }
	};

	public DockStyle Style { get; set; }

	public DockEdge Edge { get; set; }

	public bool FullWidth { get; set; }

	public double Scale { get; set; } = 1.0;

	public bool ReserveSpace { get; set; }

	public bool AutoHideWindowsTaskbar { get; set; }

	public bool HideOnFullscreen { get; set; } = true;

	public bool RemoveWindowsTaskbar { get; set; } = true;

	public bool SearchWithEverything { get; set; }

	public string CommandPaletteHotkey { get; set; } = "Alt+Space";

	public bool MacDock { get; set; }

	public bool AutoHideDock { get; set; } = true;

	public bool FollowMouse { get; set; } = true;

	public string GlassPreset { get; set; } = "frosted";

	public int GlassIntensity { get; set; } = 60;

	public bool PrimaryOnly { get; set; }

	public bool Magnification { get; set; } = true;

	public bool Animations { get; set; } = true;

	public List<string> Widgets { get; set; } = new List<string>
	{
		"start", "search", "apps", "ai", "volume", "system", "network", "warp", "buds", "storage",
		"screenshot", "battery", "tray", "clock"
	};

	public int Version { get; set; }

	public string ShareXPath { get; set; } = "";

	public string BudsAddress { get; set; } = "";

	public string BudsName { get; set; } = "";

	public bool BudsAdaptiveExperimental { get; set; }

	public string City { get; set; } = "İstanbul";

	public double Latitude { get; set; } = 41.01;

	public double Longitude { get; set; } = 28.97;

	public ManualLimit GrokBot { get; set; } = new ManualLimit();

	public ManualLimit Cursor { get; set; } = new ManualLimit();

	public bool AlertAiLimit { get; set; } = true;

	public int AiAlertPercent { get; set; } = 85;

	public bool AlertBattery { get; set; } = true;

	public int BatteryAlertPercent { get; set; } = 15;

	public bool QuietHoursEnabled { get; set; } = true;

	public int QuietStartHour { get; set; } = 23;

	public int QuietEndHour { get; set; } = 8;

	public bool Use24Hour { get; set; } = true;

	public static Settings Load(string path)
	{
		try
		{
			if (File.Exists(path))
			{
				return (JsonSerializer.Deserialize<Settings>(File.ReadAllText(path), Opts) ?? new Settings()).Migrate();
			}
		}
		catch (Exception)
		{
		}
		return new Settings().Migrate();
	}

	public Settings Migrate()
	{
		if (Version < 2)
		{
			MigrateWidgets();
		}
		if (Version < 3)
		{
			ReserveSpace = false;
			FullWidth = false;
			Version = 3;
		}
		if (Version < 4)
		{
			if (!Widgets.Contains("search"))
			{
				Widgets.Insert(Widgets.IndexOf("start") + 1, "search");
			}
			Version = 4;
		}
		if (Version < 5)
		{
			if (!Widgets.Contains("warp"))
			{
				int num = Widgets.IndexOf("network");
				int num2 = Widgets.IndexOf("clock");
				Widgets.Insert((num >= 0) ? (num + 1) : ((num2 >= 0) ? num2 : Widgets.Count), "warp");
			}
			if (AutoHideWindowsTaskbar)
			{
				RemoveWindowsTaskbar = true;
			}
			Version = 5;
		}
		if (Version < 6)
		{
			MacDock = true;
			Version = 6;
		}
		if (Version < 7)
		{
			MacDock = false;
			Version = 7;
		}
		if (Version < 8)
		{
			RemoveWindowsTaskbar = true;
			AutoHideDock = true;
			Version = 8;
		}
		if (Version < 9)
		{
			if (!Widgets.Contains("buds"))
			{
				int num3 = Widgets.IndexOf("warp");
				int num4 = Widgets.IndexOf("clock");
				Widgets.Insert((num3 >= 0) ? (num3 + 1) : ((num4 >= 0) ? num4 : Widgets.Count), "buds");
			}
			Version = 9;
		}
		return this;
	}

	private void MigrateWidgets()
	{
		Widgets.RemoveAll(delegate(string w)
		{
			switch (w)
			{
			case "media":
			case "screentime":
			case "calendar":
				return true;
			default:
				return false;
			}
		});
		int num = Widgets.IndexOf("battery");
		if (num < 0)
		{
			num = Widgets.IndexOf("clock");
		}
		if (num < 0)
		{
			num = Widgets.Count;
		}
		string[] array = new string[2] { "screenshot", "storage" };
		foreach (string item in array)
		{
			if (!Widgets.Contains(item))
			{
				Widgets.Insert(num, item);
			}
		}
		Version = 2;
	}

	public void Save(string path)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		string text = path + ".tmp";
		File.WriteAllText(text, JsonSerializer.Serialize(this, Opts));
		File.Move(text, path, overwrite: true);
	}

	public static string Serialize<T>(T value)
	{
		return JsonSerializer.Serialize(value, Opts);
	}

	public static T? Deserialize<T>(string json)
	{
		return JsonSerializer.Deserialize<T>(json, Opts);
	}
}
