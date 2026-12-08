using System.Windows;
using System.Windows.Media;

namespace Cadence;

public record ThemeDef(string Name, string Bg, string Surface, string Surface2, string Text, string Sub, string Hairline, bool Dark);

public static class Theme
{
    public static readonly ThemeDef[] Themes =
    {
        new("Paper",    "#F5F5F7", "#FFFFFF", "#E8E8ED", "#1D1D1F", "#A1A1A6", "#E1E1E6", false),
        new("Sand",     "#F2EDE4", "#FBF8F2", "#E6DED0", "#2B2620", "#A59C8E", "#E0D7C8", false),
        new("Matcha",   "#E8EEE3", "#F4F7F1", "#D8E2CF", "#1F2A1C", "#8A9882", "#D3DCCB", false),
        new("Graphite", "#1C1C1E", "#242426", "#2E2E31", "#F5F5F7", "#6E6E73", "#303034", true),
        new("Mist",     "#181C24", "#20252F", "#2A303C", "#E6EAF2", "#6A7284", "#2A2F3A", true),
        new("Midnight", "#000000", "#0E0E10", "#1C1C1F", "#F2F2F7", "#5A5A60", "#1C1C1F", true),
    };

    public static readonly (string Name, string Hex)[] Accents =
    {
        ("Blue", "#0A84FF"), ("Indigo", "#5E5CE6"), ("Purple", "#BF5AF2"), ("Pink", "#FF375F"),
        ("Red", "#FF453A"), ("Orange", "#FF9F0A"), ("Yellow", "#FFD60A"), ("Green", "#30D158"),
        ("Mint", "#63E6BE"), ("Teal", "#40C8E0"), ("Graphite", "#8E8E93"),
    };

    public static ThemeDef Current { get; private set; } = Themes[3];
    public static Color AccentColor { get; private set; } = C("#FF9F0A");
    public static event Action Changed;

    public static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    public static void Apply(string theme, string accent)
    {
        var t = Themes.FirstOrDefault(x => x.Name == theme) ?? Themes[3];
        var aHex = Accents.FirstOrDefault(x => x.Name == accent).Hex ?? "#FF9F0A";
        var a = C(aHex);
        var r = Application.Current.Resources;

        void Set(string key, Color c) { var b = new SolidColorBrush(c); b.Freeze(); r[key] = b; }

        Set("BgBrush", C(t.Bg));
        Set("SurfaceBrush", C(t.Surface));
        Set("Surface2Brush", C(t.Surface2));
        Set("TextBrush", C(t.Text));
        Set("SubBrush", C(t.Sub));
        Set("HairlineBrush", C(t.Hairline));
        Set("AccentBrush", a);
        Set("AccentSoftBrush", Color.FromArgb(t.Dark ? (byte)0x2A : (byte)0x22, a.R, a.G, a.B));
        double lum = (0.299 * a.R + 0.587 * a.G + 0.114 * a.B) / 255;
        Set("OnAccentBrush", lum > 0.62 ? Color.FromRgb(0x10, 0x10, 0x12) : Colors.White);
        var err = t.Dark ? C("#FF453A") : C("#E0352B");
        Set("ErrorBrush", err);
        Set("ErrorExtraBrush", Color.FromArgb(0x99, err.R, err.G, err.B));

        Current = t;
        AccentColor = a;
        Changed?.Invoke();
    }

    public static Brush Brush(string key) => (Brush)Application.Current.Resources[key];
}
