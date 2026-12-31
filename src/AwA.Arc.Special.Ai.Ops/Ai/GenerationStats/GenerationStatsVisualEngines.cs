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
/// Vector icon paths and model mark helpers for <see cref="GenerationStats"/> (zero allocations on paint).
/// </summary>
internal static class GenerationStatsMarkHelper
{
    public static readonly VectorPath QuarterArc16 = BuildQuarterArc16();
    public static readonly VectorPath SpinnerTrack16 = VectorPath.FromEllipse(new Rect(2f, 2f, 12f, 12f));
    public static readonly VectorPath IdleCircle16 = VectorPath.FromEllipse(new Rect(4f, 4f, 8f, 8f));
    public static readonly VectorPath Check16 = BuildCheck16();
    public static readonly VectorPath StoppedSquare24 = BuildStoppedSquare24();
    public static readonly VectorPath CircleAlert24 = BuildCircleAlert24();
    public static readonly VectorPath ChevronDown24 = BuildChevronDown24();
    public static readonly VectorPath CopyIcon24 = BuildCopyIcon24();
    public static readonly VectorPath Check24 = BuildCheck24();

    // Checkmark polyline vertices in 16x16 coordinate space (exact 1:1 with TKCode.Arc GenerationStatsGlyph)
    public static readonly Point CheckP0 = new(3.25f, 8.25f);
    public static readonly Point CheckP1 = new(6.5f, 11.75f);
    public static readonly Point CheckP2 = new(12.75f, 4.75f);
    public static readonly float CheckSeg1Len = Distance(CheckP0, CheckP1);
    public static readonly float CheckSeg2Len = Distance(CheckP1, CheckP2);
    public static readonly float CheckTotalLen = CheckSeg1Len + CheckSeg2Len;

    /// <summary>The monogram letter for a model name: its first letter or digit, upper case (1:1 TKCode.Arc).</summary>
    public static string LetterOf(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        foreach (char c in name)
        {
            if (char.IsLetterOrDigit(c))
            {
                return char.ToUpper(c, CultureInfo.InvariantCulture).ToString();
            }
        }
        return "?";
    }

    public static void PaintMark(
        DrawingContext dc,
        TextEngine textEngine,
        Rect rect,
        GenerationModel? model,
        string modelName,
        ArcDesignTokens tokens,
        Dictionary<(string Letter, float Size), TextLayout> letterCache)
    {
        float size = MathF.Min(rect.Width, rect.Height);
        if (size <= 0.5f) return;
        float ox = rect.X + (rect.Width - size) * 0.5f;
        float oy = rect.Y + (rect.Height - size) * 0.5f;

        if (model?.Mark is { } svg)
        {
            Color tint = model.MarkColor ?? tokens.TextSecondary;
            svg.Draw(dc, new Rect(ox, oy, size, size), new SvgRenderOptions { CurrentColor = tint });
            return;
        }

        dc.FillRoundRect(new RoundRect(new Rect(ox, oy, size, size), size * 0.3f), tokens.SurfaceMuted);

        string letter = LetterOf(modelName);
        var key = (letter, size);
        if (!letterCache.TryGetValue(key, out var layout))
        {
            var style = new TextStyle
            {
                FontFamilies = GenerationStatsTokens.UiFonts,
                FontSize = size * 0.55f,
                FontWeight = FontWeight.SemiBold,
                Color = Color.Black,
            };
            layout = textEngine.CreateLayout(letter, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
            if (letterCache.Count > 32) letterCache.Clear();
            letterCache[key] = layout;
        }

        float lx = ox + (size - layout.Width) * 0.5f;
        float ly = oy + (size - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(lx, ly), new Paint(tokens.TextSecondary));
    }

    private static float Distance(Point a, Point b)
    {
        float dx = b.X - a.X;
        float dy = b.Y - a.Y;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static VectorPath BuildQuarterArc16()
    {
        // Quarter arc centered at (0,0), radius 6, from 12 o'clock (-pi/2) clockwise to 3 o'clock (0)
        var pb = new PathBuilder();
        const int segs = 14;
        for (int i = 0; i <= segs; i++)
        {
            float a = -MathF.PI * 0.5f + (MathF.PI * 0.5f) * (i / (float)segs);
            float x = MathF.Cos(a) * 6f;
            float y = MathF.Sin(a) * 6f;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    private static VectorPath BuildCheck16()
    {
        var pb = new PathBuilder();
        pb.MoveTo(3.25f, 8.25f);
        pb.LineTo(6.5f, 11.75f);
        pb.LineTo(12.75f, 4.75f);
        return pb.ToPath();
    }

    private static VectorPath BuildStoppedSquare24()
    {
        var pb = new PathBuilder();
        pb.AddRoundRect(new RoundRect(new Rect(3f, 3f, 18f, 18f), 2f));
        return pb.ToPath();
    }

    private static VectorPath BuildCircleAlert24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(12f, 8f);
        pb.LineTo(12f, 12f);
        pb.MoveTo(12f, 16f);
        pb.LineTo(12.01f, 16f);
        return pb.ToPath();
    }

    private static VectorPath BuildChevronDown24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(6f, 9f);
        pb.LineTo(12f, 15f);
        pb.LineTo(18f, 9f);
        return pb.ToPath();
    }

    private static VectorPath BuildCopyIcon24()
    {
        var pb = new PathBuilder();
        pb.AddRoundRect(new RoundRect(new Rect(8f, 8f, 14f, 14f), 2f));
        pb.MoveTo(4f, 16f);
        pb.LineTo(4f, 4f);
        pb.LineTo(16f, 4f);
        return pb.ToPath();
    }

    private static VectorPath BuildCheck24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(20f, 6f);
        pb.LineTo(9f, 17f);
        pb.LineTo(4f, 12f);
        return pb.ToPath();
    }
}

/// <summary>
/// Retained status glyph renderer (1:1 port of official <c>TKCode.Arc.GenerationStatsGlyph</c>):
/// 0.8 s linear quarter-arc spinner on 20% track (Waiting muted, Streaming accent; breathing opacity under Reduced;
/// parked under Off), 330 ms self-drawing Done check after 50 ms delay on StandardEase, Lucide square for Stopped,
/// hollow circle for Idle, and CircleAlert for Error.
/// </summary>
internal sealed class GenerationStatsGlyphEngine
{
    private static readonly Stroke s_stroke16 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke24 = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    private GenerationStatus _status = GenerationStatus.Idle;
    private double _spinAngleDeg;
    private double _pulsePhase;
    private double _checkElapsed = 10.0;
    private double _checkProgress = 1.0;
    private bool _checkAnimating;

    public GenerationStatus Status => _status;

    /// <summary>True while the spinner turns (Full motion, Waiting or Streaming).</summary>
    public bool IsSpinning(ArcMotionLevel level)
        => Spins && level == ArcMotionLevel.Full;

    /// <summary>True while the spinner holds still and breathes (Reduced motion, Waiting or Streaming).</summary>
    public bool IsPulsing(ArcMotionLevel level)
        => Spins && level == ArcMotionLevel.Reduced;

    /// <summary>Current check draw progress (0..1; 1 when drawn whole).</summary>
    public double CheckProgress => _checkProgress;

    public double SpinAngleDegrees => _spinAngleDeg;

    private bool Spins => _status is GenerationStatus.Waiting or GenerationStatus.Streaming;

    public bool IsAnimating(ArcMotionLevel level)
        => (Spins && level != ArcMotionLevel.Off) || (_checkAnimating && level == ArcMotionLevel.Full);

    public void SetStatus(GenerationStatus status, bool playCheck, ArcMotionLevel motionLevel)
    {
        bool changed = _status != status;
        _status = status;

        if (status == GenerationStatus.Done && playCheck && motionLevel == ArcMotionLevel.Full)
        {
            _checkElapsed = 0.0;
            _checkProgress = 0.0;
            _checkAnimating = true;
        }
        else if (changed || status != GenerationStatus.Done || motionLevel != ArcMotionLevel.Full)
        {
            _checkProgress = 1.0;
            _checkAnimating = false;
        }
    }

    public void Snap()
    {
        _checkProgress = 1.0;
        _checkAnimating = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (Spins)
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngleDeg = (_spinAngleDeg + dt * (360.0 / GenerationStatsTokens.SpinnerTurnSeconds)) % 360.0;
                dirty = true;
            }
            else if (level == ArcMotionLevel.Reduced)
            {
                _pulsePhase = (_pulsePhase + dt) % GenerationStatsTokens.BusyPulsePeriodSeconds;
                dirty = true;
            }
        }

        if (_checkAnimating)
        {
            if (level != ArcMotionLevel.Full)
            {
                _checkProgress = 1.0;
                _checkAnimating = false;
                dirty = true;
            }
            else
            {
                _checkElapsed += dt;
                double active = _checkElapsed - GenerationStatsTokens.CheckDelaySeconds;
                if (active <= 0.0)
                {
                    _checkProgress = 0.0;
                }
                else
                {
                    double t = Math.Clamp(active / GenerationStatsTokens.CheckDrawSeconds, 0.0, 1.0);
                    _checkProgress = GenerationStatsTokens.StandardEase(t);
                    if (t >= 1.0)
                    {
                        _checkProgress = 1.0;
                        _checkAnimating = false;
                    }
                }
                dirty = true;
            }
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, ArcMotionLevel level, float opacity = 1f)
    {
        if (opacity <= 0.005f) return;
        float size = MathF.Min(bounds.Width, bounds.Height);
        if (size <= 0.5f) return;

        float unit = size / 16f;
        float ox = bounds.X + (bounds.Width - size) * 0.5f;
        float oy = bounds.Y + (bounds.Height - size) * 0.5f;

        dc.Save();
        dc.Translate(ox, oy);
        dc.Transform(Matrix3x2.CreateScale(unit));

        switch (_status)
        {
            case GenerationStatus.Waiting:
                PaintSpinner(dc, tokens.TextMuted, tokens.TextMuted, level, opacity);
                break;

            case GenerationStatus.Streaming:
                PaintSpinner(dc, tokens.TextMuted, tokens.Accent, level, opacity);
                break;

            case GenerationStatus.Done:
                PaintCheck(dc, tokens.Success, (float)Math.Clamp(_checkProgress, 0.0, 1.0), opacity);
                break;

            case GenerationStatus.Error:
                PaintIcon24(dc, GenerationStatsMarkHelper.CircleAlert24, ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * opacity));
                break;

            case GenerationStatus.Stopped:
                PaintIcon24(dc, GenerationStatsMarkHelper.StoppedSquare24, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity));
                break;

            default:
                dc.StrokePath(
                    GenerationStatsMarkHelper.IdleCircle16,
                    ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity),
                    s_stroke16);
                break;
        }

        dc.Restore();
    }

    private void PaintSpinner(DrawingContext dc, Color muted, Color arcColor, ArcMotionLevel level, float opacity)
    {
        Color track = GenerationStatsTokens.ResolveSpinnerTrack(muted);
        track = ArcSpecialAiParts.WithAlpha(track, track.A * opacity);
        dc.StrokePath(GenerationStatsMarkHelper.SpinnerTrack16, track, s_stroke16);

        float arcAlpha = opacity * (level == ArcMotionLevel.Reduced ? GenerationStatsTokens.BusyPulseOpacity(_pulsePhase) : 1f);
        Color effectiveArc = ArcSpecialAiParts.WithAlpha(arcColor, arcColor.A * arcAlpha);

        dc.Save();
        dc.Translate(8f, 8f);
        if (level == ArcMotionLevel.Full)
        {
            dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngleDeg * Math.PI / 180.0)));
        }
        dc.StrokePath(GenerationStatsMarkHelper.QuarterArc16, effectiveArc, s_stroke16);
        dc.Restore();
    }

    private static void PaintCheck(DrawingContext dc, Color success, float progress, float opacity)
    {
        if (progress <= 0.001f) return;
        Color color = ArcSpecialAiParts.WithAlpha(success, success.A * opacity);
        if (progress >= 0.999f)
        {
            dc.StrokePath(GenerationStatsMarkHelper.Check16, color, s_stroke16);
            return;
        }

        float drawn = GenerationStatsMarkHelper.CheckTotalLen * progress;
        var pb = new PathBuilder();
        pb.MoveTo(GenerationStatsMarkHelper.CheckP0.X, GenerationStatsMarkHelper.CheckP0.Y);
        if (drawn <= GenerationStatsMarkHelper.CheckSeg1Len)
        {
            float t = drawn / GenerationStatsMarkHelper.CheckSeg1Len;
            pb.LineTo(
                GenerationStatsMarkHelper.CheckP0.X + (GenerationStatsMarkHelper.CheckP1.X - GenerationStatsMarkHelper.CheckP0.X) * t,
                GenerationStatsMarkHelper.CheckP0.Y + (GenerationStatsMarkHelper.CheckP1.Y - GenerationStatsMarkHelper.CheckP0.Y) * t);
        }
        else
        {
            pb.LineTo(GenerationStatsMarkHelper.CheckP1.X, GenerationStatsMarkHelper.CheckP1.Y);
            float rem = drawn - GenerationStatsMarkHelper.CheckSeg1Len;
            float t = Math.Clamp(rem / GenerationStatsMarkHelper.CheckSeg2Len, 0f, 1f);
            pb.LineTo(
                GenerationStatsMarkHelper.CheckP1.X + (GenerationStatsMarkHelper.CheckP2.X - GenerationStatsMarkHelper.CheckP1.X) * t,
                GenerationStatsMarkHelper.CheckP1.Y + (GenerationStatsMarkHelper.CheckP2.Y - GenerationStatsMarkHelper.CheckP1.Y) * t);
        }
        dc.StrokePath(pb.ToPath(), color, s_stroke16);
    }

    private static void PaintIcon24(DrawingContext dc, VectorPath path24, Color color)
    {
        dc.Save();
        const float scale = 16f / 24f;
        dc.Transform(Matrix3x2.CreateScale(scale));
        dc.StrokePath(path24, color, s_stroke24);
        dc.Restore();
    }
}

/// <summary>
/// Retained header engine rendering the model mark, truncated model name, and crossfading status slot (100 ms fade out,
/// 160 ms fade in rising 2 px on StandardEase, 1:1 with <c>ArcContentSwap</c> Mode=Label). Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class GenerationStatsHeaderEngine
{
    internal bool Tour { get; set; }
    internal bool Stacked { get; set; }
    private readonly GenerationStatsGlyphEngine _currentGlyph = new();
    private readonly GenerationStatsGlyphEngine _previousGlyph = new();
    private readonly Dictionary<(string Letter, float Size), TextLayout> _markLetterCache = new(16);
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, float MaxW), TextLayout> _textCache = new(32);

    private TextEngine? _cachedEngine;
    private GenerationModel? _model;
    private string _modelName = "Model";
    private string? _statusKey;
    private GenerationStatus _currentStatus = GenerationStatus.Idle;
    private string _currentText = "Idle";
    private GenerationStatus _previousStatus = GenerationStatus.Idle;
    private string? _previousText;
    private double _swapElapsed = 1.0;
    private bool _swapping;

    public GenerationStatus CurrentStatus => _currentStatus;
    public string CurrentStatusText => _currentText;
    public GenerationStatsGlyphEngine CurrentGlyph => _currentGlyph;

    public bool IsAnimating(ArcMotionLevel level)
        => (_swapping && level == ArcMotionLevel.Full)
           || _currentGlyph.IsAnimating(level)
           || (_swapping && _previousGlyph.IsAnimating(level));

    public void ResetStatusKey() => _statusKey = null;

    public void Update(
        GenerationModel? model,
        string modelName,
        GenerationStatus status,
        string statusText,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        _model = model;
        _modelName = modelName;

        string key = ((int)status).ToString(CultureInfo.InvariantCulture) + "|" + statusText;
        if (string.Equals(_statusKey, key, StringComparison.Ordinal))
        {
            return;
        }

        bool hadPrevious = _statusKey is not null;
        bool wasDone = hadPrevious && _currentStatus == GenerationStatus.Done;
        bool drawsCheck = status == GenerationStatus.Done && !instant && hadPrevious && !wasDone;

        if (!instant && hadPrevious && motionLevel == ArcMotionLevel.Full)
        {
            _previousStatus = _currentStatus;
            _previousText = _currentText;
            _previousGlyph.SetStatus(_previousStatus, playCheck: false, motionLevel);
            _swapElapsed = 0.0;
            _swapping = true;
        }
        else
        {
            _previousText = null;
            _swapping = false;
            _swapElapsed = 1.0;
        }

        _statusKey = key;
        _currentStatus = status;
        _currentText = statusText;
        _currentGlyph.SetStatus(status, playCheck: drawsCheck, motionLevel);
    }

    public void Snap()
    {
        _swapping = false;
        _previousText = null;
        _currentGlyph.Snap();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = _currentGlyph.Step(dt, level);
        if (_swapping)
        {
            if (level != ArcMotionLevel.Full)
            {
                _swapping = false;
                _previousText = null;
                dirty = true;
            }
            else
            {
                _swapElapsed += dt;
                _ = _previousGlyph.Step(dt, level);
                if (_swapElapsed >= GenerationStatsTokens.SwapInSeconds)
                {
                    _swapping = false;
                    _previousText = null;
                }
                dirty = true;
            }
        }
        return dirty;
    }

    public Size MeasureCardHead(float availW)
        => new(float.IsFinite(availW) && availW > 0f ? availW : 400f, Tour && !Stacked ? 40f : GenerationStatsTokens.HeadHeight);

    public Size MeasureInlineModel(TextEngine engine)
    {
        EnsureEngine(engine);
        var nameLayout = GetTextLayout(engine, _modelName, GenerationStatsTokens.InlineFontSize, FontWeight.Medium, 220f);
        return new Size(MathF.Ceiling(GenerationStatsTokens.InlineMarkSize + 6f + nameLayout.Width), 24f);
    }

    public Size MeasureInlineStatus(TextEngine engine)
    {
        EnsureEngine(engine);
        float statusW = MeasureStatusWidth(engine, _currentText, GenerationStatsTokens.InlineFontSize);
        if (_swapping && _previousText is { } prev)
        {
            statusW = MathF.Max(statusW, MeasureStatusWidth(engine, prev, GenerationStatsTokens.InlineFontSize));
        }
        return new Size(MathF.Ceiling(statusW + 2f), 24f);
    }

    public void PaintCardHead(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        EnsureEngine(engine);
        float cy = Stacked ? 10 : size.Height * 0.5f;

        // 1. Model mark (20x20)
        float markSize = Tour ? 16f : GenerationStatsTokens.MarkSize;
        GenerationStatsMarkHelper.PaintMark(
            dc,
            engine,
            new Rect(0f, cy - markSize * 0.5f, markSize, markSize),
            _model,
            _modelName,
            tokens,
            _markLetterCache);

        if (Tour)
        {
            float x = markSize + (Stacked ? 6 : GenerationStatsTokens.HeadGap);
            float statusWidth = Stacked ? 0 : 28 + MeasureStatusWidth(engine, _currentText, 12);
            float maxName = MathF.Max(18, size.Width - x - statusWidth);
            var title = GetTextLayout(engine, _modelName, 13, FontWeight.Medium, maxName);
            title.Paint(dc, new Point(x, cy - title.Height / 2), new Paint(tokens.Foreground));
            PaintStatusSlot(dc, engine, Stacked ? 0 : x + MathF.Min(maxName, title.Width) + 10, Stacked ? 37 : cy, false, 12, tokens, level);
            return;
        }

        // 2. Right-aligned status slot
        float statusW = MeasureStatusWidth(engine, _currentText, GenerationStatsTokens.StatusFontSize);
        if (_swapping && _previousText is { } prev)
        {
            statusW = MathF.Max(statusW, MeasureStatusWidth(engine, prev, GenerationStatsTokens.StatusFontSize));
        }
        float statusRight = size.Width;
        PaintStatusSlot(dc, engine, statusRight, cy, rightAligned: true, GenerationStatsTokens.StatusFontSize, tokens, level);

        // 3. Model name (left-aligned after mark + 10px gap, ellipsis truncated before status - 12px gap)
        float nameX = markSize + GenerationStatsTokens.HeadGap;
        float nameMaxW = MathF.Max(20f, statusRight - statusW - 12f - nameX);
        var nameLayout = GetTextLayout(engine, _modelName, GenerationStatsTokens.ModelFontSize, FontWeight.Medium, nameMaxW);
        float nameY = cy - nameLayout.Height * 0.5f;
        nameLayout.Paint(dc, new Point(nameX, nameY), new Paint(tokens.Foreground));
    }

    public void PaintInlineModel(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens)
    {
        EnsureEngine(engine);
        float cy = size.Height * 0.5f;
        float markSize = GenerationStatsTokens.InlineMarkSize;
        GenerationStatsMarkHelper.PaintMark(
            dc,
            engine,
            new Rect(0f, cy - markSize * 0.5f, markSize, markSize),
            _model,
            _modelName,
            tokens,
            _markLetterCache);

        float nameX = markSize + 6f;
        float maxW = MathF.Max(16f, size.Width - nameX);
        var nameLayout = GetTextLayout(engine, _modelName, GenerationStatsTokens.InlineFontSize, FontWeight.Medium, maxW);
        nameLayout.Paint(dc, new Point(nameX, cy - nameLayout.Height * 0.5f), new Paint(tokens.Foreground));
    }

    public void PaintInlineStatus(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        EnsureEngine(engine);
        PaintStatusSlot(dc, engine, 0f, size.Height * 0.5f, rightAligned: false, GenerationStatsTokens.InlineFontSize, tokens, level);
    }

    private void PaintStatusSlot(
        DrawingContext dc,
        TextEngine engine,
        float anchorX,
        float cy,
        bool rightAligned,
        float fontSize,
        ArcDesignTokens tokens,
        ArcMotionLevel level)
    {
        if (_swapping && _previousText is { } prevText && _swapElapsed < GenerationStatsTokens.SwapOutSeconds)
        {
            float outT = (float)Math.Clamp(_swapElapsed / GenerationStatsTokens.SwapOutSeconds, 0.0, 1.0);
            float outOpacity = 1f - outT;
            PaintStatusRun(dc, engine, anchorX, cy, rightAligned, fontSize, _previousStatus, prevText, _previousGlyph, tokens, level, outOpacity);
        }

        float inOpacity = 1f;
        float yOffset = 0f;
        if (_swapping)
        {
            double inT = Math.Clamp(_swapElapsed / GenerationStatsTokens.SwapInSeconds, 0.0, 1.0);
            double eased = GenerationStatsTokens.StandardEase(inT);
            inOpacity = (float)eased;
            yOffset = GenerationStatsTokens.SwapRisePx * (1f - (float)eased);
        }

        PaintStatusRun(dc, engine, anchorX, cy + yOffset, rightAligned, fontSize, _currentStatus, _currentText, _currentGlyph, tokens, level, inOpacity);
    }

    private void PaintStatusRun(
        DrawingContext dc,
        TextEngine engine,
        float anchorX,
        float cy,
        bool rightAligned,
        float fontSize,
        GenerationStatus status,
        string text,
        GenerationStatsGlyphEngine glyph,
        ArcDesignTokens tokens,
        ArcMotionLevel level,
        float opacity)
    {
        if (opacity <= 0.005f) return;

        var layout = GetTextLayout(engine, text, fontSize, FontWeight.Normal, float.PositiveInfinity);
        float glyphSize = GenerationStatsTokens.StatusGlyphSize;
        float totalW = glyphSize + GenerationStatsTokens.StatusGap + layout.Width;
        float startX = rightAligned ? anchorX - totalW : anchorX;

        if (Tour)
        {
            Color tint = status switch
            {
                GenerationStatus.Done => tokens.Success,
                GenerationStatus.Error => tokens.Danger,
                GenerationStatus.Streaming => tokens.Accent,
                _ => tokens.TextSecondary,
            };
            var outline = new RoundRect(new Rect(startX + .5f, cy - 10.5f, totalW + 17, 21), 11);
            dc.FillRoundRect(outline, ArcSpecialAiParts.WithAlpha(tint, .064f * opacity));
            dc.StrokeRoundRect(outline, ArcSpecialAiParts.WithAlpha(tint, .13f * opacity), new Stroke(1));
            glyph.Paint(dc, new Rect(startX + 9, cy - 7, 14, 14), tokens, level, opacity);
            layout.Paint(dc, new Point(startX + 29, cy - layout.Height / 2), new Paint(ArcSpecialAiParts.WithAlpha(tint, tint.A * opacity)));
            return;
        }
        glyph.Paint(dc, new Rect(startX, cy - glyphSize * 0.5f, glyphSize, glyphSize), tokens, level, opacity);

        Color baseFg = status == GenerationStatus.Error ? tokens.Danger : tokens.TextSecondary;
        Color fg = ArcSpecialAiParts.WithAlpha(baseFg, baseFg.A * opacity);
        layout.Paint(dc, new Point(startX + glyphSize + GenerationStatsTokens.StatusGap, cy - layout.Height * 0.5f), new Paint(fg));
    }

    private float MeasureStatusWidth(TextEngine engine, string text, float fontSize)
    {
        var layout = GetTextLayout(engine, text, fontSize, FontWeight.Normal, float.PositiveInfinity);
        return GenerationStatsTokens.StatusGlyphSize + GenerationStatsTokens.StatusGap + layout.Width;
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _markLetterCache.Clear();
            _textCache.Clear();
        }
    }

    private TextLayout GetTextLayout(TextEngine engine, string text, float fontSize, FontWeight weight, float maxWidth)
    {
        float quantW = float.IsFinite(maxWidth) ? MathF.Floor(maxWidth) : -1f;
        var key = (text, fontSize, weight, quantW);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = GenerationStatsTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = float.IsFinite(maxWidth) ? "…" : null,
        };
        var layout = engine.CreateLayout(text, para, float.IsFinite(maxWidth) ? maxWidth : float.PositiveInfinity);
        if (_textCache.Count > 64) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Retained speed sparkline renderer (1:1 port of official <c>TKCode.Arc.GenerationStatsSparkline</c>):
/// smoothed readings oldest-first across the full width, scaled to <c>Math.Max(1, max) * 1.1</c>, 1.5 px padding,
/// 1.5 px round-cap/join line over a 12% alpha area fill. Caches <see cref="VectorPath"/> across frames and rebuilds
/// only when samples or dimensions change.
/// </summary>
internal sealed class GenerationStatsSparklineEngine
{
    internal bool Tour { get; set; }
    private static readonly Stroke s_stroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private readonly List<double> _samples = new(GenerationStatsFormat.MaxSpeedSamples);
    private VectorPath? _linePath;
    private VectorPath? _areaPath;
    private Size _builtFor;

    public IReadOnlyList<double> Samples => _samples;

    /// <summary>Replaces the samples (diffed first). Returns true if the series changed.</summary>
    public bool SetSamples(IReadOnlyList<double>? samples)
    {
        if (samples is null || samples.Count == 0)
        {
            if (_samples.Count == 0) return false;
            _samples.Clear();
            _linePath = null;
            _areaPath = null;
            return true;
        }

        if (samples.Count == _samples.Count)
        {
            bool same = true;
            for (int i = 0; i < samples.Count; i++)
            {
                if (samples[i] != _samples[i])
                {
                    same = false;
                    break;
                }
            }
            if (same) return false;
        }

        _samples.Clear();
        for (int i = 0; i < samples.Count; i++)
        {
            _samples.Add(samples[i]);
        }
        _linePath = null;
        _areaPath = null;
        return true;
    }

    public void Paint(DrawingContext dc, Size size, Color strokeColor)
    {
        if (_samples.Count < 2 || size.Width <= 2f || size.Height <= 2f)
        {
            return;
        }

        if (_linePath is null || _areaPath is null || _builtFor != size)
        {
            BuildPaths(size);
        }

        if (Tour)
        {
            dc.FillRect(new Rect(2.5f, size.Height - 3, size.Width - 5, 1), ArcSpecialAiParts.WithAlpha(strokeColor, .08f));
            dc.FillCircle(_lastPoint, 2, strokeColor);
        }
        else dc.FillPath(_areaPath!, GenerationStatsTokens.ResolveSparklineFill(strokeColor));
        dc.StrokePath(_linePath!, strokeColor, s_stroke);
    }

    private Point _lastPoint;

    private void BuildPaths(Size size)
    {
        _builtFor = size;
        double peak = 1.0;
        for (int i = 0; i < _samples.Count; i++)
        {
            if (_samples[i] > peak) peak = _samples[i];
        }
        double max = peak * 1.1;

        float pad = Tour ? 2.5f : 1.5f;
        float w = size.Width - 2f * pad;
        float h = size.Height - 2f * pad;
        int last = _samples.Count - 1;

        var linePb = new PathBuilder();
        var areaPb = new PathBuilder();
        areaPb.MoveTo(pad, size.Height - pad);

        for (int i = 0; i < _samples.Count; i++)
        {
            float x = pad + w * i / (Tour ? Math.Max(23, last) : last);
            float norm = (float)Math.Clamp(_samples[i] / max, 0.0, 1.0);
            float y = pad + h - h * norm;
            if (i == last) _lastPoint = new Point(x, y);
            if (i == 0) linePb.MoveTo(x, y);
            else linePb.LineTo(x, y);
            areaPb.LineTo(x, y);
        }

        areaPb.LineTo(size.Width - pad, size.Height - pad);
        areaPb.Close();

        _linePath = linePb.ToPath();
        _areaPath = areaPb.ToPath();
    }
}

/// <summary>
/// Retained cell hairlines renderer (1:1 port of <c>TKCode.Arc.GenerationStatsCellLines</c>):
/// three upright 1 px lines inset 12 px from edges in wide 1×4 mode; a cross in narrow 2×2 grid mode.
/// </summary>
internal sealed class GenerationStatsCellLinesEngine
{
    public bool IsGrid { get; set; }

    public void Paint(DrawingContext dc, Size size, Color lineColor)
    {
        float w = size.Width;
        float h = size.Height;
        if (w <= 2f || h <= 2f) return;

        float inset = GenerationStatsTokens.CellLineInset;
        if (IsGrid)
        {
            float x = MathF.Round(w * 0.5f);
            float y = MathF.Round(h * 0.5f);
            float topSeg = MathF.Max(0f, y - inset * 2f);
            if (topSeg > 0.5f)
            {
                dc.FillRect(new Rect(x, inset, 1f, topSeg), lineColor);
            }
            float botSeg = MathF.Max(0f, h - y - inset * 2f);
            if (botSeg > 0.5f)
            {
                dc.FillRect(new Rect(x, y + inset, 1f, botSeg), lineColor);
            }
            float horizW = MathF.Max(0f, w - inset * 2f);
            if (horizW > 0.5f)
            {
                dc.FillRect(new Rect(inset, y, horizW, 1f), lineColor);
            }
            return;
        }

        float segH = MathF.Max(0f, h - inset * 2f);
        if (segH <= 0.5f) return;
        for (int i = 1; i < 4; i++)
        {
            float x = MathF.Round(w * i / 4f);
            dc.FillRect(new Rect(x, inset, 1f, segH), lineColor);
        }
    }
}

/// <summary>
/// Retained latency bar renderer (1:1 port of <c>TKCode.Arc.GenerationStatsLatencyBar</c>):
/// 8 px rounded pill track (<c>SurfaceMuted</c>), First token pill (<c>Series2</c>), 2 px gap, and Generation pill
/// (<c>Accent</c>), each clamped to at least <c>h</c> width when present.
/// </summary>
internal sealed class GenerationStatsLatencyBarEngine
{
    private double? _firstMs;
    private double? _totalMs;

    /// <summary>The share of the bar the wait for the first token takes (0..1), or null without times.</summary>
    public double? FirstShare => _totalMs is > 0.0 && _firstMs is { } f ? Math.Clamp(f / _totalMs.Value, 0.0, 1.0) : null;

    public bool SetTimes(double? firstMs, double? totalMs)
    {
        if (_firstMs == firstMs && _totalMs == totalMs)
        {
            return false;
        }
        _firstMs = firstMs;
        _totalMs = totalMs;
        return true;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 1f || h <= 1f) return;

        float r = h * 0.5f;
        dc.FillRoundRect(new RoundRect(bounds, r), tokens.SurfaceMuted);

        if (FirstShare is not { } share)
        {
            return;
        }

        const float gap = 2f;
        float firstWidth = (float)(w * share);
        if (firstWidth > 0.5f)
        {
            float segW = MathF.Min(w, MathF.Max(h, firstWidth));
            dc.FillRoundRect(new RoundRect(new Rect(bounds.X, bounds.Y, segW, h), r), tokens.Series2);
        }

        float rest = w - firstWidth - (firstWidth > 0.5f ? gap : 0f);
        if (rest > 0.5f && share < 1.0)
        {
            float segW = MathF.Min(w, MathF.Max(h, rest));
            dc.FillRoundRect(new RoundRect(new Rect(bounds.X + w - segW, bounds.Y, segW, h), r), tokens.Accent);
        }
    }
}

/// <summary>
/// One row of the breakdown's token table (1:1 port of <c>TKCode.Arc.GenerationStatsTableRow</c>):
/// name, tokens, rate, and cost in fixed, right-aligned, tabular columns.
/// </summary>
internal sealed class GenerationStatsTableRow
{
    public string Label { get; set; } = string.Empty;
    public string Tokens { get; set; } = string.Empty;
    public string Rate { get; set; } = string.Empty;
    public string Cost { get; set; } = string.Empty;
    public string AccessibleName { get; set; } = string.Empty;
    public bool IsHeader { get; set; }
    public bool IsTotal { get; set; }
    public bool ShowsRate { get; set; } = true;

    public void SetKind(bool header, bool total, bool showsRate)
    {
        IsHeader = header;
        IsTotal = total;
        ShowsRate = showsRate;
    }
}

/// <summary>
/// Retained breakdown renderer drawing the Latency section (heading + pill bar + legend) and the 6-row Token usage
/// table with fixed right-aligned tabular columns (72 px / 92 px / 76 px; Rate hidden without pricing or below 440 px).
/// Updates live during streaming with ZERO per-frame DOM rebuilds.
/// </summary>
internal sealed class GenerationStatsBreakdownEngine
{
    internal bool Tour { get; set; }
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly GenerationStatsLatencyBarEngine _latencyBar = new();
    private readonly GenerationStatsTableRow[] _rows = new GenerationStatsTableRow[6];
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxW), TextLayout> _textCache = new(64);
    private TextEngine? _cachedEngine;

    private string _latencyHeading = "Latency";
    private string _latencyFirstText = "First token –";
    private string _latencyGenerationText = "Generation –";
    private string _latencyTotalText = "Total –";
    private string _tableCaption = "Token usage";

    public GenerationStatsBreakdownEngine()
    {
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i] = new GenerationStatsTableRow();
            _rows[i].SetKind(header: i == 0, total: i == _rows.Length - 1, showsRate: true);
        }
    }

    public GenerationStatsLatencyBarEngine LatencyBar => _latencyBar;
    public IReadOnlyList<GenerationStatsTableRow> TableRows => _rows;
    public string LatencyFirstText => _latencyFirstText;
    public string LatencyGenerationText => _latencyGenerationText;
    public string LatencyTotalText => _latencyTotalText;

    public void UpdateLatency(
        GenerationStatsLabels labels,
        double? ttftMs,
        bool ttftLive,
        double? totalMs)
    {
        double? generation = ttftMs is { } f && totalMs is { } t && !ttftLive ? Math.Max(0.0, t - f) : null;
        string Fmt(double? ms) => ms is { } v ? GenerationStatsFormat.LatencyText(v) : labels.NoValue;

        _latencyHeading = labels.Latency;
        _latencyFirstText = labels.LatencyFirstToken + " " + Fmt(ttftMs);
        _latencyGenerationText = labels.Generation + " " + Fmt(generation);
        _latencyTotalText = labels.Total + " " + Fmt(totalMs);
        _latencyBar.SetTimes(ttftMs, ttftLive ? ttftMs : totalMs);
    }

    private bool _hideReasoning;

    public void UpdateTable(
        GenerationStatsLabels labels,
        GenerationUsage usage,
        GenerationPricing? pricing,
        double? totalCostUsd,
        bool isCompact)
    {
        _tableCaption = labels.TokenUsage;
        var costs = GenerationStatsFormat.CostRows(usage, pricing, usage.CostUsd);
        bool showsRate = pricing is not null && !isCompact;
        _hideReasoning = Tour && usage.ReasoningTokens is null;
        long? cached = usage.CachedTokens;
        long? uncached = usage.InputTokens is { } all ? Math.Max(0L, all - (cached ?? 0L)) : null;

        string Tok(long? n) => n is { } v ? GenerationStatsFormat.TokensText(v) : labels.NoValue;
        string Cost(double? c) => c is { } v ? GenerationStatsFormat.CostText(v, labels.Currency) : labels.NoValue;
        string Rate(double? r) => r is { } v ? labels.Rate(GenerationStatsFormat.PriceText(v, labels.Currency)) : labels.NoValue;
        string? Spoken(double? r) => r is { } v ? labels.RateSpoken(GenerationStatsFormat.PriceText(v, labels.Currency)) : null;

        double? cachedRate = pricing is null ? null : pricing.CachedInput ?? pricing.Input;

        SetRow(0, labels.TypeColumn, labels.TokensColumn, labels.RateColumn, labels.CostColumn, null);
        SetRow(1, labels.InputRow, Tok(uncached), Rate(pricing?.Input), Cost(costs.Input), Spoken(pricing?.Input));
        SetRow(2, labels.CachedRow, Tok(cached), Rate(cachedRate), Cost(costs.Cached), Spoken(cachedRate));
        SetRow(3, labels.OutputRow, Tok(usage.OutputTokens), Rate(pricing?.Output), Cost(costs.Output), Spoken(pricing?.Output));
        SetRow(4, labels.ReasoningRow, Tok(usage.ReasoningTokens), Rate(pricing?.Output), Cost(costs.Reasoning), Spoken(pricing?.Output));
        SetRow(5, labels.Total, Tok(GenerationStatsFormat.TotalTokens(usage)), string.Empty, Cost(totalCostUsd), null);

        void SetRow(int index, string label, string tokens, string rate, string cost, string? spokenRate)
        {
            var row = _rows[index];
            row.SetKind(header: index == 0, total: index == _rows.Length - 1, showsRate);
            row.Label = label;
            row.Tokens = tokens;
            row.Rate = rate;
            row.Cost = cost;
            row.AccessibleName = index == 0
                ? labels.TokenUsage
                : $"{label}: {labels.TokensColumn} {tokens}"
                  + (showsRate && spokenRate is not null ? $", {labels.RateColumn} {spokenRate}" : string.Empty)
                  + $", {labels.CostColumn} {cost}";
        }
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureEngine(engine);
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 520f;
        float legendH = MeasureLegendHeight(engine, w);
        if (Tour) return new Size(w, 14 + legendH + 14 + (_hideReasoning ? 5 : 6) * 32);
        // Latency block: heading (16) + 8 + bar (8) + 8 + legendH
        float latencyH = 16f + 8f + GenerationStatsTokens.LatencyBarHeight + 8f + legendH;
        // Table block: caption (16) + 4 + 6 rows * 30
        float tableH = 16f + 4f + _rows.Length * GenerationStatsTokens.TableRowHeight;
        return new Size(w, latencyH + GenerationStatsTokens.SectionGap + tableH);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens)
    {
        EnsureEngine(engine);
        float w = size.Width;
        if (w <= 10f) return;

        float y = 0f;

        if (!Tour)
        {
            // 1. Latency heading
            var latHeading = GetTextLayout(engine, _latencyHeading, GenerationStatsTokens.BreakdownHeadingFontSize, FontWeight.Medium, tabular: false, w);
            latHeading.Paint(dc, new Point(0f, y), new Paint(tokens.TextMuted));
            y += 16f + 8f;

            // 2. Latency bar (8px tall)
            _latencyBar.Paint(dc, new Rect(0f, y, w, GenerationStatsTokens.LatencyBarHeight), tokens);
            y += GenerationStatsTokens.LatencyBarHeight + 8f;
        }
        else
        {
            _latencyBar.Paint(dc, new Rect(0, 0, w, 6), tokens);
            y = 14;
        }

        // 3. Latency legend (wrapping with 16px horizontal gap, 4px line gap)
        y += PaintLegend(dc, engine, 0f, y, w, tokens);
        y += GenerationStatsTokens.SectionGap;

        if (!Tour)
        {
            // 4. Token usage table caption
            var capLayout = GetTextLayout(engine, _tableCaption, GenerationStatsTokens.BreakdownHeadingFontSize, FontWeight.Medium, tabular: false, w);
            capLayout.Paint(dc, new Point(0f, y), new Paint(tokens.TextMuted));
            y += 16f + 4f;
        }

        // 5. Six table rows
        float rowH = Tour ? 32 : GenerationStatsTokens.TableRowHeight;
        float costW = GenerationStatsTokens.TableCostWidth;
        float rateW = Tour ? 77 : GenerationStatsTokens.TableRateWidth;
        float tokW = GenerationStatsTokens.TableTokensWidth;

        for (int i = 0; i < _rows.Length; i++)
        {
            var row = _rows[i];
            if (_hideReasoning && i == 4) continue;
            float rowTop = y + (_hideReasoning && i == 5 ? 4 : i) * rowH;
            float rowCy = rowTop + rowH * 0.5f;

            if (row.IsHeader)
            {
                dc.FillRect(new Rect(0f, rowTop + rowH - 1f, w, 1f), tokens.BorderSubtle);
            }
            else if (row.IsTotal)
            {
                dc.FillRect(new Rect(0f, rowTop, w, 1f), tokens.BorderSubtle);
            }

            float fontSize = row.IsHeader ? GenerationStatsTokens.BreakdownHeadingFontSize : GenerationStatsTokens.BreakdownFontSize;
            FontWeight weight = row.IsHeader || row.IsTotal ? FontWeight.Medium : FontWeight.Normal;
            Color labelColor = row.IsHeader ? tokens.TextMuted : (row.IsTotal ? tokens.Foreground : tokens.TextSecondary);
            Color numColor = row.IsHeader ? tokens.TextMuted : tokens.Foreground;

            float rightCursor = w;

            // Cost column (rightmost)
            PaintRightAligned(dc, engine, row.Cost, rightCursor - costW, costW, rowCy, fontSize, weight, numColor);
            rightCursor -= costW;

            // Rate column (optional)
            if (row.ShowsRate)
            {
                PaintRightAligned(dc, engine, row.Rate, rightCursor - rateW, rateW, rowCy, fontSize, weight, numColor);
                rightCursor -= rateW;
            }

            // Tokens column
            PaintRightAligned(dc, engine, row.Tokens, rightCursor - tokW, tokW, rowCy, fontSize, weight, numColor);
            rightCursor -= tokW;

            // Label column (left-aligned, truncated)
            float labelAvail = MathF.Max(24f, rightCursor - 8f);
            var labelLayout = GetTextLayout(engine, row.Label, fontSize, weight, tabular: false, labelAvail);
            labelLayout.Paint(dc, new Point(0f, rowCy - labelLayout.Height * 0.5f), new Paint(labelColor));
        }
    }

    private float MeasureLegendHeight(TextEngine engine, float maxWidth)
    {
        float x = 0f;
        float lineH = 18f;
        int lines = 1;

        Span<float> widths =
        [
            8f + 6f + GetTextLayout(engine, _latencyFirstText, GenerationStatsTokens.BreakdownFontSize, FontWeight.Normal, true, float.PositiveInfinity).Width,
            8f + 6f + GetTextLayout(engine, _latencyGenerationText, GenerationStatsTokens.BreakdownFontSize, FontWeight.Normal, true, float.PositiveInfinity).Width,
            GetTextLayout(engine, _latencyTotalText, GenerationStatsTokens.BreakdownFontSize, FontWeight.Medium, true, float.PositiveInfinity).Width,
        ];

        for (int i = 0; i < widths.Length; i++)
        {
            float itemW = widths[i];
            if (x > 0f && x + itemW > maxWidth)
            {
                lines++;
                x = 0f;
            }
            x += itemW + 16f;
        }

        return lines * lineH + Math.Max(0, lines - 1) * 4f;
    }

    private float PaintLegend(DrawingContext dc, TextEngine engine, float startX, float startY, float maxWidth, ArcDesignTokens tokens)
    {
        float lineH = 18f;
        float x = startX;
        float y = startY;

        var firstLayout = GetTextLayout(engine, _latencyFirstText, GenerationStatsTokens.BreakdownFontSize, FontWeight.Normal, true, float.PositiveInfinity);
        var genLayout = GetTextLayout(engine, _latencyGenerationText, GenerationStatsTokens.BreakdownFontSize, FontWeight.Normal, true, float.PositiveInfinity);
        var totalLayout = GetTextLayout(engine, _latencyTotalText, GenerationStatsTokens.BreakdownFontSize, FontWeight.Medium, true, float.PositiveInfinity);

        DrawLegendItem(dc, ref x, ref y, startX, maxWidth, lineH, tokens.Series2, firstLayout, tokens.TextSecondary);
        DrawLegendItem(dc, ref x, ref y, startX, maxWidth, lineH, tokens.Accent, genLayout, tokens.TextSecondary);
        DrawLegendItem(dc, ref x, ref y, startX, maxWidth, lineH, null, totalLayout, tokens.TextSecondary);

        return (y - startY) + lineH;
    }

    private static void DrawLegendItem(
        DrawingContext dc,
        ref float x,
        ref float y,
        float startX,
        float maxWidth,
        float lineH,
        Color? dotColor,
        TextLayout layout,
        Color textColor)
    {
        float dotExtra = dotColor.HasValue ? 14f : 0f;
        float itemW = dotExtra + layout.Width;
        if (x > startX && x - startX + itemW > maxWidth)
        {
            x = startX;
            y += lineH + 4f;
        }
        float cy = y + lineH * 0.5f;
        if (dotColor is { } dot)
        {
            dc.FillCircle(new Point(x + 4f, cy), 4f, dot);
        }
        layout.Paint(dc, new Point(x + dotExtra, cy - layout.Height * 0.5f), new Paint(textColor));
        x += itemW + 16f;
    }

    private void PaintRightAligned(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float colX,
        float colW,
        float cy,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        if (string.IsNullOrEmpty(text)) return;
        var layout = GetTextLayout(engine, text, fontSize, weight, tabular: true, float.PositiveInfinity);
        float lx = colX + colW - layout.Width;
        layout.Paint(dc, new Point(lx, cy - layout.Height * 0.5f), new Paint(color));
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetTextLayout(TextEngine engine, string text, float fontSize, FontWeight weight, bool tabular, float maxWidth)
    {
        float quantW = float.IsFinite(maxWidth) ? MathF.Floor(maxWidth) : -1f;
        var key = (text, fontSize, weight, tabular, quantW);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = GenerationStatsTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = float.IsFinite(maxWidth) ? "…" : null,
        };
        var layout = engine.CreateLayout(text, para, float.IsFinite(maxWidth) ? maxWidth : float.PositiveInfinity);
        if (_textCache.Count > 128) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Retained Details button interior renderer: label ("Details", hidden when compact) + chevron rotating smoothly
/// <c>0° ↔ 180°</c> via the 0.26 s critically damped settle spring. Zero DOM rebuilds on expand/collapse or hover.
/// </summary>
internal sealed class GenerationStatsDetailsButtonEngine
{
    internal bool Tour { get; set; }
    private static readonly Stroke s_chevronStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    private double _angleDeg;
    private double _angleVel;
    private bool _expanded;
    private bool _compact;
    private string _text = "Details";
    private TextEngine? _cachedEngine;
    private string? _cachedText;
    private TextLayout? _cachedLayout;

    public bool IsExpanded => _expanded;
    public bool IsCompact => _compact;
    public string Text => _text;
    public bool IsHovered { get; set; }
    public bool IsAnimating => Math.Abs(_angleDeg - (_expanded ? 180.0 : 0.0)) > 0.1 || Math.Abs(_angleVel) > 0.5;

    public bool Update(string text, bool expanded, bool compact, ArcMotionLevel motionLevel, bool instant)
    {
        bool changed = !string.Equals(_text, text, StringComparison.Ordinal) || _expanded != expanded || _compact != compact;
        _text = text;
        _expanded = expanded;
        _compact = compact;
        if (instant || motionLevel != ArcMotionLevel.Full)
        {
            _angleDeg = expanded ? 180.0 : 0.0;
            _angleVel = 0.0;
        }
        return changed;
    }

    public void Snap()
    {
        _angleDeg = _expanded ? 180.0 : 0.0;
        _angleVel = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        double target = _expanded ? 180.0 : 0.0;
        if (motionLevel != ArcMotionLevel.Full)
        {
            bool changed = Math.Abs(_angleDeg - target) > 0.01;
            _angleDeg = target;
            _angleVel = 0.0;
            return changed;
        }
        return GenerationStatsTokens.StepCriticallyDamped(ref _angleDeg, ref _angleVel, target, dt);
    }

    public Size Measure(TextEngine engine)
    {
        if (Tour) return new Size(_compact ? 32 : MathF.Max(90, MathF.Ceiling(GetLayout(engine).Width) + 46), 32);
        if (_compact)
        {
            return new Size(GenerationStatsTokens.ActionHeight, GenerationStatsTokens.ActionHeight);
        }
        var layout = GetLayout(engine);
        float w = GenerationStatsTokens.ActionPadX * 2f + layout.Width + 4f + 14f;
        return new Size(MathF.Max(GenerationStatsTokens.ActionHeight, MathF.Ceiling(w)), GenerationStatsTokens.ActionHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens)
    {
        float cy = size.Height * 0.5f;
        if (IsHovered)
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, size.Width, size.Height), size.Height * 0.5f), GenerationStatsTokens.ResolveActionHoverFill(tokens));
        }

        Color textColor = IsHovered ? tokens.Foreground : tokens.TextSecondary;
        Color chevColor = IsHovered ? tokens.Foreground : tokens.TextMuted;

        if (_compact)
        {
            PaintChevron(dc, size.Width * 0.5f, cy, 16f, chevColor);
            return;
        }

        var layout = GetLayout(engine);
        float contentW = layout.Width + (Tour ? 24 : 18);
        float startX = (size.Width - contentW) * 0.5f + (Tour ? 1 : 0);
        layout.Paint(dc, new Point(startX, cy - layout.Height * 0.5f), new Paint(textColor));
        PaintChevron(dc, startX + layout.Width + (Tour ? 16 : 11), cy, Tour ? 16 : 14, chevColor);
    }

    private void PaintChevron(DrawingContext dc, float cx, float cy, float iconSize, Color color)
    {
        dc.Save();
        dc.Translate(cx, cy);
        dc.Transform(Matrix3x2.CreateRotation((float)(_angleDeg * Math.PI / 180.0)));
        float scale = iconSize / 24f;
        dc.Transform(Matrix3x2.CreateScale(scale));
        dc.Translate(-12f, -12f);
        dc.StrokePath(GenerationStatsMarkHelper.ChevronDown24, color, s_chevronStroke);
        dc.Restore();
    }

    private TextLayout GetLayout(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine) && string.Equals(_cachedText, _text, StringComparison.Ordinal) && _cachedLayout is not null)
        {
            return _cachedLayout;
        }
        _cachedEngine = engine;
        _cachedText = _text;
        var style = new TextStyle
        {
            FontFamilies = GenerationStatsTokens.UiFonts,
            FontSize = Tour ? 13f : 12f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        _cachedLayout = engine.CreateLayout(_text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        return _cachedLayout;
    }
}

/// <summary>
/// Retained copy-button icon renderer (Copy glyph transitioning to Success checkmark for 1.6 s after click).
/// </summary>
internal sealed class GenerationStatsCopyIconEngine
{
    private static readonly Stroke s_stroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    private double _copiedRemaining;
    public bool IsHovered { get; set; }
    public bool IsCopied => _copiedRemaining > 0.0;

    public void TriggerCopied() => _copiedRemaining = GenerationStatsTokens.CopiedFeedbackSeconds;

    public bool Step(double dt)
    {
        if (_copiedRemaining <= 0.0) return false;
        _copiedRemaining = Math.Max(0.0, _copiedRemaining - dt);
        return true;
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens)
    {
        if (IsHovered)
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, size.Width, size.Height), size.Height * 0.5f), GenerationStatsTokens.ResolveActionHoverFill(tokens));
        }

        Color color = IsCopied ? tokens.Success : (IsHovered ? tokens.Foreground : tokens.TextMuted);
        var path = IsCopied ? GenerationStatsMarkHelper.Check24 : GenerationStatsMarkHelper.CopyIcon24;

        dc.Save();
        dc.Translate(size.Width * 0.5f, size.Height * 0.5f);
        const float scale = 14f / 24f;
        dc.Transform(Matrix3x2.CreateScale(scale));
        dc.Translate(-12f, -12f);
        dc.StrokePath(path, color, s_stroke);
        dc.Restore();
    }
}
