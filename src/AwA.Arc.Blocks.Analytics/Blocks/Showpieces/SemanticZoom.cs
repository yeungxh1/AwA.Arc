using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>One task rendered at deep zoom inside a <see cref="SemanticZoom"/> project.</summary>
public sealed record SemanticTask(string Id, string Title, string Assignee, string Status, int Points);

/// <summary>One project card rendered inside a <see cref="SemanticZoom"/> team territory.</summary>
public sealed record SemanticProject(
    string Id,
    string Name,
    string Owner,
    int ProgressPct,
    IReadOnlyList<SemanticTask> Tasks,
    string Description = "");

/// <summary>One team territory rendered on the <see cref="SemanticZoom"/> organization canvas.</summary>
public sealed record SemanticTeam(
    string Id,
    string Name,
    string Description,
    int Headcount,
    int VelocityPts,
    int ActiveAlerts,
    IReadOnlyList<SemanticProject> Projects,
    string Lead = "Team Lead");

/// <summary>
/// Continuous infinite-zoom canvas map matching official <c>uiarc.dev/components/blocks/semantic-zoom</c>:
/// 1×–53× continuous zoom with <see cref="ShowpieceCamera2D"/> + <see cref="VanWijkPath"/> flights
/// (<c>460 + 380·S ms</c> on <c>cubic-bezier(.65,0,.35,1)</c>), release inertia (×0.941/frame), rubber-band
/// zoom overflow, multi-scale infinite background dot grid, 9 smoothed LOD layers revealing Organization →
/// Teams → Projects → Task Tiles → Full Task Details &amp; Interactive Checklists, scope dimming, 7-stop guided
/// tour, live clickable breadcrumbs, floating zoom controls, and synchronized clickable/draggable minimap.
/// </summary>
public sealed partial class SemanticZoom : Component
{
    private static readonly string[] s_checklistPool =
    [
        "Draft the brief", "Get sign-off", "Walk the route", "Check the budget", "Book the contractor",
        "Brief the team", "Test on one route", "Update the docs", "Collect feedback", "Confirm dates",
        "Review with lead", "Publish the notice"
    ];

    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly State<double> _zoomReadout = new(1.0);
    private readonly State<int> _focusedBox = new(-1);
    private readonly State<bool> _tourRunning = new(false);
    private readonly State<int> _checklistRevision = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _minimapRef = new();
    private ShowpieceCanvasText _text = null!;
    private SemanticZoomTourClock _tour = null!;
    private ShowpieceCamera2D _camera = null!;

    private SemanticZoomLayoutEngine? _layout;
    private IReadOnlyList<SemanticTeam>? _layoutSource;
    private double[] _lod = null!;
    private double[] _boxDim = [];
    private int _hoveredBox = -1;
    private int[] _tourStops = [];

    private Rect _stageBounds = new(0, 0, 720, 480);
    private Rect _minimapBounds = new(0, 0, 148, 92);
    private bool _dragging;
    private bool _dragMoved;
    private Point _downPos;
    private Point _lastPos;
    private double _velX;
    private double _velY;
    private DateTime _lastMoveUtc;
    private bool _minimapDragging;

    private List<(Rect HitRect, int TaskEntityIndex, int CheckIndex)> _checklistHits = null!;
    private Point[] _dotBuf = null!;
    private CircleInstance[] _peopleOuterBuf = null!;
    private CircleInstance[] _peopleInnerBuf = null!;
    private Rect[][] _chipBuckets = null!;
    private int[] _chipCounts = null!;
    private bool _runtimeInitialized;

    private void EnsureRuntime()
    {
        if (_runtimeInitialized) return;
        _runtimeInitialized = true;
        _text = new ShowpieceCanvasText();
        _tour = new SemanticZoomTourClock();
        _camera = new ShowpieceCamera2D
        {
            MinZoom = 1,
            MaxZoom = 53.04,
            Insets = new ShowpieceInsets(24, 64, 24, 60),
            BoundsMode = ShowpieceBoundsMode.Immediate,
            ZoomOverflow = ShowpieceZoomOverflow.RubberBand,
            ZoomRubberBandDimension = 0.2,
            HasInertia = true,
            FlightMode = ShowpieceFlightMode.VanWijk,
            FollowSpring = ShowpieceSprings.CameraFollow,
            SettleSpring = ShowpieceSprings.CameraFollow,
        };
        _lod = new double[SemanticZoomLod.LayerCount];
        _checklistHits = new();
        _dotBuf = new Point[1600];
        _peopleOuterBuf = new CircleInstance[96];
        _peopleInnerBuf = new CircleInstance[96];
        _chipBuckets = CreateChipBuckets();
        _chipCounts = new int[5];
    }

    private DisplayList? _minimapStaticCache;
    private float _minimapCacheW, _minimapCacheH;
    private Color _minimapCacheSurface, _minimapCacheFg;
    private SemanticZoomLayoutEngine? _minimapCacheLayout;

    private static Rect[][] CreateChipBuckets()
    {
        var arr = new Rect[5][];
        for (int i = 0; i < arr.Length; i++) arr[i] = new Rect[64];
        return arr;
    }

    private Action<DrawingSurfacePaintContext>? _stagePaintDelegate;
    private Action<DrawingSurfacePaintContext>? _minimapPaintDelegate;
    private IDisposable? _frameSchedule;
    private DemoViewport? _viewport;
    private Action? _tickAction;
    private bool _readyFired;

    // ---- Diagnostics ----
    internal int BuildCount { get; private set; }
    internal int PaintCount { get; private set; }
    internal int MinimapPaintCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;

    public string Title { get; set; } = "Harbor Line Transit";
    public string Subtitle { get; set; } = "Zoom from the organization down to every team, project, task, and live checklist.";
    public IReadOnlyList<SemanticTeam> Teams { get; set; } = DefaultTeams;
    public bool AutoStartTour { get; set; }
    public bool SidePanel { get; set; }
    public bool CompactLayout { get; set; }
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<SemanticZoom>? OnReady { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Flies smoothly along a van Wijk path into the specified team territory.</summary>
    public void FlyToTeam(string teamId)
    {
        EnsureRuntime();
        EnsureLayout();
        _tour.Stop();
        _tourRunning.Value = false;
        for (int t = 0; t < _layout!.TeamCount; t++)
        {
            if (string.Equals(_layout.Teams[t].Id, teamId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(_layout.Teams[t].Name, teamId, StringComparison.OrdinalIgnoreCase))
            {
                FlyToBox(t);
                return;
            }
        }
    }

    /// <summary>Flies smoothly along a van Wijk path into the specified project card.</summary>
    public void FlyToProject(string teamId, string projectId)
    {
        EnsureRuntime();
        EnsureLayout();
        _tour.Stop();
        _tourRunning.Value = false;
        for (int i = _layout!.FirstProject; i < _layout.FirstTask; i++)
        {
            var p = _layout.Projects[_layout.Boxes[i].EntityIndex];
            if (string.Equals(p.Id, projectId, StringComparison.OrdinalIgnoreCase)
                || string.Equals(p.Name, projectId, StringComparison.OrdinalIgnoreCase))
            {
                FlyToBox(i);
                return;
            }
        }
    }

    /// <summary>Flies smoothly back to the full organization overview.</summary>
    public void FitAll()
    {
        EnsureRuntime();
        EnsureLayout();
        _tour.Stop();
        _tourRunning.Value = false;
        _focusedBox.Value = -1;
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.Fit(animate: Animates);
        _zoomReadout.Value = 1.0;
        StartOrInvalidate();
    }

    /// <summary>Starts or stops the 7-stop guided van Wijk tour.</summary>
    public void ToggleTour()
    {
        EnsureRuntime();
        EnsureLayout();
        if (_tour.IsPlaying)
        {
            _tour.Stop();
            _tourRunning.Value = false;
            return;
        }
        BuildTourStops();
        _tour.IsReduced = !Animates;
        int first = _tour.Start(_tourStops.Length);
        if (first >= 0)
        {
            _tourRunning.Value = true;
            GoToTourStop(first);
            EnsureAnimationLoop();
        }
    }

    private void BuildTourStops()
    {
        var stops = new List<int>(7);
        var lay = _layout!;
        if (lay.TeamCount > 0)
        {
            stops.Add(0); // Team 0
            var t0 = lay.Boxes[0];
            if (t0.ChildCount > 0) stops.Add(t0.FirstChild); // Project 0 of Team 0
            int taskProjBox = t0.ChildCount > 1 ? t0.FirstChild + 1 : (t0.ChildCount > 0 ? t0.FirstChild : -1);
            if (taskProjBox >= 0)
            {
                var pb = lay.Boxes[taskProjBox];
                for (int k = 0; k < Math.Min(2, pb.ChildCount); k++) stops.Add(pb.FirstChild + k);
            }
            if (lay.TeamCount > 1)
            {
                stops.Add(1); // Team 1
                var t1 = lay.Boxes[1];
                if (t1.ChildCount > 0) stops.Add(t1.FirstChild); // Project 0 of Team 1
            }
        }
        stops.Add(-1); // Whole organization
        _tourStops = stops.ToArray();
    }

    private void GoToTourStop(int stopIdx)
    {
        if ((uint)stopIdx >= (uint)_tourStops.Length) return;
        int box = _tourStops[stopIdx];
        if (box < 0)
        {
            _focusedBox.Value = -1;
            _camera.MotionLevel = EffectiveMotionLevel;
            _camera.Fit(animate: Animates);
            _zoomReadout.Value = 1.0;
        }
        else
        {
            FlyToBox(box, cancelTour: false);
        }
        StartOrInvalidate();
    }

    private void FlyToBox(int boxIndex, bool cancelTour = true)
    {
        if (cancelTour && _tour.IsPlaying)
        {
            _tour.Stop();
            _tourRunning.Value = false;
        }
        EnsureLayout();
        if ((uint)boxIndex >= (uint)_layout!.Boxes.Length) return;
        var box = _layout.Boxes[boxIndex];
        double fill = box.Kind == SemanticZoomNodeKind.Task ? 0.96 : 0.97;
        _focusedBox.Value = boxIndex;
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.FlyToRect(box.Rect, fill);
        _zoomReadout.Value = _camera.TargetZoom;
        StartOrInvalidate();
    }

    private void ZoomStep(double factor)
    {
        if (_tour.IsPlaying) { _tour.Stop(); _tourRunning.Value = false; }
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.ZoomBy(factor);
        _zoomReadout.Value = _camera.TargetZoom;
        StartOrInvalidate();
    }

    protected override void OnMount()
    {
        base.OnMount();
        EnsureRuntime();
        EnsureLayout();
        if (AutoStartTour) ToggleTour();
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        base.OnUnmount();
    }

    private void EnsureLayout()
    {
        var src = Teams is { Count: > 0 } ? Teams : DefaultTeams;
        if (_layout is not null && ReferenceEquals(_layoutSource, src)) return;
        _layoutSource = src;

        var rng = new ShowpieceSeed(20261022);
        var runtimeTeams = new SemanticZoomTeamRuntime[src.Count];
        for (int ti = 0; ti < src.Count; ti++)
        {
            var t = src[ti];
            var projs = new SemanticZoomProjectRuntime[t.Projects.Count];
            for (int pi = 0; pi < t.Projects.Count; pi++)
            {
                var p = t.Projects[pi];
                var tasks = new SemanticZoomTaskRuntime[p.Tasks.Count];
                var peopleSet = new List<string> { p.Owner };
                int blockedCount = 0;

                for (int ki = 0; ki < p.Tasks.Count; ki++)
                {
                    var tk = p.Tasks[ki];
                    if (string.Equals(tk.Status, "Blocked", StringComparison.OrdinalIgnoreCase)) blockedCount++;
                    if (!peopleSet.Contains(tk.Assignee)) peopleSet.Add(tk.Assignee);

                    int checkCount = 3 + rng.Next(3);
                    int ticked = tk.Status.ToLowerInvariant() switch
                    {
                        "done" => checkCount,
                        "in review" => checkCount - 1,
                        "in progress" => Math.Max(1, checkCount - 2),
                        "blocked" => 1,
                        _ => 0,
                    };
                    var checks = new List<SemanticChecklistEntry>(checkCount);
                    int start = rng.Next(s_checklistPool.Length);
                    for (int c = 0; c < checkCount; c++)
                        checks.Add(new SemanticChecklistEntry(s_checklistPool[(start + c * 3) % s_checklistPool.Length], c < ticked));

                    string due = string.Equals(tk.Status, "Done", StringComparison.OrdinalIgnoreCase)
                        ? $"Sep {4 + rng.Next(16)}"
                        : $"Oct {2 + rng.Next(26)}";

                    tasks[ki] = new SemanticZoomTaskRuntime
                    {
                        Id = tk.Id,
                        Title = tk.Title,
                        Assignee = tk.Assignee,
                        Status = tk.Status,
                        Points = tk.Points,
                        DueLabel = due,
                        Checklist = checks,
                    };
                }

                string health = blockedCount == 0 ? "On track" : blockedCount == 1 ? "At risk" : "Off track";
                projs[pi] = new SemanticZoomProjectRuntime
                {
                    Id = p.Id,
                    Name = p.Name,
                    Owner = p.Owner,
                    Description = p.Description,
                    Health = health,
                    DueLabel = $"Oct {8 + (ti * 5 + pi * 3) % 22}",
                    InitialProgressPct = p.ProgressPct,
                    Tasks = tasks,
                    People = peopleSet.ToArray(),
                };
            }

            runtimeTeams[ti] = new SemanticZoomTeamRuntime
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                Lead = t.Lead,
                Projects = projs,
            };
            runtimeTeams[ti].RefreshCache();
        }

        _layout = SemanticZoomLayoutEngine.Build(runtimeTeams);
        _boxDim = new double[_layout.Boxes.Length];
        Array.Fill(_boxDim, 1.0);
        _camera.SetViewport(new ShowpieceSize(Math.Max(320, _stageBounds.Width), Math.Max(260, _stageBounds.Height)));
        _camera.SetContent(_layout.ContentBounds);
        _camera.Fit(animate: false);
        SemanticZoomLod.Targets(_camera.Scale, _lod);
    }

    private void StartOrInvalidate()
    {
        if (Animates && (_camera.IsMoving || _tour.IsPlaying))
            EnsureAnimationLoop();
        else
        {
            SemanticZoomLod.Targets(_camera.Scale, _lod);
            InvalidateSurfaces();
        }
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null)
        {
            InvalidateSurfaces();
            return;
        }
        _tickAction ??= OnAnimationTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _viewport?.Cancel();
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnAnimationTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && _tour.IsPlaying && !_dragging && !_minimapDragging &&
            (_viewport ??= new(_stageRef, EnsureAnimationLoop)).WaitIfHidden(Root))
            return;

        const double dt = 1.0 / 60.0;
        _camera.MotionLevel = EffectiveMotionLevel;
        bool camMoving = _camera.Advance(dt);

        // Smooth LOD layers (tau ~ 140ms) with a single hoisted Math.Exp per frame
        Span<double> targets = stackalloc double[SemanticZoomLod.LayerCount];
        SemanticZoomLod.Targets(_camera.Scale, targets);
        bool lodMoving = false;
        double decay = Math.Exp(-dt / ShowpieceInertia.DimTimeConstant);
        for (int i = 0; i < SemanticZoomLod.LayerCount; i++)
        {
            double next = Animates ? ShowpieceInertia.ApproachWithDecay(_lod[i], targets[i], decay, 0.004) : targets[i];
            if (next != _lod[i]) { _lod[i] = next; lodMoving = true; }
        }

        // Scope dimming
        bool dimMoving = UpdateDimming(decay);

        // Tour step
        if (_tour.IsPlaying)
        {
            int act = _tour.Advance(dt, camMoving);
            if (act >= 0) GoToTourStop(act);
            else if (act == -2) _tourRunning.Value = false;
        }

        if (camMoving) InvalidateSurfaces();
        else (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (camMoving || lodMoving || dimMoving || _tour.IsPlaying) EnsureAnimationLoop();
    }

    private bool UpdateDimming(double decay)
    {
        if (_layout is null || _boxDim.Length != _layout.Boxes.Length) return false;
        int focused = _focusedBox.Peek();
        int focusTeam = -1, focusProj = -1;
        if (focused >= 0 && focused < _layout.Boxes.Length)
        {
            var b = _layout.Boxes[focused];
            if (b.Kind == SemanticZoomNodeKind.Team) focusTeam = focused;
            else if (b.Kind == SemanticZoomNodeKind.Project) { focusProj = focused; focusTeam = b.Parent; }
            else { focusProj = b.Parent; focusTeam = _layout.Boxes[focusProj].Parent; }
        }

        bool moving = false;
        for (int i = 0; i < _layout.Boxes.Length; i++)
        {
            var b = _layout.Boxes[i];
            double target = 1.0;
            if (focusTeam >= 0)
            {
                if (b.Kind == SemanticZoomNodeKind.Team && i != focusTeam) target = SemanticZoomLod.TeamDim;
                else if (b.Kind == SemanticZoomNodeKind.Project)
                {
                    if (b.Parent != focusTeam) target = SemanticZoomLod.TeamDim;
                    else if (focusProj >= 0 && i != focusProj) target = SemanticZoomLod.ProjectDim;
                }
            }
            if (_boxDim[i] == target) continue;
            double next = Animates ? ShowpieceInertia.ApproachWithDecay(_boxDim[i], target, decay, 0.005) : target;
            if (next != _boxDim[i]) { _boxDim[i] = next; moving = true; }
        }
        return moving;
    }

    private void InvalidateSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_minimapRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- Stage Painting ----

    private static Color StatusColor(byte statusKind, ArcDesignTokens tokens) => statusKind switch
    {
        0 => tokens.Success,
        1 => tokens.Accent,
        2 => tokens.Warning,
        3 => tokens.Danger,
        _ => tokens.TextMuted,
    };

    private static Color HealthColor(byte healthKind, ArcDesignTokens tokens) => healthKind switch
    {
        0 => tokens.Success,
        1 => tokens.Warning,
        _ => tokens.Danger,
    };

    private void RefreshAllTeamCaches()
    {
        if (_layout is null) return;
        for (int i = 0; i < _layout.Teams.Length; i++) _layout.Teams[i].RefreshCache();
    }

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        EnsureLayout();
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        if (Math.Abs(bounds.Width - _stageBounds.Width) > 1f || Math.Abs(bounds.Height - _stageBounds.Height) > 1f)
        {
            _stageBounds = bounds;
            _camera.SetViewport(new ShowpieceSize(bounds.Width, bounds.Height));
            SemanticZoomLod.Targets(_camera.Scale, _lod);
        }

        var tokens = ArcThemeManager.PeekTokens();
        var te = ctx.TextEngine;
        _text.BeginFrame();
        dc.FillRect(bounds, tokens.Surface);

        // 1. Multi-scale infinite background dot grid (96 · 4^n · k) with opaque-project occlusion culling
        DrawBackgroundDots(dc, bounds, tokens);

        _checklistHits.Clear();
        var lay = _layout!;
        double k = _camera.Scale;
        float fk = (float)k;
        float fCx = (float)_camera.Center.X;
        float fCy = (float)_camera.Center.Y;
        float fHalfW = bounds.Width * 0.5f;
        float fHalfH = bounds.Height * 0.5f;
        float bLeft = bounds.Left, bTop = bounds.Top, bRight = bounds.Right, bBottom = bounds.Bottom;

        static Rect ProjectBox(ShowpieceRect r, float cx, float cy, float scale, float hw, float hh)
        {
            float x0 = ((float)r.Left - cx) * scale + hw;
            float y0 = ((float)r.Top - cy) * scale + hh;
            return new Rect(x0, y0, (float)r.Width * scale, (float)r.Height * scale);
        }

        double teamLineA = _lod[(int)SemanticZoomLayer.TeamLine];
        double tilesA = _lod[(int)SemanticZoomLayer.Tiles];
        double projTitleA = _lod[(int)SemanticZoomLayer.ProjectTitle];
        double projStatusA = _lod[(int)SemanticZoomLayer.ProjectStatus];
        double projPeopleA = _lod[(int)SemanticZoomLayer.ProjectPeople];
        double taskTitleA = _lod[(int)SemanticZoomLayer.TaskTitle];
        double taskMetaA = _lod[(int)SemanticZoomLayer.TaskMeta];
        double taskDetailA = _lod[(int)SemanticZoomLayer.TaskDetail];
        double checklistA = _lod[(int)SemanticZoomLayer.Checklist];

        float teamRadius = (float)SemanticZoomLod.TeamRadius(k);
        float cardRadius = (float)SemanticZoomLod.CardRadius(k);
        float tileRadius = (float)SemanticZoomLod.TileRadius(k);
        float barH = (float)SemanticZoomLod.BarHeight(k);

        // 2. Team territories
        for (int t = 0; t < lay.TeamCount; t++)
        {
            var box = lay.Boxes[t];
            var sr = ProjectBox(box.Rect, fCx, fCy, fk, fHalfW, fHalfH);
            if (sr.Right <= bLeft || sr.Left >= bRight || sr.Bottom <= bTop || sr.Top >= bBottom) continue;
            var team = lay.Teams[t];
            double dim = _boxDim[t];
            bool hovered = _hoveredBox == t;

            dc.FillRoundRect(new RoundRect(sr, teamRadius), ArcColor.WithOpacity(tokens.SurfaceMuted, 0.72 * dim));
            dc.StrokeRoundRect(new RoundRect(sr, teamRadius),
                ArcColor.WithOpacity(hovered ? tokens.Foreground : tokens.Border, (hovered ? 0.5 : 0.9) * dim),
                hovered ? ShowpieceCanvasText.Stroke15 : ShowpieceCanvasText.Stroke1);

            float pad = MathF.Max(8f, (float)(15 * k));
            float titleSize = (float)SemanticZoomLod.TeamTitleSize(k);
            float pctSize = (float)SemanticZoomLod.TeamPercentSize(k);
            _text.Draw(dc, te, team.Name, new Point(sr.Left + pad, sr.Top + pad * 0.75f),
                ArcColor.WithOpacity(tokens.Foreground, dim), titleSize, FontWeight.SemiBold, false, MathF.Max(40f, sr.Width - pad * 2f - 42f));
            _text.Draw(dc, te, team.PercentLabel, new Point(sr.Right - pad, sr.Top + pad * 0.75f + 1f),
                ArcColor.WithOpacity(tokens.TextSecondary, dim), pctSize, FontWeight.Medium, true, float.PositiveInfinity, 1f, 0f);

            if (teamLineA > 0.02 && sr.Height > 46f)
            {
                _text.Draw(dc, te, team.MetaLine, new Point(sr.Left + pad, sr.Top + pad * 0.75f + titleSize + 5f),
                    ArcColor.WithOpacity(tokens.TextMuted, teamLineA * dim),
                    (float)SemanticZoomLod.TeamLineSize(k), FontWeight.Normal, false, MathF.Max(40f, sr.Width - pad * 2f));
            }
        }

        // 3. Project cards (people avatar dots batched into 2 FillCircles(CircleInstance) calls -> 0 PathOps!)
        int peopleCount = 0;
        for (int pi = lay.FirstProject; pi < lay.FirstTask; pi++)
        {
            var box = lay.Boxes[pi];
            var sr = ProjectBox(box.Rect, fCx, fCy, fk, fHalfW, fHalfH);
            if (sr.Right <= bLeft || sr.Left >= bRight || sr.Bottom <= bTop || sr.Top >= bBottom) continue;
            var proj = lay.Projects[box.EntityIndex];
            double dim = _boxDim[pi];
            bool hovered = _hoveredBox == pi;

            dc.FillRoundRect(new RoundRect(sr, cardRadius), ArcColor.WithOpacity(tokens.SurfaceRaised, 0.96 * dim));
            dc.StrokeRoundRect(new RoundRect(sr, cardRadius),
                ArcColor.WithOpacity(hovered ? tokens.Accent : tokens.Border, (hovered ? 0.85 : 0.9) * dim),
                hovered ? ShowpieceCanvasText.Stroke15 : ShowpieceCanvasText.Stroke1);

            float pad = MathF.Max(5f, (float)(9 * k));
            if (projTitleA > 0.02)
            {
                float ptsz = (float)SemanticZoomLod.ProjectTitleSize(k);
                float smallSz = (float)SemanticZoomLod.ProjectSmallSize(k);
                _text.Draw(dc, te, proj.Name, new Point(sr.Left + pad, sr.Top + pad),
                    ArcColor.WithOpacity(tokens.Foreground, projTitleA * dim), ptsz, FontWeight.Medium, false, MathF.Max(28f, sr.Width - pad * 2f - 34f));
                _text.Draw(dc, te, proj.PercentLabel, new Point(sr.Right - pad, sr.Top + pad + 1f),
                    ArcColor.WithOpacity(tokens.TextSecondary, projTitleA * dim), smallSz, FontWeight.Normal, true, float.PositiveInfinity, 1f, 0f);

                if (projStatusA > 0.02)
                {
                    float sy = sr.Top + pad + ptsz + 4f;
                    var hc = HealthColor(proj.HealthKind, tokens);
                    dc.FillCircle(new Point(sr.Left + pad + 3.5f, sy + smallSz * 0.55f), 3f, ArcColor.WithOpacity(hc, projStatusA * dim));
                    _text.Draw(dc, te, proj.StatusDueLabel, new Point(sr.Left + pad + 11f, sy),
                        ArcColor.WithOpacity(tokens.TextMuted, projStatusA * dim), smallSz, FontWeight.Normal, false, MathF.Max(24f, sr.Width - pad * 2f - 12f));
                }
            }
            else if (sr.Width > 18f)
            {
                // Low-zoom summary progress bar inside card header
                var track = new Rect(sr.Left + pad, sr.Top + pad, MathF.Max(8f, sr.Width - pad * 2f), barH);
                dc.FillRoundRect(new RoundRect(track, barH * 0.5f), ArcColor.WithOpacity(tokens.Border, 0.7 * dim));
                var fillW = track.Width * Math.Clamp(proj.ProgressPct / 100f, 0f, 1f);
                if (fillW > 0.5f)
                    dc.FillRoundRect(new RoundRect(new Rect(track.Left, track.Top, fillW, barH), barH * 0.5f),
                        ArcColor.WithOpacity(HealthColor(proj.HealthKind, tokens), 0.85 * dim));
            }

            // People dots / row near bottom of project card (outer ring + inner fill batched!)
            float peopleY = sr.Bottom - MathF.Max(6f, (float)(13 * k));
            float dotR = Math.Clamp((float)(4.5 * k), 2f, 9f);
            float dotStep = dotR * 2.1f;
            int shownPeople = Math.Min(4, proj.People.Length);
            Color ringBg = ArcColor.WithOpacity(tokens.SurfaceRaised, dim);
            for (int pp = 0; pp < shownPeople; pp++)
            {
                float px = sr.Left + pad + dotR + pp * dotStep;
                if (px + dotR > sr.Right - pad) break;
                Color avCol = pp % 3 == 0 ? tokens.Accent : pp % 3 == 1 ? tokens.Warning : tokens.Success;
                if (peopleCount == _peopleOuterBuf.Length)
                {
                    Array.Resize(ref _peopleOuterBuf, _peopleOuterBuf.Length * 2);
                    Array.Resize(ref _peopleInnerBuf, _peopleInnerBuf.Length * 2);
                }
                var centerPt = new Point(px, peopleY);
                _peopleOuterBuf[peopleCount] = new CircleInstance(centerPt, dotR + 0.5f, ringBg);
                _peopleInnerBuf[peopleCount] = new CircleInstance(centerPt, MathF.Max(1f, dotR - 0.5f), ArcColor.WithOpacity(avCol, 0.24 * dim));
                peopleCount++;
            }
            if (projPeopleA > 0.02 && proj.PeopleSummary.Length > 0)
            {
                float textX = sr.Left + pad + shownPeople * dotStep + 6f;
                _text.Draw(dc, te, proj.PeopleSummary, new Point(textX, peopleY - 6f),
                    ArcColor.WithOpacity(tokens.TextMuted, projPeopleA * dim), 11f, FontWeight.Normal, false, MathF.Max(20f, sr.Right - pad - textX));
            }
        }
        if (peopleCount > 0)
        {
            dc.FillCircles(_peopleOuterBuf.AsSpan(0, peopleCount));
            dc.FillCircles(_peopleInnerBuf.AsSpan(0, peopleCount));
        }

        // 4. Task chips / tiles / full detail & interactive checklists
        // Low-zoom overview fast path: batch all ~150 colored task chips into <= 5 FillRoundRects calls!
        bool noFocusDim = _focusedBox.Peek() < 0;
        bool batchOverviewChips = tilesA <= 0.02 && noFocusDim;
        if (batchOverviewChips)
        {
            Array.Clear(_chipCounts);
            for (int ki = lay.FirstTask; ki < lay.Boxes.Length; ki++)
            {
                var box = lay.Boxes[ki];
                var sr = ProjectBox(box.Rect, fCx, fCy, fk, fHalfW, fHalfH);
                if (sr.Right <= bLeft || sr.Left >= bRight || sr.Bottom <= bTop || sr.Top >= bBottom) continue;
                var task = lay.Tasks[box.EntityIndex];
                int sk = task.StatusKind;
                if ((uint)sk >= 5u) sk = 4;
                var arr = _chipBuckets[sk];
                int cnt = _chipCounts[sk];
                if (cnt == arr.Length)
                {
                    Array.Resize(ref arr, arr.Length * 2);
                    _chipBuckets[sk] = arr;
                }
                arr[cnt] = sr;
                _chipCounts[sk] = cnt + 1;
            }
            ReadOnlySpan<double> chipAlphas = [0.16, 0.85, 0.45, 0.85, 0.58];
            for (int sk = 0; sk < 5; sk++)
            {
                int cnt = _chipCounts[sk];
                if (cnt > 0)
                    dc.FillRoundRects(_chipBuckets[sk].AsSpan(0, cnt), tileRadius, ArcColor.WithOpacity(StatusColor((byte)sk, tokens), chipAlphas[sk]));
            }
            return;
        }

        // Batch uniform opaque task tile backgrounds into ONE FillRoundRects when no focus dimming is active
        bool batchTileShells = tilesA >= 0.99 && noFocusDim;
        if (batchTileShells)
        {
            int shellCount = 0;
            var shellArr = _chipBuckets[0];
            for (int ki = lay.FirstTask; ki < lay.Boxes.Length; ki++)
            {
                var sr = ProjectBox(lay.Boxes[ki].Rect, fCx, fCy, fk, fHalfW, fHalfH);
                if (sr.Right <= bLeft || sr.Left >= bRight || sr.Bottom <= bTop || sr.Top >= bBottom) continue;
                if (shellCount == shellArr.Length)
                {
                    Array.Resize(ref shellArr, shellArr.Length * 2);
                    _chipBuckets[0] = shellArr;
                }
                shellArr[shellCount++] = sr;
            }
            if (shellCount > 0)
                dc.FillRoundRects(shellArr.AsSpan(0, shellCount), tileRadius, ArcColor.WithOpacity(tokens.Surface, tilesA));
        }

        for (int ki = lay.FirstTask; ki < lay.Boxes.Length; ki++)
        {
            var box = lay.Boxes[ki];
            var sr = ProjectBox(box.Rect, fCx, fCy, fk, fHalfW, fHalfH);
            if (sr.Right <= bLeft || sr.Left >= bRight || sr.Bottom <= bTop || sr.Top >= bBottom) continue;
            var task = lay.Tasks[box.EntityIndex];
            double dim = _boxDim[box.Parent];
            bool hovered = _hoveredBox == ki;
            Color stCol = StatusColor(task.StatusKind, tokens);

            if (tilesA < 0.99)
            {
                double chipA = task.ChipAlpha * (1.0 - tilesA) * dim;
                if (chipA > 0.01)
                    dc.FillRoundRect(new RoundRect(sr, tileRadius), ArcColor.WithOpacity(stCol, chipA));
            }

            if (tilesA > 0.02)
            {
                if (!batchTileShells)
                    dc.FillRoundRect(new RoundRect(sr, tileRadius), ArcColor.WithOpacity(tokens.Surface, tilesA * dim));
                dc.StrokeRoundRect(new RoundRect(sr, tileRadius),
                    ArcColor.WithOpacity(hovered ? tokens.Accent : tokens.Border, (hovered ? 0.95 : 0.85) * tilesA * dim),
                    hovered ? ShowpieceCanvasText.Stroke15 : ShowpieceCanvasText.Stroke1);
            }

            // Medium zoom: task title + corner meta
            if (taskTitleA > 0.02 && taskDetailA < 0.95)
            {
                double a = taskTitleA * (1.0 - taskDetailA) * dim;
                float pad = MathF.Max(4f, sr.Height * 0.16f);
                float tsz = (float)SemanticZoomLod.TaskTitleSize(k);
                dc.FillCircle(new Point(sr.Left + pad + 3f, sr.Top + pad + tsz * 0.5f), 2.8f, ArcColor.WithOpacity(stCol, a));
                _text.Draw(dc, te, task.Title, new Point(sr.Left + pad + 10f, sr.Top + pad),
                    ArcColor.WithOpacity(tokens.Foreground, a), tsz, FontWeight.Medium, false, MathF.Max(16f, sr.Width - pad * 2f - 12f));

                if (taskMetaA > 0.02 && sr.Height > 30f)
                {
                    _text.Draw(dc, te, task.MetaLabel, new Point(sr.Left + pad, sr.Bottom - pad - 12f),
                        ArcColor.WithOpacity(tokens.TextMuted, taskMetaA * dim), (float)SemanticZoomLod.TaskMetaSize(k), FontWeight.Normal, true);
                }
            }

            // Deep zoom: full task detail card + interactive checklist!
            if (taskDetailA > 0.02 && sr.Width > 140f && sr.Height > 90f)
            {
                double a = taskDetailA * dim;
                float pad = Math.Clamp(sr.Width * 0.06f, 12f, 24f);
                float titleSz = (float)SemanticZoomLod.DetailTitleSize(k);
                float cy = sr.Top + pad;

                // Status badge pill
                var pillRect = new Rect(sr.Left + pad, cy, 86f, 20f);
                dc.FillRoundRect(new RoundRect(pillRect, 10f), ArcColor.WithOpacity(stCol, 0.15 * a));
                dc.FillCircle(new Point(pillRect.Left + 10f, pillRect.Top + 10f), 3f, ArcColor.WithOpacity(stCol, a));
                _text.Draw(dc, te, task.Status, new Point(pillRect.Left + 18f, pillRect.Top + 3.5f),
                    ArcColor.WithOpacity(stCol, a), 11f, FontWeight.Medium);

                _text.Draw(dc, te, task.PointsDueLabel, new Point(sr.Right - pad, cy + 3f),
                    ArcColor.WithOpacity(tokens.TextMuted, a), 11.5f, FontWeight.Normal, true, float.PositiveInfinity, 1f, 0f);
                cy += 28f;

                // Big task title
                _text.Draw(dc, te, task.Title, new Point(sr.Left + pad, cy),
                    ArcColor.WithOpacity(tokens.Foreground, a), titleSz, FontWeight.SemiBold, false, sr.Width - pad * 2f);
                cy += titleSz + 8f;

                // Assignee line
                _text.Draw(dc, te, task.AssigneeLabel, new Point(sr.Left + pad, cy),
                    ArcColor.WithOpacity(tokens.TextSecondary, a), 12.5f, FontWeight.Normal, false, sr.Width - pad * 2f);
                cy += 24f;

                // Interactive Checklist
                if (checklistA > 0.02 && cy < sr.Bottom - 36f)
                {
                    double ca = checklistA * dim;
                    _text.Draw(dc, te, task.ChecklistTitle, new Point(sr.Left + pad, cy),
                        ArcColor.WithOpacity(tokens.TextSecondary, ca), 12f, FontWeight.Medium);
                    cy += 18f;

                    float barW = sr.Width - pad * 2f;
                    dc.FillRoundRect(new RoundRect(new Rect(sr.Left + pad, cy, barW, 4f), 2f), ArcColor.WithOpacity(tokens.Border, ca));
                    float frac = task.Checklist.Count > 0 ? (float)task.DoneChecks / task.Checklist.Count : 0f;
                    if (frac > 0)
                        dc.FillRoundRect(new RoundRect(new Rect(sr.Left + pad, cy, barW * frac, 4f), 2f), ArcColor.WithOpacity(tokens.Success, ca));
                    cy += 12f;

                    for (int ci = 0; ci < task.Checklist.Count && cy + 20f < sr.Bottom - 8f; ci++)
                    {
                        var item = task.Checklist[ci];
                        var rowRect = new Rect(sr.Left + pad, cy, barW, 22f);
                        _checklistHits.Add((rowRect, box.EntityIndex, ci));

                        var cb = new Rect(sr.Left + pad, cy + 3f, 14f, 14f);
                        if (item.Done)
                        {
                            dc.FillRoundRect(new RoundRect(cb, 3.5f), ArcColor.WithOpacity(tokens.Success, ca));
                            ReadOnlySpan<Point> ckPts =
                            [
                                new Point(cb.Left + 3f, cb.Top + 7f),
                                new Point(cb.Left + 6f, cb.Top + 10.5f),
                                new Point(cb.Left + 11f, cb.Top + 4f),
                            ];
                            dc.DrawPolyline(ckPts, ArcColor.WithOpacity(tokens.Background, ca), ShowpieceCanvasText.StrokeRound16);
                        }
                        else
                        {
                            dc.StrokeRoundRect(new RoundRect(cb, 3.5f), ArcColor.WithOpacity(tokens.BorderStrong, ca), ShowpieceCanvasText.Stroke125);
                        }

                        _text.Draw(dc, te, item.Text, new Point(sr.Left + pad + 22f, cy + 2f),
                            ArcColor.WithOpacity(item.Done ? tokens.TextMuted : tokens.Foreground, ca), 13f, FontWeight.Normal, false, barW - 24f);
                        cy += 24f;
                    }
                }
            }
        }
    }

    private void DrawBackgroundDots(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        double k = _camera.Scale;
        int n0 = SemanticZoomLod.FirstDotLayer(k);
        var vis = _camera.VisibleWorldRect;
        float dotR = (float)SemanticZoomLod.DotSize * 0.65f;
        double cx0 = _camera.Center.X;
        double cy0 = _camera.Center.Y;
        double halfW = bounds.Width * 0.5;
        double halfH = bounds.Height * 0.5;
        var dotBuf = _dotBuf;

        // Collect large opaque project interiors (96% over 72% team = 98.9% opaque) to skip invisible dots behind them.
        Span<Rect> occluders = stackalloc Rect[8];
        int occCount = 0;
        if (_layout is { } lay)
        {
            float cardPad = (float)SemanticZoomLod.CardRadius(k) + dotR + 2f;
            float fk = (float)k;
            float fCx = (float)cx0, fCy = (float)cy0;
            float fHw = (float)halfW, fHh = (float)halfH;
            for (int pi = lay.FirstProject; pi < lay.FirstTask && occCount < occluders.Length; pi++)
            {
                if (_boxDim[pi] < 0.95) continue;
                var r = lay.Boxes[pi].Rect;
                float sw = (float)r.Width * fk;
                float sh = (float)r.Height * fk;
                if (sw < 160f || sh < 120f) continue;
                float sx0p = ((float)r.Left - fCx) * fk + fHw + cardPad;
                float sy0p = ((float)r.Top - fCy) * fk + fHh + cardPad;
                float ow = sw - cardPad * 2f;
                float oh = sh - cardPad * 2f;
                if (ow <= 0f || oh <= 0f) continue;
                var occ = new Rect(sx0p, sy0p, ow, oh);
                if (occ.Right > bounds.Left && occ.Left < bounds.Right && occ.Bottom > bounds.Top && occ.Top < bounds.Bottom)
                    occluders[occCount++] = occ;
            }
        }

        // Batched FillCircles -> Metal CircleRun (16B/circle) / GPU FillSolidCircleRun / Software FillCircleBatch (0 PathOps!)
        for (int n = n0; n <= n0 + 2; n++)
        {
            double worldStep = SemanticZoomLod.DotSpacing * Math.Pow(4.0, n);
            double screenStep = worldStep * k;
            double alpha = SemanticZoomLod.DotAlpha(screenStep);
            if (alpha <= 0.01) continue;

            double startX = Math.Floor(vis.Left / worldStep) * worldStep;
            double startY = Math.Floor(vis.Top / worldStep) * worldStep;
            float fStep = (float)screenStep;
            float sx0 = (float)((startX - cx0) * k + halfW);
            float sy0 = (float)((startY - cy0) * k + halfH);
            float sxMax = bounds.Width + dotR;
            float syMax = bounds.Height + dotR;
            int count = 0;

            if (occCount == 0)
            {
                for (float sx = sx0; sx <= sxMax && count < dotBuf.Length; sx += fStep)
                {
                    if (sx < -dotR) continue;
                    for (float sy = sy0; sy <= syMax && count < dotBuf.Length; sy += fStep)
                    {
                        if (sy < -dotR) continue;
                        dotBuf[count++] = new Point(sx, sy);
                    }
                }
            }
            else
            {
                for (float sx = sx0; sx <= sxMax && count < dotBuf.Length; sx += fStep)
                {
                    if (sx < -dotR) continue;
                    for (float sy = sy0; sy <= syMax && count < dotBuf.Length; sy += fStep)
                    {
                        if (sy < -dotR) continue;
                        bool occluded = false;
                        for (int oi = 0; oi < occCount; oi++)
                        {
                            ref readonly var o = ref occluders[oi];
                            if (sx >= o.Left && sx <= o.Right && sy >= o.Top && sy <= o.Bottom)
                            {
                                occluded = true;
                                break;
                            }
                        }
                        if (!occluded) dotBuf[count++] = new Point(sx, sy);
                    }
                }
            }

            if (count > 0)
            {
                dc.FillCircles(dotBuf.AsSpan(0, count), dotR, ArcColor.WithOpacity(tokens.BorderStrong, alpha));
            }
        }
    }

    private Rect WorldToScreenRect(ShowpieceRect r)
    {
        var tl = _camera.WorldToScreen(new ShowpiecePoint(r.Left, r.Top));
        var br = _camera.WorldToScreen(new ShowpiecePoint(r.Right, r.Bottom));
        return new Rect((float)tl.X, (float)tl.Y, (float)(br.X - tl.X), (float)(br.Y - tl.Y));
    }

    // ---- Minimap Painting ----

    private void PaintMinimap(DrawingSurfacePaintContext ctx)
    {
        MinimapPaintCount++;
        EnsureLayout();
        var dc = ctx.DrawingContext;
        var bounds = ctx.ContentBox;
        _minimapBounds = bounds;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        var tokens = ArcThemeManager.PeekTokens();
        var lay = _layout!;
        var cb = lay.ContentBounds;
        const float pad = 6f;
        double scale = Math.Min((bounds.Width - pad * 2) / Math.Max(1, cb.Width), (bounds.Height - pad * 2) / Math.Max(1, cb.Height));
        double ox = (bounds.Width - cb.Width * scale) * 0.5 - cb.Left * scale;
        double oy = (bounds.Height - cb.Height * scale) * 0.5 - cb.Top * scale;

        // Retained static minimap DisplayList (5 teams + 22 batched FillRects) replayed in O(1); only viewport rect moves!
        if (_minimapStaticCache is null
            || _minimapCacheW != bounds.Width || _minimapCacheH != bounds.Height
            || _minimapCacheSurface != tokens.SurfaceRaised || _minimapCacheFg != tokens.Foreground
            || !ReferenceEquals(_minimapCacheLayout, lay))
        {
            var mdc = _text.BeginRetained(1024);
            mdc.FillRoundRect(new RoundRect(bounds, 8f), ArcColor.WithOpacity(tokens.SurfaceRaised, 0.94));
            mdc.StrokeRoundRect(new RoundRect(bounds, 8f), tokens.Border, ShowpieceCanvasText.Stroke1);

            for (int t = 0; t < lay.TeamCount; t++)
            {
                var r = lay.Boxes[t].Rect;
                var mr = new Rect((float)(r.X * scale + ox), (float)(r.Y * scale + oy), (float)(r.Width * scale), (float)(r.Height * scale));
                mdc.FillRoundRect(new RoundRect(mr, 2f), ArcColor.WithOpacity(tokens.Foreground, 0.10));
            }

            int projCount = lay.FirstTask - lay.FirstProject;
            if (projCount > 0)
            {
                Span<Rect> projRects = projCount <= 64 ? stackalloc Rect[projCount] : new Rect[projCount];
                for (int pi = 0; pi < projCount; pi++)
                {
                    var r = lay.Boxes[lay.FirstProject + pi].Rect;
                    projRects[pi] = new Rect((float)(r.X * scale + ox), (float)(r.Y * scale + oy), (float)(r.Width * scale), (float)(r.Height * scale));
                }
                mdc.FillRects(projRects, ArcColor.WithOpacity(tokens.Foreground, 0.22));
            }

            _minimapStaticCache = _text.EndRetained();
            _minimapCacheW = bounds.Width;
            _minimapCacheH = bounds.Height;
            _minimapCacheSurface = tokens.SurfaceRaised;
            _minimapCacheFg = tokens.Foreground;
            _minimapCacheLayout = lay;
        }
        dc.DrawDisplayList(_minimapStaticCache);

        // Live viewport rectangle
        var vis = _camera.VisibleWorldRect;
        float vx = (float)(Math.Clamp(vis.Left, cb.Left - 30, cb.Right) * scale + ox);
        float vy = (float)(Math.Clamp(vis.Top, cb.Top - 30, cb.Bottom) * scale + oy);
        float vx2 = (float)(Math.Clamp(vis.Right, cb.Left, cb.Right + 30) * scale + ox);
        float vy2 = (float)(Math.Clamp(vis.Bottom, cb.Top, cb.Bottom + 30) * scale + oy);
        var vpRect = new Rect(vx, vy, MathF.Max(8f, vx2 - vx), MathF.Max(6f, vy2 - vy));
        dc.FillRoundRect(new RoundRect(vpRect, 2f), ArcColor.WithOpacity(tokens.Accent, 0.16));
        dc.StrokeRoundRect(new RoundRect(vpRect, 2f), tokens.Accent, ShowpieceCanvasText.Stroke14);
    }

    // ---- Input & Hit-testing ----

    private int HitTestBox(Point local)
    {
        if (_layout is null) return -1;
        var world = _camera.ScreenToWorld(ShowpiecePoint.FromPoint(local));
        double zoom = _camera.Zoom;

        // Deepest visible level first
        if (zoom >= SemanticZoomLod.ProjectZoom * 0.75)
        {
            for (int ki = _layout.FirstTask; ki < _layout.Boxes.Length; ki++)
                if (_layout.Boxes[ki].Rect.Contains(world)) return ki;
        }
        if (zoom >= SemanticZoomLod.TeamZoom * 0.9)
        {
            for (int pi = _layout.FirstProject; pi < _layout.FirstTask; pi++)
                if (_layout.Boxes[pi].Rect.Contains(world)) return pi;
        }
        for (int t = 0; t < _layout.TeamCount; t++)
            if (_layout.Boxes[t].Rect.Contains(world)) return t;
        return -1;
    }

    private Point ToLocal(Element? el, Point clientPos)
    {
        if (el is null) return clientPos;
        var r = el.GetBoundingClientRect();
        return new Point(clientPos.X - r.Left, clientPos.Y - r.Top);
    }

    private void OnStagePointerDown(PointerEvent e)
    {
        if (_tour.IsPlaying) { _tour.Stop(); _tourRunning.Value = false; }
        _dragging = true;
        _dragMoved = false;
        _downPos = e.Position;
        _lastPos = e.Position;
        _velX = 0;
        _velY = 0;
        _lastMoveUtc = DateTime.UtcNow;
        _camera.BeginPan();
        _stageRef.Current?.Focus();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        var local = ToLocal(_stageRef.Current, e.Position);
        if (_dragging)
        {
            double dx = e.Position.X - _lastPos.X;
            double dy = e.Position.Y - _lastPos.Y;
            if (!_dragMoved && ShowpieceHelpers.Hypot(e.Position.X - _downPos.X, e.Position.Y - _downPos.Y) > 5.0)
                _dragMoved = true;

            var now = DateTime.UtcNow;
            double dt = Math.Max(0.004, (now - _lastMoveUtc).TotalSeconds);
            _lastMoveUtc = now;
            _lastPos = e.Position;
            if (_dragMoved)
            {
                _velX = _velX * 0.4 + (dx / dt) * 0.6;
                _velY = _velY * 0.4 + (dy / dt) * 0.6;
                _camera.PanBy(new ShowpieceVector(dx, dy));
                InvalidateSurfaces();
            }
            return;
        }

        SetHoveredBox(HitTestBox(local));
    }

    private void OnStagePointerLeave(PointerEvent e) => SetHoveredBox(-1);

    private void SetHoveredBox(int hit)
    {
        if (hit == _hoveredBox) return;
        _hoveredBox = hit;
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (!_dragging) return;
        _dragging = false;
        if (_dragMoved)
        {
            _camera.MotionLevel = EffectiveMotionLevel;
            _camera.EndPan(new ShowpieceVector(_velX, _velY));
            StartOrInvalidate();
            return;
        }

        var local = ToLocal(_stageRef.Current, e.Position);

        // First check interactive checklist items when zoomed in on a task!
        foreach (var (rect, taskIdx, checkIdx) in _checklistHits)
        {
            if (rect.Contains(local))
            {
                var task = _layout!.Tasks[taskIdx];
                task.Checklist[checkIdx].Done = !task.Checklist[checkIdx].Done;
                RefreshAllTeamCaches();
                _checklistRevision.Value = _checklistRevision.Peek() + 1;
                InvalidateSurfaces();
                return;
            }
        }

        int hit = HitTestBox(local);
        if (hit >= 0) FlyToBox(hit);
        else FitAll();
    }

    private void OnStageWheel(WheelEvent e)
    {
        if (_tour.IsPlaying) { _tour.Stop(); _tourRunning.Value = false; }
        e.PreventDefault();
        var local = ToLocal(_stageRef.Current, e.Position);
        bool ctrl = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        double sens = ctrl ? ShowpieceWheel.PinchSensitivity : ShowpieceWheel.WheelSensitivity;
        _camera.MotionLevel = EffectiveMotionLevel;
        _camera.ZoomBy(ShowpieceWheel.ZoomFactorFromWebDelta(e.DeltaY, sens), ShowpiecePoint.FromPoint(local));
        _zoomReadout.Value = _camera.TargetZoom;
        StartOrInvalidate();
    }

    private void OnStageKeyDown(KeyEvent e)
    {
        switch (e.Key)
        {
            case "+": case "=": ZoomStep(1.5); e.PreventDefault(); break;
            case "-": case "_": ZoomStep(1.0 / 1.5); e.PreventDefault(); break;
            case "0": case "Home": FitAll(); e.PreventDefault(); break;
            case "Escape":
                if (_tour.IsPlaying) ToggleTour();
                else if (_focusedBox.Peek() >= 0 && _layout is not null)
                {
                    int parent = _layout.Boxes[_focusedBox.Peek()].Parent;
                    if (parent >= 0) FlyToBox(parent);
                    else FitAll();
                }
                else FitAll();
                e.PreventDefault();
                break;
        }
    }

    private void OnMinimapPointerDown(PointerEvent e)
    {
        _minimapDragging = true;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        JumpToMinimapPoint(ToLocal(_minimapRef.Current, e.Position));
    }

    private void OnMinimapPointerMove(PointerEvent e)
    {
        if (_minimapDragging) JumpToMinimapPoint(ToLocal(_minimapRef.Current, e.Position));
    }

    private void OnMinimapPointerUp(PointerEvent e)
    {
        _minimapDragging = false;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
    }

    private void JumpToMinimapPoint(Point pt)
    {
        if (_layout is null || _minimapBounds.Width <= 1) return;
        if (_tour.IsPlaying) { _tour.Stop(); _tourRunning.Value = false; }
        var cb = _layout.ContentBounds;
        const float pad = 6f;
        double scale = Math.Min((_minimapBounds.Width - pad * 2) / Math.Max(1, cb.Width), (_minimapBounds.Height - pad * 2) / Math.Max(1, cb.Height));
        double ox = (_minimapBounds.Width - cb.Width * scale) * 0.5 - cb.Left * scale;
        double oy = (_minimapBounds.Height - cb.Height * scale) * 0.5 - cb.Top * scale;
        double wx = (pt.X - ox) / Math.Max(1e-6, scale);
        double wy = (pt.Y - oy) / Math.Max(1e-6, scale);
        _camera.JumpTo(new ShowpiecePoint(wx, wy), _camera.Zoom);
        InvalidateSurfaces();
    }

    // ---- Build ----

    protected override Node Build()
    {
        BuildCount++;
        EnsureRuntime();
        EnsureLayout();
        var lay = _layout!;
        int focused = _focusedBox.Value;
        bool tourPlaying = _tourRunning.Value;
        _ = _checklistRevision.Value;

        // Breadcrumb bar
        var crumbs = new NodeList
        {
            MakeCrumb(Title, focused < 0, FitAll)
        };
        if (focused >= 0 && focused < lay.Boxes.Length)
        {
            var chain = new List<int>();
            int cur = focused;
            while (cur >= 0) { chain.Add(cur); cur = lay.Boxes[cur].Parent; }
            chain.Reverse();
            foreach (int idx in chain)
            {
                int cIdx = idx;
                var b = lay.Boxes[idx];
                string label = b.Kind switch
                {
                    SemanticZoomNodeKind.Team => lay.Teams[b.EntityIndex].Name,
                    SemanticZoomNodeKind.Project => lay.Projects[b.EntityIndex].Name,
                    _ => lay.Tasks[b.EntityIndex].Title,
                };
                crumbs.Add(new UIText("›") { Class = "text-xs text-muted" });
                crumbs.Add(MakeCrumb(label, idx == focused, () => FlyToBox(cIdx)));
            }
        }

        _stagePaintDelegate ??= PaintStage;
        _minimapPaintDelegate ??= PaintMinimap;

        var stageSurface = new DrawingSurface(_stagePaintDelegate)
        {
            Ref = _stageRef,
            ClipToBounds = true,
            Class = "w-full h-full block cursor-grab active:cursor-grabbing select-none outline-none",
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerLeave = OnStagePointerLeave,
            OnWheel = OnStageWheel,
            OnKeyDown = OnStageKeyDown,
        };
        stageSurface.Attributes["tabindex"] = "0";

        var minimapSurface = new DrawingSurface(_minimapPaintDelegate)
        {
            Ref = _minimapRef,
            ClipToBounds = true,
            Class = "w-[148px] h-[92px] block cursor-pointer select-none",
            OnPointerDown = OnMinimapPointerDown,
            OnPointerMove = OnMinimapPointerMove,
            OnPointerUp = OnMinimapPointerUp,
            OnPointerCancel = OnMinimapPointerUp,
        };

        var tourBtn = new UIButton
        {
            Class = tourPlaying
                ? "inline-flex items-center gap-1.5 h-8 px-3 rounded-[10px] border border-accent/40 bg-accent text-xs font-medium text-accent-foreground shadow-sm cursor-pointer"
                : "inline-flex items-center gap-1.5 h-8 px-3 rounded-[10px] border border-border bg-surface/95 text-xs font-medium text-foreground hover:bg-surface-muted shadow-sm cursor-pointer",
            OnClick = _ => ToggleTour(),
            Children = [new UIText(tourPlaying ? "■ Stop tour" : "▶ Guided tour")],
        };
        tourBtn.Attributes["type"] = "button";

        var zoomLabel = UIText.Bind(() => ShowpieceFormat.ZoomReadout(_zoomReadout.Value));
        zoomLabel.Class = "text-xs text-secondary tabular-nums px-1.5 min-w-[40px] text-center";
        var zoomBar = new Div
        {
            Class = "absolute bottom-3 right-3 inline-flex items-center gap-1 rounded-[10px] border border-border bg-surface/95 px-1.5 py-1 shadow-sm",
            Children =
            [
                MakeZoomBtn("−", () => ZoomStep(1.0 / 1.6)),
                zoomLabel,
                MakeZoomBtn("+", () => ZoomStep(1.6)),
                MakeZoomBtn("Fit", FitAll),
            ],
        };

        var stageBox = new Div
        {
            Class = CompactLayout
                ? "relative w-full h-[360px] rounded-xl border border-border overflow-hidden bg-surface"
                : SidePanel
                    ? "relative flex-1 min-w-0 h-[480px] rounded-xl border border-border overflow-hidden bg-surface"
                    : "relative w-full h-[480px] rounded-xl border border-border overflow-hidden bg-surface",
            Children =
            [
                stageSurface,
                // Top-left floating breadcrumb bar
                new Div
                {
                    Class = "absolute top-3 left-3 flex flex-wrap items-center gap-1.5 rounded-[10px] border border-border bg-surface/95 px-2.5 py-1.5 shadow-sm max-w-[70%]",
                    Children = crumbs,
                },
                // Top-right guided tour button
                new Div { Class = "absolute top-3 right-3", Children = [tourBtn] },
                // Bottom-left minimap
                new Div { Class = "absolute bottom-3 left-3 shadow-sm rounded-lg overflow-hidden", Children = [minimapSurface] },
                // Bottom-right zoom controls
                zoomBar,
            ],
        };

        var bodyChildren = new NodeList { stageBox };
        if (SidePanel && !CompactLayout)
        {
            bodyChildren.Add(BuildSidePanel(lay, focused));
        }

        var root = new Div
        {
            Class = BlockParts.Cn("rounded-2xl border border-border bg-surface p-5 flex flex-col gap-4", Class),
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(Title) { Class = "text-[16px] leading-[18px] font-medium tracking-tight text-foreground" },
                        new UIText(Subtitle) { Class = "text-[13px] leading-[18px] text-secondary" },
                    ],
                },
                new Div
                {
                    Class = SidePanel && !CompactLayout ? "flex flex-row gap-4 items-stretch" : "flex flex-col gap-3",
                    Children = bodyChildren,
                },
            ],
        };
        root.Attributes["data-slot"] = "arc-block-semantic-zoom";
        root.Children.Add(new BlockAnnouncer { Message = _announcement.Value });
        ShowpieceHelpers.ApplyRest(root, Rest);
        return root;
    }

    private Node BuildSidePanel(SemanticZoomLayoutEngine lay, int focused)
    {
        var items = new NodeList();
        if (focused < 0 || focused >= lay.Boxes.Length)
        {
            items.Add(new UIText($"{lay.TeamCount} teams · {lay.ProjectCount} projects · {lay.TaskCount} tasks") { Class = "text-xs text-muted mb-2" });
            for (int t = 0; t < lay.TeamCount; t++)
            {
                int ct = t;
                var team = lay.Teams[t];
                items.Add(MakeSideRow(team.Name, $"{team.ProgressPct}%", () => FlyToBox(ct)));
            }
        }
        else
        {
            var b = lay.Boxes[focused];
            if (b.Kind == SemanticZoomNodeKind.Team)
            {
                var team = lay.Teams[b.EntityIndex];
                items.Add(new UIText(team.Name) { Class = "text-sm font-semibold text-foreground" });
                items.Add(new UIText(team.Description) { Class = "text-xs text-secondary mb-2" });
                for (int i = 0; i < b.ChildCount; i++)
                {
                    int cp = b.FirstChild + i;
                    var p = lay.Projects[lay.Boxes[cp].EntityIndex];
                    items.Add(MakeSideRow(p.Name, $"{p.ProgressPct}%", () => FlyToBox(cp)));
                }
            }
            else if (b.Kind == SemanticZoomNodeKind.Project)
            {
                var p = lay.Projects[b.EntityIndex];
                items.Add(new UIText(p.Name) { Class = "text-sm font-semibold text-foreground" });
                items.Add(new UIText($"{p.Health} · Lead {p.Owner} · {p.ProgressPct}%") { Class = "text-xs text-secondary mb-2" });
                for (int i = 0; i < b.ChildCount; i++)
                {
                    int ck = b.FirstChild + i;
                    var tk = lay.Tasks[lay.Boxes[ck].EntityIndex];
                    items.Add(MakeSideRow(tk.Title, tk.Status, () => FlyToBox(ck)));
                }
            }
            else
            {
                var tk = lay.Tasks[b.EntityIndex];
                items.Add(new UIText(tk.Title) { Class = "text-sm font-semibold text-foreground" });
                items.Add(new UIText($"{tk.Status} · {tk.Assignee} · {tk.Points} pts") { Class = "text-xs text-secondary mb-2" });
                for (int ci = 0; ci < tk.Checklist.Count; ci++)
                {
                    int cci = ci;
                    var entry = tk.Checklist[ci];
                    var btn = new UIButton
                    {
                        Class = "w-full flex items-center gap-2 px-2 py-1.5 rounded-lg hover:bg-surface-muted text-left text-xs cursor-pointer",
                        OnClick = _ =>
                        {
                            entry.Done = !entry.Done;
                            RefreshAllTeamCaches();
                            _checklistRevision.Value = _checklistRevision.Peek() + 1;
                            InvalidateSurfaces();
                        },
                        Children =
                        [
                            new UIText(entry.Done ? "☑" : "☐") { Class = entry.Done ? "text-success" : "text-muted" },
                            new UIText(entry.Text) { Class = entry.Done ? "text-muted line-through" : "text-foreground" },
                        ],
                    };
                    btn.Attributes["type"] = "button";
                    items.Add(btn);
                }
            }
        }

        return new Div
        {
            Class = "w-[244px] shrink-0 rounded-xl border border-border bg-surface p-3.5 flex flex-col gap-1 overflow-y-auto max-h-[480px]",
            Children = items,
        };
    }

    private static UIButton MakeSideRow(string label, string meta, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "w-full flex items-center justify-between gap-2 px-2 py-1.5 rounded-lg hover:bg-surface-muted text-xs cursor-pointer",
            OnClick = _ => onClick(),
            Children =
            [
                new UIText(label) { Class = "text-foreground truncate" },
                new UIText(meta) { Class = "text-muted tabular-nums shrink-0" },
            ],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static UIButton MakeCrumb(string label, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = active
                ? "text-xs font-medium text-foreground cursor-pointer"
                : "text-xs text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private static UIButton MakeZoomBtn(string text, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center justify-center h-6 min-w-6 px-1.5 rounded-md text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(text)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    public static IReadOnlyList<SemanticTeam> DefaultTeams { get; } = SemanticZoomLayoutEngine.CreateHarborLineTransit();
}
