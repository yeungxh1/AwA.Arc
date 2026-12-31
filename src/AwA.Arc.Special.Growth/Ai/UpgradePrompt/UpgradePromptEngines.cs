using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Closed-form velocity-preserving physical spring scalar backed by <see cref="SpringSolver"/>.
/// Settles cleanly to <see cref="Target"/> with zero residual drift or idle timers.
/// </summary>
internal struct UpgradePromptSpringScalar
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

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.0008)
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
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.005)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.0008, double restVelocity = 0.005)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if ((Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity) || _elapsed > 3.5)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Cached vector display-list drawer for Lucide <see cref="SvgDocument"/> glyphs.</summary>
internal sealed class UpgradePromptIconCache
{
    private readonly record struct Key(SvgDocument Doc, uint Rgba, int SizeTenths);
    private const int MaxEntries = 96;
    private readonly Dictionary<Key, DisplayList> _cache = new();

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (target.Width <= 0f || target.Height <= 0f || color.A <= 0.004f)
        {
            return;
        }
        uint rgba = PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, rgba, sizeTenths);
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

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>
/// Crossfading text slot matching <c>UpgradePromptText</c> (100 ms exit, 160 ms enter + 2 px rise in Full;
/// plain 120 ms fade in Reduced; instant in Off) with zero per-frame DOM rebuilds.
/// </summary>
internal struct UpgradePromptTextSwap
{
    public string Outgoing;
    public string Current;
    public double OutElapsed;
    public double InElapsed;
    public double OutDuration;
    public double InDuration;
    public bool Animating;
    public bool Rise;
    private bool _initialized;

    public readonly bool IsAnimating => Animating;

    public bool Show(string text, bool animate, ArcMotionLevel motion)
    {
        text ??= string.Empty;
        if (_initialized && string.Equals(Current, text, StringComparison.Ordinal))
        {
            return false;
        }
        if (!_initialized || !animate || motion == ArcMotionLevel.Off)
        {
            _initialized = true;
            Outgoing = string.Empty;
            Current = text;
            OutElapsed = 0.0;
            InElapsed = 0.0;
            OutDuration = 0.0;
            InDuration = 0.0;
            Animating = false;
            Rise = false;
            return true;
        }

        Outgoing = Current ?? string.Empty;
        Current = text;
        OutElapsed = 0.0;
        InElapsed = 0.0;
        if (motion == ArcMotionLevel.Reduced)
        {
            OutDuration = UpgradePromptTokens.TextReducedSeconds;
            InDuration = UpgradePromptTokens.TextReducedSeconds;
            Rise = false;
        }
        else
        {
            OutDuration = UpgradePromptTokens.TextOutSeconds;
            InDuration = UpgradePromptTokens.TextInSeconds;
            Rise = true;
        }
        Animating = true;
        return true;
    }

    public bool Step(double dt)
    {
        if (!Animating)
        {
            return false;
        }
        OutElapsed += dt;
        InElapsed += dt;
        if (OutElapsed >= OutDuration && InElapsed >= InDuration)
        {
            Outgoing = string.Empty;
            Animating = false;
        }
        return true;
    }

    public void Snap()
    {
        Outgoing = string.Empty;
        Animating = false;
    }

    public readonly void Paint(
        DrawingContext dc,
        TextEngine engine,
        float x,
        float y,
        float maxWidth,
        float fontSize,
        float lineHeight,
        FontWeight weight,
        Color color,
        int maxLines = 1,
        bool rightAlign = false,
        bool tabular = false)
    {
        if (maxWidth <= 1f) return;

        if (Animating && !string.IsNullOrEmpty(Outgoing) && OutDuration > 0.0 && OutElapsed < OutDuration)
        {
            double p = UpgradePromptTokens.EaseExit(OutElapsed / OutDuration);
            float alpha = (float)(1.0 - p);
            if (alpha > 0.01f)
            {
                DrawText(dc, engine, Outgoing, x, y, maxWidth, fontSize, lineHeight, weight,
                    ArcSpecialAiParts.WithAlpha(color, color.A * alpha), maxLines, rightAlign, tabular);
            }
        }

        if (!string.IsNullOrEmpty(Current))
        {
            float alpha = 1f;
            float riseY = 0f;
            if (Animating && InDuration > 0.0 && InElapsed < InDuration)
            {
                double p = UpgradePromptTokens.EaseEnter(InElapsed / InDuration);
                alpha = (float)p;
                if (Rise)
                {
                    riseY = (float)((1.0 - p) * UpgradePromptTokens.TextRisePx);
                }
            }
            if (alpha > 0.01f)
            {
                DrawText(dc, engine, Current, x, y + riseY, maxWidth, fontSize, lineHeight, weight,
                    ArcSpecialAiParts.WithAlpha(color, color.A * alpha), maxLines, rightAlign, tabular);
            }
        }
    }

    internal static void DrawText(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float x,
        float y,
        float maxWidth,
        float fontSize,
        float lineHeight,
        FontWeight weight,
        Color color,
        int maxLines = 1,
        bool rightAlign = false,
        bool tabular = false)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 1f) return;
        var style = new TextStyle
        {
            FontFamilies = UpgradePromptTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
            Features = tabular ? s_tnum : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = Math.Max(1, maxLines),
            WhiteSpace = maxLines > 1 ? WhiteSpace.Normal : WhiteSpace.NoWrap,
            Ellipsis = "\u2026",
        };
        var layout = engine.CreateLayout(text, para, maxWidth);
        float drawX = rightAlign ? MathF.Max(x, x + maxWidth - layout.Width) : x;
        layout.Paint(dc, new Point(drawX, y), new Paint(color));
    }

    private static readonly FontFeature[] s_tnum = [new FontFeature("tnum", 1)];
}

/// <summary>Tone kind for tinted badges, status icons, and meter fill (1:1 TKCode.Arc).</summary>
internal enum UpgradePromptToneKind : byte
{
    Accent,
    Warning,
    Success,
    Neutral,
}

/// <summary>
/// Retained header engine: 36 px rounded tinted badge with pop-swapped 18 px glyph,
/// 18/24 semibold title, and 2-line 14/20 secondary description — all crossfading in place
/// with zero DOM rebuilds.
/// </summary>
internal sealed class UpgradePromptHeaderEngine
{
    public bool Compact { get; set; }
    private UpgradePromptTextSwap _title;
    private UpgradePromptTextSwap _description;
    private SvgDocument _glyph = ArcIcons.Zap;
    private UpgradePromptToneKind _tone = UpgradePromptToneKind.Accent;
    private double _badgePopElapsed = UpgradePromptTokens.BadgePopSeconds;
    private bool _badgePopping;
    private bool _hasGlyph;

    public string Title => _title.Current ?? string.Empty;
    public string Description => _description.Current ?? string.Empty;
    public UpgradePromptToneKind Tone => _tone;
    public bool IsAnimating => _title.IsAnimating || _description.IsAnimating || _badgePopping;

    public bool Update(
        string title,
        string description,
        SvgDocument glyph,
        UpgradePromptToneKind tone,
        bool animate,
        ArcMotionLevel motion)
    {
        bool dirty = false;
        dirty |= _title.Show(title, animate, motion);
        dirty |= _description.Show(description, animate, motion);
        if (_tone != tone)
        {
            _tone = tone;
            dirty = true;
        }
        if (!ReferenceEquals(_glyph, glyph))
        {
            bool first = !_hasGlyph;
            _hasGlyph = true;
            _glyph = glyph;
            if (animate && !first && motion == ArcMotionLevel.Full)
            {
                _badgePopElapsed = 0.0;
                _badgePopping = true;
            }
            else
            {
                _badgePopElapsed = UpgradePromptTokens.BadgePopSeconds;
                _badgePopping = false;
            }
            dirty = true;
        }
        else if (!_hasGlyph)
        {
            _hasGlyph = true;
            dirty = true;
        }
        return dirty;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            bool was = IsAnimating;
            Snap();
            return was;
        }
        bool dirty = false;
        dirty |= _title.Step(dt);
        dirty |= _description.Step(dt);
        if (_badgePopping)
        {
            _badgePopElapsed += dt;
            if (_badgePopElapsed >= UpgradePromptTokens.BadgePopSeconds)
            {
                _badgePopElapsed = UpgradePromptTokens.BadgePopSeconds;
                _badgePopping = false;
            }
            dirty = true;
        }
        return dirty;
    }

    public void Snap()
    {
        _title.Snap();
        _description.Snap();
        _badgePopping = false;
        _badgePopElapsed = UpgradePromptTokens.BadgePopSeconds;
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, UpgradePromptIconCache icons)
    {
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;

        // 1. 36x36 tinted badge tile (10px radius)
        if (Compact)
        {
            _title.Paint(dc, engine, 0, -1, w, 15, 17, FontWeight.Medium, tokens.Foreground);
            _description.Paint(dc, engine, 0, 22, w, 13, 20, FontWeight.Normal, tokens.TextSecondary);
            return;
        }
        var (fill, ink) = ResolveTone(tokens, _tone);
        var badgeRect = new Rect(0f, 0f, UpgradePromptTokens.BadgeSize, UpgradePromptTokens.BadgeSize);
        dc.FillRoundRect(new RoundRect(badgeRect, UpgradePromptTokens.BadgeRadius), fill);

        float popScale = 1f;
        if (_badgePopping)
        {
            double p = UpgradePromptTokens.EaseEnter(_badgePopElapsed / UpgradePromptTokens.BadgePopSeconds);
            popScale = (float)(0.82 + 0.18 * p);
        }
        float glyphSize = UpgradePromptTokens.BadgeGlyphSize;
        float cx = UpgradePromptTokens.BadgeSize * 0.5f;
        float cy = UpgradePromptTokens.BadgeSize * 0.5f;
        dc.Save();
        dc.Translate(cx, cy);
        if (MathF.Abs(popScale - 1f) > 0.001f)
        {
            dc.Transform(Matrix3x2.CreateScale(popScale, popScale));
        }
        icons.Draw(dc, _glyph, new Rect(-glyphSize * 0.5f, -glyphSize * 0.5f, glyphSize, glyphSize), ink);
        dc.Restore();

        // 2. Title (18/24 semibold) + 4px gap + 2-line Description (14/20 secondary)
        float textX = UpgradePromptTokens.BadgeSize + UpgradePromptTokens.HeaderGap;
        float textW = MathF.Max(1f, w - textX);
        _title.Paint(
            dc, engine,
            textX, 0f, textW,
            UpgradePromptTokens.TitleFontSize, UpgradePromptTokens.TitleLineHeight,
            FontWeight.SemiBold, tokens.Foreground,
            maxLines: 1);

        _description.Paint(
            dc, engine,
            textX, UpgradePromptTokens.TitleLineHeight + 4f, textW,
            UpgradePromptTokens.BodyFontSize, UpgradePromptTokens.BodyLineHeight,
            FontWeight.Normal, tokens.TextSecondary,
            maxLines: 2);
    }

    private static (Color Fill, Color Ink) ResolveTone(ArcDesignTokens t, UpgradePromptToneKind tone) => tone switch
    {
        UpgradePromptToneKind.Warning => (t.WarningSubtle, t.Warning),
        UpgradePromptToneKind.Success => (t.SuccessSubtle, t.Success),
        UpgradePromptToneKind.Neutral => (t.SurfaceMuted, t.TextSecondary),
        _ => (t.AccentSubtle, t.Accent),
    };
}

/// <summary>
/// Retained usage quota meter engine (1:1 <c>UpgradePromptMeterBar</c> + label/status rows):
/// draws label + tabular count, an 8 px clipped pill bar animating on <c>FillSpring (0.5 s, bounce 0)</c>
/// where the fill pill translates from the left so its rounded end never stretches, and the status icon/text/note row.
/// </summary>
internal sealed class UpgradePromptMeterEngine
{
    public bool Compact { get; set; }
    private UpgradePromptTextSwap _label;
    private UpgradePromptTextSwap _count;
    private static readonly ParagraphStyle s_badgeStyle = new()
    {
        TextStyle = new TextStyle { FontFamilies = UpgradePromptTokens.UiFonts, FontSize = 12, FontWeight = FontWeight.Normal },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
    private UpgradePromptTextSwap _statusText;
    private UpgradePromptTextSwap _note;
    private UpgradePromptSpringScalar _fill;
    private SvgDocument _statusGlyph = ArcIcons.Gauge;
    private UpgradePromptToneKind _tone = UpgradePromptToneKind.Accent;

    public double TargetFill => _fill.Target;
    public double ShownFill => _fill.Value;
    public string MeterLabel => _label.Current ?? string.Empty;
    public string MeterCount => _count.Current ?? string.Empty;
    public string StatusText => _statusText.Current ?? string.Empty;
    public string MeterNote => _note.Current ?? string.Empty;
    public UpgradePromptToneKind Tone => _tone;
    public bool IsAnimating => _fill.IsAnimating || _label.IsAnimating || _count.IsAnimating || _statusText.IsAnimating || _note.IsAnimating;

    public bool Update(
        string label,
        string count,
        double share,
        SvgDocument statusGlyph,
        string statusText,
        string note,
        UpgradePromptToneKind tone,
        bool animate,
        ArcMotionLevel motion)
    {
        bool dirty = false;
        dirty |= _label.Show(label, animate, motion);
        dirty |= _count.Show(count, animate, motion);
        dirty |= _statusText.Show(statusText, animate, motion);
        dirty |= _note.Show(note, animate, motion);

        double clamped = Math.Clamp(share, 0.0, 1.0);
        bool animateBar = animate && motion == ArcMotionLevel.Full;
        if (Math.Abs(_fill.Target - clamped) > 0.0005 || (!_fill.IsAnimating && Math.Abs(_fill.Value - clamped) > 0.0005))
        {
            _fill.AnimateTo(clamped, UpgradePromptTokens.FillSpring, animateBar, restDelta: 0.0008);
            dirty = true;
        }
        else if (!animateBar && _fill.IsAnimating)
        {
            _fill.Jump(clamped);
            dirty = true;
        }

        if (!ReferenceEquals(_statusGlyph, statusGlyph))
        {
            _statusGlyph = statusGlyph;
            dirty = true;
        }
        if (_tone != tone)
        {
            _tone = tone;
            dirty = true;
        }
        return dirty;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            bool was = IsAnimating;
            Snap();
            return was;
        }
        bool dirty = false;
        if (motion == ArcMotionLevel.Full)
        {
            dirty |= _fill.Step(dt, restDelta: 0.0008, restVelocity: 0.004);
        }
        else if (_fill.IsAnimating)
        {
            _fill.Jump(_fill.Target);
            dirty = true;
        }
        dirty |= _label.Step(dt);
        dirty |= _count.Step(dt);
        dirty |= _statusText.Step(dt);
        dirty |= _note.Step(dt);
        return dirty;
    }

    public void Snap()
    {
        _fill.Jump(_fill.Target);
        _label.Snap();
        _count.Snap();
        _statusText.Snap();
        _note.Snap();
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, UpgradePromptIconCache icons)
    {
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;

        // Row 1: label (left) + tabular count (right)
        if (Compact)
        {
            _count.Paint(dc, engine, 0, 4, w, 13, 20, FontWeight.Normal, tokens.TextSecondary, rightAlign: true, tabular: true);
            bool success = _tone == UpgradePromptToneKind.Success;
            var badgeInk = success ? tokens.Success : tokens.Warning;
            float labelWidth = engine.CreateLayout(StatusText, s_badgeStyle, w).Width;
            var statusBadge = new RoundRect(new Rect(.5f, .5f, labelWidth + 36, 21), 11);
            dc.FillRoundRect(statusBadge, ArcSpecialAiParts.WithAlpha(badgeInk, .06f));
            dc.StrokeRoundRect(statusBadge, ArcSpecialAiParts.WithAlpha(badgeInk, .18f), new Stroke(1));
            icons.Draw(dc, success ? ArcIcons.Check : _statusGlyph, new Rect(9, 4, 14, 14), badgeInk);
            _statusText.Paint(dc, engine, 28, 3, w - 105, 12, 16, FontWeight.Normal, badgeInk);
            dc.FillRoundRect(new RoundRect(new Rect(0, 31, w, 6), 3), ArcSpecialAiParts.WithAlpha(tokens.Foreground, .08f));
            float width = Math.Clamp((float)_fill.Value, 0, 1) * w;
            if (width > 0)
                dc.FillRoundRect(new RoundRect(new Rect(0, 31, width, 6), 3), tokens.Accent);
            return;
        }

        float countW = MathF.Min(140f, w * 0.45f);
        float labelW = MathF.Max(1f, w - countW - 12f);
        _label.Paint(
            dc, engine,
            0f, 0f, labelW,
            UpgradePromptTokens.BodyFontSize, UpgradePromptTokens.BodyLineHeight,
            FontWeight.Medium, tokens.Foreground,
            maxLines: 1);
        _count.Paint(
            dc, engine,
            w - countW, 0f, countW,
            UpgradePromptTokens.BodyFontSize, UpgradePromptTokens.BodyLineHeight,
            FontWeight.Normal, tokens.TextSecondary,
            maxLines: 1, rightAlign: true, tabular: true);

        // Row 2: 8px clipped pill meter bar (translated pill so rounded end never stretches)
        float barY = UpgradePromptTokens.BodyLineHeight + UpgradePromptTokens.MeterGap;
        float barH = UpgradePromptTokens.MeterHeight;
        float radius = barH * 0.5f;
        var trackRect = new Rect(0f, barY, w, barH);
        var trackRr = new RoundRect(trackRect, radius);
        dc.FillRoundRect(trackRr, tokens.SurfaceMuted);

        double shown = Math.Clamp(_fill.Value, 0.0, 1.0);
        if (shown > 0.001)
        {
            Color fillColor = _tone switch
            {
                UpgradePromptToneKind.Warning => tokens.Warning,
                UpgradePromptToneKind.Success => tokens.Success,
                _ => tokens.Accent,
            };
            dc.Save();
            dc.ClipRoundRect(trackRr);
            float offset = (float)((shown - 1.0) * w);
            dc.FillRoundRect(new RoundRect(new Rect(offset, barY, w, barH), radius), fillColor);
            dc.Restore();
        }

        // Row 3: status icon + status text (left) + meter note (right)
        float statusY = barY + barH + UpgradePromptTokens.MeterGap;
        Color iconInk = _tone switch
        {
            UpgradePromptToneKind.Warning => tokens.Warning,
            UpgradePromptToneKind.Success => tokens.Success,
            _ => tokens.TextMuted,
        };
        Color statusInk = _tone switch
        {
            UpgradePromptToneKind.Warning => tokens.Warning,
            UpgradePromptToneKind.Success => tokens.Success,
            _ => tokens.TextSecondary,
        };

        float iconSize = UpgradePromptTokens.StatusIconSize;
        float iconY = statusY + (UpgradePromptTokens.SmallLineHeight - iconSize) * 0.5f;
        icons.Draw(dc, _statusGlyph, new Rect(0f, iconY, iconSize, iconSize), iconInk);

        float noteW = string.IsNullOrEmpty(_note.Current) && string.IsNullOrEmpty(_note.Outgoing) ? 0f : MathF.Min(130f, w * 0.42f);
        float statusX = iconSize + UpgradePromptTokens.StatusGap;
        float statusW = MathF.Max(1f, w - statusX - (noteW > 0f ? noteW + 6f : 0f));

        _statusText.Paint(
            dc, engine,
            statusX, statusY, statusW,
            UpgradePromptTokens.SmallFontSize, UpgradePromptTokens.SmallLineHeight,
            FontWeight.Normal, statusInk,
            maxLines: 1);

        if (noteW > 0f)
        {
            _note.Paint(
                dc, engine,
                w - noteW, statusY, noteW,
                UpgradePromptTokens.SmallFontSize, UpgradePromptTokens.SmallLineHeight,
                FontWeight.Normal, tokens.TextMuted,
                maxLines: 1, rightAlign: true);
        }
    }
}

/// <summary>
/// Retained rolling price odometer engine (1:1 <c>RollingDigits</c> with <c>PriceRoll = Spring(0.30s, bounce 0)</c>):
/// draws plan name, 32 px display rolling digits with tabular numerals and per-digit clipped vertical reel motion,
/// plus <c>/ month</c> period suffix. Zero per-frame DOM rebuilds and cached digit layouts.
/// </summary>
internal sealed class UpgradePromptPriceEngine
{
    public bool Compact { get; set; }
    private static readonly FontFeature[] s_tnum = [new FontFeature("tnum", 1)];

    private string _planName = string.Empty;
    private string _prefix = "$";
    private string _period = "/ month";
    private int _decimals;
    private UpgradePromptSpringScalar _value;
    // Wheel zero is the least significant displayed digit. Each column has its
    // own spring so a mid-roll reversal starts at that glyph's current velocity.
    private UpgradePromptSpringScalar[] _reels = [];

    // Cached digit layouts
    private TextEngine? _cachedEngine;
    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private readonly Dictionary<string, TextLayout> _miscLayouts = new(16, StringComparer.Ordinal);
    private float _digitWidth;
    private float _lineHeight;

    public double TargetValue => _value.Target;
    public double DisplayedValue => _value.Value;
    public bool IsRolling
    {
        get
        {
            if (_value.IsAnimating) return true;
            foreach (ref readonly var reel in _reels.AsSpan())
                if (reel.IsAnimating) return true;
            return false;
        }
    }

    internal double ReelPosition(int place) => _reels[place].Value;
    public string DisplayText => _prefix + UpgradePromptFormat.FormatNumber(_value.Value, _decimals);

    public bool Update(
        string planName,
        string prefix,
        decimal price,
        int decimals,
        string period,
        bool animate,
        ArcMotionLevel motion)
    {
        bool dirty = false;
        if (!string.Equals(_planName, planName, StringComparison.Ordinal))
        {
            _planName = planName;
            dirty = true;
        }
        if (!string.Equals(_prefix, prefix, StringComparison.Ordinal))
        {
            _prefix = prefix;
            dirty = true;
        }
        if (!string.Equals(_period, period, StringComparison.Ordinal))
        {
            _period = period;
            dirty = true;
        }
        bool precisionChanged = _decimals != decimals;
        _decimals = decimals;
        double target = (double)price;
        bool shouldRoll = animate && !precisionChanged && motion == ArcMotionLevel.Full;
        if (_reels.Length == 0 || precisionChanged || Math.Abs(_value.Target - target) > 0.0005)
        {
            // Every column rolls at the same time. From $16 to $20 the tens
            // wheel moves from 1 to 2 while the units wheel moves from 16 to 20.
            double scaled = Math.Round(Math.Abs(target) * Math.Pow(10, decimals), MidpointRounding.AwayFromZero);
            int digits = Math.Max(decimals + 1, (int)Math.Log10(Math.Max(1, scaled)) + 1);
            if (_reels.Length < digits) Array.Resize(ref _reels, digits);
            if (shouldRoll) _value.AnimateTo(target, UpgradePromptTokens.PriceRollSpring, true, restDelta: 0.005);
            else _value.Jump(target);
            foreach (ref var reel in _reels.AsSpan())
            {
                if (shouldRoll) reel.AnimateTo(scaled, UpgradePromptTokens.PriceRollSpring, true, restDelta: 0.005);
                else reel.Jump(scaled);
                scaled = Math.Floor(scaled / 10);
            }
            dirty = true;
        }
        else if (!shouldRoll && IsRolling)
        {
            Snap();
            dirty = true;
        }
        return dirty;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!IsRolling) return false;
        if (motion != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        bool changed = _value.Step(dt, restDelta: 0.005, restVelocity: 0.02);
        foreach (ref var reel in _reels.AsSpan())
            changed |= reel.Step(dt, restDelta: 0.005, restVelocity: 0.02);
        return changed;
    }

    public void Snap()
    {
        _value.Jump(_value.Target);
        foreach (ref var reel in _reels.AsSpan()) reel.Jump(reel.Target);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        EnsureCache(engine);

        // 1. Plan name (14/20 medium secondary)
        if (!Compact && !string.IsNullOrEmpty(_planName))
        {
            UpgradePromptTextSwap.DrawText(
                dc, engine, _planName,
                0f, 0f, w,
                UpgradePromptTokens.BodyFontSize, UpgradePromptTokens.BodyLineHeight,
                FontWeight.Medium, tokens.TextSecondary,
                maxLines: 1);
        }

        // 2. 32px rolling price on 40px line
        float priceTop = Compact ? 0 : UpgradePromptTokens.BodyLineHeight + 2f;
        float digitY = priceTop + MathF.Max(0f, ((Compact ? 22 : UpgradePromptTokens.PriceHeight) - _lineHeight) * 0.5f);
        string text = DisplayText;
        float cursorX = 0f;

        int places = 0;
        for (int i = _prefix.Length; i < text.Length; i++)
            if (char.IsAsciiDigit(text[i])) places++;
        var fgPaint = new Paint(tokens.Foreground);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (i >= _prefix.Length && char.IsAsciiDigit(ch))
            {
                int place = --places;
                if (place < _reels.Length && _reels[place].IsAnimating)
                {
                    double position = _reels[place].Value;
                    double whole = Math.Floor(position);
                    int digit = ((int)(whole % 10) + 10) % 10;
                    float pitch = Compact ? 15f : UpgradePromptTokens.PriceFontSize;
                    float offset = (float)(position - whole) * pitch;
                    dc.Save();
                    dc.ClipRect(new Rect(cursorX - 0.5f, digitY + (_lineHeight - pitch) / 2, _digitWidth + 1, pitch));
                    var current = _digitLayouts[digit]!;
                    var next = _digitLayouts[(digit + 1) % 10]!;
                    current.Paint(dc, new Point(cursorX + (_digitWidth - current.Width) / 2, digitY - offset), fgPaint);
                    next.Paint(dc, new Point(cursorX + (_digitWidth - next.Width) / 2, digitY + pitch - offset), fgPaint);
                    dc.Restore();
                }
                else
                {
                    var layout = _digitLayouts[ch - '0']!;
                    layout.Paint(dc, new Point(cursorX + (_digitWidth - layout.Width) / 2, digitY), fgPaint);
                }
                cursorX += _digitWidth;
            }
            else
            {
                var layout = GetMiscLayout(engine, ch.ToString());
                layout.Paint(dc, new Point(cursorX, digitY), fgPaint);
                cursorX += layout.Width;
            }
        }

        // 3. "/ month" suffix bottom-aligned (6px after digits)
        if (!string.IsNullOrEmpty(_period))
        {
            float periodX = cursorX + UpgradePromptTokens.PeriodGap;
            float periodW = MathF.Max(1f, w - periodX);
            float periodY = Compact ? 3 : priceTop + UpgradePromptTokens.PriceHeight - UpgradePromptTokens.BodyLineHeight - 4f;
            UpgradePromptTextSwap.DrawText(
                dc, engine, _period,
                periodX, periodY, periodW,
                Compact ? 13 : UpgradePromptTokens.BodyFontSize, UpgradePromptTokens.BodyLineHeight,
                FontWeight.Normal, tokens.TextMuted,
                maxLines: 1);
        }
    }

    private void EnsureCache(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine) && _digitLayouts[0] is not null)
        {
            return;
        }
        DisposeLayouts();
        _cachedEngine = engine;
        var style = new TextStyle
        {
            FontFamilies = UpgradePromptTokens.DisplayFonts,
            FontSize = Compact ? 15 : UpgradePromptTokens.PriceFontSize,
            FontWeight = Compact ? FontWeight.Medium : FontWeight.SemiBold,
            Features = s_tnum,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        float maxW = 0f;
        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(((char)('0' + d)).ToString(), para, 200f);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
            if (layout.Height > maxH) maxH = layout.Height;
        }
        _digitWidth = Compact ? maxW : MathF.Max(14f, maxW);
        _lineHeight = MathF.Max(Compact ? 15 : UpgradePromptTokens.PriceFontSize, maxH);
    }

    private TextLayout GetMiscLayout(TextEngine engine, string text)
    {
        if (_miscLayouts.TryGetValue(text, out var existing))
        {
            return existing;
        }
        var style = new TextStyle
        {
            FontFamilies = UpgradePromptTokens.DisplayFonts,
            FontSize = Compact ? 15 : UpgradePromptTokens.PriceFontSize,
            FontWeight = Compact ? FontWeight.Medium : FontWeight.SemiBold,
            Features = s_tnum,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, 200f);
        _miscLayouts[text] = layout;
        return layout;
    }

    public void DisposeLayouts()
    {
        for (int i = 0; i < 10; i++)
        {
            _digitLayouts[i] = null;
        }
        _miscLayouts.Clear();
        _cachedEngine = null;
    }
}

/// <summary>
/// Retained gliding pill engine for the Monthly ↔ Yearly billing toggle:
/// paints the segmented pill track and the active pill gliding smoothly on <c>ToggleGlideSpring (0.24 s, bounce 0)</c>.
/// </summary>
internal sealed class UpgradePromptTogglePillEngine
{
    public bool Compact { get; set; }
    private UpgradePromptSpringScalar _x;
    private UpgradePromptSpringScalar _w;
    private double _normalized = 1.0; // 0 = Monthly, 1 = Yearly
    private bool _hasBounds;
    private bool _hasExactBounds;

    public double Position => _x.Value;
    public double Normalized => _normalized;
    public bool HasExactBounds => _hasExactBounds;
    public bool IsAnimating => _x.IsAnimating || _w.IsAnimating;

    public void SeedExactBounds(float x, float w)
    {
        if (w <= 1f) return;
        _hasBounds = true;
        _hasExactBounds = true;
        _x.Jump(x);
        _w.Jump(w);
    }

    public void SetTarget(UpgradePromptInterval interval, float pillX, float pillW, bool hasExactBounds, bool animate, ArcMotionLevel motion)
    {
        _normalized = interval == UpgradePromptInterval.Yearly ? 1.0 : 0.0;
        if (hasExactBounds && pillW > 1f)
        {
            // Only spring-animate if we already had exact pixel bounds (don't animate from normalized 0..1 to pixels!)
            bool anim = animate && motion == ArcMotionLevel.Full && _hasExactBounds;
            _hasBounds = true;
            _hasExactBounds = true;
            _x.AnimateTo(pillX, UpgradePromptTokens.ToggleGlideSpring, anim, restDelta: 0.25);
            _w.AnimateTo(pillW, UpgradePromptTokens.ToggleGlideSpring, anim, restDelta: 0.25);
        }
        else
        {
            bool anim = animate && motion == ArcMotionLevel.Full && _hasBounds && !_hasExactBounds;
            _hasBounds = true;
            _hasExactBounds = false;
            _x.AnimateTo(_normalized, UpgradePromptTokens.ToggleGlideSpring, anim, restDelta: 0.002);
            _w.Jump(0.0);
        }
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!IsAnimating) return false;
        if (motion != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        bool dirty = false;
        double eps = _w.Target > 1.0 ? 0.25 : 0.002;
        dirty |= _x.Step(dt, restDelta: eps, restVelocity: 0.02);
        dirty |= _w.Step(dt, restDelta: 0.25, restVelocity: 0.02);
        return dirty;
    }

    public void Snap()
    {
        _x.Jump(_x.Target);
        _w.Jump(_w.Target);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 2f || h <= 2f) return;

        var dc = ctx.DrawingContext;
        float pad = Compact ? 4 : UpgradePromptTokens.TogglePadding;
        float innerH = MathF.Max(2f, h - pad * 2f);
        float radius = Compact ? 10 : innerH * 0.5f;

        float pillX;
        float pillW;
        if (_w.Value > 1.0)
        {
            pillX = Math.Clamp((float)_x.Value, pad, MathF.Max(pad, w - pad - (float)_w.Value));
            pillW = Math.Clamp((float)_w.Value, 12f, MathF.Max(12f, w - pad * 2f));
        }
        else
        {
            // Proportional fallback split: ~42% Monthly, ~58% Yearly (to fit "Save XX%" badge)
            float avail = MathF.Max(4f, w - pad * 2f);
            float t = (float)Math.Clamp(_x.Value, 0.0, 1.0);
            float monthlyW = avail * 0.42f;
            float yearlyW = avail - monthlyW;
            pillX = pad + monthlyW * t;
            pillW = monthlyW + (yearlyW - monthlyW) * t;
        }

        // Subtle shadow + surface pill
        var pillRect = new Rect(pillX, pad, pillW, innerH);
        dc.FillRoundRect(new RoundRect(pillRect, radius), tokens.Surface);
        dc.StrokePath(
            VectorPath.FromRoundRect(new RoundRect(pillRect, radius)),
            ArcSpecialAiParts.WithAlpha(tokens.BorderSubtle, 0.85f),
            new Stroke(1f));
    }
}

/// <summary>
/// Retained billing note + Danger error line occupying the exact same 2-line reserved slot
/// (1:1 TKCode.Arc: showing an error never changes the card height).
/// </summary>
internal sealed class UpgradePromptNoteErrorEngine
{
    private UpgradePromptTextSwap _note;
    private string _error = string.Empty;
    private bool _hasError;
    private double _errorAlpha;

    public string NoteText => _note.Current ?? string.Empty;
    public string ErrorText => _error;
    public bool HasError => _hasError;
    public bool IsAnimating => _note.IsAnimating || Math.Abs(_errorAlpha - (_hasError ? 1.0 : 0.0)) > 0.005;

    public bool Update(string note, string? error, bool animate, ArcMotionLevel motion)
    {
        bool dirty = _note.Show(note, animate, motion);
        bool nextErr = !string.IsNullOrEmpty(error);
        string nextErrText = nextErr ? error! : string.Empty;
        if (_hasError != nextErr || !string.Equals(_error, nextErrText, StringComparison.Ordinal))
        {
            _hasError = nextErr;
            _error = nextErrText;
            if (!animate || motion == ArcMotionLevel.Off)
            {
                _errorAlpha = _hasError ? 1.0 : 0.0;
            }
            dirty = true;
        }
        return dirty;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            bool was = IsAnimating;
            Snap();
            return was;
        }
        bool dirty = _note.Step(dt);
        double target = _hasError ? 1.0 : 0.0;
        if (Math.Abs(_errorAlpha - target) > 0.005)
        {
            double dur = _hasError ? UpgradePromptTokens.TextInSeconds : UpgradePromptTokens.TextOutSeconds;
            double step = dur > 0.0 ? dt / dur : 1.0;
            _errorAlpha = _hasError ? Math.Min(1.0, _errorAlpha + step) : Math.Max(0.0, _errorAlpha - step);
            dirty = true;
        }
        else if (_errorAlpha != target)
        {
            _errorAlpha = target;
            dirty = true;
        }
        return dirty;
    }

    public void Snap()
    {
        _note.Snap();
        _errorAlpha = _hasError ? 1.0 : 0.0;
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, UpgradePromptIconCache icons)
    {
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;

        float noteAlpha = (float)(1.0 - _errorAlpha);
        if (noteAlpha > 0.01f)
        {
            _note.Paint(
                dc, engine,
                0f, 0f, w,
                UpgradePromptTokens.SmallFontSize, UpgradePromptTokens.SmallLineHeight,
                FontWeight.Normal, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * noteAlpha),
                maxLines: 2);
        }

        if (_errorAlpha > 0.01f && !string.IsNullOrEmpty(_error))
        {
            var errColor = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * (float)_errorAlpha);
            float iconSize = UpgradePromptTokens.StatusIconSize;
            icons.Draw(dc, ArcIcons.CircleAlert, new Rect(0f, 1f, iconSize, iconSize), errColor);
            float tx = iconSize + UpgradePromptTokens.StatusGap;
            UpgradePromptTextSwap.DrawText(
                dc, engine, _error,
                tx, 0f, MathF.Max(1f, w - tx),
                UpgradePromptTokens.SmallFontSize, UpgradePromptTokens.SmallLineHeight,
                FontWeight.Normal, errColor,
                maxLines: 2);
        }
    }
}

/// <summary>
/// Retained Upgrade CTA button interior engine: renders the rotating <c>LoaderCircle</c> spinner during
/// <see cref="UpgradePromptState.Processing"/> (or <c>Sparkles</c> glyph otherwise) alongside the crossfading CTA label
/// with zero DOM rebuilds.
/// </summary>
internal sealed class UpgradePromptUpgradeCtaEngine
{
    private UpgradePromptTextSwap _label;
    private bool _loading;
    private bool _showSparkle = true;
    private double _spinAngle;

    public string Label => _label.Current ?? string.Empty;
    public bool IsLoading => _loading;
    public double SpinAngle => _spinAngle;
    public bool IsAnimating => _loading || _label.IsAnimating;

    public bool Update(string label, bool loading, bool showSparkle, bool animate, ArcMotionLevel motion)
    {
        bool dirty = _label.Show(label, animate, motion);
        if (_loading != loading)
        {
            _loading = loading;
            if (!loading) _spinAngle = 0.0;
            dirty = true;
        }
        if (_showSparkle != showSparkle)
        {
            _showSparkle = showSparkle;
            dirty = true;
        }
        return dirty;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        bool dirty = _label.Step(dt);
        if (_loading && motion == ArcMotionLevel.Full)
        {
            _spinAngle = (_spinAngle + dt * (Math.PI * 2.0 / UpgradePromptTokens.SpinnerPeriodSeconds)) % (Math.PI * 2.0);
            dirty = true;
        }
        return dirty;
    }

    public void Snap()
    {
        _label.Snap();
        if (!_loading) _spinAngle = 0.0;
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, UpgradePromptIconCache icons, ArcMotionLevel motion)
    {
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 1f || h <= 1f) return;

        var dc = ctx.DrawingContext;
        var engine = ctx.TextEngine;
        Color ink = tokens.AccentForeground;
        string text = _label.Current ?? string.Empty;

        var style = new TextStyle
        {
            FontFamilies = UpgradePromptTokens.UiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Medium,
            Color = ink,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "\u2026",
        };
        var layout = engine.CreateLayout(text, para, MathF.Max(1f, w - 24f));

        bool hasIcon = _loading || _showSparkle;
        float iconSize = 14f;
        float gap = hasIcon ? 6f : 0f;
        float totalW = (hasIcon ? iconSize + gap : 0f) + layout.Width;
        float startX = MathF.Max(0f, (w - totalW) * 0.5f);
        float cy = h * 0.5f;

        if (hasIcon)
        {
            float iconCx = startX + iconSize * 0.5f;
            dc.Save();
            dc.Translate(iconCx, cy);
            if (_loading && motion == ArcMotionLevel.Full)
            {
                dc.Transform(Matrix3x2.CreateRotation((float)_spinAngle));
            }
            var glyph = _loading ? ArcIcons.LoaderCircle : ArcIcons.Sparkles;
            icons.Draw(dc, glyph, new Rect(-iconSize * 0.5f, -iconSize * 0.5f, iconSize, iconSize), ink);
            dc.Restore();
        }

        float textX = startX + (hasIcon ? iconSize + gap : 0f);
        float textY = (h - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(textX, textY), new Paint(ink));
    }
}

/// <summary>Retained 2-line charged / simulated charge note on the Success panel.</summary>
internal sealed class UpgradePromptSuccessNoteEngine
{
    private string _text = string.Empty;

    public string Text => _text;

    public bool Update(string text)
    {
        text ??= string.Empty;
        if (string.Equals(_text, text, StringComparison.Ordinal))
        {
            return false;
        }
        _text = text;
        return true;
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        if (string.IsNullOrEmpty(_text) || ctx.ContentBox.Width <= 1f || ctx.ContentBox.Height <= 1f) return;
        UpgradePromptTextSwap.DrawText(
            ctx.DrawingContext, ctx.TextEngine, _text,
            0f, 0f, ctx.ContentBox.Width,
            UpgradePromptTokens.SmallFontSize, UpgradePromptTokens.SmallLineHeight,
            FontWeight.Normal, tokens.TextMuted,
            maxLines: 2);
    }
}

/// <summary>
/// 3-panel (Offer=0, Success=1, Reminder=2) state machine matching <c>UpgradePromptPanels</c>:
/// outgoing fades out in 100 ms (Exit), incoming waits 100 ms then fades in over 160 ms (Enter) with 4 px upward rise
/// (plain 120 ms fade in Reduced, instant in Off).
/// </summary>
internal sealed class UpgradePromptPanelChannel
{
    public const int OfferPanel = 0;
    public const int SuccessPanel = 1;
    public const int ReminderPanel = 2;

    private readonly double[] _opacity = [1.0, 0.0, 0.0];
    private readonly double[] _rise = [0.0, 0.0, 0.0];
    private readonly double[] _elapsed = [0.0, 0.0, 0.0];
    private readonly double[] _delay = [0.0, 0.0, 0.0];
    private readonly double[] _duration = [0.0, 0.0, 0.0];
    private readonly double[] _from = [1.0, 0.0, 0.0];
    private readonly double[] _target = [1.0, 0.0, 0.0];
    private readonly bool[] _animating = [false, false, false];
    private int _active = -1;

    public int Active => _active;
    public bool IsAnimating => _animating[0] || _animating[1] || _animating[2];
    public double OpacityOf(int index) => _opacity[index];
    public double RiseOf(int index) => _rise[index];

    public static int PanelOf(UpgradePromptState state) => state switch
    {
        UpgradePromptState.Success => SuccessPanel,
        UpgradePromptState.Reminder => ReminderPanel,
        _ => OfferPanel,
    };

    public bool Show(int index, bool animate, ArcMotionLevel motion)
    {
        if (_active == index)
        {
            return false;
        }
        bool first = _active < 0;
        _active = index;

        for (int i = 0; i < 3; i++)
        {
            double goal = i == index ? 1.0 : 0.0;
            if (animate && !first && motion != ArcMotionLevel.Off)
            {
                _from[i] = _opacity[i];
                _target[i] = goal;
                _elapsed[i] = 0.0;
                if (motion == ArcMotionLevel.Reduced)
                {
                    _delay[i] = 0.0;
                    _duration[i] = UpgradePromptTokens.PanelReducedSeconds;
                }
                else
                {
                    _delay[i] = i == index ? UpgradePromptTokens.PanelFadeOutSeconds : 0.0;
                    _duration[i] = i == index ? UpgradePromptTokens.PanelFadeInSeconds : UpgradePromptTokens.PanelFadeOutSeconds;
                }
                _rise[i] = i == index && motion == ArcMotionLevel.Full ? (1.0 - _opacity[i]) * UpgradePromptTokens.PanelRisePx : 0.0;
                _animating[i] = true;
            }
            else
            {
                _opacity[i] = goal;
                _from[i] = goal;
                _target[i] = goal;
                _rise[i] = 0.0;
                _animating[i] = false;
            }
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel motion)
    {
        if (!IsAnimating) return false;
        if (motion == ArcMotionLevel.Off)
        {
            Snap();
            return true;
        }

        bool dirty = false;
        for (int i = 0; i < 3; i++)
        {
            if (!_animating[i]) continue;
            _elapsed[i] += dt;
            double activeTime = _elapsed[i] - _delay[i];
            if (activeTime <= 0.0)
            {
                dirty = true;
                continue;
            }
            double raw = _duration[i] > 0.0 ? Math.Clamp(activeTime / _duration[i], 0.0, 1.0) : 1.0;
            double eased = _target[i] > 0.5 ? UpgradePromptTokens.EaseEnter(raw) : UpgradePromptTokens.EaseExit(raw);
            _opacity[i] = _from[i] + (_target[i] - _from[i]) * eased;
            _rise[i] = i == _active && motion == ArcMotionLevel.Full
                ? (1.0 - _opacity[i]) * UpgradePromptTokens.PanelRisePx
                : 0.0;
            if (raw >= 1.0)
            {
                _opacity[i] = _target[i];
                _rise[i] = 0.0;
                _animating[i] = false;
            }
            dirty = true;
        }
        return dirty;
    }

    public void Snap()
    {
        for (int i = 0; i < 3; i++)
        {
            double goal = i == _active ? 1.0 : 0.0;
            _opacity[i] = goal;
            _from[i] = goal;
            _target[i] = goal;
            _rise[i] = 0.0;
            _animating[i] = false;
        }
    }
}
