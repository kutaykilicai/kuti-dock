using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;

namespace KutiDock
{
    /// <summary>
    /// 1.7.0 kendi kendine testler (pencere/oyun başlatmaz, çıktı %TEMP%\kutidock-*.txt):
    ///  --tam-ekran-testi : her monitörde "tam ekran pencere var mı" taramasının sonucu (yalnızca okur).
    ///  --arama-testi q1 q2…: dock aramasının uygulama/ayar/dosya sonuçları (Başlat ile karşılaştırma için).
    ///  --menu-testi : Notepad açar; Yapıştır/Tümünü seç/Kopyala/Kes, Hakkında bilgisi ve Dosya konumu çalışıyor mu.
    /// </summary>
    internal static class V170SelfTest
    {
        public const string FullscreenArg = "--tam-ekran-testi", SearchArg = "--arama-testi", MenuArg = "--menu-testi";

        static void Save(string name, StringBuilder sb) { try { File.WriteAllText(Path.Combine(Path.GetTempPath(), name), sb.ToString()); } catch (Exception) { } }

        public static int Fullscreen()
        {
            var sb = new StringBuilder();
            try
            {
                var fg = NativeMethods.GetForegroundWindow();
                sb.AppendLine("on plan: " + (fg == IntPtr.Zero ? "yok" : NativeMethods.GetClassName(fg)));
                foreach (var d in Displays.All())
                {
                    var box = new Box(d.Bounds.Left, d.Bounds.Top, d.Bounds.Right, d.Bounds.Bottom);
                    sb.AppendLine($"{d.DeviceName} {(d.IsPrimary ? "(ana) " : "")}[{box.Left},{box.Top},{box.Right},{box.Bottom}] x{d.Scale:0.00}: tam ekran pencere={ZOrderScan.Covered(box)} {ZOrderScan.Describe(box)}");
                }
            }
            catch (Exception ex) { sb.AppendLine("HATA: " + ex); }
            Save("kutidock-tam-ekran-testi.txt", sb);
            return 0;
        }

        public static async Task<int> Search(string[] args)
        {
            var sb = new StringBuilder();
            var queries = args.Skip(1).ToList();
            if (queries.Count == 0) queries.AddRange(new[] { "ses", "word", "belge", "bluetooth", "hesap" });
            foreach (var q in queries)
            {
                sb.AppendLine($"=== '{q}'");
                try
                {
                    foreach (var h in KutiDock.Tiles.WindowsSearch.Apps(q, 8)) sb.AppendLine($"  UYGULAMA  {h.Name}");
                    foreach (var h in KutiDock.Tiles.WindowsSearch.Settings(q, 6)) sb.AppendLine($"  AYAR      {h.Name}  ({h.Detail})");
                    var files = await KutiDock.Tiles.WindowsSearch.FilesAsync(q, 8);
                    foreach (var h in files) sb.AppendLine($"  {(h.Kind == KutiDock.Core.HitKind.App ? "UYGULAMA*" : "DOSYA    ")} {h.Name}  [{(h.Kind == KutiDock.Core.HitKind.App ? h.Target : h.Detail)}]");
                    if (files.Count == 0) sb.AppendLine("  DOSYA     (dizinde sonuc yok)");
                }
                catch (Exception ex) { sb.AppendLine("  HATA: " + ex.GetType().Name + " " + ex.Message); }
            }
            Save("kutidock-arama-testi.txt", sb);
            return 0;
        }

        public static async Task<int> Menu()
        {
            var sb = new StringBuilder();
            var before = Process.GetProcessesByName("Notepad").Select(p => p.Id).ToHashSet();
            IntPtr note = IntPtr.Zero;
            try
            {
                Process.Start(new ProcessStartInfo("notepad.exe") { UseShellExecute = true })?.Dispose();
                for (int i = 0; i < 80 && note == IntPtr.Zero; i++)
                {
                    await Task.Delay(100);
                    foreach (var h in Native.TaskbarWindows(IntPtr.Zero)) if (NativeMethods.GetClassName(h) == "Notepad") { note = h; break; }
                }
                sb.AppendLine("notepad penceresi: " + (note != IntPtr.Zero));
                if (note != IntPtr.Zero)
                {
                    await Task.Delay(600);
                    var info = MenuCommands.About(note, "Not Defteri");
                    sb.AppendLine("hakkinda: " + string.Join(" | ", info.Lines()));
                    sb.AppendLine("dosya konumu gosterilebilir: " + info.CanReveal(File.Exists));

                    Clipboard.SetText("KUTI-TEST-1");
                    bool paste = await MenuCommands.SendShortcutAsync(note, "Ctrl+V", false);
                    await Task.Delay(300);
                    Clipboard.SetText("bos");
                    bool all = await MenuCommands.SendShortcutAsync(note, "Ctrl+A", false);
                    bool copy = await MenuCommands.SendShortcutAsync(note, "Ctrl+C", false);
                    await Task.Delay(300);
                    string got = ""; try { got = Clipboard.GetText(); } catch (Exception) { }
                    sb.AppendLine($"yapistir={paste} tumunu-sec={all} kopyala={copy} panoda='{got}' -> {(got == "KUTI-TEST-1" ? "GECTI" : "KALDI")}");
                    Clipboard.SetText("bos");
                    bool cut = await MenuCommands.SendShortcutAsync(note, "Ctrl+X", false);
                    await Task.Delay(300);
                    try { got = Clipboard.GetText(); } catch (Exception) { got = ""; }
                    sb.AppendLine($"kes={cut} panoda='{got}' -> {(got == "KUTI-TEST-1" ? "GECTI" : "KALDI")}");
                }
                var tmp = Path.Combine(Path.GetTempPath(), "kutidock-menu-testi.txt.tmp");
                File.WriteAllText(tmp, "x");
                var explorersBefore = Native.TaskbarWindows(IntPtr.Zero).Where(h => NativeMethods.GetClassName(h) == "CabinetWClass").ToHashSet();
                sb.AppendLine("dosya konumu: " + MenuCommands.Reveal(tmp));
                await Task.Delay(1500);
                foreach (var h in Native.TaskbarWindows(IntPtr.Zero).Where(h => NativeMethods.GetClassName(h) == "CabinetWClass" && !explorersBefore.Contains(h)))
                    Native.PostMessage(h, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                try { File.Delete(tmp); } catch (Exception) { }
            }
            catch (Exception ex) { sb.AppendLine("HATA: " + ex); }
            finally
            {
                foreach (var p in Process.GetProcessesByName("Notepad").Where(p => !before.Contains(p.Id))) { try { p.Kill(); } catch (Exception) { } }
            }
            Save("kutidock-menu-testi.txt", sb);
            return 0;
        }
    }
}
