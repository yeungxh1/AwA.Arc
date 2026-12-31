using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Which visual mode <see cref="TldrToggleBodyEngine"/> renders.</summary>
internal enum TldrBodyVisualMode
{
    FullArticle,
    Thinking,
    Summary,
    KeyPoints,
    Note,
    Hidden,
}

/// <summary>
/// Retained zero-DOM-rebuild gliding highlight pill renderer for the <see cref="TldrToggle"/>
/// Full / Summary / Key points mode switcher. Animates X and Width on the bounce-free 0.26s settle spring
/// under <c>Full</c> motion; snaps immediately under <c>Reduced</c>/<c>Off</c>.
/// </summary>
internal sealed class TldrToggleModeGlideEngine
{
    private double _x;
    private double _vx;
    private double _targetX;
    private double _width;
    private double _vw;
    private double _targetWidth;
    private bool _hasTarget;

    public bool HasTarget => _hasTarget;
    public double CurrentX => _x;
    public double CurrentWidth => _width;
    public double TargetX => _targetX;
    public double TargetWidth => _targetWidth;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _hasTarget
        && (Math.Abs(_x - _targetX) > 0.05 || Math.Abs(_vx) > 0.05
            || Math.Abs(_width - _targetWidth) > 0.05 || Math.Abs(_vw) > 0.05);

    public bool MoveTo(double targetX, double targetWidth, ArcMotionLevel level, bool animate)
    {
        if (targetWidth <= 0.5) return false;
        if (_hasTarget && Math.Abs(_targetX - targetX) < 0.25 && Math.Abs(_targetWidth - targetWidth) < 0.25)
        {
            return false;
        }

        _targetX = targetX;
        _targetWidth = targetWidth;

        if (!_hasTarget || !animate || level != ArcMotionLevel.Full)
        {
            _x = targetX;
            _vx = 0.0;
            _width = targetWidth;
            _vw = 0.0;
            _hasTarget = true;
            return true;
        }

        _hasTarget = true;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_hasTarget || !IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }

        bool movedX = TldrToggleToken.StepCriticallyDamped(ref _x, ref _vx, _targetX, dt, TldrToggleToken.SettleOmega, 0.05, 0.05);
        bool movedW = TldrToggleToken.StepCriticallyDamped(ref _width, ref _vw, _targetWidth, dt, TldrToggleToken.SettleOmega, 0.05, 0.05);
        return movedX || movedW;
    }

    public void Snap()
    {
        _x = _targetX;
        _vx = 0.0;
        _width = _targetWidth;
        _vw = 0.0;
    }

    private static readonly Stroke s_pillStroke = new(1f);

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (!_hasTarget || _width <= 1.0 || bounds.Height <= 1.0) return;

        float pad = TldrToggleToken.ModeTrackPadding;
        float h = MathF.Max(1f, bounds.Height - pad * 2f);
        float radius = MathF.Min(h * 0.5f, 8f);
        var pill = new Rect((float)_x, pad, (float)_width, h);

        bool dark = TldrToggleToken.IsDarkPalette(tokens);
        Color shadow = dark ? new Color(0f, 0f, 0f, 0.28f) : new Color(0f, 0f, 0f, 0.07f);
        dc.FillRoundRect(new RoundRect(new Rect(pill.X, pill.Y + 1f, pill.Width, pill.Height), radius), shadow);
        dc.FillRoundRect(new RoundRect(pill, radius), tokens.Surface);
        var strokeRect = pill.Inflate(-0.5f);
        if (strokeRect.Width > 1f && strokeRect.Height > 1f)
        {
            dc.StrokeRoundRect(
                new RoundRect(strokeRect, MathF.Max(0f, radius - 0.5f)),
                ArcSpecialAiParts.WithAlpha(tokens.Border, dark ? 0.85f : 0.95f),
                s_pillStroke);
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild length slider renderer for <see cref="TldrToggle"/>:
/// renders the "Length" label, formatted target readout ("~60 words" / "4 points"),
/// 5-step track with active fill, and a spring-gliding thumb.
/// </summary>
internal sealed class TldrToggleLengthEngine
{
    internal bool Blog { get; set; }
    private static readonly Stroke s_thumbStroke = new(1.6f);
    private static readonly ParagraphStyle s_labelPara = LabelStyle(12f, FontWeight.Medium);
    private static readonly ParagraphStyle s_valuePara = LabelStyle(12f, FontWeight.Normal);
    private static readonly ParagraphStyle s_blogLabelPara = LabelStyle(13f, FontWeight.Medium);
    private static readonly ParagraphStyle s_blogValuePara = LabelStyle(13f, FontWeight.Normal);

    private static ParagraphStyle LabelStyle(float size, FontWeight weight) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = TldrToggleToken.UiFonts,
            FontSize = size,
            FontWeight = weight,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private double _normalized = (TldrToggleToken.DefaultLength - 1) / 4.0;
    private double _vel;
    private double _target = (TldrToggleToken.DefaultLength - 1) / 4.0;
    private string _label = "Length";
    private string _valueText = "~60 words";
    private bool _enabled;
    private TextEngine? _cachedEngine;
    private TextLayout? _leftLayout;
    private string? _cachedLeftText;
    private float _cachedLeftW;
    private TextLayout? _rightLayout;
    private string? _cachedRightText;
    private float _cachedRightW;

    public int PaintCount { get; private set; }
    public string ValueText => _valueText;
    public bool IsEnabled => _enabled;

    public bool IsAnimating =>
        Math.Abs(_normalized - _target) > 0.002 || Math.Abs(_vel) > 0.002;

    public void Update(int length, string label, string valueText, bool enabled, ArcMotionLevel level, bool animate)
    {
        int clamped = Math.Clamp(length, TldrToggleToken.MinLength, TldrToggleToken.MaxLength);
        _target = (clamped - TldrToggleToken.MinLength) / (double)(TldrToggleToken.MaxLength - TldrToggleToken.MinLength);
        _label = label;
        _valueText = valueText;
        _enabled = enabled;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _normalized = _target;
            _vel = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            _normalized = _target;
            _vel = 0.0;
            return true;
        }
        return TldrToggleToken.StepCriticallyDamped(ref _normalized, ref _vel, _target, dt, TldrToggleToken.SettleOmega, 0.002, 0.002);
    }

    public void Snap()
    {
        _normalized = _target;
        _vel = 0.0;
    }

    /// <summary>Maps a local X coordinate on the slider surface to length 1..5.</summary>
    public static int HitTestLength(float localX, float width, float pad = 8f)
    {
        float trackW = MathF.Max(1f, width - pad * 2f);
        float t = Math.Clamp((localX - pad) / trackW, 0f, 1f);
        int step = (int)MathF.Round(t * (TldrToggleToken.MaxLength - TldrToggleToken.MinLength));
        return Math.Clamp(TldrToggleToken.MinLength + step, TldrToggleToken.MinLength, TldrToggleToken.MaxLength);
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 2f || h <= 2f) return;

        float alpha = _enabled ? 1f : 0.45f;
        bool dark = TldrToggleToken.IsDarkPalette(tokens);

        // Top row: label left, value right
        if (textEngine is not null)
        {
            if (!ReferenceEquals(_cachedEngine, textEngine))
            {
                _cachedEngine = textEngine;
                _leftLayout = null;
                _rightLayout = null;
            }
            float leftMax = w * 0.5f;
            if (_leftLayout is null || !string.Equals(_cachedLeftText, _label, StringComparison.Ordinal) || MathF.Abs(_cachedLeftW - leftMax) >= 0.5f)
            {
                _leftLayout = textEngine.CreateLayout(_label, Blog ? s_blogLabelPara : s_labelPara, leftMax);
                _cachedLeftText = _label;
                _cachedLeftW = leftMax;
            }
            _leftLayout.Paint(dc, new Point(0f, 0f), new Paint(ArcSpecialAiParts.WithAlpha(Blog ? tokens.Foreground : tokens.TextSecondary, alpha)));

            float rightMax = w * 0.65f;
            if (_rightLayout is null || !string.Equals(_cachedRightText, _valueText, StringComparison.Ordinal) || MathF.Abs(_cachedRightW - rightMax) >= 0.5f)
            {
                _rightLayout = textEngine.CreateLayout(_valueText, Blog ? s_blogValuePara : s_valuePara, rightMax);
                _cachedRightText = _valueText;
                _cachedRightW = rightMax;
            }
            float rw = _rightLayout.MaxIntrinsicWidth > 0f ? MathF.Min(rightMax, _rightLayout.MaxIntrinsicWidth) : _rightLayout.Width;
            _rightLayout.Paint(dc, new Point(MathF.Max(0f, w - rw), 0f), new Paint(ArcSpecialAiParts.WithAlpha(Blog ? tokens.TextSecondary : tokens.TextMuted, alpha)));
        }

        // Bottom row: slider track, ticks, active fill, thumb
        float pad = Blog ? 11f : 8f;
        float trackY = h - (Blog ? 20f : 9f);
        float trackW = MathF.Max(1f, w - pad * 2f);
        float trackH = Blog ? 6 : 4;
        var trackRect = new Rect(pad, trackY - trackH * 0.5f, trackW, trackH);

        bool night = Blog && dark && !tokens.IsHighContrast;
        Color trackBg = night ? ArcSpecialAiParts.WithAlpha(Color.FromRgb(53, 53, 53), alpha)
            : ArcSpecialAiParts.WithAlpha(Blog || dark ? tokens.Border : tokens.BorderSubtle, dark ? 0.9f * alpha : alpha);
        dc.FillRoundRect(new RoundRect(trackRect, trackH * 0.5f), trackBg);

        float frac = (float)Math.Clamp(_normalized, 0.0, 1.0);
        float fillW = MathF.Max(trackH, trackW * frac);
        if (fillW > 0.5f)
        {
            Color fillCol = ArcSpecialAiParts.WithAlpha(night ? Color.FromRgb(134, 134, 134)
                : _enabled ? tokens.Accent : tokens.TextMuted, alpha);
            dc.FillRoundRect(new RoundRect(new Rect(pad, trackRect.Y, fillW, trackH), trackH * 0.5f), fillCol);
        }

        // Subtle 5-step tick dots
        for (int i = 0; i < 5; i++)
        {
            if (Blog && (i == 0 || i == 4 || i / 4f < frac)) continue;
            float tx = pad + trackW * (i / 4f);
            Color dotCol = i / 4f <= frac + 0.01f
                ? ArcSpecialAiParts.WithAlpha(tokens.Surface, 0.65f * alpha)
                : ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.35f * alpha);
            ArcSpecialAiParts.DrawCircle(dc, tx, trackY, 1.5f, dotCol);
        }

        // Thumb
        float thumbX = pad + trackW * frac;
        float thumbR = Blog ? 11 : 6.5f;
        Color shadow = dark ? new Color(0f, 0f, 0f, 0.36f * alpha) : new Color(0f, 0f, 0f, 0.14f * alpha);
        ArcSpecialAiParts.DrawCircle(dc, thumbX, trackY + 1f, thumbR, shadow);
        ArcSpecialAiParts.DrawCircle(dc, thumbX, trackY, thumbR, ArcSpecialAiParts.WithAlpha(Blog ? tokens.ControlThumb : tokens.Surface, alpha));
        ArcSpecialAiParts.StrokeCircle(
            dc,
            thumbX,
            trackY,
            thumbR,
            ArcSpecialAiParts.WithAlpha(night ? tokens.ControlThumb : _enabled && !Blog ? tokens.Accent : tokens.Border, alpha),
            s_thumbStroke);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild body viewport renderer for <see cref="TldrToggle"/>:
/// <list type="bullet">
///   <item>Full article mode with per-paragraph layout tracking and smooth AccentSubtle jump highlight
///     (160ms fade-in, 1400ms hold, 600ms fade-out; opacity-only so it also runs under Reduced motion).</item>
///   <item>Thinking mode with shimmering "Reading the article" line and subtle sparkle pulse.</item>
///   <item>Summary streaming mode using a reusable <see cref="ParagraphBuilder"/> and 32-step quantized
///     alpha <see cref="TextStyle"/> cache so every 3–8 word chunk fades in independently over 140ms.</item>
///   <item>Key points streaming checklist with dashed-circle → animated check tick per point, per-chunk fades,
///     and tracked row Y positions so pre-allocated jump buttons align with 0 DOM rebuilds.</item>
///   <item>Quiet note mode (empty article or stopped before first chunk).</item>
///   <item>Critically damped 0.26s bounce-free container height spring that smoothly morphs height between
///     Full article, Thinking, Summary, and Key points.</item>
/// </list>
/// </summary>
internal sealed class TldrToggleBodyEngine
{
    internal bool Blog { get; set; }
    private const int AlphaSteps = 32;

    internal readonly struct FadingChunk(int start, int length, double born)
    {
        public readonly int Start = start;
        public readonly int Length = length;
        public readonly double Born = born;
    }

    internal sealed class PointEntry
    {
        public string? SourceId { get; set; }
        public int ParagraphNumber { get; set; }
        public StringBuilder Text { get; } = new();
        public List<FadingChunk> Chunks { get; } = new(8);
        public bool IsDone { get; set; }
        public bool IsLinked { get; set; }
        public double TickProgress { get; set; }
        public float RowY { get; set; }
        public float RowHeight { get; set; } = TldrToggleToken.BodyLineHeight;
    }

    internal readonly struct ParagraphBounds(string id, float y, float height)
    {
        public readonly string Id = id;
        public readonly float Y = y;
        public readonly float Height = height;
    }

    private TldrBodyVisualMode _mode = TldrBodyVisualMode.FullArticle;
    private IReadOnlyList<TldrParagraph> _paragraphs = [];
    private readonly List<ParagraphBounds> _paragraphBounds = new(8);
    private string _noteText = string.Empty;
    private string _thinkingText = "Reading the article";

    // Summary streaming state
    private readonly StringBuilder _summaryText = new();
    private readonly List<FadingChunk> _summaryChunks = new(16);

    // Key points streaming state
    private readonly List<PointEntry> _points = new(7);

    // Highlight state for jumped-to paragraph
    private string? _highlightId;
    private double _highlightElapsed;
    private bool _highlightActive;

    // Crossfade & shimmer state
    private double _now;
    private double _enterBorn = double.NegativeInfinity;
    private double _shimmerPhase;

    // Critically damped height spring
    private double _displayedHeight = 140.0;
    private double _heightVelocity;
    private double _naturalHeight = 140.0;
    private bool _heightInitialized;
    private float _lastWidth = float.NaN;
    private bool _contentChanged;

    // Reusable text engine & quantized alpha styles (0 per-frame TextStyle allocations)
    private TextEngine? _textEngine;
    private uint _fgStamp;
    private readonly TextStyle?[] _alphaStyles = new TextStyle?[AlphaSteps + 1];

    public TldrBodyVisualMode VisualMode => _mode;
    public double DisplayedHeight => _displayedHeight;
    public double NaturalHeight => _naturalHeight;
    public double HighlightOpacity => ComputeHighlightOpacity();
    public string? HighlightedParagraphId => _highlightActive ? _highlightId : null;
    public IReadOnlyList<PointEntry> Points => _points;
    public IReadOnlyList<ParagraphBounds> ParagraphsLayout => _paragraphBounds;
    public string SummaryText => _summaryText.ToString();
    public int PaintCount { get; private set; }
    public bool RowBoundsDirty { get; set; }

    public bool IsHeightAnimating =>
        _heightInitialized
        && (Math.Abs(_displayedHeight - _naturalHeight) > 0.15 || Math.Abs(_heightVelocity) > 0.15);

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_mode == TldrBodyVisualMode.Hidden) return false;
        if (IsHeightAnimating) return true;
        if (_highlightActive && level != ArcMotionLevel.Off) return true;
        if (level == ArcMotionLevel.Full)
        {
            if (_mode == TldrBodyVisualMode.Thinking) return true;
            if (_now - _enterBorn < TldrToggleToken.SwapEnterSeconds) return true;
            if (_summaryChunks.Count > 0) return true;
            for (int i = 0; i < _points.Count; i++)
            {
                if (_points[i].Chunks.Count > 0) return true;
                if (_points[i].IsDone && _points[i].TickProgress < 0.999) return true;
            }
        }
        return false;
    }

    public void SetArticle(IReadOnlyList<TldrParagraph> paragraphs)
    {
        _paragraphs = paragraphs ?? [];
        _contentChanged = true;
    }

    public void ShowFullArticle(bool animate, ArcMotionLevel level)
    {
        bool changed = _mode != TldrBodyVisualMode.FullArticle;
        _mode = TldrBodyVisualMode.FullArticle;
        if (changed && animate && level == ArcMotionLevel.Full)
        {
            _enterBorn = _now;
        }
        else
        {
            _enterBorn = double.NegativeInfinity;
        }
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void ShowThinking(string text, ArcMotionLevel level)
    {
        _mode = TldrBodyVisualMode.Thinking;
        _thinkingText = string.IsNullOrEmpty(text) ? "Reading the article" : text;
        _shimmerPhase = 0.0;
        _enterBorn = level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void BeginSummaryStream(ArcMotionLevel level)
    {
        _mode = TldrBodyVisualMode.Summary;
        _summaryText.Clear();
        _summaryChunks.Clear();
        _enterBorn = level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void AppendSummaryChunk(string chunk, bool fade, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(chunk)) return;
        int start = _summaryText.Length;
        _summaryText.Append(chunk);
        if (fade && level == ArcMotionLevel.Full)
        {
            _summaryChunks.Add(new FadingChunk(start, chunk.Length, _now));
        }
        _contentChanged = true;
    }

    public void ShowSummaryWhole(string text, bool animate, ArcMotionLevel level)
    {
        _mode = TldrBodyVisualMode.Summary;
        _summaryText.Clear();
        _summaryText.Append(text ?? string.Empty);
        _summaryChunks.Clear();
        _enterBorn = animate && level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void BeginKeyPointsStream(ArcMotionLevel level)
    {
        _mode = TldrBodyVisualMode.KeyPoints;
        _points.Clear();
        _enterBorn = level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void AddKeyPoint(string? sourceId, int paragraphNumber)
    {
        if (_points.Count > 0)
        {
            _points[^1].IsDone = true;
        }
        _points.Add(new PointEntry
        {
            SourceId = paragraphNumber > 0 ? sourceId : null,
            ParagraphNumber = paragraphNumber,
            IsDone = false,
            IsLinked = false,
            TickProgress = 0.0,
        });
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void AppendKeyPointChunk(string chunk, bool fade, ArcMotionLevel level)
    {
        if (string.IsNullOrEmpty(chunk)) return;
        if (_points.Count == 0)
        {
            AddKeyPoint(null, 0);
        }
        var pt = _points[^1];
        int start = pt.Text.Length;
        pt.Text.Append(chunk);
        if (fade && level == ArcMotionLevel.Full)
        {
            pt.Chunks.Add(new FadingChunk(start, chunk.Length, _now));
        }
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void FinishKeyPoints(ArcMotionLevel level)
    {
        for (int i = 0; i < _points.Count; i++)
        {
            var pt = _points[i];
            pt.IsDone = true;
            if (level != ArcMotionLevel.Full)
            {
                pt.TickProgress = 1.0;
            }
            if (pt.SourceId is not null && pt.ParagraphNumber > 0)
            {
                pt.IsLinked = true;
            }
        }
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void ShowKeyPointsWhole(IReadOnlyList<TldrKeyPoint> points, IReadOnlyList<TldrParagraph> articleParagraphs, bool animate, ArcMotionLevel level)
    {
        _mode = TldrBodyVisualMode.KeyPoints;
        _points.Clear();
        for (int i = 0; i < points.Count; i++)
        {
            var src = points[i].SourceId;
            int num = FindParagraphNumber(articleParagraphs, src);
            var entry = new PointEntry
            {
                SourceId = num > 0 ? src : null,
                ParagraphNumber = num,
                IsDone = true,
                IsLinked = num > 0,
                TickProgress = 1.0,
            };
            entry.Text.Append(points[i].Text);
            _points.Add(entry);
        }
        _enterBorn = animate && level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void ShowNote(string note, ArcMotionLevel level)
    {
        _mode = TldrBodyVisualMode.Note;
        _noteText = note ?? string.Empty;
        _enterBorn = level == ArcMotionLevel.Full ? _now : double.NegativeInfinity;
        _contentChanged = true;
        RowBoundsDirty = true;
    }

    public void Hide()
    {
        _mode = TldrBodyVisualMode.Hidden;
        RowBoundsDirty = true;
    }

    /// <summary>Starts the jumped-to paragraph highlight (160ms in, 1400ms hold, 600ms out).</summary>
    public void TriggerHighlight(string paragraphId, ArcMotionLevel level)
    {
        _highlightId = paragraphId;
        _highlightElapsed = 0.0;
        _highlightActive = true;
        if (level == ArcMotionLevel.Off)
        {
            // Under Off motion, jump directly to a brief static highlight cleared on next interaction
            _highlightElapsed = TldrToggleToken.HighlightFadeIn;
        }
    }

    public void ClearHighlight()
    {
        _highlightId = null;
        _highlightActive = false;
        _highlightElapsed = 0.0;
    }

    /// <summary>Measures natural height for the given width and updates the spring target.</summary>
    public double MeasureHeight(float width, TextEngine? textEngine, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (width <= 1f) width = 560f;
        bool widthChanged = float.IsNaN(_lastWidth) || MathF.Abs(width - _lastWidth) > 0.5f;
        _lastWidth = width;
        _textEngine = textEngine ?? _textEngine;

        double measured = ComputeNaturalHeight(width, _textEngine, tokens);
        _naturalHeight = Math.Max(TldrToggleToken.ThinkingHeight, measured);

        if (!_heightInitialized || (widthChanged && !_contentChanged) || level != ArcMotionLevel.Full)
        {
            _displayedHeight = _naturalHeight;
            _heightVelocity = 0.0;
            _heightInitialized = true;
        }
        _contentChanged = false;
        return _displayedHeight;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        _now += dt;
        bool changed = false;

        if (_mode == TldrBodyVisualMode.Thinking && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt / TldrToggleToken.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }

        // Prune finished summary chunks
        if (_summaryChunks.Count > 0)
        {
            if (level != ArcMotionLevel.Full)
            {
                _summaryChunks.Clear();
            }
            else
            {
                for (int i = _summaryChunks.Count - 1; i >= 0; i--)
                {
                    if (_now - _summaryChunks[i].Born >= TldrToggleToken.ChunkFadeSeconds)
                    {
                        _summaryChunks.RemoveAt(i);
                    }
                }
            }
            changed = true;
        }

        // Prune finished key point chunks & advance check tick morph
        for (int p = 0; p < _points.Count; p++)
        {
            var pt = _points[p];
            if (pt.Chunks.Count > 0)
            {
                if (level != ArcMotionLevel.Full)
                {
                    pt.Chunks.Clear();
                }
                else
                {
                    for (int i = pt.Chunks.Count - 1; i >= 0; i--)
                    {
                        if (_now - pt.Chunks[i].Born >= TldrToggleToken.ChunkFadeSeconds)
                        {
                            pt.Chunks.RemoveAt(i);
                        }
                    }
                }
                changed = true;
            }
            if (pt.IsDone && pt.TickProgress < 1.0)
            {
                pt.TickProgress = level == ArcMotionLevel.Full
                    ? Math.Min(1.0, pt.TickProgress + dt / 0.18)
                    : 1.0;
                changed = true;
            }
        }

        // Crossfade enter
        if (_now - _enterBorn < TldrToggleToken.SwapEnterSeconds + dt)
        {
            changed = true;
        }

        // Paragraph highlight timeline (runs under Full AND Reduced because it is opacity-only)
        if (_highlightActive && level != ArcMotionLevel.Off)
        {
            _highlightElapsed += dt;
            double total = TldrToggleToken.HighlightFadeIn + TldrToggleToken.HighlightHold + TldrToggleToken.HighlightFadeOut;
            if (_highlightElapsed >= total)
            {
                _highlightActive = false;
                _highlightId = null;
            }
            changed = true;
        }

        // Height spring
        if (_heightInitialized && IsHeightAnimating)
        {
            if (level != ArcMotionLevel.Full)
            {
                _displayedHeight = _naturalHeight;
                _heightVelocity = 0.0;
                changed = true;
            }
            else if (TldrToggleToken.StepCriticallyDamped(ref _displayedHeight, ref _heightVelocity, _naturalHeight, dt, TldrToggleToken.HeightOmega, 0.15, 0.15))
            {
                changed = true;
            }
            else
            {
                changed = true;
            }
        }

        return changed;
    }

    public void Snap()
    {
        _displayedHeight = _naturalHeight;
        _heightVelocity = 0.0;
        _summaryChunks.Clear();
        for (int i = 0; i < _points.Count; i++)
        {
            _points[i].Chunks.Clear();
            if (_points[i].IsDone) _points[i].TickProgress = 1.0;
        }
        _enterBorn = double.NegativeInfinity;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel level)
    {
        PaintCount++;
        if (_mode == TldrBodyVisualMode.Hidden || bounds.Width <= 1f || bounds.Height <= 1f) return;

        _textEngine = textEngine ?? _textEngine;
        float w = bounds.Width;

        // Keep natural height fresh when layout width changes
        if (float.IsNaN(_lastWidth) || MathF.Abs(w - _lastWidth) > 0.5f)
        {
            MeasureHeight(w, _textEngine, tokens, level);
        }

        // Enter crossfade + subtle 2px rise
        float enterAlpha = 1f;
        float riseY = 0f;
        if (level == ArcMotionLevel.Full && !double.IsNegativeInfinity(_enterBorn))
        {
            double u = Math.Clamp((_now - _enterBorn) / TldrToggleToken.SwapEnterSeconds, 0.0, 1.0);
            double eased = TldrToggleToken.EnterEase(u);
            enterAlpha = (float)eased;
            riseY = (float)((1.0 - eased) * TldrToggleToken.SwapRise);
        }

        switch (_mode)
        {
            case TldrBodyVisualMode.FullArticle:
                PaintFullArticle(dc, w, tokens, enterAlpha, riseY);
                break;
            case TldrBodyVisualMode.Thinking:
                PaintThinking(dc, w, tokens, level, enterAlpha);
                break;
            case TldrBodyVisualMode.Summary:
                PaintSummary(dc, w, tokens, level, enterAlpha, riseY);
                break;
            case TldrBodyVisualMode.KeyPoints:
                PaintKeyPoints(dc, w, tokens, level, enterAlpha, riseY);
                break;
            case TldrBodyVisualMode.Note:
                PaintNote(dc, w, tokens, enterAlpha, riseY);
                break;
        }
    }

    private void PaintFullArticle(DrawingContext dc, float width, ArcDesignTokens tokens, float alpha, float riseY)
    {
        if (_textEngine is null) return;
        float y = riseY;
        float highlightA = (float)ComputeHighlightOpacity();
        Color highlightFill = TldrToggleToken.HighlightTint(tokens);
        var style = CreateBodyStyle(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha));

        for (int i = 0; i < _paragraphs.Count; i++)
        {
            var p = _paragraphs[i];
            var layout = _textEngine.CreateLayout(p.Text, new ParagraphStyle { TextStyle = style }, width);
            float ph = MathF.Max(TldrToggleToken.BodyLineHeight, layout.Height);

            if (_highlightActive && highlightA > 0.01f && string.Equals(p.Id, _highlightId, StringComparison.Ordinal))
            {
                var hRect = new Rect(
                    -TldrToggleToken.HighlightOutsetX,
                    y - TldrToggleToken.HighlightOutsetY,
                    width + TldrToggleToken.HighlightOutsetX * 2f,
                    ph + TldrToggleToken.HighlightOutsetY * 2f);
                dc.FillRoundRect(
                    new RoundRect(hRect, TldrToggleToken.HighlightCornerRadius),
                    ArcSpecialAiParts.WithAlpha(highlightFill, highlightFill.A * highlightA));
            }

            layout.Paint(dc, new Point(0f, y));
            y += ph + TldrToggleToken.ParagraphGap;
        }
    }

    private void PaintThinking(DrawingContext dc, float width, ArcDesignTokens tokens, ArcMotionLevel level, float alpha)
    {
        float cy = TldrToggleToken.ThinkingHeight * 0.5f;
        float wave = level == ArcMotionLevel.Full
            ? 0.5f + 0.5f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0))
            : 0.5f;

        // Sparkle glyph
        float r = (5.2f + 0.9f * wave);
        float inner = r * 0.34f;
        float cx = 7f;
        var pb = new PathBuilder();
        pb.MoveTo(cx, cy - r);
        pb.LineTo(cx + inner, cy - inner);
        pb.LineTo(cx + r, cy);
        pb.LineTo(cx + inner, cy + inner);
        pb.LineTo(cx, cy + r);
        pb.LineTo(cx - inner, cy + inner);
        pb.LineTo(cx - r, cy);
        pb.LineTo(cx - inner, cy - inner);
        pb.Close();
        dc.FillPath(pb.ToPath(), ArcSpecialAiParts.WithAlpha(tokens.Accent, (0.65f + 0.35f * wave) * alpha));

        if (_textEngine is null) return;
        Color shimmerCol = level == ArcMotionLevel.Full
            ? TldrToggleToken.LerpColor(tokens.TextMuted, tokens.Foreground, 0.22f + 0.58f * wave)
            : tokens.TextSecondary;
        var style = CreateBodyStyle(ArcSpecialAiParts.WithAlpha(shimmerCol, alpha));
        var layout = _textEngine.CreateLayout(_thinkingText, new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap }, MathF.Max(1f, width - 22f));
        layout.Paint(dc, new Point(22f, (TldrToggleToken.ThinkingHeight - layout.Height) * 0.5f));
    }

    private void PaintSummary(DrawingContext dc, float width, ArcDesignTokens tokens, ArcMotionLevel level, float alpha, float riseY)
    {
        if (_textEngine is null || _summaryText.Length == 0) return;

        string text = _summaryText.ToString();
        if (_summaryChunks.Count == 0 || level != ArcMotionLevel.Full)
        {
            var style = CreateBodyStyle(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha));
            var layout = _textEngine.CreateLayout(text, new ParagraphStyle { TextStyle = style }, width);
            layout.Paint(dc, new Point(0f, riseY));
            return;
        }

        EnsureAlphaStyles(tokens.Foreground);
        var layoutFaded = BuildChunkedLayout(text, _summaryChunks, alpha, width);
        layoutFaded.Paint(dc, new Point(0f, riseY));
    }

    private void PaintKeyPoints(DrawingContext dc, float width, ArcDesignTokens tokens, ArcMotionLevel level, float alpha, float riseY)
    {
        if (_textEngine is null) return;
        EnsureAlphaStyles(tokens.Foreground);

        float glyphColW = TldrToggleToken.PointGlyphSize + TldrToggleToken.PointTextGap;
        float linkColW = TldrToggleToken.LinkSize + 10f;
        float textW = MathF.Max(60f, width - glyphColW - linkColW);
        float y = riseY;

        for (int i = 0; i < _points.Count; i++)
        {
            var pt = _points[i];
            string text = pt.Text.ToString();
            float rowH = TldrToggleToken.BodyLineHeight;

            if (text.Length > 0)
            {
                TextLayout layout;
                if (pt.Chunks.Count > 0 && level == ArcMotionLevel.Full)
                {
                    layout = BuildChunkedLayout(text, pt.Chunks, alpha, textW);
                }
                else
                {
                    var style = CreateBodyStyle(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha));
                    layout = _textEngine.CreateLayout(text, new ParagraphStyle { TextStyle = style }, textW);
                }
                rowH = MathF.Max(TldrToggleToken.BodyLineHeight, layout.Height);
                layout.Paint(dc, new Point(glyphColW, y));
            }

            float newRowY = y - riseY;
            if (MathF.Abs(pt.RowY - newRowY) > 0.5f || MathF.Abs(pt.RowHeight - rowH) > 0.5f)
            {
                pt.RowY = newRowY;
                pt.RowHeight = rowH;
                RowBoundsDirty = true;
            }

            // Status glyph: dashed circle while streaming → animated check circle when done
            float gx = TldrToggleToken.PointGlyphSize * 0.5f;
            float gy = y + TldrToggleToken.PointGlyphTopOffset + TldrToggleToken.PointGlyphSize * 0.5f;
            DrawPointStatusGlyph(dc, gx, gy, pt.IsDone ? (float)pt.TickProgress : 0f, tokens, alpha);

            if (Blog && i + 1 < _points.Count)
                dc.FillRect(new Rect(0, y + rowH + 9, width, 1), ArcSpecialAiParts.WithAlpha(tokens.Foreground, .055f * alpha));
            y += rowH + (Blog ? 20f : TldrToggleToken.PointGap);
        }
    }

    private void PaintNote(DrawingContext dc, float width, ArcDesignTokens tokens, float alpha, float riseY)
    {
        if (_textEngine is null || string.IsNullOrEmpty(_noteText)) return;
        var style = CreateBodyStyle(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha));
        var layout = _textEngine.CreateLayout(_noteText, new ParagraphStyle { TextStyle = style }, width);
        layout.Paint(dc, new Point(0f, riseY));
    }

    private void DrawPointStatusGlyph(DrawingContext dc, float cx, float cy, float doneT, ArcDesignTokens tokens, float alpha)
    {
        float r = 6.5f;
        if (doneT < 0.98f)
        {
            // Pending dashed circle (8 short arcs simulated as 8 rounded segments)
            float pendingA = (1f - doneT) * alpha;
            Color dashCol = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.72f * pendingA);
            var stroke = new Stroke(1.35f);
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * (MathF.PI * 2f / 8f) + 0.14f;
                float a1 = a0 + 0.42f;
                dc.DrawLine(
                    new Point(cx + MathF.Cos(a0) * r, cy + MathF.Sin(a0) * r),
                    new Point(cx + MathF.Cos(a1) * r, cy + MathF.Sin(a1) * r),
                    dashCol,
                    stroke);
            }
        }

        if (doneT > 0.02f)
        {
            float s = 0.76f + 0.24f * doneT;
            float checkA = doneT * alpha;
            if (Blog)
            {
                var ink = ArcSpecialAiParts.WithAlpha(tokens.Success, checkA);
                dc.DrawLine(new Point(cx - 4 * s, cy), new Point(cx - 1 * s, cy + 3 * s), ink, new Stroke(1.2f));
                dc.DrawLine(new Point(cx - 1 * s, cy + 3 * s), new Point(cx + 5 * s, cy - 3 * s), ink, new Stroke(1.2f));
                return;
            }
            Color accentFill = ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.14f * checkA);
            Color accentStroke = ArcSpecialAiParts.WithAlpha(tokens.Accent, checkA);
            ArcSpecialAiParts.DrawCircle(dc, cx, cy, r * s, accentFill);
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r * s, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.55f * checkA), new Stroke(1.2f));
            var checkStroke = new Stroke(1.55f);
            dc.DrawLine(new Point(cx - 2.9f * s, cy + 0.2f * s), new Point(cx - 0.8f * s, cy + 2.3f * s), accentStroke, checkStroke);
            dc.DrawLine(new Point(cx - 0.8f * s, cy + 2.3f * s), new Point(cx + 3.2f * s, cy - 2.1f * s), accentStroke, checkStroke);
        }
    }

    private TextLayout BuildChunkedLayout(string text, List<FadingChunk> chunks, float overallAlpha, float width)
    {
        var baseStyle = GetAlphaStyle(overallAlpha);
        var para = new ParagraphStyle { TextStyle = baseStyle, WhiteSpace = WhiteSpace.Normal };
        var builder = _textEngine!.CreateParagraphBuilder(para);

        int cursor = 0;
        for (int i = 0; i < chunks.Count; i++)
        {
            var c = chunks[i];
            int start = Math.Clamp(c.Start, 0, text.Length);
            int end = Math.Clamp(c.Start + c.Length, start, text.Length);
            if (start > cursor)
            {
                builder.AddText(text.Substring(cursor, start - cursor));
            }
            if (end > start)
            {
                double u = Math.Clamp((_now - c.Born) / TldrToggleToken.ChunkFadeSeconds, 0.0, 1.0);
                float chunkAlpha = (float)TldrToggleToken.StandardEase(u) * overallAlpha;
                builder.PushStyle(GetAlphaStyle(chunkAlpha));
                builder.AddText(text.Substring(start, end - start));
                builder.Pop();
            }
            cursor = Math.Max(cursor, end);
        }

        if (cursor < text.Length)
        {
            builder.AddText(text.Substring(cursor));
        }

        var layout = builder.Build();
        layout.Layout(width);
        return layout;
    }

    private double ComputeNaturalHeight(float width, TextEngine? textEngine, ArcDesignTokens tokens)
    {
        if (_mode == TldrBodyVisualMode.Hidden) return 0.0;
        if (_mode == TldrBodyVisualMode.Thinking) return TldrToggleToken.ThinkingHeight;
        if (textEngine is null)
        {
            return _mode switch
            {
                TldrBodyVisualMode.FullArticle => Math.Max(TldrToggleToken.BodyLineHeight, _paragraphs.Count * (TldrToggleToken.BodyLineHeight * 2.5 + TldrToggleToken.ParagraphGap)),
                TldrBodyVisualMode.KeyPoints => Math.Max(TldrToggleToken.BodyLineHeight, _points.Count * (TldrToggleToken.BodyLineHeight * 1.5 + TldrToggleToken.PointGap)),
                TldrBodyVisualMode.Summary => Math.Max(TldrToggleToken.BodyLineHeight, Math.Ceiling(_summaryText.Length / 68.0) * TldrToggleToken.BodyLineHeight),
                _ => TldrToggleToken.BodyLineHeight,
            };
        }

        var style = CreateBodyStyle(tokens.Foreground);
        switch (_mode)
        {
            case TldrBodyVisualMode.FullArticle:
            {
                _paragraphBounds.Clear();
                if (_paragraphs.Count == 0) return TldrToggleToken.BodyLineHeight;
                double sum = 0.0;
                for (int i = 0; i < _paragraphs.Count; i++)
                {
                    var layout = textEngine.CreateLayout(_paragraphs[i].Text, new ParagraphStyle { TextStyle = style }, width);
                    float height = MathF.Max(TldrToggleToken.BodyLineHeight, layout.Height);
                    _paragraphBounds.Add(new ParagraphBounds(_paragraphs[i].Id, (float)sum, height));
                    sum += height;
                    if (i + 1 < _paragraphs.Count) sum += TldrToggleToken.ParagraphGap;
                }
                return sum;
            }
            case TldrBodyVisualMode.Summary:
            {
                if (_summaryText.Length == 0) return TldrToggleToken.BodyLineHeight;
                var layout = textEngine.CreateLayout(_summaryText.ToString(), new ParagraphStyle { TextStyle = style }, width);
                return Math.Max(TldrToggleToken.BodyLineHeight, layout.Height);
            }
            case TldrBodyVisualMode.KeyPoints:
            {
                if (_points.Count == 0) return TldrToggleToken.BodyLineHeight;
                float textW = MathF.Max(60f, width - (TldrToggleToken.PointGlyphSize + TldrToggleToken.PointTextGap) - (TldrToggleToken.LinkSize + 10f));
                double sum = 0.0;
                for (int i = 0; i < _points.Count; i++)
                {
                    var pt = _points[i];
                    float rowH = TldrToggleToken.BodyLineHeight;
                    if (pt.Text.Length > 0)
                    {
                        var layout = textEngine.CreateLayout(pt.Text.ToString(), new ParagraphStyle { TextStyle = style }, textW);
                        rowH = MathF.Max(TldrToggleToken.BodyLineHeight, layout.Height);
                    }
                    pt.RowY = (float)sum;
                    pt.RowHeight = rowH;
                    sum += rowH;
                    if (i + 1 < _points.Count) sum += Blog ? 20f : TldrToggleToken.PointGap;
                }
                RowBoundsDirty = true;
                return sum;
            }
            case TldrBodyVisualMode.Note:
            {
                if (string.IsNullOrEmpty(_noteText)) return TldrToggleToken.BodyLineHeight;
                var layout = textEngine.CreateLayout(_noteText, new ParagraphStyle { TextStyle = style }, width);
                return Math.Max(TldrToggleToken.BodyLineHeight, layout.Height);
            }
            default:
                return TldrToggleToken.BodyLineHeight;
        }
    }

    private double ComputeHighlightOpacity()
    {
        if (!_highlightActive) return 0.0;
        double t = _highlightElapsed;
        if (t < TldrToggleToken.HighlightFadeIn)
        {
            return TldrToggleToken.StandardEase(t / TldrToggleToken.HighlightFadeIn);
        }
        t -= TldrToggleToken.HighlightFadeIn;
        if (t < TldrToggleToken.HighlightHold)
        {
            return 1.0;
        }
        t -= TldrToggleToken.HighlightHold;
        if (t < TldrToggleToken.HighlightFadeOut)
        {
            return 1.0 - TldrToggleToken.StandardEase(t / TldrToggleToken.HighlightFadeOut);
        }
        return 0.0;
    }

    private void EnsureAlphaStyles(Color baseColor)
    {
        uint stamp = TldrToggleToken.PackRgba(baseColor);
        if (_fgStamp == stamp && _alphaStyles[AlphaSteps] is not null) return;
        _fgStamp = stamp;
        for (int i = 0; i <= AlphaSteps; i++)
        {
            float a = i / (float)AlphaSteps;
            _alphaStyles[i] = CreateBodyStyle(ArcSpecialAiParts.WithAlpha(baseColor, a));
        }
    }

    private TextStyle GetAlphaStyle(float alpha)
    {
        int idx = Math.Clamp((int)MathF.Round(alpha * AlphaSteps), 0, AlphaSteps);
        return _alphaStyles[idx]!;
    }

    private TextStyle CreateBodyStyle(Color color) => new()
    {
        FontFamilies = TldrToggleToken.UiFonts,
        FontSize = Blog ? 13 : TldrToggleToken.BodyFontSize,
        LineHeight = new AwAUI.Text.LineHeight(new PixelLineHeight(Blog ? 22 : TldrToggleToken.BodyLineHeight)),
        FontWeight = FontWeight.Normal,
        Color = color,
    };

    internal static int FindParagraphNumber(IReadOnlyList<TldrParagraph> paragraphs, string? sourceId)
    {
        if (string.IsNullOrEmpty(sourceId)) return 0;
        for (int i = 0; i < paragraphs.Count; i++)
        {
            if (string.Equals(paragraphs[i].Id, sourceId, StringComparison.Ordinal))
            {
                return i + 1;
            }
        }
        return 0;
    }
}

/// <summary>
/// Retained zero-DOM-rebuild footer status indicator for <see cref="TldrToggle"/>:
/// semantic glyph (FileText / Sparkles / Check / Square / CircleAlert) plus crossfading status word
/// that shimmers calmly while Thinking or Writing.
/// </summary>
internal sealed class TldrToggleStatusEngine
{
    internal bool Blog { get; set; }
    private static readonly ParagraphStyle s_blogStatusPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = TldrToggleToken.UiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
    private static readonly Stroke s_stroke14 = new(1.4f);
    private static readonly Stroke s_stroke16 = new(1.6f);
    private static readonly Stroke s_stroke11 = new(1.1f);
    private static readonly ParagraphStyle s_statusPara = new()
    {
        TextStyle = CreateStatusStyle(Color.Black),
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private TldrTogglePhase _phase = TldrTogglePhase.Idle;
    private string _text = "Full article";
    private string? _leavingText;
    private double _fade = 1.0;
    private bool _fading;
    private double _shimmerPhase;
    private TextEngine? _cachedEngine;
    private TextLayout? _curLayout;
    private string? _cachedCurText;
    private float _cachedCurW;
    private TextLayout? _leaveLayout;
    private string? _cachedLeaveText;
    private float _cachedLeaveW;

    public TldrTogglePhase Phase => _phase;
    internal bool IsSwitchingStatus => _fading;
    public string Text => _text;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level) =>
        _fading || ((_phase is TldrTogglePhase.Thinking or TldrTogglePhase.Writing) && level == ArcMotionLevel.Full);

    public bool SetStatus(TldrTogglePhase phase, string text, ArcMotionLevel level, bool animate)
    {
        text ??= string.Empty;
        if (_phase == phase && string.Equals(_text, text, StringComparison.Ordinal)) return false;

        if (animate && level == ArcMotionLevel.Full && _text.Length > 0)
        {
            _leavingText = _text;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leavingText = null;
            _fade = 1.0;
            _fading = false;
        }

        _phase = phase;
        _text = text;
        if (phase is TldrTogglePhase.Thinking or TldrTogglePhase.Writing)
        {
            _shimmerPhase = 0.0;
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_fading)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fade = 1.0;
                _leavingText = null;
                _fading = false;
            }
            else
            {
                _fade = Math.Min(1.0, _fade + dt / TldrToggleToken.StatusSwapSeconds);
                if (_fade >= 1.0)
                {
                    _fade = 1.0;
                    _leavingText = null;
                    _fading = false;
                }
            }
            changed = true;
        }

        if ((_phase is TldrTogglePhase.Thinking or TldrTogglePhase.Writing) && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt / TldrToggleToken.ShimmerPeriodSeconds) % 1.0;
            changed = true;
        }

        return changed;
    }

    public void Snap()
    {
        _leavingText = null;
        _fade = 1.0;
        _fading = false;
        _shimmerPhase = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine, ArcMotionLevel level)
    {
        PaintCount++;
        float h = bounds.Height;
        if (h <= 1f || bounds.Width <= 1f) return;

        float glyphSize = TldrToggleToken.StatusGlyphSize;
        float cx = glyphSize * 0.5f;
        float cy = h * 0.5f;

        Color glyphColor = _phase switch
        {
            TldrTogglePhase.Thinking or TldrTogglePhase.Writing => tokens.Accent,
            TldrTogglePhase.Done => tokens.Success,
            TldrTogglePhase.Failed => tokens.Danger,
            _ => tokens.TextMuted,
        };

        DrawStatusGlyph(dc, cx, cy, _phase, glyphColor, level == ArcMotionLevel.Full ? _shimmerPhase : 0.0);

        if (textEngine is null) return;
        float textX = glyphSize + (Blog ? 4 : TldrToggleToken.FooterGap);
        float maxRoom = MathF.Max(1f, bounds.Width - textX);

        if (!ReferenceEquals(_cachedEngine, textEngine))
        {
            _cachedEngine = textEngine;
            _curLayout = null;
            _leaveLayout = null;
        }

        if (_leavingText is not null && _fade < 0.999)
        {
            float outA = (float)(1.0 - TldrToggleToken.StandardEase(_fade));
            if (outA > 0.01f)
            {
                if (_leaveLayout is null || !string.Equals(_cachedLeaveText, _leavingText, StringComparison.Ordinal) || MathF.Abs(_cachedLeaveW - maxRoom) >= 0.5f)
                {
                    _leaveLayout = textEngine.CreateLayout(_leavingText, Blog ? s_blogStatusPara : s_statusPara, maxRoom);
                    _cachedLeaveText = _leavingText;
                    _cachedLeaveW = maxRoom;
                }
                _leaveLayout.Paint(dc, new Point(textX, (h - _leaveLayout.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, outA)));
            }
        }

        if (_text.Length > 0)
        {
            float inA = _fading ? (float)TldrToggleToken.StandardEase(_fade) : 1f;
            Color textCol;
            if (_phase is TldrTogglePhase.Thinking or TldrTogglePhase.Writing && level == ArcMotionLevel.Full)
            {
                float wave = 0.5f + 0.5f * MathF.Sin((float)(_shimmerPhase * Math.PI * 2.0));
                textCol = TldrToggleToken.LerpColor(tokens.TextMuted, tokens.Foreground, 0.25f + 0.55f * wave);
            }
            else if (_phase == TldrTogglePhase.Failed)
            {
                textCol = tokens.Danger;
            }
            else if (_phase == TldrTogglePhase.Done)
            {
                textCol = tokens.TextSecondary;
            }
            else
            {
                textCol = tokens.TextMuted;
            }

            if (_curLayout is null || !string.Equals(_cachedCurText, _text, StringComparison.Ordinal) || MathF.Abs(_cachedCurW - maxRoom) >= 0.5f)
            {
                _curLayout = textEngine.CreateLayout(_text, Blog ? s_blogStatusPara : s_statusPara, maxRoom);
                _cachedCurText = _text;
                _cachedCurW = maxRoom;
            }
            _curLayout.Paint(dc, new Point(textX, (h - _curLayout.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(textCol, inA)));
        }
    }

    private static void DrawStatusGlyph(DrawingContext dc, float cx, float cy, TldrTogglePhase phase, Color color, double phaseTime)
    {
        var stroke = s_stroke14;
        switch (phase)
        {
            case TldrTogglePhase.Thinking:
            case TldrTogglePhase.Writing:
            {
                float pulse = 0.88f + 0.12f * MathF.Sin((float)(phaseTime * Math.PI * 2.0));
                float r = 5.4f * pulse;
                float inner = r * 0.34f;
                var pb = new PathBuilder();
                pb.MoveTo(cx, cy - r);
                pb.LineTo(cx + inner, cy - inner);
                pb.LineTo(cx + r, cy);
                pb.LineTo(cx + inner, cy + inner);
                pb.LineTo(cx, cy + r);
                pb.LineTo(cx - inner, cy + inner);
                pb.LineTo(cx - r, cy);
                pb.LineTo(cx - inner, cy - inner);
                pb.Close();
                dc.FillPath(pb.ToPath(), color);
                break;
            }
            case TldrTogglePhase.Done:
            {
                dc.DrawLine(new Point(cx - 4.2f, cy + 0.4f), new Point(cx - 1.2f, cy + 3.4f), color, s_stroke16);
                dc.DrawLine(new Point(cx - 1.2f, cy + 3.4f), new Point(cx + 4.4f, cy - 3.0f), color, s_stroke16);
                break;
            }
            case TldrTogglePhase.Stopped:
            {
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4f, cy - 4f, 8f, 8f), 1.6f), color, stroke);
                break;
            }
            case TldrTogglePhase.Failed:
            {
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 5.5f, color, stroke);
                dc.DrawLine(new Point(cx, cy - 2.6f), new Point(cx, cy + 0.6f), color, stroke);
                ArcSpecialAiParts.DrawCircle(dc, cx, cy + 2.8f, 0.9f, color);
                break;
            }
            default:
            {
                // FileText glyph
                dc.StrokeRoundRect(new RoundRect(new Rect(cx - 4.2f, cy - 5.2f, 8.4f, 10.4f), 1.5f), color, stroke);
                dc.DrawLine(new Point(cx - 2.2f, cy - 1.6f), new Point(cx + 2.2f, cy - 1.6f), color, s_stroke11);
                dc.DrawLine(new Point(cx - 2.2f, cy + 1.4f), new Point(cx + 1.4f, cy + 1.4f), color, s_stroke11);
                break;
            }
        }
    }

    private static TextStyle CreateStatusStyle(Color color) => new()
    {
        FontFamilies = TldrToggleToken.UiFonts,
        FontSize = TldrToggleToken.FooterFontSize,
        FontWeight = FontWeight.Medium,
        Color = color,
    };
}

/// <summary>
/// Retained zero-DOM-rebuild word &amp; reading-time reduction pill renderer
/// (e.g. <c>"-74% · ~1 min saved"</c>) with smooth fade in/out.
/// </summary>
internal sealed class TldrToggleReductionEngine
{
    private static readonly Stroke s_borderStroke = new(1f);
    private static readonly ParagraphStyle s_pillPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = TldrToggleToken.UiFonts,
            FontSize = 11f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private string _text = string.Empty;
    private double _opacity;
    private double _targetOpacity;
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedRoom;

    public string Text => _text;
    public double Opacity => _opacity;
    public int PaintCount { get; private set; }

    public bool IsAnimating => Math.Abs(_opacity - _targetOpacity) > 0.01;

    public void Update(string text, ArcMotionLevel level, bool animate)
    {
        bool visible = !string.IsNullOrEmpty(text);
        if (visible) _text = text;
        _targetOpacity = visible ? 1.0 : 0.0;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _opacity = _targetOpacity;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            _opacity = _targetOpacity;
            return true;
        }
        double step = dt / TldrToggleToken.StatusSwapSeconds;
        _opacity = _targetOpacity > _opacity
            ? Math.Min(_targetOpacity, _opacity + step)
            : Math.Max(_targetOpacity, _opacity - step);
        return true;
    }

    public void Snap() => _opacity = _targetOpacity;

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (_opacity <= 0.02 || string.IsNullOrEmpty(_text) || textEngine is null || bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        float a = (float)TldrToggleToken.StandardEase(_opacity);
        var (fill, border, fg) = TldrToggleToken.ReductionPillPalette(tokens);
        float room = MathF.Max(1f, bounds.Width - 16f);
        if (_cachedLayout is null || !ReferenceEquals(_cachedEngine, textEngine)
            || !string.Equals(_cachedText, _text, StringComparison.Ordinal)
            || MathF.Abs(_cachedRoom - room) >= 0.5f)
        {
            _cachedEngine = textEngine;
            _cachedLayout = textEngine.CreateLayout(_text, s_pillPara, room);
            _cachedText = _text;
            _cachedRoom = room;
        }
        var layout = _cachedLayout;
        float textW = layout.MaxIntrinsicWidth > 0f ? MathF.Min(room, layout.MaxIntrinsicWidth) : layout.Width;
        float pillW = MathF.Min(bounds.Width, textW + 16f);
        float pillH = MathF.Min(bounds.Height, 22f);
        float py = (bounds.Height - pillH) * 0.5f;
        var rect = new Rect(0f, py, pillW, pillH);

        dc.FillRoundRect(new RoundRect(rect, pillH * 0.5f), ArcSpecialAiParts.WithAlpha(fill, fill.A * a));
        dc.StrokeRoundRect(new RoundRect(rect, pillH * 0.5f), ArcSpecialAiParts.WithAlpha(border, border.A * a), s_borderStroke);
        layout.Paint(dc, new Point(8f, py + (pillH - layout.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(fg, a)));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild Copy → Check spring-morph button renderer for <see cref="TldrToggle"/>.
/// </summary>
internal sealed class TldrToggleCopyEngine
{
    private static readonly Stroke s_copyStroke = new(1.3f);
    private static readonly Stroke s_checkStroke = new(1.6f);
    private static readonly ParagraphStyle s_copyPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = TldrToggleToken.UiFonts,
            FontSize = TldrToggleToken.ActionFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private bool _copied;
    private double _holdElapsed;
    private double _morph;
    private double _morphVel;
    private string _copyLabel = "Copy";
    private string _copiedLabel = "Copied";
    private TextEngine? _cachedEngine;
    private TextLayout? _cachedLayout;
    private string? _cachedText;
    private float _cachedRoom;

    public bool IsCopied => _copied;
    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public void SetLabels(string copyLabel, string copiedLabel)
    {
        _copyLabel = string.IsNullOrEmpty(copyLabel) ? "Copy" : copyLabel;
        _copiedLabel = string.IsNullOrEmpty(copiedLabel) ? "Copied" : copiedLabel;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copied) return true;
        double target = _copied ? 1.0 : 0.0;
        return level == ArcMotionLevel.Full
            && (Math.Abs(_morph - target) > 0.01 || Math.Abs(_morphVel) > 0.01);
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
            if (_holdElapsed >= TldrToggleToken.CopyHoldSeconds)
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
        else if (TldrToggleToken.StepCriticallyDamped(ref _morph, ref _morphVel, target, dt, TldrToggleToken.CopyMorphOmega, 0.005, 0.005))
        {
            changed = true;
        }

        return changed;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        float h = bounds.Height;
        if (h <= 1f || bounds.Width <= 1f) return;

        float m = (float)Math.Clamp(_morph, 0.0, 1.0);
        float glyphSize = TldrToggleToken.ActionGlyphSize;
        float cx = glyphSize * 0.5f;
        float cy = h * 0.5f;

        Color copyCol = tokens.TextSecondary;
        Color checkCol = tokens.Success;

        // Morph Copy icon out
        float copyA = 1f - m;
        if (copyA > 0.02f)
        {
            float s = 0.72f + 0.28f * copyA;
            Color c = ArcSpecialAiParts.WithAlpha(copyCol, copyA);
            float rw = 6.8f * s;
            float rh = 7.4f * s;
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 1.4f * s, cy - 1.8f * s, rw, rh), 1.6f * s), c, s_copyStroke);
            dc.DrawLine(new Point(cx - 4.4f * s, cy + 2.2f * s), new Point(cx - 4.4f * s, cy - 4.6f * s), c, s_copyStroke);
            dc.DrawLine(new Point(cx - 4.4f * s, cy - 4.6f * s), new Point(cx + 1.8f * s, cy - 4.6f * s), c, s_copyStroke);
        }

        // Morph Check icon in
        if (m > 0.02f)
        {
            float s = 0.72f + 0.28f * m;
            Color c = ArcSpecialAiParts.WithAlpha(checkCol, m);
            dc.DrawLine(new Point(cx - 3.6f * s, cy + 0.2f * s), new Point(cx - 1.0f * s, cy + 2.8f * s), c, s_checkStroke);
            dc.DrawLine(new Point(cx - 1.0f * s, cy + 2.8f * s), new Point(cx + 4.0f * s, cy - 2.6f * s), c, s_checkStroke);
        }

        if (textEngine is null || bounds.Width <= glyphSize + 6f) return;
        float textX = glyphSize + 6f;
        float room = MathF.Max(1f, bounds.Width - textX);
        string activeLabel = m >= 0.5f ? _copiedLabel : _copyLabel;
        Color textCol = m >= 0.5f ? checkCol : copyCol;
        if (_cachedLayout is null || !ReferenceEquals(_cachedEngine, textEngine)
            || !string.Equals(_cachedText, activeLabel, StringComparison.Ordinal)
            || MathF.Abs(_cachedRoom - room) >= 0.5f)
        {
            _cachedEngine = textEngine;
            _cachedLayout = textEngine.CreateLayout(activeLabel, s_copyPara, room);
            _cachedText = activeLabel;
            _cachedRoom = room;
        }
        _cachedLayout.Paint(dc, new Point(textX, (h - _cachedLayout.Height) * 0.5f), new Paint(textCol));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild alert message renderer for failed summarization runs.
/// </summary>
internal sealed class TldrToggleAlertTextEngine
{
    private string _message = string.Empty;

    public string Message => _message;
    public int PaintCount { get; private set; }

    public void SetMessage(string message) => _message = message ?? string.Empty;

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, TextEngine? textEngine)
    {
        PaintCount++;
        if (textEngine is null || string.IsNullOrEmpty(_message) || bounds.Width <= 1f || bounds.Height <= 1f) return;

        var style = new TextStyle
        {
            FontFamilies = TldrToggleToken.UiFonts,
            FontSize = 13f,
            LineHeight = new AwAUI.Text.LineHeight(new PixelLineHeight(19f)),
            FontWeight = FontWeight.Normal,
            Color = tokens.Foreground,
        };
        var layout = textEngine.CreateLayout(_message, new ParagraphStyle { TextStyle = style }, bounds.Width);
        layout.Paint(dc, new Point(0f, MathF.Max(0f, (bounds.Height - layout.Height) * 0.5f)));
    }
}
