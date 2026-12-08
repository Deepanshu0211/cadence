using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Cadence;

/// A minimal drawn hand. Fingers are pills; the one that should press the next key
/// fills with its finger colour and glows. The right hand is the left one mirrored.
public class HandView : Canvas
{
    public readonly bool Right;
    readonly Dictionary<Finger, Rectangle> parts = new();
    Rectangle palm;

    static readonly (Finger l, Finger r, double x, double y, double h)[] Geo =
    {
        (Finger.LPinky,  Finger.RPinky,  8,  62, 70),
        (Finger.LRing,   Finger.RRing,   36, 30, 100),
        (Finger.LMiddle, Finger.RMiddle, 64, 18, 112),
        (Finger.LIndex,  Finger.RIndex,  92, 34, 96),
    };

    public HandView(bool right)
    {
        Right = right;
        Width = 150; Height = 200;
        IsHitTestVisible = false;
        if (right) { RenderTransformOrigin = new Point(0.5, 0.5); RenderTransform = new ScaleTransform(-1, 1); }

        palm = Part(6, 108, 120, 86, 30);
        foreach (var (l, r, x, y, h) in Geo)
            parts[right ? r : l] = Part(x, y, 24, h, 12);
        var thumb = Part(112, 112, 24, 70, 12);
        thumb.RenderTransformOrigin = new Point(0.5, 0.9);
        thumb.RenderTransform = new RotateTransform(-52);
        parts[Finger.Thumb] = thumb;
        // palm last so fingers sit visually "under" it
        Children.Remove(palm); Children.Add(palm);
        Highlight(Finger.None, false);
    }

    Rectangle Part(double x, double y, double w, double h, double r)
    {
        var rect = new Rectangle { Width = w, Height = h, RadiusX = r, RadiusY = r, StrokeThickness = 1.2 };
        SetLeft(rect, x); SetTop(rect, y);
        Children.Add(rect);
        return rect;
    }

    void Idle(Rectangle r)
    {
        r.Effect = null;
        r.SetResourceReference(Shape.FillProperty, "Surface2Brush");
        r.SetResourceReference(Shape.StrokeProperty, "HairlineBrush");
        r.Opacity = 1;
    }

    void Lit(Rectangle r, Color c, double strength)
    {
        r.Fill = new SolidColorBrush(Color.FromArgb((byte)(255 * strength), c.R, c.G, c.B));
        r.Stroke = new SolidColorBrush(c);
        r.Effect = strength > 0.6 ? new DropShadowEffect { Color = c, BlurRadius = 22, ShadowDepth = 0, Opacity = 0.75 } : null;
    }

    Finger lastFinger = (Finger)(-1);
    bool lastShift;

    /// active: finger for the next key (Thumb for space). shift: this hand's pinky must hold Shift.
    public void Highlight(Finger active, bool shiftHere)
    {
        if (active == lastFinger && shiftHere == lastShift) return;
        lastFinger = active; lastShift = shiftHere;
        Idle(palm);
        palm.Opacity = 0.9;
        foreach (var (f, r) in parts)
        {
            if (f == active)
            {
                Lit(r, Fingers.ColorOf(f), 1);
                var s = new ScaleTransform(1, 1);
                // a tiny press-in to draw the eye
                if (f != Finger.Thumb)
                {
                    r.RenderTransformOrigin = new Point(0.5, 1);
                    r.RenderTransform = s;
                    s.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.92, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = new BackEase { Amplitude = 0.6, EasingMode = EasingMode.EaseOut } });
                }
            }
            else if (shiftHere && f == (Right ? Finger.RPinky : Finger.LPinky))
                Lit(r, Fingers.ColorOf(f), 0.45);
            else Idle(r);
        }
    }

    /// Convenience: light the right finger on whichever hand owns it.
    public static void Show(HandView left, HandView right, char? next)
    {
        if (next == null) { left.Highlight(Finger.None, false); right.Highlight(Finger.None, false); return; }
        char c = next.Value;
        var f = Fingers.Of(Fingers.KeyId(c));
        bool shift = Fingers.NeedsShift(c);
        bool leftKey = f != Finger.Thumb && Fingers.IsLeft(f);
        left.Highlight(f == Finger.Thumb || leftKey ? f : Finger.None, shift && !leftKey && f != Finger.Thumb);
        right.Highlight(f == Finger.Thumb || !leftKey ? f : Finger.None, shift && leftKey);
    }
}
