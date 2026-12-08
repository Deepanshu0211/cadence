using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Cadence;

/// Small helpers so code-built UI stays consistent and theme-aware.
public static class Ui
{
    public const string Display = "Segoe UI Variable Display, Segoe UI";
    public const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";

    public static T Ref<T>(this T e, DependencyProperty p, string key) where T : FrameworkElement
    {
        e.SetResourceReference(p, key);
        return e;
    }

    public static TextBlock Text(string s, double size = 14, string brush = "TextBrush", FontWeight? weight = null, string font = null)
    {
        var t = new TextBlock { Text = s, FontSize = size, FontWeight = weight ?? FontWeights.Normal, TextWrapping = TextWrapping.Wrap };
        if (font != null) t.FontFamily = new FontFamily(font);
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static Border Card(UIElement child, Thickness? pad = null, double radius = 18)
    {
        var b = new Border
        {
            Child = child,
            CornerRadius = new CornerRadius(radius),
            Padding = pad ?? new Thickness(22, 18, 22, 18),
            BorderThickness = new Thickness(1),
        };
        b.SetResourceReference(Border.BackgroundProperty, "SurfaceBrush");
        b.SetResourceReference(Border.BorderBrushProperty, "HairlineBrush");
        return b;
    }

    public static TextBlock SectionTitle(string s, Thickness? margin = null)
    {
        var t = Text(s, 13, "SubBrush", FontWeights.SemiBold);
        t.Margin = margin ?? new Thickness(4, 34, 0, 10);
        return t;
    }

    public static Rectangle Hairline(Thickness margin)
    {
        var r = new Rectangle { Height = 1, Margin = margin };
        r.SetResourceReference(Shape.FillProperty, "HairlineBrush");
        return r;
    }

    public static readonly IEasingFunction Ease = Freeze(new CubicEase { EasingMode = EasingMode.EaseOut });
    public static readonly IEasingFunction Spring = Freeze(new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 });
    static IEasingFunction Freeze(EasingFunctionBase e) { e.Freeze(); return e; }

    public static void To(this UIElement e, DependencyProperty p, double to, int ms, IEasingFunction ease = null) =>
        e.BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease ?? Ease });

    public static void FadeIn(FrameworkElement e, double dy = 14, int ms = 380)
    {
        e.Opacity = 0;
        var tt = new TranslateTransform(0, dy);
        e.RenderTransform = tt;
        e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ease });
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ease });
    }

    /// Draws an Apple-Watch-style activity arc into a Path.
    public static void SetRing(Path path, double frac, double size, double thick)
    {
        frac = Math.Clamp(frac, 0, 1);
        double c = size / 2, r = c - thick / 2;
        if (frac <= 0.001) { path.Data = Geometry.Empty; return; }
        if (frac >= 0.999) { path.Data = new EllipseGeometry(new Point(c, c), r, r); return; }
        double a = frac * 2 * Math.PI;
        var startP = new Point(c, c - r);
        var endP = new Point(c + r * Math.Sin(a), c - r * Math.Cos(a));
        var fig = new PathFigure { StartPoint = startP, IsClosed = false };
        fig.Segments.Add(new ArcSegment(endP, new Size(r, r), 0, frac > 0.5, SweepDirection.Clockwise, true));
        var g = new PathGeometry(); g.Figures.Add(fig);
        path.Data = g;
    }

    /// A smooth curve through points (Catmull-Rom converted to Béziers).
    public static PathGeometry Smooth(IList<Point> pts, bool closeToBaseline = false, double baseline = 0)
    {
        var fig = new PathFigure { StartPoint = pts[0] };
        for (int i = 0; i < pts.Count - 1; i++)
        {
            Point p0 = pts[Math.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Math.Min(pts.Count - 1, i + 2)];
            var c1 = new Point(p1.X + (p2.X - p0.X) / 6, p1.Y + (p2.Y - p0.Y) / 6);
            var c2 = new Point(p2.X - (p3.X - p1.X) / 6, p2.Y - (p3.Y - p1.Y) / 6);
            fig.Segments.Add(new BezierSegment(c1, c2, p2, true));
        }
        if (closeToBaseline)
        {
            fig.Segments.Add(new LineSegment(new Point(pts[^1].X, baseline), false));
            fig.Segments.Add(new LineSegment(new Point(pts[0].X, baseline), false));
            fig.IsClosed = true;
        }
        var g = new PathGeometry(); g.Figures.Add(fig);
        return g;
    }

    public static Brush Soft(Color c, byte alpha) { var b = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B)); b.Freeze(); return b; }
}
