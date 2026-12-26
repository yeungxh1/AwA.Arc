using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Stateful animation, hit-testing, and vector rendering engine for the <see cref="BranchGraph"/> stage.
/// 1:1 port of official Arc <c>BranchGraphStage.cs</c> and <c>BranchGraphStage.Render.cs</c>, rendered inside a single
/// <see cref="AwAUI.UI.DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class BranchGraphStageEngine
{
    // Geometry constants matching BranchGraphToken & BranchGraphStage.Render.cs 1:1
    public const double RowHeight = 44.0;
    public const double LaneGap = 18.0;
    public const double LaneStart = 22.0;
    public const double GutterWidth = 80.0;
    public const double TopInset = 6.0;
    public const double BottomInset = 4.0;
    public const double SideInset = 4.0;

    public const double DimText = 0.42;
    public const double DimNode = 0.35;
    public const double DimEdge = 0.28;
    public const double InspectScale = 1.28;

    private const double DimSeconds = 0.2;
    private const double FillSeconds = 0.15;
    private const double ScaleTau = 0.055;
    private const double CardFollowTau = 0.045;
    private const double CardInSeconds = 0.2;
    private const double CardOutSeconds = 0.15;
    private const double CardOutDelay = 0.08;

    private const double TextSize = 13.0;
    private const double SmallSize = 12.0;
    private const double MergeIconSize = 14.0;
    private const double MergeIconGap = 8.0;
    private const double PillHeight = 22.0;
    private const double PillPadding = 8.0;
    private const double PillDot = 6.0;
    private const double PillGap = 4.0;
    private const double PillLead = 8.0;
    private const double AvatarSize = 20.0;
    private const double HashWidth = 64.0;
    private const double DateWidth = 88.0;
    private const double DotRadius = 5.0;
    private const double HaloRadius = 8.0;
    private const double MergeRadius = 4.25;
    private const double LineWidth = 2.0;
    private const double RingWidth = 1.5;
    private const double DetailWidth = 340.0;
    private const double DetailLeft = 72.0;
    private const double DetailOffset = 4.0;
    private const double DetailPadX = 16.0;
    private const double DetailPadY = 12.0;
    private const double DetailGap = 8.0;
    private const double DetailMargin = 8.0;
    private const double DiffBlock = 7.0;
    private const double DiffBlockGap = 2.0;
    private const double StageRadius = 16.0;
    private const double RowRadius = 14.0;
    private const double CardRadius = 18.0;
    private const double BlockRadius = 2.0;

    // Responsive column breakpoints (outer card = stage width + 18)
    public const double DateFrom = 720.0;
    public const double AuthorFrom = 560.0;
    public const double HashFrom = 400.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "ui-monospace", "monospace"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_solidLineStroke = new((float)LineWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_drawLineStroke = new((float)LineWidth, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_ringStroke = new((float)RingWidth, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_hairlineStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_iconStroke24 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    private static readonly BoxShadow s_floatingShadowDark = new(0f, 22f, 55f, 0f, new Color(0f, 0f, 0f, 0.34f));
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 20f, 48f, 0f, new Color(0f, 0f, 0f, 0.11f));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, new Color(0f, 0f, 0f, 0.04f));

    private static readonly VectorPath s_mergeIconPath = BuildMergeIconPath();
    private static readonly VectorPath s_commitIconPath = BuildCommitIconPath();

    // Model & callbacks
    private BranchGraphModel? _model;
    private BranchGraphLayout? _layout;
    private BranchGraphLabels _labels = new();
    private Action<BranchGraphItem>? _onCommitDrawn;
    private Action<BranchGraphCommit?>? _onActiveChanged;

    // Choreography (story-paced seconds)
    private double _t;
    private double _wall;
    private double _transitionStart;
    private double _transitionEnd;
    private bool _sweeping;
    private BranchGraphTrack[] _tracks = [];
    private readonly List<BranchGraphEdgeTrack> _edgeTracks = new();
    private BranchGraphPose[] _poses = [];
    private double[] _edgeProgress = [];
    private double _heightFrom;
    private double _heightTo;
    private double _heightStart;
    private double _rows = 1.0;
    private string[] _hash = [];
    private string?[] _hashNext = [];
    private double[] _hashSwapAt = [];
    private double[] _flashStart = [];
    private BranchGraphPill[][] _pills = [];
    private double[] _pillStart = [];
    private bool[] _reported = [];

    // Inspection (wall seconds)
    private int _hover = -1;
    private int _active = -1;
    private int _inspected = -1;
    private double[] _dim = [];
    private double[] _dimFrom = [];
    private double[] _dimTo = [];
    private double _dimStart = double.NegativeInfinity;
    private double[] _fill = [];
    private double[] _fillFrom = [];
    private double[] _fillTo = [];
    private double _fillStart = double.NegativeInfinity;
    private double[] _hoverScale = [];

    // Detail card
    private int _cardItem = -1;
    private double _cardY;
    private bool _cardAbove;
    private double _cardShownAt = double.NegativeInfinity;
    private double _cardHideAt = double.PositiveInfinity;
    private double _cardOpacity;
    private double _cardRise;
    private double _cardScale = 1.0;

    // Last rendered stage width for hit-testing and card positioning
    private double _lastWidth = 640.0;

    // Caches
    private readonly Dictionary<long, BranchGraphPath> _paths = new();
    private readonly Dictionary<long, (Point From, Point To, bool MergeIn)> _pathKeys = new();
    private readonly Dictionary<string, (Color A, Color B)> _avatarColors = new(StringComparer.Ordinal);
    private (Color A, Color B)[] _itemAvatarColors = [];
    private (Point Center, float Radius, LinearGradientBrush? Brush)[] _itemAvatarBrushes = [];
    private int[] _drawOrder = [];
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new();
    private TextEngine? _cachedTextEngine;

    private enum FontKind : byte
    {
        Body = 0,
        Medium = 1,
        Mono = 2,
    }

    private readonly record struct TextCacheKey(string Text, FontKind Font, int SizeHalfPx, int MaxWidthPx, int MaxLines, bool Wrap);

    public BranchGraphModel? Model => _model;
    public BranchGraphLayout? Layout => _layout;
    public BranchGraphStrategy Strategy => _layout?.Strategy ?? BranchGraphStrategy.Before;
    public bool IsSweeping => _sweeping;
    public int CardItem => _cardOpacity > 0.001 || _cardHideAt > _wall ? _cardItem : -1;
    public int InspectedItem => _inspected;
    public int ActiveItem => _active;
    public int HoverItem => _hover;
    public double RowsShown => _rows;
    public double RemainingSeconds => Math.Max(0.0, _transitionEnd - _t);
    public double StageWidth => _lastWidth;

    public BranchGraphPose PoseOf(int item) => item >= 0 && item < _poses.Length ? _poses[item] : default;

    public string HashShownBy(int item) => item >= 0 && item < _hash.Length ? _hash[item] : string.Empty;

    public double EdgeProgress(int parent, int child)
    {
        for (int i = 0; i < _edgeTracks.Count; i++)
        {
            if (_edgeTracks[i].Spec.Parent == parent && _edgeTracks[i].Spec.Child == child)
            {
                return i < _edgeProgress.Length ? _edgeProgress[i] : 0.0;
            }
        }
        return 0.0;
    }

    public double RowTop(double rowY) => 1.0 + TopInset + rowY;

    public Point DotOf(in BranchGraphPose pose) => new((float)pose.X, (float)(RowTop(pose.RowY) + RowHeight * 0.5));

    public double StageHeightFor(double rows) => 2.0 + TopInset + BottomInset + Math.Max(1.0, rows) * RowHeight;

    private static double LaneX(int lane) => 1.0 + LaneStart + lane * LaneGap;

    private static double GutterOf(int lanes) => Math.Max(GutterWidth, LaneStart * 2.0 + (lanes - 1) * LaneGap);

    public void ConfigureCallbacks(BranchGraphLabels labels, Action<BranchGraphItem>? onCommitDrawn, Action<BranchGraphCommit?>? onActiveChanged)
    {
        _labels = labels;
        _onCommitDrawn = onCommitDrawn;
        _onActiveChanged = onActiveChanged;
    }

    public void SetModel(BranchGraphModel model, BranchGraphStrategy strategy, bool drawn)
    {
        _model = model;
        _layout = model[strategy];
        int n = model.Items.Length;
        _tracks = new BranchGraphTrack[n];
        _poses = new BranchGraphPose[n];
        _hash = new string[n];
        _hashNext = new string?[n];
        _hashSwapAt = new double[n];
        _flashStart = new double[n];
        _pills = new BranchGraphPill[n][];
        _pillStart = new double[n];
        _reported = new bool[n];
        _dim = new double[n];
        _dimFrom = new double[n];
        _dimTo = new double[n];
        _fill = new double[n];
        _fillFrom = new double[n];
        _fillTo = new double[n];
        _hoverScale = new double[n];
        _drawOrder = new int[n];
        _itemAvatarColors = new (Color, Color)[n];
        _itemAvatarBrushes = new (Point, float, LinearGradientBrush?)[n];

        for (int i = 0; i < n; i++)
        {
            _itemAvatarColors[i] = ComputeAvatarColors(model.Items[i]);
            int row = _layout.Row[i];
            double x = LaneX(_layout.Lane[i]);
            double y = Math.Max(0, row) * RowHeight;
            _poses[i] = drawn && row >= 0 ? BranchGraphPose.Shown(x, y) : BranchGraphPose.Hidden(x, y);
            _tracks[i] = new BranchGraphTrack { Kind = BranchGraphTrackKind.Static, From = _poses[i], To = _poses[i], Ring = double.NaN };
            _hash[i] = _layout.Hash[i];
            _hashSwapAt[i] = double.NaN;
            _flashStart[i] = double.NaN;
            _pills[i] = _layout.Pills[i];
            _pillStart[i] = double.NegativeInfinity;
            _hoverScale[i] = 1.0;
            _reported[i] = false;
        }

        _edgeTracks.Clear();
        for (int i = 0; i < _layout.Edges.Length; i++)
        {
            _edgeTracks.Add(new BranchGraphEdgeTrack { Spec = _layout.Edges[i], From = drawn ? 1.0 : 0.0, Show = drawn, Start = 0.0 });
        }
        _edgeProgress = new double[_edgeTracks.Count];
        _sweeping = false;
        _transitionStart = _t;
        _transitionEnd = _t;
        _rows = _heightFrom = _heightTo = _layout.RowCount;
        _heightStart = _t;
        _hover = -1;
        _active = -1;
        _inspected = -1;
        _cardItem = -1;
        _cardOpacity = 0.0;
        _cardHideAt = double.NegativeInfinity;
        _dimStart = _fillStart = double.NegativeInfinity;
        _paths.Clear();
        _pathKeys.Clear();

        Evaluate(animates: false);
        if (drawn)
        {
            ReportAll(model);
        }
    }

    public void StartSweep(bool animates)
    {
        if (_model is null || _layout is null) return;
        if (!animates)
        {
            ShowAll();
            return;
        }

        var layout = _layout;
        int n = _model.Items.Length;
        double bottom = 0.0;
        for (int i = 0; i < n; i++)
        {
            if (layout.Row[i] >= 0)
            {
                bottom = Math.Max(bottom, layout.Row[i] * RowHeight);
            }
        }

        double end = 0.0;
        for (int i = 0; i < n; i++)
        {
            int row = layout.Row[i];
            var target = BranchGraphPose.Shown(LaneX(layout.Lane[i]), Math.Max(0, row) * RowHeight);
            if (row < 0)
            {
                var hidden = BranchGraphPose.Hidden(target.X, target.RowY);
                _tracks[i] = new BranchGraphTrack { Kind = BranchGraphTrackKind.Static, From = hidden, To = hidden, Ring = double.NaN };
                continue;
            }
            double land = Math.Max(0.0, BranchGraphMotion.SweepStart + (bottom - target.RowY) / BranchGraphMotion.SweepSpeed - BranchGraphMotion.SweepLead);
            _tracks[i] = new BranchGraphTrack
            {
                Kind = BranchGraphTrackKind.Appear,
                From = BranchGraphPose.Hidden(target.X, target.RowY),
                To = target,
                Start = land,
                Land = land,
                Ring = double.NaN,
            };
            _pillStart[i] = _t + Math.Max(BranchGraphMotion.TagDelay, land);
            _reported[i] = false;
            end = Math.Max(end, land + BranchGraphMotion.LandSettle);
        }

        _edgeTracks.Clear();
        for (int i = 0; i < layout.Edges.Length; i++)
        {
            _edgeTracks.Add(new BranchGraphEdgeTrack { Spec = layout.Edges[i], From = 0.0, Show = true, Sweep = true });
        }
        _edgeProgress = new double[_edgeTracks.Count];
        _sweeping = true;
        _transitionStart = _t;
        _transitionEnd = _t + end;
        Evaluate(animates: true);
    }

    public void ShowAll()
    {
        if (_model is null || _layout is null) return;
        Jump(_layout);
    }

    public bool GoTo(BranchGraphStrategy strategy, bool animates)
    {
        if (_model is null || _layout is null) return false;
        var to = _model[strategy];
        if (!animates)
        {
            Jump(to);
            return false;
        }
        Plan(to);
        return NeedsFrames();
    }

    public void Jump(BranchGraphLayout to)
    {
        if (_model is null) return;
        _layout = to;
        for (int i = 0; i < _poses.Length; i++)
        {
            int row = to.Row[i];
            double x = LaneX(to.Lane[i]);
            double y = Math.Max(0, row) * RowHeight;
            var pose = row >= 0 ? BranchGraphPose.Shown(x, y) : BranchGraphPose.Hidden(x, y);
            _tracks[i] = new BranchGraphTrack { Kind = BranchGraphTrackKind.Static, From = pose, To = pose, Ring = double.NaN };
            _hash[i] = to.Hash[i];
            _hashNext[i] = null;
            _hashSwapAt[i] = double.NaN;
            _flashStart[i] = double.NaN;
            _pills[i] = to.Pills[i];
            _pillStart[i] = double.NegativeInfinity;
        }

        _edgeTracks.Clear();
        for (int i = 0; i < to.Edges.Length; i++)
        {
            _edgeTracks.Add(new BranchGraphEdgeTrack { Spec = to.Edges[i], From = 1.0, Show = true });
        }
        _edgeProgress = new double[_edgeTracks.Count];
        _rows = _heightFrom = _heightTo = to.RowCount;
        _sweeping = false;
        _transitionStart = _transitionEnd = _t;
        ReportAll(_model);
        Evaluate(animates: false);
        UpdateInspection(animate: false);
    }

    private void ReportAll(BranchGraphModel model)
    {
        if (_layout is null) return;
        var items = new List<BranchGraphItem>();
        for (int i = 0; i < model.Items.Length; i++)
        {
            var item = model.Items[i];
            if (item.Commit is not null && !_reported[item.Index] && _layout.Shows(item.Index))
            {
                items.Add(item);
            }
        }
        items.Sort(static (a, b) => a.CommitIndex.CompareTo(b.CommitIndex));
        for (int i = 0; i < items.Count; i++)
        {
            _reported[items[i].Index] = true;
            _onCommitDrawn?.Invoke(items[i]);
        }
    }

    private void Plan(BranchGraphLayout to)
    {
        var model = _model!;
        if (_sweeping)
        {
            ReportAll(model);
            _sweeping = false;
        }
        double now = _t;
        var from = (BranchGraphPose[])_poses.Clone();
        var fromEdges = new Dictionary<long, (double Progress, BranchGraphEdgeSpec Spec)>();
        for (int i = 0; i < _edgeTracks.Count; i++)
        {
            double progress = i < _edgeProgress.Length ? _edgeProgress[i] : 0.0;
            if (progress > 0.0001)
            {
                fromEdges[EdgeKey(_edgeTracks[i].Spec)] = (progress, _edgeTracks[i].Spec);
            }
        }

        int n = from.Length;
        int squash = model.SquashItem;
        Point? squashPoint = squash >= 0 && to.Shows(squash) ? new Point((float)LaneX(to.Lane[squash]), (float)(to.Row[squash] * RowHeight)) : null;
        Point? squashNow = squash >= 0 && from[squash].IsShown ? new Point((float)from[squash].X, (float)from[squash].RowY) : null;

        var flyers = new List<int>(model.PullRequest.Length);
        for (int k = 0; k < model.PullRequest.Length; k++)
        {
            int i = model.PullRequest[k];
            bool shownNow = from[i].Opacity > 0.01;
            bool shownThen = to.Shows(i);
            bool laneChange = Math.Abs(from[i].X - LaneX(to.Lane[i])) > 0.5;
            if ((shownNow && shownThen && laneChange)
                || (shownNow && !shownThen && squashPoint is not null)
                || (!shownNow && shownThen && squashNow is not null))
            {
                flyers.Add(i);
            }
        }

        double lastLand = 0.0;
        for (int k = 0; k < flyers.Count; k++)
        {
            int i = flyers[k];
            var target = BranchGraphPose.Shown(LaneX(to.Lane[i]), Math.Max(0, to.Row[i]) * RowHeight);
            var track = new BranchGraphTrack { From = from[i], To = target, Ring = double.NaN };
            if (from[i].Opacity > 0.01 && !to.Shows(i))
            {
                track.Kind = BranchGraphTrackKind.SquashIn;
                track.Start = BranchGraphMotion.FirstLift + BranchGraphMotion.Stagger * k;
                track.Land = track.Start + BranchGraphMotion.FlightDelay + BranchGraphMotion.FlightSeconds;
                track.PointX = squashPoint!.Value.X;
                track.PointRowY = squashPoint.Value.Y;
                track.To = BranchGraphPose.Hidden(track.PointX, track.PointRowY);
            }
            else if (from[i].Opacity <= 0.01)
            {
                track.Kind = BranchGraphTrackKind.SquashOut;
                track.Start = BranchGraphMotion.DisappearSeconds + BranchGraphMotion.Stagger * k;
                track.Land = track.Start + BranchGraphMotion.SquashAppear + BranchGraphMotion.FlightSeconds;
                track.PointX = squashNow!.Value.X;
                track.PointRowY = squashNow.Value.Y;
                track.Ring = track.Land;
            }
            else
            {
                track.Kind = BranchGraphTrackKind.Fly;
                track.Start = BranchGraphMotion.FirstLift + BranchGraphMotion.Stagger * k;
                track.Land = track.Start + BranchGraphMotion.FlightDelay + BranchGraphMotion.FlightSeconds;
                track.Ring = track.Land;
            }
            _tracks[i] = track;
            lastLand = Math.Max(lastLand, track.Land);
        }

        bool hasFlyers = flyers.Count > 0;
        double appearAt = hasFlyers ? lastLand + BranchGraphMotion.AfterLand : BranchGraphMotion.MergeAppear;
        double reflowStart = hasFlyers ? BranchGraphMotion.ReflowStartWithFlights : BranchGraphMotion.ReflowStart;
        double end = 0.0;

        for (int i = 0; i < n; i++)
        {
            var target = BranchGraphPose.Shown(LaneX(to.Lane[i]), Math.Max(0, to.Row[i]) * RowHeight);
            if (flyers.Contains(i))
            {
                end = Math.Max(end, BranchGraphMotion.EndOf(_tracks[i]));
                continue;
            }
            bool shownNow = from[i].IsShown;
            bool shownThen = to.Shows(i);
            BranchGraphTrack track;
            if (shownNow && shownThen)
            {
                double distance = Math.Abs(target.RowY - from[i].RowY);
                track = new BranchGraphTrack
                {
                    Kind = BranchGraphTrackKind.Reflow,
                    From = from[i],
                    To = target,
                    Start = reflowStart,
                    Duration = Math.Clamp(0.56 + 0.002 * distance, 0.4, 0.9),
                    Ring = double.NaN,
                };
                if (from[i].Opacity < 0.99)
                {
                    track.Kind = BranchGraphTrackKind.Appear;
                    track.Start = 0.0;
                }
            }
            else if (shownThen)
            {
                bool virtualItem = model.Items[i].Commit is null;
                track = new BranchGraphTrack
                {
                    Kind = BranchGraphTrackKind.Appear,
                    From = BranchGraphPose.Hidden(target.X, target.RowY),
                    To = target,
                    Start = virtualItem ? appearAt : Math.Min(appearAt, BranchGraphMotion.MergeAppear),
                    Ring = double.NaN,
                };
                track.Land = track.Start;
                if (virtualItem)
                {
                    track.Ring = track.Start + BranchGraphMotion.AppearRingDelay;
                }
            }
            else if (shownNow)
            {
                track = new BranchGraphTrack
                {
                    Kind = BranchGraphTrackKind.Disappear,
                    From = from[i],
                    To = BranchGraphPose.Hidden(from[i].X, from[i].RowY),
                    Start = 0.0,
                    Ring = double.NaN,
                };
            }
            else
            {
                var hidden = BranchGraphPose.Hidden(target.X, target.RowY);
                track = new BranchGraphTrack { Kind = BranchGraphTrackKind.Static, From = hidden, To = hidden, Ring = double.NaN };
            }
            _tracks[i] = track;
            end = Math.Max(end, BranchGraphMotion.EndOf(track));
            if (!double.IsNaN(track.Ring))
            {
                end = Math.Max(end, track.Ring + BranchGraphMotion.RingSeconds);
            }
        }

        for (int k = 0; k < flyers.Count; k++)
        {
            double ring = _tracks[flyers[k]].Ring;
            if (!double.IsNaN(ring))
            {
                end = Math.Max(end, ring + BranchGraphMotion.RingSeconds);
            }
        }

        _edgeTracks.Clear();
        var seen = new HashSet<long>();
        for (int i = 0; i < to.Edges.Length; i++)
        {
            var edge = to.Edges[i];
            long key = EdgeKey(edge);
            seen.Add(key);
            double p0 = fromEdges.TryGetValue(key, out var was) ? was.Progress : 0.0;
            double start = Math.Max(EdgeReady(edge.Child), EdgeReady(edge.Parent));
            if (start <= 0.0)
            {
                start = p0 > 0.0 ? 0.0 : BranchGraphMotion.RetractDelay;
            }
            var track = new BranchGraphEdgeTrack { Spec = edge, From = p0 >= 0.999 ? 1.0 : p0, Show = true, Start = start };
            _edgeTracks.Add(track);
            end = Math.Max(end, BranchGraphMotion.EdgeEnd(track));
        }

        foreach (var kv in fromEdges)
        {
            if (seen.Contains(kv.Key)) continue;
            var track = new BranchGraphEdgeTrack { Spec = kv.Value.Spec, From = kv.Value.Progress, Show = false, Start = BranchGraphMotion.RetractDelay };
            _edgeTracks.Add(track);
            end = Math.Max(end, BranchGraphMotion.EdgeEnd(track));
        }
        _edgeProgress = new double[_edgeTracks.Count];

        _heightFrom = _rows;
        _heightTo = to.RowCount;
        _heightStart = _heightTo >= _heightFrom ? 0.0 : (hasFlyers ? Math.Max(0.1, lastLand - 0.1) : 0.1);
        end = Math.Max(end, _heightStart + BranchGraphMotion.StageSeconds);

        for (int i = 0; i < n; i++)
        {
            if (!string.Equals(_hash[i], to.Hash[i], StringComparison.Ordinal)
                || (_hashNext[i] is { } next && !string.Equals(next, to.Hash[i], StringComparison.Ordinal)))
            {
                double at = _tracks[i].Kind switch
                {
                    BranchGraphTrackKind.Fly or BranchGraphTrackKind.SquashOut => _tracks[i].Land - BranchGraphMotion.FlightSeconds * (1.0 - BranchGraphMotion.HashAt),
                    _ => 0.0,
                };
                _hashNext[i] = to.Hash[i];
                _hashSwapAt[i] = now + at;
                end = Math.Max(end, at + BranchGraphMotion.HashFlashSeconds);
            }
            if (!SamePills(_pills[i], to.Pills[i]))
            {
                _pills[i] = to.Pills[i];
                _pillStart[i] = now + BranchGraphMotion.TagDelay;
                end = Math.Max(end, BranchGraphMotion.TagDelay + BranchGraphMotion.TagSeconds);
            }
        }

        _layout = to;
        _transitionStart = now;
        _transitionEnd = now + end;
        Evaluate(animates: true);
        UpdateInspection(animate: true);
    }

    private double EdgeReady(int item)
    {
        var track = _tracks[item];
        return track.Kind switch
        {
            BranchGraphTrackKind.Fly or BranchGraphTrackKind.SquashOut => track.Land + BranchGraphMotion.AfterLand,
            BranchGraphTrackKind.Appear => track.Start + BranchGraphMotion.AppearEdgeDelay,
            _ => 0.0,
        };
    }

    private static long EdgeKey(in BranchGraphEdgeSpec edge) => ((long)edge.Parent << 32) | (uint)edge.Child;

    private static bool SamePills(BranchGraphPill[] a, BranchGraphPill[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    public static double DurationOf(BranchGraphModel model, BranchGraphStrategy from, BranchGraphStrategy to)
    {
        if (from == to) return 0.0;
        var a = model[from];
        var b = model[to];
        int flyers = 0;
        for (int k = 0; k < model.PullRequest.Length; k++)
        {
            int i = model.PullRequest[k];
            if (a.Shows(i) != b.Shows(i) || (a.Shows(i) && b.Shows(i) && a.Lane[i] != b.Lane[i]))
            {
                flyers++;
            }
        }
        bool appears = false;
        for (int i = 0; i < model.Items.Length; i++)
        {
            if (model.Items[i].Commit is null && b.Shows(i) && !a.Shows(i))
            {
                appears = true;
                break;
            }
        }
        if (flyers == 0)
        {
            return appears ? BranchGraphMotion.MergeAppear + BranchGraphMotion.AppearRingDelay + BranchGraphMotion.RingSeconds : 0.9;
        }
        double lastLand = BranchGraphMotion.FirstLift + BranchGraphMotion.Stagger * (flyers - 1) + BranchGraphMotion.FlightDelay + BranchGraphMotion.FlightSeconds;
        return appears
            ? lastLand + BranchGraphMotion.AfterLand + BranchGraphMotion.AppearRingDelay + BranchGraphMotion.RingSeconds
            : lastLand + BranchGraphMotion.RingSeconds;
    }

    public static double SweepSeconds(BranchGraphModel model)
    {
        int rows = model[BranchGraphStrategy.Before].RowCount;
        return BranchGraphMotion.SweepStart + Math.Max(0, rows - 1) * RowHeight / BranchGraphMotion.SweepSpeed + BranchGraphMotion.LandSettle;
    }

    public bool NeedsFrames()
    {
        if (_t < _transitionEnd) return true;
        if (_wall < _dimStart + DimSeconds || _wall < _fillStart + FillSeconds) return true;
        if (_cardItem >= 0
            && (_wall < _cardShownAt + CardInSeconds
                || (!double.IsInfinity(_cardHideAt) && _wall < _cardHideAt + CardOutSeconds)
                || Math.Abs(_cardY - CardTargetY()) > 0.2))
        {
            return true;
        }
        for (int i = 0; i < _hoverScale.Length; i++)
        {
            if (Math.Abs(_hoverScale[i] - (i == _inspected ? InspectScale : 1.0)) > 0.002)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Advances the animation engine by <paramref name="dt"/> seconds. Returns whether layout height changed and whether more frames are needed.</summary>
    public (bool LayoutChanged, bool StillNeedsFrames) Tick(double dt, double speed, bool animates)
    {
        double clampedDt = Math.Clamp(dt, 0.0, 0.1);
        double safeSpeed = Math.Max(0.0, speed);
        _wall += clampedDt;
        _t += clampedDt * safeSpeed;
        StepInspection(clampedDt);
        bool layoutChanged = Evaluate(animates);
        bool needsMore = NeedsFrames();
        if (!needsMore)
        {
            layoutChanged |= Settle(animates);
        }
        return (layoutChanged, needsMore);
    }

    public bool Settle(bool animates = false)
    {
        _t = Math.Max(_t, _transitionEnd);
        _wall = Math.Max(_wall, Math.Max(_dimStart + DimSeconds, _fillStart + FillSeconds));
        for (int i = 0; i < _hoverScale.Length; i++)
        {
            _hoverScale[i] = i == _inspected ? InspectScale : 1.0;
        }
        _cardY = CardTargetY();
        StepCard();
        return Evaluate(animates);
    }

    private bool Evaluate(bool animates)
    {
        if (_model is null) return false;
        double local = _t - _transitionStart;
        for (int i = 0; i < _poses.Length; i++)
        {
            _poses[i] = BranchGraphMotion.Evaluate(_tracks[i], local);
            if (_hashNext[i] is { } next && _t >= _hashSwapAt[i])
            {
                _hash[i] = next;
                _hashNext[i] = null;
                _flashStart[i] = animates ? _hashSwapAt[i] : double.NaN;
            }
        }

        if (_sweeping && _layout is not null)
        {
            double bottom = 0.0;
            for (int i = 0; i < _poses.Length; i++)
            {
                if (_layout.Row[i] >= 0)
                {
                    bottom = Math.Max(bottom, _layout.Row[i] * RowHeight);
                }
            }
            double front = bottom - BranchGraphMotion.SweepSpeed * (local - BranchGraphMotion.SweepStart);
            for (int i = 0; i < _edgeTracks.Count; i++)
            {
                var spec = _edgeTracks[i].Spec;
                double yp = _tracks[spec.Parent].To.RowY;
                double yc = _tracks[spec.Child].To.RowY;
                _edgeProgress[i] = Math.Abs(yp - yc) < 0.5
                    ? (front <= yp ? 1.0 : 0.0)
                    : BranchGraphMotion.Clamp01((yp - front) / (yp - yc));
            }
            for (int i = 0; i < _poses.Length; i++)
            {
                if (!_reported[i] && _model.Items[i].Commit is not null && _layout.Row[i] >= 0 && local >= _tracks[i].Start)
                {
                    _reported[i] = true;
                    _onCommitDrawn?.Invoke(_model.Items[i]);
                }
            }
            if (_t >= _transitionEnd)
            {
                _sweeping = false;
            }
        }
        else
        {
            for (int i = 0; i < _edgeTracks.Count; i++)
            {
                _edgeProgress[i] = BranchGraphMotion.EvaluateEdge(_edgeTracks[i], local);
            }
        }

        double h = _heightTo;
        if (Math.Abs(_heightTo - _heightFrom) > 0.001)
        {
            double p = BranchGraphMotion.StageHeight.Ease(BranchGraphMotion.Clamp01((local - _heightStart) / BranchGraphMotion.StageSeconds));
            h = BranchGraphMotion.Lerp(_heightFrom, _heightTo, p);
        }
        if (Math.Abs(h - _rows) > 0.0001)
        {
            _rows = h;
            return true;
        }
        return false;
    }

    // ---- Inspection: hover, click, keyboard ----

    public bool SetHover(int item, bool animates)
    {
        if (item == _hover) return false;
        _hover = item;
        UpdateInspection(animates);
        return true;
    }

    public bool SetActive(int item, bool animates, bool fromOwner = false)
    {
        if (item == _active) return false;
        _active = item;
        if (!fromOwner)
        {
            _onActiveChanged?.Invoke(item >= 0 && _model is not null ? _model.Items[item].Commit : null);
        }
        UpdateInspection(animates);
        return true;
    }

    public bool SetActiveCommit(BranchGraphCommit? commit, bool animates)
    {
        int index = -1;
        if (commit is not null && _model is not null)
        {
            for (int i = 0; i < _model.Items.Length; i++)
            {
                if (ReferenceEquals(_model.Items[i].Commit, commit)
                    || (_model.Items[i].Commit is { } c && string.Equals(c.Id, commit.Id, StringComparison.Ordinal)))
                {
                    index = i;
                    break;
                }
            }
        }
        if (index < 0 && _active >= 0 && _model?.Items[_active].Commit is null && commit is null)
        {
            return false;
        }
        return SetActive(index, animates, fromOwner: true);
    }

    private void UpdateInspection(bool animate)
    {
        int inspected = _hover >= 0 ? _hover : _active;
        if (inspected >= 0 && _layout is not null && !_layout.Shows(inspected))
        {
            inspected = -1;
        }
        bool changed = inspected != _inspected;
        _inspected = inspected;
        string? group = inspected >= 0 && _layout is not null ? _layout.Group[inspected] : null;
        bool dimsChanged = false;
        for (int i = 0; i < _dim.Length; i++)
        {
            double dim = group is not null && !string.Equals(_layout!.Group[i], group, StringComparison.Ordinal) ? 1.0 : 0.0;
            if (Math.Abs(dim - _dimTo[i]) > 0.001)
            {
                dimsChanged = true;
            }
        }
        if (dimsChanged || changed)
        {
            for (int i = 0; i < _dim.Length; i++)
            {
                _dimFrom[i] = _dim[i];
                _dimTo[i] = group is not null && !string.Equals(_layout!.Group[i], group, StringComparison.Ordinal) ? 1.0 : 0.0;
                _fillFrom[i] = _fill[i];
                _fillTo[i] = i == inspected ? 1.0 : 0.0;
            }
            _dimStart = _fillStart = animate ? _wall : double.NegativeInfinity;
            if (!animate)
            {
                for (int i = 0; i < _dim.Length; i++)
                {
                    _dim[i] = _dimTo[i];
                    _fill[i] = _fillTo[i];
                    _hoverScale[i] = i == inspected ? InspectScale : 1.0;
                }
            }
        }
        UpdateCard(animate);
    }

    private void StepInspection(double dt)
    {
        double dimP = BranchGraphMotion.Clamp01((_wall - _dimStart) / DimSeconds);
        double fillP = BranchGraphMotion.Clamp01((_wall - _fillStart) / FillSeconds);
        double dimE = BranchGraphMotion.Standard.Ease(dimP);
        double fillE = BranchGraphMotion.Standard.Ease(fillP);
        double k = 1.0 - Math.Exp(-dt / ScaleTau);
        for (int i = 0; i < _dim.Length; i++)
        {
            _dim[i] = BranchGraphMotion.Lerp(_dimFrom[i], _dimTo[i], dimE);
            _fill[i] = BranchGraphMotion.Lerp(_fillFrom[i], _fillTo[i], fillE);
            double target = i == _inspected ? InspectScale : 1.0;
            _hoverScale[i] += (target - _hoverScale[i]) * k;
        }
        if (_cardItem >= 0)
        {
            double target = CardTargetY();
            _cardY += (target - _cardY) * (1.0 - Math.Exp(-dt / CardFollowTau));
        }
        StepCard();
    }

    private void UpdateCard(bool animate)
    {
        int item = _inspected;
        if (item >= 0)
        {
            bool wasHidden = _cardItem < 0 || _cardOpacity <= 0.001 || _wall >= _cardHideAt + CardOutSeconds;
            _cardItem = item;
            _cardHideAt = double.PositiveInfinity;
            if (wasHidden)
            {
                _cardY = CardTargetY();
                _cardAbove = CardPlacedAbove(item);
                _cardShownAt = animate ? _wall : double.NegativeInfinity;
            }
            if (!animate)
            {
                _cardY = CardTargetY();
            }
        }
        else if (_cardItem >= 0 && double.IsPositiveInfinity(_cardHideAt))
        {
            _cardHideAt = animate ? _wall + CardOutDelay : double.NegativeInfinity;
        }
        StepCard();
    }

    private void StepCard()
    {
        if (_cardItem < 0)
        {
            _cardOpacity = 0.0;
            return;
        }
        double inP = BranchGraphMotion.Clamp01((_wall - _cardShownAt) / CardInSeconds);
        double inE = BranchGraphMotion.Standard.Ease(inP);
        double outP = BranchGraphMotion.Clamp01((_wall - _cardHideAt) / CardOutSeconds);
        double outE = BranchGraphMotion.Exit.Ease(outP);
        _cardOpacity = inE * (1.0 - outE);
        _cardScale = 0.97 + 0.03 * inE;
        _cardRise = (1.0 - inE) * 4.0 * (_cardAbove ? 1.0 : -1.0);
        if (outP >= 1.0)
        {
            _cardItem = -1;
            _cardOpacity = 0.0;
        }
    }

    public int ItemAt(Point point, double width)
    {
        if (_model is null) return -1;
        int best = -1;
        double bestLift = -1.0;
        for (int i = 0; i < _poses.Length; i++)
        {
            var pose = _poses[i];
            if (pose.RowOpacity < 0.5) continue;
            double top = RowTop(pose.RowY);
            if (point.Y >= top && point.Y < top + RowHeight && point.X >= 1.0 && point.X <= width - 1.0 && pose.Lift > bestLift)
            {
                best = i;
                bestLift = pose.Lift;
            }
        }
        return best;
    }

    public bool HandleKeyDown(string key, bool animates)
    {
        if (_layout is null || _layout.RowItems.Length == 0) return false;
        int[] rows = _layout.RowItems;
        int position = Array.IndexOf(rows, _active);
        int? next = key switch
        {
            "ArrowDown" => position < 0 ? 0 : Math.Min(rows.Length - 1, position + 1),
            "ArrowUp" => position < 0 ? 0 : Math.Max(0, position - 1),
            "Home" => 0,
            "End" => rows.Length - 1,
            _ => null,
        };
        if (next is { } p)
        {
            SetActive(rows[p], animates);
            return true;
        }
        if (string.Equals(key, "Escape", StringComparison.Ordinal) && _active >= 0)
        {
            SetActive(-1, animates);
            return true;
        }
        return false;
    }

    public void OnGotKeyboardFocus(bool animates)
    {
        if (_active < 0 && _layout is { RowItems.Length: > 0 })
        {
            SetActive(_layout.RowItems[0], animates);
        }
    }

    // ---- Rendering ----

    private bool ShowsDate(double width) => width + 18.0 >= DateFrom;
    private bool ShowsAuthor(double width) => width + 18.0 >= AuthorFrom;
    private bool ShowsHash(double width) => width + 18.0 >= HashFrom;
    private bool IsNarrow(double width) => width + 18.0 < AuthorFrom;

    private static Color BranchColor(ArcDesignTokens tokens, int index) => (((index % 4) + 4) % 4) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series4,
        _ => tokens.Series3,
    };

    private double RowTextOpacity(int i) => 1.0 - (1.0 - DimText) * _dim[i];
    private double NodeOpacity(int i) => 1.0 - (1.0 - DimNode) * _dim[i];

    public void Render(DrawingContext dc, Rect bounds, TextEngine textEngine, ArcDesignTokens tokens, bool isFocusVisible)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;
        _lastWidth = bounds.Width;
        EnsureTextEngine(textEngine);

        // Translate to content box origin so all coordinates match local stage space (0,0)..(width,height)
        dc.Save();
        dc.Translate(bounds.X, bounds.Y);

        double width = bounds.Width;
        double height = bounds.Height;
        var stageRect = new Rect(0.5f, 0.5f, MathF.Max(0f, (float)width - 1f), MathF.Max(0f, (float)height - 1f));
        var stageRr = new RoundRect(stageRect, (float)StageRadius);
        dc.FillRoundRect(stageRr, tokens.Background);
        dc.StrokeRoundRect(stageRr, tokens.BorderSubtle, s_hairlineStroke);

        if (_model is not null && _layout is not null)
        {
            int orderCount = FillDrawOrder();
            for (int k = 0; k < orderCount; k++)
            {
                int i = _drawOrder[k];
                if (_poses[i].Lift <= 0.001)
                {
                    DrawRow(dc, textEngine, tokens, i, width, lifted: false);
                }
            }
            for (int k = 0; k < orderCount; k++)
            {
                int i = _drawOrder[k];
                if (_poses[i].Lift > 0.001)
                {
                    DrawRow(dc, textEngine, tokens, i, width, lifted: true);
                }
            }

            DrawGraph(dc, tokens);
            DrawCard(dc, textEngine, tokens, width);
        }

        if (isFocusVisible)
        {
            var ringRect = new Rect(-3f, -3f, (float)width + 6f, (float)height + 6f);
            dc.StrokeRoundRect(new RoundRect(ringRect, (float)(StageRadius + 3.0)), tokens.FocusRing, s_focusStroke);
        }

        dc.Restore();
    }

    private int FillDrawOrder()
    {
        if (_drawOrder.Length < _poses.Length)
        {
            _drawOrder = new int[_poses.Length];
        }
        int count = 0;
        for (int i = 0; i < _poses.Length; i++)
        {
            if (_poses[i].IsShown) _drawOrder[count++] = i;
        }
        // Zero-allocation insertion sort (typically <= 16 rows)
        for (int k = 1; k < count; k++)
        {
            int item = _drawOrder[k];
            double lift = _poses[item].Lift;
            int j = k - 1;
            while (j >= 0 && _poses[_drawOrder[j]].Lift > lift)
            {
                _drawOrder[j + 1] = _drawOrder[j];
                j--;
            }
            _drawOrder[j + 1] = item;
        }
        return count;
    }

    private void DrawRow(DrawingContext dc, TextEngine te, ArcDesignTokens tokens, int i, double width, bool lifted)
    {
        var pose = _poses[i];
        var item = _model!.Items[i];
        double top = RowTop(pose.RowY);
        var rect = new Rect((float)(1.0 + SideInset), (float)top, MathF.Max(0f, (float)(width - 2.0 - SideInset * 2.0)), (float)RowHeight);
        float radius = (float)Math.Min(RowRadius, RowHeight * 0.5);
        float scale = (float)(1.0 + BranchGraphMotion.LiftRowScale * pose.Lift);

        bool scaled = MathF.Abs(scale - 1f) > 0.0001f;
        if (scaled)
        {
            dc.Save();
            var center = rect.Center;
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(center.X, center.Y)));
        }

        if (lifted)
        {
            float liftAlpha = (float)Math.Clamp(pose.Lift * pose.RowOpacity, 0.0, 1.0);
            if (liftAlpha > 0.001f)
            {
                bool useLayer = liftAlpha < 0.999f;
                if (useLayer)
                {
                    dc.PushLayer(new LayerOptions(liftAlpha, BlendMode.SrcOver, rect.Inflate(72f)));
                }
                var rr = new RoundRect(rect, radius);
                DrawFloatingShadow(dc, rr, tokens.IsDark);
                dc.FillRoundRect(rr, tokens.SurfaceRaised);
                var borderRect = rect.Inflate(-0.5f);
                dc.StrokeRoundRect(new RoundRect(borderRect, MathF.Max(0f, radius - 0.5f)), tokens.BorderSubtle, s_hairlineStroke);
                if (useLayer)
                {
                    dc.PopLayer();
                }
            }
        }

        if (_fill[i] > 0.001)
        {
            float hoverAlpha = (float)Math.Clamp(_fill[i] * pose.RowOpacity, 0.0, 1.0);
            if (hoverAlpha > 0.001f)
            {
                dc.FillRoundRect(new RoundRect(rect, radius), ArcSpecialParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * hoverAlpha));
            }
        }

        float contentAlpha = (float)Math.Clamp(pose.RowOpacity * RowTextOpacity(i), 0.0, 1.0);
        if (contentAlpha > 0.001f)
        {
            bool useLayer = contentAlpha < 0.999f;
            if (useLayer)
            {
                dc.PushLayer(new LayerOptions(contentAlpha, BlendMode.SrcOver, rect.Inflate(4f)));
            }
            DrawRowContent(dc, te, tokens, i, item, rect, width);
            if (useLayer)
            {
                dc.PopLayer();
            }
        }

        if (scaled)
        {
            dc.Restore();
        }
    }

    private void DrawRowContent(DrawingContext dc, TextEngine te, ArcDesignTokens tokens, int i, BranchGraphItem item, Rect rect, double width)
    {
        double cy = rect.Center.Y;
        bool narrow = IsNarrow(width);
        double gap = narrow ? 8.0 : 12.0;
        double right = rect.Right - (narrow ? 8.0 : 12.0);

        if (ShowsDate(width))
        {
            if (item.Date.Length > 0)
            {
                var dateLayout = GetTextTrimmed(te, item.Date, FontKind.Body, SmallSize, DateWidth);
                dateLayout.Paint(dc, new Point((float)(right - dateLayout.Width), (float)(cy - dateLayout.Height * 0.5)), new Paint(tokens.TextMuted));
            }
            right -= DateWidth + gap;
        }

        if (ShowsHash(width))
        {
            DrawHash(dc, te, tokens, i, right - HashWidth, cy);
            right -= HashWidth + gap;
        }

        if (ShowsAuthor(width))
        {
            DrawAvatar(dc, tokens, item, new Point((float)(right - AvatarSize * 0.5), (float)cy), (float)(AvatarSize * 0.5));
            right -= AvatarSize + gap;
        }

        double x = 1.0 + GutterOf(_model!.LaneCount);
        if (item.IsMerge)
        {
            DrawIcon(dc, s_mergeIconPath, new Point((float)x, (float)(cy - MergeIconSize * 0.5)), (float)MergeIconSize, tokens.TextMuted);
            x += MergeIconSize + MergeIconGap;
        }

        var pills = _pills[i];
        double pillsWidth = 0.0;
        for (int p = 0; p < pills.Length; p++)
        {
            pillsWidth += PillWidth(te, pills[p]) + PillGap;
        }
        if (pills.Length > 0)
        {
            pillsWidth += PillLead - PillGap;
        }

        double messageWidth = Math.Max(24.0, right - x - pillsWidth);
        var messageLayout = GetTextTrimmed(te, item.Message, FontKind.Body, TextSize, messageWidth);
        messageLayout.Paint(dc, new Point((float)x, (float)(cy - messageLayout.Height * 0.5)), new Paint(tokens.Foreground));

        if (pills.Length > 0)
        {
            double q = _pillStart[i] > _t
                ? 0.0
                : BranchGraphMotion.Standard.Ease(BranchGraphMotion.Clamp01((_t - _pillStart[i]) / BranchGraphMotion.TagSeconds));
            if (double.IsNegativeInfinity(_pillStart[i]))
            {
                q = 1.0;
            }
            if (q > 0.001)
            {
                double px = Math.Max(x + messageLayout.Width + PillLead, right - pillsWidth + PillLead) - 4.0 * (1.0 - q);
                bool useLayer = q < 0.999;
                if (useLayer)
                {
                    dc.PushLayer(new LayerOptions((float)q, BlendMode.SrcOver, new Rect((float)(px - 4.0), (float)(cy - PillHeight), (float)(pillsWidth + 16.0), (float)(PillHeight * 2.0))));
                }
                for (int p = 0; p < pills.Length; p++)
                {
                    px = DrawPill(dc, te, tokens, pills[p], px, cy) + PillGap;
                }
                if (useLayer)
                {
                    dc.PopLayer();
                }
            }
        }
    }

    private double PillWidth(TextEngine te, in BranchGraphPill pill)
    {
        var text = GetTextUnconstrained(te, pill.Text, FontKind.Medium, SmallSize);
        return PillPadding * 2.0 + PillDot + 6.0 + text.Width;
    }

    private double DrawPill(DrawingContext dc, TextEngine te, ArcDesignTokens tokens, in BranchGraphPill pill, double x, double cy)
    {
        Color lane = BranchColor(tokens, pill.ColorIndex);
        Color ink = Oklch.MixOklab(lane, tokens.Foreground, 0.2);
        var text = GetTextUnconstrained(te, pill.Text, FontKind.Medium, SmallSize);
        double w = PillPadding * 2.0 + PillDot + 6.0 + text.Width;
        var rect = new Rect((float)x, (float)(cy - PillHeight * 0.5), (float)w, (float)PillHeight);
        dc.FillRoundRect(new RoundRect(rect, (float)(PillHeight * 0.5)), Oklch.WithAlpha(lane, 0.12));
        dc.FillCircle(new Point((float)(rect.X + PillPadding + PillDot * 0.5), (float)cy), (float)(PillDot * 0.5), lane);
        text.Paint(dc, new Point((float)(rect.X + PillPadding + PillDot + 6.0), (float)(cy - text.Height * 0.5)), new Paint(ink));
        return rect.Right;
    }

    private void DrawHash(DrawingContext dc, TextEngine te, ArcDesignTokens tokens, int i, double x, double cy)
    {
        Color muted = tokens.TextMuted;
        double s = _t - _flashStart[i];
        Color color = muted;
        double alpha = 1.0;
        double dy = 0.0;
        if (s >= 0.0 && s < BranchGraphMotion.HashFlashSeconds && _model is not null)
        {
            Color accent = BranchColor(tokens, TargetColor());
            double u = s / BranchGraphMotion.HashFlashSeconds;
            if (u < 0.3)
            {
                double k = BranchGraphMotion.Standard.Ease(u / 0.3);
                alpha = k;
                dy = 3.0 * (1.0 - k);
                color = accent;
            }
            else
            {
                double k = Math.Round(BranchGraphMotion.Standard.Ease((u - 0.3) / 0.7) * 12.0) / 12.0;
                color = Oklch.MixOklab(accent, muted, k);
            }
        }
        if (alpha <= 0.001) return;
        var hashLayout = GetTextTrimmed(te, _hash[i], FontKind.Mono, SmallSize, HashWidth);
        Color finalColor = alpha < 0.999 ? ArcSpecialParts.WithAlpha(color, color.A * (float)alpha) : color;
        hashLayout.Paint(dc, new Point((float)x, (float)(cy - hashLayout.Height * 0.5 + dy)), new Paint(finalColor));
    }

    private int TargetColor()
    {
        if (_model is null) return 0;
        for (int i = 0; i < _model.Items.Length; i++)
        {
            var item = _model.Items[i];
            if (item.Commit is not null && string.Equals(item.Branch, _model.Target, StringComparison.Ordinal))
            {
                return item.ColorIndex;
            }
        }
        return 0;
    }

    private void DrawAvatar(DrawingContext dc, ArcDesignTokens tokens, BranchGraphItem item, Point center, float radius)
    {
        var circle = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        if (item.Avatar is { } bmp)
        {
            dc.Save();
            dc.ClipRoundRect(new RoundRect(circle, radius));
            dc.DrawImage(bmp, circle);
            dc.Restore();
        }
        else
        {
            int idx = item.Index;
            LinearGradientBrush grad;
            if ((uint)idx < (uint)_itemAvatarBrushes.Length)
            {
                ref var slot = ref _itemAvatarBrushes[idx];
                if (slot.Brush is not null
                    && slot.Center.X == center.X
                    && slot.Center.Y == center.Y
                    && slot.Radius == radius)
                {
                    grad = slot.Brush;
                }
                else
                {
                    var (colA, colB) = _itemAvatarColors[idx];
                    grad = new LinearGradientBrush(
                        new Point(circle.Left, circle.Top),
                        new Point(circle.Right, circle.Bottom),
                        [new GradientStop(0f, colA), new GradientStop(1f, colB)]);
                    slot = (center, radius, grad);
                }
            }
            else
            {
                var (colA, colB) = ComputeAvatarColors(item);
                grad = new LinearGradientBrush(
                    new Point(circle.Left, circle.Top),
                    new Point(circle.Right, circle.Bottom),
                    [new GradientStop(0f, colA), new GradientStop(1f, colB)]);
            }
            dc.FillCircle(center, radius, new Paint(grad));
        }
        ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, radius + 0.5f, tokens.BorderSubtle, s_hairlineStroke);
    }

    private (Color A, Color B) ComputeAvatarColors(BranchGraphItem item)
    {
        string key = item.Author + "|" + (item.AuthorColor.HasValue ? item.AuthorColor.Value.ToString() : "");
        if (_avatarColors.TryGetValue(key, out var cached))
        {
            return cached;
        }
        double hue;
        if (item.AuthorColor is { } color)
        {
            hue = RgbToHue(color);
        }
        else
        {
            uint hash = 2166136261u;
            for (int i = 0; i < item.Author.Length; i++)
            {
                hash = (hash ^ item.Author[i]) * 16777619u;
            }
            hue = hash % 360u;
        }
        var pair = (HsvToRgb(hue, 0.6, 0.9), HsvToRgb((hue + 70.0) % 360.0, 0.55, 0.8));
        _avatarColors[key] = pair;
        return pair;
    }

    private static double RgbToHue(Color c)
    {
        double r = c.R;
        double g = c.G;
        double b = c.B;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;
        if (delta < 1e-6) return 0.0;
        double h;
        if (max == r) h = ((g - b) / delta) % 6.0;
        else if (max == g) h = (b - r) / delta + 2.0;
        else h = (r - g) / delta + 4.0;
        h *= 60.0;
        if (h < 0.0) h += 360.0;
        return h;
    }

    private static Color HsvToRgb(double hue, double s, double v)
    {
        double h = ((hue % 360.0) + 360.0) % 360.0;
        double c = v * s;
        double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
        double m = v - c;
        double r, g, b;
        if (h < 60.0) { r = c; g = x; b = 0; }
        else if (h < 120.0) { r = x; g = c; b = 0; }
        else if (h < 180.0) { r = 0; g = c; b = x; }
        else if (h < 240.0) { r = 0; g = x; b = c; }
        else if (h < 300.0) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return new Color((float)(r + m), (float)(g + m), (float)(b + m), 1f);
    }

    private static void DrawIcon(DrawingContext dc, VectorPath icon24, Point topLeft, float size, Color color)
    {
        float scale = size / 24f;
        dc.Save();
        dc.Translate(topLeft.X, topLeft.Y);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        dc.StrokePath(icon24, color, s_iconStroke24);
        dc.Restore();
    }

    // ---- Graph (edges, rings, dots) ----

    private void DrawGraph(DrawingContext dc, ArcDesignTokens tokens)
    {
        // Edges
        for (int e = 0; e < _edgeTracks.Count; e++)
        {
            double progress = e < _edgeProgress.Length ? _edgeProgress[e] : 0.0;
            if (progress <= 0.001) continue;
            var spec = _edgeTracks[e].Spec;
            var parent = _poses[spec.Parent];
            var child = _poses[spec.Child];
            var path = PathOf(spec, DotOf(parent), DotOf(child));
            Color color = BranchColor(tokens, spec.ColorIndex);
            double dim = Math.Min(_dim[spec.Parent], _dim[spec.Child]);
            float edgeAlpha = (float)(1.0 - (1.0 - DimEdge) * dim);
            Color strokeColor = edgeAlpha < 0.999f ? ArcSpecialParts.WithAlpha(color, color.A * edgeAlpha) : color;

            if (progress >= 0.999)
            {
                dc.StrokePath(path.FullPath, strokeColor, s_solidLineStroke);
            }
            else if (path.SliceFromStart(path.Length * progress) is { } partial)
            {
                dc.StrokePath(partial, strokeColor, s_drawLineStroke);
            }
        }

        // Landing rings
        double local = _t - _transitionStart;
        for (int i = 0; i < _tracks.Length; i++)
        {
            double ring = _tracks[i].Ring;
            if (double.IsNaN(ring)) continue;
            var (radius, opacity) = BranchGraphMotion.RingAt(local - ring);
            if (opacity <= 0.001) continue;
            Color color = BranchColor(tokens, _model!.Items[i].ColorIndex);
            float alpha = (float)(opacity * NodeOpacity(i));
            var center = DotOf(_poses[i]);
            ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, (float)radius, ArcSpecialParts.WithAlpha(color, color.A * alpha), s_ringStroke);
        }

        // Dots: stage-colored halo cuts lines, then solid dot or hollow merge ring
        for (int i = 0; i < _poses.Length; i++)
        {
            var pose = _poses[i];
            if (pose.Opacity <= 0.001) continue;
            var item = _model!.Items[i];
            var center = DotOf(pose);
            float s = (float)(pose.Scale * (i < _hoverScale.Length ? _hoverScale[i] : 1.0));
            Color color = BranchColor(tokens, item.ColorIndex);
            float alpha = (float)Math.Clamp(pose.Opacity * NodeOpacity(i), 0.0, 1.0);
            if (alpha <= 0.001f) continue;

            // Halo uses stage background color at node's opacity to mask underlying edges
            dc.FillCircle(center, (float)(HaloRadius * s), ArcSpecialParts.WithAlpha(tokens.Background, tokens.Background.A * alpha));
            if (item.IsMerge)
            {
                float r = (float)(MergeRadius * s);
                dc.FillCircle(center, r, ArcSpecialParts.WithAlpha(tokens.Surface, tokens.Surface.A * alpha));
                ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, r, ArcSpecialParts.WithAlpha(color, color.A * alpha), s_solidLineStroke);
            }
            else
            {
                dc.FillCircle(center, (float)(DotRadius * s), ArcSpecialParts.WithAlpha(color, color.A * alpha));
            }
        }
    }

    private BranchGraphPath PathOf(in BranchGraphEdgeSpec spec, Point from, Point to)
    {
        long key = EdgeKey(spec);
        if (_paths.TryGetValue(key, out var path)
            && _pathKeys.TryGetValue(key, out var was)
            && MathF.Abs(was.From.X - from.X) < 0.01f
            && MathF.Abs(was.From.Y - from.Y) < 0.01f
            && MathF.Abs(was.To.X - to.X) < 0.01f
            && MathF.Abs(was.To.Y - to.Y) < 0.01f
            && was.MergeIn == spec.MergeIn)
        {
            return path;
        }
        path ??= new BranchGraphPath();
        _paths[key] = path;
        _pathKeys[key] = (from, to, spec.MergeIn);
        path.Clear().MoveTo(from);

        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        if (Math.Abs(dx) < 0.5 || Math.Abs(dy) < 0.5)
        {
            path.LineTo(to);
            return path;
        }

        double direction = Math.Sign(dy);
        double h = Math.Min(Math.Abs(dy), 6.0 * Math.Sqrt(Math.Abs(dx))) * direction;
        if (spec.MergeIn)
        {
            var start = new Point(from.X, (float)(to.Y - h));
            if (Math.Abs(start.Y - from.Y) > 0.5)
            {
                path.LineTo(start);
            }
            path.CubicTo(
                new Point(from.X, (float)(start.Y + h * 0.55)),
                new Point(to.X, (float)(start.Y + h * 0.45)),
                to,
                16);
        }
        else
        {
            var bend = new Point(to.X, (float)(from.Y + h));
            path.CubicTo(
                new Point(from.X, (float)(from.Y + h * 0.55)),
                new Point(to.X, (float)(from.Y + h * 0.45)),
                bend,
                16);
            if (Math.Abs(to.Y - bend.Y) > 0.5)
            {
                path.LineTo(to);
            }
        }
        return path;
    }

    // ---- Detail card ----

    private double CardWidthFor(double stageWidth) => Math.Max(200.0, Math.Min(DetailWidth, stageWidth - DetailLeft - DetailMargin));

    private double CardLeftFor(double stageWidth) => Math.Min(DetailLeft, Math.Max(DetailMargin, stageWidth - CardWidthFor(stageWidth) - DetailMargin));

    private double CardHeightOf(int item, TextEngine? te, double stageWidth)
    {
        if (_model is null || item < 0 || item >= _model.Items.Length) return 0.0;
        var data = _model.Items[item];
        double inner = CardWidthFor(stageWidth) - DetailPadX * 2.0 - 2.0;
        double height = DetailPadY * 2.0 + 2.0;
        if (te is not null)
        {
            height += GetTextTrimmed(te, data.Message, FontKind.Medium, TextSize, inner).Height;
            if (data.Body is { } body)
            {
                height += DetailGap + GetTextWrapped(te, body, FontKind.Body, TextSize, inner, maxLines: 2).Height;
            }
            height += DetailGap + AvatarSize;
            height += DetailGap + 1.0 + 8.0 + GetTextUnconstrained(te, "0", FontKind.Mono, SmallSize).Height;
        }
        else
        {
            // Conservative estimate before first Paint provides TextEngine
            height += 18.0;
            if (data.Body is not null)
            {
                height += DetailGap + 36.0;
            }
            height += DetailGap + AvatarSize;
            height += DetailGap + 1.0 + 8.0 + 16.0;
        }
        return height;
    }

    private bool CardPlacedAbove(int item)
    {
        if (item < 0 || item >= _poses.Length) return false;
        var pose = _poses[item];
        double below = RowTop(pose.RowY) + RowHeight + DetailOffset;
        double limit = 1.0 + TopInset + Math.Max(1.0, _rows) * RowHeight + BottomInset - DetailMargin;
        return below + CardHeightOf(item, _cachedTextEngine, _lastWidth) > limit;
    }

    private double CardTargetY()
    {
        if (_cardItem < 0 || _cardItem >= _poses.Length) return _cardY;
        var pose = _poses[_cardItem];
        bool above = CardPlacedAbove(_cardItem);
        _cardAbove = above;
        return above
            ? RowTop(pose.RowY) - DetailOffset - CardHeightOf(_cardItem, _cachedTextEngine, _lastWidth)
            : RowTop(pose.RowY) + RowHeight + DetailOffset;
    }

    private void DrawCard(DrawingContext dc, TextEngine te, ArcDesignTokens tokens, double width)
    {
        if (_cardItem < 0 || _cardOpacity <= 0.001 || _model is null) return;
        var item = _model.Items[_cardItem];
        double cardWidth = CardWidthFor(width);
        double height = CardHeightOf(_cardItem, te, width);
        var rect = new Rect((float)CardLeftFor(width), (float)(_cardY + _cardRise), (float)cardWidth, (float)height);
        float radius = (float)CardRadius;
        var origin = new Vector2(rect.X + 24f, _cardAbove ? rect.Bottom : rect.Y);

        bool useLayer = _cardOpacity < 0.999;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)Math.Clamp(_cardOpacity, 0.0, 1.0), BlendMode.SrcOver, rect.Inflate(80f)));
        }

        bool scaled = Math.Abs(_cardScale - 1.0) > 0.0005;
        if (scaled)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale((float)_cardScale, (float)_cardScale, origin));
        }

        var rr = new RoundRect(rect, radius);
        DrawFloatingShadow(dc, rr, tokens.IsDark);
        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        var borderRect = rect.Inflate(-0.5f);
        dc.StrokeRoundRect(new RoundRect(borderRect, MathF.Max(0f, radius - 0.5f)), tokens.Border, s_hairlineStroke);

        double x = rect.X + 1.0 + DetailPadX;
        double inner = cardWidth - DetailPadX * 2.0 - 2.0;
        double y = rect.Y + 1.0 + DetailPadY;

        var title = GetTextTrimmed(te, item.Message, FontKind.Medium, TextSize, inner);
        title.Paint(dc, new Point((float)x, (float)y), new Paint(tokens.Foreground));
        y += title.Height;

        if (item.Body is { } bodyText)
        {
            y += DetailGap;
            var body = GetTextWrapped(te, bodyText, FontKind.Body, TextSize, inner, maxLines: 2);
            body.Paint(dc, new Point((float)x, (float)y), new Paint(tokens.TextSecondary));
            y += body.Height;
        }

        y += DetailGap;
        DrawAvatar(dc, tokens, item, new Point((float)(x + AvatarSize * 0.5), (float)(y + AvatarSize * 0.5)), (float)(AvatarSize * 0.5));
        double mx = x + AvatarSize + 8.0;
        double my = y + AvatarSize * 0.5;
        if (item.Author.Length > 0)
        {
            var author = GetTextTrimmed(te, item.Author, FontKind.Body, SmallSize, Math.Max(24.0, inner - AvatarSize - 8.0 - 90.0));
            author.Paint(dc, new Point((float)mx, (float)(my - author.Height * 0.5)), new Paint(tokens.Foreground));
            mx += author.Width + 8.0;
        }
        if (item.Date.Length > 0)
        {
            string dateStr = item.Author.Length > 0 ? "·  " + item.Date : item.Date;
            var date = GetTextUnconstrained(te, dateStr, FontKind.Body, SmallSize);
            date.Paint(dc, new Point((float)mx, (float)(my - date.Height * 0.5)), new Paint(tokens.TextMuted));
        }
        y += AvatarSize + DetailGap;

        // Hairline divider
        dc.FillRect(new Rect((float)x, (float)y, (float)inner, 1f), tokens.BorderSubtle);
        y += 1.0 + 8.0;

        double footH = GetTextUnconstrained(te, "0", FontKind.Mono, SmallSize).Height;
        double fy = y + footH * 0.5;
        DrawIcon(dc, s_commitIconPath, new Point((float)x, (float)(fy - 7.0)), 14f, tokens.TextSecondary);
        double fx = x + 14.0 + 4.0;
        var hash = GetTextUnconstrained(te, _hash[_cardItem], FontKind.Mono, SmallSize);
        hash.Paint(dc, new Point((float)fx, (float)(fy - hash.Height * 0.5)), new Paint(tokens.TextSecondary));
        fx += hash.Width + 12.0;

        if (item.Additions is not null || item.Deletions is not null)
        {
            int added = item.Additions ?? 0;
            int removed = item.Deletions ?? 0;
            var plus = GetTextUnconstrained(te, "+" + added.ToString(CultureInfo.InvariantCulture), FontKind.Body, SmallSize);
            plus.Paint(dc, new Point((float)fx, (float)(fy - plus.Height * 0.5)), new Paint(tokens.Success));
            fx += plus.Width + 8.0;

            var minus = GetTextUnconstrained(te, "−" + removed.ToString(CultureInfo.InvariantCulture), FontKind.Body, SmallSize);
            minus.Paint(dc, new Point((float)fx, (float)(fy - minus.Height * 0.5)), new Paint(tokens.Danger));
            fx += minus.Width + 8.0;

            int green = added + removed == 0
                ? 0
                : (int)Math.Round(5.0 * added / (added + removed), MidpointRounding.AwayFromZero);
            for (int b = 0; b < 5; b++)
            {
                var block = new Rect((float)(fx + b * (DiffBlock + DiffBlockGap)), (float)(fy - DiffBlock * 0.5), (float)DiffBlock, (float)DiffBlock);
                dc.FillRoundRect(new RoundRect(block, (float)BlockRadius), b < green ? tokens.Success : tokens.Danger);
            }
        }

        if (item.Files is { } files)
        {
            var count = GetTextUnconstrained(te, _labels.Files(files), FontKind.Body, SmallSize);
            count.Paint(dc, new Point((float)(x + inner - count.Width), (float)(fy - count.Height * 0.5)), new Paint(tokens.TextMuted));
        }

        if (scaled)
        {
            dc.Restore();
        }
        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private static void DrawFloatingShadow(DrawingContext dc, in RoundRect rr, bool isDark)
    {
        if (isDark)
        {
            dc.DrawBoxShadow(rr, s_floatingShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_floatingShadowLight1);
            dc.DrawBoxShadow(rr, s_floatingShadowLight2);
        }
    }

    // ---- Text caching ----

    private void EnsureTextEngine(TextEngine te)
    {
        if (!ReferenceEquals(_cachedTextEngine, te))
        {
            _textCache.Clear();
            _cachedTextEngine = te;
        }
    }

    private TextLayout GetTextUnconstrained(TextEngine te, string text, FontKind font, double size)
        => GetTextCore(te, text, font, size, -1, 1, wrap: false);

    private TextLayout GetTextTrimmed(TextEngine te, string text, FontKind font, double size, double maxWidth)
        => GetTextCore(te, text, font, size, Math.Max(1, (int)Math.Floor(double.IsFinite(maxWidth) ? maxWidth : 100000.0)), 1, wrap: false);

    private TextLayout GetTextWrapped(TextEngine te, string text, FontKind font, double size, double maxWidth, int maxLines)
        => GetTextCore(te, text, font, size, Math.Max(1, (int)Math.Floor(double.IsFinite(maxWidth) ? maxWidth : 100000.0)), Math.Max(1, maxLines), wrap: true);

    private TextLayout GetTextCore(TextEngine te, string text, FontKind font, double size, int maxWidthPx, int maxLines, bool wrap)
    {
        int sizeHalfPx = Math.Max(1, (int)Math.Round(size * 2.0, MidpointRounding.AwayFromZero));
        var key = new TextCacheKey(text, font, sizeHalfPx, maxWidthPx, maxLines, wrap);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count >= 1024)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = font == FontKind.Mono ? s_monoFonts : s_bodyFonts,
            FontSize = sizeHalfPx * 0.5f,
            FontWeight = font == FontKind.Medium ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
            Features = font == FontKind.Mono ? s_tabularFeatures : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = wrap ? maxLines : 1,
            Ellipsis = maxWidthPx >= 0 ? "…" : null,
        };
        float widthLimit = maxWidthPx >= 0 ? maxWidthPx : float.PositiveInfinity;
        var layout = te.CreateLayout(text, para, widthLimit);
        _textCache[key] = layout;
        return layout;
    }

    // ---- Lucide 24×24 vector icon paths ----

    private static VectorPath BuildMergeIconPath()
    {
        // Lucide git-merge: circle(18,18,r=3), circle(6,6,r=3), M6 21V9a9 9 0 0 0 9 9
        var pb = new PathBuilder();
        AddCircleSubpath(pb, 18f, 18f, 3f);
        AddCircleSubpath(pb, 6f, 6f, 3f);
        pb.MoveTo(6f, 21f);
        pb.LineTo(6f, 9f);
        const float k = 0.55228475f * 9f;
        pb.CubicTo(new Point(6f, 9f + k), new Point(15f - k, 18f), new Point(15f, 18f));
        return pb.ToPath();
    }

    private static VectorPath BuildCommitIconPath()
    {
        // Lucide git-commit-horizontal: circle(12,12,r=3), M3 12L9 12, M15 12L21 12
        var pb = new PathBuilder();
        AddCircleSubpath(pb, 12f, 12f, 3f);
        pb.MoveTo(3f, 12f);
        pb.LineTo(9f, 12f);
        pb.MoveTo(15f, 12f);
        pb.LineTo(21f, 12f);
        return pb.ToPath();
    }

    private static void AddCircleSubpath(PathBuilder pb, float cx, float cy, float r)
    {
        float k = 0.55228475f * r;
        pb.MoveTo(cx + r, cy);
        pb.CubicTo(new Point(cx + r, cy + k), new Point(cx + k, cy + r), new Point(cx, cy + r));
        pb.CubicTo(new Point(cx - k, cy + r), new Point(cx - r, cy + k), new Point(cx - r, cy));
        pb.CubicTo(new Point(cx - r, cy - k), new Point(cx - k, cy - r), new Point(cx, cy - r));
        pb.CubicTo(new Point(cx + k, cy - r), new Point(cx + r, cy - k), new Point(cx + r, cy));
        pb.Close();
    }
}
