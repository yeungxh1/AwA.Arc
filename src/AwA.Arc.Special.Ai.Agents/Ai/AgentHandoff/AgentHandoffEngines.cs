using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Closed-form physical spring scalar backed by <see cref="SpringSolver"/>. Zero drift, zero allocations.
/// </summary>
internal struct AgentHandoffSpringScalar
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

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.005)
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
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.01)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.005, double restVelocity = 0.05)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if (Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity)
        {
            Jump(_target);
            return true;
        }
        if (_elapsed > 4.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Zero-allocation steady-state <see cref="TextLayout"/> cache.</summary>
internal struct AgentHandoffCachedText
{
    private TextEngine? _engine;
    private string? _text;
    private float _maxWidth;
    private float _fontSize;
    private float _lineHeight;
    private FontWeight _weight;
    private uint _colorKey;
    private bool _singleLine;
    private TextLayout? _layout;

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        float lineHeight,
        FontWeight weight,
        Color color,
        float maxWidth,
        bool singleLine)
    {
        uint colorKey = AgentHandoffTokens.PackRgba(color);
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && MathF.Abs(_maxWidth - maxWidth) < 0.25f
            && MathF.Abs(_fontSize - fontSize) < 0.01f
            && MathF.Abs(_lineHeight - lineHeight) < 0.01f
            && _weight == weight
            && _colorKey == colorKey
            && _singleLine == singleLine)
        {
            return _layout;
        }

        _engine = engine;
        _text = text;
        _maxWidth = maxWidth;
        _fontSize = fontSize;
        _lineHeight = lineHeight;
        _weight = weight;
        _colorKey = colorKey;
        _singleLine = singleLine;

        var style = new TextStyle
        {
            FontFamilies = AgentHandoffTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
            LineHeight = new LineHeight(new PixelLineHeight(lineHeight)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = singleLine ? 1 : 0,
            Ellipsis = singleLine ? "\u2026" : null,
        };
        var pb = engine.CreateParagraphBuilder(para);
        pb.AddText(text);
        var layout = pb.Build();
        layout.Layout(float.IsFinite(maxWidth) && maxWidth > 0f ? maxWidth : 10000f);
        _layout = layout;
        return layout;
    }

    public void Invalidate() => _layout = null;
}

/// <summary>Shared vector drawing primitives for markers, spinners, and status labels.</summary>
internal static class AgentHandoffDraw
{
    private static readonly Stroke s_spinnerTrackStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_spinnerArcStroke = new(1.65f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringStroke = new(1f);
    private static readonly Stroke s_pulseStroke = new(1.25f);

    private static VectorPath BuildEllipseShared(ref PathBuilder? slot, float cx, float cy, float r)
    {
        var pb = slot ??= new PathBuilder();
        pb.Clear();
        pb.AddEllipse(new Rect(cx - r, cy - r, r * 2f, r * 2f));
        return pb.ToPathShared();
    }

    public static SvgDocument StatusGlyph(AgentHandoffStatusKind kind) => kind switch
    {
        AgentHandoffStatusKind.Assistant => ArcIcons.Sparkles,
        AgentHandoffStatusKind.Transferring => ArcIcons.LoaderCircle,
        AgentHandoffStatusKind.Connected => ArcIcons.User,
        AgentHandoffStatusKind.Resolved => ArcIcons.CircleCheck,
        _ => ArcIcons.CircleAlert,
    };

    public static Color StatusColor(AgentHandoffStatusKind kind, ArcDesignTokens tokens) => kind switch
    {
        AgentHandoffStatusKind.Assistant => tokens.Accent,
        AgentHandoffStatusKind.Transferring => tokens.Accent,
        AgentHandoffStatusKind.Connected => tokens.Success,
        AgentHandoffStatusKind.Resolved => tokens.Success,
        _ => tokens.Warning,
    };

    public static void DrawSpinner(
        DrawingContext dc,
        float cx,
        float cy,
        float size,
        double spinAngleDeg,
        double pulsePhaseSec,
        float alpha,
        Color color,
        Color trackColor,
        ArcMotionLevel level,
        ref PathBuilder? trackBuilder,
        ref PathBuilder? arcBuilder)
    {
        if (alpha <= 0.005f) return;
        float radius = size * 0.5f - 1.5f;
        if (radius <= 1f) return;

        // Faint ring track
        dc.StrokePath(BuildEllipseShared(ref trackBuilder, cx, cy, radius), ArcSpecialAiParts.WithAlpha(trackColor, alpha * 0.45f), s_spinnerTrackStroke);

        float arcAlpha = level == ArcMotionLevel.Reduced
            ? alpha * (float)AgentHandoffTokens.BusyPulseOpacity(pulsePhaseSec)
            : alpha;
        float startRad = (float)((level == ArcMotionLevel.Full ? spinAngleDeg : -90.0) * (Math.PI / 180.0));
        const float sweepRad = (float)(Math.PI * 0.65);

        var pb = arcBuilder ??= new PathBuilder();
        pb.Clear();
        for (int i = 0; i <= 14; i++)
        {
            float a = startRad + sweepRad * (i / 14f);
            float x = cx + MathF.Cos(a) * radius;
            float y = cy + MathF.Sin(a) * radius;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        dc.StrokePath(pb.ToPathShared(), ArcSpecialAiParts.WithAlpha(color, arcAlpha), s_spinnerArcStroke);
    }

    public static VectorPath BuildArcPath(float cx, float cy, float radius, float startRad, float sweepRad, int segments)
    {
        var pb = new PathBuilder();
        for (int i = 0; i <= segments; i++)
        {
            float a = startRad + sweepRad * (i / (float)segments);
            float x = cx + MathF.Cos(a) * radius;
            float y = cy + MathF.Sin(a) * radius;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    public static void DrawGlyphMarker(
        DrawingContext dc,
        float cx,
        float cy,
        float size,
        float glyphSize,
        SvgDocument glyph,
        Color background,
        Color border,
        Color foreground,
        float alpha,
        AgentHandoffIconCache icons)
    {
        if (alpha <= 0.005f) return;
        float r = size * 0.5f;
        ArcSpecialAiParts.DrawCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(background, alpha));
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r - 0.5f, ArcSpecialAiParts.WithAlpha(border, alpha), s_ringStroke);

        var target = new Rect(cx - glyphSize * 0.5f, cy - glyphSize * 0.5f, glyphSize, glyphSize);
        icons.Draw(dc, glyph, target, ArcSpecialAiParts.WithAlpha(foreground, alpha));
    }

    public static void DrawPersonAvatar(
        DrawingContext dc,
        TextEngine textEngine,
        float cx,
        float cy,
        float size,
        string name,
        float alpha,
        ArcDesignTokens tokens,
        bool isDark,
        ref AgentHandoffCachedText initialsCache)
    {
        if (alpha <= 0.005f) return;
        var (bg, fg, ring) = AgentHandoffTokens.AvatarPalette(name, tokens, isDark);
        float r = size * 0.5f;
        ArcSpecialAiParts.DrawCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(bg, alpha));
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r - 0.5f, ArcSpecialAiParts.WithAlpha(ring, alpha), s_ringStroke);

        string initials = AgentHandoffAgent.ComputeInitials(name);
        float fontSize = size >= 30f ? 12f : 10f;
        var layout = initialsCache.Get(
            textEngine,
            initials,
            fontSize,
            fontSize + 2f,
            FontWeight.SemiBold,
            ArcSpecialAiParts.WithAlpha(fg, alpha),
            size,
            singleLine: true);
        float tx = cx - layout.MaxIntrinsicWidth * 0.5f;
        float ty = cy - layout.Height * 0.5f;
        layout.Paint(dc, new Point(tx, ty));
    }

    public static void DrawPulseRing(
        DrawingContext dc,
        float cx,
        float cy,
        float baseRadius,
        double phaseSec,
        Color accent,
        ArcMotionLevel level,
        ref PathBuilder? pulseBuilder)
    {
        if (level == ArcMotionLevel.Off) return;
        if (level == ArcMotionLevel.Reduced)
        {
            float a = (float)(0.22 * AgentHandoffTokens.BusyPulseOpacity(phaseSec));
            float r = baseRadius + 2.5f;
            dc.StrokePath(BuildEllipseShared(ref pulseBuilder, cx, cy, r), ArcSpecialAiParts.WithAlpha(accent, a), s_pulseStroke);
            return;
        }
        double p = (phaseSec % AgentHandoffMotion.TravelSeconds) / AgentHandoffMotion.TravelSeconds;
        float expand = (float)(p * 6.0);
        float alpha = (float)((1.0 - p) * (1.0 - p) * 0.45);
        if (alpha > 0.005f)
        {
            float r = baseRadius + 1f + expand;
            dc.StrokePath(BuildEllipseShared(ref pulseBuilder, cx, cy, r), ArcSpecialAiParts.WithAlpha(accent, alpha), s_pulseStroke);
        }
    }
}

/// <summary>
/// Retained DrawingSurface engine for the header: crossfading 32x32 assistant mark / human avatar with
/// pulsing transfer ring, title + muted subtitle, and right-aligned status pill with 100ms/160ms/2px-rise
/// label crossfade and 450°/s spinner (0 per-frame DOM rebuilds).
/// </summary>
internal sealed class AgentHandoffHeaderEngine
{
    internal bool Branded { get; set; }

    private string _title = string.Empty;
    private string? _subtitle;
    private bool _isCompact;

    // Header marker swap state
    private bool _isPerson;
    private string _personName = string.Empty;
    private SvgDocument _assistantMark = ArcIcons.Sparkles;
    private Color? _assistantMarkColor;
    private bool _hasPrevMarker;
    private bool _prevIsPerson;
    private string _prevPersonName = string.Empty;
    private double _markerSwapElapsed;
    private double _markerSwapDuration;

    // Status pill swap state
    private AgentHandoffStatusKind _statusKind = AgentHandoffStatusKind.Assistant;
    private string _statusText = string.Empty;
    private bool _hasPrevStatus;
    private AgentHandoffStatusKind _prevStatusKind;
    private string _prevStatusText = string.Empty;
    private double _statusSwapElapsed;
    private double _statusSwapDuration;
    private bool _statusSwapFull;

    // Continuous transfer animation clocks
    private double _spinAngle;
    private double _pulsePhase;

    private AgentHandoffCachedText _titleCache;
    private AgentHandoffCachedText _subtitleCache;
    private AgentHandoffCachedText _statusMeasureCache;
    private AgentHandoffCachedText _prevStatusMeasureCache;
    private AgentHandoffCachedText _statusCache;
    private AgentHandoffCachedText _prevStatusCache;
    private AgentHandoffCachedText _avatarCache;
    private AgentHandoffCachedText _prevAvatarCache;
    private PathBuilder? _pulseBuilder;
    private PathBuilder? _spinnerTrackBuilder;
    private PathBuilder? _spinnerArcBuilder;
    private PathBuilder? _prevSpinnerTrackBuilder;
    private PathBuilder? _prevSpinnerArcBuilder;

    public AgentHandoffStatusKind StatusKind => _statusKind;
    public string StatusText => _statusText;
    public bool IsSwappingStatus => _hasPrevStatus && _statusSwapElapsed < _statusSwapDuration;

    public void Sync(
        string title,
        string? subtitle,
        bool isPerson,
        string personName,
        SvgDocument assistantMark,
        Color? assistantMarkColor,
        AgentHandoffStatusKind statusKind,
        string statusText,
        bool isCompact,
        ArcMotionLevel level,
        bool animate)
    {
        _title = title;
        _subtitle = subtitle;
        _assistantMark = assistantMark;
        _assistantMarkColor = assistantMarkColor;
        _isCompact = isCompact;

        if (_isPerson != isPerson || (isPerson && !string.Equals(_personName, personName, StringComparison.Ordinal)))
        {
            if (animate && level != ArcMotionLevel.Off)
            {
                _prevIsPerson = _isPerson;
                _prevPersonName = _personName;
                _hasPrevMarker = true;
                _markerSwapElapsed = 0.0;
                _markerSwapDuration = level == ArcMotionLevel.Full
                    ? AgentHandoffMotion.MarkerSwapSec
                    : AgentHandoffMotion.ReducedSwapSec;
            }
            else
            {
                _hasPrevMarker = false;
            }
            _isPerson = isPerson;
            _personName = personName;
        }

        if (_statusKind != statusKind || !string.Equals(_statusText, statusText, StringComparison.Ordinal))
        {
            if (animate && level != ArcMotionLevel.Off)
            {
                _prevStatusKind = _statusKind;
                _prevStatusText = _statusText;
                _hasPrevStatus = true;
                _statusSwapElapsed = 0.0;
                _statusSwapFull = level == ArcMotionLevel.Full;
                _statusSwapDuration = _statusSwapFull
                    ? AgentHandoffMotion.StatusEnterSec
                    : AgentHandoffMotion.ReducedSwapSec;
            }
            else
            {
                _hasPrevStatus = false;
            }
            _statusKind = statusKind;
            _statusText = statusText;
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_statusKind == AgentHandoffStatusKind.Transferring) return true;
        if (_hasPrevMarker && _markerSwapElapsed < _markerSwapDuration) return true;
        if (_hasPrevStatus && _statusSwapElapsed < _statusSwapDuration) return true;
        return false;
    }

    public void Snap()
    {
        _hasPrevMarker = false;
        _hasPrevStatus = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            if (_hasPrevMarker || _hasPrevStatus)
            {
                Snap();
                return true;
            }
            return false;
        }

        bool dirty = false;
        if (_statusKind == AgentHandoffStatusKind.Transferring)
        {
            _pulsePhase += dt;
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + dt * AgentHandoffMotion.SpinDegreesPerSecond) % 360.0;
            }
            dirty = true;
        }

        if (_hasPrevMarker)
        {
            _markerSwapElapsed += dt;
            if (_markerSwapElapsed >= _markerSwapDuration)
            {
                _hasPrevMarker = false;
            }
            dirty = true;
        }

        if (_hasPrevStatus)
        {
            _statusSwapElapsed += dt;
            if (_statusSwapElapsed >= _statusSwapDuration)
            {
                _hasPrevStatus = false;
            }
            dirty = true;
        }

        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float padY = _isCompact ? AgentHandoffTokens.HeaderPadYCompact : AgentHandoffTokens.HeaderPadY;
        float contentH = string.IsNullOrEmpty(_subtitle)
            ? AgentHandoffTokens.HeaderMarkSize
            : MathF.Max(AgentHandoffTokens.HeaderMarkSize, AgentHandoffTokens.TitleLineHeight + AgentHandoffTokens.SubLineHeight);
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : AgentHandoffTokens.CardMaxWidth;
        return new Size(w, contentH + padY * 2f + 1f);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        bool isDark,
        ArcMotionLevel level,
        AgentHandoffIconCache icons)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;

        float padX = Branded && !_isCompact ? 20f : _isCompact ? AgentHandoffTokens.HeaderPadXCompact : AgentHandoffTokens.HeaderPadX;
        float centerY = (size.Height - 1f) * 0.5f;

        // 1. Header marker (32x32)
        float markSize = Branded ? 28f : AgentHandoffTokens.HeaderMarkSize;
        float markCx = padX + markSize * 0.5f;

        if (!Branded && _statusKind == AgentHandoffStatusKind.Transferring)
        {
            AgentHandoffDraw.DrawPulseRing(dc, markCx, centerY, markSize * 0.5f, _pulsePhase, tokens.Accent, level, ref _pulseBuilder);
        }

        if (Branded)
        {
            icons.Draw(dc, AiMarks.Northwind, new Rect(padX, centerY - 14f, 28f, 28f), tokens.Foreground);
        }
        else if (_hasPrevMarker && _markerSwapElapsed < _markerSwapDuration)
        {
            float p = Math.Clamp((float)(_markerSwapElapsed / Math.Max(0.001, _markerSwapDuration)), 0f, 1f);
            float ease = (float)AgentHandoffTokens.StandardEase(p);
            DrawHeaderMarker(dc, textEngine, markCx, centerY, _prevIsPerson, _prevPersonName, 1f - ease, tokens, isDark, icons, ref _prevAvatarCache);
            DrawHeaderMarker(dc, textEngine, markCx, centerY, _isPerson, _personName, ease, tokens, isDark, icons, ref _avatarCache);
        }
        else
        {
            DrawHeaderMarker(dc, textEngine, markCx, centerY, _isPerson, _personName, 1f, tokens, isDark, icons, ref _avatarCache);
        }

        // 2. Right-aligned Status Pill
        float pillH = AgentHandoffTokens.StatusHeight;
        var curStatusLayout = _statusMeasureCache.Get(
            textEngine,
            _statusText,
            AgentHandoffTokens.SubFontSize,
            16f,
            FontWeight.Medium,
            tokens.Foreground,
            220f,
            singleLine: true);
        float textW = curStatusLayout.MaxIntrinsicWidth;
        if (_hasPrevStatus)
        {
            var prevLayout = _prevStatusMeasureCache.Get(
                textEngine,
                _prevStatusText,
                AgentHandoffTokens.SubFontSize,
                16f,
                FontWeight.Medium,
                tokens.Foreground,
                220f,
                singleLine: true);
            textW = MathF.Max(textW, prevLayout.MaxIntrinsicWidth);
        }

        float pillW = AgentHandoffTokens.StatusPadLeft
            + AgentHandoffTokens.StatusGlyphSize
            + AgentHandoffTokens.StatusGap
            + MathF.Ceiling(textW)
            + AgentHandoffTokens.StatusPadRight;
        float maxPillW = MathF.Max(72f, size.Width * 0.45f);
        pillW = MathF.Min(pillW, maxPillW);
        float pillX = size.Width - padX - pillW - (Branded ? 26f : 0f);
        float pillY = centerY - pillH * 0.5f;

        if (!Branded) dc.FillRoundRect(new RoundRect(new Rect(pillX, pillY, pillW, pillH), pillH * 0.5f), tokens.SurfaceMuted);

        float statusContentX = pillX + AgentHandoffTokens.StatusPadLeft;
        float statusTextMaxW = MathF.Max(16f, pillW - AgentHandoffTokens.StatusPadLeft - AgentHandoffTokens.StatusGlyphSize - AgentHandoffTokens.StatusGap - AgentHandoffTokens.StatusPadRight);

        if (_hasPrevStatus && _statusSwapElapsed < _statusSwapDuration)
        {
            double exitT = _statusSwapFull
                ? Math.Clamp(_statusSwapElapsed / AgentHandoffMotion.StatusExitSec, 0.0, 1.0)
                : Math.Clamp(_statusSwapElapsed / Math.Max(0.001, _statusSwapDuration), 0.0, 1.0);
            float exitAlpha = (float)(1.0 - exitT);
            if (exitAlpha > 0.01f)
            {
                DrawStatusContent(dc, textEngine, statusContentX, centerY, statusTextMaxW, _prevStatusKind, _prevStatusText, exitAlpha, 0f, tokens, level, icons, ref _prevStatusCache, ref _prevSpinnerTrackBuilder, ref _prevSpinnerArcBuilder);
            }

            double enterP = Math.Clamp(_statusSwapElapsed / Math.Max(0.001, _statusSwapDuration), 0.0, 1.0);
            double enterEase = _statusSwapFull ? AgentHandoffTokens.EnterEase(enterP) : enterP;
            float rise = _statusSwapFull ? AgentHandoffMotion.StatusRisePx * (float)(1.0 - enterEase) : 0f;
            if (enterEase > 0.01)
            {
                DrawStatusContent(dc, textEngine, statusContentX, centerY, statusTextMaxW, _statusKind, _statusText, (float)enterEase, rise, tokens, level, icons, ref _statusCache, ref _spinnerTrackBuilder, ref _spinnerArcBuilder);
            }
        }
        else
        {
            DrawStatusContent(dc, textEngine, statusContentX, centerY, statusTextMaxW, _statusKind, _statusText, 1f, 0f, tokens, level, icons, ref _statusCache, ref _spinnerTrackBuilder, ref _spinnerArcBuilder);
        }

        // 3. Title + optional Subtitle
        float textLeft = padX + markSize + (Branded ? 12f : AgentHandoffTokens.HeaderGap);
        float textMaxW = MathF.Max(24f, pillX - 8f - textLeft);

        var titleLayout = _titleCache.Get(
            textEngine,
            _title,
            Branded ? 13f : AgentHandoffTokens.TitleFontSize,
            Branded ? 14f : AgentHandoffTokens.TitleLineHeight,
            FontWeight.Medium,
            tokens.Foreground,
            textMaxW,
            singleLine: true);

        if (!string.IsNullOrEmpty(_subtitle))
        {
            var subLayout = _subtitleCache.Get(
                textEngine,
                _subtitle!,
                AgentHandoffTokens.SubFontSize,
                AgentHandoffTokens.SubLineHeight,
                FontWeight.Normal,
                tokens.TextMuted,
                textMaxW,
                singleLine: true);
            float totalH = titleLayout.Height + subLayout.Height;
            float top = centerY - totalH * 0.5f;
            titleLayout.Paint(dc, new Point(textLeft, top));
            subLayout.Paint(dc, new Point(textLeft, top + titleLayout.Height));
        }
        else
        {
            float top = centerY - titleLayout.Height * 0.5f;
            titleLayout.Paint(dc, new Point(textLeft, top));
        }

        // 4. Bottom hairline
        dc.FillRect(new Rect(0f, size.Height - 1f, size.Width, 1f), tokens.BorderSubtle);
    }

    private void DrawHeaderMarker(
        DrawingContext dc,
        TextEngine textEngine,
        float cx,
        float cy,
        bool isPerson,
        string personName,
        float alpha,
        ArcDesignTokens tokens,
        bool isDark,
        AgentHandoffIconCache icons,
        ref AgentHandoffCachedText avatarCache)
    {
        if (isPerson)
        {
            AgentHandoffDraw.DrawPersonAvatar(dc, textEngine, cx, cy, AgentHandoffTokens.HeaderMarkSize, personName, alpha, tokens, isDark, ref avatarCache);
        }
        else
        {
            Color glyphColor = _assistantMarkColor ?? tokens.Accent;
            AgentHandoffDraw.DrawGlyphMarker(
                dc,
                cx,
                cy,
                AgentHandoffTokens.HeaderMarkSize,
                AgentHandoffTokens.HeaderMarkGlyphSize,
                _assistantMark,
                tokens.SurfaceMuted,
                tokens.Border,
                glyphColor,
                alpha,
                icons);
        }
    }

    private void DrawStatusContent(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float centerY,
        float maxTextW,
        AgentHandoffStatusKind kind,
        string text,
        float alpha,
        float yOffset,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        AgentHandoffIconCache icons,
        ref AgentHandoffCachedText cache,
        ref PathBuilder? spinnerTrackBuilder,
        ref PathBuilder? spinnerArcBuilder)
    {
        float gSize = AgentHandoffTokens.StatusGlyphSize;
        float gCx = x + gSize * 0.5f;
        float gCy = centerY + yOffset;
        Color glyphColor = AgentHandoffDraw.StatusColor(kind, tokens);

        if (kind == AgentHandoffStatusKind.Transferring)
        {
            AgentHandoffDraw.DrawSpinner(dc, gCx, gCy, gSize, _spinAngle, _pulsePhase, alpha, glyphColor, tokens.Border, level, ref spinnerTrackBuilder, ref spinnerArcBuilder);
        }
        else
        {
            var glyph = Branded ? kind switch
            {
                AgentHandoffStatusKind.Assistant => AiMarks.Assistant,
                AgentHandoffStatusKind.Resolved => ArcIcons.Check,
                _ => AgentHandoffDraw.StatusGlyph(kind),
            } : AgentHandoffDraw.StatusGlyph(kind);
            icons.Draw(dc, glyph, new Rect(x, gCy - gSize * 0.5f, gSize, gSize), ArcSpecialAiParts.WithAlpha(glyphColor, alpha));
        }

        var layout = cache.Get(
            textEngine,
            text,
            AgentHandoffTokens.SubFontSize,
            16f,
            FontWeight.Medium,
            ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha),
            maxTextW,
            singleLine: true);
        layout.Paint(dc, new Point(x + gSize + AgentHandoffTokens.StatusGap, gCy - layout.Height * 0.5f));
    }
}

/// <summary>
/// Retained DrawingSurface engine for each row's 24px timeline gutter: upper/lower rail hairline,
/// step/card/avatar marker, pulsing provider status ring, and the travelling accent dot/beam
/// while transferring (exact <see cref="AgentHandoffMotion.SampleTravelDot"/> curve, 0 DOM rebuilds).
/// </summary>
internal sealed class AgentHandoffGutterEngine
{
    private static readonly LinearGradientBrush s_orderAvatar = new(
        new Point(4f, 17f), new Point(18f, 6f),
        [new GradientStop(0f, Color.FromRgb(65, 126, 210)), new GradientStop(.35f, Color.FromRgb(202, 186, 241)),
         new GradientStop(.72f, Color.FromRgb(231, 85, 138)), new GradientStop(1f, Color.FromRgb(113, 34, 113))]);

    internal bool Simple { get; set; }

    public bool LineAbove;
    public bool LineBelow;
    public bool IsCard;
    public bool IsPending;
    public bool IsTravelling;
    public bool HasMarker;
    public bool IsPersonMarker;
    public string PersonName = string.Empty;
    public SvgDocument MarkerGlyph = ArcIcons.Sparkles;
    public Color? ExplicitGlyphColor;
    public bool IsAccentMarker;
    public bool IsSuccessMarker;

    private double _travelTime;
    private AgentHandoffCachedText _avatarCache;
    private PathBuilder? _pulseBuilder;

    public double TravelTime => _travelTime;

    public bool IsAnimating(ArcMotionLevel level)
        => IsTravelling && level != ArcMotionLevel.Off;

    public void ResetTravel() => _travelTime = 0.0;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsTravelling || level == ArcMotionLevel.Off)
        {
            return false;
        }
        _travelTime = (_travelTime + dt) % AgentHandoffMotion.TravelSeconds;
        return true;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        bool isDark,
        ArcMotionLevel level,
        AgentHandoffIconCache icons)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;
        float cx = size.Width * 0.5f;
        float lineX = MathF.Round(cx - AgentHandoffTokens.RailLineWidth * 0.5f);
        float markerTop = IsCard ? AgentHandoffTokens.CardMarkerTop : 0f;
        float markerCy = markerTop + AgentHandoffTokens.MarkerSize * 0.5f;

        if (!HasMarker)
        {
            // Straight-through timeline rail on non-marker rows
            if (LineAbove || LineBelow)
            {
                dc.FillRect(new Rect(lineX, 0f, AgentHandoffTokens.RailLineWidth, size.Height), tokens.Border);
            }
            return;
        }

        // Line above marker
        if (LineAbove && markerCy > 0f)
        {
            dc.FillRect(new Rect(lineX, 0f, AgentHandoffTokens.RailLineWidth, markerCy), tokens.Border);
        }

        // Line below marker
        if (LineBelow && size.Height > markerCy)
        {
            dc.FillRect(new Rect(lineX, markerCy, AgentHandoffTokens.RailLineWidth, size.Height - markerCy), tokens.Border);
        }

        // Pending stretch + travelling accent dot & glowing beam below the handoff card marker while Transferring
        if (IsPending)
        {
            float trackTop = AgentHandoffTokens.TravelMarginTop;
            float trackBottom = MathF.Max(trackTop, size.Height - 2f);
            float trackHeight = trackBottom - trackTop;
            if (trackHeight > 2f)
            {
                dc.FillRect(new Rect(lineX, trackTop, AgentHandoffTokens.RailLineWidth, trackHeight), tokens.BorderSubtle);

                if (IsTravelling && level == ArcMotionLevel.Full)
                {
                    var (position, opacity) = AgentHandoffMotion.SampleTravelDot(_travelTime);
                    float dotR = AgentHandoffTokens.TravelDotSize * 0.5f;
                    float travelSpan = MathF.Max(0f, trackHeight - AgentHandoffTokens.TravelDotSize);
                    float dotY = trackTop + dotR + (float)position * travelSpan;

                    // Subtle glowing transfer beam trailing behind the travelling dot
                    float beamTop = MathF.Max(trackTop, dotY - 22f);
                    float beamH = MathF.Max(0f, dotY - beamTop);
                    if (beamH > 1f && opacity > 0.01)
                    {
                        var beamBrush = new LinearGradientBrush(
                            new Point(0f, 0f),
                            new Point(0f, 1f),
                            [
                                new GradientStop(0f, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0f)),
                                new GradientStop(1f, ArcSpecialAiParts.WithAlpha(tokens.Accent, (float)(opacity * 0.55))),
                            ]);
                        dc.FillRect(new Rect(lineX - 0.5f, beamTop, 2f, beamH), beamBrush);
                    }

                    // Soft halo + crisp 6px accent travel dot
                    if (opacity > 0.005)
                    {
                        ArcSpecialAiParts.DrawCircle(dc, cx, dotY, dotR + 2.5f, ArcSpecialAiParts.WithAlpha(tokens.Accent, (float)(opacity * 0.22)));
                        ArcSpecialAiParts.DrawCircle(dc, cx, dotY, dotR, ArcSpecialAiParts.WithAlpha(tokens.Accent, (float)opacity));
                    }
                }
            }

            // Subtle pulsing status ring around provider marker while transferring
            if (!Simple) AgentHandoffDraw.DrawPulseRing(dc, cx, markerCy, AgentHandoffTokens.MarkerSize * 0.5f, _travelTime, tokens.Accent, level, ref _pulseBuilder);
        }

        // Marker badge (24x24)
        if (IsPersonMarker)
        {
            if (Simple)
            {
                dc.FillRoundRect(new RoundRect(new Rect(cx - 9f, markerCy - 9f, 18f, 18f), 9f), s_orderAvatar);
                return;
            }
            AgentHandoffDraw.DrawPersonAvatar(dc, textEngine, cx, markerCy, AgentHandoffTokens.MarkerSize, PersonName, 1f, tokens, isDark, ref _avatarCache);
        }
        else
        {
            Color glyphColor = ExplicitGlyphColor
                ?? (IsAccentMarker ? tokens.Accent : IsSuccessMarker ? tokens.Success : tokens.TextSecondary);
            if (Simple)
            {
                icons.Draw(dc, MarkerGlyph, new Rect(cx - 7f, markerCy - 7f, 14f, 14f), glyphColor);
                return;
            }
            AgentHandoffDraw.DrawGlyphMarker(
                dc,
                cx,
                markerCy,
                AgentHandoffTokens.MarkerSize,
                AgentHandoffTokens.MarkerGlyphSize,
                MarkerGlyph,
                tokens.Surface,
                tokens.Border,
                glyphColor,
                1f,
                icons);
        }
    }
}

/// <summary>
/// Retained DrawingSurface engine for a message bubble's text (1:1 port of official <c>AgentHandoffStreamText</c> /
/// <c>AiStreamText</c>): wraps to available width, shrinks to longest line width (<c>SizesToText</c>), and fades
/// newly appended streaming chunks linearly over 140 ms at Full motion while folding settled chunks back into a
/// single cached text pass (0 per-frame DOM rebuilds).
/// </summary>
internal sealed class AgentHandoffStreamTextEngine
{
    internal float MessageSize { get; set; } = AgentHandoffTokens.MessageFontSize;

    private struct FadeChunk
    {
        public int Start;
        public int End;
        public double Elapsed;
    }

    private string _text = string.Empty;
    private readonly List<FadeChunk> _fades = new(4);
    private AgentHandoffCachedText _settledCache;

    public string Shown => _text;
    public int FadingCount => _fades.Count;
    public bool DrawsWhole => _fades.Count == 0;
    public bool IsAnimating => _fades.Count > 0;

    public void Show(string? text, bool fade, ArcMotionLevel level)
    {
        text ??= string.Empty;
        if (string.Equals(_text, text, StringComparison.Ordinal))
        {
            return;
        }
        if (fade
            && level == ArcMotionLevel.Full
            && _text.Length > 0
            && text.StartsWith(_text, StringComparison.Ordinal))
        {
            int start = _text.Length;
            _text = text;
            _fades.Add(new FadeChunk { Start = start, End = text.Length, Elapsed = 0.0 });
            _settledCache.Invalidate();
            return;
        }

        _text = text;
        _fades.Clear();
        _settledCache.Invalidate();
    }

    public void Snap()
    {
        if (_fades.Count > 0)
        {
            _fades.Clear();
            _settledCache.Invalidate();
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (_fades.Count == 0) return false;
        if (level != ArcMotionLevel.Full)
        {
            _fades.Clear();
            return true;
        }

        for (int i = _fades.Count - 1; i >= 0; i--)
        {
            var chunk = _fades[i];
            chunk.Elapsed += dt;
            if (chunk.Elapsed >= AgentHandoffMotion.ChunkFadeSeconds)
            {
                _fades.RemoveAt(i);
            }
            else
            {
                _fades[i] = chunk;
            }
        }
        return true;
    }

    public Size Measure(TextEngine engine, float availableWidth, Color color)
    {
        if (string.IsNullOrEmpty(_text))
        {
            return new Size(0f, AgentHandoffTokens.MessageLineHeight);
        }
        float maxW = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 400f;
        var layout = _settledCache.Get(
            engine,
            _text,
            MessageSize,
            AgentHandoffTokens.MessageLineHeight,
            FontWeight.Normal,
            color,
            maxW,
            singleLine: false);
        // SizesToText: shrink to longest line (rounded up) like a text block inside a bubble
        float measuredW = MathF.Min(maxW, MathF.Ceiling(layout.MaxIntrinsicWidth) + 1f);
        if (measuredW < 1f) measuredW = MathF.Min(maxW, MathF.Ceiling(layout.Width));
        return new Size(measuredW, MathF.Max(AgentHandoffTokens.MessageLineHeight, layout.Height));
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, Color color)
    {
        if (string.IsNullOrEmpty(_text) || size.Width <= 0.5f || size.Height <= 0.5f)
        {
            return;
        }

        if (_fades.Count == 0)
        {
            var layout = _settledCache.Get(
                engine,
                _text,
                MessageSize,
                AgentHandoffTokens.MessageLineHeight,
                FontWeight.Normal,
                color,
                size.Width,
                singleLine: false);
            layout.Paint(dc, default);
            return;
        }

        var baseStyle = new TextStyle
        {
            FontFamilies = AgentHandoffTokens.UiFonts,
            FontSize = MessageSize,
            FontWeight = FontWeight.Normal,
            Color = color,
            LineHeight = new LineHeight(new PixelLineHeight(AgentHandoffTokens.MessageLineHeight)),
        };
        var para = new ParagraphStyle { TextStyle = baseStyle, MaxLines = 0 };
        var pb = engine.CreateParagraphBuilder(para);

        int cursor = 0;
        for (int i = 0; i < _fades.Count; i++)
        {
            var chunk = _fades[i];
            int start = Math.Clamp(chunk.Start, cursor, _text.Length);
            int end = Math.Clamp(chunk.End, start, _text.Length);
            if (start > cursor)
            {
                pb.AddText(_text.Substring(cursor, start - cursor));
            }
            if (end > start)
            {
                float alpha = (float)Math.Clamp(chunk.Elapsed / AgentHandoffMotion.ChunkFadeSeconds, 0.0, 1.0);
                var fadeStyle = new TextStyle
                {
                    FontFamilies = AgentHandoffTokens.UiFonts,
                    FontSize = MessageSize,
                    FontWeight = FontWeight.Normal,
                    Color = ArcSpecialAiParts.WithAlpha(color, color.A * alpha),
                    LineHeight = new LineHeight(new PixelLineHeight(AgentHandoffTokens.MessageLineHeight)),
                };
                pb.PushStyle(fadeStyle);
                pb.AddText(_text.Substring(start, end - start));
                pb.Pop();
            }
            cursor = end;
        }
        if (cursor < _text.Length)
        {
            pb.AddText(_text.Substring(cursor));
        }

        var fadingLayout = pb.Build();
        fadingLayout.Layout(size.Width);
        fadingLayout.Paint(dc, default);
    }
}

/// <summary>
/// Retained DrawingSurface engine for typing indicators:
/// - Assistant: 13px "Thinking" line with 1.8 s linear bell-band shimmer (0.6 s rest, 0.3 s first delay).
/// - Agent: rounded bubble with 3 breathing 6px dots (1.2 s period, 160 ms stagger, 2 px lift, 0.35..1.0 opacity).
/// </summary>
internal sealed class AgentHandoffTypingEngine
{
    public bool IsAgent;
    public string Text = string.Empty;

    private double _time;
    private double _shimmerTime = -AgentHandoffMotion.ShimmerFirstDelaySec;
    private AgentHandoffCachedText _thinkingCache;

    public double Time => _time;

    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full;

    public void Reset()
    {
        _time = 0.0;
        _shimmerTime = -AgentHandoffMotion.ShimmerFirstDelaySec;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            return false;
        }
        _time += dt;
        _shimmerTime += dt;
        double cycle = AgentHandoffMotion.ShimmerSweepSec + AgentHandoffMotion.ShimmerRestSec;
        if (_shimmerTime >= cycle)
        {
            _shimmerTime %= cycle;
        }
        return true;
    }

    public Size Measure(TextEngine engine, float availableWidth, ArcDesignTokens tokens)
    {
        if (IsAgent)
        {
            float dotsW = 3f * AgentHandoffTokens.TypingDotSize + 2f * AgentHandoffTokens.TypingDotGap;
            float dotsH = AgentHandoffTokens.TypingDotSize + (float)AgentHandoffMotion.DotsLift;
            return new Size(
                dotsW + AgentHandoffTokens.TypingPadX * 2f,
                dotsH + AgentHandoffTokens.TypingPadY * 2f);
        }

        var layout = _thinkingCache.Get(
            engine,
            Text,
            AgentHandoffTokens.StepFontSize,
            AgentHandoffTokens.MessageLineHeight,
            FontWeight.Normal,
            tokens.TextMuted,
            float.IsFinite(availableWidth) ? availableWidth : 200f,
            singleLine: true);
        return new Size(MathF.Ceiling(layout.MaxIntrinsicWidth) + 8f, AgentHandoffTokens.MessageLineHeight + 4f);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;

        if (IsAgent)
        {
            var rr = new RoundRect(new Rect(0.5f, 0.5f, size.Width - 1f, size.Height - 1f), AgentHandoffTokens.BubbleCornerRadius);
            dc.FillRoundRect(rr, tokens.Surface);
            dc.StrokeRoundRect(rr, tokens.Border, new Stroke(1f));

            float r = AgentHandoffTokens.TypingDotSize * 0.5f;
            float startX = AgentHandoffTokens.TypingPadX + r;
            float baseY = AgentHandoffTokens.TypingPadY + (float)AgentHandoffMotion.DotsLift + r;
            float stepX = AgentHandoffTokens.TypingDotSize + AgentHandoffTokens.TypingDotGap;

            for (int i = 0; i < 3; i++)
            {
                var (opacity, lift) = level == ArcMotionLevel.Full
                    ? AgentHandoffMotion.SampleTypingDot(_time, i)
                    : (AgentHandoffMotion.DotsRestOpacity, 0.0);
                ArcSpecialAiParts.DrawCircle(
                    dc,
                    startX + i * stepX,
                    baseY - (float)lift,
                    r,
                    ArcSpecialAiParts.WithAlpha(tokens.TextMuted, (float)opacity));
            }
            return;
        }

        // Assistant shimmering "Thinking" line
        Color dimBase = AgentHandoffTokens.MixLinear(tokens.TextMuted, tokens.Foreground, AgentHandoffMotion.ShimmerBaseMix);
        var baseLayout = _thinkingCache.Get(
            engine,
            Text,
            AgentHandoffTokens.StepFontSize,
            AgentHandoffTokens.MessageLineHeight,
            FontWeight.Normal,
            dimBase,
            size.Width,
            singleLine: true);
        baseLayout.Paint(dc, new Point(2f, 2f));

        if (level != ArcMotionLevel.Full || _shimmerTime < 0.0 || _shimmerTime > AgentHandoffMotion.ShimmerSweepSec)
        {
            return;
        }

        // Linear bell-band shimmer sweep (4.4 em wide) over the text
        float bandHalf = AgentHandoffMotion.ShimmerBandEm * AgentHandoffTokens.StepFontSize;
        float textW = MathF.Max(20f, baseLayout.MaxIntrinsicWidth);
        float progress = (float)(_shimmerTime / AgentHandoffMotion.ShimmerSweepSec);
        float bandCenter = -bandHalf + progress * (textW + bandHalf * 2f);

        float clipLeft = MathF.Max(0f, 2f + bandCenter - bandHalf);
        float clipRight = MathF.Min(size.Width, 2f + bandCenter + bandHalf);
        if (clipRight <= clipLeft + 1f) return;

        // Per-character bell highlight using ParagraphBuilder for crisp glyph-only shimmer on any surface
        int len = Text.Length;
        if (len == 0) return;
        float charWidth = textW / len;

        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = AgentHandoffTokens.UiFonts,
                FontSize = AgentHandoffTokens.StepFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Transparent,
                LineHeight = new LineHeight(new PixelLineHeight(AgentHandoffTokens.MessageLineHeight)),
            },
            MaxLines = 1,
        };
        var pb = engine.CreateParagraphBuilder(para);
        for (int i = 0; i < len; i++)
        {
            float cx = (i + 0.5f) * charWidth;
            float dist = MathF.Abs(cx - bandCenter) / bandHalf;
            float intensity = dist < 1f ? 0.5f * (1f + MathF.Cos(dist * MathF.PI)) : 0f;
            Color c = intensity > 0.01f
                ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, intensity)
                : Color.Transparent;
            pb.PushStyle(new TextStyle
            {
                FontFamilies = AgentHandoffTokens.UiFonts,
                FontSize = AgentHandoffTokens.StepFontSize,
                FontWeight = FontWeight.Normal,
                Color = c,
                LineHeight = new LineHeight(new PixelLineHeight(AgentHandoffTokens.MessageLineHeight)),
            });
            pb.AddText(Text.Substring(i, 1));
            pb.Pop();
        }
        var hlLayout = pb.Build();
        hlLayout.Layout(size.Width);
        hlLayout.Paint(dc, new Point(2f, 2f));
    }
}

/// <summary>
/// Retained DrawingSurface engine for the handoff card's crossfading status title
/// (16px status glyph or 450°/s spinner + 14px Medium label with 100ms/160ms/2px-rise swap).
/// </summary>
internal sealed class AgentHandoffCardTitleEngine
{
    internal bool Simple { get; set; }

    private AgentHandoffStatusKind _kind = AgentHandoffStatusKind.Transferring;
    private string _text = string.Empty;
    private bool _hasPrev;
    private AgentHandoffStatusKind _prevKind;
    private string _prevText = string.Empty;
    private double _swapElapsed;
    private double _swapDuration;
    private bool _swapFull;
    private double _spinAngle;
    private double _pulsePhase;

    private AgentHandoffCachedText _curCache;
    private AgentHandoffCachedText _prevCache;
    private PathBuilder? _spinnerTrackBuilder;
    private PathBuilder? _spinnerArcBuilder;
    private PathBuilder? _prevSpinnerTrackBuilder;
    private PathBuilder? _prevSpinnerArcBuilder;

    public string Text => _text;
    public AgentHandoffStatusKind Kind => _kind;

    public void SetTitle(AgentHandoffStatusKind kind, string text, ArcMotionLevel level, bool animate)
    {
        if (_kind == kind && string.Equals(_text, text, StringComparison.Ordinal))
        {
            return;
        }
        if (animate && level != ArcMotionLevel.Off)
        {
            _prevKind = _kind;
            _prevText = _text;
            _hasPrev = true;
            _swapElapsed = 0.0;
            _swapFull = level == ArcMotionLevel.Full;
            _swapDuration = _swapFull ? AgentHandoffMotion.StatusEnterSec : AgentHandoffMotion.ReducedSwapSec;
        }
        else
        {
            _hasPrev = false;
        }
        _kind = kind;
        _text = text;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off) return false;
        if (_kind == AgentHandoffStatusKind.Transferring) return true;
        return _hasPrev && _swapElapsed < _swapDuration;
    }

    public void Snap() => _hasPrev = false;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level == ArcMotionLevel.Off)
        {
            if (_hasPrev)
            {
                _hasPrev = false;
                return true;
            }
            return false;
        }

        bool dirty = false;
        if (_kind == AgentHandoffStatusKind.Transferring)
        {
            _pulsePhase += dt;
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + dt * AgentHandoffMotion.SpinDegreesPerSecond) % 360.0;
            }
            dirty = true;
        }
        if (_hasPrev)
        {
            _swapElapsed += dt;
            if (_swapElapsed >= _swapDuration)
            {
                _hasPrev = false;
            }
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(float availableWidth)
        => new(float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 300f, 20f);

    public void Paint(DrawingContext dc, TextEngine textEngine, Size size, ArcDesignTokens tokens, ArcMotionLevel level, AgentHandoffIconCache icons)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;
        float cy = size.Height * 0.5f;

        if (_hasPrev && _swapElapsed < _swapDuration)
        {
            double exitT = _swapFull
                ? Math.Clamp(_swapElapsed / AgentHandoffMotion.StatusExitSec, 0.0, 1.0)
                : Math.Clamp(_swapElapsed / Math.Max(0.001, _swapDuration), 0.0, 1.0);
            float exitAlpha = (float)(1.0 - exitT);
            if (exitAlpha > 0.01f)
            {
                DrawLine(dc, textEngine, size.Width, cy, _prevKind, _prevText, exitAlpha, 0f, tokens, level, icons, ref _prevCache, ref _prevSpinnerTrackBuilder, ref _prevSpinnerArcBuilder);
            }

            double enterP = Math.Clamp(_swapElapsed / Math.Max(0.001, _swapDuration), 0.0, 1.0);
            double enterEase = _swapFull ? AgentHandoffTokens.EnterEase(enterP) : enterP;
            float rise = _swapFull ? AgentHandoffMotion.StatusRisePx * (float)(1.0 - enterEase) : 0f;
            if (enterEase > 0.01)
            {
                DrawLine(dc, textEngine, size.Width, cy, _kind, _text, (float)enterEase, rise, tokens, level, icons, ref _curCache, ref _spinnerTrackBuilder, ref _spinnerArcBuilder);
            }
            return;
        }

        DrawLine(dc, textEngine, size.Width, cy, _kind, _text, 1f, 0f, tokens, level, icons, ref _curCache, ref _spinnerTrackBuilder, ref _spinnerArcBuilder);
    }

    private void DrawLine(
        DrawingContext dc,
        TextEngine textEngine,
        float width,
        float cy,
        AgentHandoffStatusKind kind,
        string text,
        float alpha,
        float yOffset,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        AgentHandoffIconCache icons,
        ref AgentHandoffCachedText cache,
        ref PathBuilder? spinnerTrackBuilder,
        ref PathBuilder? spinnerArcBuilder)
    {
        const float gSize = 16f;
        float gCy = cy + yOffset;
        Color glyphColor = AgentHandoffDraw.StatusColor(kind, tokens);

        bool plain = Simple && kind == AgentHandoffStatusKind.Transferring;
        if (kind == AgentHandoffStatusKind.Transferring)
        {
            if (!plain) AgentHandoffDraw.DrawSpinner(dc, gSize * 0.5f, gCy, gSize, _spinAngle, _pulsePhase, alpha, glyphColor, tokens.Border, level, ref spinnerTrackBuilder, ref spinnerArcBuilder);
        }
        else
        {
            icons.Draw(dc, Simple && kind == AgentHandoffStatusKind.Resolved ? ArcIcons.Check : AgentHandoffDraw.StatusGlyph(kind), new Rect(0f, gCy - gSize * 0.5f, gSize, gSize), ArcSpecialAiParts.WithAlpha(glyphColor, alpha));
        }

        float textX = plain ? 0f : gSize + 6f;
        float maxW = MathF.Max(16f, width - textX);
        var layout = cache.Get(
            textEngine,
            text,
            Simple ? 13f : AgentHandoffTokens.TitleFontSize,
            AgentHandoffTokens.TitleLineHeight,
            FontWeight.Medium,
            ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha),
            maxW,
            singleLine: true);
        layout.Paint(dc, new Point(textX, gCy - layout.Height * 0.5f));
    }
}

/// <summary>
/// Retained DrawingSurface engine for the summary toggle chevron: smoothly rotates 0° -> 180° on a spring.
/// </summary>
internal sealed class AgentHandoffChevronEngine
{
    private AgentHandoffSpringScalar _angle;

    public AgentHandoffChevronEngine(bool expanded)
    {
        _angle.Jump(expanded ? 180.0 : 0.0);
    }

    public bool IsAnimating => _angle.IsAnimating;
    public double AngleDegrees => _angle.Value;

    public void SetExpanded(bool expanded, ArcMotionLevel level, bool animate)
    {
        _angle.AnimateTo(expanded ? 180.0 : 0.0, AgentHandoffMotion.ChevronSpring, animate && level == ArcMotionLevel.Full, restDelta: 0.25);
    }

    public void Snap() => _angle.Jump(_angle.Target);

    public bool Step(double dt) => _angle.Step(dt, restDelta: 0.25, restVelocity: 0.5);

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens, AgentHandoffIconCache icons)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;
        float cx = size.Width * 0.5f;
        float cy = size.Height * 0.5f;
        float rad = (float)(_angle.Value * (Math.PI / 180.0));
        dc.Save();
        dc.Transform(Matrix3x2.CreateRotation(rad, new Vector2(cx, cy)));
        icons.Draw(dc, ArcIcons.ChevronDown, new Rect(0f, 0f, size.Width, size.Height), tokens.TextMuted);
        dc.Restore();
    }
}
