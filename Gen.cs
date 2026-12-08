namespace Cadence;

/// Generates practice text: learning drills, endless levels and speed tests.
public static class Gen
{
    static readonly Random R = new();

    public static readonly string[] Words = (
        "the be to of and a in that have it for not on with he as you do at this but his by from they we say her she or an will my one all would " +
        "there their what so up out if about who get which go me when make can like time no just him know take people into year your good some could " +
        "them see other than then now look only come its over think also back after use two how our work first well way even new want because any " +
        "these give day most us is was are has had did said made find here thing many where much through long down should still own world very life " +
        "child each while last might great old year off come since against right too mean same tell call need feel become leave put keep let begin seem " +
        "help talk turn start show hear play run move live believe hold bring happen write provide sit stand lose pay meet include continue set learn " +
        "change lead understand watch follow stop create speak read allow add spend grow open walk win offer remember love consider appear buy wait " +
        "serve die send expect build stay fall cut reach kill remain suggest raise pass sell require report decide pull ask lad dad sad salad flask " +
        "glass class fast last past hand land sand band head dead read lead side ride wide kind find mind line fine nine life wife knife light night " +
        "right sight fight might bright high sign design simple sample example family friend future garden market minute moment number office paper " +
        "people person picture place plant point power price problem program question reason record river road room school science second sense " +
        "service shape share short skill small smile sound space speed sport spring square stage star state step stone story street strong student " +
        "study style sugar summer table teacher team test thank theory third thought three today together tomorrow total touch tough toward town " +
        "track trade travel tree trouble true trust truth type under unit until upon value visit voice water weather week weight west whole window " +
        "winter woman wonder word worker yellow young zero zone quick quiet quite quality queen jump joke join judge juice jungle just justice keyboard " +
        "finger letter typing practice master focus target level score rank power energy rhythm flow habit patience calm steady accurate precise " +
        "brain muscle memory hands fingers home row reach stretch press release travel tactile switch click silent smooth light dark color rainbow " +
        "ocean mountain forest desert island valley canyon thunder storm breeze cloud sunset sunrise planet galaxy rocket orbit signal pixel screen " +
        "coffee bread apple orange lemon mango banana cherry grape melon pepper salt honey butter cheese pizza pasta rice soup salad dinner lunch " +
        "breakfast kitchen garden window door floor wall roof chair desk lamp clock phone camera music guitar piano drum song dance movie story book"
    ).Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();

    static T Pick<T>(IList<T> list) => list[R.Next(list.Count)];

    static string Cap(string w) => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..];

    // ---------------- learning ----------------
    public static string Learn(string unlocked, char focus, int count = 16)
    {
        var set = new HashSet<char>(unlocked);
        var cands = Words.Where(w => w.All(set.Contains)).ToList();
        var withFocus = cands.Where(w => w.Contains(focus)).ToList();
        var letters = unlocked.Where(char.IsLetter).ToArray();
        var puncts = unlocked.Where(c => !char.IsLetter(c)).ToArray();
        bool focusPunct = !char.IsLetter(focus);

        var output = new List<string>();
        for (int i = 0; i < count; i++)
        {
            double r = R.NextDouble();
            string w;
            if (!focusPunct && withFocus.Count > 0 && r < 0.45) w = Pick(withFocus);
            else if (cands.Count >= 12 && r < 0.8) w = Pick(cands);
            else w = Pseudo(letters, focusPunct ? '\0' : focus);

            if (focusPunct && R.NextDouble() < 0.55) w = Attach(w, focus, cands, letters);
            else if (puncts.Length > 0 && R.NextDouble() < 0.12) w = Attach(w, Pick(puncts), cands, letters);
            output.Add(w);
        }
        return string.Join(' ', output);
    }

    static string Attach(string w, char p, List<string> cands, char[] letters) => p switch
    {
        '/' => w + "/" + (cands.Count > 0 ? Pick(cands) : Pseudo(letters, '\0')),
        '\'' => R.Next(2) == 0 ? w + "'s" : "'" + w + "'",
        _ => w + p,
    };

    static string Pseudo(char[] letters, char focus)
    {
        var vowels = letters.Where(c => "aeiou".Contains(c)).ToArray();
        int len = R.Next(2, 6);
        var chars = new char[len];
        for (int i = 0; i < len; i++)
        {
            if (focus != '\0' && R.NextDouble() < 0.33) chars[i] = focus;
            else if (vowels.Length > 0 && i % 2 == 1 && R.NextDouble() < 0.7) chars[i] = Pick(vowels);
            else chars[i] = Pick(letters);
        }
        if (focus != '\0' && !chars.Contains(focus)) chars[R.Next(len)] = focus;
        return new string(chars);
    }

    // ---------------- endless ----------------
    public static readonly string[] Kinds = { "Words", "Capitals", "Punctuation", "Numbers", "Sentences", "Code & Symbols" };

    public static string KindOf(int level) => Kinds[(level - 1) % Kinds.Length];

    public static string Endless(int level)
    {
        int t = (level - 1) % Kinds.Length;
        int n = 14 + Math.Min(level / 3, 26);
        int maxLen = 4 + Math.Min(level / 4, 8);
        var pool = Words.Where(w => w.Length <= maxLen).ToList();
        var outp = new List<string>();

        switch (t)
        {
            case 0:
                for (int i = 0; i < n; i++) outp.Add(Pick(pool));
                break;
            case 1:
                for (int i = 0; i < n; i++)
                {
                    var w = Pick(pool); double r = R.NextDouble();
                    outp.Add(r < 0.08 && w.Length <= 4 ? w.ToUpperInvariant() : r < 0.5 ? Cap(w) : w);
                }
                break;
            case 2:
                string[] marks = { ",", ".", ";", ":", "!", "?" };
                for (int i = 0; i < n; i++)
                {
                    var w = Pick(pool); double r = R.NextDouble();
                    if (r < 0.06) w = w + "-" + Pick(pool);
                    else if (r < 0.12) w = "\"" + w + "\"";
                    else if (r < 0.17) w = "(" + w + ")";
                    else if (r < 0.22) w = w + "'s";
                    if (R.NextDouble() < 0.35) w += Pick(marks);
                    outp.Add(w);
                }
                break;
            case 3:
                for (int i = 0; i < n; i++)
                    outp.Add(R.NextDouble() < 0.4 ? Number() : Pick(pool));
                break;
            case 4:
                while (outp.Count < n)
                {
                    int len = R.Next(5, 12);
                    for (int i = 0; i < len; i++)
                    {
                        var w = Pick(pool);
                        if (i == 0) w = Cap(w);
                        if (i == len - 1) { double r = R.NextDouble(); w += r < 0.7 ? "." : r < 0.85 ? "?" : "!"; }
                        else if (i > 1 && R.NextDouble() < 0.12) w += ",";
                        outp.Add(w);
                    }
                }
                break;
            default:
                int snippets = 3 + Math.Min(level / 12, 5);
                for (int i = 0; i < snippets; i++) outp.Add(Code());
                break;
        }
        return string.Join(' ', outp);
    }

    static string Number() => R.Next(7) switch
    {
        0 => R.Next(0, 1000).ToString(),
        1 => R.Next(1900, 2031).ToString(),
        2 => $"{R.Next(1, 13)}:{R.Next(0, 60):00}",
        3 => $"${R.Next(1, 500)}.{R.Next(0, 100):00}",
        4 => $"{R.Next(1, 100)}%",
        5 => $"{R.Next(100, 1000)}-{R.Next(1000, 10000)}",
        _ => $"{R.Next(1, 10)}.{R.Next(0, 10)}",
    };

    static readonly string[] Vars = { "count", "total", "speed", "value", "index", "score", "level", "item", "user", "data" };
    static readonly string[] CodeTemplates =
    {
        "if ({v} > {n}) { {w} = {v} * 2; }",
        "for (int i = 0; i < {n}; i++) {w} += i;",
        "const {v} = {w} * {n} + 1;",
        "{v}.name = \"{x}\";",
        "return ({v} + {w}) / {n};",
        "list.push({ id: {n}, ok: true });",
        "{v} += {w} % {n};",
        "def {x}({v}): return {v} ** {n}",
        "while (!done) { {v}++; }",
        "print(f\"{{v}}: {{w}}\")",
        "{v}[i] = {w}[j] & 0xff;",
        "email = \"{x}@site.com\";",
        "#include <stdio.h>",
        "{v} = {w} ? {n} : -1;",
        "if ({v} != {w} && {n} >= 0) {}",
        "let {v} = [{n}, {n}, {n}];",
        "SELECT * FROM {x} WHERE id = {n};",
        "git commit -m \"fix {x}\"",
    };

    static string Code()
    {
        var s = Pick(CodeTemplates);
        while (s.Contains("{n}")) { int i = s.IndexOf("{n}"); s = s[..i] + R.Next(2, 100) + s[(i + 3)..]; }
        string v = Pick(Vars), w = Pick(Vars.Where(x => x != v).ToList()), x = Pick(Words.Where(q => q.Length is >= 3 and <= 6).ToList());
        return s.Replace("{v}", v).Replace("{w}", w).Replace("{x}", x);
    }

    public static string CodeLines(int n) => string.Join(' ', Enumerable.Range(0, n).Select(_ => Code()));

    // ---------------- speed test ----------------
    public static string Test(int n) => string.Join(' ', Enumerable.Range(0, n).Select(_ => Pick(Words)));

    public static string[] TypeWords(int n, bool punct, bool nums)
    {
        var list = new List<string>();
        bool capNext = punct;
        for (int i = 0; i < n; i++)
        {
            string w;
            if (nums && R.NextDouble() < 0.12)
                w = R.Next(3) == 0 ? R.Next(1900, 2031).ToString() : R.Next(0, 1000).ToString();
            else w = Pick(Words);

            if (punct)
            {
                if (capNext) { w = Cap(w); capNext = false; }
                double r = R.NextDouble();
                if (r < 0.09) { w += R.NextDouble() < 0.8 ? "." : R.NextDouble() < 0.5 ? "?" : "!"; capNext = true; }
                else if (r < 0.17) w += ",";
                else if (r < 0.19) w = "\"" + w + "\"";
                else if (r < 0.21) w = "(" + w + ")";
                else if (r < 0.23) w += ";";
                else if (r < 0.24) w += ":";
                else if (r < 0.25) w += "'s";
                else if (r < 0.26) w += "-" + Pick(Words);
            }
            list.Add(w);
        }
        return list.ToArray();
    }

    // Original short passages written for this app.
    public static readonly string[] Passages =
    {
        "The best way to get faster is to slow down until your hands stop guessing. Speed is just accuracy that has been repeated enough times to feel effortless.",
        "Rain had been falling since morning, and the city looked like a watercolor that someone forgot to let dry.",
        "She kept a small notebook in her coat pocket, not for big ideas, but for the tiny ones that tend to disappear before lunch.",
        "Every keyboard has a sound, and every sound has a rhythm. Find the rhythm and the words will follow it home.",
        "The old lighthouse no longer guided ships, but the town kept the lamp burning anyway, because some habits are worth more than their purpose.",
        "Good design is mostly subtraction. You keep removing things until the only thing left is the thing that matters.",
        "He planted the tree knowing he would never sit in its shade, which is the quietest kind of generosity there is.",
        "At three in the morning the server finally stopped complaining, and the whole team agreed never to speak of that deploy again.",
        "A cup of coffee, an empty page, and twenty minutes of silence can fix more problems than most meetings ever will.",
        "The train moved through the valley like a needle through fabric, stitching the small towns together one station at a time.",
        "Learning anything new feels clumsy at first. That clumsiness is not a sign you are failing; it is the sound of your brain rewiring itself.",
        "Never trust a recipe that says it takes five minutes. Somebody is not counting the dishes.",
        "The museum was nearly empty, so she sat in front of the same painting for an hour and noticed something new every few minutes.",
        "Your fingers already know where the keys are. The hard part is convincing your eyes to stop checking.",
        "We packed the car before sunrise, argued about the music for an hour, and then sang every word of the songs we pretended to hate.",
        "The cat watched the snow with deep suspicion, as if the sky had made a decision without consulting her first.",
        "Small improvements are invisible on any given day, and undeniable over a year. Keep showing up.",
        "There is a particular quiet that only happens in libraries, where hundreds of people are thinking very loudly without making a sound.",
        "The bridge was built in 1932, repaired in 1978, and is still, according to the locals, held together mostly by stubbornness.",
        "If the plan does not survive the first week, that is fine. The point of a plan is to give you something to change.",
        "Somewhere between the second and third draft, the story stopped being about the robot and started being about the girl who fixed it.",
        "The market opened at dawn: crates of oranges, baskets of bread, and a man selling umbrellas with the confidence of someone who had checked the forecast.",
        "Typing well is a lot like playing music. Nobody remembers the notes you hit; they remember how it flowed.",
        "Write the first sentence badly. Then write the second one a little better. Most beginnings are just warm-ups we forgot to delete.",
    };

    public static string[] Prose() => Pick(Passages).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    // ---------------- layout ----------------
    /// Splits text into display lines. Each entry is (index of first char, line text incl. trailing space).
    public static List<(int start, string text)> Wrap(string text, int width)
    {
        var lines = new List<(int, string)>();
        int start = 0;
        while (start < text.Length)
        {
            int end = Math.Min(text.Length, start + width);
            if (end < text.Length)
            {
                int sp = text.LastIndexOf(' ', end - 1, end - start);
                if (sp > start) end = sp + 1;
            }
            lines.Add((start, text[start..end]));
            start = end;
        }
        return lines;
    }
}
