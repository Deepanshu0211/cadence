using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Shapes = System.Windows.Shapes;

namespace Cadence;

public partial class MainWindow
{
    static readonly string[] Fonts = { "Cascadia Mono", "Consolas", "Segoe UI Variable Text", "Georgia", "Lucida Console" };

    // =====================================================================
    // Shared pickers (used by Settings and onboarding)
    // =====================================================================
    static Brush Solid(string hex) { var b = new SolidColorBrush(Theme.C(hex)); b.Freeze(); return b; }

    WrapPanel ThemeCards(Action after)
    {
        var wrap = new WrapPanel();
        foreach (var t in Theme.Themes)
        {
            bool sel = t.Name == P.Theme;
            var line1 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            line1.Children.Add(new Border { Width = 38, Height = 6, CornerRadius = new CornerRadius(3), Background = Solid(t.Text) });
            var caret = new Border { Width = 2.5, Height = 13, CornerRadius = new CornerRadius(1), Margin = new Thickness(4, -3, 4, -4) };
            caret.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
            line1.Children.Add(caret);
            line1.Children.Add(new Border { Width = 30, Height = 6, CornerRadius = new CornerRadius(3), Background = Solid(t.Sub) });
            var lines = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            lines.Children.Add(line1);
            lines.Children.Add(new Border { Width = 84, Height = 6, CornerRadius = new CornerRadius(3), Background = Solid(t.Sub), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 8) });
            lines.Children.Add(new Border { Width = 56, Height = 6, CornerRadius = new CornerRadius(3), Background = Solid(t.Sub), HorizontalAlignment = HorizontalAlignment.Left });
            var preview = new Border
            {
                Width = 132, Height = 84, CornerRadius = new CornerRadius(14), Background = Solid(t.Bg),
                Padding = new Thickness(16, 0, 16, 0), Child = lines,
                BorderThickness = new Thickness(sel ? 2.5 : 1),
            };
            if (sel) preview.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
            else preview.BorderBrush = Solid(t.Hairline);
            var label = Ui.Text(t.Name, 12.5, sel ? "TextBrush" : "SubBrush", sel ? FontWeights.SemiBold : FontWeights.Normal);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.Margin = new Thickness(0, 8, 0, 0);
            var sp = new StackPanel(); sp.Children.Add(preview); sp.Children.Add(label);
            var b = new Button { Style = (Style)FindResource("Plain"), Content = sp, Margin = new Thickness(0, 0, 14, 12) };
            b.Click += (_, _) => { P.Theme = t.Name; Theme.Apply(P.Theme, P.Accent); P.Save(); Sound.Play(Snd.Tick); after(); };
            wrap.Children.Add(b);
        }
        return wrap;
    }

    WrapPanel AccentSwatches(Action after)
    {
        var wrap = new WrapPanel();
        foreach (var (name, hex) in Theme.Accents)
        {
            bool sel = name == P.Accent;
            var dot = new Shapes.Ellipse { Width = 26, Height = 26, Fill = Solid(hex) };
            var ring = new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(3), BorderThickness = new Thickness(2), Child = dot };
            if (sel) ring.SetResourceReference(Border.BorderBrushProperty, "TextBrush");
            else ring.BorderBrush = Brushes.Transparent;
            var b = new Button { Style = (Style)FindResource("Plain"), Content = ring, Margin = new Thickness(0, 0, 6, 6), ToolTip = name };
            b.Click += (_, _) => { P.Accent = name; Theme.Apply(P.Theme, P.Accent); P.Save(); Sound.Play(Snd.Tick); after(); };
            wrap.Children.Add(b);
        }
        return wrap;
    }

    WrapPanel SoundCards(Action after, double width = 214)
    {
        var wrap = new WrapPanel();
        foreach (var (name, blurb) in Sound.Packs)
        {
            bool sel = name == P.SoundPack;
            var sp = new StackPanel();
            sp.Children.Add(Ui.Text(name, 15, "TextBrush", FontWeights.SemiBold));
            var bl = Ui.Text(blurb, 12.5, "SubBrush"); bl.Margin = new Thickness(0, 3, 0, 0);
            sp.Children.Add(bl);
            var card = new Border
            {
                Width = width, MinHeight = 74, CornerRadius = new CornerRadius(14), Padding = new Thickness(16, 13, 16, 13),
                Child = sp, BorderThickness = new Thickness(sel ? 2 : 1),
            };
            card.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
            card.SetResourceReference(Border.BorderBrushProperty, sel ? "AccentBrush" : "HairlineBrush");
            var b = new Button { Style = (Style)FindResource("Plain"), Content = card, Margin = new Thickness(0, 0, 10, 10) };
            b.Click += (_, _) => { P.SoundPack = name; Sound.SetPack(name); P.Save(); Demo(); after(); };
            wrap.Children.Add(b);
        }
        return wrap;
    }

    void Demo()
    {
        var seq = new[] { Snd.Key, Snd.Key, Snd.Key, Snd.Space, Snd.Key, Snd.Key, Snd.Key, Snd.Key, Snd.Space };
        int i = 0;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(95) };
        t.Tick += (_, _) => { if (i >= seq.Length) { t.Stop(); return; } Sound.Play(seq[i++]); };
        t.Start();
    }

    // =====================================================================
    // Settings — grouped inset lists
    // =====================================================================
    Border Group(params UIElement[] rows)
    {
        var sp = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            if (i > 0) sp.Children.Add(Ui.Hairline(new Thickness(18, 0, 0, 0)));
            sp.Children.Add(rows[i]);
        }
        return Ui.Card(sp, new Thickness(0), 16);
    }

    static UIElement Row(string title, string sub, UIElement control)
    {
        var g = new Grid { Margin = new Thickness(18, 13, 16, 13) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 0) };
        left.Children.Add(Ui.Text(title, 14.5));
        if (sub != null) { var s = Ui.Text(sub, 12.5, "SubBrush"); s.Margin = new Thickness(0, 2, 0, 0); left.Children.Add(s); }
        g.Children.Add(left);
        if (control is FrameworkElement fe) { fe.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(fe, 1); g.Children.Add(fe); }
        return g;
    }

    static UIElement Block(string title, string sub, UIElement content)
    {
        var sp = new StackPanel { Margin = new Thickness(18, 14, 16, 12) };
        sp.Children.Add(Ui.Text(title, 14.5));
        if (sub != null) { var s = Ui.Text(sub, 12.5, "SubBrush"); s.Margin = new Thickness(0, 2, 0, 0); sp.Children.Add(s); }
        if (content is FrameworkElement fe) fe.Margin = new Thickness(0, 14, 0, 0);
        sp.Children.Add(content);
        return sp;
    }

    ToggleButton Switch(bool value, Action<bool> set)
    {
        var t = new ToggleButton { Style = (Style)FindResource("Switch"), IsChecked = value };
        t.Click += (_, _) => { set(t.IsChecked == true); Sound.Play(Snd.Tick); P.Save(); AfterSettingChange(rebuild: false); };
        return t;
    }

    UIElement Segmented(string[] options, string current, Action<string> pick, bool fontPreview = false)
    {
        var track = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(2) };
        track.SetResourceReference(Border.BackgroundProperty, "Surface2Brush");
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var o in options)
        {
            bool sel = o == current;
            var tb = Ui.Text(fontPreview ? o.Replace(" Variable Text", "") : o, 12.5, sel ? "TextBrush" : "SubBrush", sel ? FontWeights.SemiBold : FontWeights.Normal);
            tb.TextWrapping = TextWrapping.NoWrap;
            if (fontPreview) tb.FontFamily = new FontFamily(o);
            var seg = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(11, 5, 11, 5), Child = tb };
            if (sel)
            {
                seg.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                seg.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Opacity = 0.12 };
            }
            var b = new Button { Style = (Style)FindResource("Plain"), Content = seg };
            b.Click += (_, _) => { pick(o); Sound.Play(Snd.Tick); P.Save(); AfterSettingChange(rebuild: true); };
            sp.Children.Add(b);
        }
        track.Child = sp;
        return track;
    }

    UIElement SliderRow(double min, double max, double value, Func<double, string> fmt, Action<double> set, bool tickSound = false)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        var label = Ui.Text(fmt(value), 13, "SubBrush");
        label.Width = 64; label.TextAlignment = TextAlignment.Right; label.Margin = new Thickness(0, 0, 12, 0);
        label.VerticalAlignment = VerticalAlignment.Center;
        var s = new Slider { Style = (Style)FindResource("Thin"), Minimum = min, Maximum = max, Value = value, Width = 220, IsSnapToTickEnabled = true, TickFrequency = 1 };
        DateTime lastTick = DateTime.MinValue;
        s.ValueChanged += (_, e) =>
        {
            label.Text = fmt(e.NewValue);
            set(e.NewValue);
            if (tickSound && (DateTime.Now - lastTick).TotalMilliseconds > 70) { Sound.Play(Snd.Key); lastTick = DateTime.Now; }
        };
        s.PreviewMouseUp += (_, _) => { P.Save(); AfterSettingChange(rebuild: false); };
        sp.Children.Add(label); sp.Children.Add(s);
        return sp;
    }

    void AfterSettingChange(bool rebuild)
    {
        Sound.Volume = (float)P.Volume;
        Sound.ErrorSound = P.ErrorSound;
        Sound.UiSounds = P.UiSounds;
        ApplyTypingPrefs();
        UpdateHeader();
        if (page == Page.Settings && rebuild) RebuildSettingsKeepScroll();
    }

    void RebuildSettingsKeepScroll()
    {
        double off = SettingsPage.VerticalOffset;
        BuildSettings();
        Dispatcher.BeginInvoke(() => SettingsPage.ScrollToVerticalOffset(off), DispatcherPriority.Loaded);
    }

    void BuildSettings()
    {
        var body = SettingsBody;
        body.Children.Clear();

        var title = Ui.Text("Settings", 34, "TextBrush", FontWeights.SemiBold, Ui.Display);
        title.Margin = new Thickness(4, 6, 0, 0);
        body.Children.Add(title);
        var tsub = Ui.Text("Everything here saves the moment you touch it.", 14, "SubBrush");
        tsub.Margin = new Thickness(4, 4, 0, 0);
        body.Children.Add(tsub);

        // ---- profile ----
        body.Children.Add(Ui.SectionTitle("PROFILE"));
        var name = new TextBox { Style = (Style)FindResource("Field"), Text = P.Name, Width = 220 };
        name.TextChanged += (_, _) => { P.Name = name.Text.Trim(); P.Save(); };
        body.Children.Add(Group(
            Row("Your name", "Used for greetings and your shareable results.", name),
            Row("Daily goal", "Minutes of practice that close your ring.", Segmented(new[] { "5", "10", "15", "30", "60" }, P.DailyGoalMin.ToString(), v => P.DailyGoalMin = int.Parse(v)))));

        // ---- appearance ----
        body.Children.Add(Ui.SectionTitle("APPEARANCE"));
        body.Children.Add(Group(
            Block("Theme", null, ThemeCards(RebuildSettingsKeepScroll)),
            Block("Accent colour", "Tints the caret, rings, charts and highlights.", AccentSwatches(RebuildSettingsKeepScroll)),
            Row("Typing font", null, Segmented(Fonts, P.Font, v => P.Font = v, fontPreview: true)),
            Row("Text size", null, SliderRow(20, 44, P.FontSize, v => $"{v:0} pt", v => P.FontSize = v)),
            Row("Caret", null, Segmented(new[] { "line", "block", "underline" }, P.Caret, v => P.Caret = v)),
            Row("Smooth caret", "The caret glides between letters instead of jumping.", Switch(P.SmoothCaret, v => P.SmoothCaret = v))));

        // ---- sound ----
        body.Children.Add(Ui.SectionTitle("SOUND"));
        body.Children.Add(Group(
            Block("Switch sound", "Synthesized in real time — no recordings, no samples.", SoundCards(RebuildSettingsKeepScroll, 216)),
            Row("Volume", null, SliderRow(0, 100, P.Volume * 100, v => $"{v:0}%", v => { P.Volume = v / 100; Sound.Volume = (float)P.Volume; }, tickSound: true)),
            Row("Error sound", "A soft thud when you miss.", Switch(P.ErrorSound, v => P.ErrorSound = v)),
            Row("Interface sounds", "Little ticks, chimes and fanfares.", Switch(P.UiSounds, v => P.UiSounds = v))));

        // ---- typing ----
        body.Children.Add(Ui.SectionTitle("TYPING"));
        body.Children.Add(Group(
            Row("Focus mode", "Everything fades away while you type.", Switch(P.FocusMode, v => P.FocusMode = v)),
            Row("Live speed", "Show your wpm while typing.", Switch(P.LiveWpm, v => P.LiveWpm = v)),
            Row("Keyboard in Type", "Show the on-screen keyboard in tests too.", Switch(P.KeyboardInType, v => P.KeyboardInType = v)),
            Row("Finger hints", "Colour stripes and a note telling you which finger to use.", Switch(P.FingerHints, v => P.FingerHints = v)),
            Row("Stop on error", "In tests, you can't move on until the right key is pressed.", Switch(P.StopOnErrorType, v => P.StopOnErrorType = v))));

        // ---- learning ----
        body.Children.Add(Ui.SectionTitle("LEARNING"));
        body.Children.Add(Group(
            Row("Mastery speed", "How fast a key must be before the next one unlocks.", SliderRow(15, 60, P.LearnTargetWpm, v => $"{v:0} wpm", v => P.LearnTargetWpm = v))));

        // ---- data ----
        body.Children.Add(Ui.SectionTitle("DATA"));
        var export = new Button { Style = (Style)FindResource("Ghost"), Content = "Export…" };
        export.Click += (_, _) =>
        {
            var dlg = new Microsoft.Win32.SaveFileDialog { FileName = "cadence-progress.json", Filter = "JSON|*.json" };
            if (dlg.ShowDialog(this) == true) { File.WriteAllText(dlg.FileName, P.Export()); ShowToast("Exported", Path.GetFileName(dlg.FileName)); }
        };
        var reset = new Button { Style = (Style)FindResource("Ghost"), Content = "Reset…" };
        reset.SetResourceReference(ForegroundProperty, "ErrorBrush");
        bool armed = false;
        reset.Click += (_, _) =>
        {
            if (!armed)
            {
                armed = true; reset.Content = "Tap again to erase";
                var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
                t.Tick += (_, _) => { t.Stop(); armed = false; reset.Content = "Reset…"; };
                t.Start();
                return;
            }
            var keepName = P.Name;
            P = new UserProgress { Name = keepName, Onboarded = true, Theme = P.Theme, Accent = P.Accent, SoundPack = P.SoundPack };
            P.Save();
            ShowToast("Fresh start", "all progress erased");
            UpdateHeader();
            RebuildSettingsKeepScroll();
        };
        body.Children.Add(Group(
            Row("Export progress", "Save everything as a JSON file.", export),
            Row("Erase all progress", "Stats, levels and achievements. Can't be undone.", reset)));

        // ---- about ----
        body.Children.Add(Ui.SectionTitle("ABOUT"));
        var about = new StackPanel { Orientation = Orientation.Horizontal };
        var logo = new Grid { Width = 44, Height = 44, Margin = new Thickness(0, 0, 16, 0) };
        var cap = new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(2.5) };
        cap.SetResourceReference(Border.BorderBrushProperty, "TextBrush");
        var bump = new Border { Width = 16, Height = 3.5, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 10) };
        bump.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
        logo.Children.Add(cap); logo.Children.Add(bump);
        about.Children.Add(logo);
        var at = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        at.Children.Add(Ui.Text("cadence 1.0", 16, "TextBrush", FontWeights.SemiBold));
        at.Children.Add(Ui.Text("A small typing studio, built with an unreasonable amount of care.", 13, "SubBrush"));
        about.Children.Add(at);
        body.Children.Add(Ui.Card(about));
    }

    // =====================================================================
    // Progress
    // =====================================================================
    void BuildProgress()
    {
        var body = ProgressBody;
        body.Children.Clear();
        var (lvl, into, need) = P.LevelInfo();

        // header
        var head = new Grid { Margin = new Thickness(4, 6, 0, 0) };
        head.ColumnDefinitions.Add(new ColumnDefinition());
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var who = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        who.Children.Add(Ui.Text(string.IsNullOrWhiteSpace(P.Name) ? "You" : P.Name, 40, "TextBrush", FontWeights.SemiBold, Ui.Display));
        var since = Ui.Text($"typing since {P.Joined:MMMM yyyy}  ·  {UserProgress.RankName(lvl)}", 14, "SubBrush");
        since.Margin = new Thickness(2, 2, 0, 14);
        who.Children.Add(since);
        var bar = new Grid { Width = 320, Height = 6, HorizontalAlignment = HorizontalAlignment.Left };
        var tr = new Border { CornerRadius = new CornerRadius(3) }; tr.SetResourceReference(Border.BackgroundProperty, "Surface2Brush");
        var fill = new Border { CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        fill.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
        bar.Children.Add(tr); bar.Children.Add(fill);
        fill.BeginAnimation(WidthProperty, new DoubleAnimation(0, 320.0 * into / need, TimeSpan.FromMilliseconds(900)) { EasingFunction = Ui.Ease, BeginTime = TimeSpan.FromMilliseconds(150) });
        who.Children.Add(bar);
        var lv = Ui.Text($"level {lvl}  ·  {into} / {need} xp to {UserProgress.RankName(lvl + 1)}", 12.5, "SubBrush");
        lv.Margin = new Thickness(0, 8, 0, 0);
        who.Children.Add(lv);
        head.Children.Add(who);

        double today = P.TodayMinutes;
        var ring = new Grid { Width = 132, Height = 132 };
        var rt = new Shapes.Ellipse { StrokeThickness = 13 }; rt.SetResourceReference(Shapes.Shape.StrokeProperty, "Surface2Brush");
        var ra = new Shapes.Path { StrokeThickness = 13, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
        ra.SetResourceReference(Shapes.Shape.StrokeProperty, "AccentBrush");
        Ui.SetRing(ra, today / P.DailyGoalMin, 132, 13);
        var rc = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var big = Ui.Text($"{today:0}", 32, "TextBrush", FontWeights.SemiBold, Ui.Display); big.HorizontalAlignment = HorizontalAlignment.Center;
        var small = Ui.Text($"of {P.DailyGoalMin} min", 12, "SubBrush"); small.HorizontalAlignment = HorizontalAlignment.Center;
        rc.Children.Add(big); rc.Children.Add(small);
        ring.Children.Add(rt); ring.Children.Add(ra); ring.Children.Add(rc);
        Grid.SetColumn(ring, 1);
        head.Children.Add(ring);
        body.Children.Add(head);

        // tiles
        var recent = P.History.TakeLast(10).ToList();
        var tests = P.History.Where(h => h.Mode == "Type").ToList();
        var t = TimeSpan.FromSeconds(P.TotalSeconds);
        var tiles = new UniformGrid { Columns = 4, Margin = new Thickness(0, 30, 0, 0) };
        void Tile(string label, string value, string foot = null)
        {
            var sp = new StackPanel();
            sp.Children.Add(Ui.Text(label, 12.5, "SubBrush"));
            var v = Ui.Text(value, 30, "TextBrush", FontWeights.SemiBold, Ui.Display); v.Margin = new Thickness(0, 4, 0, 0);
            sp.Children.Add(v);
            if (foot != null) sp.Children.Add(Ui.Text(foot, 12, "SubBrush"));
            var card = Ui.Card(sp, new Thickness(20, 16, 20, 16));
            card.Margin = new Thickness(0, 0, 12, 12);
            tiles.Children.Add(card);
        }
        Tile("best speed", $"{P.BestWpm:0}", "wpm");
        Tile("recent average", recent.Count == 0 ? "–" : $"{recent.Average(r => r.Wpm):0}", "wpm, last 10");
        Tile("recent accuracy", recent.Count == 0 ? "–" : $"{recent.Average(r => r.Acc):0.0}%", "last 10");
        Tile("time practising", t.TotalHours >= 1 ? $"{(int)t.TotalHours}h {t.Minutes}m" : $"{t.Minutes}m {t.Seconds}s");
        Tile("sessions", $"{P.History.Count:N0}", $"{tests.Count} tests");
        Tile("characters", P.TotalChars >= 10000 ? $"{P.TotalChars / 1000.0:0.#}k" : $"{P.TotalChars:N0}");
        Tile("streak", $"{P.Streak}", $"longest {P.LongestStreak} days");
        Tile("keys mastered", $"{P.UnlockedKeys().Count(P.Mastered)}/{UserProgress.LearnOrder.Length}", $"endless level {P.EndlessLevel}");
        body.Children.Add(tiles);

        // activity
        body.Children.Add(Ui.SectionTitle("ACTIVITY", new Thickness(4, 22, 0, 10)));
        body.Children.Add(Ui.Card(ActivityGrid(), new Thickness(22, 18, 22, 16)));

        // speed chart
        body.Children.Add(Ui.SectionTitle("SPEED OVER TIME"));
        var chart = new Canvas { Height = 230 };
        body.Children.Add(Ui.Card(chart, new Thickness(18, 18, 22, 14)));
        Dispatcher.BeginInvoke(() => DrawHistory(chart), DispatcherPriority.Loaded);

        // bests
        body.Children.Add(Ui.SectionTitle("PERSONAL BESTS"));
        var bests = new StackPanel();
        if (P.Bests.Count == 0) bests.Children.Add(Ui.Text("Finish a time or words test and your records will live here.", 14, "SubBrush"));
        int bi = 0;
        foreach (var kv in P.Bests.OrderBy(k => k.Key))
        {
            if (bi++ > 0) bests.Children.Add(Ui.Hairline(new Thickness(0, 10, 0, 10)));
            var g = new Grid();
            g.Children.Add(Ui.Text(kv.Key, 14.5));
            var v = Ui.Text($"{kv.Value:0} wpm", 14.5, "AccentBrush", FontWeights.SemiBold);
            v.HorizontalAlignment = HorizontalAlignment.Right;
            g.Children.Add(v);
            bests.Children.Add(g);
        }
        body.Children.Add(Ui.Card(bests));

        // heatmap
        body.Children.Add(Ui.SectionTitle("EVERY KEY, AT A GLANCE"));
        var heatCanvas = new Canvas();
        var heat = new Dictionary<string, Border>();
        KeyboardView.Build(heatCanvas, heat);
        foreach (var (id, b) in heat)
        {
            if (id.Length != 1) { KeyboardView.Heat(b, null, null); continue; }
            var s = P.Stat(id[0]);
            if (s.Hits < 3) { KeyboardView.Heat(b, null, "not enough data yet"); continue; }
            double wpm = P.KeyWpm(id[0]), acc = P.KeyAcc(id[0]);
            double ratio = Math.Min(1, wpm / (P.LearnTargetWpm * 1.6)) * Math.Clamp((acc - 0.8) / 0.18, 0, 1);
            KeyboardView.Heat(b, ratio, $"{id.ToUpperInvariant()}  ·  {wpm:0} wpm  ·  {acc * 100:0.0}% accurate  ·  {s.Hits + s.Misses} presses");
        }
        var hv = new Viewbox { Child = heatCanvas, MaxHeight = 280, Stretch = Stretch.Uniform };
        var heatWrap = new StackPanel();
        heatWrap.Children.Add(hv);
        var legend = Ui.Text("red is slow or error-prone, green is fast and clean. hover any key for details.", 12.5, "SubBrush");
        legend.Margin = new Thickness(0, 12, 0, 0); legend.HorizontalAlignment = HorizontalAlignment.Center;
        heatWrap.Children.Add(legend);
        body.Children.Add(Ui.Card(heatWrap));

        // achievements
        body.Children.Add(Ui.SectionTitle($"ACHIEVEMENTS  ·  {P.Achievements.Count} OF {Achievements.All.Length}"));
        var ach = new UniformGrid { Columns = 3 };
        foreach (var a in Achievements.All)
        {
            bool got = P.Achievements.Contains(a.Id);
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var med = new Grid { Width = 44, Height = 44, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
            var circle = new Shapes.Ellipse();
            circle.SetResourceReference(Shapes.Shape.FillProperty, got ? "AccentBrush" : "Surface2Brush");
            var glyph = Ui.Text(a.Glyph, a.Glyph.Length > 2 ? 11.5 : 14, got ? "OnAccentBrush" : "SubBrush", FontWeights.Bold);
            glyph.HorizontalAlignment = HorizontalAlignment.Center; glyph.VerticalAlignment = VerticalAlignment.Center;
            med.Children.Add(circle); med.Children.Add(glyph);
            g.Children.Add(med);
            var txt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            txt.Children.Add(Ui.Text(a.Title, 14, got ? "TextBrush" : "SubBrush", FontWeights.SemiBold));
            txt.Children.Add(Ui.Text(a.Desc, 12.5, "SubBrush"));
            Grid.SetColumn(txt, 1);
            g.Children.Add(txt);
            var card = Ui.Card(g, new Thickness(16, 14, 16, 14), 16);
            card.Margin = new Thickness(0, 0, 12, 12);
            card.Opacity = got ? 1 : 0.6;
            ach.Children.Add(card);
        }
        body.Children.Add(ach);
    }

    UIElement ActivityGrid()
    {
        const double S = 13, G = 3.5;
        var today = DateTime.Today;
        var start = today.AddDays(-(52 * 7 + (int)today.DayOfWeek));
        var canvas = new Canvas { Width = 53 * (S + G) + 30, Height = 7 * (S + G) + 22 };
        var ac = Theme.AccentColor;
        string[] dn = { "", "mon", "", "wed", "", "fri", "" };
        for (int r = 0; r < 7; r++)
        {
            if (dn[r] == "") continue;
            var l = Ui.Text(dn[r], 10.5, "SubBrush");
            Canvas.SetLeft(l, 0); Canvas.SetTop(l, 18 + r * (S + G) - 1); canvas.Children.Add(l);
        }
        int lastMonth = -1;
        for (var d = start; d <= today; d = d.AddDays(1))
        {
            int col = (d - start).Days / 7, row = (int)d.DayOfWeek;
            double min = P.Daily.TryGetValue(UserProgress.DayKey(d), out var s) ? s / 60 : 0;
            var sq = new Shapes.Rectangle { Width = S, Height = S, RadiusX = 3.5, RadiusY = 3.5, ToolTip = $"{d:ddd, d MMM}  ·  {(min < 1 && min > 0 ? "<1" : min.ToString("0"))} min" };
            if (min <= 0) sq.SetResourceReference(Shapes.Shape.FillProperty, "Surface2Brush");
            else
            {
                byte a = min < 5 ? (byte)0x5A : min < 15 ? (byte)0x8C : min < 30 ? (byte)0xC0 : (byte)0xFF;
                sq.Fill = new SolidColorBrush(Color.FromArgb(a, ac.R, ac.G, ac.B));
            }
            Canvas.SetLeft(sq, 30 + col * (S + G)); Canvas.SetTop(sq, 18 + row * (S + G));
            canvas.Children.Add(sq);
            if (row == 0 && d.Month != lastMonth && d.Day <= 7)
            {
                lastMonth = d.Month;
                var ml = Ui.Text(d.ToString("MMM").ToLowerInvariant(), 10.5, "SubBrush");
                Canvas.SetLeft(ml, 30 + col * (S + G)); Canvas.SetTop(ml, 0); canvas.Children.Add(ml);
            }
        }
        return new Viewbox { Child = canvas, Stretch = Stretch.Uniform, MaxHeight = 150, HorizontalAlignment = HorizontalAlignment.Left };
    }

    void DrawHistory(Canvas c)
    {
        c.Children.Clear();
        double W = c.ActualWidth, H = c.Height, left = 34, bottom = 8, top = 8;
        var hist = P.History.Where(h => h.Wpm > 0 && h.Seconds >= 5).TakeLast(120).ToList();
        if (hist.Count < 2 || W < 100)
        {
            var t = Ui.Text("A couple more sessions and your speed curve will appear here.", 14, "SubBrush");
            Canvas.SetLeft(t, 8); Canvas.SetTop(t, H / 2 - 10); c.Children.Add(t);
            return;
        }
        double max = Math.Max(30, Math.Ceiling(hist.Max(h => h.Wpm) * 1.12 / 20) * 20);
        double Y(double v) => top + (H - bottom - top) * (1 - v / max);
        double X(int i) => left + (W - left - 6) * i / (double)(hist.Count - 1);
        for (int i = 0; i <= 4; i++)
        {
            double y = Y(max * i / 4);
            var line = new Shapes.Line { X1 = left, X2 = W, Y1 = y, Y2 = y, StrokeThickness = 1 };
            line.SetResourceReference(Shapes.Shape.StrokeProperty, "HairlineBrush");
            c.Children.Add(line);
            var lbl = Ui.Text((max * i / 4).ToString("0"), 11, "SubBrush");
            Canvas.SetLeft(lbl, 0); Canvas.SetTop(lbl, y - 8); c.Children.Add(lbl);
        }
        for (int i = 0; i < hist.Count; i++)
        {
            var d = new Shapes.Ellipse { Width = 5, Height = 5, Opacity = 0.45, ToolTip = $"{hist[i].When:d MMM, HH:mm}  ·  {hist[i].Label}  ·  {hist[i].Wpm:0} wpm" };
            d.SetResourceReference(Shapes.Shape.FillProperty, "SubBrush");
            Canvas.SetLeft(d, X(i) - 2.5); Canvas.SetTop(d, Y(hist[i].Wpm) - 2.5);
            c.Children.Add(d);
        }
        var avg = new List<Point>();
        for (int i = 0; i < hist.Count; i++)
        {
            var win = hist.Skip(Math.Max(0, i - 9)).Take(Math.Min(10, i + 1)).ToList();
            avg.Add(new Point(X(i), Y(win.Average(h => h.Wpm))));
        }
        var ac = Theme.AccentColor;
        c.Children.Add(new Shapes.Path { Data = Ui.Smooth(avg, true, H - bottom), Fill = new LinearGradientBrush(Color.FromArgb(0x40, ac.R, ac.G, ac.B), Color.FromArgb(0, ac.R, ac.G, ac.B), 90) });
        var p = new Shapes.Path { Data = Ui.Smooth(avg), StrokeThickness = 3 };
        p.SetResourceReference(Shapes.Shape.StrokeProperty, "AccentBrush");
        c.Children.Add(p);
    }

    // =====================================================================
    // Onboarding
    // =====================================================================
    void ShowOnboarding()
    {
        Onboarding.Visibility = Visibility.Visible;
        OnbStep1.Visibility = Visibility.Visible;
        OnbStep2.Visibility = OnbStep3.Visibility = Visibility.Collapsed;
        OnbName.Text = P.Name;
        Ui.FadeIn(OnbStep1, 20, 600);
        Dispatcher.BeginInvoke(() => { OnbName.Focus(); Keyboard.Focus(OnbName); }, DispatcherPriority.Loaded);
    }

    void OnbName_KeyDown(object s, KeyEventArgs e) { if (e.Key == Key.Enter) OnbNext1_Click(s, e); }

    void OnbNext1_Click(object s, RoutedEventArgs e)
    {
        P.Name = OnbName.Text.Trim();
        Sound.Play(Snd.Tick);
        OnbSoundTitle.Text = (P.Name.Length > 0 ? $"Nice to meet you, {P.Name}." : "Nice to meet you.") + "\nHow should your keys sound?";
        OnbSoundTitle.TextAlignment = TextAlignment.Center;
        void Fill() => Move(SoundCards(Fill, 216), OnbSounds);
        Fill();
        OnbStep1.Visibility = Visibility.Collapsed;
        OnbStep2.Visibility = Visibility.Visible;
        Keyboard.Focus(this);
        Ui.FadeIn(OnbStep2, 20, 500);
    }

    void OnbNext2_Click(object s, RoutedEventArgs e)
    {
        Sound.Play(Snd.Tick);
        void Fill()
        {
            Move(ThemeCards(Fill), OnbThemes);
            Move(AccentSwatches(Fill), OnbAccents);
        }
        Fill();
        OnbStep2.Visibility = Visibility.Collapsed;
        OnbStep3.Visibility = Visibility.Visible;
        Ui.FadeIn(OnbStep3, 20, 500);
    }

    static void Move(Panel from, Panel to)
    {
        to.Children.Clear();
        foreach (var c in from.Children.Cast<UIElement>().ToList()) { from.Children.Remove(c); to.Children.Add(c); }
    }

    void OnbDone_Click(object s, RoutedEventArgs e)
    {
        P.Onboarded = true;
        P.Save();
        Sound.Play(Snd.Finish);
        Onboarding.To(OpacityProperty, 0, 450);
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(460) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            Onboarding.Visibility = Visibility.Collapsed;
            Onboarding.BeginAnimation(OpacityProperty, null);
            Onboarding.Opacity = 1;
            GoTo(Page.Course, quiet: true);
            Keyboard.Focus(this);
            ShowToast(P.Name.Length > 0 ? $"Welcome, {P.Name}" : "Welcome", "lesson 1 is waiting");
        };
        t.Start();
    }

    // =====================================================================
    // Command palette
    // =====================================================================
    record Cmd(string Title, string Group, Action Run);
    List<Cmd> allCmds = new(), shownCmds = new();
    int sel;

    List<Cmd> Commands()
    {
        var l = new List<Cmd>();
        void Apply() { P.Save(); AfterSettingChange(rebuild: true); if (IsTypingPage && !surface.Running) NewTest(); }
        foreach (var t in Theme.Themes) l.Add(new(t.Name, "theme", () => { P.Theme = t.Name; Theme.Apply(P.Theme, P.Accent); Apply(); }));
        foreach (var (n, _) in Theme.Accents) l.Add(new(n, "accent", () => { P.Accent = n; Theme.Apply(P.Theme, P.Accent); Apply(); }));
        foreach (var (n, _) in Sound.Packs) l.Add(new(n, "sound", () => { P.SoundPack = n; Sound.SetPack(n); Demo(); Apply(); }));
        foreach (var t in new[] { 15, 30, 60, 120 }) l.Add(new($"time {t}", "test", () => { P.TestMode = "time"; P.TestTime = t; P.Save(); GoTo(Page.Type, true); }));
        foreach (var w in new[] { 10, 25, 50, 100 }) l.Add(new($"words {w}", "test", () => { P.TestMode = "words"; P.TestWords = w; P.Save(); GoTo(Page.Type, true); }));
        l.Add(new("prose", "test", () => { P.TestMode = "prose"; P.Save(); GoTo(Page.Type, true); }));
        l.Add(new("zen", "test", () => { P.TestMode = "zen"; P.Save(); GoTo(Page.Type, true); }));
        l.Add(new($"punctuation {(P.Punctuation ? "off" : "on")}", "test", () => { P.Punctuation = !P.Punctuation; Apply(); }));
        l.Add(new($"numbers {(P.Numbers ? "off" : "on")}", "test", () => { P.Numbers = !P.Numbers; Apply(); }));
        foreach (var f in Fonts) l.Add(new(f, "font", () => { P.Font = f; Apply(); }));
        foreach (var s in new[] { 24, 28, 32, 36, 40 }) l.Add(new($"{s} pt", "text size", () => { P.FontSize = s; Apply(); }));
        foreach (var c in new[] { "line", "block", "underline" }) l.Add(new(c, "caret", () => { P.Caret = c; Apply(); }));
        void Toggle(string name, bool val, Action<bool> set) => l.Add(new($"{name} {(val ? "off" : "on")}", "toggle", () => { set(!val); Apply(); }));
        Toggle("smooth caret", P.SmoothCaret, v => P.SmoothCaret = v);
        Toggle("live speed", P.LiveWpm, v => P.LiveWpm = v);
        Toggle("keyboard in type", P.KeyboardInType, v => P.KeyboardInType = v);
        Toggle("focus mode", P.FocusMode, v => P.FocusMode = v);
        Toggle("finger hints", P.FingerHints, v => P.FingerHints = v);
        Toggle("stop on error", P.StopOnErrorType, v => P.StopOnErrorType = v);
        Toggle("error sound", P.ErrorSound, v => P.ErrorSound = v);
        Toggle("interface sounds", P.UiSounds, v => P.UiSounds = v);
        l.Add(new("course", "go to", () => GoTo(Page.Course)));
        if (P.CourseCurrent is Lesson cl) l.Add(new($"continue: lesson {cl.Number}, {cl.Title.ToLowerInvariant()}", "course", () => OpenLesson(cl)));
        l.Add(new("type", "go to", () => GoTo(Page.Type)));
        l.Add(new("practice", "go to", () => GoTo(Page.Learn)));
        l.Add(new("endless", "go to", () => GoTo(Page.Endless)));
        l.Add(new("progress", "go to", () => GoTo(Page.Progress)));
        l.Add(new("settings", "go to", () => GoTo(Page.Settings)));
        if (resultsShown) l.Add(new("copy result image", "share", () => CopyImage_Click(null, null)));
        return l;
    }

    void OpenPalette()
    {
        allCmds = Commands();
        Palette.Visibility = Visibility.Visible;
        PaletteInput.Text = "";
        RefreshPalette();
        Ui.FadeIn((FrameworkElement)Palette.Children[0], -8, 220);
        Sound.Play(Snd.Tick);
        Dispatcher.BeginInvoke(() => { PaletteInput.Focus(); Keyboard.Focus(PaletteInput); }, DispatcherPriority.Input);
    }

    void ClosePalette()
    {
        Palette.Visibility = Visibility.Collapsed;
        Keyboard.Focus(this);
    }

    void Palette_BgDown(object s, MouseButtonEventArgs e) => ClosePalette();
    void Palette_CardDown(object s, MouseButtonEventArgs e) => e.Handled = true;

    void PaletteInput_TextChanged(object s, TextChangedEventArgs e)
    {
        PalettePlaceholder.Visibility = PaletteInput.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        RefreshPalette();
    }

    void RefreshPalette()
    {
        var tokens = PaletteInput.Text.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        shownCmds = allCmds.Where(c => tokens.All(t => ($"{c.Group} {c.Title}").ToLowerInvariant().Contains(t))).Take(9).ToList();
        sel = 0;
        RenderPalette();
    }

    void RenderPalette()
    {
        PaletteList.Children.Clear();
        if (shownCmds.Count == 0)
        {
            var none = Ui.Text("Nothing matches. Try “theme”, “sound” or “time 60”.", 14, "SubBrush");
            none.Margin = new Thickness(14, 10, 14, 12);
            PaletteList.Children.Add(none);
            return;
        }
        for (int i = 0; i < shownCmds.Count; i++)
        {
            var c = shownCmds[i];
            int idx = i;
            var g = new Grid();
            g.Children.Add(Ui.Text(c.Title, 14.5));
            var grp = Ui.Text(c.Group, 12.5, "SubBrush"); grp.HorizontalAlignment = HorizontalAlignment.Right; grp.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(grp);
            var row = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 9, 14, 9), Child = g, Cursor = Cursors.Hand };
            if (i == sel) row.SetResourceReference(Border.BackgroundProperty, "Surface2Brush");
            else row.Background = Brushes.Transparent;
            row.MouseEnter += (_, _) => { if (sel != idx) { sel = idx; RenderPalette(); } };
            row.MouseLeftButtonUp += (_, _) => RunCmd(c);
            PaletteList.Children.Add(row);
        }
    }

    void PaletteInput_PreviewKeyDown(object s, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Down: if (shownCmds.Count > 0) { sel = (sel + 1) % shownCmds.Count; RenderPalette(); } e.Handled = true; break;
            case Key.Up: if (shownCmds.Count > 0) { sel = (sel - 1 + shownCmds.Count) % shownCmds.Count; RenderPalette(); } e.Handled = true; break;
            case Key.Enter: if (shownCmds.Count > 0) RunCmd(shownCmds[sel]); e.Handled = true; break;
            case Key.Escape: ClosePalette(); e.Handled = true; break;
            case Key.Tab: e.Handled = true; break;
        }
    }

    void RunCmd(Cmd c)
    {
        ClosePalette();
        Sound.Play(Snd.Tick);
        c.Run();
        ShowToast(c.Title, c.Group);
    }

    // =====================================================================
    // Island toasts
    // =====================================================================
    readonly Queue<(string title, string sub)> toasts = new();
    bool toastBusy;

    void ShowToast(string title, string sub)
    {
        toasts.Enqueue((title, sub));
        if (!toastBusy) NextToast();
    }

    void NextToast()
    {
        if (toasts.Count == 0) { toastBusy = false; return; }
        toastBusy = true;
        var (title, sub) = toasts.Dequeue();
        ToastTitle.Text = title;
        ToastSub.Text = sub;
        Toast.To(OpacityProperty, 1, 220);
        var grow = new DoubleAnimation(0.55, 1, TimeSpan.FromMilliseconds(520)) { EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut } };
        ToastScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        ToastScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        var hold = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2300) };
        hold.Tick += (_, _) =>
        {
            hold.Stop();
            Toast.To(OpacityProperty, 0, 260);
            var shrink = new DoubleAnimation(0.7, TimeSpan.FromMilliseconds(260)) { EasingFunction = Ui.Ease };
            ToastScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
            ToastScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink);
            var gap = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(320) };
            gap.Tick += (_, _) => { gap.Stop(); NextToast(); };
            gap.Start();
        };
        hold.Start();
    }
}
