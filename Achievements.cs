namespace Cadence;

public record Ach(string Id, string Title, string Desc, string Glyph);

public static class Achievements
{
    public static readonly Ach[] All =
    {
        new("first", "First steps", "Finish your very first test.", "1"),
        new("wpm40", "Cruising", "Reach 40 wpm in a test.", "40"),
        new("wpm60", "Quick hands", "Reach 60 wpm in a test.", "60"),
        new("wpm80", "Swift", "Reach 80 wpm in a test.", "80"),
        new("wpm100", "Triple digits", "Reach 100 wpm in a test.", "100"),
        new("wpm120", "Blur", "Reach 120 wpm in a test.", "120"),
        new("wpm150", "Lightning", "Reach 150 wpm in a test.", "150"),
        new("acc100", "Flawless", "100% accuracy on 25 words or more.", "✓"),
        new("streak3", "Habit forming", "Practice three days in a row.", "3d"),
        new("streak7", "One whole week", "Practice seven days in a row.", "7d"),
        new("streak30", "Unbreakable", "Practice thirty days in a row.", "30d"),
        new("chars10k", "Ten thousand", "Type 10,000 characters.", "10k"),
        new("chars100k", "Marathon", "Type 100,000 characters.", "100k"),
        new("chars1m", "A million keys", "Type 1,000,000 characters.", "1M"),
        new("hour", "Dedicated", "Practice for an hour in total.", "1h"),
        new("keysall", "Full keyboard", "Master all 31 keys in Learn.", "Aa"),
        new("endless10", "Climber", "Reach Endless level 10.", "10"),
        new("endless25", "Mountaineer", "Reach Endless level 25.", "25"),
        new("endless50", "No summit", "Reach Endless level 50.", "50"),
        new("endless100", "Beyond", "Reach Endless level 100.", "∞"),
        new("night", "Night owl", "Finish a test between midnight and 4 am.", "☾"),
        new("early", "Early bird", "Finish a test before 7 am.", "☀"),
        new("zen", "Stream of thought", "Write 100 words in zen mode.", "~"),
    };

    public static List<Ach> Check(UserProgress p, SessionRecord r, int words)
    {
        var got = new List<Ach>();
        bool test = r.Mode == "Type";
        int h = DateTime.Now.Hour;
        bool Cond(string id) => id switch
        {
            "first" => p.History.Count >= 1,
            "wpm40" => test && r.Wpm >= 40 && r.Acc >= 85,
            "wpm60" => test && r.Wpm >= 60 && r.Acc >= 85,
            "wpm80" => test && r.Wpm >= 80 && r.Acc >= 85,
            "wpm100" => test && r.Wpm >= 100 && r.Acc >= 85,
            "wpm120" => test && r.Wpm >= 120 && r.Acc >= 85,
            "wpm150" => test && r.Wpm >= 150 && r.Acc >= 85,
            "acc100" => r.Acc >= 99.999 && words >= 25,
            "streak3" => p.Streak >= 3,
            "streak7" => p.Streak >= 7,
            "streak30" => p.Streak >= 30,
            "chars10k" => p.TotalChars >= 10_000,
            "chars100k" => p.TotalChars >= 100_000,
            "chars1m" => p.TotalChars >= 1_000_000,
            "hour" => p.TotalSeconds >= 3600,
            "keysall" => p.AllLearned,
            "endless10" => p.EndlessLevel >= 10,
            "endless25" => p.EndlessLevel >= 25,
            "endless50" => p.EndlessLevel >= 50,
            "endless100" => p.EndlessLevel >= 100,
            "night" => h < 4,
            "early" => h >= 4 && h < 7,
            "zen" => p.ZenWords >= 100,
            _ => false,
        };
        foreach (var a in All)
        {
            if (p.Achievements.Contains(a.Id)) continue;
            if (Cond(a.Id)) { p.Achievements.Add(a.Id); got.Add(a); }
        }
        return got;
    }
}
