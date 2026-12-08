using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace Cadence;

/// Per-user install, no admin rights: copies the single Cadence.exe into
/// %LocalAppData%\Programs\Cadence, adds shortcuts and an "Installed apps" entry.
public static class Setup
{
    public const string AppName = "Cadence";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Cadence";

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, System.Text.StringBuilder name);

    /// True when running from an MSIX package (e.g. installed from the Microsoft Store).
    public static bool IsPackaged
    {
        get
        {
            try { int len = 0; return GetCurrentPackageFullName(ref len, null) != 15700; } // 15700 = APPMODEL_ERROR_NO_PACKAGE
            catch { return false; }
        }
    }

    public static string Version => typeof(Setup).Assembly.GetName().Version?.ToString(3) ?? "1.0.0";
    public static string DefaultDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName);
    static string StartMenuDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName);
    static string DesktopLink => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");

    /// Where Cadence is installed right now, or null.
    public static string InstalledDir()
    {
        using var k = Registry.CurrentUser.OpenSubKey(UninstallKey);
        var dir = k?.GetValue("InstallLocation") as string;
        return dir != null && File.Exists(Path.Combine(dir, "Cadence.exe")) ? dir : null;
    }

    public static string InstalledVersion()
    {
        using var k = Registry.CurrentUser.OpenSubKey(UninstallKey);
        return k?.GetValue("DisplayVersion") as string;
    }

    public record Options(string Dir, bool Desktop, bool StartMenu);

    // ============================== install ==============================
    public static void Install(Options o, IProgress<(double frac, string what)> progress)
    {
        progress?.Report((0.02, "Getting ready"));
        Directory.CreateDirectory(o.Dir);
        string target = Path.Combine(o.Dir, "Cadence.exe");
        StopRunning(o.Dir);

        // copy ourselves — the setup is the app
        string self = Environment.ProcessPath!;
        if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
        {
            string tmp = target + ".new";
            using (var src = File.OpenRead(self))
            using (var dst = File.Create(tmp))
            {
                var buf = new byte[1 << 20];
                long total = src.Length, done = 0;
                int n;
                while ((n = src.Read(buf, 0, buf.Length)) > 0)
                {
                    dst.Write(buf, 0, n);
                    done += n;
                    progress?.Report((0.05 + 0.75 * done / total, "Copying Cadence"));
                }
            }
            Retry(() => File.Move(tmp, target, true));
        }

        progress?.Report((0.84, "Creating shortcuts"));
        if (o.StartMenu)
        {
            Directory.CreateDirectory(StartMenuDir);
            Shortcut(Path.Combine(StartMenuDir, "Cadence.lnk"), target, "", "Learn to type with ten fingers");
            Shortcut(Path.Combine(StartMenuDir, "Uninstall Cadence.lnk"), target, "--uninstall", "Remove Cadence from this PC");
        }
        else TryDeleteDir(StartMenuDir);
        if (o.Desktop) Shortcut(DesktopLink, target, "", "Learn to type with ten fingers");
        else TryDelete(DesktopLink);

        progress?.Report((0.94, "Registering with Windows"));
        using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
        {
            k.SetValue("DisplayName", AppName);
            k.SetValue("DisplayVersion", Version);
            k.SetValue("Publisher", "Cadence");
            k.SetValue("DisplayIcon", $"\"{target}\",0");
            k.SetValue("InstallLocation", o.Dir);
            k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            k.SetValue("UninstallString", $"\"{target}\" --uninstall");
            k.SetValue("QuietUninstallString", $"\"{target}\" --uninstall --quiet");
            k.SetValue("EstimatedSize", (int)(new FileInfo(target).Length / 1024), RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        progress?.Report((1, "Done"));
    }

    // ============================== uninstall ==============================
    /// An exe can't delete itself, so the uninstaller first copies itself to %TEMP% and continues from there.
    public static bool NeedsRelocation(string dir) =>
        Path.GetDirectoryName(Path.GetFullPath(Environment.ProcessPath!))!.TrimEnd('\\')
            .Equals(Path.GetFullPath(dir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    public static void Relocate(string dir, bool quiet)
    {
        string tmp = Path.Combine(Path.GetTempPath(), $"Cadence-Uninstall-{Guid.NewGuid():N}.exe");
        File.Copy(Environment.ProcessPath!, tmp);
        Process.Start(new ProcessStartInfo(tmp, $"--uninstall --target \"{dir}\"" + (quiet ? " --quiet" : "") + " --cleanup-self")
        {
            UseShellExecute = false,
            WorkingDirectory = Path.GetTempPath(),
        });
    }

    public static void Uninstall(string dir, bool deleteData, IProgress<(double frac, string what)> progress)
    {
        progress?.Report((0.1, "Closing Cadence"));
        StopRunning(dir);
        progress?.Report((0.3, "Removing shortcuts"));
        TryDelete(DesktopLink);
        TryDeleteDir(StartMenuDir);
        progress?.Report((0.5, "Removing the app"));
        // only our own files — never a recursive delete of a folder the user may have chosen
        foreach (var f in new[] { "Cadence.exe", "Cadence.exe.new" })
        {
            var path = Path.Combine(dir, f);
            Retry(() => { if (File.Exists(path)) File.Delete(path); });
        }
        try { if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch { }
        progress?.Report((0.8, "Unregistering"));
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        if (deleteData)
        {
            progress?.Report((0.9, "Deleting your progress"));
            TryDeleteDir(UserProgress.Dir);
        }
        progress?.Report((1, "Done"));
    }

    /// Delete the temporary uninstaller copy a moment after we exit.
    public static void CleanupSelfOnExit()
    {
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/c ping 127.0.0.1 -n 3 > nul & del /f /q \"{Environment.ProcessPath}\"")
            {
                CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden,
            });
        }
        catch { }
    }

    // ============================== helpers ==============================
    static void StopRunning(string dir)
    {
        int me = Environment.ProcessId;
        foreach (var p in Process.GetProcessesByName("Cadence"))
        {
            try
            {
                if (p.Id == me) continue;
                var path = p.MainModule?.FileName;
                if (path != null && Path.GetDirectoryName(path)!.Equals(dir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    p.CloseMainWindow();
                    if (!p.WaitForExit(2500)) p.Kill();
                    p.WaitForExit(3000);
                }
            }
            catch { }
        }
    }

    static void Shortcut(string lnk, string target, string args, string desc)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell");
        dynamic shell = Activator.CreateInstance(t!)!;
        try
        {
            dynamic s = shell.CreateShortcut(lnk);
            s.TargetPath = target;
            s.Arguments = args;
            s.WorkingDirectory = Path.GetDirectoryName(target);
            s.Description = desc;
            s.IconLocation = target + ",0";
            s.Save();
        }
        finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
    }

    static void Retry(Action a)
    {
        for (int i = 0; ; i++)
        {
            try { a(); return; }
            catch (Exception) when (i < 12) { Thread.Sleep(250); }
        }
    }

    static void TryDelete(string f) { try { if (File.Exists(f)) File.Delete(f); } catch { } }
    static void TryDeleteDir(string d) { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { } }
}
