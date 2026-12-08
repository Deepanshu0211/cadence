using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Shapes = System.Windows.Shapes;

namespace Cadence;

public partial class MainWindow : Window
{
    enum Page { Course, Type, Learn, Endless, Progress, Settings, Lesson }

    UserProgress P;
    Page page = Page.Type;
    readonly TypingSurface surface = new();
    readonly Dictionary<string, Border> keys = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    char focusKey;
    bool chromeHidden;
    Point lastMouse;
    List<string> lastWords = new();
    string testLabel = "";
    bool resultsShown;
    readonly HandView leftHand = new(false), rightHand = new(true);

    public MainWindow()
    {
        InitializeComponent();
        P = UserProgress.Load();
        Theme.Apply(P.Theme, P.Accent);
        Sound.Volume = (float)P.Volume;
        Sound.ErrorSound = P.ErrorSound;
        Sound.UiSounds = P.UiSounds;
        Sound.Init(P.SoundPack);

        SurfaceHost.Child = surface;
        surface.KeyTyped += OnSurfaceKey;
        surface.Done += OnSurfaceDone;
        surface.Changed += OnSurfaceChanged;
        surface.Started += () => { if (P.FocusMode) SetChrome(false); };
        ApplyTypingPrefs();

        KeyboardView.Build(KbCanvas, keys);
        LeftHandHost.Child = leftHand;
        RightHandHost.Child = rightHand;
        BuildNav();
        FooterHints.Text = "tab  restart      shift + tab  repeat      esc  commands      ctrl + backspace  delete word";

        timer.Tick += (_, _) => Tick();
        timer.Start();

        Loaded += (_, _) =>
        {
            GoTo(P.CourseComplete ? Page.Type : Page.Course, quiet: true);
            UpdateHeader();
            if (!P.Onboarded) ShowOnboarding();
        };
    }

    // ===================== window chrome =====================
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    void OnSourceInitialized(object sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int round = 2; // DWMWCP_ROUND
        try { DwmSetWindowAttribute(hwnd, 33, ref round, sizeof(int)); } catch { }
    }

    void OnStateChanged(object sender, EventArgs e)
    {
        Root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        MaxBtn.Content = WindowState == WindowState.Maximized ? "" : "";
    }

    void Min_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Max_Click(object s, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void Close_Click(object s, RoutedEventArgs e) => Close();

    // ===================== navigation =====================
    static readonly (Page page, string label)[] NavPages = { (Page.Course, "Course"), (Page.Type, "Type"), (Page.Learn, "Practice"), (Page.Endless, "Endless"), (Page.Progress, "Progress") };

    void BuildNav()
    {
        NavItems.Children.Clear();
        foreach (var (pg, label) in NavPages)
        {
            var b = new Button { Content = label, Style = (Style)FindResource("NavItem"), Tag = pg };
            b.Click += (_, _) => GoTo((Page)b.Tag);
            NavItems.Children.Add(b);
        }
    }

    bool IsTypingPage => page is Page.Type or Page.Learn or Page.Endless or Page.Lesson;

    void GoTo(Page p, bool quiet = false)
    {
        if (!quiet) Sound.Play(Snd.Tick);
        page = p;
        SetChrome(true);

        int idx = Array.FindIndex(NavPages, x => x.page == (p == Page.Lesson ? Page.Course : p));
        NavThumb.To(OpacityProperty, idx >= 0 ? 1 : 0, 160);
        if (idx >= 0) NavThumbX.BeginAnimation(TranslateTransform.XProperty,
            new System.Windows.Media.Animation.DoubleAnimation(idx * 92, TimeSpan.FromMilliseconds(320)) { EasingFunction = Ui.Spring });
        foreach (Button b in NavItems.Children)
            b.SetResourceReference(ForegroundProperty, (Page)b.Tag == p || (p == Page.Lesson && (Page)b.Tag == Page.Course) ? "TextBrush" : "SubBrush");
        SettingsBtn.SetResourceReference(ForegroundProperty, p == Page.Settings ? "AccentBrush" : "SubBrush");

        TypePage.Visibility = IsTypingPage ? Visibility.Visible : Visibility.Collapsed;
        ProgressPage.Visibility = p == Page.Progress ? Visibility.Visible : Visibility.Collapsed;
        CoursePage.Visibility = p == Page.Course ? Visibility.Visible : Visibility.Collapsed;
        SettingsPage.Visibility = p == Page.Settings ? Visibility.Visible : Visibility.Collapsed;
        Footer.Visibility = IsTypingPage ? Visibility.Visible : Visibility.Hidden;

        if (IsTypingPage)
        {
            TypeHeader.Visibility = p == Page.Type ? Visibility.Visible : Visibility.Collapsed;
            LearnHeader.Visibility = p == Page.Learn ? Visibility.Visible : Visibility.Collapsed;
            EndlessHeader.Visibility = p == Page.Endless ? Visibility.Visible : Visibility.Collapsed;
            LessonHeader.Visibility = p == Page.Lesson ? Visibility.Visible : Visibility.Collapsed;
            FooterHints.Text = p == Page.Lesson
                ? "enter  start / continue      tab  restart drill      esc  commands"
                : "tab  restart      shift + tab  repeat      esc  commands      ctrl + backspace  delete word";
            ApplyTypingPrefs();
            NewTest();
            Keyboard.Focus(this);
        }
        else if (p == Page.Progress) { BuildProgress(); ProgressPage.ScrollToTop(); Ui.FadeIn(ProgressBody); }
        else if (p == Page.Course) { BuildCourse(); Ui.FadeIn(CourseBody); }
        else { BuildSettings(); SettingsPage.ScrollToTop(); Ui.FadeIn(SettingsBody); }
    }

    void Settings_Click(object s, RoutedEventArgs e) => GoTo(page == Page.Settings ? Page.Type : Page.Settings);
    void Ring_Click(object s, RoutedEventArgs e) => GoTo(Page.Progress);

    void ApplyTypingPrefs()
    {
        surface.SetFont(P.Font, P.FontSize);
        surface.CaretStyle = P.Caret;
        surface.Smooth = P.SmoothCaret;
        surface.StopOnError = page is Page.Learn or Page.Endless or Page.Lesson || P.StopOnErrorType;
    }

    // ===================== tests =====================
    void NewTest(bool repeat = false)
    {
        resultsShown = false;
        ResultsView.Visibility = Visibility.Collapsed;
        if (page == Page.Lesson && lessonIntro) { ShowIntro(); return; }
        IntroView.Visibility = IntroStart.Visibility = Visibility.Collapsed;
        TypePage.RowDefinitions[6].Height = new GridLength(1, GridUnitType.Star);
        LiveRow.Visibility = SurfaceHost.Visibility = HintRow.Visibility = Visibility.Visible;
        surface.Zen = false;
        surface.MoreWords = null;
        surface.StopOnError = page is Page.Learn or Page.Endless or Page.Lesson || P.StopOnErrorType;

        IEnumerable<string> words;
        switch (page)
        {
            case Page.Learn:
                focusKey = P.PickFocus();
                words = repeat ? lastWords : Gen.Learn(P.UnlockedKeys(), focusKey).Split(' ');
                LearnTitle.Text = P.AllLearned ? "Every key, mastered." : $"Key {P.Unlocked} of {UserProgress.LearnOrder.Length}";
                LearnSub.Text = P.AllLearned
                    ? "Keep things sharp here — or go climb Endless."
                    : $"Today's focus is {Show(focusKey)}, your {Fingers.Name(Fingers.Of(focusKey.ToString()))} finger. Reach {P.LearnTargetWpm:0} wpm on every key to unlock the next.";
                testLabel = "learn";
                break;
            case Page.Lesson:
                words = repeat ? lastWords : Course.Generate(lesson);
                SetLessonHeader();
                testLabel = $"lesson {lesson.Number}";
                break;
            case Page.Endless:
                int L = P.EndlessLevel;
                words = repeat ? lastWords : Gen.Endless(L).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                EndlessKicker.Text = Gen.KindOf(L).ToUpperInvariant();
                EndlessLevelText.Text = $"Level {L}";
                EndlessSub.Text = $"Clear it at {UserProgress.TargetWpm(L):0} wpm with {UserProgress.TargetAcc(L)}% accuracy. There is no last level.";
                testLabel = $"endless {L}";
                break;
            default:
                Greeting.Text = GreetingText();
                BuildConfigBar();
                switch (P.TestMode)
                {
                    case "words": words = repeat ? lastWords : Gen.TypeWords(P.TestWords, P.Punctuation, P.Numbers); break;
                    case "prose": words = repeat ? lastWords : Gen.Prose(); break;
                    case "zen": words = new[] { "" }; surface.Zen = true; break;
                    default:
                        words = repeat ? lastWords : Gen.TypeWords(100, P.Punctuation, P.Numbers);
                        surface.MoreWords = () => Gen.TypeWords(50, P.Punctuation, P.Numbers);
                        break;
                }
                testLabel = P.TestMode switch
                {
                    "time" => $"time {P.TestTime}",
                    "words" => $"words {P.TestWords}",
                    _ => P.TestMode,
                };
                if (P.TestMode is "time" or "words")
                {
                    if (P.Punctuation) testLabel += " · punctuation";
                    if (P.Numbers) testLabel += " · numbers";
                }
                break;
        }
        lastWords = words.ToList();
        surface.Load(lastWords);

        bool kb = page is Page.Learn or Page.Endless or Page.Lesson || P.KeyboardInType;
        KbBox.Visibility = kb ? Visibility.Visible : Visibility.Collapsed;
        LeftHandHost.Visibility = RightHandHost.Visibility = page is Page.Lesson or Page.Learn ? Visibility.Visible : Visibility.Collapsed;
        FingerHint.Visibility = kb && P.FingerHints ? Visibility.Visible : Visibility.Hidden;
        RenderLearnStrip();
        UpdateLive();
        UpdateKeyboard();
    }

    string GreetingText()
    {
        int h = DateTime.Now.Hour;
        string g = h < 5 ? "up late" : h < 12 ? "good morning" : h < 17 ? "good afternoon" : h < 22 ? "good evening" : "good night";
        string name = string.IsNullOrWhiteSpace(P.Name) ? "" : $", {P.Name.Trim().ToLowerInvariant()}";
        string extra = P.Streak > 1 ? $"  ·  day {P.Streak} of your streak" : "";
        return g + name + extra;
    }

    static string Show(char c) => c == ' ' ? "space" : char.ToUpperInvariant(c).ToString();

    void BuildConfigBar()
    {
        ConfigItems.Children.Clear();
        void Item(string text, bool active, Action act, string icon = null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            if (icon != null)
            {
                var ic = new TextBlock { Text = icon, FontSize = 12.5, Margin = new Thickness(0, 0, 5, 0), FontWeight = FontWeights.SemiBold };
                ic.SetResourceReference(TextBlock.ForegroundProperty, active ? "AccentBrush" : "SubBrush");
                sp.Children.Add(ic);
            }
            var tb = new TextBlock { Text = text, FontSize = 13 };
            tb.SetResourceReference(TextBlock.ForegroundProperty, active ? "AccentBrush" : "SubBrush");
            sp.Children.Add(tb);
            var b = new Button { Content = sp, Style = (Style)FindResource("Cfg") };
            b.Click += (_, _) => { act(); P.Save(); Sound.Play(Snd.Tick); NewTest(); };
            ConfigItems.Children.Add(b);
        }
        void Sep()
        {
            var r = new Shapes.Rectangle { Width = 1, Height = 14, Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center, Opacity = 0.35 };
            r.SetResourceReference(Shapes.Shape.FillProperty, "SubBrush");
            ConfigItems.Children.Add(r);
        }
        bool opts = P.TestMode is "time" or "words";
        if (opts)
        {
            Item("punctuation", P.Punctuation, () => P.Punctuation = !P.Punctuation, "@");
            Item("numbers", P.Numbers, () => P.Numbers = !P.Numbers, "#");
            Sep();
        }
        foreach (var m in new[] { "time", "words", "prose", "zen" })
            Item(m, P.TestMode == m, () => P.TestMode = m);
        if (P.TestMode == "time")
        {
            Sep();
            foreach (var t in new[] { 15, 30, 60, 120 }) Item(t.ToString(), P.TestTime == t, () => P.TestTime = t);
        }
        else if (P.TestMode == "words")
        {
            Sep();
            foreach (var n in new[] { 10, 25, 50, 100 }) Item(n.ToString(), P.TestWords == n, () => P.TestWords = n);
        }
    }

    void Restart_Click(object s, RoutedEventArgs e) { Sound.Play(Snd.Tick); NewTest(); }
    void Next_Click(object s, RoutedEventArgs e) { Sound.Play(Snd.Tick); if (page == Page.Lesson) LessonContinue(); else NewTest(); }
    void Repeat_Click(object s, RoutedEventArgs e) { Sound.Play(Snd.Tick); NewTest(repeat: true); }

    // ===================== input =====================
    void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (Onboarding.Visibility == Visibility.Visible || Palette.Visibility == Visibility.Visible) return;
        bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if ((ctrl && key == Key.K) || (key == Key.Escape && page != Page.Settings))
        {
            OpenPalette(); e.Handled = true; return;
        }
        if (key == Key.Escape && page == Page.Settings) { GoTo(Page.Type); e.Handled = true; return; }
        if (page == Page.Course && key is Key.Enter or Key.Space)
        {
            if (P.CourseCurrent is Lesson cur) OpenLesson(cur); else GoTo(Page.Endless);
            e.Handled = true; return;
        }
        if (!IsTypingPage) return;
        if (Keyboard.FocusedElement is TextBox) return;

        switch (key)
        {
            case Key.Tab when page == Page.Lesson && lessonIntro:
                e.Handled = true;
                break;
            case Key.Tab:
                Sound.Play(Snd.Tick);
                NewTest(repeat: shift);
                e.Handled = true;
                break;
            case Key.Enter:
                if (page == Page.Lesson && lessonIntro) StartDrill();
                else if (resultsShown && page == Page.Lesson) LessonContinue();
                else if (resultsShown) NewTest();
                else if (surface.Zen && shift) surface.ForceFinish();
                else if (!surface.Finished) Sound.Play(Snd.Enter);
                e.Handled = true;
                break;
            case Key.Back:
                if (!resultsShown && surface.Running)
                {
                    surface.Backspace(ctrl);
                    if (!surface.StopOnError) Sound.Play(Snd.Back);
                }
                e.Handled = true;
                break;
        }
    }

    void OnTextInput(object sender, TextCompositionEventArgs e)
    {
        if (!IsTypingPage || resultsShown || (page == Page.Lesson && lessonIntro) || Onboarding.Visibility == Visibility.Visible || Palette.Visibility == Visibility.Visible) return;
        if (Keyboard.FocusedElement is TextBox) return;
        foreach (char ch in e.Text)
            if (ch >= ' ' && ch != '\x7f') surface.TypeChar(ch);
        e.Handled = true;
    }

    void OnSurfaceKey(char expected, bool ok, double ms)
    {
        if (!ok) Sound.Play(Snd.Error, 0.8f);
        Sound.Play(expected == ' ' ? Snd.Space : Snd.Key);
        if (surface.Zen || expected == ' ' || expected == '\0') return;
        if (ok && ms > 0 && ms < 2500) P.RecordHit(expected, ms);
        else if (!ok) P.RecordMiss(expected);
    }

    void OnSurfaceChanged()
    {
        UpdateLive();
        UpdateKeyboard();
    }

    void OnMouseMove(object sender, MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (chromeHidden && (Math.Abs(p.X - lastMouse.X) > 4 || Math.Abs(p.Y - lastMouse.Y) > 4)) SetChrome(true);
        lastMouse = p;
    }

    void SetChrome(bool visible)
    {
        if (chromeHidden == !visible) return;
        chromeHidden = !visible;
        double o = visible ? 1 : 0;
        foreach (UIElement el in new UIElement[] { TopBar, HeaderArea, Footer, RestartBtn })
            el.To(OpacityProperty, o, visible ? 220 : 420);
    }

    void Tick()
    {
        if (!IsTypingPage) return;
        if (page == Page.Lesson && lessonIntro && ++introTick % 9 == 0) { introIdx++; IntroKeyboard(); }
        if (page == Page.Type && P.TestMode == "time" && surface.Running && surface.Elapsed >= P.TestTime)
            surface.ForceFinish(P.TestTime);
        if (surface.Running) UpdateLive();
    }

    void UpdateLive()
    {
        string counter = "";
        if (surface.Running)
        {
            if (page == Page.Type)
                counter = P.TestMode switch
                {
                    "time" => $"{Math.Max(0, Math.Ceiling(P.TestTime - surface.Elapsed)):0}",
                    "zen" => $"{surface.ZenWordCount}",
                    _ => $"{surface.WordIndex}/{surface.Words.Count}",
                };
            else counter = $"{surface.WordIndex}/{surface.Words.Count}";
        }
        LiveCounter.Text = counter;
        LiveWpmText.Text = P.LiveWpm && surface.Running ? $"{surface.LiveWpm:0}" : "";
    }

    void UpdateKeyboard()
    {
        if (KbBox.Visibility != Visibility.Visible) return;
        if (page == Page.Lesson && lessonIntro) { IntroKeyboard(); return; }
        char next = surface.ExpectedChar;
        string nextId = next == '\0' ? null : Fingers.KeyId(next);
        string shiftId = null;
        if (next != '\0' && Fingers.NeedsShift(next))
            shiftId = Fingers.IsLeft(Fingers.Of(nextId)) ? "rshift" : "lshift";

        foreach (var (id, b) in keys)
        {
            var st = KeyState.Normal;
            if (id == nextId || id == shiftId) st = KeyState.Next;
            else if (page == Page.Learn && id.Length == 1 && !P.IsUnlocked(id[0])) st = KeyState.Locked;
            else if (page == Page.Lesson && id.Length == 1 && !LessonKeys().Contains(id)) st = KeyState.Locked;
            KeyboardView.Style(b, st, P.FingerHints);
        }
        HandView.Show(leftHand, rightHand, next == '\0' ? null : next);

        if (next == '\0' || !P.FingerHints) { FingerText.Text = ""; FingerDot.Fill = Brushes.Transparent; return; }
        var f = Fingers.Of(nextId);
        FingerDot.Fill = new SolidColorBrush(Fingers.ColorOf(f));
        string what = next == ' ' ? "space" : char.IsLetter(next) ? char.ToUpperInvariant(next) + (char.IsUpper(next) ? " (capital)" : "") : next.ToString();
        FingerText.Text = $"{what}  —  {Fingers.Name(f)}" + (shiftId != null ? $"  ·  {(shiftId == "rshift" ? "right" : "left")} shift" : "");
    }

    // ===================== finishing =====================
    void OnSurfaceDone(TypeResult r)
    {
        SetChrome(true);
        bool zen = surface.Zen;
        if (zen) P.ZenWords += r.Words;

        var rec = new SessionRecord
        {
            When = DateTime.Now, Mode = page.ToString(), Label = testLabel,
            Wpm = r.Wpm, Raw = r.Raw, Acc = r.Acc, Consistency = r.Consistency, Chars = r.CorrectChars, Seconds = r.Seconds,
        };
        P.AddSession(rec);
        long xp = (long)Math.Round(r.CorrectChars * (r.Acc / 100) * (1 + r.Wpm / 40.0) / 2);
        string note = "";
        bool best = false;

        int stars = -1;
        switch (page)
        {
            case Page.Lesson:
                (stars, note, xp) = LessonDone(r, xp);
                break;
            case Page.Learn:
            {
                char? u = P.TryUnlock();
                int mastered = P.UnlockedKeys().Count(P.Mastered);
                if (u is char k)
                {
                    xp += 60;
                    note = $"New key unlocked: {Show(k)}. It belongs to your {Fingers.Name(Fingers.Of(k.ToString()))} finger.";
                    ShowToast("New key", $"{Show(k)} unlocked");
                }
                else if (P.AllLearned) note = "You've mastered the whole keyboard. From here, Endless is where you keep climbing.";
                else note = $"{mastered} of {P.Unlocked} keys mastered. {Show(focusKey)} is at {P.KeyWpm(focusKey):0} of {P.LearnTargetWpm:0} wpm — nearly there.";
                break;
            }
            case Page.Endless:
            {
                int L = P.EndlessLevel;
                double tw = UserProgress.TargetWpm(L), ta = UserProgress.TargetAcc(L);
                if (r.Wpm >= tw && r.Acc >= ta)
                {
                    xp += 40 + L * 5;
                    P.EndlessLevel++;
                    int n = P.EndlessLevel;
                    note = $"Level {L} cleared. Next: {Gen.KindOf(n).ToLowerInvariant()} at {UserProgress.TargetWpm(n):0} wpm and {UserProgress.TargetAcc(n)}%.";
                    ShowToast($"Level {L} cleared", $"on to {n}");
                }
                else
                {
                    var miss = new List<string>();
                    if (r.Wpm < tw) miss.Add($"{tw - r.Wpm:0} more wpm");
                    if (r.Acc < ta) miss.Add($"{ta - r.Acc:0.0}% more accuracy");
                    note = $"So close. You needed {string.Join(" and ", miss)}. Same level, fresh words.";
                }
                break;
            }
            default:
                if (!zen && r.Seconds >= 5 && r.Acc >= 75)
                {
                    P.Bests.TryGetValue(testLabel, out var prev);
                    if (r.Wpm > prev)
                    {
                        P.Bests[testLabel] = Math.Round(r.Wpm, 1);
                        if (prev > 0) { best = true; note = $"New personal best for {testLabel}. Up {r.Wpm - prev:0.#} wpm from {prev:0}."; }
                    }
                    if (r.Wpm > P.BestWpm) P.BestWpm = r.Wpm;
                }
                if (zen) note = $"{r.Words} words, written freely.";
                break;
        }

        int before = P.LevelInfo().level;
        P.Xp += xp;
        int after = P.LevelInfo().level;
        if (after > before) ShowToast("Rank up", UserProgress.RankName(after));
        foreach (var a in Achievements.Check(P, rec, r.Words)) ShowToast(a.Title, "achievement unlocked");
        if (best) ShowToast("Personal best", $"{r.Wpm:0} wpm");
        P.Save();

        Sound.Play(best || stars >= 3 ? Snd.Best : Snd.Finish);
        ShowResults(r, note, xp, stars);
        UpdateHeader();
        RenderLearnStrip();
    }

    void ShowResults(TypeResult r, string note, long xp, int stars = -1)
    {
        ShowStars(stars);
        resultsShown = true;
        LiveRow.Visibility = Visibility.Hidden;
        SurfaceHost.Visibility = Visibility.Collapsed;
        HintRow.Visibility = Visibility.Collapsed;
        KbBox.Visibility = Visibility.Collapsed;
        ResultsView.Visibility = Visibility.Visible;
        Ui.FadeIn(ResultsView, 16, 420);

        ResWpm.Text = r.Wpm.ToString("0");
        ResAcc.Text = r.Acc.ToString("0") + "%";
        ResStats.Children.Clear();
        void Stat(string label, string value, string tip = null)
        {
            var sp = new StackPanel { Margin = new Thickness(0, 0, 44, 12), ToolTip = tip };
            sp.Children.Add(Ui.Text(label, 13, "SubBrush"));
            var v = Ui.Text(value, 24, "TextBrush", FontWeights.Normal, Ui.Display);
            sp.Children.Add(v);
            ResStats.Children.Add(sp);
        }
        Stat("test type", testLabel);
        Stat("raw", r.Raw.ToString("0"));
        Stat("characters", $"{r.Correct}/{r.Incorrect}/{r.Extra}/{r.Missed}", "correct / incorrect / extra / missed");
        Stat("consistency", $"{r.Consistency:0}%");
        Stat("time", $"{r.Seconds:0}s");
        Stat("xp", $"+{xp}");
        ResNote.Text = note;
        ResNoteBox.Visibility = string.IsNullOrEmpty(note) ? Visibility.Collapsed : Visibility.Visible;
        Dispatcher.BeginInvoke(() => DrawResultChart(r), DispatcherPriority.Loaded);
    }

    void DrawResultChart(TypeResult r)
    {
        var c = ResChart;
        c.Children.Clear();
        double W = c.ActualWidth, H = c.Height, left = 34, bottom = 22, top = 8;
        if (W < 100) return;
        int n = Math.Max(r.WpmSeries.Count, r.RawSeries.Count);
        if (n < 2)
        {
            var t = Ui.Text("Too quick for a chart — try a longer test.", 14, "SubBrush");
            Canvas.SetLeft(t, left); Canvas.SetTop(t, H / 2 - 10); c.Children.Add(t);
            return;
        }
        double max = Math.Max(20, Math.Ceiling(Math.Max(r.WpmSeries.DefaultIfEmpty(0).Max(), r.RawSeries.DefaultIfEmpty(0).Max()) * 1.12 / 20) * 20);
        double Y(double v) => top + (H - bottom - top) * (1 - v / max);
        double X(int i) => left + (W - left - 6) * i / (double)(n - 1);

        for (int i = 0; i <= 4; i++)
        {
            double y = Y(max * i / 4);
            var line = new Shapes.Line { X1 = left, X2 = W, Y1 = y, Y2 = y, StrokeThickness = 1 };
            line.SetResourceReference(Shapes.Shape.StrokeProperty, "HairlineBrush");
            c.Children.Add(line);
            var lbl = Ui.Text((max * i / 4).ToString("0"), 11, "SubBrush");
            Canvas.SetLeft(lbl, 0); Canvas.SetTop(lbl, y - 8); c.Children.Add(lbl);
        }
        int step = Math.Max(1, n / 8);
        for (int i = 0; i < n; i += step)
        {
            var lbl = Ui.Text((i + 1).ToString(), 11, "SubBrush");
            Canvas.SetLeft(lbl, X(i) - 4); Canvas.SetTop(lbl, H - bottom + 5); c.Children.Add(lbl);
        }

        var raw = r.RawSeries.Select((v, i) => new Point(X(i), Y(v))).ToList();
        var wpm = r.WpmSeries.Select((v, i) => new Point(X(i), Y(v))).ToList();
        if (raw.Count >= 2)
        {
            var p = new Shapes.Path { Data = Ui.Smooth(raw), StrokeThickness = 2, Opacity = 0.55 };
            p.SetResourceReference(Shapes.Shape.StrokeProperty, "SubBrush");
            c.Children.Add(p);
        }
        if (wpm.Count >= 2)
        {
            var area = new Shapes.Path
            {
                Data = Ui.Smooth(wpm, true, H - bottom),
                Fill = new LinearGradientBrush(Color.FromArgb(0x55, Theme.AccentColor.R, Theme.AccentColor.G, Theme.AccentColor.B),
                                               Color.FromArgb(0x00, Theme.AccentColor.R, Theme.AccentColor.G, Theme.AccentColor.B), 90),
            };
            c.Children.Add(area);
            var p = new Shapes.Path { Data = Ui.Smooth(wpm), StrokeThickness = 3, StrokeLineJoin = PenLineJoin.Round };
            p.SetResourceReference(Shapes.Shape.StrokeProperty, "AccentBrush");
            c.Children.Add(p);
        }
        for (int i = 0; i < r.ErrSeries.Count && i < raw.Count; i++)
        {
            if (r.ErrSeries[i] == 0) continue;
            double s = 5 + Math.Min(5, r.ErrSeries[i]) * 1.2;
            var d = new Shapes.Ellipse { Width = s, Height = s, ToolTip = $"{r.ErrSeries[i]} error(s) in second {i + 1}" };
            d.SetResourceReference(Shapes.Shape.FillProperty, "ErrorBrush");
            Canvas.SetLeft(d, raw[i].X - s / 2); Canvas.SetTop(d, raw[i].Y - s / 2);
            c.Children.Add(d);
        }
    }

    void CopyImage_Click(object s, RoutedEventArgs e)
    {
        try
        {
            var el = ResultsCard;
            double pad = 40, w = el.ActualWidth + pad * 2, h = el.ActualHeight + pad * 2 + 26;
            var dpi = VisualTreeHelper.GetDpi(this);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(Theme.Brush("BgBrush"), null, new Rect(0, 0, w, h));
                dc.DrawRectangle(new VisualBrush(el), null, new Rect(pad, pad, el.ActualWidth, el.ActualHeight));
                var ft = new FormattedText($"cadence  ·  {P.Name}".TrimEnd(' ', '·'), System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    new Typeface("Segoe UI Variable Text"), 13, Theme.Brush("SubBrush"), dpi.PixelsPerDip);
                dc.DrawText(ft, new Point(pad, h - pad));
            }
            var rtb = new RenderTargetBitmap((int)(w * dpi.DpiScaleX), (int)(h * dpi.DpiScaleY), 96 * dpi.DpiScaleX, 96 * dpi.DpiScaleY, PixelFormats.Pbgra32);
            rtb.Render(dv);
            Clipboard.SetImage(rtb);
            ShowToast("Copied", "result image is on your clipboard");
        }
        catch { ShowToast("Couldn't copy", "clipboard was busy"); }
    }

    // ===================== header & learn strip =====================
    void UpdateHeader()
    {
        var (lvl, _, _) = P.LevelInfo();
        RankText.Text = UserProgress.RankName(lvl);
        StreakText.Text = P.Streak > 0 ? $"{P.Streak} day streak" : "no streak yet";
        double min = P.TodayMinutes;
        Ui.SetRing(RingArc, min / P.DailyGoalMin, 24, 4);
        RingButton.ToolTip = $"Today: {min:0} of {P.DailyGoalMin} minutes";
    }

    void RenderLearnStrip()
    {
        LearnStrip.Children.Clear();
        LearnStrip.Visibility = page == Page.Learn ? Visibility.Visible : Visibility.Collapsed;
        if (page != Page.Learn) return;
        foreach (char c in UserProgress.LearnOrder)
        {
            bool unl = P.IsUnlocked(c);
            double m = unl ? P.Mastery(c) : 0;
            bool mastered = unl && m >= 0.999;
            var g = new Grid { Width = 28, Height = 28, Margin = new Thickness(3) };
            var track = new Shapes.Ellipse { StrokeThickness = 2.5 };
            track.SetResourceReference(Shapes.Shape.StrokeProperty, "Surface2Brush");
            var arc = new Shapes.Path { StrokeThickness = 2.5, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            arc.SetResourceReference(Shapes.Shape.StrokeProperty, mastered ? "AccentBrush" : "SubBrush");
            Ui.SetRing(arc, m, 28, 2.5);
            var t = Ui.Text(Show(c), 11.5, unl ? "TextBrush" : "SubBrush", c == focusKey && unl ? FontWeights.Bold : FontWeights.Medium);
            t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(track); g.Children.Add(arc); g.Children.Add(t);
            g.Opacity = unl ? 1 : 0.35;
            g.ToolTip = unl ? $"{Show(c)}  ·  {P.KeyWpm(c):0} wpm  ·  {P.KeyAcc(c) * 100:0}% accurate  ·  {m * 100:0}% mastered" : "locked";
            LearnStrip.Children.Add(g);
        }
    }
}
