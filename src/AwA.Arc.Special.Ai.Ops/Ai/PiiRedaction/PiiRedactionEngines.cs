using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.UI;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Which node of the 3-node flow strip is currently active.</summary>
internal enum PiiFlowActiveNode
{
    None = 0,
    You = 1,
    Guard = 2,
    Model = 3,
}

internal struct PiiCachedTextLayout
{
    private TextEngine? _engine;
    private string? _text;
    private float _maxWidth;
    private float _fontSize;
    private FontWeight _weight;
    private bool _mono;
    private WhiteSpace _whiteSpace;
    private int _maxLines;
    private TextLayout? _layout;

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        bool mono = false,
        WhiteSpace whiteSpace = WhiteSpace.NoWrap,
        int maxLines = 1)
    {
        float qw = float.IsFinite(maxWidth) ? MathF.Max(1f, maxWidth) : float.PositiveInfinity;
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && MathF.Abs(_fontSize - fontSize) < 0.05f
            && _weight == weight
            && _mono == mono
            && _whiteSpace == whiteSpace
            && _maxLines == maxLines
            && (float.IsPositiveInfinity(qw) ? float.IsPositiveInfinity(_maxWidth) : MathF.Abs(_maxWidth - qw) <= 0.5f))
        {
            return _layout;
        }

        var style = new TextStyle
        {
            FontFamilies = mono ? PiiRedactionToken.MonoFonts : PiiRedactionToken.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = maxLines,
            Ellipsis = maxLines == 1 ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = whiteSpace,
        };
        _layout = engine.CreateLayout(text, para, qw);
        _engine = engine;
        _text = text;
        _maxWidth = qw;
        _fontSize = fontSize;
        _weight = weight;
        _mono = mono;
        _whiteSpace = whiteSpace;
        _maxLines = maxLines;
        return _layout;
    }
}

internal sealed class PiiRunLayoutCache
{
    private readonly record struct RunKey(string Text, float FontSize, FontWeight Weight, bool Mono, WhiteSpace WhiteSpace);

    private TextEngine? _engine;
    private readonly Dictionary<RunKey, TextLayout> _cache = new(64);

    public TextLayout Get(TextEngine engine, string text, float fontSize, FontWeight weight, bool mono, WhiteSpace whiteSpace)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _engine = engine;
            _cache.Clear();
        }
        else if (_cache.Count > 256)
        {
            _cache.Clear();
        }

        var key = new RunKey(text, fontSize, weight, mono, whiteSpace);
        if (_cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var style = new TextStyle
        {
            FontFamilies = mono ? PiiRedactionToken.MonoFonts : PiiRedactionToken.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
        };
        var layout = engine.CreateLayout(
            text,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = whiteSpace },
            10000f);
        _cache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Retained zero-DOM-rebuild rolling redacted-count badge renderer (e.g. <c>4 masked</c>).
/// Rolls smoothly when the count changes under <c>Full</c> motion; snaps under <c>Reduced</c>/<c>Off</c>.
/// </summary>
internal sealed class PiiRedactionCountBadgeEngine
{
    private int _count;
    private double _displayCount;
    private double _vel;
    private string _text = "0 masked";
    private Func<int, string> _formatter = PiiRedactionLabels.Default.MaskedBadge;
    private int _lastFormattedRounded = -1;
    private string _lastFormattedText = "0 masked";
    private PiiCachedTextLayout _textLayout;

    public int Count => _count;
    public double DisplayCount => _displayCount;
    public string Text => _text;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        Math.Abs(_displayCount - _count) > 0.01 || Math.Abs(_vel) > 0.01;

    public void Update(int count, Func<int, string> formatter, ArcMotionLevel level, bool animate)
    {
        _count = Math.Max(0, count);
        if (!ReferenceEquals(_formatter, formatter))
        {
            _formatter = formatter;
            _lastFormattedRounded = -1;
        }
        _text = _count == _lastFormattedRounded ? _lastFormattedText : formatter(_count);
        _lastFormattedRounded = _count;
        _lastFormattedText = _text;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _displayCount = _count;
            _vel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            _displayCount = _count;
            _vel = 0.0;
            return true;
        }
        return PiiRedactionToken.StepCriticallyDamped(
            ref _displayCount, ref _vel, _count, dt, PiiRedactionToken.BadgeOmega, 0.01, 0.01);
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        bool hasMasked = _count > 0;
        Color bg = hasMasked ? tokens.SuccessSubtle : tokens.SurfaceMuted;
        Color fg = hasMasked ? tokens.Success : tokens.TextSecondary;
        float radius = bounds.Height * 0.5f;

        dc.FillRoundRect(new RoundRect(bounds, radius), bg);

        if (textEngine is null) return;

        int rounded = Math.Max(0, (int)Math.Round(_displayCount));
        double frac = _displayCount - Math.Floor(_displayCount);
        string shown;
        if (rounded == _lastFormattedRounded)
        {
            shown = _lastFormattedText;
        }
        else
        {
            shown = _formatter(rounded);
            _lastFormattedRounded = rounded;
            _lastFormattedText = shown;
        }
        float rollOffset = IsAnimating ? (float)((frac - 0.5) * 4.0) : 0f;

        var layout = _textLayout.Get(textEngine, shown, 11f, FontWeight.Medium, MathF.Max(1f, bounds.Width - 12f));
        float x = (bounds.Width - layout.Width) * 0.5f;
        float y = (bounds.Height - layout.Height) * 0.5f + rollOffset;
        dc.Save();
        dc.ClipRoundRect(new RoundRect(bounds, radius));
        layout.Paint(dc, new Point(x, y), new Paint(fg));
        dc.Restore();
    }
}

/// <summary>
/// Retained zero-DOM-rebuild crossfading section label (<c>Message</c> / <c>Safe prompt</c> / <c>Original message</c>).
/// </summary>
internal sealed class PiiRedactionLabelEngine
{
    public bool Compact { get; set; }
    public bool SmallText { get; set; }
    private string _current = "Message";
    private string? _previous;
    private double _fade = 1.0;
    private PiiCachedTextLayout _currentLayout;
    private PiiCachedTextLayout _previousLayout;

    public string Text => _current;
    public int PaintCount { get; private set; }
    public bool IsAnimating => _fade < 1.0;

    public void SetText(string text, ArcMotionLevel level, bool instant)
    {
        if (string.Equals(_current, text, StringComparison.Ordinal)) return;
        if (instant || level == ArcMotionLevel.Off)
        {
            _previous = null;
            _current = text;
            _fade = 1.0;
            return;
        }
        _previous = _current;
        _current = text;
        _fade = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;
        if (level == ArcMotionLevel.Off)
        {
            _fade = 1.0;
            _previous = null;
            return true;
        }
        _fade = Math.Min(1.0, _fade + dt / PiiRedactionToken.LayerInSeconds);
        if (_fade >= 1.0) _previous = null;
        return true;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        float aCur = (float)Math.Clamp(_fade, 0.0, 1.0);
        if (_previous is not null && aCur < 0.99f)
        {
            PaintText(dc, bounds, _previous, ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, 1f - aCur), textEngine, ref _previousLayout);
        }
        PaintText(dc, bounds, _current, ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, aCur), textEngine, ref _currentLayout);
    }

    private void PaintText(DrawingContext dc, Rect bounds, string text, Color color, TextEngine textEngine, ref PiiCachedTextLayout cache)
    {
        var layout = cache.Get(textEngine, text, Compact && SmallText ? 12f : 13f, FontWeight.Normal, bounds.Width);
        layout.Paint(dc, new Point(0f, (bounds.Height - layout.Height) * 0.5f), new Paint(color));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Arc <c>Show original</c> toggle switch with critically damped spring thumb.
/// </summary>
internal sealed class PiiRedactionSwitchEngine
{
    internal bool Large { get; set; }
    public bool Compact { get; set; }
    public bool SmallText { get; set; }

    private bool _checked;
    private bool _enabled;
    private double _pos;
    private double _vel;
    private string _label = "Show original";
    private PiiCachedTextLayout _labelLayout;

    public bool IsChecked => _checked;
    public bool IsEnabled => _enabled;
    public double ThumbPosition => _pos;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        Math.Abs(_pos - (_checked ? 1.0 : 0.0)) > 0.005 || Math.Abs(_vel) > 0.005;

    public void Update(bool isChecked, bool enabled, string label, ArcMotionLevel level, bool animate)
    {
        _checked = isChecked;
        _enabled = enabled;
        _label = string.IsNullOrEmpty(label) ? "Show original" : label;
        double target = isChecked ? 1.0 : 0.0;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _pos = target;
            _vel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;
        double target = _checked ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _pos = target;
            _vel = 0.0;
            return true;
        }
        return PiiRedactionToken.StepCriticallyDamped(
            ref _pos, ref _vel, target, dt, PiiRedactionToken.SwitchOmega, 0.005, 0.005);
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float alpha = _enabled || Compact ? 1f : 0.55f;
        float trackW = Large ? 42f : 32f;
        float trackH = Large ? 24f : 18f;
        float trackY = (bounds.Height - trackH) * 0.5f;
        float trackX = bounds.Width - trackW;

        if (textEngine is not null)
        {
            var layout = _labelLayout.Get(textEngine, _label, Large && !SmallText ? 13 : 12, Large ? FontWeight.Normal : FontWeight.Medium, MathF.Max(1f, trackX - 8f));
            float tx = MathF.Max(0f, trackX - 8f - layout.Width);
            layout.Paint(dc, new Point(tx, (bounds.Height - layout.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha)));
        }

        float t = (float)Math.Clamp(_pos, 0.0, 1.0);
        Color trackBg = PiiRedactionToken.LerpColor(Large ? tokens.ControlTrack : tokens.Border, tokens.Accent, t);
        dc.FillRoundRect(
            new RoundRect(new Rect(trackX, trackY, trackW, trackH), trackH * 0.5f),
            ArcSpecialAiParts.WithAlpha(trackBg, alpha));

        float thumbR = Large ? 9f : 6.5f;
        float thumbCx = trackX + trackH / 2f + t * (trackW - trackH);
        float thumbCy = trackY + trackH * 0.5f;
        ArcSpecialAiParts.DrawCircle(dc, thumbCx, thumbCy, thumbR, ArcSpecialAiParts.WithAlpha(Large ? tokens.ControlThumb : tokens.Surface, alpha));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild message renderer for <see cref="PiiRedaction"/>:
/// renders the marked original layer (with staggered 160 ms per-entity mark tinting during scan)
/// and the redacted layer (colored <c>[TOKEN]</c> pills or animated black-bar / <c>[REDACTED]</c> wipe-over),
/// crossfades cleanly between them (100 ms out / 160 ms in), and supports click-to-temporarily-peek
/// individual redacted spans with accurate layout hit-testing.
/// </summary>
internal sealed class PiiRedactionMessageEngine
{
    internal bool Compact { get; set; }
    private const float BodySize = PiiRedactionToken.TextFontSize;
    private float BodyLine => Compact ? 20 : PiiRedactionToken.TextLineHeight;

    internal readonly record struct EntityHitRect(int EntityIndex, Rect Bounds);

    private string _message = string.Empty;
    private PiiRedactionResult? _result;
    private PiiMaskStyle _maskStyle = PiiMaskStyle.Token;

    private double _originalOpacity;
    private double _originalTarget;
    private double _redactedOpacity = 1.0;
    private double _redactedTarget = 1.0;

    private double[] _markOpacities = [];
    private double[] _markTargets = [];
    private double _wipeProgress = 1.0;
    private double _wipeTarget = 1.0;

    private int _peekEntityIndex = -1;
    private double _peekRemaining;
    private double _lastWidth = 560.0;
    private double _naturalHeight = PiiRedactionToken.MessageMinHeight;
    private readonly PiiRedactionParagraph _original = new();
    private readonly PiiRedactionParagraph _masked = new();

    // Measure both representations of the sample before the scan begins. The
    // reserved data is never painted, exposed in accessibility text or sent.
    internal PiiRedactionResult? ReservedPreview { get; set; }

    public Size MeasureInline(DrawingSurfaceMeasureContext ctx, string message)
    {
        float width = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 537f;
        float height = _original.Measure(ctx.TextEngine, width, message);
        if ((_result ?? ReservedPreview) is { } result)
            height = MathF.Max(height, _masked.Measure(ctx.TextEngine, width, result.SafePrompt, chips: true, entities: result.Entities, peek: _peekEntityIndex));
        return new Size(width, MathF.Ceiling(height));
    }

    private readonly List<EntityHitRect> _entityHitRects = new(8);
    private readonly PiiRunLayoutCache _runCache = new();

    public double OriginalOpacity => _originalOpacity;
    public double RedactedOpacity => _redactedOpacity;
    public double WipeProgress => _wipeProgress;
    public int PeekEntityIndex => _peekEntityIndex;
    public double PeekRemaining => _peekRemaining;
    public double NaturalHeight => _naturalHeight;
    public IReadOnlyList<EntityHitRect> EntityHitRects => _entityHitRects;
    public int PaintCount { get; private set; }

    public double GetMarkOpacity(int index)
        => index >= 0 && index < _markOpacities.Length ? _markOpacities[index] : 0.0;

    public bool IsAnimating
    {
        get
        {
            if (Math.Abs(_originalOpacity - _originalTarget) > 0.005) return true;
            if (Math.Abs(_redactedOpacity - _redactedTarget) > 0.005) return true;
            if (Math.Abs(_wipeProgress - _wipeTarget) > 0.005) return true;
            if (_peekEntityIndex >= 0 && _peekRemaining > 0.0) return true;
            for (int i = 0; i < _markOpacities.Length; i++)
            {
                if (Math.Abs(_markOpacities[i] - _markTargets[i]) > 0.005) return true;
            }
            return false;
        }
    }

    public void SetData(string message, PiiRedactionResult? result, PiiMaskStyle maskStyle, bool marksInitiallyShown)
    {
        _message = message ?? string.Empty;
        _result = result;
        _maskStyle = maskStyle;
        _peekEntityIndex = -1;
        _peekRemaining = 0.0;

        int count = result?.Entities.Count ?? 0;
        _markOpacities = new double[count];
        _markTargets = new double[count];
        double initial = marksInitiallyShown ? 1.0 : 0.0;
        for (int i = 0; i < count; i++)
        {
            _markOpacities[i] = initial;
            _markTargets[i] = initial;
        }
    }

    public void SetMaskStyle(PiiMaskStyle maskStyle, ArcMotionLevel level)
    {
        if (_maskStyle == maskStyle) return;
        _maskStyle = maskStyle;
        if (maskStyle == PiiMaskStyle.BlackBar && level == ArcMotionLevel.Full)
        {
            _wipeProgress = 0.0;
            _wipeTarget = 1.0;
        }
        else
        {
            _wipeProgress = 1.0;
            _wipeTarget = 1.0;
        }
    }

    public void StartMarkTint(int index, ArcMotionLevel level)
    {
        if (index < 0 || index >= _markTargets.Length) return;
        _markTargets[index] = 1.0;
        if (level != ArcMotionLevel.Full)
        {
            _markOpacities[index] = 1.0;
        }
    }

    public void FinishAllMarks()
    {
        for (int i = 0; i < _markOpacities.Length; i++)
        {
            _markOpacities[i] = 1.0;
            _markTargets[i] = 1.0;
        }
    }

    public void TriggerWipe(ArcMotionLevel level)
    {
        _wipeTarget = 1.0;
        _wipeProgress = level == ArcMotionLevel.Full ? 0.0 : 1.0;
    }

    public void SetLayers(bool showOriginal, bool showRedacted, ArcMotionLevel level, bool instant)
    {
        _originalTarget = showOriginal ? 1.0 : 0.0;
        _redactedTarget = showRedacted ? 1.0 : 0.0;
        if (!showRedacted)
        {
            _peekEntityIndex = -1;
            _peekRemaining = 0.0;
        }

        if (instant || level == ArcMotionLevel.Off)
        {
            _originalOpacity = _originalTarget;
            _redactedOpacity = _redactedTarget;
        }
    }

    public bool TogglePeek(int entityIndex)
    {
        if (_result is null || entityIndex < 0 || entityIndex >= _result.Entities.Count)
        {
            return false;
        }
        if (_peekEntityIndex == entityIndex)
        {
            _peekEntityIndex = -1;
            _peekRemaining = 0.0;
            return false;
        }
        _peekEntityIndex = entityIndex;
        _peekRemaining = PiiRedactionToken.PeekDurationSeconds;
        return true;
    }

    public int HitTestEntity(Point localPoint)
    {
        if (_redactedTarget < 0.5) return -1;
        for (int i = 0; i < _entityHitRects.Count; i++)
        {
            var r = _entityHitRects[i].Bounds;
            if (localPoint.X >= r.X - 3f && localPoint.X <= r.Right + 3f
                && localPoint.Y >= r.Y - 3f && localPoint.Y <= r.Bottom + 3f)
            {
                return _entityHitRects[i].EntityIndex;
            }
        }
        return -1;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;

        if (_peekEntityIndex >= 0)
        {
            _peekRemaining -= dt;
            changed = true;
            if (_peekRemaining <= 0.0)
            {
                _peekEntityIndex = -1;
                _peekRemaining = 0.0;
            }
        }

        if (level == ArcMotionLevel.Off)
        {
            if (_originalOpacity != _originalTarget || _redactedOpacity != _redactedTarget)
            {
                _originalOpacity = _originalTarget;
                _redactedOpacity = _redactedTarget;
                changed = true;
            }
            if (_wipeProgress != _wipeTarget)
            {
                _wipeProgress = _wipeTarget;
                changed = true;
            }
            for (int i = 0; i < _markOpacities.Length; i++)
            {
                if (_markOpacities[i] != _markTargets[i])
                {
                    _markOpacities[i] = _markTargets[i];
                    changed = true;
                }
            }
            return changed;
        }

        if (StepLinear(ref _originalOpacity, _originalTarget, dt)) changed = true;
        if (StepLinear(ref _redactedOpacity, _redactedTarget, dt)) changed = true;

        if (Math.Abs(_wipeProgress - _wipeTarget) > 0.005)
        {
            if (level != ArcMotionLevel.Full)
            {
                _wipeProgress = _wipeTarget;
            }
            else
            {
                _wipeProgress = Math.Min(_wipeTarget, _wipeProgress + dt / PiiRedactionToken.WipeDurationSeconds);
            }
            changed = true;
        }

        for (int i = 0; i < _markOpacities.Length; i++)
        {
            if (Math.Abs(_markOpacities[i] - _markTargets[i]) > 0.005)
            {
                if (level != ArcMotionLevel.Full)
                {
                    _markOpacities[i] = _markTargets[i];
                }
                else
                {
                    _markOpacities[i] = Math.Min(_markTargets[i], _markOpacities[i] + dt / PiiRedactionToken.LayerInSeconds);
                }
                changed = true;
            }
        }

        return changed;
    }

    private static bool StepLinear(ref double current, double target, double dt)
    {
        if (Math.Abs(current - target) <= 0.005)
        {
            if (current != target)
            {
                current = target;
                return true;
            }
            return false;
        }
        double duration = target > current ? PiiRedactionToken.LayerInSeconds : PiiRedactionToken.LayerOutSeconds;
        double delta = dt / duration;
        current = target > current ? Math.Min(target, current + delta) : Math.Max(target, current - delta);
        return true;
    }

    public void Paint(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        Func<PiiType, Color> colorForType)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;
        _lastWidth = bounds.Width;
        _entityHitRects.Clear();

        float maxHeight = PiiRedactionToken.MessageMinHeight;
        float markTintAlpha = PiiRedactionToken.MarkTintOpacity(tokens);

        if (_originalOpacity > 0.01)
        {
            float hOrig = PaintInlineText(
                dc,
                bounds.Width,
                tokens,
                textEngine,
                colorForType,
                isRedactedLayer: false,
                layerAlpha: (float)_originalOpacity,
                markTintAlpha: markTintAlpha);
            if (hOrig > maxHeight) maxHeight = hOrig;
        }

        if (_redactedOpacity > 0.01)
        {
            float hRed = PaintInlineText(
                dc,
                bounds.Width,
                tokens,
                textEngine,
                colorForType,
                isRedactedLayer: true,
                layerAlpha: (float)_redactedOpacity,
                markTintAlpha: markTintAlpha);
            if (hRed > maxHeight) maxHeight = hRed;
        }

        _naturalHeight = Math.Max(PiiRedactionToken.MessageMinHeight, maxHeight);
    }

    private float PaintInlineText(
        DrawingContext dc,
        float maxWidth,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        Func<PiiType, Color> colorForType,
        bool isRedactedLayer,
        float layerAlpha,
        float markTintAlpha)
    {
        if (Compact && textEngine is not null)
        {
            if (!isRedactedLayer)
            {
                float height = _original.Measure(textEngine, maxWidth, _message);
                if (_result is { } data)
                {
                    for (int i = 0; i < data.Entities.Count; i++)
                    {
                        var entity = data.Entities[i];
                        float alpha = .16f * layerAlpha * (float)GetMarkOpacity(i);
                        _original.Highlight(dc, entity.Start, entity.End, ArcSpecialAiParts.WithAlpha(colorForType(entity.Type), alpha));
                    }
                }
                _original.PaintText(dc, ArcSpecialAiParts.WithAlpha(tokens.Foreground, layerAlpha));
                return height;
            }
            if (_maskStyle == PiiMaskStyle.Token && _result is { } result)
            {
                float height = _masked.Measure(textEngine, maxWidth, result.SafePrompt, chips: true, entities: result.Entities, peek: _peekEntityIndex);
                _masked.PaintChips(dc, tokens, colorForType, layerAlpha, _entityHitRects);
                return height;
            }
        }

        var entities = _result?.Entities;
        string source = _message;
        float x = 0f;
        float y = 0f;
        float lineHeight = BodyLine;
        bool dark = PiiRedactionToken.IsDarkPalette(tokens);

        var bodyPaint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, layerAlpha));

        void DrawPlainSegment(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            int idx = 0;
            while (idx < text.Length)
            {
                if (text[idx] == '\n')
                {
                    x = 0f;
                    y += lineHeight;
                    idx++;
                    continue;
                }

                // Split into word + trailing spaces for clean wrapping
                int start = idx;
                while (idx < text.Length && text[idx] != '\n' && !char.IsWhiteSpace(text[idx])) idx++;
                while (idx < text.Length && text[idx] != '\n' && char.IsWhiteSpace(text[idx])) idx++;
                string word = text.Substring(start, idx - start);
                TextLayout? layout = textEngine is not null
                    ? _runCache.Get(textEngine, word, BodySize, FontWeight.Normal, mono: false, WhiteSpace.Pre)
                    : null;
                float w = layout?.Width ?? (word.Length * BodySize * 0.54f);

                if (x > 0.5f && x + w > maxWidth)
                {
                    x = 0f;
                    y += lineHeight;
                    word = word.TrimStart(' ');
                    if (word.Length == 0) continue;
                    layout = textEngine is not null
                        ? _runCache.Get(textEngine, word, BodySize, FontWeight.Normal, mono: false, WhiteSpace.Pre)
                        : null;
                    w = layout?.Width ?? (word.Length * BodySize * 0.54f);
                }

                if (layout is not null)
                {
                    layout.Paint(dc, new Point(x, y + (lineHeight - layout.Height) * 0.5f), bodyPaint);
                }
                x += w;
            }
        }

        if (entities is null || entities.Count == 0)
        {
            DrawPlainSegment(source);
            return y + lineHeight;
        }

        int cursor = 0;
        for (int i = 0; i < entities.Count; i++)
        {
            var e = entities[i];
            if (e.Start > cursor)
            {
                DrawPlainSegment(source.Substring(cursor, e.Start - cursor));
            }

            Color typeColor = colorForType(e.Type);
            bool isPeeked = isRedactedLayer && _peekEntityIndex == i;
            bool useBlackBar = isRedactedLayer && !isPeeked && _maskStyle == PiiMaskStyle.BlackBar;

            string displayText = !isRedactedLayer || isPeeked
                ? e.Value
                : useBlackBar
                    ? "[REDACTED]"
                    : e.Placeholder;

            bool useMono = isRedactedLayer && !isPeeked;
            float spanFontSize = useMono ? 12f : BodySize;
            if (Compact && isRedactedLayer && !isPeeked)
                typeColor = PiiRedactionToken.LerpColor(typeColor, tokens.Foreground, .24f);
            FontWeight spanWeight = isRedactedLayer && !Compact ? FontWeight.Medium : FontWeight.Normal;
            Color spanColor = isRedactedLayer
                ? (isPeeked
                    ? ArcSpecialAiParts.WithAlpha(tokens.Foreground, layerAlpha)
                    : useBlackBar
                        ? ArcSpecialAiParts.WithAlpha(dark ? tokens.Background : Color.White, layerAlpha)
                        : ArcSpecialAiParts.WithAlpha(typeColor, layerAlpha))
                : ArcSpecialAiParts.WithAlpha(tokens.Foreground, layerAlpha);

            float padX = isRedactedLayer ? 5f : PiiRedactionToken.MarkOutsetX;
            TextLayout? spanLayout = textEngine is not null
                ? _runCache.Get(textEngine, displayText, spanFontSize, spanWeight, useMono, WhiteSpace.NoWrap)
                : null;
            float textW = spanLayout?.Width ?? (displayText.Length * spanFontSize * 0.54f);
            float pillW = textW + padX * 2f;

            if (x > 0.5f && x + pillW > maxWidth)
            {
                x = 0f;
                y += lineHeight;
            }

            var markRect = new Rect(x - (Compact ? 2f : 0f), y + 1.5f, pillW + (Compact ? 4f : 0f), lineHeight - 3f);
            if (isRedactedLayer)
            {
                _entityHitRects.Add(new EntityHitRect(i, markRect));
            }

            float markA = isRedactedLayer ? 1f : (float)GetMarkOpacity(i);
            if (markA > 0.01f)
            {
                if (useBlackBar)
                {
                    float wipe = (float)PiiRedactionToken.EaseOutCubic(_wipeProgress);
                    float barW = MathF.Max(2f, markRect.Width * wipe);
                    Color barColor = dark ? tokens.Foreground : new Color(0.11f, 0.12f, 0.14f, 1f);
                    // Subtle underlying accent tint before bar completes
                    dc.FillRoundRect(
                        new RoundRect(markRect, PiiRedactionToken.MarkCornerRadius),
                        ArcSpecialAiParts.WithAlpha(typeColor, markTintAlpha * layerAlpha));
                    dc.FillRoundRect(
                        new RoundRect(new Rect(markRect.X, markRect.Y, barW, markRect.Height), PiiRedactionToken.MarkCornerRadius),
                        ArcSpecialAiParts.WithAlpha(barColor, 0.92f * layerAlpha));
                }
                else
                {
                    dc.FillRoundRect(
                        new RoundRect(markRect, PiiRedactionToken.MarkCornerRadius),
                        ArcSpecialAiParts.WithAlpha(typeColor, markTintAlpha * markA * layerAlpha));

                    if (isPeeked)
                    {
                        dc.StrokeRoundRect(
                            new RoundRect(markRect, PiiRedactionToken.MarkCornerRadius),
                            ArcSpecialAiParts.WithAlpha(typeColor, 0.75f * layerAlpha),
                            new Stroke(1.2f));
                        // Countdown underline showing remaining temporary peek
                        float frac = (float)Math.Clamp(_peekRemaining / PiiRedactionToken.PeekDurationSeconds, 0.0, 1.0);
                        dc.FillRect(
                            new Rect(markRect.X + 2f, markRect.Bottom - 2f, MathF.Max(0f, (markRect.Width - 4f) * frac), 1.8f),
                            ArcSpecialAiParts.WithAlpha(typeColor, 0.9f * layerAlpha));
                    }
                }
            }

            if (spanLayout is not null)
            {
                spanLayout.Paint(dc, new Point(x + padX, y + (lineHeight - spanLayout.Height) * 0.5f), new Paint(spanColor));
            }

            x += pillW + 1f;
            cursor = e.End;
        }

        if (cursor < source.Length)
        {
            DrawPlainSegment(source.Substring(cursor));
        }

        return y + lineHeight;
    }
}

/// <summary>
/// Retained zero-DOM-rebuild PII category cell renderer (1:1 port of <c>PiiRedactionTypeCell</c>):
/// colored dot, type name, monospace value (<c>Not checked</c>, shimmering <c>Checking</c>,
/// <c>EMAIL_1</c> / <c>EMAIL_1 +1</c>, <c>None found</c>, or <c>Filter off</c>), and animated found tint.
/// </summary>
internal sealed class PiiRedactionCellEngine
{
    internal PiiType? CompactType { get; set; }
    private readonly ToolCallIconCache _icons = new();

    private string _typeName = string.Empty;
    private string _value = "Not checked";
    private PiiRedactionCellKind _kind = PiiRedactionCellKind.NotChecked;
    private double _tintOpacity;
    private double _shimmerPhase;
    private PiiCachedTextLayout _nameLayout;
    private PiiCachedTextLayout _valLayout;

    public string Value => _value;
    public PiiRedactionCellKind Kind => _kind;
    public double TintOpacity => _tintOpacity;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        double targetTint = _kind == PiiRedactionCellKind.Found ? 1.0 : 0.0;
        if (Math.Abs(_tintOpacity - targetTint) > 0.01) return true;
        return _kind == PiiRedactionCellKind.Checking && level == ArcMotionLevel.Full;
    }

    public void Update(string typeName, string value, PiiRedactionCellKind kind, ArcMotionLevel level, bool instant)
    {
        _typeName = typeName;
        _value = value;
        _kind = kind;
        double targetTint = kind == PiiRedactionCellKind.Found ? 1.0 : 0.0;
        if (instant || level != ArcMotionLevel.Full)
        {
            _tintOpacity = targetTint;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        double targetTint = _kind == PiiRedactionCellKind.Found ? 1.0 : 0.0;
        if (Math.Abs(_tintOpacity - targetTint) > 0.005)
        {
            if (level != ArcMotionLevel.Full)
            {
                _tintOpacity = targetTint;
            }
            else
            {
                double step = dt / PiiRedactionToken.LayerInSeconds;
                _tintOpacity = targetTint > _tintOpacity
                    ? Math.Min(targetTint, _tintOpacity + step)
                    : Math.Max(targetTint, _tintOpacity - step);
            }
            changed = true;
        }

        if (_kind == PiiRedactionCellKind.Checking && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt * 1.6) % 1.0;
            changed = true;
        }

        return changed;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, Color typeColor)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        bool isDisabled = _kind == PiiRedactionCellKind.Disabled;
        float cellAlpha = isDisabled ? 0.52f : 1f;
        if (CompactType is { } type && textEngine is not null)
        {
            var icon = type switch
            {
                PiiType.Name => ArcIcons.User,
                PiiType.Email => ArcIcons.AtSign,
                PiiType.Phone => ArcIcons.Phone,
                PiiType.Card => ArcIcons.CreditCard,
                _ => ArcIcons.Shield,
            };
            Color iconInk = _kind == PiiRedactionCellKind.Found ? typeColor : tokens.TextMuted;
            _icons.Draw(dc, icon, new Rect(2f, 3f, 14f, 14f), ArcSpecialAiParts.WithAlpha(iconInk, cellAlpha));
            float room = MathF.Max(1f, bounds.Width - 24f);
            var name = _nameLayout.Get(textEngine, _typeName, 13f, FontWeight.Normal, room);
            name.Paint(dc, new Point(24f, 10f - name.Height * .5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, cellAlpha)));
            bool found = _kind == PiiRedactionCellKind.Found;
            Color ink = found ? PiiRedactionToken.LerpColor(typeColor, tokens.Foreground, .35f)
                : _kind == PiiRedactionCellKind.Checking
                    ? PiiRedactionToken.LerpColor(tokens.TextMuted, tokens.Foreground, (float)(.5 + .5 * Math.Sin(_shimmerPhase * Math.PI * 2.0)))
                    : tokens.TextMuted;
            var val = _valLayout.Get(textEngine, _value, 12f, FontWeight.Normal, room, mono: found);
            val.Paint(dc, new Point(24f, 29f - val.Height * .5f), new Paint(ink));
            return;
        }
        var rr = new RoundRect(bounds, PiiRedactionToken.CellRadius);

        // Found tint fill
        if (_tintOpacity > 0.01)
        {
            float tintA = PiiRedactionToken.CellTintOpacity(tokens) * (float)_tintOpacity;
            dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(typeColor, tintA));
        }
        else if (isDisabled)
        {
            dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, 0.5f));
        }

        // Border frame
        Color borderColor = _kind == PiiRedactionCellKind.Found
            ? ArcSpecialAiParts.WithAlpha(typeColor, 0.35f)
            : tokens.BorderSubtle;
        dc.StrokeRoundRect(rr, borderColor, new Stroke(1f));

        float padX = 10f;
        float topY = 9f;

        // Category dot
        float dotR = PiiRedactionToken.CellDotSize * 0.5f;
        if (isDisabled)
        {
            ArcSpecialAiParts.StrokeCircle(dc, padX + dotR, topY + 6.5f, dotR, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.8f), new Stroke(1.2f));
        }
        else
        {
            ArcSpecialAiParts.DrawCircle(dc, padX + dotR, topY + 6.5f, dotR, typeColor);
        }

        if (textEngine is null) return;

        // Type name
        var nameLayout = _nameLayout.Get(textEngine, _typeName, PiiRedactionToken.CellFontSize, FontWeight.Normal, MathF.Max(1f, bounds.Width - padX * 2f - 12f));
        nameLayout.Paint(dc, new Point(padX + 12f, topY - 1f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, cellAlpha)));

        // Monospace value
        Color valColor = _kind switch
        {
            PiiRedactionCellKind.Found => tokens.Foreground,
            PiiRedactionCellKind.Checking => PiiRedactionToken.LerpColor(
                tokens.TextMuted,
                tokens.Foreground,
                (float)(0.5 + 0.5 * Math.Sin(_shimmerPhase * Math.PI * 2.0))),
            _ => ArcSpecialAiParts.WithAlpha(tokens.TextMuted, cellAlpha),
        };

        var valLayout = _valLayout.Get(textEngine, _value, PiiRedactionToken.CellFontSize, FontWeight.Medium, MathF.Max(1f, bounds.Width - padX * 2f), mono: true);
        valLayout.Paint(dc, new Point(padX, topY + 18f), new Paint(valColor));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild 3-node flow strip renderer (1:1 port of <c>PiiRedactionFlowPanel</c>
/// + <c>PiiRedactionFlowNode</c> + <c>PiiRedactionConnector</c>):
/// <c>You ——(dot)—— PII guard ——(dot)—— Model</c>.
/// </summary>
internal sealed class PiiRedactionFlowEngine
{
    public bool HideYou { get; set; }
    public bool Guarded { get; set; }
    internal bool Compact { get; set; }
    private readonly ToolCallIconCache _icons = new();

    private string _youLabel = "You";
    private string _guardLabel = "PII guard";
    private string _modelLabel = "Model";
    private PiiFlowActiveNode _activeNode = PiiFlowActiveNode.None;
    private double _shimmerPhase;

    // Connector 1 (You <-> Guard)
    private double _outProgress;
    private bool _outDotVisible;
    private bool _outReversed;

    // Connector 2 (Guard <-> Model)
    private double _inProgress;
    private bool _inDotVisible;
    private bool _inReversed;

    private static readonly Stroke s_nodeStroke = new(1.4f);
    private static readonly Stroke s_sparkleDiagStroke = new(1.1f);
    private static readonly Stroke s_connectorStroke = new(PiiRedactionToken.FlowLineWidth);

    private PiiCachedTextLayout _youMeasureLayout;
    private PiiCachedTextLayout _youPaintLayout;
    private PiiCachedTextLayout _guardMeasureLayout;
    private PiiCachedTextLayout _guardPaintLayout;
    private PiiCachedTextLayout _modelMeasureLayout;
    private PiiCachedTextLayout _modelPaintLayout;

    public PiiFlowActiveNode ActiveNode => _activeNode;
    public double OutProgress => _outProgress;
    public bool OutDotVisible => _outDotVisible;
    public bool OutReversed => _outReversed;
    public double InProgress => _inProgress;
    public bool InDotVisible => _inDotVisible;
    public bool InReversed => _inReversed;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
        => _outDotVisible || _inDotVisible || (_activeNode != PiiFlowActiveNode.None && level == ArcMotionLevel.Full);

    public void SetLabels(string you, string guard, string model)
    {
        _youLabel = string.IsNullOrEmpty(you) ? "You" : you;
        _guardLabel = string.IsNullOrEmpty(guard) ? "PII guard" : guard;
        _modelLabel = string.IsNullOrEmpty(model) ? "Model" : model;
    }

    public void SetActive(PiiFlowActiveNode node) => _activeNode = node;

    public void SetOutConnector(bool visible, double progress, bool reversed)
    {
        _outDotVisible = visible;
        _outProgress = Math.Clamp(progress, 0.0, 1.0);
        _outReversed = reversed;
    }

    public void SetInConnector(bool visible, double progress, bool reversed)
    {
        _inDotVisible = visible;
        _inProgress = Math.Clamp(progress, 0.0, 1.0);
        _inReversed = reversed;
    }

    public void ClearFlow()
    {
        _activeNode = PiiFlowActiveNode.None;
        _outDotVisible = false;
        _inDotVisible = false;
        _outProgress = 0.0;
        _inProgress = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (_activeNode != PiiFlowActiveNode.None && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt * 1.5) % 1.0;
            return true;
        }
        return false;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 40f || bounds.Height <= 4f) return;

        float cy = bounds.Height * 0.5f;
        float glyphSize = PiiRedactionToken.FlowGlyphSize;
        float gap = Compact && !HideYou ? 10f : 8f;

        float youW = MeasureNodeWidth(_youLabel, glyphSize, textEngine, ref _youMeasureLayout);
        float guardW = MeasureNodeWidth(_guardLabel, glyphSize, textEngine, ref _guardMeasureLayout);
        float rawModelW = MeasureNodeWidth(_modelLabel, glyphSize, textEngine, ref _modelMeasureLayout);

        if (Compact)
        {
            youW = HideYou ? 20 : MathF.Max(51, youW + 7);
            guardW = MathF.Max(78, guardW + 3);
            rawModelW = MathF.Max(135, rawModelW + 3);
        }
        float pad = Compact ? 2f : 0f;
        float minimum = Compact ? 12f : 24f;
        float available = bounds.Width - 2 * pad - youW - guardW - 4 * gap;
        float modelW = MathF.Min(MathF.Max(40f, available - 2 * minimum), rawModelW);
        float connW = MathF.Max(minimum, (available - modelW) * 0.5f);
        float x = pad;

        // 1. You node
        PaintNode(dc, x, cy, youW, PiiFlowActiveNode.You, _youLabel, tokens, textEngine, ref _youPaintLayout);
        x += youW + gap;

        // 2. Connector Out (You <-> Guard)
        PaintConnector(dc, x, cy, connW, _outDotVisible, _outProgress, _outReversed, tokens);
        x += connW + gap;

        // 3. Guard node
        PaintNode(dc, x, cy, guardW, PiiFlowActiveNode.Guard, _guardLabel, tokens, textEngine, ref _guardPaintLayout);
        x += guardW + gap;

        // 4. Connector In (Guard <-> Model)
        PaintConnector(dc, x, cy, connW, _inDotVisible, _inProgress, _inReversed, tokens);
        x += connW + gap;

        // 5. Model node
        PaintNode(dc, x, cy, MathF.Max(20f, bounds.Width - x - pad), PiiFlowActiveNode.Model, _modelLabel, tokens, textEngine, ref _modelPaintLayout);
    }

    private float MeasureNodeWidth(string label, float glyphSize, TextEngine? textEngine, ref PiiCachedTextLayout cache)
    {
        float textW = label.Length * 6.8f;
        if (textEngine is not null)
        {
            var layout = cache.Get(textEngine, label, Compact ? 13f : PiiRedactionToken.CellFontSize, Compact ? FontWeight.Normal : FontWeight.Medium, 300f);
            textW = layout.Width;
        }
        return glyphSize + 6f + textW;
    }

    private void PaintNode(
        DrawingContext dc,
        float x,
        float cy,
        float width,
        PiiFlowActiveNode node,
        string label,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        ref PiiCachedTextLayout cache)
    {
        bool active = _activeNode == node;
        Color glyphColor = active ? tokens.Accent : tokens.TextMuted;
        Color labelColor = active
            ? PiiRedactionToken.LerpColor(tokens.TextSecondary, tokens.Foreground, (float)(0.5 + 0.5 * Math.Sin(_shimmerPhase * Math.PI * 2.0)))
            : tokens.TextSecondary;

        float gx = x + PiiRedactionToken.FlowGlyphSize * 0.5f;
        if (Compact)
        {
            if (node == PiiFlowActiveNode.You)
            {
                var fill = new LinearGradientBrush(new Point(x, cy + 6f), new Point(x + 14f, cy - 6f),
                    [new(0, Color.FromRgb(82, 120, 226)), new(.45f, Color.FromRgb(167, 223, 255)), new(1, Color.FromRgb(47, 48, 168))]);
                dc.FillRoundRect(new RoundRect(new Rect(x + 1f, cy - 9f, 18f, 18f), 9f), fill);
                if (HideYou) return;
            }
            else if (node == PiiFlowActiveNode.Guard)
                _icons.Draw(dc, ArcIcons.Shield, new Rect(x, cy - 8f, 16f, 16f), active ? tokens.Accent : Guarded ? tokens.Success : tokens.TextSecondary);
            else
                _icons.Draw(dc, AiMarks.Claude, new Rect(x, cy - 8f, 16f, 16f), Color.FromRgb(238, 97, 64));
        }
        else DrawNodeGlyph(dc, node, gx, cy, glyphColor);

        if (textEngine is null) return;
        float offset = Compact ? (node == PiiFlowActiveNode.You ? 28f : 24f) : PiiRedactionToken.FlowGlyphSize + 6f;
        float tx = x + offset;
        float room = MathF.Max(1f, width - offset);
        var layout = cache.Get(textEngine, label, Compact ? 13f : PiiRedactionToken.CellFontSize, Compact ? FontWeight.Normal : FontWeight.Medium, room);
        layout.Paint(dc, new Point(tx, cy - layout.Height * 0.5f), new Paint(labelColor));
    }

    private static void DrawNodeGlyph(DrawingContext dc, PiiFlowActiveNode node, float cx, float cy, Color color)
    {
        var stroke = s_nodeStroke;
        switch (node)
        {
            case PiiFlowActiveNode.You:
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy - 2.6f, 2.6f, color, stroke);
                dc.DrawLine(new Point(cx - 4.2f, cy + 4.8f), new Point(cx - 2.6f, cy + 2.0f), color, stroke);
                dc.DrawLine(new Point(cx - 2.6f, cy + 2.0f), new Point(cx + 2.6f, cy + 2.0f), color, stroke);
                dc.DrawLine(new Point(cx + 2.6f, cy + 2.0f), new Point(cx + 4.2f, cy + 4.8f), color, stroke);
                break;

            case PiiFlowActiveNode.Guard:
                // Shield outline + mini check
                dc.DrawLine(new Point(cx, cy - 5.5f), new Point(cx + 4.5f, cy - 3.6f), color, stroke);
                dc.DrawLine(new Point(cx + 4.5f, cy - 3.6f), new Point(cx + 4.2f, cy + 1.2f), color, stroke);
                dc.DrawLine(new Point(cx + 4.2f, cy + 1.2f), new Point(cx, cy + 5.5f), color, stroke);
                dc.DrawLine(new Point(cx, cy + 5.5f), new Point(cx - 4.2f, cy + 1.2f), color, stroke);
                dc.DrawLine(new Point(cx - 4.2f, cy + 1.2f), new Point(cx - 4.5f, cy - 3.6f), color, stroke);
                dc.DrawLine(new Point(cx - 4.5f, cy - 3.6f), new Point(cx, cy - 5.5f), color, stroke);
                dc.DrawLine(new Point(cx - 2.0f, cy + 0.2f), new Point(cx - 0.5f, cy + 1.8f), color, stroke);
                dc.DrawLine(new Point(cx - 0.5f, cy + 1.8f), new Point(cx + 2.2f, cy - 1.4f), color, stroke);
                break;

            case PiiFlowActiveNode.Model:
                // 4-point sparkle star
                dc.DrawLine(new Point(cx, cy - 5.2f), new Point(cx, cy + 5.2f), color, stroke);
                dc.DrawLine(new Point(cx - 5.2f, cy), new Point(cx + 5.2f, cy), color, stroke);
                dc.DrawLine(new Point(cx - 2.8f, cy - 2.8f), new Point(cx + 2.8f, cy + 2.8f), color, s_sparkleDiagStroke);
                dc.DrawLine(new Point(cx + 2.8f, cy - 2.8f), new Point(cx - 2.8f, cy + 2.8f), color, s_sparkleDiagStroke);
                break;
        }
    }

    private static void PaintConnector(
        DrawingContext dc,
        float x,
        float cy,
        float width,
        bool dotVisible,
        double progress,
        bool reversed,
        ArcDesignTokens tokens)
    {
        dc.DrawLine(
            new Point(x, cy),
            new Point(x + width, cy),
            tokens.Border,
            s_connectorStroke);

        if (dotVisible)
        {
            float r = PiiRedactionToken.FlowDotSize * 0.5f;
            float span = MathF.Max(0f, width - PiiRedactionToken.FlowDotSize);
            double eased = PiiRedactionToken.EaseInOut(progress);
            float dotX = x + r + span * (float)(reversed ? 1.0 - eased : eased);
            // Soft halo + crisp dot
            ArcSpecialAiParts.DrawCircle(dc, dotX, cy, r + 2.5f, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.22f));
            ArcSpecialAiParts.DrawCircle(dc, dotX, cy, r, tokens.Accent);
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild reply renderer (1:1 port of <c>PiiRedactionStreamText</c> + <c>PART_Restored</c>):
/// reserves simulation reply height, crossfades from placeholder → 3–6 word chunked streaming raw reply
/// (160 ms per-chunk linear fades) → locally restored reply with colored mark highlights.
/// </summary>
internal sealed class PiiRedactionReplyEngine
{
    internal bool Compact { get; set; }
    private const float BodySize = PiiRedactionToken.TextFontSize;
    private const int ReplyLine = 19;
    private float BodyLine => Compact ? ReplyLine : PiiRedactionToken.TextLineHeight;
    private readonly PiiRedactionParagraph _plain = new(lineHeight: ReplyLine);
    // The reply keeps the same 19px baseline when placeholders turn into highlighted text.
    private readonly PiiRedactionParagraph _stream = new(lineHeight: ReplyLine);

    public Size MeasureInline(DrawingSurfaceMeasureContext ctx)
    {
        float width = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0 ? ctx.AvailableWidth : 537f;
        string full = string.IsNullOrEmpty(_restoredText) ? _reserveText : _restoredText;
        float h = MathF.Max(4 * ReplyLine, _plain.Measure(ctx.TextEngine, width, full));
        if (_rawReply.Length > 0)
            h = MathF.Max(h, _stream.Measure(ctx.TextEngine, width, _rawReply, chips: true, _chunkEnds));
        return new Size(width, MathF.Ceiling(h));
    }

    internal string ReserveText => _reserveText;

    private string _placeholder = PiiRedactionLabels.Default.ReplyPlaceholder;
    private string _reserveText = string.Empty;
    private string _rawReply = string.Empty;
    private string _restoredText = string.Empty;
    private List<PiiRestoredRange> _restoredRanges = [];

    private List<int> _chunkEnds = [];
    private double[] _chunkOpacities = [];
    private int _revealedChunks;

    private double _placeholderOpacity = 1.0;
    private double _placeholderTarget = 1.0;
    private double _streamOpacity;
    private double _streamTarget;
    private double _restoredOpacity;
    private double _restoredTarget;
    private double _naturalHeight = PiiRedactionToken.TextLineHeight * 2.5;
    private PiiCachedTextLayout _reserveLayout;
    private PiiCachedTextLayout _placeholderLayout;
    private readonly PiiRunLayoutCache _runCache = new();

    public double PlaceholderOpacity => _placeholderOpacity;
    public double StreamOpacity => _streamOpacity;
    public double RestoredOpacity => _restoredOpacity;
    public int RevealedChunks => _revealedChunks;
    public int TotalChunks => _chunkEnds.Count;
    public double NaturalHeight => _naturalHeight;
    public int PaintCount { get; private set; }

    public bool IsAnimating
    {
        get
        {
            if (Math.Abs(_placeholderOpacity - _placeholderTarget) > 0.005) return true;
            if (Math.Abs(_streamOpacity - _streamTarget) > 0.005) return true;
            if (Math.Abs(_restoredOpacity - _restoredTarget) > 0.005) return true;
            for (int i = 0; i < _revealedChunks && i < _chunkOpacities.Length; i++)
            {
                if (_chunkOpacities[i] < 0.995) return true;
            }
            return false;
        }
    }

    public void SetPlaceholder(string placeholder) => _placeholder = placeholder;

    public void SetPlaceholderAndReserve(string placeholder, string reserveText)
    {
        _placeholder = placeholder;
        _reserveText = reserveText ?? string.Empty;
    }

    public void Clear(ArcMotionLevel level, bool instant)
    {
        _rawReply = string.Empty;
        _restoredText = string.Empty;
        _restoredRanges = [];
        _chunkEnds = [];
        _chunkOpacities = [];
        _revealedChunks = 0;
        SetLayerTargets(placeholder: true, stream: false, restored: false, level, instant);
    }

    public void PrepareReply(string rawReply, string restoredText, List<PiiRestoredRange> restoredRanges)
    {
        _rawReply = rawReply ?? string.Empty;
        _restoredText = restoredText ?? string.Empty;
        _restoredRanges = restoredRanges ?? [];
        _chunkEnds = PiiRedactor.StreamChunks(_rawReply);
        _chunkOpacities = new double[_chunkEnds.Count];
        _revealedChunks = 0;
    }

    public void RevealNextChunk(ArcMotionLevel level)
    {
        if (_revealedChunks >= _chunkEnds.Count) return;
        int idx = _revealedChunks++;
        _chunkOpacities[idx] = level == ArcMotionLevel.Full ? 0.0 : 1.0;
    }

    public void RevealAllChunks()
    {
        _revealedChunks = _chunkEnds.Count;
        for (int i = 0; i < _chunkOpacities.Length; i++)
        {
            _chunkOpacities[i] = 1.0;
        }
    }

    public void SetLayerTargets(bool placeholder, bool stream, bool restored, ArcMotionLevel level, bool instant)
    {
        _placeholderTarget = placeholder ? 1.0 : 0.0;
        _streamTarget = stream ? 1.0 : 0.0;
        _restoredTarget = restored ? 1.0 : 0.0;
        if (instant || level == ArcMotionLevel.Off)
        {
            _placeholderOpacity = _placeholderTarget;
            _streamOpacity = _streamTarget;
            _restoredOpacity = _restoredTarget;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (level == ArcMotionLevel.Off)
        {
            if (_placeholderOpacity != _placeholderTarget || _streamOpacity != _streamTarget || _restoredOpacity != _restoredTarget)
            {
                _placeholderOpacity = _placeholderTarget;
                _streamOpacity = _streamTarget;
                _restoredOpacity = _restoredTarget;
                changed = true;
            }
            for (int i = 0; i < _revealedChunks && i < _chunkOpacities.Length; i++)
            {
                if (_chunkOpacities[i] < 1.0)
                {
                    _chunkOpacities[i] = 1.0;
                    changed = true;
                }
            }
            return changed;
        }

        if (StepLinear(ref _placeholderOpacity, _placeholderTarget, dt)) changed = true;
        if (StepLinear(ref _streamOpacity, _streamTarget, dt)) changed = true;
        if (StepLinear(ref _restoredOpacity, _restoredTarget, dt)) changed = true;

        for (int i = 0; i < _revealedChunks && i < _chunkOpacities.Length; i++)
        {
            if (_chunkOpacities[i] < 1.0)
            {
                _chunkOpacities[i] = level == ArcMotionLevel.Full
                    ? Math.Min(1.0, _chunkOpacities[i] + dt / PiiRedactionToken.ChunkFadeSeconds)
                    : 1.0;
                changed = true;
            }
        }

        return changed;
    }

    private static bool StepLinear(ref double current, double target, double dt)
    {
        if (Math.Abs(current - target) <= 0.005)
        {
            if (current != target)
            {
                current = target;
                return true;
            }
            return false;
        }
        double dur = target > current ? PiiRedactionToken.LayerInSeconds : PiiRedactionToken.LayerOutSeconds;
        double delta = dt / dur;
        current = target > current ? Math.Min(target, current + delta) : Math.Max(target, current - delta);
        return true;
    }

    public void Paint(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        Func<PiiType, Color> colorForType)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float maxH = BodyLine * 2f;
        if (!Compact && !string.IsNullOrEmpty(_reserveText))
        {
            float rh = MeasureWrappedHeight(_reserveText, bounds.Width, textEngine);
            if (rh > maxH) maxH = rh;
        }

        if (_placeholderOpacity > 0.01 && textEngine is not null)
        {
            var layout = _placeholderLayout.Get(
                textEngine,
                _placeholder,
                BodySize,
                FontWeight.Normal,
                bounds.Width,
                mono: false,
                whiteSpace: WhiteSpace.Normal,
                maxLines: 0);
            layout.Paint(dc, new Point(0f, 0f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, (float)_placeholderOpacity)));
            if (layout.Height > maxH) maxH = layout.Height;
        }

        if (_streamOpacity > 0.01 && _revealedChunks > 0 && !string.IsNullOrEmpty(_rawReply))
        {
            if (Compact && textEngine is not null)
            {
                maxH = MathF.Max(maxH, _stream.Measure(textEngine, bounds.Width, _rawReply, chips: true, _chunkEnds));
                _stream.PaintChips(dc, tokens, colorForType, (float)_streamOpacity, opacities: _chunkOpacities);
            }
            else
            {
                float sh = PaintStreamingReply(dc, bounds.Width, tokens, textEngine, (float)_streamOpacity);
                if (sh > maxH) maxH = sh;
            }
        }

        if (_restoredOpacity > 0.01 && !string.IsNullOrEmpty(_restoredText))
        {
            if (Compact && textEngine is not null)
            {
                maxH = MathF.Max(maxH, _plain.Measure(textEngine, bounds.Width, _restoredText));
                foreach (var range in _restoredRanges)
                    _plain.Highlight(dc, range.Start, range.Start + range.Length, ArcSpecialAiParts.WithAlpha(colorForType(range.Type), .16f * (float)_restoredOpacity));
                _plain.PaintText(dc, ArcSpecialAiParts.WithAlpha(tokens.Foreground, (float)_restoredOpacity));
            }
            else
            {
                float rh = PaintRestoredReply(dc, bounds.Width, tokens, textEngine, colorForType, (float)_restoredOpacity);
                if (rh > maxH) maxH = rh;
            }
        }

        _naturalHeight = maxH;
    }

    private float PaintStreamingReply(
        DrawingContext dc,
        float maxWidth,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        float layerAlpha)
    {
        float x = 0f;
        float y = 0f;
        float lineHeight = BodyLine;
        int prevEnd = 0;

        for (int c = 0; c < _revealedChunks && c < _chunkEnds.Count; c++)
        {
            int end = _chunkEnds[c];
            float chunkAlpha = layerAlpha * (float)Math.Clamp(_chunkOpacities[c], 0.0, 1.0);
            string segment = _rawReply.Substring(prevEnd, end - prevEnd);
            prevEnd = end;

            var paint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, chunkAlpha));
            DrawWrappedWords(dc, segment, paint, textEngine, maxWidth, lineHeight, ref x, ref y);
        }

        return y + lineHeight;
    }

    private float PaintRestoredReply(
        DrawingContext dc,
        float maxWidth,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        Func<PiiType, Color> colorForType,
        float layerAlpha)
    {
        float x = 0f;
        float y = 0f;
        float lineHeight = BodyLine;
        float tintAlpha = PiiRedactionToken.MarkTintOpacity(tokens);

        var bodyPaint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, layerAlpha));

        int cursor = 0;
        for (int i = 0; i < _restoredRanges.Count; i++)
        {
            var r = _restoredRanges[i];
            if (r.Start > cursor)
            {
                DrawWrappedWords(dc, _restoredText.Substring(cursor, r.Start - cursor), bodyPaint, textEngine, maxWidth, lineHeight, ref x, ref y);
            }

            string val = _restoredText.Substring(r.Start, r.Length);
            float padX = Compact ? 0 : PiiRedactionToken.MarkOutsetX;
            TextLayout? valLayout = textEngine is not null
                ? _runCache.Get(textEngine, val, BodySize, FontWeight.Normal, mono: false, WhiteSpace.NoWrap)
                : null;
            float w = valLayout?.Width ?? (val.Length * BodySize * 0.54f);
            float pillW = w + padX * 2f;
            if (x > 0.5f && x + pillW > maxWidth)
            {
                x = 0f;
                y += lineHeight;
            }

            Color col = colorForType(r.Type);
            dc.FillRoundRect(
                new RoundRect(new Rect(x - (Compact ? 2f : 0f), y + 1.5f, pillW + (Compact ? 4f : 0f), lineHeight - 3f), PiiRedactionToken.MarkCornerRadius),
                ArcSpecialAiParts.WithAlpha(col, tintAlpha * layerAlpha));

            if (valLayout is not null)
            {
                valLayout.Paint(dc, new Point(x + padX, y + (lineHeight - valLayout.Height) * 0.5f), bodyPaint);
            }

            x += pillW;
            cursor = r.Start + r.Length;
        }

        if (cursor < _restoredText.Length)
        {
            DrawWrappedWords(dc, _restoredText.Substring(cursor), bodyPaint, textEngine, maxWidth, lineHeight, ref x, ref y);
        }

        return y + lineHeight;
    }

    private void DrawWrappedWords(
        DrawingContext dc,
        string text,
        Paint paint,
        TextEngine? textEngine,
        float maxWidth,
        float lineHeight,
        ref float x,
        ref float y)
    {
        int idx = 0;
        while (idx < text.Length)
        {
            if (text[idx] == '\n')
            {
                x = 0f;
                y += lineHeight;
                idx++;
                continue;
            }
            int start = idx;
            while (idx < text.Length && text[idx] != '\n' && !char.IsWhiteSpace(text[idx])) idx++;
            while (idx < text.Length && text[idx] != '\n' && char.IsWhiteSpace(text[idx])) idx++;
            string word = text.Substring(start, idx - start);
            TextLayout? layout = textEngine is not null
                ? _runCache.Get(textEngine, word, BodySize, FontWeight.Normal, mono: false, WhiteSpace.Pre)
                : null;
            float w = layout?.Width ?? (word.Length * BodySize * 0.54f);
            if (x > 0.5f && x + w > maxWidth)
            {
                x = 0f;
                y += lineHeight;
                word = word.TrimStart(' ');
                if (word.Length == 0) continue;
                layout = textEngine is not null
                    ? _runCache.Get(textEngine, word, BodySize, FontWeight.Normal, mono: false, WhiteSpace.Pre)
                    : null;
                w = layout?.Width ?? (word.Length * BodySize * 0.54f);
            }
            if (layout is not null)
            {
                layout.Paint(dc, new Point(x, y + (lineHeight - layout.Height) * 0.5f), paint);
            }
            x += w;
        }
    }

    private float MeasureWrappedHeight(string text, float maxWidth, TextEngine? textEngine)
    {
        if (textEngine is null)
        {
            int approxLines = Math.Max(1, (int)Math.Ceiling(text.Length * 7.5f / MathF.Max(80f, maxWidth)));
            return approxLines * BodyLine;
        }
        var layout = _reserveLayout.Get(
            textEngine,
            text,
            BodySize,
            FontWeight.Normal,
            MathF.Max(40f, maxWidth),
            mono: false,
            whiteSpace: WhiteSpace.Normal,
            maxLines: 0);
        return MathF.Max(BodyLine, layout.Height);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild footer status renderer: semantic phase icon + crossfading shimmering status text.
/// </summary>
internal sealed class PiiRedactionStatusEngine
{
    private readonly ToolCallIconCache _icons = new();
    public bool Compact { get; set; }
    private PiiRedactionPhase _phase = PiiRedactionPhase.Redacted;
    private bool _stopped;
    private string _text = string.Empty;
    private string? _previousText;
    private double _fade = 1.0;
    private double _shimmerPhase;
    private PiiCachedTextLayout _currentLayout;
    private PiiCachedTextLayout _previousLayout;

    public string Text => _text;
    public int PaintCount { get; private set; }

    public bool IsWorking => _phase is PiiRedactionPhase.Scanning
        or PiiRedactionPhase.Sending
        or PiiRedactionPhase.Thinking
        or PiiRedactionPhase.Streaming
        or PiiRedactionPhase.Restoring;

    public bool IsAnimating(ArcMotionLevel level)
        => _fade < 1.0 || (IsWorking && level == ArcMotionLevel.Full);

    public void Update(PiiRedactionPhase phase, bool stopped, string text, ArcMotionLevel level, bool instant)
    {
        _phase = phase;
        _stopped = stopped;
        if (!string.Equals(_text, text, StringComparison.Ordinal))
        {
            if (instant || level == ArcMotionLevel.Off)
            {
                _previousText = null;
                _text = text;
                _fade = 1.0;
            }
            else
            {
                _previousText = _text;
                _text = text;
                _fade = 0.0;
            }
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_fade < 1.0)
        {
            _fade = level == ArcMotionLevel.Off
                ? 1.0
                : Math.Min(1.0, _fade + dt / PiiRedactionToken.LayerInSeconds);
            if (_fade >= 1.0) _previousText = null;
            changed = true;
        }
        if (IsWorking && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt * 1.6) % 1.0;
            changed = true;
        }
        return changed;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 4f || bounds.Height <= 4f) return;

        float cy = bounds.Height * 0.5f;
        Color glyphColor = _phase switch
        {
            PiiRedactionPhase.Error => tokens.Danger,
            PiiRedactionPhase.Done or PiiRedactionPhase.Redacted when !_stopped => tokens.Success,
            _ when IsWorking => tokens.Accent,
            _ => tokens.TextSecondary,
        };

        if (Compact && IsWorking)
            ProviderKeysVectorPainter.DrawSpinner(dc, new Point(8f, cy), 13, 1.4f, (float)(_shimmerPhase * Math.Tau), tokens.TextSecondary);
        else if (Compact && !_stopped && _phase is PiiRedactionPhase.Done or PiiRedactionPhase.Redacted)
        {
            dc.DrawLine(new Point(3, cy), new Point(6, cy + 3), glyphColor, new Stroke(1));
            dc.DrawLine(new Point(6, cy + 3), new Point(13, cy - 4), glyphColor, new Stroke(1));
        }
        else if (Compact)
            _icons.Draw(dc, _phase == PiiRedactionPhase.Idle && !_stopped ? ArcIcons.Shield : ArcIcons.CircleAlert,
                new Rect(0, cy - 8, 16, 16), glyphColor);
        else DrawPhaseGlyph(dc, _phase, _stopped, 8f, cy, glyphColor);

        if (textEngine is null) return;
        float tx = Compact ? 24f : 22f;
        float room = MathF.Max(1f, bounds.Width - tx);
        Color baseTextColor = _phase == PiiRedactionPhase.Error
            ? tokens.Danger
            : IsWorking
                ? PiiRedactionToken.LerpColor(tokens.TextMuted, tokens.Foreground, (float)(0.5 + 0.5 * Math.Sin(_shimmerPhase * Math.PI * 2.0)))
                : tokens.TextSecondary;

        float aCur = (float)Math.Clamp(_fade, 0.0, 1.0);
        if (_previousText is not null && aCur < 0.99f)
        {
            PaintLabel(dc, tx, cy, room, _previousText, ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, 1f - aCur), textEngine, ref _previousLayout);
        }
        PaintLabel(dc, tx, cy, room, _text, ArcSpecialAiParts.WithAlpha(baseTextColor, aCur), textEngine, ref _currentLayout);
    }

    private void PaintLabel(DrawingContext dc, float x, float cy, float room, string text, Color color, TextEngine textEngine, ref PiiCachedTextLayout cache)
    {
        var layout = cache.Get(textEngine, text, Compact ? 13f : PiiRedactionToken.StatusFontSize, Compact ? FontWeight.Normal : FontWeight.Medium, room);
        layout.Paint(dc, new Point(x, cy - layout.Height * 0.5f), new Paint(color));
    }

    private static readonly Stroke s_phaseStroke = new(1.5f);

    private static void DrawPhaseGlyph(DrawingContext dc, PiiRedactionPhase phase, bool stopped, float cx, float cy, Color color)
    {
        var stroke = s_phaseStroke;
        if (phase == PiiRedactionPhase.Error)
        {
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.5f, color, stroke);
            dc.DrawLine(new Point(cx, cy - 2.6f), new Point(cx, cy + 0.6f), color, stroke);
            ArcSpecialAiParts.DrawCircle(dc, cx, cy + 2.6f, 0.9f, color);
            return;
        }
        if (stopped && phase is PiiRedactionPhase.Idle or PiiRedactionPhase.Redacted)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4.2f, cy - 4.2f, 8.4f, 8.4f), 1.6f), color, stroke);
            return;
        }
        if (phase is PiiRedactionPhase.Done or PiiRedactionPhase.Redacted)
        {
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.5f, color, stroke);
            dc.DrawLine(new Point(cx - 2.4f, cy + 0.2f), new Point(cx - 0.6f, cy + 2.0f), color, stroke);
            dc.DrawLine(new Point(cx - 0.6f, cy + 2.0f), new Point(cx + 2.8f, cy - 1.8f), color, stroke);
            return;
        }
        // Working / Idle shield-dot indicator
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.2f, color, stroke);
        ArcSpecialAiParts.DrawCircle(dc, cx, cy, 2.0f, color);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check spring morph renderer for copying the safe redacted prompt.
/// </summary>
internal sealed class PiiRedactionCopyEngine
{
    private bool _copied;
    private bool _enabled = true;
    private double _holdElapsed;
    private double _morph;
    private double _morphVel;
    private string _copyLabel = "Copy";
    private string _copiedLabel = "Copied";
    private PiiCachedTextLayout _labelLayout;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public void Update(string copyLabel, string copiedLabel, bool enabled)
    {
        _copyLabel = string.IsNullOrEmpty(copyLabel) ? "Copy" : copyLabel;
        _copiedLabel = string.IsNullOrEmpty(copiedLabel) ? "Copied" : copiedLabel;
        _enabled = enabled;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied) return true;
        return level == ArcMotionLevel.Full && (Math.Abs(_morph) > 0.01 || Math.Abs(_morphVel) > 0.01);
    }

    public void TriggerCopied(ArcMotionLevel level)
    {
        _copied = true;
        _holdElapsed = 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
            _morphVel = 0.0;
        }
    }

    public void Reset()
    {
        _copied = false;
        _holdElapsed = 0.0;
        _morph = 0.0;
        _morphVel = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_copied)
        {
            _holdElapsed += dt;
            if (_holdElapsed >= PiiRedactionToken.CopyHoldSeconds)
            {
                _copied = false;
                _holdElapsed = 0.0;
                changed = true;
            }
        }

        double target = _copied ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (_morph != target)
            {
                _morph = target;
                _morphVel = 0.0;
                changed = true;
            }
        }
        else if (PiiRedactionToken.StepCriticallyDamped(
            ref _morph, ref _morphVel, target, dt, PiiRedactionToken.CopyMorphOmega, 0.005, 0.005))
        {
            changed = true;
        }
        return changed;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float alpha = _enabled ? 1f : 0.45f;
        float m = (float)Math.Clamp(_morph, 0.0, 1.0);
        float glyphSize = PiiRedactionToken.ActionGlyphSize;
        float cx = glyphSize * 0.5f;
        float cy = bounds.Height * 0.5f;

        Color copyCol = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha);
        Color checkCol = ArcSpecialAiParts.WithAlpha(tokens.Success, alpha);

        float copyA = 1f - m;
        if (copyA > 0.02f)
        {
            float s = 0.72f + 0.28f * copyA;
            var stroke = new Stroke(1.3f);
            Color c = ArcSpecialAiParts.WithAlpha(copyCol, copyA);
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 1.4f * s, cy - 1.8f * s, 6.8f * s, 7.4f * s), 1.6f * s), c, stroke);
            dc.DrawLine(new Point(cx - 4.4f * s, cy + 2.2f * s), new Point(cx - 4.4f * s, cy - 4.6f * s), c, stroke);
            dc.DrawLine(new Point(cx - 4.4f * s, cy - 4.6f * s), new Point(cx + 1.8f * s, cy - 4.6f * s), c, stroke);
        }

        if (m > 0.02f)
        {
            float s = 0.72f + 0.28f * m;
            var stroke = new Stroke(1.6f);
            Color c = ArcSpecialAiParts.WithAlpha(checkCol, m);
            dc.DrawLine(new Point(cx - 3.6f * s, cy + 0.2f * s), new Point(cx - 1.0f * s, cy + 2.8f * s), c, stroke);
            dc.DrawLine(new Point(cx - 1.0f * s, cy + 2.8f * s), new Point(cx + 4.0f * s, cy - 2.6f * s), c, stroke);
        }

        if (textEngine is null) return;
        float textX = glyphSize + 5f;
        float room = MathF.Max(1f, bounds.Width - textX);
        string activeLabel = m >= 0.5f ? _copiedLabel : _copyLabel;
        Color textCol = m >= 0.5f ? checkCol : copyCol;
        var layout = _labelLayout.Get(textEngine, activeLabel, PiiRedactionToken.ActionFontSize, FontWeight.Medium, room);
        layout.Paint(dc, new Point(textX, (bounds.Height - layout.Height) * 0.5f), new Paint(textCol));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild label renderer for the primary action button
/// (<c>Scan</c> / <c>Stop</c> / <c>Send</c> / <c>Run again</c> / <c>Retry</c>).
/// </summary>
internal sealed class PiiRedactionPrimaryButtonEngine
{
    public bool Compact { get; set; }
    internal bool Plain { get; set; }

    private string _label = "Send";
    private bool _enabled = true;
    private PiiCachedTextLayout _labelLayout;

    public string Label => _label;
    public int PaintCount { get; private set; }

    public void Update(string label, bool enabled)
    {
        _label = label;
        _enabled = enabled;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (textEngine is null || bounds.Width <= 1f || bounds.Height <= 1f) return;

        var layout = _labelLayout.Get(textEngine, _label, Compact ? 13f : PiiRedactionToken.ActionFontSize, FontWeight.Medium, bounds.Width);
        layout.Paint(dc, new Point((bounds.Width - layout.Width) * 0.5f, (bounds.Height - layout.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(Plain ? tokens.Foreground : tokens.AccentForeground, _enabled ? 1f : 0.6f)));
    }
}
