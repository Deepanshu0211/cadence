using System.IO;
using System.Text.Json;

namespace Cadence;

public class KeyStat
{
    public double Ms { get; set; }
    public int Hits { get; set; }
    public int Misses { get; set; }
    public double Err { get; set; }
}

public class SessionRecord
{
    public DateTime When { get; set; }
    public string Mode { get; set; }
    public string Label { get; set; }
    public double Wpm { get; set; }
    public double Raw { get; set; }
    public double Acc { get; set; }
    public double Consistency { get; set; }
    public int Chars { get; set; }
    public double Seconds { get; set; }
}

public class UserProgress
{
    public const string LearnOrder = "fjdkslaeirughtonwmcyvpb,.xqz;/'";

    // ---- profile & preferences ----
    public string Name { get; set; } = "";
    public bool Onboarded { get; set; }
    public DateTime Joined { get; set; } = DateTime.Now;
    public string Theme { get; set; } = "Graphite";
    public string Accent { get; set; } = "Orange";
    public string Font { get; set; } = "Cascadia Mono";
    public double FontSize { get; set; } = 30;
    public string Caret { get; set; } = "line";
    public bool SmoothCaret { get; set; } = true;
    public string SoundPack { get; set; } = "Creamy";
    public double Volume { get; set; } = 0.6;
    public bool ErrorSound { get; set; } = true;
    public bool UiSounds { get; set; } = true;
    public bool FocusMode { get; set; } = true;
    public bool LiveWpm { get; set; }
    public bool KeyboardInType { get; set; }
    public bool StopOnErrorType { get; set; }
    public bool FingerHints { get; set; } = true;
    public int DailyGoalMin { get; set; } = 10;
    public string TestMode { get; set; } = "time";
    public int TestTime { get; set; } = 30;
    public int TestWords { get; set; } = 25;
    public bool Punctuation { get; set; }
    public bool Numbers { get; set; }

    // ---- progress ----
    public int Unlocked { get; set; } = 7;
    public int EndlessLevel { get; set; } = 1;
    public long Xp { get; set; }
    public int Streak { get; set; }
    public int LongestStreak { get; set; }
    public DateTime LastDay { get; set; }
    public double BestWpm { get; set; }
    public double LearnTargetWpm { get; set; } = 30;
    public long TotalChars { get; set; }
    public double TotalSeconds { get; set; }
    public int ZenWords { get; set; }
    public Dictionary<string, KeyStat> Keys { get; set; } = new();
    public List<SessionRecord> History { get; set; } = new();
    public Dictionary<string, double> Bests { get; set; } = new();
    public List<string> Achievements { get; set; } = new();
    public Dictionary<string, double> Daily { get; set; } = new();
    public Dictionary<string, int> CourseStars { get; set; } = new();
    public Dictionary<string, double> CourseBestWpm { get; set; } = new();

    public int StarsOf(string id) => CourseStars.TryGetValue(id, out var s) ? s : 0;
    public int TotalStars => CourseStars.Values.Sum();
    public int CourseDone => Course.All.Count(l => StarsOf(l.Id) > 0);
    public bool CourseComplete => CourseDone >= Course.Total;
    /// First lesson without stars â€” the one to do next. Null when graduated.
    public Lesson CourseCurrent => Course.All.FirstOrDefault(l => StarsOf(l.Id) == 0);
    public bool LessonOpen(Lesson l)
    {
        var cur = CourseCurrent;
        return cur == null || l.Number <= cur.Number;
    }

    public static string Dir => Environment.GetEnvironmentVariable("CADENCE_HOME") is { Length: > 0 } home
        ? home
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Cadence");
    static string FilePath => Path.Combine(Dir, "profile.json");
    static string LegacyPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyForge", "progress.json");

    public static UserProgress Load()
    {
        var paths = Environment.GetEnvironmentVariable("CADENCE_HOME") is { Length: > 0 } ? new[] { FilePath } : new[] { FilePath, LegacyPath };
        foreach (var path in paths)
        {
            try
            {
                if (File.Exists(path))
                {
                    var p = JsonSerializer.Deserialize<UserProgress>(File.ReadAllText(path));
                    if (p != null) return p;
                }
            }
            catch { }
        }
        return new UserProgress();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this));
            File.Move(tmp, FilePath, true);
        }
        catch { }
    }

    public string Export() => JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });

    // ---- keys ----
    public string UnlockedKeys() => LearnOrder[..Math.Min(Unlocked, LearnOrder.Length)];
    public bool IsUnlocked(char c) { int i = LearnOrder.IndexOf(c); return i >= 0 && i < Unlocked; }

    public KeyStat Stat(char c)
    {
        var k = c.ToString();
        if (!Keys.TryGetValue(k, out var s)) Keys[k] = s = new KeyStat();
        return s;
    }

    public void RecordHit(char c, double ms)
    {
        var s = Stat(Fingers.BaseKey(c));
        s.Hits++;
        ms = Math.Min(ms, 2000);
        s.Ms = s.Ms <= 0 ? ms : s.Ms * 0.85 + ms * 0.15;
        s.Err *= 0.92;
    }

    public void RecordMiss(char c)
    {
        var s = Stat(Fingers.BaseKey(c));
        s.Misses++;
        s.Err = s.Err * 0.92 + 0.08;
    }

    public double KeyWpm(char c) { var s = Stat(c); return s.Ms <= 0 ? 0 : 12000.0 / s.Ms; }
    public double KeyAcc(char c) { var s = Stat(c); int t = s.Hits + s.Misses; return t == 0 ? 1 : (double)s.Hits / t; }

    public double Mastery(char c)
    {
        var s = Stat(c);
        if (s.Hits == 0) return 0;
        double speed = Math.Min(1, KeyWpm(c) / LearnTargetWpm);
        double amount = Math.Min(1, s.Hits / 20.0);
        double acc = s.Err <= 0.07 ? 1 : Math.Max(0, 1 - (s.Err - 0.07) * 4);
        return speed * amount * acc;
    }

    public bool Mastered(char c) => Mastery(c) >= 0.999;
    public bool AllLearned => Unlocked >= LearnOrder.Length && UnlockedKeys().All(Mastered);

    public char? TryUnlock()
    {
        if (Unlocked >= LearnOrder.Length) return null;
        if (!UnlockedKeys().All(Mastered)) return null;
        Unlocked++;
        return LearnOrder[Unlocked - 1];
    }

    public char PickFocus()
    {
        var keys = UnlockedKeys();
        char newest = keys[^1];
        if (!Mastered(newest)) return newest;
        return keys.OrderBy(Mastery).ThenBy(KeyWpm).First();
    }

    // ---- endless ----
    public static double TargetWpm(int level) => Math.Round(22 + 128 * (1 - Math.Exp(-(level - 1) / 55.0)));
    public static double TargetAcc(int level) => Math.Round(90 + 8 * (1 - Math.Exp(-(level - 1) / 45.0)), 1);

    // ---- xp & ranks ----
    static long Need(int lvl) => 150 + 75L * lvl;

    public (int level, long into, long need) LevelInfo()
    {
        int lvl = 1; long x = Xp;
        while (x >= Need(lvl)) { x -= Need(lvl); lvl++; }
        return (lvl, x, Need(lvl));
    }

    static readonly string[] Tiers = { "Novice", "Apprentice", "Bronze", "Silver", "Gold", "Platinum", "Diamond", "Master", "Grandmaster" };
    static readonly string[] Divs = { "III", "II", "I" };

    public static string RankName(int lvl)
    {
        int t = (lvl - 1) / 3;
        if (t < Tiers.Length) return $"{Tiers[t]} {Divs[(lvl - 1) % 3]}";
        return $"Legend {lvl - Tiers.Length * 3}";
    }

    // ---- daily ----
    public static string DayKey(DateTime d) => d.ToString("yyyy-MM-dd");
    public double TodayMinutes => Daily.TryGetValue(DayKey(DateTime.Today), out var s) ? s / 60.0 : 0;

    public void AddSession(SessionRecord r)
    {
        History.Add(r);
        if (History.Count > 5000) History.RemoveAt(0);
        TotalChars += r.Chars;
        TotalSeconds += r.Seconds;
        var key = DayKey(DateTime.Today);
        Daily[key] = (Daily.TryGetValue(key, out var s) ? s : 0) + r.Seconds;

        var today = DateTime.Today;
        if (LastDay.Date == today) { }
        else if (LastDay.Date == today.AddDays(-1)) Streak++;
        else Streak = 1;
        LastDay = today;
        LongestStreak = Math.Max(LongestStreak, Streak);
    }
}
