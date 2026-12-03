using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using KutiDock.Core;
using KutiDock.Mac.UI;
using KutiDock.Tiles;

namespace KutiDock;

internal static class V180SelfTest
{
	public const string ScreenshotArg = "--ekran-goruntusu-180";

	private static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
	{
		WriteIndented = true,
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
	};

	public static bool IsJsonSearchTest(string[] args)
	{
		if (args != null && args.Length >= 3)
		{
			return args[0] == "--arama-testi";
		}
		return false;
	}

	public static async Task<int> RunSearchJsonAsync(string[] args)
	{
		string query = ((args.Length > 1) ? args[1] : "hdr");
		string outPath = ((args.Length > 2) ? args[2] : Path.Combine(Path.GetTempPath(), "kutidock-arama-testi.json"));
		object offPayload;
		try
		{
			GroupedSearchResult groupedSearchResult = await WindowsSearch.SearchGroupedAsync(query);
			QuickHit bestMatch = groupedSearchResult.BestMatch;
			offPayload = new
			{
				bestMatch = (((object)bestMatch != null) ? FormatHit(bestMatch) : null),
				apps = groupedSearchResult.Apps.Select(FormatHit).ToList(),
				settings = groupedSearchResult.Settings.Select(FormatHit).ToList(),
				documents = groupedSearchResult.Documents.Select(FormatHit).ToList()
			};
		}
		catch (Exception ex)
		{
			offPayload = new
			{
				error = ex.GetType().Name + ": " + ex.Message
			};
		}
		bool startedByTest = false;
		object everythingOn;
		try
		{
			EverythingIniSettings ini = EverythingClient.ReadIniSettings();
			if (!EverythingClient.Running && EverythingLauncher.ExePath != null)
			{
				startedByTest = await EverythingLauncher.EnsureRunning();
			}
			List<SearchHit> list = null;
			bool running = EverythingClient.Running;
			if (running)
			{
				using EverythingClient ev = new EverythingClient();
				list = await ev.SearchExactAsync(query, ini);
			}
			everythingOn = new
			{
				running = running,
				ini = new
				{
					sort = ini.SortRaw,
					sortAscending = ini.SortAscending,
					matchPath = ini.MatchPath,
					matchCase = ini.MatchCase,
					matchWholeWord = ini.MatchWholeWord,
					matchDiacritics = ini.MatchDiacritics,
					sortIpcCode = ini.SortIpcCode,
					searchFlags = ini.SearchFlags
				},
				count = (list?.Count ?? 0),
				results = (from h in (list ?? new List<SearchHit>()).Take(50)
					select new
					{
						name = h.Name,
						folder = h.Folder,
						fullPath = h.FullPath,
						isFolder = h.IsFolder
					}).ToList()
			};
		}
		catch (Exception ex2)
		{
			everythingOn = new
			{
				error = ex2.GetType().Name + ": " + ex2.Message
			};
		}
		finally
		{
			if (startedByTest)
			{
				try
				{
					EverythingLauncher.StopIfStartedByDock();
				}
				catch (Exception)
				{
				}
			}
		}
		try
		{
			string directoryName = Path.GetDirectoryName(Path.GetFullPath(outPath));
			if (!string.IsNullOrEmpty(directoryName))
			{
				Directory.CreateDirectory(directoryName);
			}
			var value = new
			{
				query = query,
				generatedAt = DateTimeOffset.Now,
				everythingOff = offPayload,
				everythingOn = everythingOn
			};
			File.WriteAllText(outPath, JsonSerializer.Serialize(value, JsonOpts));
			return 0;
		}
		catch (Exception)
		{
			return 1;
		}
	}

	private static object FormatHit(QuickHit h)
	{
		return new
		{
			kind = h.Kind.ToString(),
			name = h.Name,
			detail = h.Detail,
			target = h.Target
		};
	}

	public static async Task<int> RunScreenshotsAsync(string[] args)
	{
		string dir = ((args.Length > 1 && !string.IsNullOrWhiteSpace(args[1])) ? args[1] : Path.Combine(Path.GetTempPath(), "kutidock-180"));
		Directory.CreateDirectory(dir);
		List<string> errors = new List<string>();
		try
		{
			SavePng(await CommandPaletteWindow.RenderOffscreenAsync("hdr"), Path.Combine(dir, "komut-paleti.png"));
		}
		catch (Exception ex)
		{
			errors.Add("komut-paleti: " + ex);
		}
		try
		{
			SavePng(await ControlPanelWindow.RenderOffscreenAsync(), Path.Combine(dir, "denetim-merkezi.png"));
		}
		catch (Exception ex2)
		{
			errors.Add("denetim-merkezi: " + ex2);
		}
		try
		{
			SavePng(await SearchPanel.RenderOffscreenAsync("hdr"), Path.Combine(dir, "dock-arama.png"));
		}
		catch (Exception ex3)
		{
			errors.Add("dock-arama: " + ex3);
		}
		if (errors.Count > 0)
		{
			try
			{
				File.WriteAllText(Path.Combine(dir, "hatalar.txt"), string.Join(Environment.NewLine + Environment.NewLine, errors));
			}
			catch (Exception)
			{
			}
			return 1;
		}
		return 0;
	}

	private static void SavePng(BitmapSource bmp, string path)
	{
		PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
		pngBitmapEncoder.Frames.Add(BitmapFrame.Create(bmp));
		using FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
		pngBitmapEncoder.Save(stream);
	}
}
