using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation steady-state <see cref="DisplayList"/> cache for 24×24 outline glyphs used by
/// <see cref="ReferralCard"/> (including Lucide paths matching official <c>TKCode.Arc.ReferralCardIcons</c>).
/// </summary>
internal sealed class ReferralGlyphCache
{
    private const int MaxEntries = 128;

    private static SvgDocument? s_gift;
    private static SvgDocument? s_userCheck;
    private static SvgDocument? s_mail;
    private static SvgDocument? s_clock;
    private static SvgDocument? s_circleCheck;

    internal static SvgDocument XPost => field ??= SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><path fill='currentColor' fill-rule='evenodd' d='M2 3h6l5 7 6-7h3l-8 9 8 9h-6l-6-7-6 7H1l8-9zm3 1.5 12 15h2L7 4.5z'/></svg>");
    internal static SvgDocument LinkedIn => field ??= SvgDocument.Parse(
        "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><rect width='22' height='22' x='1' y='1' rx='2' fill='#0a66c2'/>" +
        "<circle cx='6' cy='6' r='2' fill='#fff'/><path fill='#fff' d='M4 9h4v11H4zM10 9h3.5v1.6c1-2.6 7-3.3 7 2.2V20H17v-6c0-3-3.5-3-3.5.5V20H10z'/></svg>");

    public static SvgDocument Gift => s_gift ??= ParseStrokePaths(
        "M4 8h16a1 1 0 0 1 1 1v2a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V9a1 1 0 0 1 1-1z",
        "M12 8v13",
        "M19 12v7a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-7",
        "M7.5 8a2.5 2.5 0 0 1 0-5A4.8 8 0 0 1 12 8a4.8 8 0 0 1 4.5-5 2.5 2.5 0 0 1 0 5");

    public static SvgDocument UserCheck => s_userCheck ??= ParseStrokePaths(
        "m16 11 2 2 4-4",
        "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2",
        "M5 7a4 4 0 1 0 8 0a4 4 0 1 0-8 0");

    public static SvgDocument Mail => s_mail ??= ParseStrokePaths(
        "M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z",
        "m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7");

    public static SvgDocument Clock => s_clock ??= ParseStrokePaths(
        "M12 2a10 10 0 1 0 0 20 10 10 0 1 0 0-20z",
        "M12 6v6l4 2");

    public static SvgDocument CircleCheck => s_circleCheck ??= ParseStrokePaths(
        "M12 2a10 10 0 1 0 0 20 10 10 0 1 0 0-20z",
        "m9 12 2 2 4-4");

    public static SvgDocument ForStage(ReferralStage stage) => stage switch
    {
        ReferralStage.SignedUp => UserCheck,
        ReferralStage.Earned => CircleCheck,
        _ => Clock,
    };

    public static SvgDocument ForShare(ReferralShareChannel channel) => channel switch
    {
        ReferralShareChannel.Network => ArcIcons.Users,
        ReferralShareChannel.Email => Mail,
        _ => ArcIcons.Send,
    };

    private readonly record struct CacheKey(SvgDocument Doc, uint ColorKey, int SizeTenths);
    private readonly Dictionary<CacheKey, DisplayList> _cache = new(32);

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (color.A <= 0.002f || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }
        uint colorKey = ReferralCardToken.PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new CacheKey(doc, colorKey, sizeTenths);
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

    private static SvgDocument ParseStrokePaths(params string[] paths)
    {
        var sb = new System.Text.StringBuilder(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.85\" stroke-linecap=\"round\" stroke-linejoin=\"round\">");
        for (int i = 0; i < paths.Length; i++)
        {
            sb.Append("<path d=\"").Append(paths[i]).Append("\"/>");
        }
        sb.Append("</svg>");
        return SvgDocument.Parse(sb.ToString());
    }
}

/// <summary>
/// Retained rolling-odometer number engine (1:1 port of official <c>RollingDigits</c> with
/// <c>NumberRoll = 600ms standard curve</c>): tabular numerals (<c>tnum</c>), vertical clipped digit-wheel
/// roll, prefix/suffix currency affixes, and zero per-frame allocations during paint.
/// </summary>
internal sealed class ReferralRollingOdometer
{
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly CultureInfo s_en = global::AwA.Arc.ArcCulture.Get("en-US");

    private long _target;
    private double _fromValue;
    private double _displayValue;
    private double _elapsed;
    private bool _rolling;
    private bool _initialized;
    private int _rollDirection = 1;
    private string? _prefix;
    private string? _suffix;

    private TextEngine? _cachedEngine;
    private float _cachedFontSize;
    private FontWeight _cachedWeight;
    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private float _digitWidth;
    private float _lineHeight;
    private readonly Dictionary<string, TextLayout> _miscLayouts = new(16, StringComparer.Ordinal);

    public long Target => _target;
    public double DisplayedValue => _displayValue;
    public bool IsRolling => _rolling;

    public string DisplayText
    {
        get
        {
            long rounded = (long)Math.Round(_displayValue, MidpointRounding.AwayFromZero);
            string digits = rounded.ToString("#,0", s_en);
            return (_prefix ?? string.Empty) + digits + (_suffix ?? string.Empty);
        }
    }

    public bool Set(long value, string? prefix, string? suffix, bool animate, ArcMotionLevel motionLevel)
    {
        bool affixesChanged = !string.Equals(_prefix, prefix, StringComparison.Ordinal)
            || !string.Equals(_suffix, suffix, StringComparison.Ordinal);
        _prefix = prefix;
        _suffix = suffix;

        if (!_initialized)
        {
            _initialized = true;
            _target = value;
            _fromValue = value;
            _displayValue = value;
            _rolling = false;
            _elapsed = ReferralCardToken.NumberRollSeconds;
            return true;
        }

        if (_target == value && !affixesChanged)
        {
            return false;
        }

        double current = _rolling ? _displayValue : _target;
        _target = value;

        bool shouldRoll = animate
            && motionLevel == ArcMotionLevel.Full
            && Math.Abs(value - current) > 0.001;

        if (shouldRoll)
        {
            _fromValue = current;
            _displayValue = current;
            _elapsed = 0.0;
            _rollDirection = value >= current ? 1 : -1;
            _rolling = true;
        }
        else
        {
            _fromValue = value;
            _displayValue = value;
            _elapsed = ReferralCardToken.NumberRollSeconds;
            _rolling = false;
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_rolling)
        {
            return false;
        }
        if (motionLevel != ArcMotionLevel.Full)
        {
            _displayValue = _target;
            _fromValue = _target;
            _rolling = false;
            return true;
        }

        _elapsed += dt;
        double rawT = Math.Clamp(_elapsed / ReferralCardToken.NumberRollSeconds, 0.0, 1.0);
        double eased = ReferralCardToken.EaseStandard(rawT);
        _displayValue = _fromValue + (_target - _fromValue) * eased;

        if (rawT >= 1.0)
        {
            _displayValue = _target;
            _rolling = false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, float x, float y, float fontSize, FontWeight weight, Color color)
    {
        EnsureCache(engine, fontSize, weight);
        string text = DisplayText;
        float cursorX = x;

        double rollProgress = _rolling
            ? Math.Clamp(_elapsed / ReferralCardToken.NumberRollSeconds, 0.0, 1.0)
            : 1.0;
        double eased = ReferralCardToken.EaseStandard(rollProgress);
        float reelOffset = _rolling ? (float)((1.0 - eased) * _lineHeight * 0.30 * _rollDirection) : 0f;

        var paint = new Paint(color);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch is >= '0' and <= '9')
            {
                int digit = ch - '0';
                var layout = _digitLayouts[digit]!;
                if (_rolling && MathF.Abs(reelOffset) > 0.25f)
                {
                    dc.Save();
                    dc.ClipRect(new Rect(cursorX - 0.5f, y, _digitWidth + 1f, _lineHeight));
                    float dx = cursorX + (_digitWidth - layout.Width) * 0.5f;
                    layout.Paint(dc, new Point(dx, y + reelOffset), paint);
                    dc.Restore();
                }
                else
                {
                    float dx = cursorX + (_digitWidth - layout.Width) * 0.5f;
                    layout.Paint(dc, new Point(dx, y), paint);
                }
                cursorX += _digitWidth;
            }
            else
            {
                var layout = GetMiscLayout(engine, ch.ToString());
                layout.Paint(dc, new Point(cursorX, y), paint);
                cursorX += layout.Width;
            }
        }
    }

    private void EnsureCache(TextEngine engine, float fontSize, FontWeight weight)
    {
        if (ReferenceEquals(_cachedEngine, engine)
            && MathF.Abs(_cachedFontSize - fontSize) < 0.01f
            && _cachedWeight == weight)
        {
            return;
        }
        _cachedEngine = engine;
        _cachedFontSize = fontSize;
        _cachedWeight = weight;
        _miscLayouts.Clear();

        var style = new TextStyle
        {
            FontFamilies = ReferralCardToken.DisplayFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };

        float maxW = 0f;
        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(d.ToString(CultureInfo.InvariantCulture), para, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
            if (layout.Height > maxH) maxH = layout.Height;
        }
        _digitWidth = MathF.Max(maxW, fontSize * 0.54f);
        _lineHeight = MathF.Max(maxH, fontSize * 1.15f);
    }

    private TextLayout GetMiscLayout(TextEngine engine, string glyph)
    {
        if (_miscLayouts.TryGetValue(glyph, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = ReferralCardToken.DisplayFonts,
            FontSize = _cachedFontSize,
            FontWeight = _cachedWeight,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var layout = engine.CreateLayout(glyph, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        if (_miscLayouts.Count > 32) _miscLayouts.Clear();
        _miscLayouts[glyph] = layout;
        return layout;
    }
}

/// <summary>
/// Retained 3-column funnel engine (Invited / Signed up / Earned) driven by 3 <see cref="ReferralRollingOdometer"/> wheels.
/// </summary>
internal sealed class ReferralFunnelEngine
{
    internal bool Compact { get; set; }
    private readonly ReferralRollingOdometer _invited = new();
    private readonly ReferralRollingOdometer _signedUp = new();
    private readonly ReferralRollingOdometer _earned = new();

    private string _invitedLabel = ReferralCardLabels.Default.Invited;
    private string _signedUpLabel = ReferralCardLabels.Default.SignedUp;
    private string _earnedLabel = ReferralCardLabels.Default.Earned;

    public ReferralRollingOdometer InvitedWheel => _invited;
    public ReferralRollingOdometer SignedUpWheel => _signedUp;
    public ReferralRollingOdometer EarnedWheel => _earned;
    public int PaintCount { get; private set; }

    public bool IsAnimating => _invited.IsRolling || _signedUp.IsRolling || _earned.IsRolling;

    public bool SetValues(
        int invited,
        int signedUp,
        long earnedTotal,
        string? currency,
        ReferralCardLabels labels,
        bool animate,
        ArcMotionLevel motionLevel)
    {
        _invitedLabel = labels.Invited;
        _signedUpLabel = labels.SignedUp;
        _earnedLabel = labels.Earned;
        var (prefix, suffix) = ReferralCardFormat.MoneyAffixes(currency);

        bool c0 = _invited.Set(invited, null, null, animate, motionLevel);
        bool c1 = _signedUp.Set(signedUp, null, null, animate, motionLevel);
        bool c2 = _earned.Set(earnedTotal, prefix, suffix, animate, motionLevel);
        return c0 || c1 || c2;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool d0 = _invited.Step(dt, motionLevel);
        bool d1 = _signedUp.Step(dt, motionLevel);
        bool d2 = _earned.Step(dt, motionLevel);
        return d0 || d1 || d2;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float gap = Compact ? 16f : 8f;
        float colW = (bounds.Width - gap * 2f) / 3f;
        var labelStyle = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ReferralCardToken.UiFonts,
                FontSize = ReferralCardToken.LabelFontSize,
                FontWeight = FontWeight.Medium,
                Color = tokens.TextMuted,
            },
            MaxLines = 1,
        };
        var labelPaint = new Paint(tokens.TextMuted);

        PaintColumn(dc, engine, 0f, colW, _invitedLabel, _invited, tokens.Foreground, labelStyle, labelPaint);
        PaintColumn(dc, engine, colW + gap, colW, _signedUpLabel, _signedUp, tokens.Foreground, labelStyle, labelPaint);
        PaintColumn(dc, engine, (colW + gap) * 2f, colW, _earnedLabel, _earned, Compact ? tokens.Foreground : tokens.Success, labelStyle, labelPaint);
    }

    private void PaintColumn(
        DrawingContext dc,
        TextEngine engine,
        float x,
        float width,
        string label,
        ReferralRollingOdometer wheel,
        Color valueColor,
        ParagraphStyle labelStyle,
        Paint labelPaint)
    {
        var labelLayout = engine.CreateLayout(label, labelStyle, width);
        labelLayout.Paint(dc, new Point(x, 0f), labelPaint);
        wheel.Paint(dc, engine, x, Compact ? 20f : 18f, Compact ? 15f : ReferralCardToken.NumberFontSize,
            Compact ? FontWeight.Normal : FontWeight.SemiBold, valueColor);
    }
}

/// <summary>
/// Retained Copy → Check spring morph button engine (0 DOM rebuilds):
/// blends Accent → Success fill, morphs Copy glyph → stroke-drawn Checkmark, crossfades "Copy" → "Copied",
/// and auto-resets after 1.8s via dt accumulation inside the single <see cref="UIClock"/> loop.
/// </summary>
internal sealed class ReferralCopyMorphEngine
{
    internal bool Compact { get; set; }
    private bool _copied;
    private double _morph;       // 0 = Copy, 1 = Check
    private double _holdRemaining;
    private double _pressScale = 1.0;
    private double _pressVel;
    private double _pressTarget = 1.0;
    private bool _hovered;
    private string _copyLabel = ReferralCardLabels.Default.Copy;
    private string _copiedLabel = ReferralCardLabels.Default.Copied;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied && _holdRemaining > 0.0) return true;
        double targetMorph = _copied ? 1.0 : 0.0;
        if (Math.Abs(_morph - targetMorph) > 0.002) return true;
        if (level == ArcMotionLevel.Full && (Math.Abs(_pressScale - _pressTarget) > 0.001 || Math.Abs(_pressVel) > 0.005))
            return true;
        return false;
    }

    public void SetLabels(string copy, string copied)
    {
        _copyLabel = copy;
        _copiedLabel = copied;
    }

    public void TriggerCopied(ArcMotionLevel level)
    {
        _copied = true;
        _holdRemaining = ReferralCardToken.CopyConfirmHoldSeconds;
        if (level == ArcMotionLevel.Off)
        {
            _morph = 1.0;
            _pressScale = 1.0;
            _pressVel = 0.0;
        }
        else if (level == ArcMotionLevel.Full)
        {
            _pressScale = 0.93;
            _pressTarget = 1.0;
            _pressVel = 1.4;
        }
    }

    public void SetHovered(bool hovered) => _hovered = hovered;

    public void Press(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Full)
        {
            _pressScale = ReferralCardToken.PressedScale;
            _pressTarget = ReferralCardToken.PressedScale;
            _pressVel = 0.0;
        }
    }

    public void Release(ArcMotionLevel level)
    {
        _pressTarget = 1.0;
        if (level != ArcMotionLevel.Full)
        {
            _pressScale = 1.0;
            _pressVel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;

        if (_copied && _holdRemaining > 0.0)
        {
            _holdRemaining -= dt;
            if (_holdRemaining <= 0.0)
            {
                _holdRemaining = 0.0;
                _copied = false;
                dirty = true;
            }
        }

        double targetMorph = _copied ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Off)
        {
            if (Math.Abs(_morph - targetMorph) > 0.0001)
            {
                _morph = targetMorph;
                dirty = true;
            }
        }
        else if (Math.Abs(_morph - targetMorph) > 0.002)
        {
            double step = dt / ReferralCardToken.CopyMorphSeconds;
            _morph = targetMorph > _morph
                ? Math.Min(1.0, _morph + step)
                : Math.Max(0.0, _morph - step);
            dirty = true;
        }
        else if (_morph != targetMorph)
        {
            _morph = targetMorph;
            dirty = true;
        }

        if (level == ArcMotionLevel.Full)
        {
            if (Math.Abs(_pressScale - _pressTarget) > 0.001 || Math.Abs(_pressVel) > 0.005)
            {
                ReferralCardToken.StepSnappySpring(ref _pressScale, ref _pressVel, _pressTarget, dt);
                dirty = true;
            }
        }
        else if (_pressScale != 1.0)
        {
            _pressScale = 1.0;
            _pressVel = 0.0;
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens, ReferralGlyphCache glyphs)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float m = (float)ReferralCardToken.EaseStandard(_morph);
        Color baseBg = _hovered ? tokens.AccentStrong : tokens.Accent;
        Color bg = ReferralCardToken.LerpColor(baseBg, tokens.SuccessSubtle, m);
        Color fg = ReferralCardToken.LerpColor(Compact ? tokens.TextSecondary : tokens.AccentForeground, tokens.Success, m);
        if (Compact) bg = _hovered ? tokens.Border : Color.Transparent;

        dc.Save();
        if (Math.Abs(_pressScale - 1.0) > 0.001)
        {
            float cx = bounds.Width * 0.5f;
            float cy = bounds.Height * 0.5f;
            dc.Transform(Matrix3x2.CreateScale((float)_pressScale, (float)_pressScale, new Vector2(cx, cy)));
        }

        dc.FillRoundRect(new RoundRect(bounds, Compact ? 12f : 8f), bg);

        string activeText = m >= 0.5f ? _copiedLabel : _copyLabel;
        var textStyle = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ReferralCardToken.UiFonts,
                FontSize = Compact ? 13f : 12f,
                FontWeight = FontWeight.Medium,
                Color = fg,
            },
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(activeText, textStyle, bounds.Width - 28f);

        float iconSize = 14f;
        float gap = 5f;
        float totalW = iconSize + gap + layout.Width;
        float startX = (bounds.Width - totalW) * 0.5f;
        float iconY = (bounds.Height - iconSize) * 0.5f;
        float textY = (bounds.Height - layout.Height) * 0.5f;

        // Copy glyph fades & scales down as morph -> 1
        if (m < 0.98f)
        {
            float copyAlpha = Math.Clamp(1f - m * 1.4f, 0f, 1f);
            if (copyAlpha > 0.01f)
            {
                float s = 1f - m * 0.25f;
                dc.Save();
                float icx = startX + iconSize * 0.5f;
                float icy = iconY + iconSize * 0.5f;
                dc.Transform(Matrix3x2.CreateScale(s, s, new Vector2(icx, icy)));
                glyphs.Draw(dc, ArcIcons.Copy, new Rect(startX, iconY, iconSize, iconSize), ArcSpecialAiParts.WithAlpha(fg, copyAlpha));
                dc.Restore();
            }
        }

        // Checkmark stroke draw-in as morph -> 1
        if (m > 0.05f)
        {
            float checkT = Math.Clamp((m - 0.12f) / 0.88f, 0f, 1f);
            DrawAnimatedCheck(dc, startX, iconY, iconSize, checkT, fg);
        }

        // Label crossfade
        float textAlpha = m < 0.5f ? Math.Clamp(1f - m * 1.6f, 0.25f, 1f) : Math.Clamp((m - 0.35f) / 0.65f, 0.25f, 1f);
        layout.Paint(dc, new Point(startX + iconSize + gap, textY), new Paint(ArcSpecialAiParts.WithAlpha(fg, textAlpha)));
        dc.Restore();
    }

    internal static void DrawAnimatedCheck(DrawingContext dc, float x, float y, float size, float progress, Color color)
    {
        if (progress <= 0.001f) return;
        // 2-segment check path in normalized [0..1] box: (0.18, 0.52) -> (0.42, 0.76) -> (0.84, 0.28)
        float x0 = x + size * 0.18f, y0 = y + size * 0.52f;
        float x1 = x + size * 0.42f, y1 = y + size * 0.76f;
        float x2 = x + size * 0.84f, y2 = y + size * 0.28f;

        var stroke = new Stroke(1.9f);
        const float split = 0.38f;
        if (progress <= split)
        {
            float t = progress / split;
            dc.DrawLine(new Point(x0, y0), new Point(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t), color, stroke);
        }
        else
        {
            dc.DrawLine(new Point(x0, y0), new Point(x1, y1), color, stroke);
            float t = (progress - split) / (1f - split);
            dc.DrawLine(new Point(x1, y1), new Point(x1 + (x2 - x1) * t, y1 + (y2 - y1) * t), color, stroke);
        }
    }

    public void Reset()
    {
        _copied = false;
        _morph = 0.0;
        _holdRemaining = 0.0;
        _pressScale = 1.0;
        _pressVel = 0.0;
        _pressTarget = 1.0;
        _hovered = false;
    }
}

/// <summary>
/// Retained square share button engine (Post, Network, Email) with channel glyph → Success check confirm morph.
/// </summary>
internal sealed class ReferralShareButtonEngine
{
    internal bool Compact { get; set; }
    private readonly ReferralShareChannel _channel;
    private bool _confirmed;
    private double _morph;
    private double _holdRemaining;
    private bool _hovered;
    private double _pressScale = 1.0;
    private double _pressVel;
    private double _pressTarget = 1.0;

    public ReferralShareButtonEngine(ReferralShareChannel channel) => _channel = channel;

    public bool IsConfirmed => _confirmed;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_confirmed && _holdRemaining > 0.0) return true;
        double target = _confirmed ? 1.0 : 0.0;
        if (Math.Abs(_morph - target) > 0.002) return true;
        if (level == ArcMotionLevel.Full && (Math.Abs(_pressScale - _pressTarget) > 0.001 || Math.Abs(_pressVel) > 0.005))
            return true;
        return false;
    }

    public void TriggerConfirmed(ArcMotionLevel level)
    {
        _confirmed = true;
        _holdRemaining = ReferralCardToken.ShareConfirmHoldSeconds;
        if (level == ArcMotionLevel.Off)
        {
            _morph = 1.0;
        }
    }

    public void SetHovered(bool hovered) => _hovered = hovered;

    public void Press(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Full)
        {
            _pressScale = ReferralCardToken.PressedScale;
            _pressTarget = ReferralCardToken.PressedScale;
            _pressVel = 0.0;
        }
    }

    public void Release(ArcMotionLevel level)
    {
        _pressTarget = 1.0;
        if (level != ArcMotionLevel.Full)
        {
            _pressScale = 1.0;
            _pressVel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (_confirmed && _holdRemaining > 0.0)
        {
            _holdRemaining -= dt;
            if (_holdRemaining <= 0.0)
            {
                _holdRemaining = 0.0;
                _confirmed = false;
                dirty = true;
            }
        }

        double target = _confirmed ? 1.0 : 0.0;
        if (level == ArcMotionLevel.Off)
        {
            if (Math.Abs(_morph - target) > 0.0001)
            {
                _morph = target;
                dirty = true;
            }
        }
        else if (Math.Abs(_morph - target) > 0.002)
        {
            double step = dt / ReferralCardToken.ShareSwapSeconds;
            _morph = target > _morph ? Math.Min(1.0, _morph + step) : Math.Max(0.0, _morph - step);
            dirty = true;
        }
        else if (_morph != target)
        {
            _morph = target;
            dirty = true;
        }

        if (level == ArcMotionLevel.Full && (Math.Abs(_pressScale - _pressTarget) > 0.001 || Math.Abs(_pressVel) > 0.005))
        {
            ReferralCardToken.StepSnappySpring(ref _pressScale, ref _pressVel, _pressTarget, dt);
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, ReferralGlyphCache glyphs)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float m = (float)ReferralCardToken.EaseStandard(_morph);
        Color bg = _hovered ? tokens.SurfaceMuted : tokens.SurfaceRaised;
        Color border = ReferralCardToken.LerpColor(tokens.Border, ArcSpecialAiParts.WithAlpha(tokens.Success, 0.45f), m);

        dc.Save();
        if (Math.Abs(_pressScale - 1.0) > 0.001)
        {
            float cx = bounds.Width * 0.5f;
            float cy = bounds.Height * 0.5f;
            dc.Transform(Matrix3x2.CreateScale((float)_pressScale, (float)_pressScale, new Vector2(cx, cy)));
        }

        dc.FillRoundRect(new RoundRect(bounds, Compact ? 14f : 10f), bg);
        dc.StrokeRoundRect(new RoundRect(new Rect(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1f, bounds.Height - 1f), Compact ? 13.5f : 9.5f), border, new Stroke(1f));

        float size = ReferralCardToken.ShareGlyphSize;
        float gx = (bounds.Width - size) * 0.5f;
        float gy = (bounds.Height - size) * 0.5f;

        if (m < 0.98f)
        {
            Color glyphColor = ArcSpecialAiParts.WithAlpha(_hovered ? tokens.Foreground : tokens.TextSecondary, 1f - m);
            var icon = !Compact ? ReferralGlyphCache.ForShare(_channel) : _channel switch
            {
                ReferralShareChannel.Post => ReferralGlyphCache.XPost,
                ReferralShareChannel.Network => ReferralGlyphCache.LinkedIn,
                _ => ReferralGlyphCache.Mail,
            };
            glyphs.Draw(dc, icon, new Rect(gx, gy, size, size), Compact
                ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, 1f - m) : glyphColor);
        }
        if (m > 0.05f)
        {
            ReferralCopyMorphEngine.DrawAnimatedCheck(dc, gx, gy, size, Math.Clamp(m, 0f, 1f), tokens.Success);
        }

        dc.Restore();
    }

    public void Reset()
    {
        _confirmed = false;
        _morph = 0.0;
        _holdRemaining = 0.0;
        _hovered = false;
        _pressScale = 1.0;
        _pressVel = 0.0;
        _pressTarget = 1.0;
    }
}

/// <summary>
/// Retained Send button engine: shows "Send" label, rotates a smooth spinner arc while sending,
/// and briefly draws a Success checkmark upon completion — 0 DOM rebuilds.
/// </summary>
internal sealed class ReferralSendButtonEngine
{
    internal bool Compact { get; set; }
    private bool _sending;
    private double _spinAngle;
    private double _checkProgress;
    private double _checkHoldRemaining;
    private bool _hovered;
    private string _label = ReferralCardLabels.Default.Send;

    public bool IsSending => _sending;
    public int PaintCount { get; private set; }

    public bool IsAnimating => _sending || _checkHoldRemaining > 0.0 || _checkProgress > 0.002;

    public void SetLabel(string label) => _label = label;
    public void SetHovered(bool hovered) => _hovered = hovered;

    public void SetSending(bool sending)
    {
        _sending = sending;
        if (sending)
        {
            _checkHoldRemaining = 0.0;
            _checkProgress = 0.0;
        }
    }

    public void TriggerSentCheck(ArcMotionLevel level)
    {
        _sending = false;
        _checkHoldRemaining = ReferralCardToken.SendCheckHoldSeconds;
        _checkProgress = level == ArcMotionLevel.Off ? 1.0 : 0.01;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (_sending)
        {
            if (level != ArcMotionLevel.Off)
            {
                _spinAngle = (_spinAngle + dt * 5.6) % (Math.PI * 2.0);
                dirty = true;
            }
            return dirty;
        }

        if (_checkHoldRemaining > 0.0)
        {
            _checkHoldRemaining -= dt;
            if (level == ArcMotionLevel.Off)
            {
                _checkProgress = 1.0;
            }
            else if (_checkProgress < 1.0)
            {
                _checkProgress = Math.Min(1.0, _checkProgress + dt / 0.24);
                dirty = true;
            }
            if (_checkHoldRemaining <= 0.0)
            {
                _checkHoldRemaining = 0.0;
                dirty = true;
            }
        }
        else if (_checkProgress > 0.0)
        {
            if (level == ArcMotionLevel.Off)
            {
                _checkProgress = 0.0;
            }
            else
            {
                _checkProgress = Math.Max(0.0, _checkProgress - dt / 0.18);
            }
            dirty = true;
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float checkT = (float)ReferralCardToken.EaseStandard(_checkProgress);
        Color baseBg = _hovered && !_sending ? tokens.AccentStrong : tokens.Accent;
        Color bg = ReferralCardToken.LerpColor(baseBg, tokens.Success, checkT);
        Color fg = tokens.AccentForeground;

        dc.FillRoundRect(new RoundRect(bounds, Compact ? 14f : 10f), bg);

        if (_sending)
        {
            float cx = bounds.Width * 0.5f;
            float cy = bounds.Height * 0.5f;
            float r = 7.5f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(fg, 0.25f), new Stroke(2f));

            // 110-degree rotating arc (zero-alloc polyline segments)
            const int steps = 12;
            double sweep = Math.PI * 0.65;
            var stroke = new Stroke(2f);
            Point prev = new(cx + (float)Math.Cos(_spinAngle) * r, cy + (float)Math.Sin(_spinAngle) * r);
            for (int i = 1; i <= steps; i++)
            {
                double a = _spinAngle + sweep * (i / (double)steps);
                Point next = new(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r);
                dc.DrawLine(prev, next, fg, stroke);
                prev = next;
            }
            return;
        }

        if (checkT > 0.05f)
        {
            float size = 16f;
            ReferralCopyMorphEngine.DrawAnimatedCheck(
                dc,
                (bounds.Width - size) * 0.5f,
                (bounds.Height - size) * 0.5f,
                size,
                checkT,
                fg);
            return;
        }

        var style = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ReferralCardToken.UiFonts,
                FontSize = 13f,
                FontWeight = FontWeight.Medium,
                Color = fg,
            },
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(_label, style, bounds.Width - 16f);
        layout.Paint(dc, new Point((bounds.Width - layout.Width) * 0.5f, (bounds.Height - layout.Height) * 0.5f), new Paint(fg));
    }

    public void Reset()
    {
        _sending = false;
        _spinAngle = 0.0;
        _checkProgress = 0.0;
        _checkHoldRemaining = 0.0;
        _hovered = false;
    }
}

/// <summary>
/// Retained email chip strip engine rendered on a <see cref="DrawingSurface"/> so adding/removing chips
/// triggers 0 DOM rebuilds while supporting full valid/invalid styling and pointer hit-testing on remove buttons.
/// </summary>
internal sealed class ReferralChipStripEngine
{
    private readonly List<Rect> _removeHitRects = new(12);
    private float _lastMeasuredHeight;

    public int PaintCount { get; private set; }
    public float LastMeasuredHeight => _lastMeasuredHeight;

    public int HitTestRemove(float x, float y)
    {
        for (int i = 0; i < _removeHitRects.Count; i++)
        {
            if (_removeHitRects[i].Contains(new Point(x, y)))
            {
                return i;
            }
        }
        return -1;
    }

    public Size Measure(TextEngine engine, float availableWidth, IReadOnlyList<ReferralChipItem> chips)
    {
        if (chips.Count == 0)
        {
            _lastMeasuredHeight = 0f;
            return new Size(0f, 0f);
        }
        float maxW = availableWidth > 20f && float.IsFinite(availableWidth) ? availableWidth : 480f;
        float x = 0f;
        float y = 0f;
        float gap = ReferralCardToken.ChipGap;
        float chipH = ReferralCardToken.ChipHeight;

        var style = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ReferralCardToken.UiFonts,
                FontSize = ReferralCardToken.ChipFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
            },
            MaxLines = 1,
        };

        for (int i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            var layout = engine.CreateLayout(chip.Email, style, 220f);
            float padLeft = chip.IsValid ? 10f : 8f;
            float alertW = chip.IsValid ? 0f : 17f;
            float chipW = MathF.Min(maxW, padLeft + alertW + layout.Width + 24f);

            if (x > 0f && x + chipW > maxW)
            {
                x = 0f;
                y += chipH + gap;
            }
            x += chipW + gap;
        }

        _lastMeasuredHeight = y + chipH;
        return new Size(maxW, _lastMeasuredHeight);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        IReadOnlyList<ReferralChipItem> chips,
        ArcDesignTokens tokens,
        ReferralGlyphCache glyphs)
    {
        PaintCount++;
        _removeHitRects.Clear();
        if (chips.Count == 0 || bounds.Width <= 1f || bounds.Height <= 1f) return;

        float x = 0f;
        float y = 0f;
        float gap = ReferralCardToken.ChipGap;
        float chipH = ReferralCardToken.ChipHeight;

        for (int i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            Color bg = chip.IsValid ? tokens.SurfaceMuted : tokens.DangerSubtle;
            Color border = chip.IsValid ? tokens.BorderSubtle : tokens.Danger;
            Color fg = chip.IsValid ? tokens.Foreground : tokens.Danger;

            var style = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = ReferralCardToken.UiFonts,
                    FontSize = ReferralCardToken.ChipFontSize,
                    FontWeight = FontWeight.Normal,
                    Color = fg,
                },
                MaxLines = 1,
            };
            var layout = engine.CreateLayout(chip.Email, style, 220f);
            float padLeft = chip.IsValid ? 10f : 8f;
            float alertW = chip.IsValid ? 0f : 17f;
            float chipW = MathF.Min(bounds.Width, padLeft + alertW + layout.Width + 24f);

            if (x > 0f && x + chipW > bounds.Width)
            {
                x = 0f;
                y += chipH + gap;
            }

            var rect = new Rect(x, y, chipW, chipH);
            dc.FillRoundRect(new RoundRect(rect, chipH * 0.5f), bg);
            dc.StrokeRoundRect(new RoundRect(new Rect(rect.X + 0.5f, rect.Y + 0.5f, rect.Width - 1f, rect.Height - 1f), chipH * 0.5f - 0.5f), border, new Stroke(1f));

            float contentX = x + padLeft;
            if (!chip.IsValid)
            {
                glyphs.Draw(dc, ArcIcons.CircleAlert, new Rect(contentX, y + (chipH - 13f) * 0.5f, 13f, 13f), tokens.Danger);
                contentX += 17f;
            }

            layout.Paint(dc, new Point(contentX, y + (chipH - layout.Height) * 0.5f), new Paint(fg));

            float removeSize = 18f;
            var removeRect = new Rect(x + chipW - removeSize - 4f, y + (chipH - removeSize) * 0.5f, removeSize, removeSize);
            _removeHitRects.Add(removeRect);
            glyphs.Draw(
                dc,
                ArcIcons.X,
                new Rect(removeRect.X + 3f, removeRect.Y + 3f, 12f, 12f),
                chip.IsValid ? tokens.TextMuted : tokens.Danger);

            x += chipW + gap;
        }
    }
}

/// <summary>
/// Retained hint line engine beneath the email field: 100ms-out / 160ms-in rising-2px crossfade
/// with Danger alert or Success check glyph (never color alone).
/// </summary>
internal sealed class ReferralHintEngine
{
    private ReferralCardHintKind _kind = ReferralCardHintKind.Idle;
    private string _text = ReferralCardLabels.Default.HintIdle;
    private ReferralCardHintKind _prevKind = ReferralCardHintKind.Idle;
    private string _prevText = string.Empty;
    private double _swapElapsed = ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds;
    private bool _swapping;

    public ReferralCardHintKind Kind => _kind;
    public string Text => _text;
    public bool IsAnimating => _swapping;
    public int PaintCount { get; private set; }

    public bool Set(ReferralCardHintKind kind, string text, bool animate, ArcMotionLevel level)
    {
        if (_kind == kind && string.Equals(_text, text, StringComparison.Ordinal))
        {
            return false;
        }
        _prevKind = _kind;
        _prevText = _text;
        _kind = kind;
        _text = text;

        if (animate && level != ArcMotionLevel.Off && !string.IsNullOrEmpty(_prevText))
        {
            _swapElapsed = 0.0;
            _swapping = true;
        }
        else
        {
            _swapElapsed = ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds;
            _swapping = false;
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_swapping) return false;
        if (level == ArcMotionLevel.Off)
        {
            _swapping = false;
            return true;
        }
        _swapElapsed += dt;
        if (_swapElapsed >= ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds)
        {
            _swapping = false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens, ReferralGlyphCache glyphs, ArcMotionLevel level)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (_swapping && _swapElapsed < ReferralCardToken.SwapOutSeconds)
        {
            float outT = (float)Math.Clamp(_swapElapsed / ReferralCardToken.SwapOutSeconds, 0.0, 1.0);
            PaintLine(dc, engine, bounds, _prevKind, _prevText, 1f - outT, 0f, tokens, glyphs);
            return;
        }

        float alpha = 1f;
        float offsetY = 0f;
        if (_swapping)
        {
            double inT = Math.Clamp((_swapElapsed - ReferralCardToken.SwapOutSeconds) / ReferralCardToken.SwapInSeconds, 0.0, 1.0);
            double eased = ReferralCardToken.EaseStandard(inT);
            alpha = (float)eased;
            offsetY = level == ArcMotionLevel.Full ? (float)((1.0 - eased) * 2.0) : 0f;
        }

        PaintLine(dc, engine, bounds, _kind, _text, alpha, offsetY, tokens, glyphs);
    }

    private static void PaintLine(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ReferralCardHintKind kind,
        string text,
        float alpha,
        float offsetY,
        ArcDesignTokens tokens,
        ReferralGlyphCache glyphs)
    {
        if (alpha <= 0.01f || string.IsNullOrEmpty(text)) return;
        float x = 0f;
        bool isError = kind == ReferralCardHintKind.Error;
        bool isSent = kind == ReferralCardHintKind.Sent;

        if (isError || isSent)
        {
            float gs = ReferralCardToken.HintGlyphSize;
            Color glyphColor = ArcSpecialAiParts.WithAlpha(isError ? tokens.Danger : tokens.Success, alpha);
            glyphs.Draw(
                dc,
                isError ? ArcIcons.CircleAlert : ReferralGlyphCache.CircleCheck,
                new Rect(x, offsetY + (bounds.Height - gs) * 0.5f, gs, gs),
                glyphColor);
            x += gs + 6f;
        }

        Color textColor = isError ? tokens.Danger : isSent ? tokens.TextSecondary : tokens.TextMuted;
        textColor = ArcSpecialAiParts.WithAlpha(textColor, alpha);
        var style = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ReferralCardToken.UiFonts,
                FontSize = ReferralCardToken.LabelFontSize,
                FontWeight = FontWeight.Normal,
                Color = textColor,
            },
            MaxLines = 1,
        };
        var layout = engine.CreateLayout(text, style, MathF.Max(1f, bounds.Width - x));
        layout.Paint(dc, new Point(x, offsetY + (bounds.Height - layout.Height) * 0.5f), new Paint(textColor));
    }
}

/// <summary>
/// Retained milestone bar + crossfading status line engine (1:1 port of official <c>ReferralCardMilestoneBar</c>):
/// 1..12 pill segments, 240ms fill across segment boundaries, 240ms Accent → Success unlock color blend,
/// and 100ms-out / 160ms-in status line crossfade.
/// </summary>
internal sealed class ReferralMilestoneEngine
{
    internal bool Compact { get; set; }
    private int _segments = 5;
    private double _fillTarget;
    private double _fillShown;
    private double _fillFrom;
    private double _fillElapsed = ReferralCardToken.MilestoneFillSeconds;
    private bool _fillAnimating;

    private bool _unlocked;
    private double _unlockShown;
    private double _unlockFrom;
    private double _unlockElapsed = ReferralCardToken.MilestoneFillSeconds;
    private bool _unlockAnimating;

    private bool _initialized;

    private string _lineText = string.Empty;
    private string? _lineDetail;
    private bool _lineUnlocked;
    private string _prevLineText = string.Empty;
    private string? _prevLineDetail;
    private bool _prevLineUnlocked;
    private double _lineSwapElapsed = ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds;
    private bool _lineSwapping;

    public int Segments => _segments;
    public double FillTarget => _fillTarget;
    public double FillShown => _fillShown;
    public double UnlockBlend => _unlockShown;
    public bool IsUnlocked => _unlocked;
    public string LineText => _lineText;
    public int PaintCount { get; private set; }

    public bool IsAnimating => _fillAnimating || _unlockAnimating || _lineSwapping;

    public bool Set(int segments, double filled, bool unlocked, string lineText, string? detail, bool animate, ArcMotionLevel level)
    {
        int nextSegments = Math.Max(1, segments);
        double nextFill = Math.Clamp(filled, 0.0, nextSegments);
        bool segmentsChanged = nextSegments != _segments;
        bool fillChanged = Math.Abs(nextFill - _fillTarget) > 0.0001;
        bool unlockChanged = unlocked != _unlocked;
        bool lineChanged = !string.Equals(_lineText, lineText, StringComparison.Ordinal)
            || !string.Equals(_lineDetail, detail, StringComparison.Ordinal)
            || _lineUnlocked != unlocked;

        if (_initialized && !segmentsChanged && !fillChanged && !unlockChanged && !lineChanged)
        {
            return false;
        }

        bool runAnim = animate && _initialized && !segmentsChanged && level != ArcMotionLevel.Off;
        _initialized = true;
        _segments = nextSegments;
        _fillTarget = nextFill;
        _unlocked = unlocked;

        if (runAnim && fillChanged)
        {
            _fillFrom = _fillShown;
            _fillElapsed = 0.0;
            _fillAnimating = true;
        }
        else if (!runAnim)
        {
            _fillShown = _fillTarget;
            _fillFrom = _fillTarget;
            _fillAnimating = false;
        }

        double unlockTarget = unlocked ? 1.0 : 0.0;
        if (runAnim && unlockChanged)
        {
            _unlockFrom = _unlockShown;
            _unlockElapsed = 0.0;
            _unlockAnimating = true;
        }
        else if (!runAnim)
        {
            _unlockShown = unlockTarget;
            _unlockFrom = unlockTarget;
            _unlockAnimating = false;
        }

        if (lineChanged)
        {
            _prevLineText = _lineText;
            _prevLineDetail = _lineDetail;
            _prevLineUnlocked = _lineUnlocked;
            _lineText = lineText;
            _lineDetail = detail;
            _lineUnlocked = unlocked;

            if (runAnim && !string.IsNullOrEmpty(_prevLineText))
            {
                _lineSwapElapsed = 0.0;
                _lineSwapping = true;
            }
            else
            {
                _lineSwapping = false;
            }
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;

        if (_fillAnimating)
        {
            if (level == ArcMotionLevel.Off)
            {
                _fillShown = _fillTarget;
                _fillAnimating = false;
            }
            else
            {
                _fillElapsed += dt;
                double t = Math.Clamp(_fillElapsed / ReferralCardToken.MilestoneFillSeconds, 0.0, 1.0);
                _fillShown = _fillFrom + (_fillTarget - _fillFrom) * ReferralCardToken.EaseStandard(t);
                if (t >= 1.0)
                {
                    _fillShown = _fillTarget;
                    _fillAnimating = false;
                }
            }
            dirty = true;
        }

        if (_unlockAnimating)
        {
            double target = _unlocked ? 1.0 : 0.0;
            if (level == ArcMotionLevel.Off)
            {
                _unlockShown = target;
                _unlockAnimating = false;
            }
            else
            {
                _unlockElapsed += dt;
                double t = Math.Clamp(_unlockElapsed / ReferralCardToken.MilestoneFillSeconds, 0.0, 1.0);
                _unlockShown = _unlockFrom + (target - _unlockFrom) * ReferralCardToken.EaseStandard(t);
                if (t >= 1.0)
                {
                    _unlockShown = target;
                    _unlockAnimating = false;
                }
            }
            dirty = true;
        }

        if (_lineSwapping)
        {
            if (level == ArcMotionLevel.Off)
            {
                _lineSwapping = false;
            }
            else
            {
                _lineSwapElapsed += dt;
                if (_lineSwapElapsed >= ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds)
                {
                    _lineSwapping = false;
                }
            }
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens, ReferralGlyphCache glyphs, ArcMotionLevel level)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        // 1. Segmented milestone bar
        int count = _segments;
        float gap = ReferralCardToken.SegmentGap;
        float segH = Compact ? 6f : ReferralCardToken.SegmentHeight;
        float barY = Compact ? bounds.Height - segH : 0f;
        float segW = (bounds.Width - gap * (count - 1)) / count;
        float radius = MathF.Min(ReferralCardToken.SegmentRadius, segH * 0.5f);

        Color track = tokens.SurfaceMuted;
        Color fill = ReferralCardToken.LerpColor(tokens.Accent, tokens.Success, (float)_unlockShown);

        if (segW > 0.5f)
        {
            for (int i = 0; i < count; i++)
            {
                float sx = i * (segW + gap);
                var segRect = new Rect(sx, barY, segW, segH);
                var segRound = new RoundRect(segRect, radius);
                dc.FillRoundRect(segRound, track);

                double share = Math.Clamp(_fillShown - i, 0.0, 1.0);
                if (share > 0.001)
                {
                    dc.Save();
                    dc.ClipRect(new Rect(sx, barY, segW * (float)share, segH));
                    dc.FillRoundRect(segRound, fill);
                    dc.Restore();
                }
            }
        }

        // 2. Milestone status line (10px below segments)
        float lineY = Compact ? 0 : segH + 10f;
        var lineRect = new Rect(0f, lineY, bounds.Width, MathF.Max(ReferralCardToken.MilestoneLineHeight, bounds.Height - lineY));

        if (_lineSwapping && _lineSwapElapsed < ReferralCardToken.SwapOutSeconds)
        {
            float outT = (float)Math.Clamp(_lineSwapElapsed / ReferralCardToken.SwapOutSeconds, 0.0, 1.0);
            PaintStatusLine(dc, engine, lineRect, _prevLineUnlocked, _prevLineText, _prevLineDetail, 1f - outT, 0f, tokens, glyphs);
            return;
        }

        float alpha = 1f;
        float offsetY = 0f;
        if (_lineSwapping)
        {
            double inT = Math.Clamp((_lineSwapElapsed - ReferralCardToken.SwapOutSeconds) / ReferralCardToken.SwapInSeconds, 0.0, 1.0);
            double eased = ReferralCardToken.EaseStandard(inT);
            alpha = (float)eased;
            offsetY = level == ArcMotionLevel.Full ? (float)((1.0 - eased) * 2.0) : 0f;
        }

        PaintStatusLine(dc, engine, lineRect, _lineUnlocked, _lineText, _lineDetail, alpha, offsetY, tokens, glyphs);
    }

    private void PaintStatusLine(
        DrawingContext dc,
        TextEngine engine,
        Rect rect,
        bool unlocked,
        string text,
        string? detail,
        float alpha,
        float offsetY,
        ArcDesignTokens tokens,
        ReferralGlyphCache glyphs)
    {
        if (alpha <= 0.01f || string.IsNullOrEmpty(text)) return;

        float iconSize = 15f;
        Color glyphColor = ArcSpecialAiParts.WithAlpha(unlocked ? tokens.Success : tokens.TextSecondary, alpha);
        glyphs.Draw(
            dc,
            unlocked ? (Compact ? ArcIcons.Check : ReferralGlyphCache.CircleCheck) : ReferralGlyphCache.Gift,
            new Rect(rect.X, rect.Y + offsetY + 2f, iconSize, iconSize),
            glyphColor);

        if (Compact && !string.IsNullOrEmpty(detail))
        {
            var counter = _countLayout.Get(engine, detail, 13, FontWeight.Normal, 80);
            counter.Paint(dc, new Point(rect.Right - counter.Width, rect.Y + offsetY + 1),
                new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha)));
        }
        string fullText = !Compact && unlocked && !string.IsNullOrWhiteSpace(detail)
            ? text + " · " + detail.Trim()
            : text;

        Color fg = ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha);
        float textX = rect.X + iconSize + 8f;
        var layout = _statusLayout.Get(
            engine,
            fullText,
            13f,
            unlocked ? FontWeight.Medium : FontWeight.Normal,
            MathF.Max(1f, rect.Width - textX - (Compact ? 52f : 0f)),
            maxLines: 2);
        layout.Paint(dc, new Point(textX, rect.Y + offsetY + 1f), new Paint(fg));
    }

    private ReferralCachedTextLayout _statusLayout;
    private ReferralCachedTextLayout _countLayout;
}

internal struct ReferralCachedTextLayout
{
    private TextEngine? _engine;
    private string? _text;
    private float _fontSize;
    private FontWeight _weight;
    private float _maxWidth;
    private int _maxLines;
    private TextAlign _align;
    private bool _tabular;
    private TextLayout? _layout;

    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        int maxLines = 1,
        TextAlign align = TextAlign.Start,
        bool tabular = false)
    {
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && _fontSize == fontSize
            && _weight == weight
            && _maxWidth == maxWidth
            && _maxLines == maxLines
            && _align == align
            && _tabular == tabular)
        {
            return _layout;
        }

        _engine = engine;
        _text = text;
        _fontSize = fontSize;
        _weight = weight;
        _maxWidth = maxWidth;
        _maxLines = maxLines;
        _align = align;
        _tabular = tabular;
        _layout = engine.CreateLayout(
            text,
            new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = ReferralCardToken.UiFonts,
                    FontSize = fontSize,
                    FontWeight = weight,
                    Color = Color.Black,
                    Features = tabular ? s_tabularFeatures : null,
                },
                MaxLines = maxLines,
                TextAlign = align,
            },
            maxWidth);
        return _layout;
    }
}

/// <summary>
/// Retained fixed-height friends list engine (214px = 4 rows × 52px + 3 × 2px gap):
/// renders deterministic tinted avatars with initials, name/email, tabular date, and stage glyph+word
/// with in-place crossfade when a friend progresses and height-spring reveal when a new invite joins at the top.
/// </summary>
internal sealed class ReferralListEngine
{
    internal bool Compact { get; set; }
    private bool _mobile;
    private bool _stacked;
    private float RowScale => _stacked ? 68f / ReferralCardToken.RowHeight : 1f;
    private float ViewportHeight => Compact ? (_stacked ? 204f : 156f) : ReferralCardToken.ListHeight;

    internal void SetCompactLayout(bool mobile, bool stacked)
    {
        // The reveal spring uses the same units at all sizes. Preserve the top visible
        // friend as the viewport crosses the two-line badge breakpoint.
        float oldScale = RowScale;
        _mobile = mobile;
        _stacked = stacked;
        if (oldScale != RowScale) _scrollOffset *= RowScale / oldScale;
    }

    private sealed class RowState
    {
        public string Id = string.Empty;
        public ReferralEntry Entry = default!;
        public string StageText = string.Empty;
        public string DateText = string.Empty;
        public string Initials = string.Empty;
        public string AvatarSeed = string.Empty;
        public ReferralStage PrevStage;
        public string PrevStageText = string.Empty;
        public double StageSwapElapsed = ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds;
        public bool StageSwapping;
        public double RevealHeight = ReferralCardToken.RowHeight;
        public double RevealVel;
        public bool Revealing;

        public ReferralCachedTextLayout InitialsLayout;
        public ReferralCachedTextLayout DateLayout;
        public ReferralCachedTextLayout NameLayout;
        public ReferralCachedTextLayout EmailLayout;
        public ReferralCachedTextLayout StageLayout;
        public ReferralCachedTextLayout PrevStageLayout;
    }

    private readonly List<RowState> _ordered = new(16);
    private readonly Dictionary<string, RowState> _byId = new(16, StringComparer.Ordinal);
    private readonly HashSet<string> _seen = new(16, StringComparer.Ordinal);
    private readonly List<string> _stale = new(8);
    private ReferralCachedTextLayout _emptyLayout;
    private string _emptyText = ReferralCardLabels.Default.ListEmpty;
    private float _scrollOffset;
    private bool _initialized;

    public int RowCount => _ordered.Count;
    public int PaintCount { get; private set; }

    public bool IsAnimating
    {
        get
        {
            for (int i = 0; i < _ordered.Count; i++)
            {
                var r = _ordered[i];
                if (r.StageSwapping || r.Revealing) return true;
            }
            return false;
        }
    }

    public void ScrollBy(float deltaY)
    {
        float contentH = TotalContentHeight();
        float maxScroll = MathF.Max(0f, contentH - ViewportHeight);
        _scrollOffset = Math.Clamp(_scrollOffset + deltaY, 0f, maxScroll);
    }

    public void ScrollToTop() => _scrollOffset = 0f;

    public bool Sync(
        IReadOnlyList<ReferralEntry> items,
        Func<ReferralStage, string> stageWord,
        Func<ReferralEntry, string> dateWord,
        string emptyText,
        bool animate,
        ArcMotionLevel level)
    {
        _emptyText = emptyText;
        bool firstBuild = !_initialized;
        _initialized = true;

        _seen.Clear();
        _ordered.Clear();

        for (int i = 0; i < items.Count; i++)
        {
            var entry = items[i];
            string id = string.IsNullOrEmpty(entry.Id) ? entry.Email : entry.Id;
            if (!_seen.Add(id)) continue;

            string stage = stageWord(entry.Stage);
            string date = dateWord(entry);
            string avatarSeed = ReferralCardFormat.AvatarName(entry);

            if (!_byId.TryGetValue(id, out var row))
            {
                bool shouldReveal = animate && !firstBuild && level != ArcMotionLevel.Off;
                row = new RowState
                {
                    Id = id,
                    Entry = entry,
                    StageText = stage,
                    DateText = date,
                    AvatarSeed = avatarSeed,
                    Initials = ReferralCardFormat.Initials(avatarSeed),
                    PrevStage = entry.Stage,
                    PrevStageText = stage,
                    RevealHeight = shouldReveal ? 0.0 : ReferralCardToken.RowHeight,
                    Revealing = shouldReveal,
                };
                _byId[id] = row;
            }
            else
            {
                bool stageChanged = row.Entry.Stage != entry.Stage
                    || !string.Equals(row.StageText, stage, StringComparison.Ordinal);
                if (stageChanged && animate && level != ArcMotionLevel.Off)
                {
                    row.PrevStage = row.Entry.Stage;
                    row.PrevStageText = row.StageText;
                    row.StageSwapElapsed = 0.0;
                    row.StageSwapping = true;
                }
                else if (stageChanged)
                {
                    row.StageSwapping = false;
                }

                row.Entry = entry;
                row.StageText = stage;
                row.DateText = date;
                if (!string.Equals(row.AvatarSeed, avatarSeed, StringComparison.Ordinal))
                {
                    row.AvatarSeed = avatarSeed;
                    row.Initials = ReferralCardFormat.Initials(avatarSeed);
                }
            }
            _ordered.Add(row);
        }

        if (_byId.Count > _seen.Count)
        {
            _stale.Clear();
            foreach (var key in _byId.Keys)
            {
                if (!_seen.Contains(key)) _stale.Add(key);
            }
            for (int i = 0; i < _stale.Count; i++)
            {
                _byId.Remove(_stale[i]);
            }
        }

        float maxScroll = MathF.Max(0f, TotalContentHeight() - ViewportHeight);
        if (_scrollOffset > maxScroll) _scrollOffset = maxScroll;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        for (int i = 0; i < _ordered.Count; i++)
        {
            var row = _ordered[i];
            if (row.StageSwapping)
            {
                if (level == ArcMotionLevel.Off)
                {
                    row.StageSwapping = false;
                }
                else
                {
                    row.StageSwapElapsed += dt;
                    if (row.StageSwapElapsed >= ReferralCardToken.SwapOutSeconds + ReferralCardToken.SwapInSeconds)
                    {
                        row.StageSwapping = false;
                    }
                }
                dirty = true;
            }

            if (row.Revealing)
            {
                if (level == ArcMotionLevel.Off)
                {
                    row.RevealHeight = ReferralCardToken.RowHeight;
                    row.RevealVel = 0.0;
                    row.Revealing = false;
                }
                else
                {
                    ReferralCardToken.StepHeightSpring(ref row.RevealHeight, ref row.RevealVel, ReferralCardToken.RowHeight, dt);
                    if (Math.Abs(row.RevealHeight - ReferralCardToken.RowHeight) < 0.05 && Math.Abs(row.RevealVel) < 0.1)
                    {
                        row.RevealHeight = ReferralCardToken.RowHeight;
                        row.RevealVel = 0.0;
                        row.Revealing = false;
                    }
                }
                dirty = true;
            }
        }
        return dirty;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens, ReferralGlyphCache glyphs, ArcMotionLevel level)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        dc.Save();
        dc.ClipRect(bounds);

        if (_ordered.Count == 0)
        {
            float maxW = MathF.Min(320f, bounds.Width - 16f);
            var layout = _emptyLayout.Get(engine, _emptyText, 13f, FontWeight.Normal, maxW, maxLines: 2, align: TextAlign.Center);
            layout.Paint(
                dc,
                new Point((bounds.Width - layout.Width) * 0.5f, (bounds.Height - layout.Height) * 0.5f),
                new Paint(tokens.TextMuted));
            dc.Restore();
            return;
        }

        float y = -_scrollOffset;
        for (int i = 0; i < _ordered.Count; i++)
        {
            var row = _ordered[i];
            float rowH = (float)row.RevealHeight * RowScale;
            if (y + rowH >= 0f && y <= bounds.Height)
            {
                float alpha = row.Revealing
                    ? Math.Clamp((float)row.RevealHeight / ReferralCardToken.RowHeight, 0f, 1f)
                    : 1f;
                var rect = new Rect(0f, y, bounds.Width, rowH);
                if (Compact) PaintFriend(dc, engine, row, rect, alpha, tokens, glyphs, level);
                else PaintRow(dc, engine, row, rect, alpha, i > 0, tokens, glyphs, level);
            }
            y += rowH + (Compact ? 0 : ReferralCardToken.ListRowGap);
        }

        dc.Restore();
    }

    private void PaintFriend(DrawingContext dc, TextEngine engine, RowState row, Rect rect,
        float alpha, ArcDesignTokens tokens, ReferralGlyphCache glyphs, ArcMotionLevel level)
    {
        if (alpha < .01f || rect.Height < 2) return;
        float cy = rect.Y + rect.Height * .5f;
        float nameX = _mobile ? 36 : 40;
        float available = MathF.Max(12, rect.Width - nameX - (_stacked ? 48 : _mobile ? 106 : 124));
        var entry = row.Entry;
        dc.Save();
        dc.ClipRect(rect);
        dc.FillRect(new Rect(0, rect.Y, rect.Width, 1), tokens.BorderSubtle);
        PaintAvatar(dc, entry.Id, cy, alpha);
        var name = row.NameLayout.Get(engine, ReferralCardFormat.Who(entry), 13, FontWeight.Medium, available);
        name.Paint(dc, new Point(nameX, cy - (_stacked ? 12 : 8) - name.Height / 2), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha)));
        bool showEmail = !_mobile && !string.IsNullOrEmpty(entry.Name);
        var date = row.DateLayout.Get(engine, (showEmail ? " · " : "") + row.DateText, 12, FontWeight.Normal, available);
        var secondary = new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha));
        if (showEmail)
        {
            var email = row.EmailLayout.Get(engine, entry.Email, 12, FontWeight.Normal, MathF.Max(1, available - date.Width));
            email.Paint(dc, new Point(nameX, cy + 9 - email.Height / 2), secondary);
            nameX += email.Width + 3;
        }
        var dateOrigin = _stacked ? new Point(rect.Right - date.Width, cy - 11 - date.Height / 2)
            : new Point(nameX, cy + 10 - date.Height / 2);
        date.Paint(dc, dateOrigin, secondary);

        if (row.StageSwapping && row.StageSwapElapsed < ReferralCardToken.SwapOutSeconds)
        {
            float outgoing = 1 - (float)(row.StageSwapElapsed / ReferralCardToken.SwapOutSeconds);
            Badge(ref row.PrevStageLayout, row.PrevStage, row.PrevStageText, alpha * outgoing, 0);
        }
        double progress = row.StageSwapping ? Math.Clamp(row.StageSwapElapsed / ReferralCardToken.SwapInSeconds, 0, 1) : 1;
        float t = (float)ReferralCardToken.EaseStandard(progress);
        Badge(ref row.StageLayout, entry.Stage, row.StageText, alpha * t, level == ArcMotionLevel.Full ? 2 * (1 - t) : 0);
        dc.Restore();

        void Badge(ref ReferralCachedTextLayout cache, ReferralStage stage, string text, float opacity, float offset)
        {
            if (opacity <= .01f) return;
            var (icon, ink) = stage switch
            {
                ReferralStage.Earned => (ArcIcons.Check, tokens.Success),
                ReferralStage.SignedUp => (ReferralGlyphCache.UserCheck, tokens.Accent),
                _ => (ReferralGlyphCache.Mail, tokens.TextSecondary),
            };
            var label = cache.Get(engine, text, 12, FontWeight.Medium, 78);
            float x = _stacked ? nameX : rect.Right - label.Width - 34;
            float y = cy + (_stacked ? 11 : 0) + offset;
            var badge = new RoundRect(new Rect(x + .5f, y - 10.5f, label.Width + 33, 21), 10.5f);
            dc.FillRoundRect(badge, ArcSpecialAiParts.WithAlpha(ink, (tokens.IsDark ? .10f : .06f) * opacity));
            dc.StrokeRoundRect(badge, ArcSpecialAiParts.WithAlpha(ink, .12f * opacity), new Stroke(1));
            var color = ArcSpecialAiParts.WithAlpha(ink, opacity);
            glyphs.Draw(dc, icon, new Rect(x + 8, y - 7, 14, 14), color);
            label.Paint(dc, new Point(x + 25, y - label.Height / 2), new Paint(color));
        }
    }

    private static void PaintAvatar(DrawingContext dc, string id, float cy, float alpha) =>
        GrowthMarks.PaintAvatar(dc, id, new Rect(1, cy - 13, 26, 26), alpha);

    private static void PaintRow(
        DrawingContext dc,
        TextEngine engine,
        RowState row,
        Rect rect,
        float alpha,
        bool drawDivider,
        ArcDesignTokens tokens,
        ReferralGlyphCache glyphs,
        ArcMotionLevel level)
    {
        if (alpha <= 0.01f || rect.Height < 2f) return;

        if (drawDivider)
        {
            dc.FillRect(new Rect(rect.X, rect.Y, rect.Width, 1f), ArcSpecialAiParts.WithAlpha(tokens.BorderSubtle, alpha));
        }

        float cy = rect.Y + rect.Height * 0.5f;

        // 1. Avatar circle (32px) with deterministic tint + initials
        const float avatarSize = 32f;
        float avatarX = rect.X;
        float avatarY = cy - avatarSize * 0.5f;
        var (fill, ink) = ReferralCardToken.AvatarPalette(row.AvatarSeed, tokens);
        ArcSpecialAiParts.DrawCircle(
            dc,
            avatarX + avatarSize * 0.5f,
            avatarY + avatarSize * 0.5f,
            avatarSize * 0.5f,
            ArcSpecialAiParts.WithAlpha(fill, alpha));

        Color inkAlpha = ArcSpecialAiParts.WithAlpha(ink, alpha);
        var initialsLayout = row.InitialsLayout.Get(engine, row.Initials, 11f, FontWeight.SemiBold, avatarSize);
        initialsLayout.Paint(
            dc,
            new Point(avatarX + (avatarSize - initialsLayout.Width) * 0.5f, avatarY + (avatarSize - initialsLayout.Height) * 0.5f),
            new Paint(inkAlpha));

        // 2. Right-side stage column (fixed 112px) and tabular date column
        float stageW = ReferralCardToken.StageWidth;
        float stageX = rect.Right - stageW;

        Color dateColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha);
        var dateLayout = row.DateLayout.Get(engine, row.DateText, ReferralCardToken.RowDetailFontSize, FontWeight.Normal, 76f, tabular: true);
        float dateX = stageX - 12f - dateLayout.Width;
        dateLayout.Paint(dc, new Point(dateX, cy - dateLayout.Height * 0.5f), new Paint(dateColor));

        // 3. Name + Email column (clipped to space before date)
        float nameX = avatarX + avatarSize + 12f;
        float nameMaxW = MathF.Max(20f, dateX - 12f - nameX);
        bool hasName = !string.IsNullOrWhiteSpace(row.Entry.Name);
        string primaryText = hasName ? row.Entry.Name!.Trim() : row.Entry.Email;
        Color primaryColor = ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha);

        dc.Save();
        dc.ClipRect(new Rect(nameX, rect.Y, nameMaxW, rect.Height));
        var nameLayout = row.NameLayout.Get(engine, primaryText, ReferralCardToken.RowFontSize, FontWeight.Medium, nameMaxW);

        if (hasName)
        {
            Color emailColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha);
            var emailLayout = row.EmailLayout.Get(engine, row.Entry.Email, ReferralCardToken.RowDetailFontSize, FontWeight.Normal, nameMaxW);
            float stackH = nameLayout.Height + 1f + emailLayout.Height;
            float stackY = cy - stackH * 0.5f;
            nameLayout.Paint(dc, new Point(nameX, stackY), new Paint(primaryColor));
            emailLayout.Paint(dc, new Point(nameX, stackY + nameLayout.Height + 1f), new Paint(emailColor));
        }
        else
        {
            nameLayout.Paint(dc, new Point(nameX, cy - nameLayout.Height * 0.5f), new Paint(primaryColor));
        }
        dc.Restore();

        // 4. Stage glyph + word (crossfades in place on stage change)
        var stageRect = new Rect(stageX, rect.Y, stageW, rect.Height);
        if (row.StageSwapping && row.StageSwapElapsed < ReferralCardToken.SwapOutSeconds)
        {
            float outT = (float)Math.Clamp(row.StageSwapElapsed / ReferralCardToken.SwapOutSeconds, 0.0, 1.0);
            PaintStage(dc, engine, ref row.PrevStageLayout, stageRect, row.PrevStage, row.PrevStageText, alpha * (1f - outT), 0f, tokens, glyphs);
        }
        else
        {
            float stageAlpha = alpha;
            float offsetY = 0f;
            if (row.StageSwapping)
            {
                double inT = Math.Clamp((row.StageSwapElapsed - ReferralCardToken.SwapOutSeconds) / ReferralCardToken.SwapInSeconds, 0.0, 1.0);
                double eased = ReferralCardToken.EaseStandard(inT);
                stageAlpha = alpha * (float)eased;
                offsetY = level == ArcMotionLevel.Full ? (float)((1.0 - eased) * 2.0) : 0f;
            }
            PaintStage(dc, engine, ref row.StageLayout, stageRect, row.Entry.Stage, row.StageText, stageAlpha, offsetY, tokens, glyphs);
        }
    }

    private static void PaintStage(
        DrawingContext dc,
        TextEngine engine,
        ref ReferralCachedTextLayout cache,
        Rect rect,
        ReferralStage stage,
        string text,
        float alpha,
        float offsetY,
        ArcDesignTokens tokens,
        ReferralGlyphCache glyphs)
    {
        if (alpha <= 0.01f) return;
        Color glyphInk = stage switch
        {
            ReferralStage.Earned => tokens.Success,
            ReferralStage.SignedUp => tokens.Foreground,
            _ => tokens.TextMuted,
        };
        Color wordInk = stage == ReferralStage.Invited ? tokens.TextSecondary : glyphInk;

        float gs = ReferralCardToken.StageGlyphSize;
        float cy = rect.Y + rect.Height * 0.5f + offsetY;
        glyphs.Draw(
            dc,
            ReferralGlyphCache.ForStage(stage),
            new Rect(rect.X, cy - gs * 0.5f, gs, gs),
            ArcSpecialAiParts.WithAlpha(glyphInk, alpha));

        Color wordColor = ArcSpecialAiParts.WithAlpha(wordInk, alpha);
        var layout = cache.Get(
            engine,
            text,
            ReferralCardToken.RowDetailFontSize,
            FontWeight.Medium,
            MathF.Max(1f, rect.Width - gs - 6f));
        layout.Paint(dc, new Point(rect.X + gs + 6f, cy - layout.Height * 0.5f), new Paint(wordColor));
    }

    private float TotalContentHeight()
    {
        float sum = 0f;
        for (int i = 0; i < _ordered.Count; i++)
        {
            if (i > 0 && !Compact) sum += ReferralCardToken.ListRowGap;
            sum += (float)_ordered[i].RevealHeight * RowScale;
        }
        return sum;
    }

    public void Reset()
    {
        _ordered.Clear();
        _byId.Clear();
        _scrollOffset = 0f;
        _initialized = false;
    }
}
