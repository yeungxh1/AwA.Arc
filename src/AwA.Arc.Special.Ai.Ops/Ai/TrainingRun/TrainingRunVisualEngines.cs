using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained header engine for <see cref="TrainingRun"/>: 24px base-model SVG mark or rounded AccentSubtle monogram,
/// truncated title + subtitle (<c>Model · Details</c>), and right-side live spinner / semantic status glyph +
/// 160 ms crossfading status word. Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class TrainingRunHeaderEngine
{
    internal bool Triage { get; set; }
    private TextEngine? _lastEngine;
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, float MaxW, bool Wrap), TextLayout> _textCache = new(32);

    private string _title = string.Empty;
    private string _subtitle = string.Empty;
    private TrainingRunModel? _model;
    private TrainingRunStatus _status = TrainingRunStatus.Queued;
    private string _statusWord = "Queued";
    private string? _prevStatusWord;
    private double _swapProgress = 1.0;
    private double _spinAngleDeg;
    private double _pulsePhase;

    internal bool Deployed { get; set; }
    public string StatusWord => _statusWord;
    public double SpinAngleDegrees => _spinAngleDeg;
    public bool IsSpinning => _status == TrainingRunStatus.Running;

    public bool IsAnimating(ArcMotionLevel motionLevel)
    {
        if (motionLevel == ArcMotionLevel.Off)
        {
            return false;
        }
        if (_status == TrainingRunStatus.Running)
        {
            return true;
        }
        return _swapProgress < 1.0 && motionLevel == ArcMotionLevel.Full;
    }

    public void Sync(
        string title,
        string subtitle,
        TrainingRunModel? model,
        TrainingRunStatus status,
        string statusWord,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        _title = title ?? string.Empty;
        _subtitle = subtitle ?? string.Empty;
        _model = model;
        _status = status;

        statusWord ??= string.Empty;
        if (!string.Equals(_statusWord, statusWord, StringComparison.Ordinal))
        {
            if (instant || string.IsNullOrEmpty(_statusWord) || motionLevel != ArcMotionLevel.Full)
            {
                _prevStatusWord = null;
                _statusWord = statusWord;
                _swapProgress = 1.0;
            }
            else
            {
                _prevStatusWord = _statusWord;
                _statusWord = statusWord;
                _swapProgress = 0.0;
            }
        }
    }

    public void Snap()
    {
        _prevStatusWord = null;
        _swapProgress = 1.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (_status == TrainingRunStatus.Running)
        {
            if (motionLevel == ArcMotionLevel.Full)
            {
                _spinAngleDeg = (_spinAngleDeg + dt * (360.0 / TrainingRunTokens.SpinnerTurnSeconds)) % 360.0;
                _pulsePhase = (_pulsePhase + dt) % TrainingRunTokens.PulsePeriodSeconds;
                dirty = true;
            }
            else if (motionLevel == ArcMotionLevel.Reduced)
            {
                _pulsePhase = (_pulsePhase + dt) % TrainingRunTokens.PulsePeriodSeconds;
                dirty = true;
            }
        }

        if (_swapProgress < 1.0)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _swapProgress = 1.0;
                _prevStatusWord = null;
                dirty = true;
            }
            else
            {
                _swapProgress = Math.Min(1.0, _swapProgress + dt / TrainingRunTokens.CrossfadeSeconds);
                if (_swapProgress >= 1.0)
                {
                    _prevStatusWord = null;
                }
                dirty = true;
            }
        }

        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 520f;
        if (!Triage) return new Size(w, TrainingRunTokens.HeadHeight);
        return new Size(w, w <= TrainingRunTokens.TriageStackWidth ? 44f : w < 332f ? 50f : 40f);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        var text = ctx.TextEngine;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        EnsureEngine(text);

        bool stack = Triage && bounds.Width <= TrainingRunTokens.TriageStackWidth;
        float cy = bounds.Y + (stack ? 12f : bounds.Height * 0.5f);

        // 1. Model mark (24px) or monogram badge
        float markSize = TrainingRunTokens.MarkSize;
        var markRect = new Rect(bounds.X, cy - markSize * 0.5f, markSize, markSize);
        if (_model?.Mark is { } svg)
        {
            Color tint = _model.MarkColor ?? tokens.Foreground;
            svg.Draw(dc, markRect, new SvgRenderOptions { CurrentColor = tint });
        }
        else if (_model is { Name.Length: > 0 } m)
        {
            dc.FillRoundRect(new RoundRect(markRect, TrainingRunTokens.MarkCornerRadius), tokens.AccentSubtle);
            string initial = MonogramOf(m.Name);
            var monoLayout = GetLayout(text, initial, 12f, FontWeight.Medium);
            monoLayout.Paint(dc, new Point(markRect.X + (markSize - monoLayout.Width) * 0.5f, markRect.Y + (markSize - monoLayout.Height) * 0.5f), new Paint(tokens.AccentStrong));
        }
        else
        {
            dc.FillRoundRect(new RoundRect(markRect, TrainingRunTokens.MarkCornerRadius), tokens.AccentSubtle);
            TrainingRunIcons.PaintIcon24(dc, TrainingRunIcons.Sparkles24, new Rect(markRect.X + 4f, markRect.Y + 4f, 16f, 16f), tokens.AccentStrong, 1.85f);
        }

        // 2. Right-side status indicator (glyph/spinner + crossfading word)
        var statusLayout = GetLayout(text, _statusWord, Triage ? 12f : 13f, FontWeight.Medium);
        float statusWordW = statusLayout.Width;
        if (_prevStatusWord is not null)
        {
            var prevLayout = GetLayout(text, _prevStatusWord, Triage ? 12f : 13f, FontWeight.Medium);
            statusWordW = MathF.Max(statusWordW, prevLayout.Width);
        }
        float glyphSize = TrainingRunTokens.StatusGlyphSize;
        float statusBlockW = glyphSize + TrainingRunTokens.StatusGap + statusWordW;
        float statusLeft = bounds.Right - statusBlockW - (Triage ? 10f : 0f);
        var glyphBox = new Rect(statusLeft, cy - glyphSize * 0.5f, glyphSize, glyphSize);
        Color statusColor = TrainingRunTokens.StatusColor(_status, tokens);
        if (Triage)
        {
            statusColor = _status switch
            {
                TrainingRunStatus.Running => TrainingRunTokens.TriageBlue(tokens),
                TrainingRunStatus.Failed => tokens.Danger,
                TrainingRunStatus.Completed => tokens.Success,
                _ => tokens.TextSecondary,
            };
            var tag = new RoundRect(new Rect(statusLeft - 10f, cy - 12f, statusBlockW + 20f, 24f), 12f);
            dc.FillRoundRect(tag, ArcSpecialAiParts.WithAlpha(statusColor, .065f));
            dc.StrokeRoundRect(tag, ArcSpecialAiParts.WithAlpha(statusColor, .15f), new Stroke(1f));
        }
        Color labelInk = Triage ? statusColor : tokens.Foreground;

        if (_status == TrainingRunStatus.Running)
        {
            float op = motionLevel == ArcMotionLevel.Reduced ? TrainingRunTokens.BreathingOpacity(_pulsePhase) : 1f;
            float angle = motionLevel == ArcMotionLevel.Full ? (float)_spinAngleDeg : 0f;
            TrainingRunIcons.PaintSpinner16(dc, glyphBox, statusColor, angle, op);
        }
        else
        {
            if (Triage && Deployed) TrainingRunIcons.Rocket.Draw(dc, glyphBox, new SvgRenderOptions { CurrentColor = statusColor });
            else TrainingRunIcons.PaintIcon24(dc, TrainingRunIcons.ForStatus(_status), glyphBox, statusColor, 2f);
        }

        float wordX = statusLeft + glyphSize + TrainingRunTokens.StatusGap;
        if (_prevStatusWord is not null && _swapProgress < 1.0)
        {
            double ease = TrainingRunTokens.StandardEase(_swapProgress);
            var prevLayout = GetLayout(text, _prevStatusWord, Triage ? 12f : 13f, FontWeight.Medium);
            float outY = cy - prevLayout.Height * 0.5f - (float)(2.0 * ease);
            prevLayout.Paint(dc, new Point(wordX, outY), new Paint(ArcSpecialAiParts.WithAlpha(labelInk, (float)(1.0 - ease))));

            float inY = cy - statusLayout.Height * 0.5f + (float)(2.0 * (1.0 - ease));
            statusLayout.Paint(dc, new Point(wordX, inY), new Paint(ArcSpecialAiParts.WithAlpha(labelInk, (float)ease)));
        }
        else
        {
            statusLayout.Paint(dc, new Point(wordX, cy - statusLayout.Height * 0.5f), new Paint(labelInk));
        }

        // 3. Title & Subtitle in remaining center width
        float textLeft = bounds.X + markSize + (stack ? 8f : TrainingRunTokens.HeadGap);
        float textMaxW = MathF.Max(1f, statusLeft - textLeft - (Triage ? stack ? 18f : 22f : TrainingRunTokens.HeadGap));

        var titleLayout = GetLayout(text, _title, Triage ? 13f : TrainingRunTokens.TitleFontSize, FontWeight.Medium, textMaxW);
        if (!string.IsNullOrEmpty(_subtitle))
        {
            var subLayout = GetLayout(text, _subtitle, Triage ? 12f : TrainingRunTokens.SubtitleFontSize, FontWeight.Normal,
                stack ? bounds.Width : textMaxW, wrap: Triage && !stack && bounds.Height > 44f);
            if (Triage)
            {
                float titleY = stack ? cy : cy - (bounds.Height > 44f ? 18f : 9f);
                titleLayout.Paint(dc, new Point(textLeft, titleY - titleLayout.Height * .5f), new Paint(tokens.Foreground));
                float subY = stack ? bounds.Y + 35f - subLayout.Height * .5f
                    : bounds.Height > 44f ? titleY + 7f : titleY + 16f - subLayout.Height * .5f;
                subLayout.Paint(dc, new Point(stack ? bounds.X : textLeft, subY), new Paint(tokens.TextMuted));
                return;
            }
            float totalH = titleLayout.Height + 1f + subLayout.Height;
            float topY = cy - totalH * 0.5f;
            titleLayout.Paint(dc, new Point(textLeft, topY), new Paint(tokens.Foreground));
            subLayout.Paint(dc, new Point(textLeft, topY + titleLayout.Height + 1f), new Paint(tokens.TextMuted));
        }
        else
        {
            titleLayout.Paint(dc, new Point(textLeft, cy - titleLayout.Height * 0.5f), new Paint(tokens.Foreground));
        }
    }

    private static string MonogramOf(string name)
    {
        foreach (char c in name)
        {
            if (char.IsLetterOrDigit(c))
            {
                return char.ToUpper(c, CultureInfo.InvariantCulture).ToString();
            }
        }
        return "?";
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, float size, FontWeight weight, float maxW = float.PositiveInfinity, bool wrap = false)
    {
        float quantW = float.IsFinite(maxW) ? MathF.Round(maxW) : float.PositiveInfinity;
        var key = (text, size, weight, quantW, wrap);
        if (_textCache.TryGetValue(key, out var layout)) return layout;
        var style = new TextStyle
        {
            FontFamilies = TrainingRunTokens.UiFonts,
            FontSize = size,
            LetterSpacing = Triage && size == 12f && weight == FontWeight.Normal ? .3f : 0f,
            FontWeight = weight,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = wrap ? 2 : 1,
            Ellipsis = float.IsFinite(quantW) ? "…" : null,
        };
        layout = engine.CreateLayout(text, para, quantW);
        if (_textCache.Count > 64) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Retained rolling odometer wheel readout (1:1 port of <c>TrainingRunReadout</c> + <c>RollingDigits</c>):
/// smoothly rolls individual digit wheels using shortest-turn interpolation in Full motion, snaps in Reduced/Off,
/// and paints zero-allocation tabular figures (<c>tnum</c>) directly onto <see cref="DrawingContext"/>.
/// </summary>
internal sealed class TrainingRunRollingReadout
{
    private const int MaxChars = 24;
    private readonly char[] _targetChars = new char[MaxChars];
    private readonly double[] _wheelPos = new double[MaxChars];
    private readonly double[] _wheelStart = new double[MaxChars];
    private readonly double[] _wheelTarget = new double[MaxChars];
    private int _charCount;
    private double _rollElapsed = 1.0;
    private bool _rolling;
    private string _text = "–";

    public string Text => _text;
    public bool IsRolling => _rolling;

    public void SetText(string text, ArcMotionLevel motionLevel, bool instant)
    {
        text ??= "–";
        if (string.Equals(_text, text, StringComparison.Ordinal))
        {
            return;
        }
        string prev = _text;
        _text = text;

        int newLen = Math.Min(text.Length, MaxChars);
        bool animate = !instant && motionLevel == ArcMotionLevel.Full && prev.Length == newLen && !string.IsNullOrEmpty(prev);

        bool anyDigitMoved = false;
        for (int i = 0; i < newLen; i++)
        {
            char c = text[i];
            _targetChars[i] = c;
            if (c >= '0' && c <= '9')
            {
                int targetDigit = c - '0';
                if (animate && prev[i] >= '0' && prev[i] <= '9')
                {
                    double currentPos = _rolling ? _wheelPos[i] : (prev[i] - '0');
                    double modCur = ((currentPos % 10.0) + 10.0) % 10.0;
                    double diff = targetDigit - modCur;
                    // Shortest-turn modular delta in [-5, +5]
                    if (diff > 5.0) diff -= 10.0;
                    else if (diff < -5.0) diff += 10.0;
                    _wheelStart[i] = currentPos;
                    _wheelTarget[i] = currentPos + diff;
                    _wheelPos[i] = currentPos;
                    if (Math.Abs(diff) > 0.001)
                    {
                        anyDigitMoved = true;
                    }
                }
                else
                {
                    _wheelStart[i] = targetDigit;
                    _wheelTarget[i] = targetDigit;
                    _wheelPos[i] = targetDigit;
                }
            }
            else
            {
                _wheelStart[i] = 0.0;
                _wheelTarget[i] = 0.0;
                _wheelPos[i] = 0.0;
            }
        }
        _charCount = newLen;

        if (anyDigitMoved)
        {
            _rollElapsed = 0.0;
            _rolling = true;
        }
        else
        {
            _rolling = false;
            _rollElapsed = 1.0;
        }
    }

    public void Snap()
    {
        for (int i = 0; i < _charCount; i++)
        {
            _wheelPos[i] = _wheelTarget[i];
        }
        _rolling = false;
        _rollElapsed = 1.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_rolling) return false;
        if (motionLevel != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }

        _rollElapsed += dt;
        double rawT = Math.Clamp(_rollElapsed / TrainingRunTokens.ReadoutRollSeconds, 0.0, 1.0);
        double eased = TrainingRunTokens.StandardEase(rawT);
        for (int i = 0; i < _charCount; i++)
        {
            _wheelPos[i] = _wheelStart[i] + (_wheelTarget[i] - _wheelStart[i]) * eased;
        }
        if (rawT >= 1.0)
        {
            Snap();
        }
        return true;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Point origin,
        float maxWidth,
        Color color,
        TextLayout[] digitLayouts,
        float digitCellW,
        float lineH,
        Dictionary<string, TextLayout> glyphCache,
        FontWeight weight,
        float fontSize)
    {
        float x = origin.X;
        float clipRight = origin.X + maxWidth;

        dc.Save();
        dc.ClipRect(new Rect(origin.X, origin.Y, MathF.Max(0f, maxWidth), lineH));

        for (int i = 0; i < _charCount; i++)
        {
            if (x >= clipRight) break;
            char c = _targetChars[i];
            if (c >= '0' && c <= '9')
            {
                if (_rolling && Math.Abs(_wheelPos[i] - _wheelTarget[i]) > 0.001)
                {
                    double pos = _wheelPos[i];
                    int baseDigit = (int)Math.Floor(pos);
                    double frac = pos - baseDigit;
                    int d0 = ((baseDigit % 10) + 10) % 10;
                    int d1 = (d0 + 1) % 10;

                    var l0 = digitLayouts[d0];
                    var l1 = digitLayouts[d1];
                    float y0 = origin.Y - (float)(frac * lineH);
                    float y1 = y0 + lineH;
                    float x0 = x + (digitCellW - l0.Width) * 0.5f;
                    float x1 = x + (digitCellW - l1.Width) * 0.5f;
                    l0.Paint(dc, new Point(x0, y0), new Paint(ArcSpecialAiParts.WithAlpha(color, (float)(1.0 - frac * 0.55))));
                    l1.Paint(dc, new Point(x1, y1), new Paint(ArcSpecialAiParts.WithAlpha(color, (float)(0.45 + frac * 0.55))));
                }
                else
                {
                    var dl = digitLayouts[c - '0'];
                    dl.Paint(dc, new Point(x + (digitCellW - dl.Width) * 0.5f, origin.Y), new Paint(color));
                }
                x += digitCellW;
            }
            else
            {
                string s = CharString(c);
                if (!glyphCache.TryGetValue(s, out var ml))
                {
                    var style = new TextStyle
                    {
                        FontFamilies = TrainingRunTokens.UiFonts,
                        FontSize = fontSize,
                        FontWeight = weight,
                        Color = Color.Black,
                    };
                    ml = engine.CreateLayout(s, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
                    if (glyphCache.Count > 64) glyphCache.Clear();
                    glyphCache[s] = ml;
                }
                ml.Paint(dc, new Point(x, origin.Y), new Paint(color));
                x += c == ' ' ? fontSize * .26f : ml.Width;
            }
        }

        dc.Restore();
    }

    private static string CharString(char c) => c switch
    {
        ' ' => " ",
        ',' => ",",
        '.' => ".",
        '/' => "/",
        '-' => "-",
        '–' => "–",
        'e' => "e",
        'h' => "h",
        'm' => "m",
        's' => "s",
        _ => c.ToString(),
    };
}

/// <summary>
/// Retained 4-cell KPI stats / completion results grid for <see cref="TrainingRun"/>:
/// renders Step, Learning rate, Elapsed, and ETA with rolling tabular digit wheels during live runs,
/// and crossfades smoothly into up to 4 <see cref="TrainingRunMetric"/> results on completion while keeping
/// identical reserved height (4 columns wide, 2×2 below 440 px). Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class TrainingRunStatsEngine
{
    internal bool Triage { get; set; }
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly TrainingRunRollingReadout[] _readouts =
    [
        new(), new(), new(), new(),
    ];
    private readonly string[] _statLabels = new string[4];
    private readonly TrainingRunMetric?[] _metrics = new TrainingRunMetric?[4];

    private bool _showsMetrics;
    private bool _isNarrow;
    private double _fadeAlpha = 1.0;

    // Text layout caches
    private TextEngine? _lastEngine;
    private readonly TextLayout[] _digitLayouts = new TextLayout[10];
    private bool _digitsReady;
    private float _digitCellW = 9f;
    private float _valueLineH = 20f;
    private readonly Dictionary<string, TextLayout> _miscGlyphCache = new(32, StringComparer.Ordinal);
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxW), TextLayout> _textCache = new(48);

    public bool ShowsMetrics => _showsMetrics;
    public string ReadoutText(int index) => _readouts[index].Text;
    public string StatLabel(int index) => _statLabels[index] ?? string.Empty;
    public TrainingRunMetric? MetricAt(int index) => _metrics[index];

    public bool IsAnimating(ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full) return false;
        if (_fadeAlpha < 1.0) return true;
        for (int i = 0; i < _readouts.Length; i++)
        {
            if (_readouts[i].IsRolling) return true;
        }
        return false;
    }

    public void Sync(
        TrainingRunStatus status,
        int step,
        int totalSteps,
        double? learningRate,
        TimeSpan? elapsed,
        TimeSpan? eta,
        IReadOnlyList<TrainingRunMetric> completionMetrics,
        TrainingRunLabels labels,
        bool isNarrow,
        ArcMotionLevel motionLevel,
        bool instant)
    {
        _isNarrow = isNarrow;
        _statLabels[0] = labels.Step;
        _statLabels[1] = labels.LearningRate;
        _statLabels[2] = labels.Elapsed;
        _statLabels[3] = labels.Eta;

        // Live stats readouts
        if (Triage)
        {
            _statLabels[0] = "Epoch";
            int epoch = step > 0 ? TrainingRunFormat.EpochOf(step, totalSteps, 3) : 0;
            _readouts[0].SetText($"{epoch} of 3", motionLevel, instant: true);
            _readouts[1].SetText(learningRate is > 0 ? TrainingRunFormat.LearningRate(learningRate.Value) : "0", motionLevel, instant: true);
            _readouts[2].SetText(Clock(elapsed ?? TimeSpan.Zero), motionLevel, instant: true);
            _readouts[3].SetText(status switch
            {
                TrainingRunStatus.Paused => "On hold",
                TrainingRunStatus.Failed or TrainingRunStatus.Cancelled => "Stopped",
                TrainingRunStatus.Queued => labels.About + " " + Clock(eta ?? TimeSpan.Zero),
                _ => Clock(eta ?? TimeSpan.Zero),
            }, motionLevel, instant: true);

            static string Clock(TimeSpan duration) => duration.TotalMinutes < 1
                ? FormattableString.Invariant($"{duration.Seconds}s")
                : FormattableString.Invariant($"{(int)duration.TotalMinutes}m {duration.Seconds:00}s");
        }
        else
        {
            if (status == TrainingRunStatus.Queued)
            {
                _readouts[0].SetText(labels.Missing, motionLevel, instant);
            }
            else
            {
                _readouts[0].SetText(TrainingRunFormat.Count(step) + labels.StepTotal(totalSteps), motionLevel, instant);
            }

            if (learningRate is { } lr && status != TrainingRunStatus.Queued)
            {
                _readouts[1].SetText(TrainingRunFormat.LearningRate(lr), motionLevel, instant);
            }
            else
            {
                _readouts[1].SetText(labels.Missing, motionLevel, instant);
            }

            if (elapsed is { } el && status != TrainingRunStatus.Queued)
            {
                _readouts[2].SetText(TrainingRunFormat.Time(el, labels), motionLevel, instant);
            }
            else
            {
                _readouts[2].SetText(labels.Missing, motionLevel, instant);
            }

            bool showsEta = status is TrainingRunStatus.Queued or TrainingRunStatus.Running or TrainingRunStatus.Paused;
            if (eta is { } remaining && showsEta)
            {
                string timeText = TrainingRunFormat.Time(remaining, labels);
                string full = status == TrainingRunStatus.Queued ? labels.About + " " + timeText : timeText;
                _readouts[3].SetText(full, motionLevel, instant);
            }
            else
            {
                _readouts[3].SetText(labels.Missing, motionLevel, instant);
            }
        }

        // Completion results
        bool completed = status == TrainingRunStatus.Completed;
        if (completed)
        {
            for (int i = 0; i < 4; i++)
            {
                _metrics[i] = i < completionMetrics.Count ? completionMetrics[i] : null;
            }
        }

        if (_showsMetrics != completed)
        {
            _showsMetrics = completed;
            if (!instant && motionLevel == ArcMotionLevel.Full)
            {
                _fadeAlpha = 0.0;
            }
            else
            {
                _fadeAlpha = 1.0;
            }
        }
    }

    public void Snap()
    {
        for (int i = 0; i < _readouts.Length; i++)
        {
            _readouts[i].Snap();
        }
        _fadeAlpha = 1.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        for (int i = 0; i < _readouts.Length; i++)
        {
            if (_readouts[i].Step(dt, motionLevel))
            {
                dirty = true;
            }
        }
        if (_fadeAlpha < 1.0)
        {
            if (motionLevel != ArcMotionLevel.Full)
            {
                _fadeAlpha = 1.0;
            }
            else
            {
                _fadeAlpha = Math.Min(1.0, _fadeAlpha + dt / TrainingRunTokens.CrossfadeSeconds);
            }
            dirty = true;
        }
        return dirty;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 520f;
        int rows = _isNarrow ? 2 : 1;
        if (Triage) return new Size(w, _isNarrow ? 92f : 40f);
        float h = rows * TrainingRunTokens.StatRowHeight + (rows - 1) * TrainingRunTokens.StatRowGap;
        return new Size(w, h);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        var dc = ctx.DrawingContext;
        var text = ctx.TextEngine;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        EnsureMetrics(text);

        int cols = _isNarrow ? 2 : 4;
        float gapX = Triage ? 16f : TrainingRunTokens.StatColGap;
        float colW = MathF.Max(1f, (bounds.Width - gapX * (cols - 1)) / cols);
        float alpha = (float)TrainingRunTokens.StandardEase(_fadeAlpha);

        Color mutedColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha);
        Color fgColor = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha);

        for (int i = 0; i < 4; i++)
        {
            int col = i % cols;
            int row = i / cols;
            float cx = bounds.X + col * (colW + gapX);
            float cy = bounds.Y + (Triage ? 2f + row * 52f : row * (TrainingRunTokens.StatRowHeight + TrainingRunTokens.StatRowGap));

            if (_showsMetrics)
            {
                var metric = _metrics[i];
                if (metric is null) continue;

                var lbl = GetLayout(text, metric.Label, TrainingRunTokens.StatLabelFontSize, FontWeight.Normal, false, colW);
                lbl.Paint(dc, new Point(cx, cy), new Paint(mutedColor));

                var val = GetLayout(text, metric.Value, Triage ? 13f : TrainingRunTokens.StatValueFontSize, Triage ? FontWeight.Normal : FontWeight.Medium, true, colW);
                val.Paint(dc, new Point(cx, cy + lbl.Height + 2f), new Paint(fgColor));

                if (!string.IsNullOrEmpty(metric.Hint))
                {
                    var hint = GetLayout(text, metric.Hint!, TrainingRunTokens.StatHintFontSize, FontWeight.Normal, false,
                        Triage ? MathF.Max(16f, colW - val.Width - 6f) : colW);
                    var hintOrigin = Triage ? new Point(cx + val.Width + 6f, cy + lbl.Height + 3f)
                        : new Point(cx, cy + lbl.Height + 2f + _valueLineH + 2f);
                    hint.Paint(dc, hintOrigin, new Paint(mutedColor));
                }
            }
            else
            {
                var lbl = GetLayout(text, _statLabels[i] ?? string.Empty, TrainingRunTokens.StatLabelFontSize, FontWeight.Normal, false, colW);
                lbl.Paint(dc, new Point(cx, cy), new Paint(mutedColor));

                _readouts[i].Paint(
                    dc,
                    text,
                    new Point(cx, cy + lbl.Height + 2f),
                    colW,
                    fgColor,
                    _digitLayouts,
                    _digitCellW,
                    _valueLineH,
                    _miscGlyphCache,
                    Triage ? FontWeight.Normal : FontWeight.Medium,
                    Triage ? 13f : TrainingRunTokens.StatValueFontSize);
            }
        }
    }

    private void EnsureMetrics(TextEngine engine)
    {
        if (ReferenceEquals(_lastEngine, engine) && _digitsReady)
        {
            return;
        }
        _lastEngine = engine;
        _miscGlyphCache.Clear();
        _textCache.Clear();

        var style = new TextStyle
        {
            FontFamilies = TrainingRunTokens.UiFonts,
            FontSize = Triage ? 13f : TrainingRunTokens.StatValueFontSize,
            FontWeight = Triage ? FontWeight.Normal : FontWeight.Medium,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        float maxW = 0f;
        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            var l = engine.CreateLayout(d.ToString(CultureInfo.InvariantCulture), para, float.PositiveInfinity);
            _digitLayouts[d] = l;
            if (l.Width > maxW) maxW = l.Width;
            if (l.Height > maxH) maxH = l.Height;
        }
        _digitCellW = MathF.Max(7f, maxW);
        _valueLineH = MathF.Max(18f, maxH);
        _digitsReady = true;
    }

    private TextLayout GetLayout(TextEngine engine, string text, float size, FontWeight weight, bool tabular, float maxW)
    {
        float quantW = float.IsFinite(maxW) ? MathF.Round(maxW) : float.PositiveInfinity;
        var key = (text, size, weight, tabular, quantW);
        if (_textCache.TryGetValue(key, out var layout)) return layout;
        var style = new TextStyle
        {
            FontFamilies = TrainingRunTokens.UiFonts,
            FontSize = size,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = "…",
        };
        layout = engine.CreateLayout(text, para, quantW);
        if (_textCache.Count > 96) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Retained newest-3 chronological event &amp; checkpoint log for <see cref="TrainingRun"/>
/// (1:1 port of official <c>TKCode.Arc.TrainingRunEventList</c>): keeps 4 row slots and slides
/// them down by one row on a bounce-free 0.24s critically damped spring when a single new event
/// arrives on top, fading row 0 in and row 3 out. Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class TrainingRunEventListEngine
{
    internal bool Triage { get; set; }
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly TrainingRunEvent?[] _slots = new TrainingRunEvent?[TrainingRunTokens.VisibleEventRows + 1];
    private TrainingRunLabels _labels = TrainingRunLabels.Default;
    private string? _newestId;
    private int _count;

    // Bounce-free 0.24s spring
    private double _slideProgress = 1.0;
    private double _slideVelocity;

    // TextLayout cache
    private TextEngine? _lastEngine;
    private readonly Dictionary<(string Text, bool Tabular, float MaxW), TextLayout> _textCache = new(48);

    public int ShownCount => Math.Min(_count, TrainingRunTokens.VisibleEventRows);
    public double SlideProgress => _slideProgress;
    public bool IsSliding => _slideProgress < 0.9995 || Math.Abs(_slideVelocity) > 0.005;

    public string RowText(int index) => index >= 0 && index < _slots.Length ? _slots[index]?.Label ?? string.Empty : string.Empty;
    public TrainingRunEventKind? RowKind(int index) => index >= 0 && index < _slots.Length ? _slots[index]?.Kind : null;
    public string RowStep(int index) => index >= 0 && index < _slots.Length && _slots[index]?.Step is { } s ? _labels.StepAt(s) : string.Empty;

    public void SetEvents(IReadOnlyList<TrainingRunEvent> events, TrainingRunLabels labels, ArcMotionLevel motionLevel, bool isMounted)
    {
        _labels = labels ?? TrainingRunLabels.Default;
        int count = events.Count;
        string? newest = count > 0 ? events[count - 1].Id : null;
        bool slides = _newestId is not null
            && !string.Equals(newest, _newestId, StringComparison.Ordinal)
            && count >= 2
            && string.Equals(events[count - 2].Id, _newestId, StringComparison.Ordinal)
            && motionLevel == ArcMotionLevel.Full
            && isMounted;

        for (int i = 0; i < _slots.Length; i++)
        {
            int idx = count - 1 - i;
            _slots[i] = idx >= 0 ? events[idx] : null;
        }
        _count = count;
        _newestId = newest;

        if (slides)
        {
            _slideProgress = 0.0;
            _slideVelocity = 0.0;
        }
        else
        {
            _slideProgress = 1.0;
            _slideVelocity = 0.0;
        }
    }

    public void Snap()
    {
        _slideProgress = 1.0;
        _slideVelocity = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!IsSliding) return false;
        if (motionLevel != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        bool active = TrainingRunTokens.StepCriticallyDamped(ref _slideProgress, ref _slideVelocity, 1.0, dt, TrainingRunTokens.EventSlideOmega);
        _slideProgress = Math.Clamp(_slideProgress, 0.0, 1.0);
        return active || _slideProgress < 1.0;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 520f;
        return new Size(w, (Triage ? 32f : TrainingRunTokens.EventRowHeight) * TrainingRunTokens.VisibleEventRows);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        var dc = ctx.DrawingContext;
        var text = ctx.TextEngine;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        EnsureEngine(text);

        if (Triage && _slots[0] is null)
        {
            var waiting = GetLayout(text, "Waiting for checkpoints", tabular: false, maxW: bounds.Width);
            waiting.Paint(dc, new Point(bounds.X, bounds.Y + 7f), new Paint(tokens.TextMuted));
            return;
        }
        float rowH = Triage ? 32f : TrainingRunTokens.EventRowHeight;
        float glyphSize = TrainingRunTokens.EventGlyphSize;
        float shift = -(1f - (float)_slideProgress) * rowH;

        dc.Save();
        dc.ClipRect(bounds);

        for (int i = 0; i < _slots.Length; i++)
        {
            var ev = _slots[i];
            if (ev is null) continue;

            float alpha = i == 0
                ? (float)_slideProgress
                : i == TrainingRunTokens.VisibleEventRows
                    ? 1f - (float)_slideProgress
                    : 1f;
            if (alpha <= 0.01f) continue;

            float rowTop = bounds.Y + i * rowH + shift;
            float cy = rowTop + rowH * 0.5f;

            // Kind icon
            Color ink = Triage && ev.Kind is not (TrainingRunEventKind.Done or TrainingRunEventKind.Error)
                ? tokens.TextMuted : TrainingRunTokens.EventColor(ev.Kind, tokens);
            Color iconColor = ArcSpecialAiParts.WithAlpha(ink, alpha);
            var mark = new Rect(bounds.X, cy - glyphSize * .5f, glyphSize, glyphSize);
            if (Triage && ev.Kind is TrainingRunEventKind.Eval or TrainingRunEventKind.Done)
                (ev.Kind == TrainingRunEventKind.Eval ? TrainingRunIcons.Flask : ArcIcons.Check)
                    .Draw(dc, mark, new SvgRenderOptions { CurrentColor = iconColor });
            else TrainingRunIcons.PaintIcon24(dc, TrainingRunIcons.ForEvent(ev.Kind), mark, iconColor, Triage ? 1.5f : 2f);

            // Step readout at right edge
            float stepW = 0f;
            if (ev.Step is { } step && (!Triage || bounds.Width > TrainingRunTokens.TriageStackWidth))
            {
                string stepStr = Triage ? _labels.Step + " " + TrainingRunFormat.Count(step) : _labels.StepAt(step);
                var stepLayout = GetLayout(text, stepStr, tabular: true, maxW: float.PositiveInfinity);
                stepW = stepLayout.Width + 12f;
                stepLayout.Paint(dc, new Point(bounds.Right - stepLayout.Width, cy - stepLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha)));
            }

            // Label truncated cleanly
            float labelLeft = bounds.X + glyphSize + (Triage ? 8f : 10f);
            float labelMaxW = MathF.Max(1f, bounds.Right - labelLeft - stepW);
            var labelLayout = GetLayout(text, ev.Label, tabular: false, maxW: labelMaxW);
            labelLayout.Paint(dc, new Point(labelLeft, cy - labelLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));
        }

        dc.Restore();
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, bool tabular, float maxW)
    {
        float quantW = float.IsFinite(maxW) ? MathF.Round(maxW) : float.PositiveInfinity;
        var key = (text, tabular, quantW);
        if (_textCache.TryGetValue(key, out var layout)) return layout;
        var style = new TextStyle
        {
            FontFamilies = TrainingRunTokens.UiFonts,
            FontSize = Triage && tabular ? 12f : TrainingRunTokens.EventFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = float.IsFinite(quantW) ? "…" : null,
        };
        layout = engine.CreateLayout(text, para, quantW);
        if (_textCache.Count > 64) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Retained footer context info renderer (Dataset + examples, Error message, Deployed + monospace endpoint,
/// or Deploy failed) with 160 ms crossfade. Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class TrainingRunFooterInfoEngine
{
    internal bool Triage { get; set; }
    internal enum Mode
    {
        None,
        Dataset,
        Error,
        Deployed,
        DeployFailed,
    }

    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private Mode _mode;
    private string _primary = string.Empty;
    private string? _secondary;
    private SvgDocument? _customMark;
    private string _key = string.Empty;
    private double _fadeAlpha = 1.0;

    private TextEngine? _lastEngine;
    private readonly Dictionary<(string Text, bool Mono, bool Tabular, float MaxW, bool Wrap), TextLayout> _textCache = new(32);

    public string FooterKey => _key;
    public bool IsAnimating(ArcMotionLevel motionLevel) => motionLevel == ArcMotionLevel.Full && _fadeAlpha < 1.0;

    public void Sync(Mode mode, string key, string primary, string? secondary, SvgDocument? customMark, ArcMotionLevel motionLevel, bool instant)
    {
        if (string.Equals(_key, key, StringComparison.Ordinal))
        {
            return;
        }
        bool hadPrevious = !string.IsNullOrEmpty(_key);
        _mode = mode;
        _key = key;
        _primary = primary ?? string.Empty;
        _secondary = secondary;
        _customMark = customMark;
        _fadeAlpha = (!instant && hadPrevious && motionLevel == ArcMotionLevel.Full) ? 0.0 : 1.0;
    }

    public void Snap() => _fadeAlpha = 1.0;

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (_fadeAlpha >= 1.0) return false;
        if (motionLevel != ArcMotionLevel.Full)
        {
            _fadeAlpha = 1.0;
            return true;
        }
        _fadeAlpha = Math.Min(1.0, _fadeAlpha + dt / TrainingRunTokens.CrossfadeSeconds);
        return _fadeAlpha < 1.0;
    }

    public bool Narrow { get; set; }

    private bool SplitDataset(float width) => Narrow ? width <= TrainingRunTokens.TriageStackWidth : width < 283f;

    public Size Measure(TextEngine engine, float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 280f;
        if (Triage && _mode == Mode.Dataset && !string.IsNullOrEmpty(_secondary))
            return new Size(w, SplitDataset(w) ? 42f : 32f);
        if (_mode is Mode.Error or Mode.DeployFailed && !string.IsNullOrEmpty(_primary))
        {
            EnsureEngine(engine);
            float textW = MathF.Max(40f, w - TrainingRunTokens.DatasetMarkSize - 6f);
            var layout = GetLayout(engine, _primary, mono: false, tabular: false, maxW: textW, wrap: true);
            return new Size(w, MathF.Max(24f, layout.Height + 4f));
        }
        return new Size(w, 24f);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        if (_mode == Mode.None) return;
        var dc = ctx.DrawingContext;
        var text = ctx.TextEngine;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        EnsureEngine(text);

        float alpha = (float)TrainingRunTokens.StandardEase(_fadeAlpha);
        float glyphSize = TrainingRunTokens.DatasetMarkSize;
        float cy = bounds.Y + bounds.Height * 0.5f;
        float textLeft = bounds.X + glyphSize + 6f;
        float textAvail = MathF.Max(1f, bounds.Right - textLeft);

        switch (_mode)
        {
            case Mode.Dataset:
            {
                bool split = Triage && SplitDataset(bounds.Width);
                if (Triage) textLeft += 2f;
                if (split) cy = bounds.Y + 10f;
                var markRect = new Rect(bounds.X, cy - glyphSize * 0.5f, glyphSize, glyphSize);
                Color secColor = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
                if (_customMark is { } svg)
                {
                    svg.Draw(dc, markRect, new SvgRenderOptions { CurrentColor = secColor });
                }
                else
                {
                    TrainingRunIcons.PaintIcon24(dc, TrainingRunIcons.Database24, markRect, secColor, 2f);
                }

                if (!string.IsNullOrEmpty(_secondary))
                {
                    var countLayout = GetLayout(text, _secondary!, mono: false, tabular: true, maxW: float.PositiveInfinity, wrap: false);
                    float nameMaxW = MathF.Max(1f, bounds.Right - textLeft - (split ? 0f : countLayout.Width + 6f));
                    var nameLayout = GetLayout(text, _primary, mono: false, tabular: false, maxW: nameMaxW, wrap: false);
                    nameLayout.Paint(dc, new Point(textLeft, cy - nameLayout.Height * 0.5f), new Paint(secColor));
                    var countOrigin = split ? new Point(bounds.X, cy + 22f - countLayout.Height * .5f)
                        : new Point(textLeft + nameLayout.Width + 6f, cy - countLayout.Height * .5f);
                    countLayout.Paint(dc, countOrigin, new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha)));
                }
                else
                {
                    var nameLayout = GetLayout(text, _primary, mono: false, tabular: false, maxW: textAvail, wrap: false);
                    nameLayout.Paint(dc, new Point(textLeft, cy - nameLayout.Height * 0.5f), new Paint(secColor));
                }
                break;
            }
            case Mode.Error:
            case Mode.DeployFailed:
            {
                Color danger = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * alpha);
                TrainingRunIcons.PaintIcon24(dc, TrainingRunIcons.CircleAlert24, new Rect(bounds.X, bounds.Y + 3f, glyphSize, glyphSize), danger, 2f);
                var msgLayout = GetLayout(text, _primary, mono: false, tabular: false, maxW: textAvail, wrap: true);
                msgLayout.Paint(dc, new Point(textLeft, bounds.Y + 1f), new Paint(danger));
                break;
            }
            case Mode.Deployed:
            {
                Color success = ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * alpha);
                TrainingRunIcons.PaintIcon24(dc, TrainingRunIcons.CircleCheck24, new Rect(bounds.X, cy - glyphSize * 0.5f, glyphSize, glyphSize), success, 2f);
                if (Triage && _secondary is { Length: > 0 } endpoint)
                {
                    var address = GetLayout(text, endpoint, mono: true, tabular: false, maxW: textAvail, wrap: false);
                    address.Paint(dc, new Point(textLeft, cy - address.Height * .5f), new Paint(tokens.Foreground));
                    break;
                }
                var wordLayout = GetLayout(text, _primary, mono: false, tabular: false, maxW: textAvail, wrap: false);
                wordLayout.Paint(dc, new Point(textLeft, cy - wordLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));
                if (!string.IsNullOrEmpty(_secondary))
                {
                    float epLeft = textLeft + wordLayout.Width + 6f;
                    float epMaxW = MathF.Max(1f, bounds.Right - epLeft);
                    var epLayout = GetLayout(text, _secondary!, mono: true, tabular: false, maxW: epMaxW, wrap: false);
                    epLayout.Paint(dc, new Point(epLeft, cy - epLayout.Height * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha)));
                }
                break;
            }
        }
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, bool mono, bool tabular, float maxW, bool wrap)
    {
        float quantW = float.IsFinite(maxW) ? MathF.Round(maxW) : float.PositiveInfinity;
        var key = (text, mono, tabular, quantW, wrap);
        if (_textCache.TryGetValue(key, out var layout)) return layout;
        var style = new TextStyle
        {
            FontFamilies = mono ? TrainingRunTokens.MonoFonts : TrainingRunTokens.UiFonts,
            FontSize = Triage ? 12f : TrainingRunTokens.FooterFontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = wrap ? 3 : 1,
            Ellipsis = float.IsFinite(quantW) ? "…" : null,
        };
        layout = engine.CreateLayout(text, para, quantW);
        if (_textCache.Count > 64) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}

/// <summary>
/// Tiny retained spinner &amp; copy-check icon renderer for action buttons (Deploy loading spinner and CopyEndpoint checkmark).
/// </summary>
internal sealed class TrainingRunActionIconEngine
{
    private double _spinAngleDeg;
    private double _copiedLeft;

    public bool IsCopied => _copiedLeft > 0.0;

    public void TriggerCopied() => _copiedLeft = TrainingRunTokens.CopiedFeedbackSeconds;

    public bool Step(double dt, bool deploying, ArcMotionLevel motionLevel)
    {
        bool dirty = false;
        if (deploying && motionLevel == ArcMotionLevel.Full)
        {
            _spinAngleDeg = (_spinAngleDeg + dt * (360.0 / TrainingRunTokens.SpinnerTurnSeconds)) % 360.0;
            dirty = true;
        }
        if (_copiedLeft > 0.0)
        {
            _copiedLeft = Math.Max(0.0, _copiedLeft - dt);
            dirty = true;
        }
        return dirty;
    }

    public void PaintDeploySpinner(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        float angle = motionLevel == ArcMotionLevel.Full ? (float)_spinAngleDeg : 0f;
        TrainingRunIcons.PaintSpinner16(ctx.DrawingContext, ctx.ContentBox, tokens.AccentForeground, angle, 1f);
    }

    public void PaintCopyIcon(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens)
    {
        var path = _copiedLeft > 0.0 ? TrainingRunIcons.Check24 : TrainingRunIcons.Copy24;
        Color color = _copiedLeft > 0.0 ? tokens.Success : tokens.TextSecondary;
        TrainingRunIcons.PaintIcon24(ctx.DrawingContext, path, ctx.ContentBox, color, 2f);
    }
}
