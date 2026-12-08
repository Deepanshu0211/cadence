using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Cadence;

public class TypeResult
{
    public double Wpm, Raw, Acc, Consistency, Seconds;
    public int Correct, Incorrect, Extra, Missed, CorrectChars, Words;
    public List<double> WpmSeries = new(), RawSeries = new();
    public List<int> ErrSeries = new();
}

/// The text you type into: word-based like a modern typing test, with a gliding caret,
/// three visible lines that scroll softly, red underlines for missed words and a "shake" on errors.
public class TypingSurface : Grid
{
    public List<string> Words { get; private set; } = new();
    readonly List<string> typed = new() { "" };
    int wi;

    public bool StopOnError, Zen;
    public Func<IEnumerable<string>> MoreWords;
    public string CaretStyle = "line";
    public bool Smooth = true;

    public event Action Started;
    public event Action<TypeResult> Done;
    public event Action<char, bool, double> KeyTyped;   // expected char, correct?, ms since previous key
    public event Action Changed;

    DateTime? start; DateTime lastKey, end;
    int keystrokes, wrongKeystrokes, sampled, secRaw, secErr;
    readonly List<double> wpmSeries = new(), rawSeries = new();
    readonly List<int> errSeries = new();

    public bool Finished { get; private set; }
    public bool Running => start != null && !Finished;
    public int WordIndex => wi;
    public double Elapsed => start == null ? 0 : ((Finished ? end : DateTime.Now) - start.Value).TotalSeconds;

    // ---- visuals ----
    readonly Canvas scroller = new();
    readonly StackPanel linesPanel = new();
    readonly Rectangle caret = new() { IsHitTestVisible = false, RadiusX = 1.5, RadiusY = 1.5 };
    readonly TranslateTransform scroll = new(), shake = new();
    readonly List<WordVis> vis = new();
    int[] lineOfWord = Array.Empty<int>();
    double lineH = 48, charW = 18;
    FontFamily font = new("Cascadia Mono");
    double size = 30;
    bool blinking;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    TextDecorationCollection errDeco;

    sealed class WordVis
    {
        public TextBlock Line;
        public Run Anchor;
        public readonly List<Run> Chars = new();
        public readonly List<Run> Extras = new();
    }

    public TypingSurface()
    {
        ClipToBounds = true;
        var tg = new TransformGroup();
        tg.Children.Add(shake);
        tg.Children.Add(scroll);
        scroller.RenderTransform = tg;
        scroller.Children.Add(linesPanel);
        scroller.Children.Add(caret);
        Children.Add(scroller);
        caret.SetResourceReference(Shape.FillProperty, "AccentBrush");
        SizeChanged += (_, e) => { if (Math.Abs(e.PreviousSize.Width - e.NewSize.Width) > 1) Layout(); };
        timer.Tick += (_, _) => Tick();
        timer.Start();
        Theme.Changed += () => Layout();
    }

    public void SetFont(string family, double sz)
    {
        font = new FontFamily(family);
        size = sz;
        Layout();
    }

    public void Load(IEnumerable<string> words)
    {
        Words = words.ToList();
        if (Words.Count == 0) Words.Add("");
        typed.Clear(); typed.Add("");
        wi = 0;
        start = null; Finished = false;
        keystrokes = wrongKeystrokes = sampled = secRaw = secErr = 0;
        wpmSeries.Clear(); rawSeries.Clear(); errSeries.Clear();
        scroll.BeginAnimation(TranslateTransform.YProperty, null);
        scroll.Y = 0;
        Layout();
        Changed?.Invoke();
    }

    // ===================== layout =====================
    public void Layout()
    {
        if (ActualWidth < 50) return;
        lineH = Math.Round(size * 1.65);
        Height = lineH * 3;
        var tf = new Typeface(font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double W(string s) => new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, size, Brushes.Black, dpi).WidthIncludingTrailingWhitespace;
        double spaceW = W(" ");
        charW = W("m");
        double maxW = ActualWidth - charW;

        var err = (Brush)Application.Current.Resources["ErrorBrush"];
        errDeco = new TextDecorationCollection { new TextDecoration(TextDecorationLocation.Underline, new Pen(err, 2), 3, TextDecorationUnit.Pixel, TextDecorationUnit.Pixel) };

        linesPanel.Children.Clear();
        linesPanel.Width = ActualWidth;
        vis.Clear();
        lineOfWord = new int[Words.Count];
        TextBlock line = NewLine();
        double x = 0;
        int lineIdx = 0;
        for (int i = 0; i < Words.Count; i++)
        {
            string w = Words[i];
            string t = i < typed.Count ? typed[i] : "";
            double ww = W(t.Length > w.Length ? w + t[w.Length..] : w);
            if (x > 0 && x + ww > maxW) { line = NewLine(); x = 0; lineIdx++; }
            var v = new WordVis { Line = line };
            if (w.Length == 0)
            {
                v.Anchor = new Run("");
                line.Inlines.Add(v.Anchor);
            }
            foreach (char c in w)
            {
                var r = new Run(c.ToString());
                r.SetResourceReference(TextElement.ForegroundProperty, "SubBrush");
                line.Inlines.Add(r);
                v.Chars.Add(r);
            }
            v.Anchor ??= v.Chars[0];
            if (i < Words.Count - 1) line.Inlines.Add(new Run(" "));
            vis.Add(v);
            lineOfWord[i] = lineIdx;
            x += ww + spaceW;
        }
        for (int i = 0; i <= Math.Min(wi, Words.Count - 1); i++) Paint(i);
        UpdateScroll(false);
        UpdateCaret(false);
    }

    TextBlock NewLine()
    {
        var tb = new TextBlock
        {
            FontFamily = font,
            FontSize = size,
            LineHeight = lineH,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Height = lineH,
            TextWrapping = TextWrapping.NoWrap,
        };
        linesPanel.Children.Add(tb);
        return tb;
    }

    void Paint(int i)
    {
        if (i >= vis.Count) return;
        var v = vis[i];
        string w = Words[i], t = i < typed.Count ? typed[i] : "";
        bool past = i < wi;
        for (int j = 0; j < v.Chars.Count; j++)
        {
            string key = j < t.Length ? (t[j] == w[j] ? "TextBrush" : "ErrorBrush") : "SubBrush";
            if (Zen) key = "TextBrush";
            v.Chars[j].SetResourceReference(TextElement.ForegroundProperty, key);
        }
        foreach (var r in v.Extras) v.Line.Inlines.Remove(r);
        v.Extras.Clear();
        if (t.Length > w.Length)
        {
            Inline anchor = v.Chars.Count > 0 ? v.Chars[^1] : v.Anchor;
            foreach (char c in t[w.Length..])
            {
                var r = new Run(c.ToString());
                r.SetResourceReference(TextElement.ForegroundProperty, "ErrorExtraBrush");
                v.Line.Inlines.InsertAfter(anchor, r);
                anchor = r;
                v.Extras.Add(r);
            }
        }
        bool wrong = past && t != w && !Zen;
        foreach (var r in v.Chars) r.TextDecorations = wrong ? errDeco : null;
        foreach (var r in v.Extras) r.TextDecorations = wrong ? errDeco : null;
    }

    // ===================== caret & scroll =====================
    void UpdateCaret(bool animate)
    {
        if (vis.Count == 0 || !IsLoaded) return;
        linesPanel.UpdateLayout();
        var v = vis[Math.Min(wi, vis.Count - 1)];
        string t = wi < typed.Count ? typed[wi] : "";
        TextPointer tp; LogicalDirection dir = LogicalDirection.Forward;
        if (t.Length < v.Chars.Count) tp = v.Chars[t.Length].ContentStart;
        else
        {
            Run last = v.Extras.Count > 0 ? v.Extras[^1] : v.Chars.Count > 0 ? v.Chars[^1] : v.Anchor;
            tp = last.ContentEnd; dir = LogicalDirection.Backward;
        }
        Rect r = tp.GetCharacterRect(dir);
        if (r.IsEmpty) return;
        Point p = v.Line.TranslatePoint(r.TopLeft, linesPanel);
        double mid = p.Y + r.Height / 2;

        double w, h, x = p.X, y;
        switch (CaretStyle)
        {
            case "block": w = charW; h = size * 1.2; y = mid - h / 2; caret.Opacity = 0.28; break;
            case "underline": w = charW; h = 3; y = mid + size * 0.55; caret.Opacity = 1; break;
            default: w = 2.5; h = size * 1.15; y = mid - h / 2; x -= 1; caret.Opacity = 1; break;
        }
        caret.Width = w; caret.Height = h;
        Move(Canvas.LeftProperty, x, animate);
        Move(Canvas.TopProperty, y, animate);
    }

    void Move(DependencyProperty prop, double to, bool animate)
    {
        if (animate && Smooth)
        {
            caret.BeginAnimation(prop, new DoubleAnimation(to, TimeSpan.FromMilliseconds(90)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        }
        else
        {
            caret.BeginAnimation(prop, null);
            caret.SetValue(prop, to);
        }
    }

    void UpdateScroll(bool animate)
    {
        if (lineOfWord.Length == 0) return;
        int line = lineOfWord[Math.Min(wi, lineOfWord.Length - 1)];
        double target = -Math.Max(0, line - 1) * lineH;
        if (Math.Abs(scroll.Y - target) < 0.5 && scroll.HasAnimatedProperties == false) return;
        if (animate)
            scroll.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        else
        {
            scroll.BeginAnimation(TranslateTransform.YProperty, null);
            scroll.Y = target;
        }
    }

    void Shake()
    {
        var a = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(260) };
        double[] xs = { -7, 6, -4, 3, -1.5, 0 };
        for (int i = 0; i < xs.Length; i++)
            a.KeyFrames.Add(new EasingDoubleKeyFrame(xs[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(40 * (i + 1)))));
        shake.BeginAnimation(TranslateTransform.XProperty, a);
    }

    void SetBlink(bool on)
    {
        if (on == blinking) return;
        blinking = on;
        if (on)
            caret.BeginAnimation(OpacityProperty, new DoubleAnimation(caret.Opacity, 0, TimeSpan.FromMilliseconds(530)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
        else
            caret.BeginAnimation(OpacityProperty, null);
    }

    void Tick()
    {
        SetBlink(!Running || (DateTime.Now - lastKey).TotalMilliseconds > 650);
        if (Running) Sample(Elapsed);
    }

    // ===================== input =====================
    void Begin()
    {
        if (start != null) return;
        start = DateTime.Now;
        lastKey = start.Value;
        Started?.Invoke();
    }

    public char ExpectedChar
    {
        get
        {
            if (Finished || Zen || wi >= Words.Count) return '\0';
            string w = Words[wi], t = typed[wi];
            if (!w.StartsWith(t, StringComparison.Ordinal)) return '\0';
            if (t.Length < w.Length) return w[t.Length];
            return wi < Words.Count - 1 ? ' ' : '\0';
        }
    }

    public void TypeChar(char c)
    {
        if (Finished) return;
        if (c == ' ') { Space(); return; }
        Begin();
        var now = DateTime.Now;
        double ms = (now - lastKey).TotalMilliseconds;
        lastKey = now;
        SetBlink(false);
        keystrokes++; secRaw++;
        string w = Words[wi], t = typed[wi];

        if (Zen)
        {
            typed[wi] = t + c; Words[wi] = typed[wi];
            KeyTyped?.Invoke(c, true, ms);
            Layout();
            Changed?.Invoke();
            return;
        }

        bool ok = t.Length < w.Length && w[t.Length] == c && w.StartsWith(t, StringComparison.Ordinal);
        char expected = t.Length < w.Length ? w[t.Length] : ' ';
        if (!ok) { wrongKeystrokes++; secErr++; }
        KeyTyped?.Invoke(expected, ok, ms);
        if (!ok && StopOnError) { Shake(); Changed?.Invoke(); return; }
        if (t.Length >= w.Length + 12) return;

        typed[wi] = t + c;
        Paint(wi);
        UpdateCaret(true);
        if (wi == Words.Count - 1 && typed[wi] == w) { Finish(null); return; }
        Changed?.Invoke();
    }

    void Space()
    {
        string w = Words[wi], t = typed[wi];
        if (t.Length == 0) return;
        Begin();
        var now = DateTime.Now;
        double ms = (now - lastKey).TotalMilliseconds;
        lastKey = now;
        SetBlink(false);
        keystrokes++; secRaw++;

        if (Zen)
        {
            Words.Add(""); typed.Add(""); wi++;
            KeyTyped?.Invoke(' ', true, ms);
            Layout();
            UpdateScroll(true);
            Changed?.Invoke();
            return;
        }

        bool complete = t == w;
        if (!complete) { wrongKeystrokes++; secErr++; }
        KeyTyped?.Invoke(' ', complete, ms);
        if (!complete && StopOnError) { Shake(); Changed?.Invoke(); return; }
        if (wi == Words.Count - 1) { Finish(null); return; }

        wi++;
        if (typed.Count <= wi) typed.Add("");
        Paint(wi - 1);
        if (MoreWords != null && Words.Count - wi < 40)
        {
            Words.AddRange(MoreWords());
            Layout();
        }
        else Paint(wi);
        UpdateScroll(true);
        UpdateCaret(true);
        Changed?.Invoke();
    }

    public void Backspace(bool word)
    {
        if (Finished || start == null || StopOnError) return;
        string t = typed[wi];
        if (t.Length == 0)
        {
            if (wi == 0) return;
            if (!Zen && typed[wi - 1] == Words[wi - 1]) return;     // correct words are locked in
            if (typed.Count > wi) typed.RemoveAt(wi);
            if (Zen) { Words.RemoveAt(wi); }
            wi--;
            if (word) typed[wi] = "";
            if (Zen) { Words[wi] = typed[wi]; Layout(); }
            else { Paint(wi + 1); Paint(wi); }
        }
        else
        {
            typed[wi] = word ? "" : t[..^1];
            if (Zen) { Words[wi] = typed[wi]; Layout(); }
            else Paint(wi);
        }
        UpdateScroll(true);
        UpdateCaret(true);
        Changed?.Invoke();
    }

    // ===================== stats =====================
    int CorrectChars()
    {
        int c = 0;
        for (int i = 0; i < wi && i < Words.Count; i++)
            if (typed[i] == Words[i]) c += Words[i].Length + 1;
        if (wi < Words.Count)
        {
            string t = typed[wi], w = Words[wi];
            if (t.Length > 0 && w.StartsWith(t, StringComparison.Ordinal)) c += t.Length;
        }
        return c;
    }

    public double LiveWpm => Elapsed < 1 ? 0 : CorrectChars() / 5.0 / (Elapsed / 60.0);
    public int ZenWordCount => Words.Count(w => w.Length > 0);

    void Sample(double elapsed)
    {
        while (sampled < (int)elapsed)
        {
            sampled++;
            rawSeries.Add(secRaw * 12.0);
            errSeries.Add(secErr);
            wpmSeries.Add(CorrectChars() / 5.0 / (sampled / 60.0));
            secRaw = 0; secErr = 0;
        }
    }

    public void ForceFinish(double? limit = null)
    {
        if (!Finished && start != null) Finish(limit);
    }

    void Finish(double? limit)
    {
        if (Finished) return;
        end = DateTime.Now;
        double secs = limit ?? (end - start!.Value).TotalSeconds;
        Sample(secs);
        double frac = secs - sampled;
        if (frac > 0.3)
        {
            rawSeries.Add(secRaw / frac * 12.0);
            errSeries.Add(secErr);
            wpmSeries.Add(CorrectChars() / 5.0 / (secs / 60.0));
        }
        Finished = true;
        SetBlink(true);

        var r = new TypeResult { Seconds = secs };
        double min = Math.Max(secs, 0.5) / 60.0;
        r.CorrectChars = CorrectChars();
        r.Wpm = r.CorrectChars / 5.0 / min;
        r.Raw = keystrokes / 5.0 / min;
        r.Acc = keystrokes == 0 ? 100 : 100.0 * (keystrokes - wrongKeystrokes) / keystrokes;
        for (int i = 0; i <= Math.Min(wi, Words.Count - 1); i++)
        {
            string w = Words[i], t = typed[i];
            for (int j = 0; j < Math.Max(w.Length, t.Length); j++)
            {
                if (j < t.Length && j < w.Length) { if (t[j] == w[j]) r.Correct++; else r.Incorrect++; }
                else if (j >= w.Length) r.Extra++;
                else if (i < wi) r.Missed++;
            }
        }
        r.Words = Zen ? ZenWordCount : wi + 1;
        r.WpmSeries = wpmSeries.ToList();
        r.RawSeries = rawSeries.ToList();
        r.ErrSeries = errSeries.ToList();
        if (rawSeries.Count >= 2)
        {
            double mean = rawSeries.Average();
            double sd = Math.Sqrt(rawSeries.Sum(v => (v - mean) * (v - mean)) / rawSeries.Count);
            r.Consistency = mean <= 0 ? 0 : 100 * (1 - Math.Tanh(sd / mean));
        }
        else r.Consistency = 100;
        Done?.Invoke(r);
    }
}
