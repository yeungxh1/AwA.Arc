using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Gestures;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>
/// Pure-function snapshot of the animated coach hand and its visual cues at a point in its loop,
/// matching official Arc <c>GestureOnboarding.Coach.cs</c> 1:1.
/// </summary>
internal readonly record struct GestureOnboardingCoachPose(
    double X,
    double Y,
    double Opacity,
    double Scale,
    double Press,
    double TiltDeg,
    double SwipeOffset,
    double HoldProgress,
    double PullRaw,
    double Ripple1,
    double Ripple2,
    double TrailProgress,
    Point TrailStart,
    Point TrailEnd,
    double PreviewHeart)
{
    public static readonly GestureOnboardingCoachPose Hidden = new(
        X: 200,
        Y: 180,
        Opacity: 0,
        Scale: 1,
        Press: 0,
        TiltDeg: 0,
        SwipeOffset: 0,
        HoldProgress: 0,
        PullRaw: 0,
        Ripple1: 0,
        Ripple2: 0,
        TrailProgress: 0,
        TrailStart: default,
        TrailEnd: default,
        PreviewHeart: 0);
}

/// <summary>
/// Seamless, rest-to-rest gesture coach choreography and sculpted glassy hand renderer
/// matching official Arc <c>GestureOnboarding.Coach.cs</c> 1:1.
/// </summary>
internal static class GestureOnboardingCoach
{
    public const double SwipeLoopDuration = 2.85;
    public const double HoldLoopDuration = 3.0;
    public const double DoubleTapLoopDuration = 2.65;
    public const double PullLoopDuration = 3.05;

    // Minimalist pointing hand silhouette anchored with its index fingertip at (0, 0).
    // Bounding box spans x in [-15.5, 21], y in [-1, 38]; we use an explicit viewBox [-20, -4, 46, 46]
    // so SVG coordinates map 1:1 to design-space pixels when drawn into Rect(-20, -4, 46, 46).
    private const string HandPathData =
        "M -3.4 3.4 A 3.4 3.4 0 0 1 3.4 3.4 L 3.4 13.8 " +
        "A 3.1 3.1 0 0 1 9.4 14.4 L 9.4 16.0 " +
        "A 2.9 2.9 0 0 1 15.0 16.8 L 15.0 18.8 " +
        "A 2.7 2.7 0 0 1 20.0 20.0 L 20.0 25.5 " +
        "C 20.0 32.5 15.0 36.5 8.0 36.5 L 2.0 36.5 " +
        "C -3.8 36.5 -7.5 33.0 -10.5 28.0 L -14.2 21.8 " +
        "A 3.1 3.1 0 0 1 -9.2 18.0 L -3.4 22.8 L -3.4 3.4 Z";

    private const string HandHighlightPathData = "M -0.8 5.4 L -0.8 17.5";

    private static readonly Rect s_handViewRect = new(-20f, -4f, 46f, 46f);

    private static readonly SvgDocument s_handFillSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"46\" height=\"46\" viewBox=\"-20 -4 46 46\">" +
        "<path fill=\"currentColor\" stroke=\"none\" d=\"" + HandPathData + "\"/></svg>");

    private static readonly SvgDocument s_handStrokeSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"46\" height=\"46\" viewBox=\"-20 -4 46 46\">" +
        "<path fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.4\" stroke-linecap=\"round\" stroke-linejoin=\"round\" d=\"" + HandPathData + "\"/></svg>");

    private static readonly SvgDocument s_handHighlightSvg = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"46\" height=\"46\" viewBox=\"-20 -4 46 46\">" +
        "<path fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.4\" stroke-linecap=\"round\" d=\"" + HandHighlightPathData + "\"/></svg>");

    private static readonly Stroke s_rippleStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    [ThreadStatic] private static Dictionary<Color, SvgRenderOptions>? t_svgOptions;
    [ThreadStatic] private static PathBuilder? t_trailBuilder;

    private static SvgRenderOptions GetSvgOptions(Color color)
    {
        var map = t_svgOptions ??= new Dictionary<Color, SvgRenderOptions>(16);
        if (map.TryGetValue(color, out var opts))
        {
            return opts;
        }
        if (map.Count >= 64)
        {
            map.Clear();
        }
        opts = new SvgRenderOptions { CurrentColor = color, ClipToViewport = false };
        map[color] = opts;
        return opts;
    }

    /// <summary>Canonical static key pose time used for reduced motion, paused state, or Speed == 0.</summary>
    public static double KeyPoseTime(GestureKind gesture) => gesture switch
    {
        GestureKind.Swipe => 1.18,
        GestureKind.PressAndHold => 1.24,
        GestureKind.DoubleTap => 0.72,
        GestureKind.PullToRefresh => 1.22,
        _ => 1.0,
    };

    public static double LoopDuration(GestureKind gesture) => gesture switch
    {
        GestureKind.Swipe => SwipeLoopDuration,
        GestureKind.PressAndHold => HoldLoopDuration,
        GestureKind.DoubleTap => DoubleTapLoopDuration,
        GestureKind.PullToRefresh => PullLoopDuration,
        _ => SwipeLoopDuration,
    };

    /// <summary>Evaluates a seamless, rest-to-rest coach pose at time <paramref name="time"/> in seconds.</summary>
    public static GestureOnboardingCoachPose SampleCoach(GestureKind gesture, double time)
    {
        double duration = LoopDuration(gesture);
        double t = time % duration;
        if (t < 0)
        {
            t += duration;
        }
        return gesture switch
        {
            GestureKind.Swipe => SampleSwipeCoach(t),
            GestureKind.PressAndHold => SampleHoldCoach(t),
            GestureKind.DoubleTap => SampleDoubleTapCoach(t),
            GestureKind.PullToRefresh => SamplePullCoach(t),
            _ => GestureOnboardingCoachPose.Hidden,
        };
    }

    private static GestureOnboardingCoachPose SampleSwipeCoach(double t)
    {
        const double startX = 304;
        const double endX = 148;
        const double y = 136;

        // 0.00-0.28: fade in slightly large; 0.28-0.44: press down; 0.44-1.36: swipe left;
        // 1.36-1.66: hold peak; 1.66-1.98: lift & fade out; 1.98-2.85: rest.
        if (t >= 2.02)
        {
            return GestureOnboardingCoachPose.Hidden;
        }

        double opacity;
        double scale;
        double press;
        double move = 0;
        double ripple1 = 0;

        if (t < 0.28)
        {
            double u = SmoothStep(t / 0.28);
            opacity = u;
            scale = 1.12 - (0.12 * u);
            press = 0;
        }
        else if (t < 0.44)
        {
            double u = SmoothStep((t - 0.28) / 0.16);
            opacity = 1;
            scale = 1.0 - (0.06 * u);
            press = u;
            ripple1 = Math.Clamp((t - 0.30) / 0.52, 0, 1);
        }
        else if (t < 1.36)
        {
            double u = EaseInOutCubic((t - 0.44) / 0.92);
            opacity = 1;
            scale = 0.94;
            press = 1;
            move = u;
            ripple1 = Math.Clamp((t - 0.30) / 0.52, 0, 1);
        }
        else if (t < 1.66)
        {
            opacity = 1;
            scale = 0.94;
            press = 1;
            move = 1;
        }
        else
        {
            double u = SmoothStep((t - 1.66) / 0.36);
            opacity = 1 - u;
            scale = 0.94 + (0.14 * u);
            press = 1 - u;
            move = 1 - (0.18 * u);
        }

        double x = startX + ((endX - startX) * move);
        double swipeOffset = (x - startX) * (t < 1.66 ? 1.0 : Math.Max(0, 1.0 - SmoothStep((t - 1.66) / 0.28)));
        double trailProgress = t >= 0.44 && t < 1.92
            ? (t < 1.66 ? Math.Min(1, move * 1.1) : Math.Max(0, 1 - ((t - 1.66) / 0.26)))
            : 0;

        return new GestureOnboardingCoachPose(
            X: x,
            Y: y,
            Opacity: opacity,
            Scale: scale,
            Press: press,
            TiltDeg: -6 + (6 * press) - (5 * move),
            SwipeOffset: swipeOffset,
            HoldProgress: 0,
            PullRaw: 0,
            Ripple1: ripple1,
            Ripple2: 0,
            TrailProgress: trailProgress,
            TrailStart: new Point((float)startX, (float)y),
            TrailEnd: new Point((float)x, (float)y),
            PreviewHeart: 0);
    }

    private static GestureOnboardingCoachPose SampleHoldCoach(double t)
    {
        const double x = 200;
        const double y = 148;

        // 0.00-0.28: fade in; 0.28-0.44: press down; 0.44-1.54: steady hold filling ring to ~0.84;
        // 1.54-1.92: lift & fade out; 1.92-3.00: rest.
        if (t >= 1.96)
        {
            return GestureOnboardingCoachPose.Hidden;
        }

        double opacity;
        double scale;
        double press;
        double holdProgress = 0;
        double ripple1 = 0;
        double ripple2 = 0;

        if (t < 0.28)
        {
            double u = SmoothStep(t / 0.28);
            opacity = u;
            scale = 1.12 - (0.12 * u);
            press = 0;
        }
        else if (t < 0.44)
        {
            double u = SmoothStep((t - 0.28) / 0.16);
            opacity = 1;
            scale = 1.0 - (0.07 * u);
            press = u;
            ripple1 = Math.Clamp((t - 0.30) / 0.65, 0, 1);
        }
        else if (t < 1.54)
        {
            double u = (t - 0.44) / 1.10;
            opacity = 1;
            scale = 0.93;
            press = 1;
            holdProgress = Math.Clamp(u * 0.84, 0, 0.84);
            ripple1 = Math.Clamp((t - 0.30) / 0.65, 0, 1);
            ripple2 = t >= 0.82 ? Math.Clamp((t - 0.82) / 0.72, 0, 1) : 0;
        }
        else
        {
            double u = SmoothStep((t - 1.54) / 0.42);
            opacity = 1 - u;
            scale = 0.93 + (0.14 * u);
            press = 1 - u;
            holdProgress = 0.84 * (1 - u);
        }

        return new GestureOnboardingCoachPose(
            X: x,
            Y: y,
            Opacity: opacity,
            Scale: scale,
            Press: press,
            TiltDeg: -4 + (4 * press),
            SwipeOffset: 0,
            HoldProgress: holdProgress,
            PullRaw: 0,
            Ripple1: ripple1,
            Ripple2: ripple2,
            TrailProgress: 0,
            TrailStart: default,
            TrailEnd: default,
            PreviewHeart: 0);
    }

    private static GestureOnboardingCoachPose SampleDoubleTapCoach(double t)
    {
        const double x = 212;
        const double y = 172;

        // 0.00-0.26: fade in; 0.26-0.46: tap 1; 0.46-0.56: hover gap;
        // 0.56-0.78: tap 2; 0.78-1.28: float & fade out; 1.28-2.65: rest.
        if (t >= 1.32)
        {
            return GestureOnboardingCoachPose.Hidden;
        }

        double opacity;
        double scale;
        double press = 0;

        if (t < 0.26)
        {
            double u = SmoothStep(t / 0.26);
            opacity = u;
            scale = 1.12 - (0.12 * u);
        }
        else if (t < 0.46)
        {
            double u = (t - 0.26) / 0.20;
            press = Math.Sin(u * Math.PI);
            opacity = 1;
            scale = 1.0 - (0.09 * press);
        }
        else if (t < 0.56)
        {
            opacity = 1;
            scale = 1.0;
        }
        else if (t < 0.78)
        {
            double u = (t - 0.56) / 0.22;
            press = Math.Sin(u * Math.PI);
            opacity = 1;
            scale = 1.0 - (0.09 * press);
        }
        else
        {
            double u = SmoothStep((t - 0.78) / 0.54);
            opacity = 1 - u;
            scale = 1.0 + (0.08 * u);
        }

        double ripple1 = t >= 0.30 && t < 0.96 ? (t - 0.30) / 0.66 : 0;
        double ripple2 = t >= 0.60 && t < 1.28 ? (t - 0.60) / 0.68 : 0;
        double previewHeart = t >= 0.66 && t < 1.30
            ? Math.Sin(Math.Clamp((t - 0.66) / 0.64, 0, 1) * Math.PI)
            : 0;

        return new GestureOnboardingCoachPose(
            X: x,
            Y: y - (2.5 * (1 - press)),
            Opacity: opacity,
            Scale: scale,
            Press: press,
            TiltDeg: -6 + (6 * press),
            SwipeOffset: 0,
            HoldProgress: 0,
            PullRaw: 0,
            Ripple1: ripple1,
            Ripple2: ripple2,
            TrailProgress: 0,
            TrailStart: default,
            TrailEnd: default,
            PreviewHeart: previewHeart);
    }

    private static GestureOnboardingCoachPose SamplePullCoach(double t)
    {
        const double x = 200;
        const double startY = 122;
        const double endY = 238;

        // 0.00-0.28: fade in; 0.28-0.44: press down; 0.44-1.42: pull down;
        // 1.42-1.72: hold armed; 1.72-2.08: lift & fade out; 2.08-3.05: rest.
        if (t >= 2.12)
        {
            return GestureOnboardingCoachPose.Hidden;
        }

        double opacity;
        double scale;
        double press;
        double move = 0;
        double ripple1 = 0;

        if (t < 0.28)
        {
            double u = SmoothStep(t / 0.28);
            opacity = u;
            scale = 1.12 - (0.12 * u);
            press = 0;
        }
        else if (t < 0.44)
        {
            double u = SmoothStep((t - 0.28) / 0.16);
            opacity = 1;
            scale = 1.0 - (0.06 * u);
            press = u;
            ripple1 = Math.Clamp((t - 0.30) / 0.52, 0, 1);
        }
        else if (t < 1.42)
        {
            double u = EaseInOutCubic((t - 0.44) / 0.98);
            opacity = 1;
            scale = 0.94;
            press = 1;
            move = u;
            ripple1 = Math.Clamp((t - 0.30) / 0.52, 0, 1);
        }
        else if (t < 1.72)
        {
            opacity = 1;
            scale = 0.94;
            press = 1;
            move = 1;
        }
        else
        {
            double u = SmoothStep((t - 1.72) / 0.40);
            opacity = 1 - u;
            scale = 0.94 + (0.14 * u);
            press = 1 - u;
            move = 1 - (0.20 * u);
        }

        double rawPull = (endY - startY) * move;
        double stretchedY = startY + RubberBand.Apply(rawPull, GestureOnboardingSimulation.PullRubberDimension, RubberBand.DefaultFactor);
        double pullRawOut = t < 1.72 ? rawPull : rawPull * Math.Max(0, 1 - SmoothStep((t - 1.72) / 0.28));
        double trailProgress = t >= 0.44 && t < 1.98
            ? (t < 1.72 ? Math.Min(1, move * 1.1) : Math.Max(0, 1 - ((t - 1.72) / 0.26)))
            : 0;

        return new GestureOnboardingCoachPose(
            X: x,
            Y: stretchedY,
            Opacity: opacity,
            Scale: scale,
            Press: press,
            TiltDeg: -4 + (4 * press),
            SwipeOffset: 0,
            HoldProgress: 0,
            PullRaw: pullRawOut,
            Ripple1: ripple1,
            Ripple2: 0,
            TrailProgress: trailProgress,
            TrailStart: new Point((float)x, (float)startY),
            TrailEnd: new Point((float)x, (float)stretchedY),
            PreviewHeart: 0);
    }

    public static void Render(
        DrawingContext dc,
        in GestureOnboardingCoachPose pose,
        double visibility,
        Color accent,
        Color coachFill,
        Color coachBorder,
        Color coachShadow,
        Color coachHighlight)
    {
        double alpha = pose.Opacity * visibility;
        if (alpha <= 0.005)
        {
            return;
        }

        // 1. Silky tapered gradient motion trail for Swipe and PullToRefresh (zero segment seam beads).
        if (pose.TrailProgress > 0.01)
        {
            float dx = pose.TrailEnd.X - pose.TrailStart.X;
            float dy = pose.TrailEnd.Y - pose.TrailStart.Y;
            float lenSq = (dx * dx) + (dy * dy);
            if (lenSq > 4f)
            {
                float len = MathF.Sqrt(lenSq);
                float nx = -dy / len;
                float ny = dx / len;
                const float r0 = 1.1f;
                const float r1 = 3.25f;

                var pb = (t_trailBuilder ??= new PathBuilder()).Clear();
                pb.MoveTo(pose.TrailStart.X + nx * r0, pose.TrailStart.Y + ny * r0);
                pb.LineTo(pose.TrailEnd.X + nx * r1, pose.TrailEnd.Y + ny * r1);
                pb.QuadTo(
                    new Point(pose.TrailEnd.X + (dx / len) * r1 * 1.35f, pose.TrailEnd.Y + (dy / len) * r1 * 1.35f),
                    new Point(pose.TrailEnd.X - nx * r1, pose.TrailEnd.Y - ny * r1));
                pb.LineTo(pose.TrailStart.X - nx * r0, pose.TrailStart.Y - ny * r0);
                pb.QuadTo(
                    new Point(pose.TrailStart.X - (dx / len) * r0 * 1.2f, pose.TrailStart.Y - (dy / len) * r0 * 1.2f),
                    new Point(pose.TrailStart.X + nx * r0, pose.TrailStart.Y + ny * r0));
                pb.Close();

                float startAlpha = (float)(0.05 * pose.TrailProgress * visibility);
                float endAlpha = (float)(0.48 * pose.TrailProgress * visibility);
                var grad = new LinearGradientBrush(
                    pose.TrailStart,
                    pose.TrailEnd,
                    [
                        new GradientStop(0f, ArcSpecialParts.WithAlpha(accent, accent.A * startAlpha)),
                        new GradientStop(1f, ArcSpecialParts.WithAlpha(accent, accent.A * endAlpha)),
                    ]);
                dc.FillPath(pb.ToPath(), (Paint)grad);
            }
        }

        // 2. Concentric expanding touch ripples centered on the fingertip contact point.
        DrawCoachRipple(dc, (float)pose.X, (float)pose.Y, pose.Ripple1, visibility, accent);
        DrawCoachRipple(dc, (float)pose.X, (float)pose.Y, pose.Ripple2, visibility, accent);

        // 3. Soft contact halo when pressing down.
        if (pose.Press > 0.05)
        {
            float haloAlpha = (float)(0.24 * pose.Press * alpha);
            if (haloAlpha > 0.01f)
            {
                float haloRadius = (float)(8.0 + (4.0 * pose.Press));
                dc.FillCircle(new Point((float)pose.X, (float)pose.Y), haloRadius, ArcSpecialParts.WithAlpha(accent, accent.A * haloAlpha));
            }
        }

        // 4. Sculpted glassy hand anchored at fingertip (pose.X, pose.Y).
        float rad = (float)(pose.TiltDeg * Math.PI / 180.0);
        float scale = (float)pose.Scale;
        float px = (float)pose.X;
        float py = (float)pose.Y;
        float handAlpha = Math.Clamp((float)alpha, 0f, 1f);

        bool useLayer = handAlpha < 0.995f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(handAlpha));
        }

        // Soft drop shadow offset 4.5px below the glassy hand.
        dc.Save();
        var shadowMatrix =
            Matrix3x2.CreateRotation(rad) *
            Matrix3x2.CreateScale(scale, scale) *
            Matrix3x2.CreateTranslation(px, py + 4.5f);
        dc.Transform(shadowMatrix);
        s_handFillSvg.Draw(dc, s_handViewRect, GetSvgOptions(coachShadow));
        dc.Restore();

        // Glassy hand body, rim border, inner specular highlight, and fingertip press dot.
        dc.Save();
        var handMatrix =
            Matrix3x2.CreateRotation(rad) *
            Matrix3x2.CreateScale(scale, scale) *
            Matrix3x2.CreateTranslation(px, py);
        dc.Transform(handMatrix);
        s_handFillSvg.Draw(dc, s_handViewRect, GetSvgOptions(coachFill));
        s_handStrokeSvg.Draw(dc, s_handViewRect, GetSvgOptions(coachBorder));
        s_handHighlightSvg.Draw(dc, s_handViewRect, GetSvgOptions(coachHighlight));

        if (pose.Press > 0.08)
        {
            float dotAlpha = (float)(0.85 * pose.Press);
            if (dotAlpha > 0.01f)
            {
                dc.FillCircle(new Point(0f, 3.2f), 2.3f, ArcSpecialParts.WithAlpha(accent, accent.A * dotAlpha));
            }
        }
        dc.Restore();

        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private static void DrawCoachRipple(DrawingContext dc, float x, float y, double progress, double visibility, Color accent)
    {
        if (progress <= 0.001 || progress >= 0.999)
        {
            return;
        }
        double eased = 1.0 - Math.Pow(1.0 - progress, 2.2);
        float radius = (float)(7.0 + (25.0 * eased));
        float strokeAlpha = (float)((1.0 - progress) * 0.72 * visibility);
        if (strokeAlpha <= 0.01f)
        {
            return;
        }
        float fillAlpha = (float)((1.0 - progress) * 0.14 * visibility);
        if (fillAlpha > 0.01f)
        {
            dc.FillCircle(new Point(x, y), radius, ArcSpecialParts.WithAlpha(accent, accent.A * fillAlpha));
        }
        ArcSpecialParts.StrokeCircle(dc, x, y, radius, ArcSpecialParts.WithAlpha(accent, accent.A * strokeAlpha), s_rippleStroke);
    }

    internal static double SmoothStep(double u)
    {
        double c = Math.Clamp(u, 0, 1);
        return c * c * (3 - (2 * c));
    }

    internal static double EaseInOutCubic(double u)
    {
        double c = Math.Clamp(u, 0, 1);
        return c < 0.5 ? 4 * c * c * c : 1 - (Math.Pow((-2 * c) + 2, 3) / 2);
    }
}
