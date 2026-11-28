// Kuti Dock 1.7.0 (özgün kod, MIT © 2026 Kutay Kılıç): üst çubuk menü komutları, gerçekten çalışan hâlleriyle.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using KutiDock.Core;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

/// <summary>
/// "Hakkında", "Dosya konumunu göster" ve Kes/Kopyala/Yapıştır gibi kısayol komutları. Eskiden: konum yalnızca
/// `explorer /select` ile ve yol bulunamazsa sessizce hiçbir şey yapmadan açılıyordu; kısayollar menü kapandıktan 90 ms
/// sonra pencere öne geçmeden SendInput ile basılıyordu (ağır/büyük pencerelerde tuşlar kayboluyordu). Şimdi:
/// konum SHOpenFolderAndSelectItems ile açılır, olmazsa nedeni "Hakkında" penceresinde yazar; kısayollar pencere gerçekten
/// öne geçtikten sonra (klasik metin kutularına doğrudan WM_CUT/COPY/PASTE) teslim edilir.
/// </summary>
internal static class MenuCommands
{
    // ───────────── Dosya konumu ─────────────

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHParseDisplayName(string name, IntPtr bindingContext, out IntPtr pidl, uint sfgaoIn, out uint sfgaoOut);
    [DllImport("shell32.dll")]
    static extern int SHOpenFolderAndSelectItems(IntPtr pidlFolder, uint cidl, IntPtr[]? apidl, uint flags);
    [DllImport("ole32.dll")]
    static extern void CoTaskMemFree(IntPtr p);

    /// <summary>Dosyayı Gezgin'de seçili açar (klasörse klasörü açar). Açılamazsa false ve neden günlükte.</summary>
    public static bool Reveal(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) { Log.Info("Reveal: no path"); return false; }
        try
        {
            if (Directory.Exists(path))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true })?.Dispose();
                return true;
            }
            if (!File.Exists(path)) { Log.Info($"Reveal: not found {path}"); return false; }
            int hr = SHParseDisplayName(path, IntPtr.Zero, out var pidl, 0, out _);
            if (hr == 0 && pidl != IntPtr.Zero)
            {
                try
                {
                    hr = SHOpenFolderAndSelectItems(pidl, 0, null, 0);
                    if (hr == 0) { Log.Info($"Reveal: selected {path}"); return true; }
                }
                finally { CoTaskMemFree(pidl); }
            }
            Log.Info($"Reveal: shell call failed (0x{hr:X8}), falling back to explorer /select");
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Reveal");
            return false;
        }
    }

    // ───────────── Hakkında ─────────────

    /// <summary>Penceredeki uygulamanın adı, sürümü, yayıncısı ve konumu. Okunamayan alanlar boş kalır; hata fırlatmaz.</summary>
    public static AboutInfo About(IntPtr hwnd, string appName)
    {
        string? exe = null, aumid = null;
        int? pid = null;
        try
        {
            if (hwnd != IntPtr.Zero && IsWindow(hwnd))
            {
                var id = AppIdentity.FromWindow(hwnd, GetClassName(hwnd));
                exe = id.ExePath; aumid = id.Aumid;
                GetWindowThreadProcessId(hwnd, out uint p);
                pid = (int)p;
                // Başlığı/süreci okunamayan yerde: çalışan sürecin ana modülü
                if (exe is null && pid > 0)
                {
                    try { using var proc = Process.GetProcessById(pid.Value); exe = proc.MainModule?.FileName; } catch (Exception) { }
                }
            }
        }
        catch (Exception ex) { Log.Error(ex, "About: identity"); }

        string? version = null, company = null, description = null;
        if (exe is not null && File.Exists(exe))
        {
            try
            {
                var v = FileVersionInfo.GetVersionInfo(exe);
                version = FirstText(v.ProductVersion, v.FileVersion);
                company = FirstText(v.CompanyName);
                description = FirstText(v.FileDescription);
            }
            catch (Exception) { }
        }
        bool elevated = exe is null && pid > 0 && pid != Environment.ProcessId && !CanQuery(pid!.Value);
        return new AboutInfo(AboutInfo.DisplayName(appName, exe, null), version, company, description, exe, aumid, pid, elevated);
    }

    static string? FirstText(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    static bool CanQuery(int pid)
    {
        var h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)pid);
        if (h == IntPtr.Zero) return false;
        CloseHandle(h);
        return true;
    }

    // ───────────── Kısayollar ─────────────

    [StructLayout(LayoutKind.Sequential)]
    struct GUITHREADINFO
    {
        public int cbSize; public uint flags;
        public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public RECT rcCaret;
    }
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO info);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint timeout, out IntPtr result);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);

    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)] struct InputUnion { [FieldOffset(0)] public KEYBDINPUT ki; [FieldOffset(0)] public MOUSEINPUT mi; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public InputUnion u; }
    [DllImport("user32.dll", SetLastError = true)] static extern uint SendInput(uint n, INPUT[] inputs, int size);

    /// <summary>Odaktaki (alt) pencere: hedefin kendi iş parçacığındaki odak, yoksa hedefin kendisi.</summary>
    public static IntPtr FocusedControl(IntPtr top)
    {
        if (top == IntPtr.Zero) return IntPtr.Zero;
        uint tid = GetWindowThreadProcessId(top, out _);
        var info = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
        return GetGUIThreadInfo(tid, ref info) && info.hwndFocus != IntPtr.Zero ? info.hwndFocus : IntPtr.Zero;
    }

    /// <summary>
    /// Kısayolu hedef uygulamaya teslim eder. Önce pencere öne alınır ve gerçekten öne geçene dek (en çok 600 ms) beklenir;
    /// klasik metin kutularında Kes/Kopyala/Yapıştır/Geri al/Tümünü seç doğrudan denetime iletilir; diğerlerinde tuşlar
    /// modifiye tuşlar önce olacak biçimde kısa aralıkla basılır. Başarılıysa true.
    /// </summary>
    public static async Task<bool> SendShortcutAsync(IntPtr target, string? shortcut, bool desktop)
    {
        var vks = Shortcut.VirtualKeys(shortcut);
        if (vks is null) { Log.Info($"Shortcut '{shortcut}': not understood"); return false; }
        IntPtr front = GetForegroundWindow();
        if (!desktop && target != IntPtr.Zero)
        {
            if (!IsWindow(target)) { Log.Info($"Shortcut {shortcut}: target window is gone"); return false; }
            WindowActions.Activate(target);
            int waited = 0;
            while (true)
            {
                front = GetForegroundWindow();
                bool ready = front == target || (front != IntPtr.Zero && GetAncestor(front, GA_ROOTOWNER) == target);
                if (MenuActions.ReadyToSend(ready, waited)) break;
                await Task.Delay(MenuActions.ActivatePollMs);
                waited += MenuActions.ActivatePollMs;
            }
            await Task.Delay(40); // odak denetime yerleşsin
            front = GetForegroundWindow();
        }

        uint message = MenuActions.EditMessage(shortcut);
        if (message != 0)
        {
            var focus = FocusedControl(front != IntPtr.Zero ? front : target);
            string cls = focus != IntPtr.Zero ? GetClassName(focus) : "";
            if (focus != IntPtr.Zero && MenuActions.UnderstandsEditMessages(cls))
            {
                IntPtr w = IntPtr.Zero, l = IntPtr.Zero;
                if (message == MenuActions.EmSetSel) l = new IntPtr(-1);
                bool ok = SendMessageTimeout(focus, message, w, l, 2 /*SMTO_ABORTIFHUNG*/, 800, out _) != IntPtr.Zero;
                Log.Info($"Shortcut {shortcut}: sent to the {cls} control directly ({(ok ? "ok" : "no answer")})");
                if (ok) return true;
            }
        }

        // Modifiye tuşlar (Ctrl/Shift/Alt/Win) önce, asıl tuş en son; her aşama arasında kısa bekleme
        int main = vks.Length - 1;
        for (int i = 0; i < main; i++) { Press(vks[i], false); }
        if (main > 0) await Task.Delay(MenuActions.ModifierGapMs);
        Press(vks[main], false);
        await Task.Delay(MenuActions.ModifierGapMs);
        Press(vks[main], true);
        for (int i = main - 1; i >= 0; i--) Press(vks[i], true);
        Log.Info($"Shortcut {shortcut}: keys sent to {GetClassName(front)}");
        return true;
    }

    static void Press(ushort vk, bool up)
    {
        var input = new INPUT[1];
        input[0] = new INPUT
        {
            type = 1,
            u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = (up ? 2u : 0u) | (Shortcut.Extended(vk) ? 1u : 0u) } },
        };
        SendInput(1, input, Marshal.SizeOf<INPUT>());
    }
}
