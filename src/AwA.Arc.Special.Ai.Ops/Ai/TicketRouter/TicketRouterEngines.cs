using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained status indicator engine (6 px dot + status text) for <see cref="TicketRouter"/> header.
/// Smoothly blends between active green and muted paused/idle states with zero DOM rebuilds.
/// </summary>
internal sealed class TicketRouterStatusEngine
{
    private double _activeBlend = 1.0;
    private double _pulsePhase;
    private bool _isActive = true;
    private string _text = "Routing";

    public bool IsAnimating(ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            return false;
        }
        double target = _isActive ? 1.0 : 0.0;
        if (Math.Abs(_activeBlend - target) > 0.005)
        {
            return true;
        }
        return motion == ArcMotionLevel.Full && _isActive;
    }

    public void Update(bool isActive, string text, ArcMotionLevel motion, bool instant = false)
    {
        _isActive = isActive;
        _text = text;
        if (instant || motion == ArcMotionLevel.Off)
        {
            _activeBlend = isActive ? 1.0 : 0.0;
            _pulsePhase = 0.0;
        }
    }

    public bool Step(double dtSeconds, ArcMotionLevel motion)
    {
        double target = _isActive ? 1.0 : 0.0;
        if (motion == ArcMotionLevel.Off)
        {
            bool changed = Math.Abs(_activeBlend - target) > 0.001;
            _activeBlend = target;
            return changed;
        }

        bool dirty = false;
        if (Math.Abs(_activeBlend - target) > 0.001)
        {
            double step = dtSeconds / 0.18;
            _activeBlend = target > _activeBlend
                ? Math.Min(target, _activeBlend + step)
                : Math.Max(target, _activeBlend - step);
            dirty = true;
        }

        if (motion == ArcMotionLevel.Full && _isActive)
        {
            _pulsePhase = (_pulsePhase + dtSeconds / 1.8) % 1.0;
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(TextEngine? engine, string text)
    {
        float textW = MeasureSingleLine(engine, text, TicketRouterTokens.MetaFontSize, FontWeight.Normal);
        return new Size(MathF.Ceiling(TicketRouterTokens.StatusDotSize + 6f + textW + 4f), TicketRouterTokens.HeaderHeight);
    }

    public void Paint(DrawingContext dc, TextEngine? engine, Size bounds, ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        float cy = bounds.Height * 0.5f;
        float r = TicketRouterTokens.StatusDotSize * 0.5f;
        float cx = r + 2f;

        Color dotColor = TicketRouterTokens.LerpColor(tokens.TextMuted, tokens.Success, (float)_activeBlend);
        if (motion == ArcMotionLevel.Full && _activeBlend > 0.5)
        {
            float haloT = 0.5f - 0.5f * MathF.Cos((float)(_pulsePhase * Math.PI * 2.0));
            float haloR = r + 1.5f + haloT * 2.0f;
            float haloAlpha = (0.28f - haloT * 0.22f) * (float)_activeBlend;
            dc.FillCircle(new Point(cx, cy), haloR, dotColor.WithAlpha(haloAlpha));
        }
        dc.FillCircle(new Point(cx, cy), r, dotColor);

        if (engine is null || string.IsNullOrEmpty(_text))
        {
            return;
        }
        DrawSingleLine(
            dc, engine, _text,
            cx + r + 6f, cy,
            MathF.Max(1f, bounds.Width - (cx + r + 6f)),
            TicketRouterTokens.MetaFontSize, FontWeight.Normal, tokens.TextSecondary);
    }

    private readonly record struct LineCacheKey(
        string Text,
        int FontSizeTenths,
        FontWeight Weight,
        int MaxWidthPx,
        TextAlign Align,
        bool Ellipsis);

    [ThreadStatic] private static TextEngine? t_lineCacheEngine;
    [ThreadStatic] private static Dictionary<LineCacheKey, TextLayout>? t_lineCache;

    private static TextLayout GetCachedSingleLine(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        TextAlign align,
        bool ellipsis)
    {
        var cache = t_lineCache;
        if (cache is null || !ReferenceEquals(t_lineCacheEngine, engine))
        {
            t_lineCacheEngine = engine;
            cache = new Dictionary<LineCacheKey, TextLayout>(128);
            t_lineCache = cache;
        }
        else if (cache.Count > 512)
        {
            cache.Clear();
        }

        int widthPx = (int)MathF.Floor(MathF.Max(1f, maxWidth));
        var key = new LineCacheKey(text, (int)MathF.Round(fontSize * 10f), weight, widthPx, align, ellipsis);
        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = TicketRouterTokens.UiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
            },
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = ellipsis ? "…" : null,
            MaxLines = ellipsis ? 1 : 0,
            TextAlign = align,
        };
        var layout = engine.CreateLayout(text, para, widthPx);
        cache[key] = layout;
        return layout;
    }

    internal static float MeasureSingleLine(TextEngine? engine, string text, float fontSize, FontWeight weight)
    {
        if (engine is null || string.IsNullOrEmpty(text))
        {
            return text.Length * fontSize * 0.56f;
        }
        var layout = GetCachedSingleLine(engine, text, fontSize, weight, 2000f, TextAlign.Left, ellipsis: false);
        return layout.Width;
    }

    internal static void DrawSingleLine(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float x,
        float centerY,
        float maxWidth,
        float fontSize,
        FontWeight weight,
        Color color,
        TextAlign align = TextAlign.Left)
    {
        if (string.IsNullOrEmpty(text) || maxWidth <= 1f || color.A <= 0.002f)
        {
            return;
        }
        var layout = GetCachedSingleLine(engine, text, fontSize, weight, maxWidth, align, ellipsis: true);
        float y = centerY - layout.Height * 0.5f;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }
}

/// <summary>
/// Retained Pause / Resume button surface (14 px glyph + label) so toggling Pause causes 0 DOM rebuilds.
/// </summary>
internal sealed class TicketRouterPauseButtonEngine
{
    public Size Measure(TextEngine? engine, bool isPaused, TicketRouterLabels labels)
    {
        string text = isPaused ? labels.Resume : labels.Pause;
        float textW = TicketRouterStatusEngine.MeasureSingleLine(engine, text, 12f, FontWeight.Medium);
        return new Size(MathF.Ceiling(14f + 6f + textW), 20f);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        bool isPaused,
        TicketRouterLabels labels,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons)
    {
        string text = isPaused ? labels.Resume : labels.Pause;
        var glyph = isPaused ? ArcIcons.Play : ArcIcons.Pause;
        float cy = bounds.Height * 0.5f;
        icons.Draw(dc, glyph, new Rect(0f, cy - 7f, 14f, 14f), tokens.TextSecondary);
        if (engine is not null)
        {
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, text, 20f, cy, MathF.Max(1f, bounds.Width - 20f),
                12f, FontWeight.Medium, tokens.Foreground);
        }
    }
}

/// <summary>
/// Retained 88 px stage card renderer matching official <c>TicketRouterTicketCard</c> and <c>TicketRouterNotice</c>:
/// supports smooth 100 ms fade-out → swap → 160 ms fade-in + 4 px upward rise crossfade with 0 DOM rebuilds.
/// </summary>
internal sealed class TicketRouterStageCardEngine
{
    private enum SwapState { Settled, FadingOut, FadingIn }

    private TicketMessage? _displayedMessage;
    private TicketMessage? _pendingMessage;
    private bool _displayedNotice;
    private bool _pendingNotice;
    private bool _displayedCaughtUp;
    private bool _pendingCaughtUp;
    private SwapState _swapState = SwapState.Settled;
    private double _elapsed;
    private double _opacity = 1.0;
    private float _riseOffset;

    public double Opacity => _opacity;
    public bool IsAnimating => _swapState != SwapState.Settled;

    public void ShowTicket(TicketMessage message, bool instant, ArcMotionLevel motion)
    {
        if (instant || motion == ArcMotionLevel.Off || (_displayedMessage is null && !_displayedNotice))
        {
            _displayedMessage = message;
            _pendingMessage = null;
            _displayedNotice = false;
            _pendingNotice = false;
            _swapState = SwapState.Settled;
            _opacity = 1.0;
            _riseOffset = 0f;
            return;
        }

        _pendingMessage = message;
        _pendingNotice = false;
        _swapState = SwapState.FadingOut;
        _elapsed = 0.0;
    }

    public void ShowNotice(bool caughtUp, bool instant, ArcMotionLevel motion)
    {
        if (instant || motion == ArcMotionLevel.Off)
        {
            _displayedMessage = null;
            _pendingMessage = null;
            _displayedNotice = true;
            _displayedCaughtUp = caughtUp;
            _pendingNotice = false;
            _swapState = SwapState.Settled;
            _opacity = 1.0;
            _riseOffset = 0f;
            return;
        }

        _pendingMessage = null;
        _pendingNotice = true;
        _pendingCaughtUp = caughtUp;
        _swapState = SwapState.FadingOut;
        _elapsed = 0.0;
    }

    public bool Step(double dtSeconds, ArcMotionLevel motion)
    {
        if (_swapState == SwapState.Settled)
        {
            return false;
        }
        if (motion == ArcMotionLevel.Off)
        {
            CommitPending();
            _swapState = SwapState.Settled;
            _opacity = 1.0;
            _riseOffset = 0f;
            return true;
        }

        _elapsed += dtSeconds;
        if (_swapState == SwapState.FadingOut)
        {
            double t = Math.Clamp(_elapsed / TicketRouterTokens.SwapOutSeconds, 0.0, 1.0);
            _opacity = 1.0 - TicketRouterTokens.EaseStandard(t);
            _riseOffset = 0f;
            if (t >= 1.0)
            {
                CommitPending();
                _swapState = SwapState.FadingIn;
                _elapsed = 0.0;
                _opacity = 0.0;
                _riseOffset = motion == ArcMotionLevel.Full ? TicketRouterTokens.RisePx : 0f;
            }
            return true;
        }

        // FadingIn
        double tin = Math.Clamp(_elapsed / TicketRouterTokens.SwapInSeconds, 0.0, 1.0);
        _opacity = TicketRouterTokens.EaseStandard(tin);
        _riseOffset = motion == ArcMotionLevel.Full
            ? TicketRouterTokens.RisePx * (float)(1.0 - TicketRouterTokens.EaseEnter(tin))
            : 0f;
        if (tin >= 1.0)
        {
            _swapState = SwapState.Settled;
            _opacity = 1.0;
            _riseOffset = 0f;
        }
        return true;
    }

    private void CommitPending()
    {
        if (_pendingNotice)
        {
            _displayedMessage = null;
            _displayedNotice = true;
            _displayedCaughtUp = _pendingCaughtUp;
            _pendingNotice = false;
        }
        else if (_pendingMessage is not null)
        {
            _displayedMessage = _pendingMessage;
            _displayedNotice = false;
            _pendingMessage = null;
        }
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        TicketRouterLabels labels,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float alpha = (float)Math.Clamp(_opacity, 0.0, 1.0);
        if (alpha <= 0.002f)
        {
            return;
        }

        dc.Save();
        if (MathF.Abs(_riseOffset) > 0.01f)
        {
            dc.Translate(0f, _riseOffset);
        }

        var cardRect = new Rect(0f, 0f, bounds.Width, bounds.Height);
        dc.FillRoundRect(
            new RoundRect(cardRect, TicketRouterTokens.TicketCornerRadius),
            tokens.SurfaceMuted.WithAlpha(tokens.SurfaceMuted.A * alpha));

        if (_displayedNotice || _displayedMessage is null)
        {
            PaintNotice(dc, engine, cardRect, _displayedCaughtUp, labels, tokens, icons, alpha);
        }
        else
        {
            PaintTicket(dc, engine, cardRect, _displayedMessage, labels, tokens, icons, alpha);
        }

        dc.Restore();
    }

    private static void PaintTicket(
        DrawingContext dc,
        TextEngine? engine,
        Rect rect,
        TicketMessage msg,
        TicketRouterLabels labels,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons,
        float alpha)
    {
        float left = rect.X + TicketRouterTokens.TicketPadX;
        float right = rect.Right - TicketRouterTokens.TicketPadX;
        float top = rect.Y + TicketRouterTokens.TicketPadY;
        float innerW = MathF.Max(1f, right - left);

        // Row 1: 24x24 channel tile + Customer + · Company + right-aligned Channel & ReceivedAt
        float tileSize = TicketRouterTokens.ChannelTileSize;
        var tileRect = new Rect(left, top, tileSize, tileSize);
        dc.FillRoundRect(
            new RoundRect(tileRect, TicketRouterTokens.ChannelTileRadius),
            tokens.Surface.WithAlpha(tokens.Surface.A * alpha));

        float glyphSize = TicketRouterTokens.ChannelGlyphSize;
        var glyphRect = new Rect(
            tileRect.X + (tileSize - glyphSize) * 0.5f,
            tileRect.Y + (tileSize - glyphSize) * 0.5f,
            glyphSize, glyphSize);
        icons.Draw(dc, TicketRouterGlyphs.Channel(msg.Channel), glyphRect, tokens.TextSecondary.WithAlpha(alpha));

        if (engine is null)
        {
            return;
        }

        float row1Cy = top + tileSize * 0.5f;
        string channelText = labels.Channel(msg.Channel);
        string? received = msg.ReceivedAt;

        float rightMetaW = TicketRouterStatusEngine.MeasureSingleLine(engine, channelText, TicketRouterTokens.MetaFontSize, FontWeight.Normal);
        float receivedW = 0f;
        if (!string.IsNullOrEmpty(received))
        {
            receivedW = TicketRouterStatusEngine.MeasureSingleLine(engine, received, TicketRouterTokens.MetaFontSize, FontWeight.Normal);
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, received,
                right - receivedW, row1Cy, receivedW + 2f,
                TicketRouterTokens.MetaFontSize, FontWeight.Normal, tokens.TextMuted.WithAlpha(alpha));
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, channelText,
                right - receivedW - 6f - rightMetaW, row1Cy, rightMetaW + 2f,
                TicketRouterTokens.MetaFontSize, FontWeight.Normal, tokens.TextSecondary.WithAlpha(alpha));
            rightMetaW += receivedW + 12f;
        }
        else
        {
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, channelText,
                right - rightMetaW, row1Cy, rightMetaW + 2f,
                TicketRouterTokens.MetaFontSize, FontWeight.Normal, tokens.TextSecondary.WithAlpha(alpha));
            rightMetaW += 8f;
        }

        float custX = tileRect.Right + 8f;
        float custMaxW = MathF.Max(24f, right - rightMetaW - custX);
        float custW = MathF.Min(
            custMaxW,
            TicketRouterStatusEngine.MeasureSingleLine(engine, msg.Customer, TicketRouterTokens.MetaFontSize, FontWeight.Medium));

        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, msg.Customer, custX, row1Cy, custMaxW,
            TicketRouterTokens.MetaFontSize, FontWeight.Medium, tokens.Foreground.WithAlpha(alpha));

        if (!string.IsNullOrEmpty(msg.Company))
        {
            float compX = custX + custW + 4f;
            float compMaxW = right - rightMetaW - compX;
            if (compMaxW > 12f)
            {
                TicketRouterStatusEngine.DrawSingleLine(
                    dc, engine, "· " + msg.Company, compX, row1Cy, compMaxW,
                    TicketRouterTokens.MetaFontSize, FontWeight.Normal, tokens.TextMuted.WithAlpha(alpha));
            }
        }

        // Row 2: Subject (14 px Medium)
        float row2Cy = top + tileSize + 15f;
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, msg.Subject, left, row2Cy, innerW,
            TicketRouterTokens.SubjectFontSize, FontWeight.Medium, tokens.Foreground.WithAlpha(alpha));

        // Row 3: Preview (13 px Muted)
        float row3Cy = rect.Bottom - TicketRouterTokens.TicketPadY - 9f;
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, msg.Preview, left, row3Cy, innerW,
            TicketRouterTokens.PreviewFontSize, FontWeight.Normal, tokens.TextMuted.WithAlpha(alpha));
    }

    private static void PaintNotice(
        DrawingContext dc,
        TextEngine? engine,
        Rect rect,
        bool caughtUp,
        TicketRouterLabels labels,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons,
        float alpha)
    {
        var glyph = caughtUp ? ArcIcons.CheckCheck : ArcIcons.Inbox;
        string title = caughtUp ? labels.CaughtUp : labels.Empty;
        string hint = caughtUp ? labels.CaughtUpHint : labels.EmptyHint;

        float cy = rect.Y + rect.Height * 0.5f;
        float titleW = TicketRouterStatusEngine.MeasureSingleLine(engine, title, TicketRouterTokens.TitleFontSize, FontWeight.Medium);
        float rowW = 16f + 8f + titleW;
        float startX = rect.X + MathF.Max(12f, (rect.Width - rowW) * 0.5f);

        icons.Draw(dc, glyph, new Rect(startX, cy - 18f, 16f, 16f), tokens.TextSecondary.WithAlpha(alpha));
        if (engine is not null)
        {
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, title, startX + 24f, cy - 10f, MathF.Max(1f, rect.Width - 48f),
                TicketRouterTokens.TitleFontSize, FontWeight.Medium, tokens.Foreground.WithAlpha(alpha));

            float hintW = MathF.Min(rect.Width - 24f, TicketRouterStatusEngine.MeasureSingleLine(engine, hint, TicketRouterTokens.MetaFontSize, FontWeight.Normal));
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, hint, rect.X + (rect.Width - hintW) * 0.5f, cy + 12f, MathF.Max(1f, rect.Width - 24f),
                TicketRouterTokens.MetaFontSize, FontWeight.Normal, tokens.TextMuted.WithAlpha(alpha));
        }
    }
}

/// <summary>
/// Retained classifier strip engine matching official <c>TicketRouter</c> strip:
/// <list type="bullet">
///   <item>Classifying phase: 1.6 s shimmering <c>"Classifying with {Model}"</c> text.</item>
///   <item>Labeled / Routing / Landing phases: 4 staggered elements (50 ms stagger, 160 ms fade + 2 px rise): Intent chip, Sentiment chip, Confidence meter + tabular %, and Route target chip.</item>
///   <item>Responsive: stacks Route chip onto row 2 in Narrow/Compact; hides meter bar in Compact.</item>
/// </list>
/// </summary>
internal sealed class TicketRouterStripEngine
{
    private double _shimmerPhase;
    private double _labelElapsed;
    private bool _labelsVisible;
    private bool _shimmering;
    private double _displayedConfidence;
    private double _targetConfidence;

    public bool IsAnimating(ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            return false;
        }
        if (_shimmering && motion == ArcMotionLevel.Full)
        {
            return true;
        }
        if (_labelsVisible)
        {
            double totalLabelTime = TicketRouterTokens.StaggerSeconds * 3.0 + TicketRouterTokens.LabelFadeSeconds;
            if (_labelElapsed < totalLabelTime || Math.Abs(_displayedConfidence - _targetConfidence) > 0.002)
            {
                return true;
            }
        }
        return false;
    }

    public void StartClassifying(ArcMotionLevel motion)
    {
        _labelsVisible = false;
        _shimmering = true;
        _shimmerPhase = 0.0;
        _labelElapsed = 0.0;
        _displayedConfidence = 0.0;
        _targetConfidence = 0.0;
    }

    public void HideAll()
    {
        _labelsVisible = false;
        _shimmering = false;
        _labelElapsed = 0.0;
    }

    public void ShowLabels(double confidence, ArcMotionLevel motion)
    {
        _shimmering = false;
        _labelsVisible = true;
        _targetConfidence = Math.Clamp(confidence, 0.0, 1.0);
        if (motion == ArcMotionLevel.Off)
        {
            _labelElapsed = 10.0;
            _displayedConfidence = _targetConfidence;
        }
        else
        {
            _labelElapsed = 0.0;
            _displayedConfidence = 0.0;
        }
    }

    public void SetPaused(bool paused)
    {
        if (paused)
        {
            _shimmering = false;
        }
    }

    public bool Step(double dtSeconds, ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            _displayedConfidence = _targetConfidence;
            return false;
        }

        bool dirty = false;
        if (_shimmering && motion == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dtSeconds / TicketRouterTokens.ShimmerPeriodSeconds) % 1.0;
            dirty = true;
        }

        if (_labelsVisible)
        {
            double totalLabelTime = TicketRouterTokens.StaggerSeconds * 3.0 + TicketRouterTokens.LabelFadeSeconds;
            if (_labelElapsed < totalLabelTime)
            {
                _labelElapsed = Math.Min(totalLabelTime, _labelElapsed + dtSeconds);
                dirty = true;
            }
            // Confidence bar animates once slot 2 begins fading in
            double meterT = Math.Clamp((_labelElapsed - TicketRouterTokens.StaggerSeconds * 2.0) / 0.24, 0.0, 1.0);
            double nextConf = _targetConfidence * TicketRouterTokens.EaseEnter(meterT);
            if (Math.Abs(nextConf - _displayedConfidence) > 0.0005)
            {
                _displayedConfidence = nextConf;
                dirty = true;
            }
        }
        return dirty;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        TicketRouterPhase phase,
        TicketClassification? classification,
        TicketLane? targetLane,
        TicketLane? suggestedLane,
        double reviewThreshold,
        string? modelName,
        bool isPaused,
        TicketRouterLayoutMode layout,
        TicketRouterLabels labels,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons,
        ArcMotionLevel motion)
    {
        if (engine is null || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        if (phase == TicketRouterPhase.Failed || phase == TicketRouterPhase.Empty || phase == TicketRouterPhase.CaughtUp)
        {
            return;
        }

        if (phase == TicketRouterPhase.Classifying)
        {
            string text = layout == TicketRouterLayoutMode.Compact
                ? labels.Classifying
                : labels.ClassifyingWith(modelName ?? string.Empty);

            float cy = TicketRouterTokens.ChipHeight * 0.5f + 4f;
            PaintShimmerText(dc, engine, text, 0f, cy, bounds.Width, tokens, motion, !isPaused);
            return;
        }

        if (!_labelsVisible || classification is null)
        {
            return;
        }

        bool narrow = layout != TicketRouterLayoutMode.Wide;
        bool compact = layout == TicketRouterLayoutMode.Compact;
        float row1Y = 4f;
        float x = 0f;

        // [0] Intent chip
        (float a0, float r0) = ElementAnim(0, motion);
        if (a0 > 0.005f)
        {
            string intentText = labels.Intent(classification.Intent);
            float w0 = PaintChip(
                dc, engine, x, row1Y + r0,
                TicketRouterGlyphs.Intent(classification.Intent), intentText,
                TicketRouterTone.Neutral, tokens, icons, a0);
            x += w0 + TicketRouterTokens.ChipGap;
        }

        // [1] Sentiment chip
        (float a1, float r1) = ElementAnim(1, motion);
        if (a1 > 0.005f)
        {
            string sentText = labels.Sentiment(classification.Sentiment);
            var sentTone = classification.Sentiment switch
            {
                TicketSentiment.Positive => TicketRouterTone.Success,
                TicketSentiment.Negative => TicketRouterTone.Danger,
                _ => TicketRouterTone.Neutral,
            };
            float w1 = PaintChip(
                dc, engine, x, row1Y + r1,
                TicketRouterGlyphs.Sentiment(classification.Sentiment), sentText,
                sentTone, tokens, icons, a1);
            x += w1 + TicketRouterTokens.ChipGap;
        }

        // [2] Confidence meter + percentage
        (float a2, float r2) = ElementAnim(2, motion);
        if (a2 > 0.005f)
        {
            bool isLow = classification.Confidence < reviewThreshold;
            float meterCy = row1Y + r2 + TicketRouterTokens.ChipHeight * 0.5f;
            if (!compact)
            {
                var trackRect = new Rect(x, meterCy - TicketRouterTokens.MeterHeight * 0.5f, TicketRouterTokens.MeterWidth, TicketRouterTokens.MeterHeight);
                dc.FillRoundRect(new RoundRect(trackRect, 999f), tokens.BorderSubtle.WithAlpha(a2));
                float fillW = MathF.Round((float)Math.Clamp(_displayedConfidence, 0.0, 1.0) * TicketRouterTokens.MeterWidth);
                if (fillW > 0.5f)
                {
                    Color fillColor = isLow ? tokens.Warning : tokens.Accent;
                    dc.FillRoundRect(
                        new RoundRect(new Rect(trackRect.X, trackRect.Y, fillW, trackRect.Height), 999f),
                        fillColor.WithAlpha(a2));
                }
                x += TicketRouterTokens.MeterWidth + 6f;
            }
            string pctText = labels.Percent(classification.Confidence);
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, pctText, x, meterCy, 42f,
                TicketRouterTokens.ChipFontSize, FontWeight.Normal, tokens.TextSecondary.WithAlpha(a2));
        }

        // [3] Route target chip (right-aligned on row 1 in Wide, left-aligned on row 2 in Narrow/Compact)
        (float a3, float r3) = ElementAnim(3, motion);
        if (a3 > 0.005f && targetLane is not null)
        {
            bool isReview = targetLane.IsReview;
            SvgDocument routeGlyph = isReview ? ArcIcons.CircleHelp : ArcIcons.ArrowRight;
            string routeText = isReview
                ? (suggestedLane is null ? labels.NeedsReview : labels.NeedsReview + " · " + labels.Suggested(suggestedLane.Label))
                : targetLane.Label;
            TicketRouterTone routeTone = isReview ? TicketRouterTone.Warning : TicketRouterTone.Accent;

            float chipW = MeasureChip(engine, routeText);
            float rx = narrow ? 0f : MathF.Max(0f, bounds.Width - chipW);
            float ry = narrow ? (TicketRouterTokens.ChipHeight + 12f) : row1Y;
            PaintChip(dc, engine, rx, ry + r3, routeGlyph, routeText, routeTone, tokens, icons, a3);
        }
    }

    private (float Alpha, float RiseY) ElementAnim(int index, ArcMotionLevel motion)
    {
        if (motion == ArcMotionLevel.Off)
        {
            return (1f, 0f);
        }
        double delay = index * TicketRouterTokens.StaggerSeconds;
        double t = Math.Clamp((_labelElapsed - delay) / TicketRouterTokens.LabelFadeSeconds, 0.0, 1.0);
        float alpha = (float)TicketRouterTokens.EaseStandard(t);
        float rise = motion == ArcMotionLevel.Full
            ? TicketRouterTokens.ChipRisePx * (float)(1.0 - TicketRouterTokens.EaseEnter(t))
            : 0f;
        return (alpha, rise);
    }

    private void PaintShimmerText(
        DrawingContext dc,
        TextEngine engine,
        string text,
        float x,
        float cy,
        float maxWidth,
        ArcDesignTokens tokens,
        ArcMotionLevel motion,
        bool animate)
    {
        if (!animate || motion != ArcMotionLevel.Full)
        {
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, text, x, cy, maxWidth,
                TicketRouterTokens.ChipFontSize, FontWeight.Normal, tokens.TextSecondary);
            return;
        }

        // Base muted text + sweeping bright highlight band clipped to a traveling window
        float textW = MathF.Min(maxWidth, TicketRouterStatusEngine.MeasureSingleLine(engine, text, TicketRouterTokens.ChipFontSize, FontWeight.Normal));
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, text, x, cy, maxWidth,
            TicketRouterTokens.ChipFontSize, FontWeight.Normal, tokens.TextMuted);

        float bandW = MathF.Max(36f, textW * 0.34f);
        float sweepX = x - bandW + (float)_shimmerPhase * (textW + bandW * 2f);
        dc.Save();
        dc.ClipRect(new Rect(sweepX, cy - 12f, bandW, 24f));
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, text, x, cy, maxWidth,
            TicketRouterTokens.ChipFontSize, FontWeight.Medium, tokens.Foreground);
        dc.Restore();
    }

    private static float MeasureChip(TextEngine engine, string text)
    {
        float textW = TicketRouterStatusEngine.MeasureSingleLine(engine, text, TicketRouterTokens.ChipFontSize, FontWeight.Medium);
        return MathF.Ceiling(TicketRouterTokens.ChipPadX * 2f + TicketRouterTokens.ChipGlyphSize + 5f + textW);
    }

    private static float PaintChip(
        DrawingContext dc,
        TextEngine engine,
        float x,
        float y,
        SvgDocument glyph,
        string text,
        TicketRouterTone tone,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons,
        float alpha)
    {
        float w = MeasureChip(engine, text);
        float h = TicketRouterTokens.ChipHeight;

        Color bg = tone switch
        {
            TicketRouterTone.Accent => tokens.AccentSubtle,
            TicketRouterTone.Warning => tokens.WarningSubtle,
            _ => tokens.SurfaceMuted,
        };
        Color fg = tone switch
        {
            TicketRouterTone.Accent or TicketRouterTone.Warning => tokens.Foreground,
            _ => tokens.TextSecondary,
        };
        Color glyphColor = tone switch
        {
            TicketRouterTone.Accent => tokens.Accent,
            TicketRouterTone.Success => tokens.Success,
            TicketRouterTone.Warning => tokens.Warning,
            TicketRouterTone.Danger => tokens.Danger,
            _ => tokens.TextMuted,
        };

        dc.FillRoundRect(new RoundRect(new Rect(x, y, w, h), 999f), bg.WithAlpha(bg.A * alpha));
        float cy = y + h * 0.5f;
        float gs = TicketRouterTokens.ChipGlyphSize;
        icons.Draw(dc, glyph, new Rect(x + TicketRouterTokens.ChipPadX, cy - gs * 0.5f, gs, gs), glyphColor.WithAlpha(alpha));
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, text,
            x + TicketRouterTokens.ChipPadX + gs + 5f, cy,
            MathF.Max(1f, w - TicketRouterTokens.ChipPadX * 2f - gs - 5f),
            TicketRouterTokens.ChipFontSize, FontWeight.Medium, fg.WithAlpha(alpha));
        return w;
    }
}

/// <summary>
/// Retained 24 px connector tree engine matching official <c>TKCode.Arc.TicketRouterConnector</c> 1:1:
/// crisp 1 px rounded hairline stem → horizontal bus → lane ticks, plus a 240 ms Accent pulse (2 px)
/// tracing along the exact path to the target lane and fading out over 120 ms (Full motion only).
/// </summary>
internal sealed class TicketRouterConnectorEngine
{
    private static readonly Stroke s_baseStroke = new(TicketRouterTokens.ConnectorStrokeWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_pulseStroke = new(TicketRouterTokens.PulseStrokeWidth, StrokeCap.Round, StrokeJoin.Round);

    private int _targetLane = -1;
    private double _drawProgress;
    private double _fadeOpacity;
    private double _elapsed;
    private bool _running;

    public int PulseTarget => _targetLane;
    public double PulseProgress => _drawProgress;
    public bool IsAnimating => _running;

    public void Pulse(int laneIndex, ArcMotionLevel motion)
    {
        _targetLane = laneIndex;
        if (motion != ArcMotionLevel.Full || laneIndex < 0)
        {
            _drawProgress = 0.0;
            _fadeOpacity = 0.0;
            _running = false;
            return;
        }
        _elapsed = 0.0;
        _drawProgress = 0.0;
        _fadeOpacity = 1.0;
        _running = true;
    }

    public void Clear()
    {
        _targetLane = -1;
        _drawProgress = 0.0;
        _fadeOpacity = 0.0;
        _running = false;
    }

    public bool Step(double dtSeconds, ArcMotionLevel motion)
    {
        if (!_running)
        {
            return false;
        }
        if (motion != ArcMotionLevel.Full)
        {
            Clear();
            return true;
        }

        _elapsed += dtSeconds;
        if (_elapsed <= TicketRouterTokens.PulseSeconds)
        {
            double t = Math.Clamp(_elapsed / TicketRouterTokens.PulseSeconds, 0.0, 1.0);
            _drawProgress = TicketRouterTokens.EaseStandard(t);
            _fadeOpacity = 1.0;
            return true;
        }

        _drawProgress = 1.0;
        double fadeT = Math.Clamp((_elapsed - TicketRouterTokens.PulseSeconds) / TicketRouterTokens.PulseFadeSeconds, 0.0, 1.0);
        _fadeOpacity = 1.0 - TicketRouterTokens.EaseStandard(fadeT);
        if (fadeT >= 1.0)
        {
            _fadeOpacity = 0.0;
            _running = false;
        }
        return true;
    }

    public void Paint(DrawingContext dc, Size bounds, int laneCount, ArcDesignTokens tokens)
    {
        int count = Math.Max(1, laneCount);
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 1f || h <= 1f)
        {
            return;
        }

        float gap = TicketRouterTokens.LaneGap;
        float mid = MathF.Round(h * 0.5f) + 0.5f;
        float stem = MathF.Round(w * 0.5f) + 0.5f;
        float first = MathF.Round((float)TicketRouterTokens.ColumnCenter(w, count, gap, 0)) + 0.5f;
        float last = MathF.Round((float)TicketRouterTokens.ColumnCenter(w, count, gap, count - 1)) + 0.5f;

        Color lineColor = tokens.Border;
        dc.DrawLine(new Point(stem, 0f), new Point(stem, mid), lineColor, s_baseStroke);
        dc.DrawLine(new Point(first, mid), new Point(last, mid), lineColor, s_baseStroke);
        for (int i = 0; i < count; i++)
        {
            float x = MathF.Round((float)TicketRouterTokens.ColumnCenter(w, count, gap, i)) + 0.5f;
            dc.DrawLine(new Point(x, mid), new Point(x, h), lineColor, s_baseStroke);
        }

        if (_targetLane < 0 || _targetLane >= count || _drawProgress <= 0.001 || _fadeOpacity <= 0.001)
        {
            return;
        }

        float targetX = MathF.Round((float)TicketRouterTokens.ColumnCenter(w, count, gap, _targetLane)) + 0.5f;
        float a = mid;
        float b = MathF.Abs(targetX - stem);
        float c = h - mid;
        float total = a + b + c;
        float drawn = total * (float)Math.Clamp(_drawProgress, 0.0, 1.0);
        Color pulseColor = tokens.Accent.WithAlpha((float)_fadeOpacity);

        float down1 = MathF.Min(drawn, a);
        dc.DrawLine(new Point(stem, 0f), new Point(stem, down1), pulseColor, s_pulseStroke);
        float headX = stem;
        float headY = down1;

        if (drawn > a)
        {
            float across = MathF.Min(drawn - a, b);
            float dir = targetX >= stem ? 1f : -1f;
            headX = stem + dir * across;
            headY = mid;
            dc.DrawLine(new Point(stem, mid), new Point(headX, mid), pulseColor, s_pulseStroke);

            if (drawn > a + b)
            {
                float down2 = MathF.Min(drawn - a - b, c);
                headX = targetX;
                headY = mid + down2;
                dc.DrawLine(new Point(targetX, mid), new Point(targetX, headY), pulseColor, s_pulseStroke);
            }
        }

        // Subtle glowing lead dot while pulse is traveling
        if (_drawProgress < 0.995)
        {
            dc.FillCircle(new Point(headX, headY), 4.5f, tokens.Accent.WithAlpha(0.24f * (float)_fadeOpacity));
            dc.FillCircle(new Point(headX, headY), 2.25f, pulseColor);
        }
    }
}

/// <summary>
/// Retained lane header engine (24 px high): optional Warning <c>CircleHelp</c> glyph for review lane,
/// lane name, and a rolling tabular count matching <c>RollingDigits</c> (180 ms vertical roll).
/// </summary>
internal sealed class TicketRouterLaneHeaderEngine
{
    private int _currentCount;
    private int _previousCount;
    private double _rollElapsed = TicketRouterTokens.CounterRollSeconds;
    private bool _rolling;

    public int DisplayedCount => _currentCount;
    public bool IsAnimating => _rolling;

    public void SetCount(int count, ArcMotionLevel motion, bool instant = false)
    {
        if (count == _currentCount)
        {
            return;
        }
        if (instant || motion == ArcMotionLevel.Off)
        {
            _previousCount = count;
            _currentCount = count;
            _rollElapsed = TicketRouterTokens.CounterRollSeconds;
            _rolling = false;
            return;
        }
        _previousCount = _currentCount;
        _currentCount = count;
        _rollElapsed = 0.0;
        _rolling = true;
    }

    public bool Step(double dtSeconds, ArcMotionLevel motion)
    {
        if (!_rolling)
        {
            return false;
        }
        if (motion == ArcMotionLevel.Off)
        {
            _rolling = false;
            _rollElapsed = TicketRouterTokens.CounterRollSeconds;
            return true;
        }
        _rollElapsed += dtSeconds;
        if (_rollElapsed >= TicketRouterTokens.CounterRollSeconds)
        {
            _rollElapsed = TicketRouterTokens.CounterRollSeconds;
            _rolling = false;
        }
        return true;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        string label,
        bool isReview,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons,
        ArcMotionLevel motion)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        float cy = bounds.Height * 0.5f;
        float x = 2f;

        if (isReview)
        {
            icons.Draw(dc, ArcIcons.CircleHelp, new Rect(x, cy - 6.5f, 13f, 13f), tokens.Warning);
            x += 19f;
        }

        if (engine is null)
        {
            return;
        }

        const float countBoxW = 28f;
        float labelMaxW = MathF.Max(12f, bounds.Width - x - countBoxW - 6f);
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, label, x, cy, labelMaxW,
            TicketRouterTokens.LaneLabelFontSize, FontWeight.Medium, tokens.TextSecondary);

        float countX = bounds.Width - countBoxW - 2f;
        string curStr = _currentCount.ToString(CultureInfo.InvariantCulture);

        if (!_rolling || motion == ArcMotionLevel.Off)
        {
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, curStr, countX, cy, countBoxW,
                TicketRouterTokens.LaneLabelFontSize, FontWeight.Medium, tokens.TextMuted, TextAlign.Right);
            return;
        }

        double t = TicketRouterTokens.EaseStandard(_rollElapsed / TicketRouterTokens.CounterRollSeconds);
        float dir = _currentCount > _previousCount ? 1f : -1f;
        float shift = motion == ArcMotionLevel.Full ? 10f : 0f;
        string prevStr = _previousCount.ToString(CultureInfo.InvariantCulture);

        dc.Save();
        dc.ClipRect(new Rect(countX, 0f, countBoxW + 2f, bounds.Height));
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, prevStr, countX, cy - dir * (float)t * shift, countBoxW,
            TicketRouterTokens.LaneLabelFontSize, FontWeight.Medium,
            tokens.TextMuted.WithAlpha((float)(1.0 - t)), TextAlign.Right);
        TicketRouterStatusEngine.DrawSingleLine(
            dc, engine, curStr, countX, cy + dir * (float)(1.0 - t) * shift, countBoxW,
            TicketRouterTokens.LaneLabelFontSize, FontWeight.Medium,
            tokens.TextMuted.WithAlpha((float)t), TextAlign.Right);
        dc.Restore();
    }
}

/// <summary>
/// Retained 40 px lane row renderer matching official <c>TKCode.Arc.TicketRouterRow</c>:
/// <list type="bullet">
///   <item><c>Surface</c> card with 1 px <c>BorderSubtle</c> border (10 px corner radius).</item>
///   <item>Landing <c>AccentSubtle</c> highlight held 240 ms then fading over 900 ms.</item>
///   <item>240 ms bounce-free enter spring (Full) / opacity fade (Reduced) / instant (Off).</item>
///   <item>22×22 circular assignee initials avatar (team lanes) or <c>WarningSubtle</c> <c>CircleHelp</c> badge + Accent <c>ArrowRight</c> (review lane).</item>
/// </list>
/// </summary>
internal sealed class TicketRouterRowEngine
{
    private RoutedTicket? _ticket;
    private string _meta = string.Empty;
    private bool _isReview;
    private double _enterElapsed = TicketRouterTokens.RowSpringSeconds;
    private bool _entering;
    private double _highlightElapsed = TicketRouterTokens.HighlightHoldSeconds + TicketRouterTokens.HighlightFadeSeconds;
    private bool _highlighting;

    public RoutedTicket? Ticket => _ticket;
    public double HighlightOpacity { get; private set; }
    public bool IsAnimating => _entering || _highlighting;

    public void Bind(RoutedTicket? ticket, string meta, bool isReview, bool triggerEnterAndHighlight, ArcMotionLevel motion)
    {
        bool changed = !ReferenceEquals(_ticket, ticket);
        _ticket = ticket;
        _meta = meta;
        _isReview = isReview;

        if (ticket is null)
        {
            _entering = false;
            _highlighting = false;
            HighlightOpacity = 0.0;
            return;
        }

        if (triggerEnterAndHighlight && changed && motion != ArcMotionLevel.Off)
        {
            _entering = true;
            _enterElapsed = 0.0;
            _highlighting = true;
            _highlightElapsed = 0.0;
            HighlightOpacity = 1.0;
        }
        else if (motion == ArcMotionLevel.Off)
        {
            _entering = false;
            _highlighting = false;
            HighlightOpacity = 0.0;
        }
    }

    public bool Step(double dtSeconds, ArcMotionLevel motion)
    {
        if (!_entering && !_highlighting)
        {
            return false;
        }
        if (motion == ArcMotionLevel.Off)
        {
            _entering = false;
            _highlighting = false;
            HighlightOpacity = 0.0;
            return true;
        }

        bool dirty = false;
        if (_entering)
        {
            _enterElapsed += dtSeconds;
            if (_enterElapsed >= TicketRouterTokens.RowSpringSeconds)
            {
                _enterElapsed = TicketRouterTokens.RowSpringSeconds;
                _entering = false;
            }
            dirty = true;
        }

        if (_highlighting)
        {
            _highlightElapsed += dtSeconds;
            double total = TicketRouterTokens.HighlightHoldSeconds + TicketRouterTokens.HighlightFadeSeconds;
            if (_highlightElapsed <= TicketRouterTokens.HighlightHoldSeconds)
            {
                HighlightOpacity = 1.0;
            }
            else if (_highlightElapsed >= total)
            {
                HighlightOpacity = 0.0;
                _highlighting = false;
            }
            else
            {
                double fadeT = (_highlightElapsed - TicketRouterTokens.HighlightHoldSeconds) / TicketRouterTokens.HighlightFadeSeconds;
                HighlightOpacity = 1.0 - TicketRouterTokens.EaseStandard(fadeT);
            }
            dirty = true;
        }
        return dirty;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine? engine,
        Size bounds,
        ArcDesignTokens tokens,
        TicketRouterIconCache icons,
        ArcMotionLevel motion)
    {
        if (_ticket is null || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        float enterAlpha = 1f;
        float enterY = 0f;
        if (_entering && motion != ArcMotionLevel.Off)
        {
            double t = TicketRouterTokens.CriticallyDamped(_enterElapsed / TicketRouterTokens.RowSpringSeconds);
            enterAlpha = (float)Math.Clamp(t, 0.0, 1.0);
            if (motion == ArcMotionLevel.Full)
            {
                enterY = (float)((1.0 - t) * -6.0);
            }
        }

        dc.Save();
        if (MathF.Abs(enterY) > 0.01f)
        {
            dc.Translate(0f, enterY);
        }

        var box = new Rect(0.5f, 0.5f, bounds.Width - 1f, bounds.Height - 1f);
        var rr = new RoundRect(box, TicketRouterTokens.RowCornerRadius);
        dc.FillRoundRect(rr, tokens.Surface.WithAlpha(tokens.Surface.A * enterAlpha));
        dc.StrokeRoundRect(rr, tokens.BorderSubtle.WithAlpha(tokens.BorderSubtle.A * enterAlpha), new Stroke(1f));

        if (HighlightOpacity > 0.005)
        {
            dc.FillRoundRect(rr, tokens.AccentSubtle.WithAlpha(tokens.AccentSubtle.A * (float)HighlightOpacity * enterAlpha));
        }

        float cy = bounds.Height * 0.5f;
        float avSize = TicketRouterTokens.RowAvatarSize;
        float avX = TicketRouterTokens.RowPadX;
        float avY = cy - avSize * 0.5f;

        if (_isReview)
        {
            dc.FillCircle(new Point(avX + avSize * 0.5f, cy), avSize * 0.5f, tokens.WarningSubtle.WithAlpha(tokens.WarningSubtle.A * enterAlpha));
            icons.Draw(dc, ArcIcons.CircleHelp, new Rect(avX + (avSize - 13f) * 0.5f, cy - 6.5f, 13f, 13f), tokens.Warning.WithAlpha(tokens.Warning.A * enterAlpha));
        }
        else
        {
            dc.FillCircle(new Point(avX + avSize * 0.5f, cy), avSize * 0.5f, tokens.AccentSubtle.WithAlpha(tokens.AccentSubtle.A * enterAlpha));
            if (engine is not null)
            {
                string initials = TicketRouterTokens.Initials(_ticket.Assignee);
                TicketRouterStatusEngine.DrawSingleLine(
                    dc, engine, initials, avX, cy, avSize,
                    9.5f, FontWeight.SemiBold, tokens.AccentStrong.WithAlpha(tokens.AccentStrong.A * enterAlpha), TextAlign.Center);
            }
        }

        float rightReserve = _isReview ? (14f + 6f + TicketRouterTokens.RowPadX) : TicketRouterTokens.RowPadX;
        float textX = avX + avSize + 8f;
        float textW = MathF.Max(12f, bounds.Width - textX - rightReserve);

        if (engine is not null)
        {
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, _ticket.Ticket.Subject, textX, cy - 7f, textW,
                TicketRouterTokens.RowSubjectFontSize, FontWeight.Medium, tokens.Foreground.WithAlpha(enterAlpha));
            TicketRouterStatusEngine.DrawSingleLine(
                dc, engine, _meta, textX, cy + 7.5f, textW,
                TicketRouterTokens.RowMetaFontSize, FontWeight.Normal, tokens.TextMuted.WithAlpha(enterAlpha));
        }

        if (_isReview)
        {
            icons.Draw(
                dc, ArcIcons.ArrowRight,
                new Rect(bounds.Width - TicketRouterTokens.RowPadX - 14f, cy - 7f, 14f, 14f),
                tokens.Accent.WithAlpha(enterAlpha));
        }

        dc.Restore();
    }
}
