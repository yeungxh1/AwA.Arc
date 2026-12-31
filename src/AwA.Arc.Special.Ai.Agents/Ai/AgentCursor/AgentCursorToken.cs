using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, motion timings, OKLCH palette, and vector caches for <see cref="AgentCursor"/>
/// (1:1 port of official <c>TKCode.Arc.AgentCursorToken</c> + <c>AgentCursorTheme.axaml</c>).
/// </summary>
internal static class AgentCursorTokens
{
    // Card & responsive breakpoint
    public const float CardMaxWidth = 680f;
    public const double CompactWidth = 480.0;
    public const float CardCornerRadius = 26f;

    // Header
    public const float HeaderPadLeft = 16f;
    public const float HeaderPadTop = 12f;
    public const float HeaderPadRight = 12f;
    public const float HeaderPadBottom = 12f;
    public const float HeaderGap = 10f;
    public const float AvatarSize = 28f;
    public const float AgentMarkSize = 15f;
    public const float TeammateOverlap = -6f;
    public const float AvatarRingWidth = 2f;
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 6f;
    public const float StatusFontSize = 13.5f;
    public const float StatusLineHeight = 20f;

    // Document padding (bottom keeps room for floating review bar so card height never jumps)
    public const float DocPadLeft = 32f;
    public const float DocPadTop = 24f;
    public const float DocPadRight = 32f;
    public const float DocPadBottom = 80f;

    public const float CompactDocPadLeft = 20f;
    public const float CompactDocPadTop = 20f;
    public const float CompactDocPadRight = 20f;
    public const float CompactDocPadBottom = 76f;

    // Block typography & margins (1:1 AgentCursorToken + AgentCursorTheme)
    public const float TitleFontSize = 20f;
    public const float TitleLineHeight = 30f;
    public const float TitleMarginTop = 0f;

    public const float MetaFontSize = 12f;
    public const float MetaLineHeight = 18f;
    public const float MetaMarginTop = 4f;
    public const float MetaMarginBottom = 6f;

    public const float HeadingFontSize = 16f;
    public const float HeadingLineHeight = 24f;
    public const float HeadingMarginTop = 18f;

    public const float ParagraphFontSize = 14f;
    public const float ParagraphLineHeight = 22f;
    public const float ParagraphMarginTop = 8f;

    // Selection, change tint, and typo wavy flag
    public const float SelectionOpacity = 0.22f;
    public const float TintOpacity = 0.12f;
    public const float TintCornerRadius = 4f;
    public const float TintOutsetX = 2f;
    public const float TintOutsetY = 1f;
    public const float FlagStrokeWidth = 1.25f;
    public const float FlagAmplitude = 1.5f;
    public const float FlagWavelength = 4f;

    // Cursor arrow & pill tag
    public const float TagLeft = 11f;
    public const float TagTop = 15f;
    public const float TagHeight = 20f;
    public const float TagPadding = 7f;
    public const float TagCornerRadius = 6f;
    public const float TagFontSize = 12f;
    public const float TagPortraitSize = 14f;
    public const float CursorOutlineWidth = 1.5f;

    // Blinking agent caret
    public const float CaretWidth = 1.8f;
    public const double CaretBlinkPeriod = 1.06;

    // Review bar & action buttons
    public const float ReviewBarHeight = 44f;
    public const float ReviewBarRise = 8f;
    public const float ActionHeight = 30f;

    // Motion constants (1:1 TKCode.Arc.AgentCursor)
    public const double ChunkSeconds = 0.034;
    public const double ChunkFadeSeconds = 0.140;
    public const double OldTextFadeSeconds = 0.110;
    public const double InsertFadeSeconds = 0.160;
    public const double TintFadeOutSeconds = 0.200;
    public const double FlagFadeInSeconds = 0.120;
    public const double PresenceSeconds = 0.200;
    public const double ReviewBarFadeSeconds = 0.200;
    public const double LoopReviewSeconds = 2.4;
    public const double DriftIntervalSeconds = 1.6;
    public const double ShimmerPeriodSeconds = 1.8;
    public const double StatusSwapEnterSeconds = 0.160;
    public const double StatusSwapExitSeconds = 0.100;

    /// <summary>Height box settle spring: bounce-free 0.24s (1:1 AiHeightBox.PanelSpring).</summary>
    public static readonly SpringSpec HeightSpring = SpringSpec.FromVisual(0.24, 0.0);

    /// <summary>Short caret follow spring: bounce-free 0.25s (1:1 AgentCursorFlight).</summary>
    public static readonly SpringSpec FollowSpring = SpringSpec.FromVisual(0.25, 0.0);

    /// <summary>Teammate idle drift spring: slow and soft 1.1s (1:1 AgentCursorFlight).</summary>
    public static readonly SpringSpec DriftSpring = SpringSpec.FromVisual(1.1, 0.0);

    /// <summary>Cursor arrow polygon (Lucide-like pointer, 12 × 18, tip at origin).</summary>
    public static readonly VectorPath ArrowPath = BuildArrowPath();

    public static readonly VectorPath CollaborationArrow = BuildCollaborationArrow();

    private static VectorPath BuildCollaborationArrow()
    {
        var path = new PathBuilder();
        path.MoveTo(0f, 0f);
        path.LineTo(5f, 16f);
        path.LineTo(8.5f, 9f);
        path.LineTo(16f, 7f);
        path.Close();
        return path.ToPath();
    }

    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private static VectorPath BuildArrowPath()
    {
        var b = new PathBuilder();
        b.MoveTo(0f, 0f);
        b.LineTo(0f, 15.2f);
        b.LineTo(4.1f, 11.4f);
        b.LineTo(6.8f, 17.6f);
        b.LineTo(9.4f, 16.5f);
        b.LineTo(6.8f, 10.4f);
        b.LineTo(12f, 10.4f);
        b.Close();
        return b.ToPath();
    }

    /// <summary>Arc standard easing (<c>cubic-bezier(0.2, 0, 0, 1)</c>).</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing (<c>cubic-bezier(0, 0, 0.2, 1)</c>).</summary>
    public static double EnterEase(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    /// <summary>Arc exit easing (<c>cubic-bezier(0.4, 0, 1, 1)</c>).</summary>
    public static double ExitEase(double x) => EvalCubicBezier(x, 0.4, 0.0, 1.0, 1.0);

    /// <summary>Arc ease-in-out (<c>cubic-bezier(0.4, 0, 0.2, 1)</c>).</summary>
    public static double InOutEase(double x) => EvalCubicBezier(x, 0.4, 0.0, 0.2, 1.0);

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }

    /// <summary>Picks light or dark tag text based on relative luminance of <paramref name="bg"/> (threshold 0.62).</summary>
    public static Color TagTextColor(Color bg, Color lightText, Color darkText)
    {
        double lum = 0.2126 * bg.R + 0.7152 * bg.G + 0.0722 * bg.B;
        return lum > 0.62 ? darkText : lightText;
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>Computed theme palette snapshot for <see cref="AgentCursor"/> (Light &amp; Dark OKLCH compliant).</summary>
internal readonly struct AgentCursorPalette
{
    public Color Surface { get; }
    public Color SurfaceRaised { get; }
    public Color SurfaceMuted { get; }
    public Color Border { get; }
    public Color BorderSubtle { get; }
    public Color Foreground { get; }
    public Color TextSecondary { get; }
    public Color TextMuted { get; }
    public Color Accent { get; }
    public Color Series2 { get; }
    public Color Success { get; }
    public Color Danger { get; }
    public Color TagLightText { get; }
    public Color TagDarkText { get; }
    public bool IsDark { get; }

    public AgentCursorPalette(ArcDesignTokens tokens)
    {
        Surface = tokens.Surface;
        SurfaceRaised = tokens.SurfaceRaised;
        SurfaceMuted = tokens.SurfaceMuted;
        Border = tokens.Border;
        BorderSubtle = tokens.BorderSubtle;
        Foreground = tokens.Foreground;
        TextSecondary = tokens.TextSecondary;
        TextMuted = tokens.TextMuted;
        Accent = tokens.Accent;
        Series2 = tokens.Series2;
        Success = tokens.Success;
        Danger = tokens.Danger;
        var lightNeutrals = ArcPalette.Neutrals(false);
        TagDarkText = lightNeutrals.Foreground;
        TagLightText = lightNeutrals.Surface;
        IsDark = tokens.IsDark;
    }
}

/// <summary>Closed-form physical spring scalar backed by <see cref="SpringSolver"/>.</summary>
internal struct AgentCursorSpring
{
    private SpringSpec _spec;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private double _value;
    private double _velocity;
    private double _target;
    private bool _animating;
    private bool _initialized;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;

    public void Jump(double value)
    {
        _initialized = true;
        _value = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void Stop()
    {
        _target = _value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.05)
    {
        if (!_initialized)
        {
            _initialized = true;
            if (!animate)
            {
                Jump(target);
                return;
            }
        }
        if (Math.Abs(_target - target) < restDelta && (_animating || Math.Abs(_value - target) < restDelta))
        {
            return;
        }
        if (!animate)
        {
            Jump(target);
            return;
        }
        _spec = spec;
        _target = target;
        _x0 = _value - target;
        _v0 = _velocity;
        _elapsed = 0.0;
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.05)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.05, double restVelocity = 0.1)
    {
        if (!_animating) return false;
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if ((Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity) || _elapsed > 4.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Easing mode for scalar tweens.</summary>
internal enum AgentCursorEase : byte
{
    Standard,
    Enter,
    Exit,
    InOut,
}

/// <summary>Zero-allocation scalar tween driven by elapsed dt.</summary>
internal struct AgentCursorTween
{
    private double _from;
    private double _to;
    private double _value;
    private double _elapsed;
    private double _duration;
    private AgentCursorEase _ease;
    private bool _animating;

    public readonly double Value => _value;
    public readonly double Target => _to;
    public readonly bool IsAnimating => _animating;

    public AgentCursorTween(double initial)
    {
        _from = initial;
        _to = initial;
        _value = initial;
        _elapsed = 0.0;
        _duration = 0.0;
        _ease = AgentCursorEase.Standard;
        _animating = false;
    }

    public void Jump(double value)
    {
        _from = value;
        _to = value;
        _value = value;
        _elapsed = 0.0;
        _duration = 0.0;
        _animating = false;
    }

    public void Stop()
    {
        _from = _value;
        _to = _value;
        _elapsed = 0.0;
        _duration = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, double durationSeconds, AgentCursorEase ease, bool animate)
    {
        if (!animate || durationSeconds <= 1e-6 || Math.Abs(_value - target) < 1e-5)
        {
            Jump(target);
            return;
        }
        if (_animating && Math.Abs(_to - target) < 1e-5)
        {
            return;
        }
        _from = _value;
        _to = target;
        _elapsed = 0.0;
        _duration = durationSeconds;
        _ease = ease;
        _animating = true;
    }

    public bool Step(double dt)
    {
        if (!_animating) return false;
        _elapsed += Math.Max(0.0, dt);
        if (_elapsed >= _duration)
        {
            Jump(_to);
            return true;
        }
        double raw = Math.Clamp(_elapsed / _duration, 0.0, 1.0);
        double eased = _ease switch
        {
            AgentCursorEase.Enter => AgentCursorTokens.EnterEase(raw),
            AgentCursorEase.Exit => AgentCursorTokens.ExitEase(raw),
            AgentCursorEase.InOut => AgentCursorTokens.InOutEase(raw),
            _ => AgentCursorTokens.StandardEase(raw),
        };
        _value = _from + (_to - _from) * eased;
        return true;
    }
}

/// <summary>Zero-allocation steady-state DisplayList cache for Lucide/custom SVG icons.</summary>
internal sealed class AgentCursorIconCache
{
    private const int MaxEntries = 128;

    private readonly record struct Key(SvgDocument Doc, uint ColorKey, int SizeTenths);

    private readonly Dictionary<Key, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = AgentCursorTokens.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, colorKey, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();
}
