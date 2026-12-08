using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Shapes = System.Windows.Shapes;

namespace Cadence;

public partial class MainWindow
{
    Lesson lesson;
    bool lessonIntro;
    int introTick, introIdx, lastStars;
    HashSet<string> lessonKeyCache;
    string lessonKeyFor;

    const string StarFull = "", StarEmpty = "";

    // =====================================================================
    // Lesson flow: intro → drill → stars
    // =====================================================================
    void OpenLesson(Lesson l)
    {
        lesson = l;
        lessonIntro = true;
        GoTo(Page.Lesson);
    }

    void StartDrill()
    {
        if (lesson == null) return;
        lessonIntro = false;
        Sound.Play(Snd.Tick);
        NewTest();
        Keyboard.Focus(this);
    }

    void IntroStart_Click(object s, RoutedEventArgs e) => StartDrill();
    void Map_Click(object s, RoutedEventArgs e) => GoTo(Page.Course);

    void LessonContinue()
    {
        if (lastStars > 0)
        {
            var next = Course.Next(lesson);
            if (next != null) OpenLesson(next);
            else GoTo(Page.Course);
        }
        else { lessonIntro = false; NewTest(); }
    }

    HashSet<string> LessonKeys()
    {
        if (lessonKeyFor != lesson?.Id)
        {
            lessonKeyFor = lesson?.Id;
            lessonKeyCache = lesson == null ? new() : lesson.Allowed.Select(Fingers.KeyId).ToHashSet();
        }
        return lessonKeyCache;
    }

    void SetLessonHeader()
    {
        var u = Course.UnitOf(lesson);
        LessonKicker.Text = (u.Number == 0 ? "BEFORE YOU BEGIN" : $"UNIT {u.Number}") + $"  ·  LESSON {lesson.Number} OF {Course.Total}";
        LessonTitle.Text = lesson.Title;
        string goal = $"Goal  {lesson.MinAcc:0}% accuracy";
        if (lesson.MinWpm > 0) goal += $"  ·  {lesson.MinWpm:0} wpm";
        int st = P.StarsOf(lesson.Id);
        if (st > 0) goal += $"      best  {new string('★', st)}{new string('☆', 3 - st)}";
        LessonGoal.Text = goal;
    }

    void ShowIntro()
    {
        SetLessonHeader();
        IntroView.Visibility = Visibility.Visible;
        IntroStart.Visibility = Visibility.Visible;
        TypePage.RowDefinitions[6].Height = new GridLength(0);
        SurfaceHost.Visibility = Visibility.Collapsed;
        HintRow.Visibility = Visibility.Collapsed;
        LiveRow.Visibility = Visibility.Hidden;
        LearnStrip.Visibility = Visibility.Collapsed;
        KbBox.Visibility = Visibility.Visible;
        LeftHandHost.Visibility = RightHandHost.Visibility = Visibility.Visible;

        IntroText.Children.Clear();
        for (int i = 0; i < lesson.Intro.Length; i++)
        {
            var t = Ui.Text(lesson.Intro[i], 15.5, i == 0 ? "TextBrush" : "SubBrush");
            t.TextAlignment = TextAlignment.Center;
            t.LineHeight = 24;
            t.Margin = new Thickness(0, 0, 0, 10);
            IntroText.Children.Add(t);
        }

        IntroKeys.Children.Clear();
        foreach (char c in lesson.NewKeys.Distinct())
        {
            var f = Fingers.Of(Fingers.KeyId(c));
            var sp = new StackPanel();
            var key = Ui.Text(c.ToString(), 22, "TextBrush", FontWeights.Medium, Ui.Display);
            key.HorizontalAlignment = HorizontalAlignment.Center;
            sp.Children.Add(key);
            var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(new Shapes.Ellipse { Width = 7, Height = 7, Fill = new SolidColorBrush(Fingers.ColorOf(f)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) });
            row.Children.Add(Ui.Text(Fingers.Name(f), 12, "SubBrush"));
            sp.Children.Add(row);
            if (Fingers.NeedsShift(c))
            {
                var sh = Ui.Text(Fingers.IsLeft(f) ? "+ right shift" : "+ left shift", 11.5, "SubBrush");
                sh.HorizontalAlignment = HorizontalAlignment.Center;
                sh.Opacity = 0.75;
                sp.Children.Add(sh);
            }
            var card = Ui.Card(sp, new Thickness(12, 7, 12, 8), 14);
            card.MinWidth = 88;
            card.Margin = new Thickness(5);
            IntroKeys.Children.Add(card);
        }
        IntroKeys.Visibility = IntroKeys.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

        introTick = 0; introIdx = 0;
        Ui.FadeIn(IntroView, 12, 420);
        UpdateKeyboard();
    }

    /// While the intro is open, the keyboard and hands slowly cycle through the new keys.
    void IntroKeyboard()
    {
        var nk = lesson.NewKeys.Distinct().ToArray();
        char? demo = nk.Length > 0 ? nk[introIdx % nk.Length] : null;
        string demoId = demo is char d ? Fingers.KeyId(d) : null;
        string shiftId = demo is char d2 && Fingers.NeedsShift(d2) ? (Fingers.IsLeft(Fingers.Of(demoId)) ? "rshift" : "lshift") : null;
        var allowed = LessonKeys();
        foreach (var (id, b) in keys)
        {
            var st = KeyState.Normal;
            if (id == demoId || id == shiftId) st = KeyState.Next;
            else if (id.Length == 1 && !allowed.Contains(id)) st = KeyState.Locked;
            KeyboardView.Style(b, st, true);
        }
        HandView.Show(leftHand, rightHand, demo);
    }

    (int stars, string note, long xp) LessonDone(TypeResult r, long xp)
    {
        int s = Course.Stars(lesson, r.Wpm, r.Acc);
        int prev = P.StarsOf(lesson.Id);
        bool wasComplete = P.CourseComplete;
        lastStars = s;
        if (s > prev)
        {
            P.CourseStars[lesson.Id] = s;
            xp += (s - prev) * 30;
        }
        if (s > 0 && r.Wpm > (P.CourseBestWpm.TryGetValue(lesson.Id, out var bw) ? bw : 0))
            P.CourseBestWpm[lesson.Id] = Math.Round(r.Wpm, 1);

        string note;
        if (s == 0)
        {
            var miss = new List<string>();
            if (r.Acc < lesson.MinAcc) miss.Add($"{lesson.MinAcc - r.Acc:0.#}% more accuracy");
            if (r.Wpm < lesson.MinWpm) miss.Add($"{lesson.MinWpm - r.Wpm:0} more wpm");
            string tip = r.Acc < lesson.MinAcc
                ? "Slow down a little — accuracy comes first, speed follows on its own."
                : "Your accuracy is there. Now trust your fingers and keep an even rhythm.";
            note = $"Not yet. You needed {string.Join(" and ", miss)}. {tip} Press enter to go again.";
        }
        else
        {
            var next = Course.Next(lesson);
            var u = Course.UnitOf(lesson);
            bool unitDone = prev == 0 && u.Lessons.All(l => P.StarsOf(l.Id) > 0);
            if (!wasComplete && P.CourseComplete)
            {
                xp += 500;
                note = "You finished the whole course. You type with ten fingers now — for real. Endless is open: it never ends, and it only gets harder.";
                ShowToast("Course complete", "you're a master");
            }
            else if (unitDone)
            {
                xp += 120;
                note = $"Unit complete — you earned \"{u.Rank}\". " + (next != null ? $"Next up: {next.Title}." : "");
                ShowToast("Unit complete", u.Rank);
            }
            else
            {
                string more = s < 3 ? (s == 1 ? " Replay it any time for more stars." : " One more star for a perfect run.") : " Flawless.";
                note = next != null ? $"Passed.{more} Next up: {next.Title}. Press enter." : $"Passed.{more}";
            }
        }
        return (s, note, xp);
    }

    void ShowStars(int stars)
    {
        bool lessonResult = stars >= 0;
        ResStarsBox.Visibility = lessonResult ? Visibility.Visible : Visibility.Collapsed;
        MapBtn.Visibility = lessonResult ? Visibility.Visible : Visibility.Collapsed;
        NextBtn.ToolTip = !lessonResult ? "Next test  (tab / enter)" : stars > 0 ? "Next lesson  (enter)" : "Try again  (enter)";
        if (!lessonResult) return;

        ResStars.Children.Clear();
        for (int i = 0; i < 3; i++)
        {
            bool on = i < stars;
            var t = new TextBlock
            {
                Text = on ? StarFull : StarEmpty, FontFamily = new FontFamily(Ui.IconFont), FontSize = i == 1 ? 54 : 42,
                Margin = new Thickness(8, i == 1 ? 0 : 14, 8, 0), RenderTransformOrigin = new Point(0.5, 0.5),
            };
            t.SetResourceReference(TextBlock.ForegroundProperty, on ? "AccentBrush" : "HairlineBrush");
            if (on)
            {
                var sc = new ScaleTransform(0, 0);
                t.RenderTransform = sc;
                var a = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(520))
                {
                    BeginTime = TimeSpan.FromMilliseconds(180 + i * 160),
                    EasingFunction = new BackEase { Amplitude = 0.7, EasingMode = EasingMode.EaseOut },
                };
                sc.BeginAnimation(ScaleTransform.ScaleXProperty, a);
                sc.BeginAnimation(ScaleTransform.ScaleYProperty, a);
            }
            ResStars.Children.Add(t);
        }
        ResStarsLabel.Text = stars switch { 0 => "Not yet", 1 => "Passed", 2 => "Great run", _ => "Perfect" };
    }

    // =====================================================================
    // Course map
    // =====================================================================
    void BuildCourse()
    {
        var body = CourseBody;
        body.Children.Clear();
        int total = Course.Total, done = P.CourseDone, stars = P.TotalStars;
        var current = P.CourseCurrent;

        // ---------- hero ----------
        var hero = new Grid();
        hero.ColumnDefinitions.Add(new ColumnDefinition());
        hero.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(Ui.Text("THE COURSE", 12, "AccentBrush", FontWeights.SemiBold));
        left.Children.Add(Ui.Text(done == 0 ? "Zero to ten fingers." : P.CourseComplete ? "You did it." : "Keep going.", 36, "TextBrush", FontWeights.SemiBold, Ui.Display));
        string sub = done == 0
            ? "Never typed with ten fingers? Perfect. This takes you from where your hands rest to 80 words a minute, one small step at a time. Lesson one takes five minutes."
            : P.CourseComplete
                ? "Every lesson cleared. Replay any of them for three stars, or keep climbing in Endless."
                : $"{done} of {total} lessons  ·  {stars} of {total * 3} stars  ·  {Course.UnitOf(current).Title.ToLowerInvariant()}";
        var subT = Ui.Text(sub, 15, "SubBrush");
        subT.Margin = new Thickness(0, 6, 30, 0); subT.LineHeight = 23;
        left.Children.Add(subT);

        var bar = new Grid { Height = 6, Margin = new Thickness(0, 18, 30, 0) };
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, done), GridUnitType.Star) });
        bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, total - done), GridUnitType.Star) });
        var track = new Border { CornerRadius = new CornerRadius(3) }.Ref(Border.BackgroundProperty, "Surface2Brush");
        Grid.SetColumnSpan(track, 2);
        var fill = new Border { CornerRadius = new CornerRadius(3) }.Ref(Border.BackgroundProperty, "AccentBrush");
        bar.Children.Add(track); bar.Children.Add(fill);
        left.Children.Add(bar);
        hero.Children.Add(left);

        var right = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var go = new Button { Style = (Style)FindResource("Primary") };
        go.Content = current == null ? "Go to Endless" : done == 0 ? "Start lesson 1" : "Continue";
        go.Click += (_, _) => { if (current == null) GoTo(Page.Endless); else OpenLesson(current); };
        right.Children.Add(go);
        if (current != null)
        {
            var nx = Ui.Text($"Lesson {current.Number}  ·  {current.Title}  ·  or press enter", 12.5, "SubBrush");
            nx.HorizontalAlignment = HorizontalAlignment.Center; nx.Margin = new Thickness(0, 9, 0, 0);
            right.Children.Add(nx);
        }
        Grid.SetColumn(right, 1);
        hero.Children.Add(right);
        var heroCard = Ui.Card(hero, new Thickness(32, 28, 32, 28), 22);
        heroCard.Margin = new Thickness(0, 6, 0, 0);
        body.Children.Add(heroCard);

        // ---------- units ----------
        FrameworkElement scrollTo = null;
        foreach (var u in Course.Units)
        {
            int ud = u.Lessons.Count(l => P.StarsOf(l.Id) > 0);
            bool here = current != null && u.Lessons.Contains(current);

            var head = new Grid { Margin = new Thickness(4, 40, 4, 14) };
            head.ColumnDefinitions.Add(new ColumnDefinition());
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var hl = new StackPanel();
            hl.Children.Add(Ui.Text(u.Number == 0 ? "BEFORE YOU BEGIN" : $"UNIT {u.Number}", 12, here ? "AccentBrush" : "SubBrush", FontWeights.SemiBold));
            hl.Children.Add(Ui.Text(u.Title, 24, "TextBrush", FontWeights.SemiBold, Ui.Display));
            var us = Ui.Text(u.Sub, 14, "SubBrush"); us.Margin = new Thickness(0, 2, 0, 0);
            hl.Children.Add(us);
            head.Children.Add(hl);

            var hr = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Right };
            bool unitDone = ud == u.Lessons.Length;
            var badge = new Border { CornerRadius = new CornerRadius(9), Padding = new Thickness(10, 4, 10, 5), HorizontalAlignment = HorizontalAlignment.Right };
            badge.SetResourceReference(Border.BackgroundProperty, unitDone ? "AccentSoftBrush" : "Surface2Brush");
            badge.Child = Ui.Text(unitDone ? $"✓  {u.Rank}" : $"earns  {u.Rank}", 12, unitDone ? "AccentBrush" : "SubBrush", FontWeights.SemiBold);
            hr.Children.Add(badge);
            var cnt = Ui.Text($"{ud} of {u.Lessons.Length} done", 12.5, "SubBrush");
            cnt.HorizontalAlignment = HorizontalAlignment.Right; cnt.Margin = new Thickness(0, 6, 2, 0);
            hr.Children.Add(cnt);
            Grid.SetColumn(hr, 1);
            head.Children.Add(hr);
            body.Children.Add(head);
            if (here) scrollTo = head;

            var wrap = new WrapPanel();
            foreach (var l in u.Lessons) wrap.Children.Add(LessonCard(l, current));
            body.Children.Add(wrap);
        }

        // ---------- graduation ----------
        var grad = new StackPanel();
        grad.Children.Add(Ui.Text("AFTER THE FINAL EXAM", 12, "AccentBrush", FontWeights.SemiBold));
        grad.Children.Add(Ui.Text("Endless", 24, "TextBrush", FontWeights.SemiBold, Ui.Display));
        var gt = Ui.Text("Graduates move on to Endless: level after level, each a little faster and a little more precise. It has no last level — you just keep getting better.", 14.5, "SubBrush");
        gt.Margin = new Thickness(0, 4, 0, 0); gt.LineHeight = 22;
        grad.Children.Add(gt);
        var gc = Ui.Card(grad, new Thickness(28, 22, 28, 24), 20);
        gc.Margin = new Thickness(0, 44, 0, 0);
        gc.Opacity = P.CourseComplete ? 1 : 0.6;
        body.Children.Add(gc);

        // land on the unit you're in
        CoursePage.ScrollToTop();
        if (scrollTo != null && current != null && current.Number > 4)
            Dispatcher.BeginInvoke(() =>
            {
                var pt = scrollTo.TranslatePoint(new Point(0, 0), CourseBody);
                CoursePage.ScrollToVerticalOffset(Math.Max(0, pt.Y - 30));
            }, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    FrameworkElement LessonCard(Lesson l, Lesson current)
    {
        int st = P.StarsOf(l.Id);
        bool isCur = current != null && l == current;
        bool open = P.LessonOpen(l);

        var g = new Grid();
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        g.RowDefinitions.Add(new RowDefinition());
        g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        string fg = isCur ? "OnAccentBrush" : "TextBrush";
        string sub = isCur ? "OnAccentBrush" : "SubBrush";
        var top = new Grid();
        var num = Ui.Text(l.Number.ToString("00"), 12, sub, FontWeights.SemiBold);
        if (isCur) num.Opacity = 0.75;
        top.Children.Add(num);
        if (!open)
        {
            var lk = new TextBlock { Text = "", FontFamily = new FontFamily(Ui.IconFont), FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right };
            lk.SetResourceReference(TextBlock.ForegroundProperty, "SubBrush");
            top.Children.Add(lk);
        }
        else if (l.NewKeys.Length is > 0 and <= 7)
        {
            var nk = Ui.Text(string.Join(" ", l.NewKeys.ToCharArray()), 12, sub, FontWeights.Medium, "Cascadia Mono, Consolas");
            nk.HorizontalAlignment = HorizontalAlignment.Right;
            if (isCur) nk.Opacity = 0.8;
            top.Children.Add(nk);
        }
        g.Children.Add(top);

        var title = Ui.Text(l.Title, 15, fg, FontWeights.SemiBold);
        title.Margin = new Thickness(0, 6, 0, 0);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        title.MaxHeight = 40;
        Grid.SetRow(title, 1);
        g.Children.Add(title);

        FrameworkElement bottom;
        if (isCur)
            bottom = Ui.Text(st > 0 ? "Replay  →" : "Start  →", 13, "OnAccentBrush", FontWeights.SemiBold);
        else
        {
            var stars = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 0; i < 3; i++)
            {
                var t = new TextBlock { Text = i < st ? StarFull : StarEmpty, FontFamily = new FontFamily(Ui.IconFont), FontSize = 13, Margin = new Thickness(0, 0, 4, 0) };
                t.SetResourceReference(TextBlock.ForegroundProperty, i < st ? "AccentBrush" : "HairlineBrush");
                stars.Children.Add(t);
            }
            bottom = stars;
        }
        Grid.SetRow(bottom, 2);
        g.Children.Add(bottom);

        var card = new Border
        {
            Width = 178, Height = 112, CornerRadius = new CornerRadius(16), Padding = new Thickness(16, 13, 16, 13),
            Margin = new Thickness(0, 0, 12, 12), BorderThickness = new Thickness(1), Child = g,
            Cursor = open ? Cursors.Hand : Cursors.Arrow, Opacity = open ? 1 : 0.45,
            ToolTip = open ? null : "Finish the lessons before this one to unlock it",
        };
        card.SetResourceReference(Border.BackgroundProperty, isCur ? "AccentBrush" : "SurfaceBrush");
        card.SetResourceReference(Border.BorderBrushProperty, isCur ? "AccentBrush" : "HairlineBrush");
        if (isCur) card.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Theme.AccentColor, BlurRadius = 24, ShadowDepth = 4, Opacity = 0.35 };
        if (open)
        {
            card.RenderTransformOrigin = new Point(0.5, 0.5);
            var sc = new ScaleTransform(1, 1);
            card.RenderTransform = sc;
            card.MouseEnter += (_, _) => { sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.03, TimeSpan.FromMilliseconds(180)) { EasingFunction = Ui.Ease }); sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.03, TimeSpan.FromMilliseconds(180)) { EasingFunction = Ui.Ease }); };
            card.MouseLeave += (_, _) => { sc.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)) { EasingFunction = Ui.Ease }); sc.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(220)) { EasingFunction = Ui.Ease }); };
            card.MouseLeftButtonUp += (_, _) => OpenLesson(l);
        }
        return card;
    }
}
