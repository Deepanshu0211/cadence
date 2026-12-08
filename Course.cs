namespace Cadence;

public enum DrillKind { Keys, Words, Sentences, Fixed, Prose }

public record Lesson(string Id, int Number, string Title, string NewKeys, string Allowed, DrillKind Kind,
                     double MinAcc, double MinWpm, int Count, string[] Intro, string[] Fixed);

public record Unit(int Number, string Title, string Sub, string Rank, Lesson[] Lessons);

/// "Zero to master": a structured ten-finger course. Each lesson introduces a few keys,
/// explains which finger owns them, then drills them until they stick.
public static class Course
{
    public static readonly List<Unit> Units = Build();
    public static IEnumerable<Lesson> All => Units.SelectMany(u => u.Lessons);
    public static int Total => All.Count();
    public static Lesson Find(string id) => All.FirstOrDefault(l => l.Id == id);
    public static Unit UnitOf(Lesson l) => Units.First(u => u.Lessons.Contains(l));

    public static Lesson Next(Lesson l)
    {
        var all = All.ToList();
        int i = all.IndexOf(l);
        return i >= 0 && i + 1 < all.Count ? all[i + 1] : null;
    }

    public static int Stars(Lesson l, double wpm, double acc)
    {
        if (acc < l.MinAcc || wpm < l.MinWpm) return 0;
        int s = 1;
        double a2 = l.MinAcc + (100 - l.MinAcc) / 2;
        if (acc >= a2 && wpm >= Math.Max(l.MinWpm * 1.2, l.MinWpm + 3)) s = 2;
        if (acc >= Math.Max(98, a2) && wpm >= Math.Max(l.MinWpm * 1.45, l.MinWpm + 8)) s = 3;
        return s;
    }

    // ============================== curriculum ==============================
    sealed class B
    {
        public string Allowed = "";
        public readonly List<Unit> Units = new();
        List<Lesson> cur;
        string title, sub, rank;
        int n;

        public void U(string t, string s, string r) { Flush(); cur = new(); title = t; sub = s; rank = r; }
        public void Flush() { if (cur != null) Units.Add(new Unit(Units.Count, title, sub, rank, cur.ToArray())); }

        public void L(string t, string keys, DrillKind k, double acc, double wpm, int count, string[] fixedText, params string[] intro)
        {
            foreach (char c in keys) if (!Allowed.Contains(c)) Allowed += c;
            n++;
            cur.Add(new Lesson($"c{n}", n, t, keys, Allowed, k, acc, wpm, count, intro, fixedText));
        }
    }

    static List<Unit> Build()
    {
        var b = new B();

        b.U("Start here", "How to sit, where your fingers live, and the one rule that matters.", "Beginner");
        b.L("Sit like you mean it", "fj", DrillKind.Keys, 80, 0, 14, null,
            "Sit up, feet flat, screen at eye level. Let your elbows hang loose at your sides and keep your wrists floating just above the desk — never resting on it while you type.",
            "Find the two keys with little bumps: F and J. Put your left index finger on F and your right index finger on J. Those bumps let you find home without looking, forever.",
            "Now just press F and J. Slowly. Speed doesn't matter here at all.");
        b.L("Home row", "dksla;", DrillKind.Keys, 85, 0, 16, null,
            "Keep your index fingers on F and J and let the rest fall naturally: left hand on A S D F, right hand on J K L ;. This is the home row — every finger returns here after every key.",
            "Each finger owns its own keys. The coloured stripes on the keyboard below show which finger owns what, and the hands light up for every key.");
        b.L("Thumbs and space", "", DrillKind.Fixed, 85, 0, 18, new[] { "fj fj", "dk dk", "sl sl", "a; a;", "fjdk", "slfj", "asdf", "jkl;", "fdsa", ";lkj" },
            "Both thumbs rest lightly on the space bar. Use whichever thumb feels natural — most people use the right one.",
            "Tap space between each group without moving your other fingers off home.");
        b.L("Eyes up", "", DrillKind.Keys, 88, 4, 20, null,
            "This is the one rule that turns hunt-and-peck into real typing: don't look at your hands.",
            "It will feel slow and clumsy for a few days. That's normal — it's your brain building the map. Use the keyboard on screen instead of the one under your fingers.");

        b.U("The home row", "Real words using only the keys under your fingers.", "Home-row hero");
        b.L("Index fingers", "fj", DrillKind.Keys, 90, 6, 18, null, "Your index fingers are your strongest. F and J — feel the bumps, press, return.");
        b.L("Middle fingers", "dk", DrillKind.Keys, 90, 8, 18, null, "D and K belong to your middle fingers. Keep the index fingers resting on F and J while you press.");
        b.L("Ring fingers", "sl", DrillKind.Keys, 90, 8, 18, null, "S and L are for your ring fingers. They're weaker, so go gently — accuracy first.");
        b.L("Pinkies", "a;", DrillKind.Keys, 90, 8, 18, null, "A and ; are pinky keys. The pinky is your smallest finger, so it needs the most practice. Be patient with it.");
        b.L("First words", "", DrillKind.Words, 90, 10, 16, null, "Time for real words made only from home-row letters: ask, sad, fall, flask, salad. Say them in your head as you type.");
        b.L("G and H", "gh", DrillKind.Keys, 90, 10, 20, null,
            "G and H sit between your hands. Reach with your index fingers — left index stretches right to G, right index stretches left to H — then snap straight back home.");
        b.L("Home row words", "", DrillKind.Words, 92, 12, 22, null, "More words: glad, flash, half, shall, dash. Notice how your hands never leave the home row.");
        b.L("Home row exam", "", DrillKind.Words, 92, 14, 28, null, "Your first exam. 92% accuracy, 14 wpm. You've got this.");

        b.U("The top row", "Reaching up — and always coming back home.", "Top-row climber");
        b.L("E and I", "ei", DrillKind.Keys, 90, 10, 20, null, "Your middle fingers reach straight up: D to E, K to I. These are two of the most common letters in English.");
        b.L("R and U", "ru", DrillKind.Keys, 90, 10, 20, null, "Index fingers reach up and slightly left: F to R, J to U.");
        b.L("T and Y", "ty", DrillKind.Keys, 90, 10, 20, null, "Index fingers again, reaching up and in toward the middle: F to T, J to Y. Every reach ends with the finger snapping back home.");
        b.L("Top row so far", "", DrillKind.Words, 92, 13, 24, null, "Now the words start to feel like English: the, that, tree, rest, true.");
        b.L("W and O", "wo", DrillKind.Keys, 90, 10, 20, null, "Ring fingers reach up: S to W, L to O.");
        b.L("Q and P", "qp", DrillKind.Keys, 90, 10, 20, null, "Pinkies reach up: A to Q, ; to P. Small finger, big reach — go slowly.");
        b.L("Top row words", "", DrillKind.Words, 92, 14, 26, null, "Words using everything so far: quiet, power, story, people.");
        b.L("Top row exam", "", DrillKind.Words, 92, 16, 30, null, "Two rows down. 92% accuracy, 16 wpm.");

        b.U("The bottom row", "Reaching down. The last letters of the alphabet.", "Bottom-row builder");
        b.L("V and M", "vm", DrillKind.Keys, 90, 10, 20, null, "Index fingers reach down: F to V, J to M.");
        b.L("C and comma", "c,", DrillKind.Keys, 90, 10, 20, null, "Middle fingers reach down: D to C, K to the comma.");
        b.L("B and N", "bn", DrillKind.Keys, 90, 10, 20, null, "Index fingers reach down and in: F to B, J to N. B is a long stretch — that's fine.");
        b.L("X and period", "x.", DrillKind.Keys, 90, 10, 20, null, "Ring fingers reach down: S to X, L to the period.");
        b.L("Z and slash", "z/", DrillKind.Keys, 90, 10, 20, null, "Pinkies reach down: A to Z, ; to the slash. That's every letter of the alphabet. Seriously.");
        b.L("Bottom row words", "", DrillKind.Words, 92, 15, 28, null, "Words that live on the bottom row: become, number, cabin, maximum.");
        b.L("Every letter", "", DrillKind.Words, 93, 18, 32, null, "The whole alphabet, all ten fingers. 93% accuracy, 18 wpm.");

        b.U("Real words", "From letters to flow.", "Word smith");
        b.L("Common pairs", "", DrillKind.Fixed, 93, 18, 30, new[]
        {
            "th the that this then there", "he her here help hello", "in into inside find", "er ever very other under",
            "an and any many hand", "re are more there were", "on one only long song", "at that what late",
            "en then when even open", "nd and end hand mind", "ou our you out could", "st stay most first just",
        }, "Some letter pairs show up constantly: th, he, in, er, an. Typing them as one smooth motion — instead of two separate presses — is how fast typists get fast.");
        b.L("The 100 most common words", "", DrillKind.Words, 93, 20, 34, new[] { "common" }, "A huge part of everything you'll ever type is made of the same hundred words. Learn them by heart, or rather, by hand.");
        b.L("Longer words", "", DrillKind.Words, 93, 20, 30, new[] { "long" }, "Long words reward rhythm. Don't rush the start — keep an even beat all the way to the end.");
        b.L("Flow", "", DrillKind.Words, 94, 22, 40, null, "Forty words without a pause. Read one word ahead of the one you're typing.");

        b.U("Capitals", "Shift, and the opposite-hand rule.", "Capital typist");
        b.L("Left shift", "JKLHUIOPNMY", DrillKind.Words, 92, 16, 24, null,
            "To type a capital, hold Shift with the pinky of the opposite hand. Letters typed by your right hand get the left Shift.",
            "Hold left Shift with your left pinky, press the letter with your right hand, release both.");
        b.L("Right shift", "ASDFGQWERTZXCVB", DrillKind.Words, 92, 16, 24, null,
            "Mirror image: letters typed by your left hand get the right Shift, held with your right pinky. Never use one hand for both.");
        b.L("Names and places", "", DrillKind.Fixed, 92, 18, 26, new[]
        {
            "Maria", "London", "Tokyo", "Priya", "Paris", "Sam", "Delhi", "Oslo", "Nina", "Cairo", "Leo", "Lima", "Kenji",
            "Rome", "Ava", "Mumbai", "Berlin", "Omar", "Seoul", "Zoe", "Quito", "Ivan", "Vienna", "Hugo", "Jakarta", "Wendy",
        }, "Capitals at the start of words, all over the keyboard. Remember: opposite hand for Shift.");
        b.L("Sentences", "", DrillKind.Sentences, 93, 20, 34, null, "Capital letter at the start, period at the end, commas where you'd pause. Real writing.");

        b.U("Punctuation", "The small keys that make writing feel finished.", "Punctuation pro");
        b.L("Semicolon and colon", ";:", DrillKind.Words, 92, 16, 24, null, "The semicolon sits under your right pinky on the home row. Colon is the same key with left Shift.");
        b.L("Apostrophes and quotes", "'\"", DrillKind.Words, 92, 16, 24, null, "The apostrophe is one key right of the semicolon — right pinky stretches. Add left Shift for a double quote.");
        b.L("Questions and exclamations", "?!", DrillKind.Words, 92, 16, 24, null, "? is Shift + slash (right pinky, with left Shift). ! is Shift + 1 (left pinky up to the number row, with right Shift).");
        b.L("Dashes and brackets", "-()", DrillKind.Words, 92, 16, 24, null, "The hyphen is up at the top right, right pinky. Brackets are Shift + 9 and Shift + 0 — ring and pinky of the right hand.");
        b.L("Punctuated prose", "", DrillKind.Prose, 94, 24, 0, null, "Real passages with everything you've learned. Take your time — accuracy is still king.");

        b.U("Numbers", "The top row nobody learns properly. You will.", "Number cruncher");
        b.L("1 2 3 4 5", "12345", DrillKind.Keys, 90, 10, 22, null, "Your left hand covers 1 to 5: pinky on 1, ring on 2, middle on 3, index on 4 and 5. Reach up from home, then come back.");
        b.L("6 7 8 9 0", "67890", DrillKind.Keys, 90, 10, 22, null, "Right hand: index on 6 and 7, middle on 8, ring on 9, pinky on 0.");
        b.L("Numbers in text", "", DrillKind.Words, 92, 18, 30, null, "Years, prices, times, amounts — mixed in with words, the way they really appear.");
        b.L("Numbers exam", "", DrillKind.Words, 93, 20, 34, null, "No looking down at the number row. You've got this.");

        b.U("Symbols", "For coders, emails and everything in between.", "Symbol master");
        b.L("@ # $ %", "@#$%", DrillKind.Keys, 88, 8, 20, null, "Shift + 2, 3, 4, 5. Same fingers as the numbers, with right Shift.");
        b.L("^ & * ( )", "^&*", DrillKind.Keys, 88, 8, 20, null, "Shift + 6, 7, 8 — right hand, with left Shift.");
        b.L("_ + = [ ] { }", "_+=[]{}", DrillKind.Keys, 88, 8, 22, null, "The right pinky's neighbourhood. Equals and plus share a key, so do the brackets and braces.");
        b.L("\\ | < >","\\|<>", DrillKind.Keys, 88, 8, 20, null, "Backslash and pipe sit above Enter. Angle brackets are Shift + comma and period.");
        b.L("Lines of code", "", DrillKind.Fixed, 90, 18, 30, new[] { "code" }, "Real-looking code. Symbols, brackets and all. This is where most people's typing falls apart — not yours.");

        b.U("Speed", "Accuracy built the road. Now drive.", "Speedster");
        b.L("Rhythm", "", DrillKind.Words, 95, 28, 40, new[] { "common" }, "Fast typists aren't frantic — they're even. Aim for a steady beat, like a metronome, rather than bursts and pauses.");
        b.L("35 wpm", "", DrillKind.Words, 95, 35, 40, null, "A good everyday speed. Relax your shoulders.");
        b.L("45 wpm", "", DrillKind.Words, 95, 45, 45, null, "Faster than most people ever get. Keep your eyes one word ahead.");
        b.L("Bursts", "", DrillKind.Words, 95, 55, 30, new[] { "short" }, "Short words, fast. Let your fingers roll through them.");
        b.L("55 wpm", "", DrillKind.Words, 95, 55, 50, null, "This is serious speed. Breathe.");

        b.U("Mastery", "Where good typists become great ones.", "Master");
        b.L("Precision", "", DrillKind.Words, 98, 45, 50, null, "98% accuracy. One mistake every fifty letters. Slow down if you have to — this one is about control.");
        b.L("Long form", "", DrillKind.Prose, 96, 55, 0, null, "Full passages, punctuation and capitals included. Stay smooth.");
        b.L("65 wpm", "", DrillKind.Sentences, 96, 65, 50, null, "Almost there.");
        b.L("75 wpm", "", DrillKind.Sentences, 96, 75, 55, null, "Top tier.");
        b.L("Final exam", "", DrillKind.Prose, 97, 80, 0, null, "80 wpm. 97% accuracy. Real writing. Pass this and you can call yourself a master — and Endless will be waiting for you.");

        b.Flush();
        return b.Units;
    }

    // ============================== text generation ==============================
    static readonly Random R = new();
    static T Pick<T>(IList<T> l) => l[R.Next(l.Count)];

    static readonly string[] Extra = (
        "a as ad add all ask asks sad lad dad fad had has hall half glad flag flags gash dash lash flash slash shall salad gala sag lag gas fall falls alas " +
        "jag hag kid kids skill skills fill hill kill sill dill silk jail fail sail hail laid said aids skid sigh high " +
        "the that this there they them then these those with will well tell sell feel feet free tree three rest test fire tire rate late hate fate site kite " +
        "quite quiet equal quest query pure sure fur tour four your our out put try type true trust street sweet wait write white quit tip top stop step " +
        "pipe ripe wipe hope rope poet poetry pretty little title power tower water letter better butter writer route router " +
        "can man men van bank back black crack cabin camp come comb become number member move movie mix fix box six next zero zone size cozy lazy crazy amaze " +
        "brave above vibe vivid jazz quiz zebra oxygen exam excel maximum minimum cinema venom bench crumb zinc"
    ).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    static readonly string[] Bank = Gen.Words.Concat(Extra).Distinct().ToArray();
    static readonly string[] Common = Gen.Words.Take(130).ToArray();

    public static string[] Generate(Lesson l)
    {
        var allowed = new HashSet<char>(l.Allowed);
        var lowerAllowed = new HashSet<char>(l.Allowed.Where(c => !char.IsUpper(c)));
        var letters = l.Allowed.Where(c => char.IsLetter(c) && char.IsLower(c)).ToArray();
        var newKeys = l.NewKeys.ToArray();
        string tag = l.Fixed is { Length: 1 } ? l.Fixed[0] : null;

        List<string> words = (tag == "common" ? Common : Bank).Where(w => w.All(lowerAllowed.Contains)).ToList();
        if (tag == "long") words = words.Where(w => w.Length >= 6).ToList();
        if (tag == "short") words = words.Where(w => w.Length <= 4).ToList();

        switch (l.Kind)
        {
            case DrillKind.Fixed when tag == "code":
                return Gen.CodeLines(l.Count / 6 + 3).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            case DrillKind.Fixed when tag == null:
            {
                var outp = new List<string>();
                while (outp.Count < l.Count) outp.AddRange(Pick(l.Fixed).Split(' '));
                return outp.ToArray();
            }
            case DrillKind.Keys:
                return KeysDrill(l, letters, words);
            case DrillKind.Prose:
            {
                var ok = Gen.Passages.Where(p => p.All(c => c == ' ' || allowed.Contains(c) || allowed.Contains(char.ToLowerInvariant(c)) || char.IsUpper(c))).ToList();
                var src = ok.Count > 0 ? ok : Gen.Passages.ToList();
                var a = Pick(src); var b2 = Pick(src);
                return (l.Number > 50 && a != b2 ? a + " " + b2 : a).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            }
            case DrillKind.Sentences:
                return Sentences(l, words);
            default:
                return WordsDrill(l, words, letters, newKeys);
        }
    }

    static string[] KeysDrill(Lesson l, char[] letters, List<string> words)
    {
        var nk = l.NewKeys.Length > 0 ? l.NewKeys.ToArray() : l.Allowed.ToArray();
        var recent = l.Allowed.Where(c => char.IsLetter(c) && char.IsLower(c) || c == ';').Reverse().Take(10).ToArray();
        if (recent.Length == 0) recent = nk;
        var outp = new List<string>();
        for (int i = 0; i < l.Count; i++)
        {
            double r = R.NextDouble();
            if (r < 0.5 || words.Count == 0 && r < 0.8)
            {
                int len = R.Next(2, 5);
                outp.Add(new string(Enumerable.Range(0, len).Select(_ => Pick(nk)).ToArray()));
            }
            else if (r < 0.8 || words.Count == 0)
            {
                int len = R.Next(3, 6);
                var cs = Enumerable.Range(0, len).Select(_ => R.NextDouble() < 0.45 ? Pick(nk) : Pick(recent)).ToArray();
                if (!cs.Any(nk.Contains)) cs[R.Next(len)] = Pick(nk);
                outp.Add(new string(cs));
            }
            else
            {
                var with = words.Where(w => w.Any(nk.Contains)).ToList();
                outp.Add(with.Count > 0 ? Pick(with) : Pick(words));
            }
        }
        return outp.ToArray();
    }

    static string[] WordsDrill(Lesson l, List<string> words, char[] letters, char[] newKeys)
    {
        var allowed = l.Allowed;
        var upperNew = newKeys.Where(char.IsUpper).ToHashSet();
        var punctNew = newKeys.Where(c => !char.IsLetterOrDigit(c)).ToArray();
        var digitsAll = allowed.Where(char.IsDigit).ToArray();
        bool caps = allowed.Any(char.IsUpper);
        var oldPunct = allowed.Where(c => ",.;:'\"?!-()".Contains(c) && !punctNew.Contains(c)).ToArray();
        var outp = new List<string>();
        double numRate = UnitOf(l).Title == "Numbers" ? 0.3 : 0.04;

        if (words.Count < 8)
            for (int i = 0; i < 30; i++) words.Add(Pseudo(letters));

        for (int i = 0; i < l.Count; i++)
        {
            string w;
            if (digitsAll.Length > 0 && R.NextDouble() < numRate) w = Num(digitsAll);
            else if (upperNew.Count > 0)
            {
                var cands = words.Where(x => upperNew.Contains(char.ToUpperInvariant(x[0]))).ToList();
                w = cands.Count > 0 && R.NextDouble() < 0.7 ? Cap(Pick(cands)) : Pick(words);
            }
            else
            {
                w = Pick(words);
                if (caps && R.NextDouble() < 0.15) w = Cap(w);
            }

            if (punctNew.Length > 0 && R.NextDouble() < 0.5) w = Punct(w, Pick(punctNew), words);
            else if (oldPunct.Length > 0 && R.NextDouble() < 0.08) w = Punct(w, Pick(oldPunct), words);
            outp.Add(w);
        }
        return outp.ToArray();
    }

    static string[] Sentences(Lesson l, List<string> words)
    {
        var allowed = l.Allowed;
        var outp = new List<string>();
        while (outp.Count < l.Count)
        {
            int len = R.Next(5, 12);
            for (int i = 0; i < len; i++)
            {
                var w = Pick(words);
                if (i == 0) w = Cap(w);
                if (i == len - 1)
                {
                    double r = R.NextDouble();
                    w += r < 0.75 || !allowed.Contains('?') ? "." : r < 0.9 ? "?" : "!";
                }
                else if (i > 1 && R.NextDouble() < 0.12) w += ",";
                outp.Add(w);
            }
        }
        return outp.ToArray();
    }

    static string Punct(string w, char p, List<string> words) => p switch
    {
        '\'' => R.Next(2) == 0 ? w + "'s" : "'" + w + "'",
        '"' => "\"" + w + "\"",
        '(' or ')' => "(" + w + ")",
        '-' => w + "-" + Pick(words),
        _ => w + p,
    };

    static string Num(char[] digits)
    {
        int len = R.Next(1, 5);
        var s = new string(Enumerable.Range(0, len).Select(_ => Pick(digits)).ToArray());
        return s.Length > 1 && s[0] == '0' ? s[1..] : s;
    }

    static string Pseudo(char[] letters)
    {
        var vowels = letters.Where(c => "aeiou".Contains(c)).ToArray();
        int len = R.Next(2, 6);
        return new string(Enumerable.Range(0, len).Select(i => vowels.Length > 0 && i % 2 == 1 && R.NextDouble() < 0.7 ? Pick(vowels) : Pick(letters)).ToArray());
    }

    static string Cap(string w) => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..];
}
