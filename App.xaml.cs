using System.IO;
using System.Windows;

namespace Cadence;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            try
            {
                var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cadence");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "crash.log"), $"[{DateTime.Now}] {e.Exception}\n\n");
            }
            catch { }
            MessageBox.Show("Something went wrong, sorry about that.\n\n" + e.Exception.Message, "Cadence");
            e.Handled = true;
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        // hidden: generate every course lesson 30 times and dump samples, for testing
        if (e.Args.Length == 2 && e.Args[0] == "--course-selftest")
        {
            var sb = new System.Text.StringBuilder();
            foreach (var l in Course.All)
            {
                try
                {
                    string sample = "";
                    for (int i = 0; i < 30; i++)
                    {
                        var w = Course.Generate(l);
                        if (w.Length == 0 || w.Any(string.IsNullOrEmpty)) throw new Exception("empty word");
                        var allowed = l.Allowed + " ";
                        bool strict = l.Kind is DrillKind.Keys or DrillKind.Words;
                        if (strict && l.Allowed.Length > 0)
                            foreach (var c in string.Join(' ', w))
                                if (!allowed.Contains(c) && !char.IsDigit(c)) throw new Exception($"char '{c}' not taught yet in \"{string.Join(' ', w)}\"");
                        if (i == 0) sample = string.Join(' ', w);
                    }
                    sb.AppendLine($"OK  {l.Number,2} {l.Title}: {sample}");
                }
                catch (Exception ex) { sb.AppendLine($"ERR {l.Number,2} {l.Title}: {ex.Message}"); }
            }
            File.WriteAllText(e.Args[1], sb.ToString());
            Shutdown();
            return;
        }
        base.OnStartup(e);

        // Installed from the Microsoft Store (MSIX): Windows owns install/uninstall, so the app is only the app.
        if (Setup.IsPackaged)
        {
            new MainWindow().Show();
            return;
        }

        var args = e.Args;
        bool Has(string f) => args.Any(a => a.Equals(f, StringComparison.OrdinalIgnoreCase));
        string Val(string f) { int i = Array.FindIndex(args, a => a.Equals(f, StringComparison.OrdinalIgnoreCase)); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        bool quiet = Has("--quiet");

        if (Has("--uninstall"))
        {
            string target = Val("--target");
            string dir = target ?? Setup.InstalledDir() ?? Path.GetDirectoryName(Environment.ProcessPath!);
            bool cleanup = Has("--cleanup-self");
            if (target == null && Setup.NeedsRelocation(dir))
            {
                Setup.Relocate(dir, quiet);   // continue from a temp copy so this exe can be deleted
                Shutdown();
                return;
            }
            if (quiet)
            {
                try { Setup.Uninstall(dir, Has("--delete-data"), null); } catch { }
                if (cleanup) Setup.CleanupSelfOnExit();
                Shutdown();
                return;
            }
            new SetupWindow(true, dir, cleanup).Show();
            return;
        }

        bool isSetup = Has("--install") || Path.GetFileNameWithoutExtension(Environment.ProcessPath ?? "").Contains("setup", StringComparison.OrdinalIgnoreCase);
        if (isSetup)
        {
            if (quiet)
            {
                int code = 0;
                try { Setup.Install(new Setup.Options(Val("--dir") ?? Setup.InstalledDir() ?? Setup.DefaultDir, !Has("--no-desktop"), !Has("--no-start-menu")), null); }
                catch { code = 1; }
                Shutdown(code);
                return;
            }
            new SetupWindow(false).Show();
            return;
        }

        new MainWindow().Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Sound.Dispose();
        base.OnExit(e);
    }
}
