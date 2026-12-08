using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Cadence;

/// The custom installer and uninstaller UI. Same design language as the app.
public class SetupWindow : Window
{
    readonly bool uninstall;
    readonly string uninstallDir;
    readonly bool cleanupSelf;
    readonly Border host = new();
    string dir;
    bool desktop = true, startMenu = true, launch = true, deleteData;
    Border barFill;
    TextBlock status;
    bool busy;

    public static ImageSource AppIcon => new BitmapImage(new Uri("pack://application:,,,/Assets/cadence-256.png"));

    public SetupWindow(bool uninstall, string uninstallDir = null, bool cleanupSelf = false)
    {
        this.uninstall = uninstall;
        this.uninstallDir = uninstallDir;
        this.cleanupSelf = cleanupSelf;
        dir = Setup.InstalledDir() ?? Setup.DefaultDir;

        Title = uninstall ? "Uninstall Cadence" : "Cadence Setup";
        Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Assets/cadence.ico"));
        Width = 600; Height = 600;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
        UseLayoutRounding = true;
        SetResourceReference(BackgroundProperty, "BgBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 44, GlassFrameThickness = new Thickness(0), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false });
        SourceInitialized += (_, _) =>
        {
            int round = 2;
            try { DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 33, ref round, sizeof(int)); } catch { }
        };

        var root = new Grid();
        root.Children.Add(host);
        var close = new Button { Style = (Style)Application.Current.FindResource("Icon"), Content = "", FontSize = 10, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 10, 0) };
        WindowChrome.SetIsHitTestVisibleInChrome(close, true);
        close.Click += (_, _) => { if (!busy) Close(); };
        root.Children.Add(close);
        Content = root;

        Closed += (_, _) => { if (cleanupSelf) Setup.CleanupSelfOnExit(); };
        if (uninstall) ShowUninstallConfirm(); else ShowWelcome();
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    // ============================== building blocks ==============================
    void Show(UIElement content)
    {
        host.Child = content;
        if (content is FrameworkElement fe) Ui.FadeIn(fe, 10, 360);
    }

    static StackPanel Column() => new() { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Width = 440 };

    static Image Logo(double size, double opacity = 1) => new()
    {
        Source = AppIcon, Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, Opacity = opacity,
        Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 28, ShadowDepth = 8, Opacity = 0.35 },
    };

    static TextBlock Center(TextBlock t, double top = 0) { t.TextAlignment = TextAlignment.Center; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, top, 0, 0); return t; }

    Button Primary(string text, Action click, string bg = null)
    {
        var b = new Button { Style = (Style)FindResource("Primary"), Content = text, HorizontalAlignment = HorizontalAlignment.Center, MinWidth = 170 };
        if (bg != null) { b.SetResourceReference(BackgroundProperty, bg); b.Foreground = Brushes.White; }
        b.Click += (_, _) => click();
        return b;
    }

    Button Ghost(string text, Action click)
    {
        var b = new Button { Style = (Style)FindResource("Ghost"), Content = text, HorizontalAlignment = HorizontalAlignment.Center, Padding = new Thickness(18, 10, 18, 10) };
        b.Click += (_, _) => click();
        return b;
    }

    FrameworkElement SwitchRow(string label, string sub, bool value, Action<bool> set)
    {
        var g = new Grid { Margin = new Thickness(0, 7, 0, 7) };
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(Ui.Text(label, 14));
        if (sub != null) sp.Children.Add(Ui.Text(sub, 12, "SubBrush"));
        g.Children.Add(sp);
        var t = new ToggleButton { Style = (Style)FindResource("Switch"), IsChecked = value, VerticalAlignment = VerticalAlignment.Center };
        t.Checked += (_, _) => set(true);
        t.Unchecked += (_, _) => set(false);
        Grid.SetColumn(t, 1);
        g.Children.Add(t);
        return g;
    }

    FrameworkElement Bar()
    {
        var g = new Grid { Height = 6, Width = 340, Margin = new Thickness(0, 26, 0, 0) };
        var track = new Border { CornerRadius = new CornerRadius(3) };
        track.SetResourceReference(Border.BackgroundProperty, "Surface2Brush");
        barFill = new Border { CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        barFill.SetResourceReference(Border.BackgroundProperty, uninstall ? "ErrorBrush" : "AccentBrush");
        g.Children.Add(track); g.Children.Add(barFill);
        return g;
    }

    IProgress<(double frac, string what)> Reporter() => new Progress<(double frac, string what)>(p =>
    {
        barFill.BeginAnimation(WidthProperty, new DoubleAnimation(340 * p.frac, TimeSpan.FromMilliseconds(220)) { EasingFunction = Ui.Ease });
        status.Text = p.what;
    });

    // ============================== install ==============================
    void ShowWelcome()
    {
        var col = Column();
        col.Children.Add(Logo(92));
        col.Children.Add(Center(Ui.Text("Cadence", 34, "TextBrush", FontWeights.SemiBold, Ui.Display), 18));
        string installed = Setup.InstalledVersion();
        col.Children.Add(Center(Ui.Text(installed != null
            ? $"Version {installed} is already installed. This will update it to {Setup.Version} — your progress stays put."
            : "Learn to type with all ten fingers, from zero to mastery.", 14.5, "SubBrush"), 4));

        var opts = new StackPanel();
        var loc = new Grid { Margin = new Thickness(0, 2, 0, 9) };
        loc.ColumnDefinitions.Add(new ColumnDefinition());
        loc.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var ls = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        ls.Children.Add(Ui.Text("Install to", 14));
        var path = Ui.Text(dir, 12, "SubBrush");
        path.TextWrapping = TextWrapping.NoWrap; path.TextTrimming = TextTrimming.CharacterEllipsis; path.ToolTip = dir;
        ls.Children.Add(path);
        loc.Children.Add(ls);
        var change = Ghost("Change", () =>
        {
            var dlg = new Microsoft.Win32.OpenFolderDialog { Title = "Choose where to install Cadence", InitialDirectory = Directory.Exists(dir) ? dir : Path.GetDirectoryName(dir) };
            if (dlg.ShowDialog(this) == true)
            {
                var picked = dlg.FolderName;
                // always keep Cadence in its own folder
                dir = Path.GetFileName(picked.TrimEnd('\\')).Equals("Cadence", StringComparison.OrdinalIgnoreCase) ? picked : Path.Combine(picked, "Cadence");
                path.Text = dir; path.ToolTip = dir;
            }
        });
        change.Padding = new Thickness(14, 7, 14, 7);
        change.Margin = new Thickness(12, 0, 0, 0);
        change.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(change, 1);
        loc.Children.Add(change);
        opts.Children.Add(loc);
        opts.Children.Add(Ui.Hairline(new Thickness(0, 2, 0, 2)));
        opts.Children.Add(SwitchRow("Desktop shortcut", null, desktop, v => desktop = v));
        opts.Children.Add(SwitchRow("Start menu", "with an Uninstall shortcut", startMenu, v => startMenu = v));
        opts.Children.Add(SwitchRow("Open Cadence when done", null, launch, v => launch = v));
        var card = Ui.Card(opts, new Thickness(20, 12, 20, 12), 16);
        card.Margin = new Thickness(0, 26, 0, 0);
        col.Children.Add(card);

        var go = Primary(installed != null ? "Update" : "Install", DoInstall);
        go.Margin = new Thickness(0, 24, 0, 0);
        col.Children.Add(go);
        long mb = new FileInfo(Environment.ProcessPath!).Length / (1024 * 1024);
        col.Children.Add(Center(Ui.Text($"version {Setup.Version}  ·  {mb} MB  ·  no admin rights needed", 11.5, "SubBrush"), 12));
        Show(col);
    }

    async void DoInstall()
    {
        busy = true;
        var col = Column();
        col.Children.Add(Logo(80));
        col.Children.Add(Center(Ui.Text("Installing Cadence", 24, "TextBrush", FontWeights.SemiBold, Ui.Display), 20));
        col.Children.Add(Bar());
        status = Center(Ui.Text("Getting ready", 13, "SubBrush"), 12);
        col.Children.Add(status);
        Show(col);

        var o = new Setup.Options(dir, desktop, startMenu);
        var rep = Reporter();
        try
        {
            await Task.Run(() => Setup.Install(o, rep));
            await Task.Delay(350);
            busy = false;
            ShowInstalled();
        }
        catch (Exception ex) { busy = false; ShowError("Cadence couldn't be installed.", ex.Message); }
    }

    void ShowInstalled()
    {
        var col = Column();
        col.Children.Add(Logo(92));
        col.Children.Add(Center(Ui.Text("You're all set.", 30, "TextBrush", FontWeights.SemiBold, Ui.Display), 20));
        col.Children.Add(Center(Ui.Text("Cadence is installed. Lesson one takes about five minutes.", 14.5, "SubBrush"), 6));
        var open = Primary("Open Cadence", () => { Start(Path.Combine(dir, "Cadence.exe")); Close(); });
        open.Margin = new Thickness(0, 30, 0, 0);
        col.Children.Add(open);
        var done = Ghost("Close", Close);
        done.Margin = new Thickness(0, 10, 0, 0);
        col.Children.Add(done);
        Show(col);
        if (launch) { Start(Path.Combine(dir, "Cadence.exe")); Close(); }
    }

    static void Start(string exe)
    {
        try { Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) }); } catch { }
    }

    // ============================== uninstall ==============================
    void ShowUninstallConfirm()
    {
        var col = Column();
        col.Children.Add(Logo(92, 0.9));
        col.Children.Add(Center(Ui.Text("Uninstall Cadence?", 30, "TextBrush", FontWeights.SemiBold, Ui.Display), 20));
        col.Children.Add(Center(Ui.Text("This removes the app and its shortcuts from this PC.", 14.5, "SubBrush"), 6));

        var opts = new StackPanel();
        opts.Children.Add(SwitchRow("Also delete my progress", "streak, stars, stats and settings", deleteData, v => deleteData = v));
        var card = Ui.Card(opts, new Thickness(20, 10, 20, 10), 16);
        card.Margin = new Thickness(0, 28, 0, 0);
        col.Children.Add(card);
        col.Children.Add(Center(Ui.Text("Keep it off and everything will be waiting if you come back.", 12, "SubBrush"), 10));

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 26, 0, 0) };
        var keep = Ghost("Keep Cadence", Close);
        keep.Margin = new Thickness(0, 0, 10, 0);
        keep.Padding = new Thickness(22, 12, 22, 12);
        row.Children.Add(keep);
        row.Children.Add(Primary("Uninstall", DoUninstall, "ErrorBrush"));
        col.Children.Add(row);
        Show(col);
    }

    async void DoUninstall()
    {
        busy = true;
        var col = Column();
        col.Children.Add(Logo(80, 0.9));
        col.Children.Add(Center(Ui.Text("Removing Cadence", 24, "TextBrush", FontWeights.SemiBold, Ui.Display), 20));
        col.Children.Add(Bar());
        status = Center(Ui.Text("Getting ready", 13, "SubBrush"), 12);
        col.Children.Add(status);
        Show(col);
        var rep = Reporter();
        bool del = deleteData;
        string target = uninstallDir ?? Setup.InstalledDir() ?? Path.GetDirectoryName(Environment.ProcessPath!);
        try
        {
            await Task.Run(() => Setup.Uninstall(target, del, rep));
            await Task.Delay(350);
            busy = false;
            var done = Column();
            done.Children.Add(Logo(80, 0.5));
            done.Children.Add(Center(Ui.Text("Cadence has been removed.", 26, "TextBrush", FontWeights.SemiBold, Ui.Display), 20));
            done.Children.Add(Center(Ui.Text(del ? "Your progress was deleted too. Thanks for typing with us." : "Your progress is still saved, in case you come back. Thanks for typing with us.", 14.5, "SubBrush"), 6));
            var close = Primary("Close", Close);
            close.Margin = new Thickness(0, 30, 0, 0);
            done.Children.Add(close);
            Show(done);
        }
        catch (Exception ex) { busy = false; ShowError("Cadence couldn't be fully removed.", ex.Message); }
    }

    void ShowError(string title, string detail)
    {
        var col = Column();
        col.Children.Add(Logo(80, 0.6));
        col.Children.Add(Center(Ui.Text(title, 24, "TextBrush", FontWeights.SemiBold, Ui.Display), 20));
        col.Children.Add(Center(Ui.Text(detail, 13.5, "SubBrush"), 8));
        var close = Primary("Close", Close);
        close.Margin = new Thickness(0, 28, 0, 0);
        col.Children.Add(close);
        Show(col);
    }
}
