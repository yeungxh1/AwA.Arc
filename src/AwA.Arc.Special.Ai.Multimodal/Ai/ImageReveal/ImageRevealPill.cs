using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation floating progress pill renderer for <see cref="ImageReveal"/>, matching official
/// <c>TKCode.Arc.ImageRevealPill</c> + <c>SpringSizeDecorator (Quick)</c> + <c>ArcContentSwap (Crossfade, 60ms delay)</c>
/// + <c>ArcSpinner</c> / <c>ArcRing</c> / <c>ArcGlyph(Check)</c> 1:1 on the retained <see cref="DrawingSurface"/>.
/// </summary>
internal sealed class ImageRevealPill
{
    private const double CrossfadeExitSeconds = 0.10;
    private const double CrossfadeEnterDelay = 0.06;
    private const double CrossfadeEnterSeconds = 0.16;
    private const double SpinnerPeriodSeconds = 0.9;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly double s_widthSettle = ArcMotionPresets.Quick.EstimateSettle(0.05, 0.2).TotalSeconds;
    private static readonly Stroke s_borderStroke = new(1f);
    private static readonly Stroke s_ringStroke = new(ImageRevealToken.RingThickness, StrokeCap.Round);
    private static readonly Stroke s_checkStroke = new(1.8f, StrokeCap.Round, StrokeJoin.Round);

    private Dictionary<LayoutKey, TextLayout>? _layouts;
    private PathBuilder? _indicatorBuilder;
    private PathBuilder? _trackBuilder;

    private VectorPath BuildTrackEllipse(float cx, float cy, float r)
    {
        var pb = _trackBuilder ??= new PathBuilder();
        pb.Clear();
        pb.AddEllipse(new Rect(cx - r, cy - r, r * 2f, r * 2f));
        return pb.ToPathShared();
    }
    private TextEngine? _textEngine;

    private double _clock;
    private ArcMotionLevel _level = ArcMotionLevel.Full;

    // Crossfading status label state
    private string? _currentLabel;
    private string? _exitingLabel;
    private bool _labelInitialized;
    private double _swapStart = double.NegativeInfinity;

    // Bounce-free Quick spring for pill width
    private double _widthCurrent;
    private double _widthTarget;
    private double _widthOffset;
    private double _widthVelocity;
    private double _widthBlendStart = double.NegativeInfinity;
    private bool _widthSpringing;
    private bool _hasWidth;

    private readonly record struct LayoutKey(string Text, int SizeDeci, bool MediumWeight, bool Tabular);

    /// <summary>True while the pill counts steps (read-only progress bar); false for the queued or done chip.</summary>
    public bool IsProgress { get; set; }

    /// <summary>The step shown.</summary>
    public int Value { get; set; }

    /// <summary>The total steps.</summary>
    public int Maximum { get; set; }

    /// <summary>True while label crossfade or width spring still wants animation frames.</summary>
    public bool WantsFrames
    {
        get
        {
            if (_level == ArcMotionLevel.Off) return false;
            if (_exitingLabel is not null || (_clock - _swapStart < CrossfadeEnterDelay + CrossfadeEnterSeconds))
            {
                return true;
            }
            return _widthSpringing;
        }
    }

    public void ConfigureLabel(string? label, ArcMotionLevel level)
    {
        _level = level;
        if (!_labelInitialized)
        {
            _labelInitialized = true;
            _currentLabel = label;
            _exitingLabel = null;
            _swapStart = double.NegativeInfinity;
            return;
        }

        if (!string.Equals(_currentLabel, label, StringComparison.Ordinal))
        {
            if (level != ArcMotionLevel.Off && !string.IsNullOrEmpty(_currentLabel))
            {
                _exitingLabel = _currentLabel;
                _swapStart = _clock;
            }
            else if (level != ArcMotionLevel.Off && !string.IsNullOrEmpty(label))
            {
                _exitingLabel = null;
                _swapStart = _clock;
            }
            else
            {
                _exitingLabel = null;
                _swapStart = double.NegativeInfinity;
            }
            _currentLabel = label;
        }

        if (level == ArcMotionLevel.Off)
        {
            _exitingLabel = null;
            _swapStart = double.NegativeInfinity;
            _widthSpringing = false;
            _widthCurrent = _widthTarget;
            _widthOffset = 0;
            _widthVelocity = 0;
        }
    }

    public void Advance(double dt)
    {
        dt = double.IsFinite(dt) ? Math.Clamp(dt, 0.0, 0.25) : 0.0;
        _clock += dt;

        if (_exitingLabel is not null && (_clock - _swapStart >= CrossfadeExitSeconds || _level == ArcMotionLevel.Off))
        {
            _exitingLabel = null;
        }

        if (_widthSpringing)
        {
            double elapsed = _clock - _widthBlendStart;
            if (_level != ArcMotionLevel.Full || elapsed >= s_widthSettle)
            {
                _widthCurrent = _widthTarget;
                _widthOffset = 0;
                _widthVelocity = 0;
                _widthSpringing = false;
            }
            else
            {
                var (x, v) = SpringSolver.Evaluate(ArcMotionPresets.Quick, _widthOffset, _widthVelocity, elapsed);
                _widthCurrent = Math.Max(0.0, _widthTarget + x);
                if (Math.Abs(x) < 0.25 && Math.Abs(v) < 0.5)
                {
                    _widthCurrent = _widthTarget;
                    _widthOffset = 0;
                    _widthVelocity = 0;
                    _widthSpringing = false;
                }
            }
        }
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Rect canvasBounds,
        ImageRevealEngine pose,
        in ImageRevealToken tok,
        string? labelText,
        string? countText,
        string? countReserveText,
        ArcMotionLevel level,
        bool bottom = false,
        bool persistent = false)
    {
        float opacity = persistent ? 1f : (float)pose.PillOpacity;
        if (opacity <= 0.002f)
        {
            return;
        }

        ConfigureLabel(labelText, level);

        float fontSize = tok.PillFontSize;
        float ringSize = tok.RingSize;
        float gap = ImageRevealToken.PillGap;

        float labelWidth = !string.IsNullOrEmpty(_currentLabel)
            ? MathF.Ceiling(GetLayout(textEngine, _currentLabel, fontSize, mediumWeight: true, tabular: false).Width)
            : 0f;
        float countReserveWidth = !string.IsNullOrEmpty(countReserveText)
            ? MathF.Ceiling(GetLayout(textEngine, countReserveText, fontSize, mediumWeight: false, tabular: true).Width)
            : 0f;

        float contentW = ringSize;
        if (labelWidth > 0f) contentW += gap + labelWidth;
        if (countReserveWidth > 0f) contentW += gap + countReserveWidth;
        double targetW = tok.PillPadLeft + contentW + tok.PillPadRight;

        UpdateWidthSpring(targetW, level);

        float pillW = (float)Math.Min(Math.Max(tok.PillHeight, _widthCurrent), Math.Max(tok.PillHeight, canvasBounds.Width - tok.PillMargin * 2f));
        float pillH = tok.PillHeight;
        var pillRect = new Rect(canvasBounds.X + tok.PillMargin, bottom ? canvasBounds.Bottom - pillH - tok.PillMargin : canvasBounds.Y + tok.PillMargin, pillW, pillH);
        var pillRR = new RoundRect(pillRect, pillH * 0.5f);

        bool pushedOpacity = opacity < 0.998f;
        if (pushedOpacity)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, pillRect.Inflate(1f)));
        }

        dc.Save();
        dc.ClipRoundRect(in pillRR);

        // Translucent surface fill + crisp hairline border
        dc.FillRoundRect(in pillRR, Oklch.WithAlpha(tok.PillFill, ImageRevealToken.PillFillOpacity));
        var strokeRR = new RoundRect(pillRect.Inflate(-0.5f), MathF.Max(0f, pillH * 0.5f - 0.5f));
        dc.StrokeRoundRect(in strokeRR, tok.PillBorder, s_borderStroke);

        float x = pillRect.X + tok.PillPadLeft;
        float cy = pillRect.Y + pillH * 0.5f;

        // 1. Left indicator: Queued spinner / Generating ring / Done check
        PaintIndicator(dc, x + ringSize * 0.5f, cy, ringSize, pose, in tok, level);
        x += ringSize;

        // 2. Crossfading status label
        bool hasLabelSlot = !string.IsNullOrEmpty(_currentLabel) || !string.IsNullOrEmpty(_exitingLabel);
        if (hasLabelSlot)
        {
            x += gap;
            PaintCrossfadeLabel(dc, textEngine, x, pillRect.Y, pillH, fontSize, tok.LabelColor);
            x += labelWidth;
        }

        // 3. Reserved-width right-aligned tabular step count
        if (!string.IsNullOrEmpty(countText) && countReserveWidth > 0f)
        {
            x += gap;
            TextLayout countLayout = GetLayout(textEngine, countText, fontSize, mediumWeight: false, tabular: true);
            float countX = x + MathF.Max(0f, countReserveWidth - countLayout.Width);
            float countY = pillRect.Y + (pillH - countLayout.Height) * 0.5f;
            countLayout.Paint(dc, new Point(countX, countY), new Paint(tok.CountColor));
        }

        dc.Restore();
        if (pushedOpacity)
        {
            dc.PopLayer();
        }
    }

    private void UpdateWidthSpring(double targetW, ArcMotionLevel level)
    {
        if (!_hasWidth || level != ArcMotionLevel.Full)
        {
            _hasWidth = true;
            _widthTarget = targetW;
            _widthCurrent = targetW;
            _widthOffset = 0;
            _widthVelocity = 0;
            _widthSpringing = false;
            return;
        }

        if (Math.Abs(targetW - _widthTarget) >= 0.5)
        {
            double currentX = _widthCurrent;
            double currentV = 0;
            if (_widthSpringing)
            {
                var (x, v) = SpringSolver.Evaluate(ArcMotionPresets.Quick, _widthOffset, _widthVelocity, _clock - _widthBlendStart);
                currentX = _widthTarget + x;
                currentV = v;
            }
            _widthTarget = targetW;
            _widthOffset = currentX - targetW;
            _widthVelocity = currentV;
            _widthBlendStart = _clock;
            _widthSpringing = Math.Abs(_widthOffset) >= 0.5;
            _widthCurrent = Math.Max(0.0, currentX);
        }
    }

    private void PaintIndicator(
        DrawingContext dc,
        float cx,
        float cy,
        float size,
        ImageRevealEngine pose,
        in ImageRevealToken tok,
        ArcMotionLevel level)
    {
        float r = MathF.Max(2f, (size - ImageRevealToken.RingThickness) * 0.5f);
        switch (pose.Status)
        {
            case ImageRevealStatus.Queued:
                {
                    // Track + rotating arc spinner
                    dc.StrokePath(BuildTrackEllipse(cx, cy, r), Oklch.WithAlpha(tok.SpinnerColor, 0.25), s_ringStroke);
                    float startAngle = level == ArcMotionLevel.Full
                        ? (float)((pose.Time / SpinnerPeriodSeconds) * Math.PI * 2.0) - MathF.PI * 0.5f
                        : -MathF.PI * 0.5f;
                    StrokeArc(dc, cx, cy, r, startAngle, MathF.PI * 1.15f, tok.SpinnerColor, s_ringStroke);
                    break;
                }
            case ImageRevealStatus.Generating:
                {
                    dc.StrokePath(BuildTrackEllipse(cx, cy, r), tok.RingTrackColor, s_ringStroke);
                    float sweep = Math.Clamp((float)pose.PillValue, 0f, 1f) * MathF.PI * 2f;
                    if (sweep > 0.02f)
                    {
                        StrokeArc(dc, cx, cy, r, -MathF.PI * 0.5f, sweep, tok.RingFillColor, s_ringStroke);
                    }
                    break;
                }
            case ImageRevealStatus.Done:
                {
                    float s = size * 0.36f;
                    var pb = _indicatorBuilder ??= new PathBuilder();
                    pb.Clear();
                    pb.MoveTo(cx - s * 0.85f, cy + s * 0.05f)
                      .LineTo(cx - s * 0.18f, cy + s * 0.72f)
                      .LineTo(cx + s * 0.92f, cy - s * 0.62f);
                    dc.StrokePath(pb.ToPathShared(), tok.CheckColor, s_checkStroke);
                    break;
                }
        }
    }

    private void StrokeArc(DrawingContext dc, float cx, float cy, float r, float startAngle, float sweepAngle, Color color, Stroke stroke)
    {
        int segs = Math.Clamp((int)MathF.Ceiling(MathF.Abs(sweepAngle) / (MathF.PI / 14f)), 6, 32);
        var pb = _indicatorBuilder ??= new PathBuilder();
        pb.Clear();
        for (int i = 0; i <= segs; i++)
        {
            float a = startAngle + sweepAngle * (i / (float)segs);
            float px = cx + MathF.Cos(a) * r;
            float py = cy + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(px, py);
            else pb.LineTo(px, py);
        }
        dc.StrokePath(pb.ToPathShared(), color, stroke);
    }

    private void PaintCrossfadeLabel(DrawingContext dc, TextEngine textEngine, float x, float pillY, float pillH, float fontSize, Color color)
    {
        double elapsed = _clock - _swapStart;

        if (!string.IsNullOrEmpty(_exitingLabel) && _level != ArcMotionLevel.Off && elapsed < CrossfadeExitSeconds)
        {
            float outAlpha = (float)Math.Clamp(1.0 - elapsed / CrossfadeExitSeconds, 0.0, 1.0);
            if (outAlpha > 0.01f)
            {
                TextLayout exitLayout = GetLayout(textEngine, _exitingLabel, fontSize, mediumWeight: true, tabular: false);
                float ey = pillY + (pillH - exitLayout.Height) * 0.5f;
                exitLayout.Paint(dc, new Point(x, ey), new Paint(Oklch.WithAlpha(color, outAlpha * color.A)));
            }
        }

        if (!string.IsNullOrEmpty(_currentLabel))
        {
            float inAlpha = 1f;
            if (_level != ArcMotionLevel.Off && !double.IsNegativeInfinity(_swapStart))
            {
                double t = (elapsed - CrossfadeEnterDelay) / CrossfadeEnterSeconds;
                inAlpha = (float)Math.Clamp(t, 0.0, 1.0);
            }
            if (inAlpha > 0.01f)
            {
                TextLayout layout = GetLayout(textEngine, _currentLabel, fontSize, mediumWeight: true, tabular: false);
                float ly = pillY + (pillH - layout.Height) * 0.5f;
                layout.Paint(dc, new Point(x, ly), new Paint(Oklch.WithAlpha(color, inAlpha * color.A)));
            }
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, float fontSize, bool mediumWeight, bool tabular)
    {
        var layouts = _layouts ??= new Dictionary<LayoutKey, TextLayout>(32);
        if (!ReferenceEquals(_textEngine, engine))
        {
            layouts.Clear();
            _textEngine = engine;
        }
        var key = new LayoutKey(text, (int)MathF.Round(fontSize * 10f), mediumWeight, tabular);
        if (layouts.TryGetValue(key, out TextLayout? cached))
        {
            return cached;
        }

        if (layouts.Count >= 64)
        {
            layouts.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = fontSize,
            FontWeight = mediumWeight ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        TextLayout layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        layouts[key] = layout;
        return layout;
    }
}
