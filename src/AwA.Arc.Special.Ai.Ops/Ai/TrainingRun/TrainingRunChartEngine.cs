using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-allocation dual-curve loss chart, legend row, activity shimmer, crosshair scrubber,
/// floating hover tooltip, and segmented epoch progress bar engine for <see cref="TrainingRun"/>
/// (1:1 port of official <c>TKCode.Arc.TrainingRunChart</c> + legend + tooltip).
/// Rebuilds cached <see cref="VectorPath"/> geometry only when samples or plot bounds change;
/// per-frame animation simply advances the eased head/progress clip and calls <c>InvalidatePaint()</c>.
/// </summary>
internal sealed class TrainingRunChartEngine
{
    internal bool Triage { get; set; }
    private static readonly Stroke s_epochStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [1f, 4f]);
    private Color TrainColor(ArcDesignTokens tokens) => Triage ? TrainingRunTokens.TriageBlue(tokens) : tokens.Series1;
    private Color ValidationColor(ArcDesignTokens tokens) => Triage && !tokens.IsDark ? Color.FromRgb(139, 13, 173) : tokens.Series2;

    private static readonly double[] s_gridFractions = [1.0, 0.5, 0.0];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_crosshairStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, dashes: [3f, 3f]);
    private static readonly Stroke s_smoothStroke = new(TrainingRunTokens.CurveStrokeWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_rawStroke = new(TrainingRunTokens.RawStrokeWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_valStroke = new(TrainingRunTokens.CurveStrokeWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dotRingStroke = new(1.5f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_tooltipBorderStroke = new(1f);

    // Pre-allocated scratch buffers (reused across updates; zero per-frame allocations)
    private readonly List<TrainingRunLossPoint> _points = new(256);
    private readonly List<double> _trainX = new(256);
    private readonly List<double> _trainRaw = new(256);
    private readonly List<double> _trainSmooth = new(256);
    private readonly List<double> _valX = new(32);
    private readonly List<double> _valY = new(32);
    private readonly List<int> _checkpointSteps = new(16);

    // Cached curve geometry
    private VectorPath? _rawPath;
    private VectorPath? _smoothPath;
    private VectorPath? _smoothAreaPath;
    private VectorPath? _valPath;
    private Rect _geometryPlot;
    private bool _geometryDirty = true;

    // TextLayout caches
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxW), TextLayout> _textCache = new(64);
    private TrainingRunLabels? _cachedEpochLabelsSource;
    private string[]? _cachedEpochLabels;

    // Run & easing state
    private double? _yTop;
    private int _totalSteps = 1;
    private int _epochs = 1;
    private int _currentStep;
    private double _head;
    private double _headTarget;
    private double _progress;
    private double _progressTarget;
    private bool _live;
    private bool _isNarrow;
    private TrainingRunStatus _status = TrainingRunStatus.Queued;
    private string? _activityText;
    private TrainingRunLabels _labels = TrainingRunLabels.Default;

    // Interactive inspection & visual motion state
    private int? _inspected;
    private bool _pointerInspects;
    private bool _keyboardFocused;
    private Point? _touchStart;
    private bool _touchScrubbing;
    private double _pulsePhase;
    private double _shimmerPhase;
    private Rect _lastBounds = new(0f, 0f, 520f, TotalHeight);

    public const float TotalHeight = TrainingRunTokens.LegendHeight + TrainingRunTokens.LegendChartGap + TrainingRunTokens.ChartHeight;

    public IReadOnlyList<TrainingRunLossPoint> Points => _points;
    public int? InspectedIndex => _inspected;
    public double Head => _head;
    public double HeadTarget => _headTarget;
    public double Progress => _progress;
    public double ProgressTarget => _progressTarget;
    public double? AxisTop => _yTop;
    public bool IsKeyboardFocused => _keyboardFocused;
    public bool IsEasing => _head != _headTarget || _progress != _progressTarget;
    public bool IsShimmering => _points.Count == 0 && _status is TrainingRunStatus.Queued or TrainingRunStatus.Running;

    public string LegendTrainText { get; private set; } = "–";
    public string LegendValidationLabel { get; private set; } = "Validation";
    public string LegendValidationText { get; private set; } = "–";
    public string LegendTailText { get; private set; } = string.Empty;
    public string AccessibleChartName { get; private set; } = "Loss chart, no loss samples yet";

    public bool IsAnimating(ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full)
        {
            return false;
        }
        if (IsEasing)
        {
            return true;
        }
        if (IsShimmering)
        {
            return true;
        }
        if (_live && _trainSmooth.Count > 0 && _inspected is null)
        {
            return true;
        }
        return false;
    }

    public void SetState(
        TrainingRunStatus status,
        int totalSteps,
        int epochs,
        int step,
        bool isNarrow,
        string? activityText,
        TrainingRunLabels labels,
        ArcMotionLevel motionLevel,
        bool isMounted)
    {
        totalSteps = Math.Max(1, totalSteps);
        epochs = Math.Max(1, epochs);
        if (totalSteps != _totalSteps || epochs != _epochs)
        {
            _totalSteps = totalSteps;
            _epochs = epochs;
            _geometryDirty = true;
        }

        _status = status;
        _currentStep = Math.Clamp(step, 0, totalSteps);
        _live = status == TrainingRunStatus.Running;
        _isNarrow = isNarrow;
        _activityText = activityText;
        _labels = labels ?? TrainingRunLabels.Default;

        double target = _currentStep;
        if (target < _progressTarget || !isMounted || motionLevel != ArcMotionLevel.Full)
        {
            _progress = target;
        }
        _progressTarget = target;

        if (!isMounted || motionLevel != ArcMotionLevel.Full)
        {
            _head = _headTarget;
        }

        UpdateLegendStrings();
    }

    public void SetSamples(IReadOnlyList<TrainingRunLossPoint> points, ArcMotionLevel motionLevel, bool isMounted)
    {
        _points.Clear();
        _trainX.Clear();
        _trainRaw.Clear();
        _valX.Clear();
        _valY.Clear();

        double latest = 0.0;
        for (int i = 0; i < points.Count; i++)
        {
            var pt = points[i];
            _points.Add(pt);
            if (pt.Step > latest) latest = pt.Step;
            if (pt.Train is { } train && double.IsFinite(train))
            {
                _trainX.Add(pt.Step);
                _trainRaw.Add(train);
            }
            if (pt.Validation is { } val && double.IsFinite(val))
            {
                _valX.Add(pt.Step);
                _valY.Add(val);
            }
        }

        if (Triage)
        {
            // The example already provides smoothed readouts. Keep those values for inspection
            // and use the recent change to draw a lighter, unsmoothed estimate underneath.
            _trainSmooth.Clear();
            _trainSmooth.AddRange(_trainRaw);
            for (int i = 1; i < _trainRaw.Count; i++)
                _trainRaw[i] += 1.9 * (_trainSmooth[i] - _trainSmooth[i - 1]);
            _yTop = 2.5;
        }
        else TrainingRunFormat.Smooth(_trainRaw, _trainSmooth);

        if (!Triage && _points.Count == 0)
        {
            _yTop = null;
        }
        else if (_yTop is null)
        {
            double largest = 0.0;
            int trainCheck = Math.Min(5, _trainRaw.Count);
            for (int i = 0; i < trainCheck; i++)
            {
                largest = Math.Max(largest, _trainRaw[i]);
            }
            int valCheck = Math.Min(5, _valY.Count);
            for (int i = 0; i < valCheck; i++)
            {
                largest = Math.Max(largest, _valY[i]);
            }
            if (largest > 0.0)
            {
                _yTop = TrainingRunFormat.AxisTop(largest);
            }
        }

        if (latest < _head || !isMounted || motionLevel != ArcMotionLevel.Full)
        {
            _head = latest;
        }
        _headTarget = latest;

        if (_inspected is { } inspected && inspected >= _points.Count)
        {
            _inspected = _points.Count > 0 ? _points.Count - 1 : null;
            if (_inspected is null) _pointerInspects = false;
        }

        _geometryDirty = true;
        UpdateLegendStrings();
    }

    public void SetCheckpoints(IReadOnlyList<TrainingRunEvent> events)
    {
        _checkpointSteps.Clear();
        for (int i = 0; i < events.Count; i++)
        {
            var ev = events[i];
            if (ev.Step is { } step && ev.Kind is TrainingRunEventKind.Checkpoint or TrainingRunEventKind.Epoch or TrainingRunEventKind.Done)
            {
                _checkpointSteps.Add(step);
            }
        }
    }

    public void Snap()
    {
        _head = _headTarget;
        _progress = _progressTarget;
    }

    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (motionLevel != ArcMotionLevel.Full)
        {
            bool snapped = _head != _headTarget || _progress != _progressTarget;
            _head = _headTarget;
            _progress = _progressTarget;
            return snapped;
        }

        bool dirty = false;
        if (IsEasing)
        {
            double k = 1.0 - Math.Exp(-Math.Max(0.0, dt) / TrainingRunTokens.ChartEaseSeconds);
            _head = Approach(_head, _headTarget, k, 0.25);
            _progress = Approach(_progress, _progressTarget, k, 0.25);
            dirty = true;
        }

        if (IsShimmering)
        {
            _shimmerPhase = (_shimmerPhase + dt) % TrainingRunTokens.ShimmerPeriodSeconds;
            dirty = true;
        }

        if (_live && _trainSmooth.Count > 0 && _inspected is null)
        {
            _pulsePhase = (_pulsePhase + dt) % TrainingRunTokens.PulsePeriodSeconds;
            dirty = true;
        }

        return dirty;
    }

    public bool SetInspected(int? index, bool fromPointer = false)
    {
        if (index is { } i)
        {
            index = _points.Count == 0 ? null : Math.Clamp(i, 0, _points.Count - 1);
        }
        _pointerInspects = fromPointer && index is not null;
        if (_inspected == index)
        {
            return false;
        }
        _inspected = index;
        UpdateLegendStrings();
        return true;
    }

    public bool SetKeyboardFocused(bool focused)
    {
        bool changed = _keyboardFocused != focused;
        _keyboardFocused = focused;
        if (!focused && !_pointerInspects && _inspected is not null)
        {
            _inspected = null;
            UpdateLegendStrings();
            return true;
        }
        return changed;
    }

    public bool HandlePointerDown(Point localPos, bool isTouch)
    {
        if (isTouch)
        {
            _touchStart = localPos;
            _touchScrubbing = false;
            return false;
        }
        return InspectAt(localPos.X);
    }

    public (bool Changed, bool Consumed) HandlePointerMove(Point localPos, bool isTouch)
    {
        if (!isTouch)
        {
            return (InspectAt(localPos.X), false);
        }
        if (_touchScrubbing)
        {
            return (InspectAt(localPos.X), true);
        }
        if (_touchStart is { } start)
        {
            float dx = MathF.Abs(localPos.X - start.X);
            float dy = MathF.Abs(localPos.Y - start.Y);
            if (dx > 6f && dx > dy)
            {
                _touchScrubbing = true;
                return (InspectAt(localPos.X), true);
            }
            if (dy > 6f)
            {
                _touchStart = null;
            }
        }
        return (false, false);
    }

    public bool HandlePointerUp(bool isTouch)
    {
        if (!isTouch) return false;
        bool changed = false;
        if (_touchScrubbing && _pointerInspects)
        {
            changed = SetInspected(null);
        }
        _touchStart = null;
        _touchScrubbing = false;
        return changed;
    }

    public bool HandlePointerLeave(bool isTouch)
    {
        if (_pointerInspects && !isTouch)
        {
            return SetInspected(null);
        }
        return false;
    }

    public (bool Changed, bool Handled) HandleKeyDown(PhysicalKey key, bool shift)
    {
        if (_points.Count == 0)
        {
            return (false, false);
        }
        int last = _points.Count - 1;
        int jump = shift ? 10 : 1;
        int target;
        switch (key)
        {
            case PhysicalKey.ArrowLeft:
                target = _inspected is { } before ? before - jump : last;
                break;
            case PhysicalKey.ArrowRight:
                target = _inspected is { } after ? after + jump : last;
                break;
            case PhysicalKey.Home:
                target = 0;
                break;
            case PhysicalKey.End:
                target = last;
                break;
            case PhysicalKey.Escape:
                if (_inspected is not null)
                {
                    return (SetInspected(null), true);
                }
                return (false, false);
            default:
                return (false, false);
        }
        return (SetInspected(Math.Clamp(target, 0, last), fromPointer: false), true);
    }

    /// <summary>Inspects the sample nearest to <paramref name="localX"/> up to the currently drawn head.</summary>
    public bool InspectAt(float localX)
    {
        if (_points.Count == 0)
        {
            return false;
        }
        Rect plot = PlotRect(_lastBounds);
        if (plot.Width <= 0f)
        {
            return false;
        }
        double step = (localX - plot.X) / plot.Width * _totalSteps;
        step = Math.Min(step, _head);

        int lo = 0;
        int hi = _points.Count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi) / 2;
            if (_points[mid].Step < step)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }

        int best = 0;
        double bestDist = double.MaxValue;
        for (int i = Math.Max(0, lo - 1); i <= Math.Min(_points.Count - 1, lo); i++)
        {
            double d = Math.Abs(_points[i].Step - step);
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return SetInspected(best, fromPointer: true);
    }

    /// <summary>The smoothed train loss at sample <paramref name="index"/> (of <see cref="Points"/>), or null.</summary>
    public double? SmoothedAt(int index)
    {
        if (index < 0 || index >= _points.Count || _points[index].Train is null)
        {
            return null;
        }
        int pos = BinarySearch(_trainX, _points[index].Step);
        return pos >= 0 && pos < _trainSmooth.Count ? _trainSmooth[pos] : null;
    }

    /// <summary>The validation loss at or before sample <paramref name="index"/>, or null.</summary>
    public double? ValidationAt(int index)
    {
        for (int i = Math.Min(index, _points.Count - 1); i >= 0; i--)
        {
            if (_points[i].Validation is { } value)
            {
                return value;
            }
        }
        return null;
    }

    /// <summary>The raw train loss at or before sample <paramref name="index"/>, or null.</summary>
    public double? TrainAt(int index)
    {
        for (int i = Math.Min(index, _points.Count - 1); i >= 0; i--)
        {
            if (_points[i].Train is { } value)
            {
                return value;
            }
        }
        return null;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 520f;
        return new Size(w, Triage ? w <= TrainingRunTokens.TriageStackWidth ? 242f : 218f : TotalHeight);
    }

    internal Rect PlotRect(Rect bounds)
    {
        if (Triage) return new Rect(bounds.X + 32f, bounds.Y + (bounds.Width <= TrainingRunTokens.TriageStackWidth ? 60f : 36f), MathF.Max(1f, bounds.Width - 38f), 142f);
        const float chartTop = TrainingRunTokens.LegendHeight + TrainingRunTokens.LegendChartGap;
        float labelH = MathF.Ceiling(TrainingRunTokens.ChartLabelFontSize * 1.3f);
        float bottom = TrainingRunTokens.ProgressMargin + TrainingRunTokens.ProgressHeight + 6f + labelH;
        float top = MathF.Ceiling(TrainingRunTokens.ChartLabelFontSize * 0.6f);
        float gutter = TrainingRunTokens.ChartGutter;
        float w = MathF.Max(0f, bounds.Width - gutter);
        float h = MathF.Max(0f, TrainingRunTokens.ChartHeight - bottom - top);
        return new Rect(bounds.X + gutter, bounds.Y + chartTop + top, w, h);
    }

    public void Paint(DrawingSurfacePaintContext ctx, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var dc = ctx.DrawingContext;
        var text = ctx.TextEngine;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        _lastBounds = bounds;
        EnsureTextEngine(text);

        // 1. Legend Row
        PaintLegend(dc, text, bounds, tokens);

        // 2. Plot area
        Rect plot = PlotRect(bounds);
        if (plot.Width <= 1f || plot.Height <= 1f)
        {
            return;
        }

        EnsureGeometry(plot);
        double perEpoch = (double)_totalSteps / _epochs;

        // 2a. Epoch boundaries
        if (Triage)
        {
            for (int e = 1; e < _epochs; e++)
            {
                float x = X(plot, e * perEpoch);
                dc.DrawLine(new Point(x, plot.Y), new Point(x, plot.Bottom), tokens.Border, s_epochStroke);
            }
        }
        else if (_epochs > 1)
        {
            Color bandColor = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * TrainingRunTokens.BandOpacity);
            for (int e = 1; e < _epochs; e += 2)
            {
                float x0 = X(plot, e * perEpoch);
                float x1 = X(plot, Math.Min(_totalSteps, (e + 1) * perEpoch));
                dc.FillRect(new Rect(x0, plot.Y, MathF.Max(0f, x1 - x0), plot.Height), bandColor);
            }
        }

        // 2b. Three hairline gridlines & fixed Y-axis labels
        for (int i = 0; i < s_gridFractions.Length; i++)
        {
            float y = MathF.Round(plot.Bottom - (float)s_gridFractions[i] * (Triage ? .8f : 1f) * plot.Height) + 0.5f;
            dc.DrawLine(new Point(plot.X, y), new Point(plot.Right, y), tokens.BorderSubtle, s_gridStroke);
            if (_yTop is { } yTop)
            {
                string labelStr = Triage ? (2 * s_gridFractions[i]).ToString("0.0", CultureInfo.InvariantCulture) : TrainingRunFormat.AxisLabel(yTop * s_gridFractions[i]);
                var layout = GetLayout(text, labelStr, Triage ? 12f : TrainingRunTokens.ChartLabelFontSize, FontWeight.Normal, tabular: true);
                layout.Paint(dc, new Point(plot.X - 8f - layout.Width, y - layout.Height * 0.5f), new Paint(tokens.TextMuted));
            }
        }

        // 2c. Activity shimmer when empty & Queued/Starting
        if (IsShimmering)
        {
            string msg = _activityText ?? (_status == TrainingRunStatus.Queued ? _labels.WaitingInQueue : _labels.StartingUp);
            PaintActivityShimmer(dc, text, plot, msg, tokens, motionLevel);
        }

        // 2d. Dual loss curves clipped horizontally to eased _head
        float headX = X(plot, _head);
        const float chartTop = TrainingRunTokens.LegendHeight + TrainingRunTokens.LegendChartGap;
        if (_head > 0.0 && (_rawPath is not null || _valPath is not null))
        {
            dc.Save();
            dc.ClipRect(new Rect(bounds.X, bounds.Y + chartTop, MathF.Max(0f, headX - bounds.X + 0.5f), TrainingRunTokens.ChartHeight));
            if (!Triage && _smoothAreaPath is not null)
            {
                dc.FillPath(_smoothAreaPath, ArcSpecialAiParts.WithAlpha(TrainColor(tokens), 0.07f));
            }
            if (_rawPath is not null)
            {
                dc.StrokePath(_rawPath, ArcSpecialAiParts.WithAlpha(TrainColor(tokens), TrainColor(tokens).A * TrainingRunTokens.RawOpacity), s_rawStroke);
            }
            if (_valPath is not null)
            {
                dc.StrokePath(_valPath, ValidationColor(tokens), s_valStroke);
            }
            if (_smoothPath is not null)
            {
                dc.StrokePath(_smoothPath, TrainColor(tokens), s_smoothStroke);
            }
            dc.Restore();

            // Validation sample dots with Surface ring
            float sampleR = TrainingRunTokens.SampleDotRadius;
            for (int i = 0; !Triage && i < _valX.Count && _valX[i] <= _head + 1e-6; i++)
            {
                float vx = X(plot, _valX[i]);
                float vy = Y(plot, _valY[i]);
                ArcSpecialAiParts.DrawCircle(dc, vx, vy, sampleR, ValidationColor(tokens));
                ArcSpecialAiParts.StrokeCircle(dc, vx, vy, sampleR, tokens.Surface, s_dotRingStroke);
            }

            // Live pulsing head dot when running and not inspecting
            if ((Triage || _live) && _trainSmooth.Count > 0 && _inspected is null)
            {
                if (Triage && _status != TrainingRunStatus.Completed)
                    dc.DrawLine(new Point(headX, plot.Top), new Point(headX, plot.Bottom),
                        ArcSpecialAiParts.WithAlpha(TrainColor(tokens), .4f), s_gridStroke);
                float hy = Y(plot, SmoothAtStep(_head));
                float r = TrainingRunTokens.HeadDotRadius;
                if (_live && motionLevel == ArcMotionLevel.Full)
                {
                    double t = _pulsePhase / TrainingRunTokens.PulsePeriodSeconds;
                    float wave = (float)(1.0 - (1.0 - t) * (1.0 - t));
                    float haloR = r * (1.35f + 1.45f * wave);
                    float haloAlpha = 0.28f * (1f - wave);
                    ArcSpecialAiParts.DrawCircle(dc, headX, hy, haloR, ArcSpecialAiParts.WithAlpha(TrainColor(tokens), haloAlpha));
                }
                ArcSpecialAiParts.DrawCircle(dc, headX, hy, r, Triage && _status == TrainingRunStatus.Failed ? tokens.Danger : TrainColor(tokens));
                ArcSpecialAiParts.StrokeCircle(dc, headX, hy, r, tokens.Surface, s_dotRingStroke);
            }
        }

        // 2e. Interactive crosshair & floating tooltip
        if (_inspected is { } idx && idx < _points.Count)
        {
            PaintInspectionOverlay(dc, text, plot, idx, tokens);
        }

        // 3. Segmented Epoch Progress Bar + Epoch Labels
        float barY = plot.Bottom + (Triage ? 14f : TrainingRunTokens.ProgressMargin);
        float barH = TrainingRunTokens.ProgressHeight;
        float gap = _epochs > 1 ? Triage ? 4f : TrainingRunTokens.EpochGap : 0f;
        float segment = MathF.Max(0f, (plot.Width - gap * (_epochs - 1)) / _epochs);
        float radius = barH * 0.5f;

        if (!ReferenceEquals(_cachedEpochLabelsSource, _labels) || _cachedEpochLabels is null || _cachedEpochLabels.Length < _epochs)
        {
            _cachedEpochLabelsSource = _labels;
            _cachedEpochLabels = new string[_epochs];
            for (int e = 0; e < _epochs; e++)
            {
                _cachedEpochLabels[e] = _labels.Epoch(e + 1);
            }
        }

        for (int e = 0; e < _epochs; e++)
        {
            float x0 = plot.X + e * (segment + gap);
            dc.FillRoundRect(new RoundRect(new Rect(x0, barY, segment, barH), radius), Triage ? tokens.SurfaceMuted : tokens.ControlTrack);

            double fill = Math.Clamp((_progress - e * perEpoch) / perEpoch, 0.0, 1.0);
            if (fill > 0.0)
            {
                float fillW = MathF.Min(segment, MathF.Max(barH, segment * (float)fill));
                dc.FillRoundRect(new RoundRect(new Rect(x0, barY, fillW, barH), radius), Triage ? _status is TrainingRunStatus.Failed or TrainingRunStatus.Cancelled or TrainingRunStatus.Paused ? tokens.TextMuted : TrainColor(tokens) : tokens.Accent);
            }

            string epochStr = _cachedEpochLabels[e];
            var epochLayout = GetLayout(text, epochStr, Triage ? 12f : TrainingRunTokens.ChartLabelFontSize, FontWeight.Normal, tabular: false, maxW: MathF.Max(1f, segment));
            epochLayout.Paint(dc, new Point(x0, barY + barH + 6f), new Paint(tokens.TextMuted));
        }

        // Subtle checkpoint ticks along progress bar
        for (int i = 0; !Triage && i < _checkpointSteps.Count; i++)
        {
            int ckptStep = _checkpointSteps[i];
            if (ckptStep <= 0 || ckptStep > _totalSteps || ckptStep > _progress + 1.0) continue;
            float cx = X(plot, ckptStep);
            ArcSpecialAiParts.DrawCircle(dc, cx, barY + barH * 0.5f, 2f, tokens.Surface);
        }

        // 4. Keyboard focus ring
        if (_keyboardFocused)
        {
            var focusRect = new Rect(bounds.X + 1f, bounds.Y + chartTop + 1f, MathF.Max(0f, bounds.Width - 2f), TrainingRunTokens.ChartHeight - 2f);
            dc.StrokeRoundRect(new RoundRect(focusRect, TrainingRunTokens.FocusCornerRadius), tokens.FocusRing, s_focusStroke);
        }
    }

    private void PaintLegend(DrawingContext dc, TextEngine text, Rect bounds, ArcDesignTokens tokens)
    {
        float cy = bounds.Y + (Triage ? 10f : TrainingRunTokens.LegendHeight * 0.5f);
        float x = bounds.X;
        float swR = TrainingRunTokens.LegendSwatchSize * 0.5f;

        // Train swatch + label + value
        if (Triage) dc.FillRoundRect(new RoundRect(new Rect(x, cy - 1f, 12f, 2f), 1f), TrainColor(tokens));
        else ArcSpecialAiParts.DrawCircle(dc, x + swR, cy, swR, TrainColor(tokens));
        x += (Triage ? 12f : TrainingRunTokens.LegendSwatchSize) + 6f;

        var trainLbl = GetLayout(text, _labels.Train, TrainingRunTokens.LegendFontSize, FontWeight.Normal, tabular: false);
        trainLbl.Paint(dc, new Point(x, cy - trainLbl.Height * 0.5f), new Paint(tokens.TextSecondary));
        x += trainLbl.Width + 6f;

        var trainVal = GetLayout(text, LegendTrainText, TrainingRunTokens.LegendFontSize, Triage ? FontWeight.Normal : FontWeight.Medium, tabular: true);
        trainVal.Paint(dc, new Point(x, cy - trainVal.Height * 0.5f), new Paint(tokens.Foreground));
        x += (Triage ? MathF.Max(34f, trainVal.Width) + 12f : trainVal.Width + 14f);

        // Validation swatch + label + value
        if (Triage) dc.FillRoundRect(new RoundRect(new Rect(x, cy - 1f, 12f, 2f), 1f), ValidationColor(tokens));
        else ArcSpecialAiParts.DrawCircle(dc, x + swR, cy, swR, ValidationColor(tokens));
        x += (Triage ? 12f : TrainingRunTokens.LegendSwatchSize) + 6f;

        var valLbl = GetLayout(text, LegendValidationLabel, TrainingRunTokens.LegendFontSize, FontWeight.Normal, tabular: false);
        valLbl.Paint(dc, new Point(x, cy - valLbl.Height * 0.5f), new Paint(tokens.TextSecondary));
        x += valLbl.Width + 6f;

        var valVal = GetLayout(text, LegendValidationText, TrainingRunTokens.LegendFontSize, Triage ? FontWeight.Normal : FontWeight.Medium, tabular: true);
        valVal.Paint(dc, new Point(x, cy - valVal.Height * 0.5f), new Paint(tokens.Foreground));

        // Tail readout on the right ("Epoch 2 of 3" or "step 800")
        if (!string.IsNullOrEmpty(LegendTailText))
        {
            var tailLayout = GetLayout(text, LegendTailText, TrainingRunTokens.LegendFontSize, FontWeight.Normal, tabular: true);
            bool stack = Triage && bounds.Width <= TrainingRunTokens.TriageStackWidth;
            float tx = stack ? bounds.X : bounds.Right - tailLayout.Width;
            if (stack) cy += 24f;
            if (stack || tx > x + (Triage ? valVal.Width + 6f : 8f))
            {
                Color tailColor = _inspected.HasValue ? tokens.Foreground : tokens.TextMuted;
                tailLayout.Paint(dc, new Point(tx, cy - tailLayout.Height * 0.5f), new Paint(tailColor));
            }
        }
    }

    private void PaintActivityShimmer(DrawingContext dc, TextEngine text, Rect plot, string message, ArcDesignTokens tokens, ArcMotionLevel motionLevel)
    {
        var layout = GetLayout(text, message, 13f, FontWeight.Normal, tabular: false, maxW: MathF.Max(1f, plot.Width - 16f));
        float tx = plot.X + (plot.Width - layout.Width) * 0.5f;
        float ty = plot.Y + (plot.Height - layout.Height) * 0.5f;

        layout.Paint(dc, new Point(tx, ty), new Paint(tokens.TextMuted));
        if (motionLevel == ArcMotionLevel.Full)
        {
            double frac = _shimmerPhase / TrainingRunTokens.ShimmerPeriodSeconds;
            float bandW = MathF.Max(48f, layout.Width * 0.34f);
            float sweepX = tx - bandW + (layout.Width + bandW * 2f) * (float)frac;
            dc.Save();
            dc.ClipRect(new Rect(sweepX, ty - 2f, bandW, layout.Height + 4f));
            layout.Paint(dc, new Point(tx, ty), new Paint(tokens.Foreground));
            dc.Restore();
        }
    }

    private void PaintInspectionOverlay(DrawingContext dc, TextEngine text, Rect plot, int idx, ArcDesignTokens tokens)
    {
        var pt = _points[idx];
        float rawX = X(plot, pt.Step);
        float lineX = MathF.Round(rawX) + 0.5f;

        // Vertical dashed crosshair
        dc.DrawLine(new Point(lineX, plot.Y), new Point(lineX, plot.Bottom), Triage ? tokens.TextMuted : tokens.Border, Triage ? s_gridStroke : s_crosshairStroke);

        float r = TrainingRunTokens.HeadDotRadius;
        double? smooth = SmoothedAt(idx);
        double? val = pt.Validation ?? ValidationAt(idx);
        float anchorY = plot.Y + plot.Height * 0.35f;

        if (smooth is { } s)
        {
            float sy = Y(plot, s);
            anchorY = sy;
            ArcSpecialAiParts.DrawCircle(dc, rawX, sy, r, TrainColor(tokens));
            ArcSpecialAiParts.StrokeCircle(dc, rawX, sy, r, tokens.Surface, s_dotRingStroke);
        }
        if ((Triage ? val : pt.Validation) is { } exactVal)
        {
            float vy = Y(plot, exactVal);
            ArcSpecialAiParts.DrawCircle(dc, rawX, vy, r, ValidationColor(tokens));
            ArcSpecialAiParts.StrokeCircle(dc, rawX, vy, r, tokens.Surface, s_dotRingStroke);
        }

        if (Triage) return;

        // Floating tooltip card positioned smartly to avoid clipping
        string stepTitle = _labels.StepAt(pt.Step);
        string trainStr = (smooth ?? TrainAt(idx)) is { } tv ? TrainingRunFormat.Loss(tv) : _labels.Missing;
        string? valStr = val is { } vv ? TrainingRunFormat.Loss(vv) : null;

        var titleLayout = GetLayout(text, stepTitle, 11f, FontWeight.Medium, tabular: true);
        var trainLbl = GetLayout(text, _labels.Train, 11f, FontWeight.Normal, tabular: false);
        var trainVal = GetLayout(text, trainStr, 11f, FontWeight.Medium, tabular: true);
        TextLayout? valLbl = valStr is not null ? GetLayout(text, _labels.ValidationShort, 11f, FontWeight.Normal, tabular: false) : null;
        TextLayout? valVal = valStr is not null ? GetLayout(text, valStr, 11f, FontWeight.Medium, tabular: true) : null;

        float row1W = 12f + trainLbl.Width + 10f + trainVal.Width;
        float row2W = valLbl is not null && valVal is not null ? 12f + valLbl.Width + 10f + valVal.Width : 0f;
        float contentW = MathF.Max(titleLayout.Width, MathF.Max(row1W, row2W));
        float tipW = contentW + 18f;
        float rowH = 15f;
        float tipH = 12f + 15f + rowH + (valStr is not null ? rowH : 0f);

        float tipX = rawX + 10f;
        if (tipX + tipW > plot.Right - 2f)
        {
            tipX = rawX - 10f - tipW;
        }
        tipX = Math.Clamp(tipX, plot.X + 2f, MathF.Max(plot.X + 2f, plot.Right - tipW - 2f));
        float tipY = Math.Clamp(anchorY - tipH * 0.5f, plot.Y + 2f, MathF.Max(plot.Y + 2f, plot.Bottom - tipH - 2f));

        var tipRect = new Rect(tipX, tipY, tipW, tipH);
        var tipRRect = new RoundRect(tipRect, 8f);
        dc.FillRoundRect(new RoundRect(new Rect(tipX, tipY + 2f, tipW, tipH), 8f), ArcSpecialAiParts.WithAlpha(Color.Black, 0.10f));
        dc.FillRoundRect(tipRRect, tokens.Surface);
        dc.StrokeRoundRect(tipRRect, tokens.Border, s_tooltipBorderStroke);

        float px = tipX + 9f;
        float py = tipY + 6f;
        titleLayout.Paint(dc, new Point(px, py), new Paint(tokens.TextMuted));
        py += 15f;

        // Train row
        ArcSpecialAiParts.DrawCircle(dc, px + 3.5f, py + rowH * 0.5f - 1f, 3f, TrainColor(tokens));
        trainLbl.Paint(dc, new Point(px + 11f, py), new Paint(tokens.TextSecondary));
        trainVal.Paint(dc, new Point(tipRect.Right - 9f - trainVal.Width, py), new Paint(tokens.Foreground));

        // Val row
        if (valLbl is not null && valVal is not null)
        {
            py += rowH;
            ArcSpecialAiParts.DrawCircle(dc, px + 3.5f, py + rowH * 0.5f - 1f, 3f, ValidationColor(tokens));
            valLbl.Paint(dc, new Point(px + 11f, py), new Paint(tokens.TextSecondary));
            valVal.Paint(dc, new Point(tipRect.Right - 9f - valVal.Width, py), new Paint(tokens.Foreground));
        }
    }

    private void UpdateLegendStrings()
    {
        int index = _inspected ?? (_points.Count - 1);
        double? train = null;
        double? validation = null;
        if (index >= 0 && index < _points.Count)
        {
            train = SmoothedAt(index) ?? TrainAt(index);
            validation = ValidationAt(index);
        }

        LegendTrainText = train is { } t ? TrainingRunFormat.Loss(t) : Triage ? "" : _labels.Missing;
        LegendValidationLabel = _isNarrow ? _labels.ValidationShort : _labels.Validation;
        LegendValidationText = validation is { } v ? TrainingRunFormat.Loss(v) : Triage ? "" : _labels.Missing;

        if (Triage)
        {
            LegendTailText = _labels.Step + " " + (_inspected is { } at && at < _points.Count
                ? TrainingRunFormat.Count(_points[at].Step)
                : TrainingRunFormat.Count(_currentStep) + _labels.StepTotal(_totalSteps));
        }
        else if (_inspected is { } insp && insp < _points.Count)
        {
            LegendTailText = _labels.StepAt(_points[insp].Step);
        }
        else if (_status == TrainingRunStatus.Queued || (_status == TrainingRunStatus.Running && _points.Count == 0))
        {
            LegendTailText = string.Empty;
        }
        else
        {
            int epoch = TrainingRunFormat.EpochOf(Math.Min(_currentStep, Math.Max(0, _totalSteps - 1)), _totalSteps, _epochs);
            LegendTailText = _labels.EpochOf(epoch, _epochs);
        }

        AccessibleChartName = _labels.Chart + ", " + (index < 0
            ? _labels.NoSamples
            : _labels.StepAt(_points[index].Step) + ", " + _labels.TrainLoss(LegendTrainText)
              + (validation is null ? string.Empty : ", " + _labels.ValidationLoss(LegendValidationText)));
    }

    private void EnsureGeometry(Rect plot)
    {
        if (!_geometryDirty && plot == _geometryPlot)
        {
            return;
        }
        _geometryDirty = false;
        _geometryPlot = plot;
        _rawPath = BuildPolyline(plot, _trainX, _trainRaw);
        _smoothPath = BuildPolyline(plot, _trainX, _trainSmooth);
        _smoothAreaPath = BuildArea(plot, _trainX, _trainSmooth);
        _valPath = BuildPolyline(plot, _valX, _valY);
    }

    private VectorPath? BuildPolyline(Rect plot, List<double> xs, List<double> ys)
    {
        if (xs.Count == 0) return null;
        var pb = new PathBuilder();
        float x0 = X(plot, xs[0]);
        float y0 = Y(plot, ys[0]);
        pb.MoveTo(x0, y0);
        if (xs.Count == 1)
        {
            pb.LineTo(x0 + 0.01f, y0);
        }
        else
        {
            for (int i = 1; i < xs.Count; i++)
            {
                pb.LineTo(X(plot, xs[i]), Y(plot, ys[i]));
            }
        }
        return pb.ToPath();
    }

    private VectorPath? BuildArea(Rect plot, List<double> xs, List<double> ys)
    {
        if (xs.Count < 2) return null;
        var pb = new PathBuilder();
        float x0 = X(plot, xs[0]);
        pb.MoveTo(x0, plot.Bottom);
        pb.LineTo(x0, Y(plot, ys[0]));
        float lastX = x0;
        for (int i = 1; i < xs.Count; i++)
        {
            lastX = X(plot, xs[i]);
            pb.LineTo(lastX, Y(plot, ys[i]));
        }
        pb.LineTo(lastX, plot.Bottom);
        pb.Close();
        return pb.ToPath();
    }

    private float X(Rect plot, double step)
        => plot.X + (float)(step / _totalSteps) * plot.Width;

    private float Y(Rect plot, double value)
    {
        double top = _yTop ?? 1.0;
        double t = Math.Clamp(value / top, 0.0, 1.0);
        return plot.Bottom - (float)t * plot.Height;
    }

    private double SmoothAtStep(double step)
    {
        if (_trainX.Count == 0) return 0.0;
        if (step <= _trainX[0]) return _trainSmooth[0];
        int last = _trainX.Count - 1;
        if (step >= _trainX[last]) return _trainSmooth[last];
        int lo = 0;
        int hi = last;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) / 2;
            if (_trainX[mid] <= step) lo = mid;
            else hi = mid;
        }
        double span = _trainX[hi] - _trainX[lo];
        double t = span <= 0.0 ? 1.0 : (step - _trainX[lo]) / span;
        return _trainSmooth[lo] + (_trainSmooth[hi] - _trainSmooth[lo]) * t;
    }

    private static double Approach(double value, double target, double k, double snap)
    {
        double next = value + (target - value) * k;
        return Math.Abs(target - next) < snap ? target : next;
    }

    private static int BinarySearch(List<double> xs, double value)
    {
        int lo = 0;
        int hi = xs.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (xs[mid] < value) lo = mid + 1;
            else if (xs[mid] > value) hi = mid - 1;
            else return mid;
        }
        return -1;
    }

    private void EnsureTextEngine(TextEngine engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private TextLayout GetLayout(TextEngine engine, string text, float size, FontWeight weight, bool tabular, float maxW = float.PositiveInfinity)
    {
        float quantMaxW = float.IsFinite(maxW) ? MathF.Round(maxW) : float.PositiveInfinity;
        var key = (text, size, weight, tabular, quantMaxW);
        if (_textCache.TryGetValue(key, out var layout))
        {
            return layout;
        }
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
            Ellipsis = float.IsFinite(quantMaxW) ? "…" : null,
        };
        layout = engine.CreateLayout(text, para, quantMaxW);
        if (_textCache.Count > 128) _textCache.Clear();
        _textCache[key] = layout;
        return layout;
    }
}
