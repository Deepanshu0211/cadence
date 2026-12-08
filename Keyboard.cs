using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Cadence;

public enum Finger { LPinky, LRing, LMiddle, LIndex, RIndex, RMiddle, RRing, RPinky, Thumb, None }

public static class Fingers
{
    const string Shifted = "~!@#$%^&*()_+{}|:\"<>?";
    const string Unshifted = "`1234567890-=[]\\;',./";

    public static char BaseKey(char c)
    {
        if (char.IsUpper(c)) return char.ToLowerInvariant(c);
        int i = Shifted.IndexOf(c);
        return i >= 0 ? Unshifted[i] : c;
    }

    public static bool NeedsShift(char c) => char.IsUpper(c) || Shifted.IndexOf(c) >= 0;
    public static string KeyId(char c) => c == ' ' ? "space" : c == '`' ? "esc" : BaseKey(c).ToString();

    public static Finger Of(string id)
    {
        if (id.Length == 1)
            return id[0] switch
            {
                '`' or '1' or 'q' or 'a' or 'z' => Finger.LPinky,
                '2' or 'w' or 's' or 'x' => Finger.LRing,
                '3' or 'e' or 'd' or 'c' => Finger.LMiddle,
                '4' or '5' or 'r' or 't' or 'f' or 'g' or 'v' or 'b' => Finger.LIndex,
                '6' or '7' or 'y' or 'u' or 'h' or 'j' or 'n' or 'm' => Finger.RIndex,
                '8' or 'i' or 'k' or ',' => Finger.RMiddle,
                '9' or 'o' or 'l' or '.' => Finger.RRing,
                _ => Finger.RPinky,
            };
        return id switch
        {
            "esc" or "tab" or "caps" or "lshift" => Finger.LPinky,
            "bksp" or "enter" or "rshift" => Finger.RPinky,
            "space" => Finger.Thumb,
            _ => Finger.None,
        };
    }

    public static bool IsLeft(Finger f) => f <= Finger.LIndex;

    public static string Name(Finger f) => f switch
    {
        Finger.LPinky => "left pinky",
        Finger.LRing => "left ring",
        Finger.LMiddle => "left middle",
        Finger.LIndex => "left index",
        Finger.RIndex => "right index",
        Finger.RMiddle => "right middle",
        Finger.RRing => "right ring",
        Finger.RPinky => "right pinky",
        Finger.Thumb => "thumb",
        _ => "",
    };

    public static Color ColorOf(Finger f) => f switch
    {
        Finger.LPinky or Finger.RPinky => Color.FromRgb(0xFF, 0x64, 0x82),
        Finger.LRing or Finger.RRing => Color.FromRgb(0xFF, 0x9F, 0x0A),
        Finger.LMiddle or Finger.RMiddle => Color.FromRgb(0xFF, 0xD6, 0x0A),
        Finger.LIndex => Color.FromRgb(0x30, 0xD1, 0x58),
        Finger.RIndex => Color.FromRgb(0x64, 0xD2, 0xFF),
        Finger.Thumb => Color.FromRgb(0xBF, 0x5A, 0xF2),
        _ => Color.FromRgb(0x8E, 0x8E, 0x93),
    };
}

public enum KeyState { Normal, Locked, Next }

/// The Katana S Mini's 61-key layout, drawn as quiet Apple-style keycaps.
public static class KeyboardView
{
    const double U = 56, Gap = 6;

    static readonly (string id, string label, double w)[][] Rows =
    {
        new[] { ("esc","esc",1.0), ("1","1",1), ("2","2",1), ("3","3",1), ("4","4",1), ("5","5",1), ("6","6",1), ("7","7",1), ("8","8",1), ("9","9",1), ("0","0",1), ("-","-",1), ("=","=",1), ("bksp","delete",2) },
        new[] { ("tab","tab",1.5), ("q","Q",1), ("w","W",1), ("e","E",1), ("r","R",1), ("t","T",1), ("y","Y",1), ("u","U",1), ("i","I",1), ("o","O",1), ("p","P",1), ("[","[",1), ("]","]",1), ("\\","\\",1.5) },
        new[] { ("caps","caps",1.75), ("a","A",1), ("s","S",1), ("d","D",1), ("f","F",1), ("g","G",1), ("h","H",1), ("j","J",1), ("k","K",1), ("l","L",1), (";",";",1), ("'","'",1), ("enter","return",2.25) },
        new[] { ("lshift","shift",2.25), ("z","Z",1), ("x","X",1), ("c","C",1), ("v","V",1), ("b","B",1), ("n","N",1), ("m","M",1), (",",",",1), (".",".",1), ("/","/",1), ("rshift","shift",2.75) },
        new[] { ("ctrl","ctrl",1.25), ("win","win",1.25), ("alt","alt",1.25), ("space","",6.25), ("alt2","alt",1.25), ("fn","fn",1.25), ("menu","menu",1.25), ("ctrl2","ctrl",1.25) },
    };

    public static void Build(Canvas canvas, Dictionary<string, Border> store)
    {
        canvas.Children.Clear();
        store.Clear();
        canvas.Width = 15 * U - Gap;
        canvas.Height = 5 * U - Gap;
        for (int r = 0; r < Rows.Length; r++)
        {
            double x = 0;
            foreach (var (id, label, w) in Rows[r])
            {
                var grid = new Grid();
                bool word = label.Length > 1;
                var tb = new TextBlock
                {
                    Text = label,
                    FontSize = word ? 12 : 17,
                    FontWeight = word ? FontWeights.Normal : FontWeights.Medium,
                    HorizontalAlignment = word ? (id is "bksp" or "enter" or "rshift" or "\\" ? HorizontalAlignment.Right : HorizontalAlignment.Left) : HorizontalAlignment.Center,
                    VerticalAlignment = word ? VerticalAlignment.Bottom : VerticalAlignment.Center,
                    Margin = word ? new Thickness(9, 0, 9, 7) : new Thickness(0),
                };
                grid.Children.Add(tb);
                var stripe = new Border
                {
                    Width = 10, Height = 3, CornerRadius = new CornerRadius(1.5),
                    VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 6, 0, 0),
                    Background = new SolidColorBrush(Fingers.ColorOf(Fingers.Of(id))),
                };
                grid.Children.Add(stripe);
                if (id is "f" or "j")
                {
                    var bump = new Border
                    {
                        Width = 12, Height = 2, CornerRadius = new CornerRadius(1),
                        VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 8),
                    };
                    bump.SetResourceReference(Border.BackgroundProperty, "SubBrush");
                    grid.Children.Add(bump);
                }
                var b = new Border
                {
                    Width = w * U - Gap,
                    Height = U - Gap,
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(1, 1, 1, 2.5),
                    Child = grid,
                    Tag = id,
                };
                Canvas.SetLeft(b, x * U);
                Canvas.SetTop(b, r * U);
                canvas.Children.Add(b);
                store[id] = b;
                Style(b, KeyState.Normal, true);
                x += w;
            }
        }
    }

    static TextBlock Label(Border b) => (TextBlock)((Grid)b.Child).Children[0];
    static Border Stripe(Border b) => (Border)((Grid)b.Child).Children[1];

    public static void Style(Border b, KeyState state, bool fingerHints)
    {
        var id = (string)b.Tag;
        var f = Fingers.Of(id);
        var label = Label(b);
        b.ToolTip = null;
        b.Opacity = 1;
        Stripe(b).Visibility = fingerHints && f != Finger.None && state != KeyState.Next ? Visibility.Visible : Visibility.Collapsed;
        switch (state)
        {
            case KeyState.Next:
                b.SetResourceReference(Border.BackgroundProperty, "AccentBrush");
                b.SetResourceReference(Border.BorderBrushProperty, "AccentBrush");
                label.SetResourceReference(TextBlock.ForegroundProperty, "OnAccentBrush");
                break;
            default:
                b.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
                b.SetResourceReference(Border.BorderBrushProperty, "HairlineBrush");
                label.SetResourceReference(TextBlock.ForegroundProperty, f == Finger.None ? "SubBrush" : "TextBrush");
                if (state == KeyState.Locked) b.Opacity = 0.28;
                else if (f == Finger.None) b.Opacity = 0.6;
                break;
        }
    }

    /// Heatmap colouring: ratio 0 = slow / error-prone, 1 = fast. null = no data.
    public static void Heat(Border b, double? ratio, string tip)
    {
        var label = Label(b);
        Stripe(b).Visibility = Visibility.Collapsed;
        b.ToolTip = tip;
        b.Opacity = 1;
        if (ratio == null)
        {
            b.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
            b.SetResourceReference(Border.BorderBrushProperty, "HairlineBrush");
            label.SetResourceReference(TextBlock.ForegroundProperty, "SubBrush");
            b.Opacity = 0.6;
            return;
        }
        double t = Math.Clamp(ratio.Value, 0, 1);
        Color red = Color.FromRgb(0xFF, 0x45, 0x3A), yel = Color.FromRgb(0xFF, 0xD6, 0x0A), grn = Color.FromRgb(0x30, 0xD1, 0x58);
        Color c = t < 0.5 ? Lerp(red, yel, t * 2) : Lerp(yel, grn, (t - 0.5) * 2);
        b.Background = new SolidColorBrush(c);
        b.BorderBrush = new SolidColorBrush(Color.FromArgb(0xFF, (byte)(c.R * 0.8), (byte)(c.G * 0.8), (byte)(c.B * 0.8)));
        label.Foreground = new SolidColorBrush(Color.FromRgb(0x12, 0x12, 0x14));
    }

    static Color Lerp(Color a, Color b, double t) => Color.FromRgb(
        (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
}
