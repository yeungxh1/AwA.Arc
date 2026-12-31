using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained <see cref="DrawingSurface"/> engine for the multi-agent Gantt timeline plot (1:1 port of official
/// <c>TKCode.Arc.AgentTimelinePlot</c>): gridlines, rounded elbow handoff connectors with directional arrowheads
/// and 360 ms reveal sweep, port dots with 160 ms pop, Thinking/Tool/Waiting/Failed/Retry span bars with active
/// leading edge and 1.5 s shine sweep, hover/pin dimming, keyboard focus ring, sweeping playhead, axis ticks with
/// cached <see cref="TextLayout"/>s, and interactive scrubber knob. Zero DOM rebuilds and zero allocations on paint.
/// </summary>
internal sealed class AgentTimelinePlotEngine
{
    public const double CompleteDuration = 0.16;
    public const double RevealDuration = 0.36;
    public const double PortDuration = 0.16;
    public const double ResultPortDelay = 0.26;
    public const double DimDuration = 0.16;
    public const double PlayheadDuration = 0.24;
    public const double DimSpanOpacity = 0.28;
    public const double DimLinkOpacity = 0.16;
    public const double PlayheadOpacity = 0.50;

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private struct SpanState
    {
        public byte Phase; // 0 = not started, 1 = active, 2 = done
        public double ActiveAt;
        public double DoneAt;
        public TimelineTween Hover;
        public TimelineTween Dim;
    }

    private struct LinkState
    {
        public bool Mounted;
        public double MountedAt;
        public TimelineTween Dim;
        public VectorPath? Elbow;
        public float ArrowX;
        public float ArrowY;
        public bool ArrowRight;
    }

    private static readonly Stroke s_glowStroke = new(3.2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_arrowStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round);

    private readonly PathBuilder _pathBuilder = new();
    private List<PathBuilder>? _arrowBuilders;
    private Dictionary<string, TextLayout>? _tickLayouts;
    private TextEngine? _tickEngine;

    private AgentTimelineModel _model = AgentTimelineModel.Empty;
    private AgentTimelinePalette? _palette;
    private AgentTimelineRowPalette[] _rows = [];
    private SpanState[] _spans = [];
    private LinkState[] _links = [];
    private bool[] _spanOn = [];
    private bool[] _linkOn = [];

    private VectorPath? _hatchPath;
    private double _hatchWidth;
    private double _elbowScale = double.NaN;
    private string[] _tickLabels = [];
    private double _tickLabelStep = double.NaN;

    private double _plotWidth = 530.0;
    private double _tickSpacing = AgentTimelineMath.MinTickSpacing;
    private bool _drawArrowheads = true;
    private double _trackLeft = AgentTimelineLayout.TrackLeftPadding;
    private double _trackRight = AgentTimelineLayout.TrackRightPadding;
    private double _axis = 1.0;
    private double _duration;
    private double _now;
    private double _wall;
    private double _openEnd;
    private bool _live;
    private bool _full = true;
    private bool _knobVisible = true;
    private bool _scrubberFocused;
    private bool _scrubberDragging;
    private bool _spanFocused;
    private bool _spanFocusVisible;
    private int _pinned = -1;
    private int _hovered = -1;
    private int _roving = -1;
    private TimelineTween _playhead = new(0.0);
    private TimelineTween _knob = new(1.0);

    public AgentTimelineModel Model => _model;
    public double PlotWidth => _plotWidth;
    public double TrackLeft => _trackLeft;
    public double TrackRight => _trackRight;
    public double Axis => _axis;
    public double Duration => _duration;
    public double Scale => _plotWidth / Math.Max(_axis, 1e-6);
    public bool IsLive => _live;
    public bool KnobVisible => _knobVisible;
    public bool IsScrubberDragging => _scrubberDragging;
    public bool IsScrubberFocused => _scrubberFocused;
    public bool HasSpanFocus => _spanFocused;
    public bool HasVisibleSpanFocus => _spanFocused && _spanFocusVisible;
    public int Pinned => _pinned;
    public int Hovered => _hovered;
    public int Roving => _roving;
    public double PlayheadAlpha => Math.Clamp(_playhead.Value(_wall), 0.0, 1.0);
    public double KnobScale => _knob.Value(_wall);

    internal double SpanOpacity(int span) => span >= 0 && span < _spans.Length ? _spans[span].Dim.Value(_wall) : 1.0;
    internal double LinkOpacity(int link) => link >= 0 && link < _links.Length ? _links[link].Dim.Value(_wall) : 1.0;
    internal double LinkReveal(int link) => link >= 0 && link < _links.Length && _links[link].Mounted ? Reveal(_links[link]) : 0.0;
    internal int SpanPhase(int span) => span >= 0 && span < _spans.Length ? _spans[span].Phase : 0;
    internal bool IsOnPath(int span) => _pinned < 0 || (span >= 0 && span < _spanOn.Length && _spanOn[span]);
    internal bool IsLinkOnPath(int link) => _pinned < 0 || (link >= 0 && link < _linkOn.Length && _linkOn[link]);

    public AgentTimelineRowPalette? RowPalette(int row)
        => row >= 0 && row < _rows.Length ? _rows[row] : null;

    public void SetModel(AgentTimelineModel model)
    {
        _model = model;
        int spanCount = model.Spans.Length;
        int linkCount = model.Handoffs.Length;
        if (_spans.Length != spanCount)
        {
            _spans = new SpanState[spanCount];
            _spanOn = new bool[spanCount];
        }
        if (_links.Length != linkCount)
        {
            _links = new LinkState[linkCount];
            _linkOn = new bool[linkCount];
        }

        for (int i = 0; i < spanCount; i++)
        {
            _spans[i] = new SpanState
            {
                Phase = 0,
                ActiveAt = 0.0,
                DoneAt = double.NegativeInfinity,
                Hover = new TimelineTween(0.0),
                Dim = new TimelineTween(1.0),
            };
        }
        for (int i = 0; i < linkCount; i++)
        {
            _links[i] = new LinkState
            {
                Mounted = false,
                MountedAt = double.NegativeInfinity,
                Dim = new TimelineTween(1.0),
                Elbow = null,
            };
        }

        _elbowScale = double.NaN;
        _pinned = -1;
        _hovered = -1;
        if (_roving >= spanCount)
        {
            _roving = -1;
        }
        RebuildRows();
        SyncStates(animate: false);
    }

    public void SetPalette(AgentTimelinePalette palette)
    {
        _palette = palette;
        RebuildRows();
    }

    private void RebuildRows()
    {
        if (_palette is not { } palette)
        {
            _rows = [];
            return;
        }
        int count = _model.Rows.Length;
        if (_rows.Length != count)
        {
            _rows = new AgentTimelineRowPalette[count];
        }
        for (int i = 0; i < count; i++)
        {
            _rows[i] = palette.Row(i, _model.Rows[i].Agent);
        }
    }

    internal double TickStep => AgentTimelineMath.TickStep(_axis, _plotWidth, _tickSpacing);

    public bool SetGeometry(double plotWidth, AgentTimelineColumns columns, bool drawArrowheads = true)
    {
        double trackRight = columns.TrackRight;
        if (Math.Abs(plotWidth - _plotWidth) < 0.01 && Math.Abs(trackRight - _trackRight) < 0.01
            && _tickSpacing == columns.TickSpacing && _drawArrowheads == drawArrowheads)
        {
            return false;
        }
        _tickSpacing = columns.TickSpacing;
        _drawArrowheads = drawArrowheads;
        _plotWidth = Math.Max(columns.MinimumPlot, plotWidth);
        _trackLeft = AgentTimelineLayout.TrackLeftPadding;
        _trackRight = trackRight;
        _elbowScale = double.NaN;
        return true;
    }

    public bool SetAxis(double axis, double duration)
    {
        axis = Math.Max(axis, 1e-3);
        duration = Math.Max(0.0, duration);
        if (Math.Abs(axis - _axis) > 1e-9 || Math.Abs(duration - _duration) > 1e-9)
        {
            _axis = axis;
            _duration = duration;
            _elbowScale = double.NaN;
            return true;
        }
        return false;
    }

    public bool Advance(double now, double wall, double openEnd, bool live, bool full, bool animate)
    {
        bool moved = Math.Abs(now - _now) > 1e-12
            || Math.Abs(openEnd - _openEnd) > 1e-12
            || live != _live
            || full != _full;
        _now = now;
        _wall = Math.Max(_wall, wall);
        _openEnd = openEnd;
        _live = live;
        _full = full;
        bool changed = SyncStates(animate && full);
        return moved || changed || IsAnimating() || HasShine;
    }

    private bool SyncStates(bool animate)
    {
        bool changed = false;
        var spans = _model.Spans;
        for (int i = 0; i < spans.Length; i++)
        {
            var span = spans[i];
            double end = span.EndAt(_openEnd);
            byte phase = _now + 1e-9 < span.Start
                ? (byte)0
                : (_now < end - 1e-9 || (span.IsOpen && _live)) ? (byte)1 : (byte)2;
            ref var state = ref _spans[i];
            if (phase == state.Phase)
            {
                continue;
            }
            changed = true;
            if (phase == 1)
            {
                state.ActiveAt = _wall;
            }
            else if (phase == 2)
            {
                state.DoneAt = animate && state.Phase == 1 ? _wall : double.NegativeInfinity;
            }
            state.Phase = phase;
        }

        var links = _model.Handoffs;
        for (int i = 0; i < links.Length; i++)
        {
            bool mounted = _now + 1e-9 >= links[i].At;
            ref var state = ref _links[i];
            if (mounted == state.Mounted)
            {
                continue;
            }
            changed = true;
            state.Mounted = mounted;
            state.MountedAt = mounted && animate ? _wall : double.NegativeInfinity;
        }
        return changed;
    }

    public bool IsAnimating()
    {
        double wall = _wall;
        if (_playhead.IsMoving(wall) || _knob.IsMoving(wall))
        {
            return true;
        }
        for (int i = 0; i < _spans.Length; i++)
        {
            ref var state = ref _spans[i];
            if (wall - state.DoneAt < CompleteDuration || state.Hover.IsMoving(wall) || state.Dim.IsMoving(wall))
            {
                return true;
            }
        }
        for (int i = 0; i < _links.Length; i++)
        {
            ref var state = ref _links[i];
            if (wall - state.MountedAt < ResultPortDelay + PortDuration || state.Dim.IsMoving(wall))
            {
                return true;
            }
        }
        return false;
    }

    public bool HasShine
    {
        get
        {
            if (!_full) return false;
            for (int i = 0; i < _spans.Length; i++)
            {
                if (_spans[i].Phase == 1 && _model.Spans[i].Kind != AgentTimelineSpanKind.Waiting)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void SetPlayheadVisible(bool visible, bool animate)
    {
        double target = visible ? PlayheadOpacity : 0.0;
        if (!animate)
        {
            _playhead.Jump(target);
        }
        else if (Math.Abs(_playhead.Target - target) > 1e-9)
        {
            _playhead.Tween(target, _wall, PlayheadDuration, TimelineEase.Standard);
        }
    }

    public void SetKnobVisible(bool visible) => _knobVisible = visible;

    public void SetPinned(int span, bool animate)
    {
        _pinned = span >= 0 && span < _spans.Length ? span : -1;
        if (_pinned >= 0)
        {
            _model.PathOf(_pinned, _spanOn, _linkOn);
        }
        for (int i = 0; i < _spans.Length; i++)
        {
            Fade(ref _spans[i].Dim, _pinned < 0 || _spanOn[i] ? 1.0 : DimSpanOpacity, animate);
        }
        for (int i = 0; i < _links.Length; i++)
        {
            Fade(ref _links[i].Dim, _pinned < 0 || _linkOn[i] ? 1.0 : DimLinkOpacity, animate);
        }
    }

    public bool SetHovered(int span, bool animate)
    {
        if (span == _hovered) return false;
        if (_hovered >= 0 && _hovered < _spans.Length)
        {
            Fade(ref _spans[_hovered].Hover, 0.0, animate);
        }
        _hovered = span;
        if (span >= 0 && span < _spans.Length)
        {
            Fade(ref _spans[span].Hover, 1.0, animate);
        }
        return true;
    }

    public int EnsureRoving()
    {
        if (_roving < 0 || _roving >= _spans.Length || !_model.IsMounted(_roving, _now))
        {
            _roving = _model.FirstMounted(_now);
        }
        return _roving;
    }

    public void SetRoving(int span, bool focused, bool focusVisible)
    {
        _roving = span >= 0 && span < _spans.Length ? span : -1;
        _spanFocused = focused;
        _spanFocusVisible = focusVisible;
    }

    public void SetSpanFocus(bool focused, bool focusVisible)
    {
        _spanFocused = focused;
        _spanFocusVisible = focusVisible;
        if (focused) EnsureRoving();
    }

    public void SetScrubberState(bool focused, bool dragging)
    {
        _scrubberFocused = focused;
        _scrubberDragging = dragging;
        double target = (focused || dragging) ? AgentTimelineLayout.KnobFocusScale : 1.0;
        if (!_full)
        {
            _knob.Jump(target);
        }
        else if (Math.Abs(_knob.Target - target) > 1e-9)
        {
            _knob.Tween(target, _wall, 0.16, TimelineEase.Standard);
        }
    }

    private void Fade(ref TimelineTween tween, double target, bool animate)
    {
        if (!animate)
        {
            tween.Jump(target);
        }
        else if (Math.Abs(tween.Target - target) > 1e-9)
        {
            tween.Tween(target, _wall, DimDuration, TimelineEase.Standard);
        }
    }

    // ---- Hit-testing (surface-local coordinates include TrackLeft offset) ----

    public bool IsInAxisBand(Point surfaceLocal)
    {
        double rowsH = AgentTimelineLayout.RowsHeight(_model.Rows.Length);
        return surfaceLocal.Y >= rowsH - 4.0;
    }

    public double TimeAtSurfaceX(double surfaceX)
    {
        double plotX = surfaceX - _trackLeft;
        return Math.Clamp(plotX / Math.Max(Scale, 1e-9), 0.0, _duration);
    }

    public int SpanAtSurfacePoint(Point surfaceLocal)
    {
        double plotX = surfaceLocal.X - _trackLeft;
        double plotY = surfaceLocal.Y;
        int row = (int)Math.Floor((plotY - AgentTimelineLayout.TopPadding) / AgentTimelineLayout.RowHeight);
        if (row < 0 || row >= _model.Rows.Length)
        {
            return -1;
        }
        double top = AgentTimelineLayout.BarY(row) - 2.0;
        if (plotY < top || plotY > top + AgentTimelineLayout.BarHeight + 4.0)
        {
            return -1;
        }

        var info = _model.Rows[row];
        double scale = Scale;
        int best = -1;
        for (int i = info.First; i < info.First + info.Count; i++)
        {
            var span = _model.Spans[i];
            if (!_model.IsMounted(i, _now))
            {
                break;
            }
            var rect = VisibleRect(i, scale);
            double left = rect.X;
            double right = rect.Right;
            if (rect.Width < 6f)
            {
                double middle = (left + right) * 0.5;
                left = middle - 3.0;
                right = middle + 3.0;
            }
            if (plotX >= left && plotX <= right)
            {
                best = i;
                if (span.Start * scale <= plotX)
                {
                    continue;
                }
            }
        }
        return best;
    }

    /// <summary>The drawn box of a span now (start to now or its end), in plot coordinates (excluding TrackLeft).</summary>
    public Rect VisibleRect(int span, double scale)
    {
        var info = _model.Spans[span];
        double end = Math.Max(info.Start, Math.Min(info.EndAt(_openEnd), _now));
        return AgentTimelineLayout.SpanRect(info.Start, end, scale, info.Row);
    }

    /// <summary>The whole box of a span (start to its end), in plot coordinates (excluding TrackLeft).</summary>
    public Rect FullRect(int span)
    {
        var info = _model.Spans[span];
        return AgentTimelineLayout.SpanRect(info.Start, Math.Max(info.Start, info.EndAt(_openEnd)), Scale, info.Row);
    }

    // ---- Measure & Paint ----

    public Size Measure()
    {
        float w = (float)(_trackLeft + _plotWidth + _trackRight);
        float h = (float)AgentTimelineLayout.PlotHeight(_model.Rows.Length);
        return new Size(w, h);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect bounds)
    {
        if (_palette is not { } palette)
        {
            return;
        }

        if (!ReferenceEquals(_tickEngine, engine))
        {
            _tickEngine = engine;
            _tickLayouts?.Clear();
        }

        double scale = Scale;
        double rowsHeight = AgentTimelineLayout.RowsHeight(_model.Rows.Length);
        float fRowsH = (float)rowsHeight;
        float ox = bounds.X + (float)_trackLeft;
        float oy = bounds.Y;
        float fPlotW = (float)_plotWidth;

        dc.Save();
        dc.Translate(ox, oy);

        // 1. Vertical gridlines at nice ticks
        double step = TickStep;
        int ticks = AgentTimelineMath.TickCount(_axis, step);
        for (int k = 0; k < ticks; k++)
        {
            float gx = MathF.Round((float)(k * step * scale)) + 0.5f;
            dc.DrawLine(new Point(gx, 0f), new Point(gx, fRowsH), palette.Grid, AgentTimelinePalette.Stroke1);
        }

        // 2. Cached elbow connectors (built only when scale changes)
        EnsureElbows(scale);
        DrawConnectors(dc, scale);

        // 3. Spans (Thinking / Tool / Waiting / Failed / Retry / Leading Edge / Shine)
        DrawSpans(dc, palette, scale);

        // 4. Port dots at upper bar edges
        DrawPorts(dc, palette, scale);

        // 5. Keyboard focus ring on roving span
        if (_roving >= 0 && _roving < _spans.Length && HasVisibleSpanFocus && _model.IsMounted(_roving, _now))
        {
            var rect = VisibleRect(_roving, scale);
            var inflated = new Rect(rect.X - 3f, rect.Y - 3f, rect.Width + 6f, rect.Height + 6f);
            var focusRr = new RoundRect(inflated, (float)(AgentTimelineLayout.SpanRadius + 3.0));
            dc.StrokeRoundRect(in focusRr, palette.Focus, AgentTimelinePalette.FocusStroke);
        }

        // 6. Sweeping playhead line
        double playhead = PlayheadAlpha;
        if (playhead > 0.001)
        {
            float px = (float)(_now * scale);
            var ink = _model.Rows.Length > 0 ? _model.Rows[0].Agent.Color ?? palette.Foreground : palette.Foreground;
            var headColor = ArcSpecialAiParts.WithAlpha(ink, ink.A * (float)playhead);
            dc.DrawLine(new Point(px, 0f), new Point(px, fRowsH), headColor, AgentTimelinePalette.Stroke1);
        }

        // 7. Horizontal axis line and cached tick labels
        dc.DrawLine(new Point(0f, fRowsH + 0.5f), new Point(fPlotW, fRowsH + 0.5f), palette.Border, AgentTimelinePalette.Stroke1);
        var labels = GetTickLabels(step, ticks);
        var tickPaint = new Paint(palette.Muted);
        for (int k = 0; k < ticks; k++)
        {
            var layout = GetTickLayout(engine, labels[k]);
            float tx = (float)(k * step * scale) - layout.Width * 0.5f;
            float ty = fRowsH + (float)AgentTimelineLayout.TickLabelTop;
            layout.Paint(dc, new Point(tx, ty), tickPaint);
        }

        // 8. Scrubber knob on the axis line (hidden in live mode)
        if (_knobVisible)
        {
            float kx = (float)(Math.Min(_now, _duration) * scale);
            float ky = fRowsH + 0.5f;
            float r = (float)(AgentTimelineLayout.KnobRadius * Math.Max(0.5, _knob.Value(_wall)));
            float outer = r + (float)AgentTimelineLayout.KnobRing;
            ArcSpecialAiParts.DrawCircle(dc, kx, ky, outer, palette.Surface);
            var knob = _model.Rows.Length > 0 ? _model.Rows[0].Agent.Color ?? palette.Foreground : palette.Foreground;
            ArcSpecialAiParts.DrawCircle(dc, kx, ky, r, knob);
            if (_scrubberFocused)
            {
                ArcSpecialAiParts.StrokeCircle(dc, kx, ky, r + 3f, palette.Focus, AgentTimelinePalette.FocusStroke);
            }
        }

        dc.Restore();
    }

    private void DrawConnectors(DrawingContext dc, double scale)
    {
        for (int i = 0; i < _links.Length; i++)
        {
            ref var state = ref _links[i];
            if (!state.Mounted || state.Elbow is not { } elbow)
            {
                continue;
            }
            var link = _model.Handoffs[i];
            var row = RowPalette(link.LowerRow);
            if (row is null) continue;

            double alpha = Math.Clamp(state.Dim.Value(_wall), 0.0, 1.0);
            double reveal = _full ? Reveal(state) : 1.0;
            if (alpha <= 0.001 || reveal <= 0.001)
            {
                continue;
            }

            double top = AgentTimelineLayout.BarBottom(link.UpperRow) - 1.0;
            double bottom = AgentTimelineLayout.BarCenter(link.LowerRow) + 2.5;
            double height = (bottom - top) * reveal;
            float clipX = -16f;
            float clipW = (float)(_plotWidth + 32.0);
            var clip = link.IsDispatch
                ? new Rect(clipX, (float)top, clipW, (float)height)
                : new Rect(clipX, (float)(bottom - height), clipW, (float)height);

            bool highlighted = _pinned >= 0 && _linkOn[i];
            var strokeColor = ArcSpecialAiParts.WithAlpha(row.Connector, row.Connector.A * (float)alpha);
            var stroke = highlighted ? AgentTimelinePalette.ConnectorHighlightStroke : AgentTimelinePalette.ConnectorStroke;

            dc.Save();
            dc.ClipRect(clip);
            if (highlighted || reveal < 0.999)
            {
                // Soft glow under active/pinned handoff connector
                var glowColor = ArcSpecialAiParts.WithAlpha(row.Connector, row.Connector.A * (float)(alpha * 0.24));
                dc.StrokePath(elbow, glowColor, s_glowStroke);
            }
            dc.StrokePath(elbow, strokeColor, stroke);

            // Crisp directional arrowhead at destination tip
            if (reveal >= 0.85 && _drawArrowheads)
            {
                float tipAlpha = (float)(alpha * Math.Clamp((reveal - 0.85) / 0.15, 0.0, 1.0));
                DrawArrowhead(dc, i, state.ArrowX, state.ArrowY, link.IsDispatch, row.Connector, tipAlpha, highlighted);
            }
            dc.Restore();
        }
    }

    private void DrawArrowhead(DrawingContext dc, int linkIndex, float tipX, float tipY, bool isDispatch, Color color, float alpha, bool glow)
    {
        if (alpha <= 0.01f) return;
        const float size = 3.2f;
        var builders = _arrowBuilders ??= new List<PathBuilder>(8);
        while (builders.Count <= linkIndex) builders.Add(new PathBuilder());
        var pb = builders[linkIndex];
        pb.Clear();
        if (isDispatch)
        {
            pb.MoveTo(tipX - size, tipY - size * 0.72f);
            pb.LineTo(tipX + 0.5f, tipY);
            pb.LineTo(tipX - size, tipY + size * 0.72f);
        }
        else
        {
            pb.MoveTo(tipX - size * 0.72f, tipY + size + 1.5f);
            pb.LineTo(tipX, tipY + 1.0f);
            pb.LineTo(tipX + size * 0.72f, tipY + size + 1.5f);
        }
        if (glow)
        {
            ArcSpecialAiParts.DrawCircle(dc, tipX, tipY, 4.5f, ArcSpecialAiParts.WithAlpha(color, color.A * alpha * 0.25f));
        }
        dc.StrokePath(pb.ToPathShared(), ArcSpecialAiParts.WithAlpha(color, color.A * alpha), s_arrowStroke);
    }

    private void DrawPorts(DrawingContext dc, AgentTimelinePalette palette, double scale)
    {
        for (int i = 0; i < _links.Length; i++)
        {
            ref var state = ref _links[i];
            if (!state.Mounted) continue;
            var link = _model.Handoffs[i];
            var row = RowPalette(link.LowerRow);
            if (row is null) continue;

            double pop = _full ? PortPop(state, link.IsDispatch) : 1.0;
            double alpha = Math.Clamp(state.Dim.Value(_wall), 0.0, 1.0) * pop;
            if (alpha <= 0.001) continue;

            float fAlpha = (float)alpha;
            float size = (float)(0.4 + 0.6 * pop);
            float cx = (float)(link.At * scale);
            float cy = (float)AgentTimelineLayout.BarBottom(link.UpperRow);
            float r = (float)AgentTimelineLayout.PortRadius * size;
            float ring = (float)(AgentTimelineLayout.PortRadius + AgentTimelineLayout.PortRing) * size;

            ArcSpecialAiParts.DrawCircle(dc, cx, cy, ring, ArcSpecialAiParts.WithAlpha(palette.Surface, palette.Surface.A * fAlpha));
            ArcSpecialAiParts.DrawCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(row.Solid, row.Solid.A * fAlpha));
        }
    }

    private void DrawSpans(DrawingContext dc, AgentTimelinePalette palette, double scale)
    {
        var spans = _model.Spans;
        for (int i = 0; i < spans.Length; i++)
        {
            ref var state = ref _spans[i];
            if (state.Phase == 0) continue;

            var span = spans[i];
            var row = RowPalette(span.Row);
            if (row is null) continue;

            var rect = VisibleRect(i, scale);
            if (rect.Width <= 0.01f) continue;

            double done = Completion(state);
            float rightR = (float)Math.Min(
                AgentTimelineLayout.ActiveEdgeRadius + (AgentTimelineLayout.SpanRadius - AgentTimelineLayout.ActiveEdgeRadius) * done,
                rect.Width * 0.5);
            float leftR = (float)Math.Min(AgentTimelineLayout.SpanRadius, rect.Width * 0.5);
            float halfH = rect.Height * 0.5f;
            float tl = MathF.Min(leftR, halfH);
            float tr = MathF.Min(rightR, halfH);
            var box = new RoundRect(rect, tl, tr, tr, tl);

            float dim = (float)Math.Clamp(state.Dim.Value(_wall), 0.0, 1.0);
            float hover = (float)Math.Clamp(state.Hover.Value(_wall), 0.0, 1.0);

            switch (span.Kind)
            {
                case AgentTimelineSpanKind.Thinking:
                {
                    Color fill = hover > 0.001f ? Oklch.MixOklab(row.Thinking, row.ThinkingHover, hover) : row.Thinking;
                    dc.FillRoundRect(in box, ArcSpecialAiParts.WithAlpha(fill, fill.A * dim));
                    break;
                }
                case AgentTimelineSpanKind.Tool:
                {
                    float failed = span.IsFailed ? (float)done : 0f;
                    if (failed < 0.999f)
                    {
                        float toolHover = hover * (1f - failed);
                        Color baseFill = toolHover > 0.001f ? Oklch.MixOklab(row.Solid, row.ToolHover, toolHover) : row.Solid;
                        dc.FillRoundRect(in box, ArcSpecialAiParts.WithAlpha(baseFill, baseFill.A * dim * (1f - failed)));
                    }
                    if (failed > 0.001f)
                    {
                        float fa = dim * failed;
                        dc.FillRoundRect(in box, ArcSpecialAiParts.WithAlpha(palette.FailedFill, palette.FailedFill.A * fa));
                        var insetBox = DeflateRoundRect(rect, tl, tr);
                        dc.StrokeRoundRect(in insetBox, ArcSpecialAiParts.WithAlpha(palette.FailedInset, palette.FailedInset.A * fa), AgentTimelinePalette.Stroke1);
                    }
                    break;
                }
                default:
                {
                    dc.FillRoundRect(in box, ArcSpecialAiParts.WithAlpha(row.WaitingFill, row.WaitingFill.A * dim));
                    dc.Save();
                    dc.ClipRoundRect(in box);
                    dc.Translate(rect.Right, rect.Bottom);
                    dc.StrokePath(GetHatchPath(_plotWidth + 64.0), ArcSpecialAiParts.WithAlpha(row.Hatch, row.Hatch.A * dim), AgentTimelinePalette.Stroke1);
                    dc.Restore();
                    var insetBox = DeflateRoundRect(rect, tl, tr);
                    dc.StrokeRoundRect(in insetBox, ArcSpecialAiParts.WithAlpha(row.WaitingInset, row.WaitingInset.A * dim), AgentTimelinePalette.Stroke1);
                    break;
                }
            }

            // Square leading edge while active, fading over 160 ms on completion
            double edge = state.Phase == 1 ? 1.0 : 1.0 - done;
            if (edge > 0.001 && rect.Width > 0f)
            {
                Color edgeCol = span.Kind == AgentTimelineSpanKind.Tool ? row.ToolEdge : row.Solid;
                float edgeW = MathF.Min((float)AgentTimelineLayout.LeadingEdgeWidth, rect.Width);
                var strip = new Rect(rect.Right - edgeW, rect.Y, edgeW, rect.Height);
                dc.Save();
                dc.ClipRoundRect(in box);
                dc.FillRect(strip, ArcSpecialAiParts.WithAlpha(edgeCol, edgeCol.A * dim * (float)edge));
                dc.Restore();
            }

            // 28 px white shine sweeping across active Thinking / Tool spans every 1.5 s (Full motion only)
            if (state.Phase == 1 && _full && span.Kind != AgentTimelineSpanKind.Waiting)
            {
                double offset = AgentTimelineLayout.ShineOffset(_wall - state.ActiveAt, rect.Width);
                if (offset < rect.Width)
                {
                    dc.Save();
                    dc.ClipRoundRect(in box);
                    dc.Translate(rect.X + (float)offset, rect.Y);
                    dc.FillRect(new Rect(0f, 0f, (float)AgentTimelineLayout.ShineWidth, rect.Height), palette.ShinePaint);
                    dc.Restore();
                }
            }

            // Failed cross / Retry arrow once completed (160 ms scale & fade in)
            if (state.Phase == 2 && span.Kind == AgentTimelineSpanKind.Tool && (span.IsFailed || span.IsRetry))
            {
                double appear = _full ? IconAppear(state) : 1.0;
                if (appear > 0.01)
                {
                    var iconPath = span.IsFailed ? AgentTimelineIcons.CircleX24 : AgentTimelineIcons.RotateCw24;
                    Color iconCol = span.IsFailed ? palette.Danger : palette.Surface;
                    float iconAlpha = dim * (float)appear;
                    float size = (float)(AgentTimelineLayout.IconSize * (0.5 + 0.5 * appear));
                    float cx = rect.X + rect.Width * 0.5f;
                    float cy = rect.Y + rect.Height * 0.5f;
                    float s = size / 24f;

                    dc.Save();
                    dc.ClipRoundRect(in box);
                    dc.Translate(cx - size * 0.5f, cy - size * 0.5f);
                    dc.Transform(Matrix3x2.CreateScale(s));
                    dc.StrokePath(iconPath, ArcSpecialAiParts.WithAlpha(iconCol, iconCol.A * iconAlpha), AgentTimelinePalette.IconStroke24);
                    dc.Restore();
                }
            }
        }
    }

    private static RoundRect DeflateRoundRect(Rect rect, float tl, float tr)
    {
        float w = MathF.Max(0f, rect.Width - 1f);
        float h = MathF.Max(0f, rect.Height - 1f);
        float itl = MathF.Max(0f, tl - 0.5f);
        float itr = MathF.Max(0f, tr - 0.5f);
        return new RoundRect(new Rect(rect.X + 0.5f, rect.Y + 0.5f, w, h), itl, itr, itr, itl);
    }

    private VectorPath GetHatchPath(double width)
    {
        if (_hatchPath is not null && _hatchWidth >= width)
        {
            return _hatchPath;
        }
        _hatchWidth = Math.Max(width, 64.0);
        double pitch = 5.0 * Math.Sqrt(2.0);
        double first = 0.5 * Math.Sqrt(2.0);
        double h = AgentTimelineLayout.BarHeight;
        _pathBuilder.Clear();
        for (double x = -first; x > -_hatchWidth - h; x -= pitch)
        {
            _pathBuilder.MoveTo((float)(x - 1.0), 1f);
            _pathBuilder.LineTo((float)(x + h + 1.0), (float)(-h - 1.0));
        }
        _hatchPath = _pathBuilder.ToPath();
        return _hatchPath;
    }

    private void EnsureElbows(double scale)
    {
        if (!double.IsNaN(_elbowScale) && Math.Abs(_elbowScale - scale) < 1e-9)
        {
            return;
        }
        _elbowScale = scale;
        for (int i = 0; i < _links.Length; i++)
        {
            var link = _model.Handoffs[i];
            double x = link.At * scale;
            double top = AgentTimelineLayout.BarBottom(link.UpperRow);
            double middle = AgentTimelineLayout.BarCenter(link.LowerRow);
            double end = double.NaN;
            if (link.LowerSpan >= 0)
            {
                var lower = _model.Spans[link.LowerSpan];
                end = link.IsDispatch
                    ? lower.Start * scale + AgentTimelineLayout.SpanInset
                    : lower.End * scale - AgentTimelineLayout.SpanInset;
                if (!double.IsFinite(end))
                {
                    end = double.NaN;
                }
            }
            _links[i].Elbow = AgentTimelineLayout.BuildElbowPath(_pathBuilder, link.IsDispatch, x, top, middle, end);
            if (link.IsDispatch)
            {
                double right = double.IsFinite(end) ? Math.Max(end, x) : x + AgentTimelineLayout.ConnectorRadius;
                _links[i].ArrowX = (float)right;
                _links[i].ArrowY = (float)middle;
                _links[i].ArrowRight = true;
            }
            else
            {
                _links[i].ArrowX = (float)x;
                _links[i].ArrowY = (float)top;
                _links[i].ArrowRight = false;
            }
        }
    }

    private string[] GetTickLabels(double step, int count)
    {
        if (_tickLabels.Length != count || Math.Abs(_tickLabelStep - step) > 1e-12)
        {
            _tickLabelStep = step;
            _tickLabels = new string[count];
            for (int k = 0; k < count; k++)
            {
                _tickLabels[k] = AgentTimelineMath.Tick(k * step);
            }
        }
        return _tickLabels;
    }

    private TextLayout GetTickLayout(TextEngine engine, string text)
    {
        var tickLayouts = _tickLayouts ??= new Dictionary<string, TextLayout>(64, StringComparer.Ordinal);
        if (!tickLayouts.TryGetValue(text, out var layout))
        {
            if (tickLayouts.Count > 64)
            {
                tickLayouts.Clear();
            }
            var style = new TextStyle
            {
                FontFamilies = AgentTimelineLayout.UiFonts,
                FontSize = (float)AgentTimelineLayout.TickFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                Features = s_tabular,
            };
            layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
            tickLayouts[text] = layout;
        }
        return layout;
    }

    private double Reveal(in LinkState link)
    {
        if (double.IsNegativeInfinity(link.MountedAt)) return 1.0;
        return AgentTimelineMath.EaseStandard(Math.Clamp((_wall - link.MountedAt) / RevealDuration, 0.0, 1.0));
    }

    private double PortPop(in LinkState link, bool dispatch)
    {
        if (double.IsNegativeInfinity(link.MountedAt)) return 1.0;
        double delay = dispatch ? 0.0 : ResultPortDelay;
        return AgentTimelineMath.EaseEnter(Math.Clamp((_wall - link.MountedAt - delay) / PortDuration, 0.0, 1.0));
    }

    private double Completion(in SpanState state)
    {
        if (state.Phase != 2) return 0.0;
        if (double.IsNegativeInfinity(state.DoneAt)) return 1.0;
        return AgentTimelineMath.EaseStandard(Math.Clamp((_wall - state.DoneAt) / CompleteDuration, 0.0, 1.0));
    }

    private double IconAppear(in SpanState state)
    {
        if (double.IsNegativeInfinity(state.DoneAt)) return 1.0;
        return AgentTimelineMath.EaseEnter(Math.Clamp((_wall - state.DoneAt) / CompleteDuration, 0.0, 1.0));
    }
}
