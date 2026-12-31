using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Official Arc Sankey flow diagram: multi-column barycenter/relaxation layout solver, smooth cubic Bézier
/// gradient ribbons, continuous 60fps drifting particles with text keep-out zones, hover &amp; keyboard
/// upstream+downstream proportional flow tracing with progressive accent pour, spring entrance &amp; dataset
/// morphing, responsive upright stacking below 420 px, floating tabular tooltip, and Reduced/Off motion
/// compliance — rendered natively on AwAUI's <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class SankeyFlow : Component
{
    /// <summary>Below this logical width the chart stacks columns as top-to-bottom rows.</summary>
    public const double UprightBelow = 420.0;

    /// <summary>Maximum drifting particles carried by any single ribbon.</summary>
    public const int MaxParticlesPerRibbon = 34;

    private const double UprightRowSpacing = 112.0;
    private const double UprightBeneath = 40.0;
    private const double TipGap = 14.0;
    private const double TapSlop = 10.0;
    private const int MaxSpokenDestinations = 5;
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    // Discrete states (only mutate on explicit particle toggle click or crossing the 420px upright breakpoint)
    private State<bool> _particlesEnabled = new(true);
    private readonly State<bool> _uprightState = new(false);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly SankeyFlowRenderer _renderer = new();
    private readonly List<SankeyNodeDrawItem> _nodeItems = [];
    private readonly List<SankeyLinkDrawItem> _linkItems = [];
    private readonly List<SankeyTooltipRow> _tooltipRows = [];
    private readonly List<string> _tooltipLines = [];

    // Zero-DOM-rebuild animation & interaction state
    private SankeyScalarSpring _progress = new(1.0);
    private SankeyEaseTween _dim = new(0.0);
    private SankeyScalarSpring _pour = new(1.0);
    private SankeyEaseTween _tooltipPresence = new(0.0);
    private SankeyPointSpring _tooltipPosition;
    private bool _tooltipOpen;
    private Size _tooltipSize;
    private Rect _tooltipRect;
    private string? _tipSignature;

    private SankeyFlowModel _model = SankeyFlowModel.Build(null, null);
    private SankeyFlowPlacement? _placement;
    private Rect _surfaceBox = new(0f, 0f, 560f, 340f);
    private float _placedWidth;
    private float _placedHeight;
    private bool _placedUpright;
    private TextEngine? _lastTextEngine;

    // Input & trace state (plain fields — zero State<T> mutations on hover/key navigation)
    private SankeyTraceTarget? _pointerTarget;
    private Point? _pointerAt;
    private int _keyNode = -1;
    private bool _isFocused;
    private bool _focusVisible;
    private SankeyTraceTarget? _traced;
    private SankeyFlowTrace? _trace;
    private Point _pressedAt;
    private bool _hasPressed;

    // Lifecycle, morphing & prop change detection
    private bool _hasInitialModel;
    private bool _particlesInitialized;
    private bool _lastPropParticles;
    private bool? _lastPropIsParticlesEnabled;
    private IReadOnlyList<SankeyNode>? _lastNodesRef;
    private IReadOnlyList<SankeyLink>? _lastLinksRef;
    private int _lastDataFingerprint;
    private bool _morphing;
    private bool _entrance;
    private int _poseStamp;
    private int _traceStamp;
    private double _maxStagger;
    private double _staggerStep;
    private double _particleClock;
    private int _buildCount;

    // UIClock-driven animation loop
    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private bool _inTick;
    private bool _tickKeepRequested;
    private Action? _onTickDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;
    private Func<double, string>? _formatValueDelegate;

    // ---- public API (backwards-compatible + official TKCode.Arc properties) ------------------------------------

    /// <summary>Optional visible title rendered above the diagram.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle/description rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible chart name for assistive technology (falls back to <see cref="Title"/> or "Flow chart").</summary>
    public string? Label { get; set; }

    /// <summary>Stage names drawn above each column (or above each row in upright layout).</summary>
    public IReadOnlyList<string>? Columns { get; set; }

    /// <summary>Text appended after each value, such as <c>" trials"</c>, <c>" kWh"</c>, or <c>"k"</c>.</summary>
    public string? Unit { get; set; }

    /// <summary>Names the whole in share readouts: e.g. <c>"42% of all trials"</c> (default <c>"the total"</c>).</summary>
    public string TotalLabel { get; set; } = "the total";

    /// <summary>Optional custom value formatter (default: en-US grouped, max one decimal, then <see cref="Unit"/>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Stage nodes; unknown link ends automatically create implicit nodes named after their id.</summary>
    public IReadOnlyList<SankeyNode>? Nodes { get; set; } = Array.Empty<SankeyNode>();

    /// <summary>Directed weighted flows between nodes.</summary>
    public IReadOnlyList<SankeyLink>? Links { get; set; } = Array.Empty<SankeyLink>();

    /// <summary>Plot height in logical pixels (default 340). Overridden by <see cref="PlotHeight"/> when set.</summary>
    public float Height { get; set; } = 340f;

    /// <summary>Official Arc alias for <see cref="Height"/> (plot height in logical pixels).</summary>
    public double? PlotHeight { get; set; }

    /// <summary>Whether particles drift along the ribbons (default true). Overridden by <see cref="IsParticlesEnabled"/> when set.</summary>
    public bool Particles { get; set; } = true;

    /// <summary>Official Arc alias for <see cref="Particles"/>. Reduced/Off motion never draws particles.</summary>
    public bool? IsParticlesEnabled { get; set; }

    /// <summary>Shows the switch that toggles drifting particles (default true). Overridden by <see cref="IsParticleToggleVisible"/> when set.</summary>
    public bool ShowParticleToggle { get; set; } = true;

    /// <summary>Official Arc alias for <see cref="ShowParticleToggle"/>. Reduced/Off motion hides the switch.</summary>
    public bool? IsParticleToggleVisible { get; set; }

    /// <summary>Label text of the particle toggle switch (default <c>"Particles"</c>).</summary>
    public string ParticleToggleLabel { get; set; } = "Particles";

    /// <summary>Shows the floating tabular tooltip when tracing nodes or ribbons (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Shows a compact node legend strip below the flow diagram (default false).</summary>
    public bool ShowLegend { get; set; }

    /// <summary>Message centered when there are no positive flows (default <c>"No flows yet"</c>).</summary>
    public string EmptyLabel { get; set; } = "No flows yet";

    /// <summary>Thickness of a node bar along the flow in logical pixels (default 12).</summary>
    public double NodeThickness { get; set; } = 12.0;

    /// <summary>Space between neighbouring nodes in a column in logical pixels (default 14).</summary>
    public double NodeGap { get; set; } = 14.0;

    /// <summary>Corner radius of a node bar in logical pixels (default 3).</summary>
    public double NodeRadius { get; set; } = 3.0;

    /// <summary>Radius of each drifting particle in logical pixels (default 1.75).</summary>
    public double ParticleRadius { get; set; } = 1.75;

    /// <summary>Gap between headers/plot and plot/toggle in logical pixels (default 10).</summary>
    public double FigureGap { get; set; } = 10.0;

    /// <summary>When true, omits the outer card border/background/shadow so the diagram embeds cleanly inside custom layouts.</summary>
    public bool Frameless { get; set; }

    /// <summary>Raised when a node is clicked or activated via keyboard Enter/Space.</summary>
    public Action<SankeyNode>? OnNodeClick { get; set; }

    /// <summary>Raised when particle flow is toggled on or off.</summary>
    public Action<SankeyFlowParticlesChangedEventArgs>? ParticlesChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- public inspection & imperative API --------------------------------------------------------------------

    public int BuildCount => _buildCount;
    public SankeyFlowModel Model => _model;
    public SankeyFlowPlacement? Placement => _placement;
    public bool IsUpright => _placedUpright;
    public bool IsMorphing => _morphing;
    public bool IsMotionRunning => _loopTimer is not null;
    public bool IsDrawingParticles => CurrentParticlesEnabled && !_model.IsEmpty && IsFullMotion;
    public bool IsToggleShown => EffectiveShowParticleToggle && !_model.IsEmpty && IsFullMotion;
    public bool CurrentParticlesEnabled => _particlesInitialized ? _particlesEnabled.Peek() : (IsParticlesEnabled ?? Particles);
    public SankeyTraceTarget? Traced => _traced;
    public SankeyFlowTrace? ActiveTrace => _traced is null ? null : _trace;
    public int KeyNode => _keyNode;
    public double DimValue => _dim.Value;
    public double PourValue => _pour.Value;
    public double ProgressValue => _progress.Value;
    public bool IsTooltipOpen => _tooltipOpen;
    public double TooltipPresence => _tooltipPresence.Value;
    public IReadOnlyList<string> TooltipLines => _tooltipLines;
    public Rect TooltipRect => _tooltipRect;
    public int ParticleKeepOutCount => _renderer.ParticleKeepOutCount;
    public double ParticleClock => _particleClock;

    /// <summary>Current drawn pose of node <paramref name="index"/>.</summary>
    public SankeyNodePose DrawnNodePose(int index)
        => index >= 0 && index < _nodeItems.Count ? _nodeItems[index].Drawn : default;

    /// <summary>Current drawn pose of link <paramref name="index"/>.</summary>
    public SankeyLinkPose DrawnLinkPose(int index)
        => index >= 0 && index < _linkItems.Count ? _linkItems[index].Drawn : default;

    /// <summary>Center point of node <paramref name="index"/> in surface-local coordinates.</summary>
    public Point NodeCenterPoint(int index)
    {
        if (index < 0 || index >= _nodeItems.Count)
        {
            return default;
        }
        var p = _nodeItems[index].Drawn;
        return SankeyFlowRenderer.At(_placedUpright, p.Main + p.Thickness * 0.5, p.CrossCenter);
    }

    /// <summary>Midpoint of link <paramref name="index"/> in surface-local coordinates.</summary>
    public Point LinkMidpoint(int index)
    {
        if (index < 0 || index >= _linkItems.Count)
        {
            return default;
        }
        var p = _linkItems[index].Drawn;
        return SankeyFlowRenderer.At(_placedUpright, p.MainAt(0.5), p.CrossAt(0.5));
    }

    /// <summary>Planned particle count of link <paramref name="index"/>.</summary>
    public int ParticleCountOf(int index)
        => index >= 0 && index < _linkItems.Count ? _linkItems[index].Particles : 0;

    /// <summary>Triggers the column-staggered entrance spring sweep from collapsed nodes &amp; ribbons.</summary>
    public void PlayEntrance(bool animate = true)
    {
        if (_model.IsEmpty || _nodeItems.Count == 0)
        {
            return;
        }
        Play(entrance: true, allowAnimate: animate);
    }

    /// <summary>Alias for <see cref="PlayEntrance"/>.</summary>
    public void PlayReveal(bool animate = true) => PlayEntrance(animate);

    /// <summary>Programmatically toggles drifting particles and notifies <see cref="ParticlesChanged"/>.</summary>
    public void SetParticlesEnabled(bool enabled)
    {
        _particlesInitialized = true;
        if (_particlesEnabled.Peek() == enabled)
        {
            return;
        }
        _particlesEnabled.Value = enabled;
        SyncLoop();
        InvalidateSurfacePaint();
        ParticlesChanged?.Invoke(new SankeyFlowParticlesChangedEventArgs(enabled));
    }

    /// <summary>The spoken reading of what is traced, or null at rest.</summary>
    public string? Reading => _traced switch
    {
        { Node: >= 0 } target when target.Node < _model.Nodes.Count => DescribeNode(target.Node),
        { Link: >= 0 } target when target.Link < _model.Links.Count => DescribeLink(target.Link),
        _ => null,
    };

    /// <summary>Accessible summary: total flow and every node's value &amp; share, or the empty label.</summary>
    public string Summary
    {
        get
        {
            string name = EffectiveLabel;
            if (_model.IsEmpty)
            {
                return $"{name}. {EmptyLabel}.";
            }
            var nodes = string.Join("; ", _model.Nodes.Take(24).Select(n => $"{n.Label} {Format(n.Value)}, {ShareOf(n.Value)}"));
            return $"{name}. {_model.Nodes.Count} nodes and {_model.Links.Count} flows, {Format(_model.Total)} in all. {nodes}.";
        }
    }

    /// <summary>The spoken reading of a node: value, share, and top outgoing destinations.</summary>
    public string DescribeNode(int index)
    {
        var node = _model.Nodes[index];
        var sb = new StringBuilder();
        sb.Append(node.Label).Append(": ").Append(Format(node.Value)).Append(", ").Append(ShareOf(node.Value)).Append(" of ").Append(TotalLabel);
        if (node.OutLinks.Count == 0)
        {
            return sb.Append(", no further destinations").ToString();
        }
        sb.Append(", flows to ");
        int spoken = 0;
        foreach (int l in node.OutLinks.OrderByDescending(l => _model.Links[l].Value).ThenBy(l => l))
        {
            if (spoken == MaxSpokenDestinations)
            {
                sb.Append(", and ").Append(node.OutLinks.Count - spoken).Append(" more");
                break;
            }
            if (spoken > 0)
            {
                sb.Append(", ");
            }
            sb.Append(_model.Nodes[_model.Links[l].Target].Label).Append(' ').Append(Format(_model.Links[l].Value));
            spoken++;
        }
        return sb.ToString();
    }

    /// <summary>The spoken reading of a ribbon: source, target, value, and share.</summary>
    public string DescribeLink(int index)
    {
        var link = _model.Links[index];
        return $"{_model.Nodes[link.Source].Label} to {_model.Nodes[link.Target].Label}: {Format(link.Value)}, {ShareOf(link.Value)} of {TotalLabel}";
    }

    /// <summary>Hit-tests a surface-local point; a node bar wins over a ribbon, and the thinnest ribbon wins over thicker ones.</summary>
    public SankeyTraceTarget? Pick(Point point)
    {
        if (_model.IsEmpty || _placement is null || _nodeItems.Count < _model.Nodes.Count)
        {
            return null;
        }
        double main = _placedUpright ? point.Y : point.X;
        double cross = _placedUpright ? point.X : point.Y;

        for (int i = 0; i < _model.Nodes.Count; i++)
        {
            var pose = _nodeItems[i].Drawn;
            double slack = Math.Max(0.0, (8.0 - pose.Extent) * 0.5);
            if (main >= pose.Main - 4.0
                && main <= pose.Main + pose.Thickness + 4.0
                && cross >= pose.Cross - slack
                && cross <= pose.Cross + pose.Extent + slack)
            {
                return new SankeyTraceTarget(i, -1);
            }
        }

        int best = -1;
        double bestThick = double.PositiveInfinity;
        int linkCount = Math.Min(_model.Links.Count, _linkItems.Count);
        for (int i = 0; i < linkCount; i++)
        {
            var pose = _linkItems[i].Drawn;
            if (pose.Thick < bestThick && OnRibbon(pose, main, cross))
            {
                best = i;
                bestThick = pose.Thick;
            }
        }
        return best >= 0 ? new SankeyTraceTarget(-1, best) : null;
    }

    /// <summary>Touch tap: traces what is under <paramref name="point"/>; tapping the same target or empty space clears it.</summary>
    public void Tap(Point point)
    {
        var target = Pick(point);
        SetPointerTarget(target == _pointerTarget ? null : target, point);
    }

    // ---- lifecycle & Build -------------------------------------------------------------------------------------

    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label : (!string.IsNullOrEmpty(Title) ? Title : "Flow chart");
    private double EffectivePlotHeight => Math.Max(120.0, PlotHeight ?? Height);
    private bool EffectiveShowParticleToggle => IsParticleToggleVisible ?? ShowParticleToggle;
    private bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
    private bool CanAnimate => IsMounted && Root?.Clock is not null && IsFullMotion;

    private double HeaderHeight(ArcDesignTokens tokens)
        => Columns is { Count: > 0 } ? Math.Ceiling(Math.Max(10.0, tokens.TypeXS) * 1.5) : 0.0;

    private double PlotExtent(bool upright)
        => upright ? Math.Max(EffectivePlotHeight, Math.Max(1, _model.ColumnCount) * UprightRowSpacing) : EffectivePlotHeight;

    private double SurfaceHeightFor(ArcDesignTokens tokens, bool upright)
    {
        if (_model.IsEmpty)
        {
            return EffectivePlotHeight;
        }
        double header = HeaderHeight(tokens);
        return upright ? PlotExtent(true) : (header > 0.0 ? header + FigureGap : 0.0) + EffectivePlotHeight;
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _paintDelegate = null;
        _boxChangedDelegate = null;
        _hasPressed = false;
        _pointerTarget = null;
        _pointerAt = null;
        _keyNode = -1;
        _traced = null;
        _trace = null;
        _isFocused = false;
        _focusVisible = false;
        _lastTextEngine = null;
        _renderer.ReleaseCaches();
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;

        // Sync controlled/uncontrolled particles flag
        bool propParticles = IsParticlesEnabled ?? Particles;
        if (!_particlesInitialized)
        {
            _particlesInitialized = true;
            _lastPropParticles = Particles;
            _lastPropIsParticlesEnabled = IsParticlesEnabled;
            _particlesEnabled = new(propParticles);
        }
        else if (_lastPropIsParticlesEnabled != IsParticlesEnabled || _lastPropParticles != Particles)
        {
            _lastPropIsParticlesEnabled = IsParticlesEnabled;
            _lastPropParticles = Particles;
            if (_particlesEnabled.Peek() != propParticles)
            {
                _particlesEnabled = new(propParticles);
            }
        }

        // Subscribe to discrete state changes only (toggle click + upright layout switch)
        bool particlesOn = _particlesEnabled.Value;
        bool upright = _uprightState.Value;

        SyncModelIfNeeded(tokens);

        double surfaceH = SurfaceHeightFor(tokens, upright);
        float targetW = _surfaceBox.Width > 1f ? _surfaceBox.Width : 560f;
        EnsurePlacement(new Size(targetW, (float)surfaceH), tokens, dataChanged: false);

        if (!fullMotion && _morphing)
        {
            FinishMorph();
        }
        SyncTooltip(tokens);

        UseEffect(() =>
        {
            SyncLoop();
            return null;
        }, particlesOn, fullMotion, _model.Links.Count);

        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Height = (float)surfaceH,
            ClipToBounds = false,
            TabIndex = _model.IsEmpty ? null : 0,
            OnContentBoxChanged = _boxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "height: {0:0.##}px;", surfaceH),
            Class = "block w-full select-none outline-none cursor-pointer",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerLeave = OnSurfacePointerLeave,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-sankey-surface";
        surface.Attributes["role"] = "img";
        surface.Attributes["aria-label"] = Reading ?? EffectiveLabel;

        // Backwards-compatible pointer-events-none semantic node anchors so slot queries & MoveTo(nodeSlot)
        // hit the exact rendered node bars on the DrawingSurface with ZERO per-frame DOM rebuilds.
        var stageChildren = new NodeList(_model.Nodes.Count + 1) { surface };
        if (!_model.IsEmpty && _placement is not null && targetW > 1f && surfaceH > 1.0)
        {
            for (int i = 0; i < _model.Nodes.Count; i++)
            {
                var node = _model.Nodes[i];
                var rect = SankeyFlowRenderer.RectOf(upright, _placement.Nodes[i]);
                double leftPct = Math.Clamp(rect.X / targetW * 100.0, 0.0, 100.0);
                double topPct = Math.Clamp(rect.Y / surfaceH * 100.0, 0.0, 100.0);
                double wPct = Math.Clamp(Math.Max(rect.Width, 8f) / targetW * 100.0, 0.5, 100.0);
                double hPct = Math.Clamp(Math.Max(rect.Height, 8f) / surfaceH * 100.0, 0.5, 100.0);

                var anchor = new Span
                {
                    Key = node.Id,
                    Class = "pointer-events-none absolute block",
                    Style = FormattableString.Invariant($"left: {leftPct:0.##}%; top: {topPct:0.##}%; width: {wPct:0.##}%; height: {hPct:0.##}%;"),
                };
                anchor.Attributes["data-slot"] = "arc-sankey-node";
                anchor.Attributes["data-node-id"] = node.Id;
                anchor.Attributes["aria-label"] = DescribeNode(i);
                stageChildren.Add(anchor);
            }
        }

        var stage = new Div
        {
            Class = "relative w-full",
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-sankey-stage";

        var rootChildren = new NodeList(3);

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-3" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-secondary" });
            }
            rootChildren.Add(header);
        }

        rootChildren.Add(stage);

        if (ShowLegend && !_model.IsEmpty)
        {
            var legItems = new NodeList(_model.Nodes.Count);
            for (int i = 0; i < _model.Nodes.Count; i++)
            {
                var n = _model.Nodes[i];
                Color col = n.ExplicitColor ?? AdvChartParts.SeriesColor(tokens, n.Column);
                var dot = new Span
                {
                    Class = "size-2.5 rounded-[3px] shrink-0",
                    Style = $"background-color: {AdvChartExport.ToHex(col)};",
                };
                dot.Attributes["aria-hidden"] = "true";
                legItems.Add(new Div
                {
                    Class = "inline-flex items-center gap-1.5 text-xs text-secondary",
                    Children = [dot, new UIText(n.Label)],
                });
            }
            var legend = new Div
            {
                Class = "mt-2 flex flex-wrap items-center gap-x-4 gap-y-1",
                Children = legItems,
            };
            legend.Attributes["data-slot"] = "arc-sankey-legend";
            rootChildren.Add(legend);
        }

        // Particle switch (right-aligned under the plot, hidden automatically when empty or in Reduced/Off motion)
        if (EffectiveShowParticleToggle && !_model.IsEmpty && fullMotion)
        {
            var sw = new Switch
            {
                Checked = particlesOn,
                Label = ParticleToggleLabel,
                CheckedChanged = next => SetParticlesEnabled(next),
            };
            var toggleRow = new Div
            {
                Class = "flex w-full items-center justify-end",
                Style = string.Format(CultureInfo.InvariantCulture, "margin-top: {0:0.##}px;", FigureGap),
                Children = [sw],
            };
            toggleRow.Attributes["data-slot"] = "arc-sankey-flow-toggle";
            rootChildren.Add(toggleRow);
        }

        var rootDiv = new Div { Children = rootChildren };
        rootDiv.Attributes["data-empty"] = _model.IsEmpty ? "true" : "false";
        rootDiv.Attributes["data-upright"] = upright ? "true" : "false";
        rootDiv.Attributes["data-particles"] = (particlesOn && fullMotion) ? "true" : "false";

        string defaultClasses = Frameless
            ? "flex w-full flex-col text-foreground"
            : "flex w-full flex-col rounded-panel border border-border bg-surface p-5 shadow-resting text-foreground";

        return AdvChartParts.Style(rootDiv, "arc-sankey-flow", defaultClasses, Class, Rest);
    }

    // ---- model rebuild & layout placement ---------------------------------------------------------------------

    private void SyncModelIfNeeded(ArcDesignTokens tokens)
    {
        int fingerprint = ComputeDataFingerprint(Nodes, Links);
        bool unchanged = _hasInitialModel
            && ReferenceEquals(_lastNodesRef, Nodes)
            && ReferenceEquals(_lastLinksRef, Links)
            && _lastDataFingerprint == fingerprint;
        if (unchanged)
        {
            return;
        }

        _lastNodesRef = Nodes;
        _lastLinksRef = Links;
        _lastDataFingerprint = fingerprint;

        string? keyId = _keyNode >= 0 && _keyNode < _model.Nodes.Count ? _model.Nodes[_keyNode].Id : null;
        _model = SankeyFlowModel.Build(Nodes, Links);
        _placement = null;
        _tipSignature = null;
        _keyNode = keyId is null ? -1 : FindNode(keyId);
        _pointerTarget = null;
        _traced = null;
        _trace = null;
        _dim.Jump(0.0);
        _pour.Jump(1.0);
        _tooltipOpen = false;
        _tooltipPresence.Jump(0.0);
        _traceStamp++;

        bool upright = _surfaceBox.Width > 1f && _surfaceBox.Width < UprightBelow;
        double surfaceH = SurfaceHeightFor(tokens, upright);
        float width = _surfaceBox.Width > 1f ? _surfaceBox.Width : 560f;
        bool shouldAnimate = _hasInitialModel && CanAnimate;
        _hasInitialModel = true;

        EnsurePlacement(new Size(width, (float)surfaceH), tokens, dataChanged: true, allowAnimate: shouldAnimate);
    }

    private static int ComputeDataFingerprint(IReadOnlyList<SankeyNode>? nodes, IReadOnlyList<SankeyLink>? links)
    {
        var hc = new HashCode();
        if (nodes is not null)
        {
            hc.Add(nodes.Count);
            for (int i = 0; i < nodes.Count; i++)
            {
                var n = nodes[i];
                if (n is null) continue;
                hc.Add(n.Id, StringComparer.Ordinal);
                hc.Add(n.Label, StringComparer.Ordinal);
                hc.Add(n.Column);
                hc.Add(n.Color);
            }
        }
        if (links is not null)
        {
            hc.Add(links.Count);
            for (int i = 0; i < links.Count; i++)
            {
                var l = links[i];
                if (l is null) continue;
                hc.Add(l.SourceId, StringComparer.Ordinal);
                hc.Add(l.TargetId, StringComparer.Ordinal);
                hc.Add(l.Value);
            }
        }
        return hc.ToHashCode();
    }

    private int FindNode(string id)
    {
        for (int i = 0; i < _model.Nodes.Count; i++)
        {
            if (string.Equals(_model.Nodes[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private void EnsurePlacement(Size size, ArcDesignTokens tokens, bool dataChanged, bool allowAnimate = false)
    {
        float w = MathF.Max(1f, size.Width);
        float h = MathF.Max(1f, size.Height);
        bool upright = w < UprightBelow;

        if (!dataChanged
            && _placement is not null
            && MathF.Abs(w - _placedWidth) <= 0.25f
            && MathF.Abs(h - _placedHeight) <= 0.25f
            && upright == _placedUpright)
        {
            return;
        }

        _placedWidth = w;
        _placedHeight = h;
        _placedUpright = upright;

        double headerH = HeaderHeight(tokens);
        SankeyFlowLayoutOptions options;
        if (upright)
        {
            double rowHeader = headerH > 0.0 ? headerH + 2.0 : 0.0;
            options = new SankeyFlowLayoutOptions(
                rowHeader,
                PlotExtent(true) - UprightBeneath,
                SankeyFlowRenderer.Inset,
                w - SankeyFlowRenderer.Inset,
                NodeThickness,
                Math.Min(NodeGap, 8.0));
        }
        else
        {
            double top = headerH > 0.0 ? headerH + FigureGap : 0.0;
            options = new SankeyFlowLayoutOptions(
                SankeyFlowRenderer.Inset,
                w - SankeyFlowRenderer.Inset,
                top + SankeyFlowRenderer.Inset,
                top + EffectivePlotHeight - SankeyFlowRenderer.Inset,
                NodeThickness,
                NodeGap);
        }

        _placement = SankeyFlowLayout.Arrange(_model, options);
        Retarget(_placement, dataChanged, allowAnimate);
    }

    private void Retarget(SankeyFlowPlacement placement, bool dataChanged, bool allowAnimate)
    {
        double sum = 0.0;
        for (int i = 0; i < _model.Links.Count; i++)
        {
            sum += _model.Links[i].Value;
        }

        if (dataChanged || _nodeItems.Count < placement.Nodes.Length || _linkItems.Count < placement.Links.Length)
        {
            RebuildItems(placement);
        }
        else
        {
            for (int i = 0; i < placement.Nodes.Length; i++)
            {
                _nodeItems[i].To = placement.Nodes[i];
                if (!_morphing)
                {
                    _nodeItems[i].Drawn = placement.Nodes[i];
                }
            }
            for (int i = 0; i < placement.Links.Length; i++)
            {
                _linkItems[i].To = placement.Links[i];
                if (!_morphing)
                {
                    _linkItems[i].Drawn = placement.Links[i];
                }
            }
        }

        for (int i = 0; i < placement.Links.Length; i++)
        {
            PlanParticles(_linkItems[i], i, _model.Links[i].Value, sum);
        }

        _staggerStep = _model.ColumnCount > 1 ? Math.Min(0.08, 0.4 / _model.ColumnCount) : 0.0;
        _maxStagger = _staggerStep * Math.Max(0, _model.ColumnCount - 1);
        _poseStamp++;

        if (dataChanged)
        {
            if (allowAnimate && !_model.IsEmpty)
            {
                Play(entrance: false, allowAnimate: true);
            }
            else
            {
                FinishMorph();
            }
        }
    }

    private void RebuildItems(SankeyFlowPlacement placement)
    {
        var oldNodes = new Dictionary<string, SankeyNodeDrawItem>(_nodeItems.Count, StringComparer.Ordinal);
        foreach (var item in _nodeItems)
        {
            oldNodes[item.Id] = item;
        }
        var oldLinks = new Dictionary<string, SankeyLinkDrawItem>(_linkItems.Count, StringComparer.Ordinal);
        foreach (var item in _linkItems)
        {
            oldLinks[item.Key] = item;
        }

        _nodeItems.Clear();
        _linkItems.Clear();

        for (int i = 0; i < placement.Nodes.Length; i++)
        {
            var node = _model.Nodes[i];
            var to = placement.Nodes[i];
            var from = oldNodes.Remove(node.Id, out var prev) ? prev.Drawn : CollapsedNode(to);
            _nodeItems.Add(new SankeyNodeDrawItem
            {
                Id = node.Id,
                Label = node.Label,
                Column = node.Column,
                ExplicitColor = node.ExplicitColor,
                From = from,
                To = to,
                Drawn = from,
            });
        }

        for (int i = 0; i < placement.Links.Length; i++)
        {
            var link = _model.Links[i];
            var to = placement.Links[i];
            var from = oldLinks.Remove(link.Key, out var prev) ? prev.Drawn : CollapsedLink(to);
            var srcNode = _model.Nodes[link.Source];
            var dstNode = _model.Nodes[link.Target];
            _linkItems.Add(new SankeyLinkDrawItem
            {
                Key = link.Key,
                SourceColumn = srcNode.Column,
                TargetColumn = dstNode.Column,
                SourceExplicitColor = srcNode.ExplicitColor,
                TargetExplicitColor = dstNode.ExplicitColor,
                From = from,
                To = to,
                Drawn = from,
                Seed = (i * SankeyFlowRenderer.GoldenRatio) % 1.0,
            });
        }

        // Departing ghosts shrink away cleanly during morphing and drop when the spring settles.
        foreach (var ghost in oldNodes.Values)
        {
            ghost.From = ghost.Drawn;
            ghost.To = ghost.Drawn;
            ghost.To.Cross += ghost.Drawn.Extent * 0.5;
            ghost.To.Extent = 0.0;
            _nodeItems.Add(ghost);
        }
        foreach (var ghost in oldLinks.Values)
        {
            ghost.From = ghost.Drawn;
            ghost.To = ghost.Drawn;
            ghost.To.Thick = 0.0;
            ghost.Particles = 0;
            ghost.FillStamp = -1;
            _linkItems.Add(ghost);
        }
    }

    private static SankeyNodePose CollapsedNode(in SankeyNodePose pose) => new()
    {
        Main = pose.Main,
        Cross = pose.CrossCenter,
        Extent = 0.0,
        Thickness = pose.Thickness,
    };

    private static SankeyLinkPose CollapsedLink(in SankeyLinkPose pose) => new()
    {
        M0 = pose.M0,
        M1 = pose.M0,
        C0 = pose.C0,
        C1 = pose.C0,
        Thick = 0.0,
    };

    private static void PlanParticles(SankeyLinkDrawItem item, int index, double value, double sum)
    {
        double length = Math.Max(40.0, Math.Abs(item.To.M1 - item.To.M0) + Math.Abs(item.To.C1 - item.To.C0) * 0.5);
        item.Speed = (46.0 + 18.0 * ((index * SankeyFlowRenderer.PlasticRatio) % 1.0)) / length;
        if (item.To.Thick < 0.75 || sum <= 0.0)
        {
            item.Particles = 0;
            return;
        }
        int byValue = Math.Max(1, (int)Math.Round(value / sum * 420.0));
        int byArea = Math.Max(1, (int)Math.Ceiling(item.To.Thick * length / 450.0));
        item.Particles = Math.Min(MaxParticlesPerRibbon, Math.Min(byValue, byArea));
    }

    // ---- motion & animation loop -------------------------------------------------------------------------------

    private void Play(bool entrance, bool allowAnimate)
    {
        if (entrance)
        {
            foreach (var item in _nodeItems)
            {
                item.From = CollapsedNode(item.To);
                item.Drawn = item.From;
            }
            foreach (var item in _linkItems)
            {
                item.From = CollapsedLink(item.To);
                item.Drawn = item.From;
            }
        }

        if (!allowAnimate || !CanAnimate)
        {
            FinishMorph();
            return;
        }

        _morphing = true;
        _entrance = entrance;
        _progress.Jump(0.0);
        _progress.AnimateTo(1.0);
        _poseStamp++;
        EnsureLoop();
        InvalidateSurfacePaint();
    }

    private void ApplyMorphProgress(double t)
    {
        double span = Math.Max(0.05, 1.0 - _maxStagger);
        for (int i = 0; i < _nodeItems.Count; i++)
        {
            var item = _nodeItems[i];
            double local = _entrance ? Math.Clamp((t - item.Column * _staggerStep) / span, 0.0, 1.0) : t;
            item.Drawn = SankeyNodePose.Mix(item.From, item.To, local);
        }
        for (int i = 0; i < _linkItems.Count; i++)
        {
            var item = _linkItems[i];
            double local = _entrance ? Math.Clamp((t - item.SourceColumn * _staggerStep) / span, 0.0, 1.0) : t;
            item.Drawn = SankeyLinkPose.Mix(item.From, item.To, local);
        }
        _poseStamp++;
    }

    private void FinishMorph()
    {
        _morphing = false;
        _progress.Jump(1.0);
        if (_nodeItems.Count > _model.Nodes.Count)
        {
            _nodeItems.RemoveRange(_model.Nodes.Count, _nodeItems.Count - _model.Nodes.Count);
        }
        if (_linkItems.Count > _model.Links.Count)
        {
            _linkItems.RemoveRange(_model.Links.Count, _linkItems.Count - _model.Links.Count);
        }
        for (int i = 0; i < _nodeItems.Count; i++)
        {
            _nodeItems[i].Drawn = _nodeItems[i].To;
        }
        for (int i = 0; i < _linkItems.Count; i++)
        {
            _linkItems[i].Drawn = _linkItems[i].To;
        }
        _poseStamp++;
        InvalidateSurfacePaint();
    }

    private bool HasActiveAnimation()
        => _morphing
            || _dim.IsAnimating
            || _pour.IsAnimating
            || _tooltipPresence.IsAnimating
            || _tooltipPosition.IsAnimating
            || IsDrawingParticles;

    private void SyncLoop()
    {
        if (HasActiveAnimation() && CanAnimate)
        {
            EnsureLoop();
        }
        else if (!IsDrawingParticles && !_morphing && !_dim.IsAnimating && !_pour.IsAnimating && !_tooltipPresence.IsAnimating && !_tooltipPosition.IsAnimating)
        {
            StopLoop();
        }
    }

    private void EnsureLoop()
    {
        if (_inTick)
        {
            _tickKeepRequested = true;
            return;
        }
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _onTickDelegate ??= OnLoopTick;
        _loopTimer = clock.Schedule(SankeyFlowMotionSpecs.FrameInterval, _onTickDelegate);
    }

    private void OnLoopTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clk)
        {
            return;
        }

        if (DemoViewport.Enabled && IsDrawingParticles &&
            (_viewport ??= new(_surfaceRef, EnsureLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastTickTime ? (clk.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clk.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001 || dt > SankeyFlowMotionSpecs.MaxFrameDt)
        {
            dt = 1.0 / 60.0;
        }

        _inTick = true;
        _tickKeepRequested = false;
        bool keep;
        try
        {
            keep = StepAnimation(dt);
        }
        finally
        {
            _inTick = false;
        }

        InvalidateSurfacePaint();
        if ((keep || _tickKeepRequested) && _loopTimer is null && IsMounted && Root?.Clock is { } nextClock)
        {
            _onTickDelegate ??= OnLoopTick;
            _loopTimer = nextClock.Schedule(SankeyFlowMotionSpecs.FrameInterval, _onTickDelegate);
        }
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private bool StepAnimation(double dt)
    {
        if (!IsFullMotion)
        {
            if (_morphing) FinishMorph();
            _dim.Jump(_traced is null ? 0.0 : 1.0);
            _pour.Jump(1.0);
            _tooltipPresence.Jump(_tooltipOpen ? 1.0 : 0.0);
            _tooltipPosition.Jump(_tooltipPosition.Target);
            return false;
        }

        bool moving = false;

        if (_morphing)
        {
            var spec = _entrance ? SankeyFlowMotionSpecs.EntranceSpring : SankeyFlowMotionSpecs.MorphSpring;
            bool stillMorphing = _progress.Step(spec, dt);
            if (stillMorphing)
            {
                ApplyMorphProgress(_progress.Value);
                moving = true;
            }
            else
            {
                FinishMorph();
            }
        }

        moving |= _dim.Step(dt);
        moving |= _pour.Step(SankeyFlowMotionSpecs.PourSpring, dt);
        moving |= _tooltipPresence.Step(dt);
        moving |= _tooltipPosition.Step(SankeyFlowMotionSpecs.TooltipFollowSpring, dt);

        if (IsDrawingParticles)
        {
            _particleClock += dt;
            moving = true;
        }

        return moving;
    }

    // ---- painting & surface events ----------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _lastTextEngine = ctx.TextEngine;
        var tokens = ArcThemeManager.Tokens;

        if (ctx.ContentBox.Width > 1f && ctx.ContentBox.Height > 1f)
        {
            _surfaceBox = ctx.ContentBox;
            EnsurePlacement(ctx.ContentBox.Size, tokens, dataChanged: false);
            if (_traced is not null)
            {
                SyncTooltip(tokens);
            }
        }

        _formatValueDelegate ??= Format;
        var state = new SankeyFlowRenderer.PaintState
        {
            Tokens = tokens,
            Model = _model,
            Placement = _placement,
            NodeItems = _nodeItems,
            LinkItems = _linkItems,
            Columns = Columns,
            FormatValue = _formatValueDelegate,
            EmptyLabel = EmptyLabel,
            SurfaceBox = new Rect(0f, 0f, _placedWidth > 1f ? _placedWidth : ctx.ContentBox.Width, _placedHeight > 1f ? _placedHeight : ctx.ContentBox.Height),
            Upright = _placedUpright,
            NodeThickness = NodeThickness,
            NodeRadius = NodeRadius,
            ParticleRadius = ParticleRadius,
            PoseStamp = _poseStamp,
            TraceStamp = _traceStamp,
            ActiveTrace = _trace,
            HasTracedTarget = _traced is not null,
            Dim = _dim.Value,
            Pour = _pour.Value,
            IsAnimatingFlow = _morphing || _dim.IsAnimating || _pour.IsAnimating,
            DrawParticles = IsDrawingParticles,
            ParticleClock = _particleClock,
            ShowFocusRing = _focusVisible && _isFocused && _keyNode >= 0,
            KeyNode = _keyNode,
            TooltipRows = _tooltipRows,
            TooltipOrigin = _tooltipPosition.Value,
            TooltipSize = _tooltipSize,
            TooltipPresence = _tooltipPresence.Value,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, state);
    }

    private void OnSurfaceBoxChanged(Rect contentBox, float _)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }
        _surfaceBox = contentBox;
        bool nextUpright = contentBox.Width < UprightBelow;
        if (nextUpright != _uprightState.Peek())
        {
            _uprightState.Value = nextUpright;
            return;
        }
        var tokens = ArcThemeManager.Tokens;
        EnsurePlacement(contentBox.Size, tokens, dataChanged: false);
        SyncTooltip(tokens);
        InvalidateSurfacePaint();
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surfaceEl)
        {
            surfaceEl.InvalidatePaint();
        }
    }

    // ---- pointer, touch, keyboard & tracing --------------------------------------------------------------------

    private SankeyTraceTarget? EffectiveTarget => _pointerTarget ?? (_keyNode >= 0 ? new SankeyTraceTarget(_keyNode, -1) : null);

    private Point ToLocalPoint(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f || rect.Height <= 0f)
            {
                rect = el.GetBoundingClientRect();
            }
            return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        }
        return e.Position;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        var local = ToLocalPoint(e);
        SetPointerTarget(Pick(local), local);
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch)
        {
            return;
        }
        SetPointerTarget(null, null);
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        _pressedAt = ToLocalPoint(e);
        _hasPressed = true;
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_hasPressed)
        {
            return;
        }
        _hasPressed = false;
        var local = ToLocalPoint(e);
        float dx = MathF.Abs(local.X - _pressedAt.X);
        float dy = MathF.Abs(local.Y - _pressedAt.Y);
        if (dx > TapSlop || dy > TapSlop)
        {
            return;
        }

        if (e.PointerType == PointerType.Touch || e.PointerType == PointerType.Pen)
        {
            Tap(local);
        }

        var hit = Pick(local);
        if (hit is { IsNode: true } nodeHit && nodeHit.Node < _model.Nodes.Count)
        {
            InvokeNodeClick(nodeHit.Node);
        }
    }

    private void InvokeNodeClick(int nodeIndex)
    {
        if (OnNodeClick is null || nodeIndex < 0 || nodeIndex >= _model.Nodes.Count)
        {
            return;
        }
        var mn = _model.Nodes[nodeIndex];
        var payload = mn.SourceNode ?? new SankeyNode(mn.Id, mn.Label, mn.Column, mn.ExplicitColor);
        OnNodeClick.Invoke(payload);
    }

    private void OnSurfaceFocus(FocusEvent _)
    {
        _isFocused = true;
        _focusVisible = true;
        if (_keyNode < 0 && !_model.IsEmpty)
        {
            SetKeyNode(FirstNodeOf(0, 1));
        }
        InvalidateSurfacePaint();
    }

    private void OnSurfaceBlur(FocusEvent _)
    {
        _isFocused = false;
        _focusVisible = false;
        SetKeyNode(-1);
        InvalidateSurfacePaint();
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || _model.IsEmpty)
        {
            return;
        }

        switch (e.Key)
        {
            case "ArrowUp":
                MoveKey(e, _placedUpright ? -1 : 0, _placedUpright ? 0 : -1);
                break;
            case "ArrowDown":
                MoveKey(e, _placedUpright ? 1 : 0, _placedUpright ? 0 : 1);
                break;
            case "ArrowLeft":
                MoveKey(e, _placedUpright ? 0 : -1, _placedUpright ? -1 : 0);
                break;
            case "ArrowRight":
                MoveKey(e, _placedUpright ? 0 : 1, _placedUpright ? 1 : 0);
                break;
            case "Home":
                e.PreventDefault();
                _focusVisible = true;
                SetKeyNode(FirstNodeOf(0, 1));
                break;
            case "End":
                e.PreventDefault();
                _focusVisible = true;
                SetKeyNode(FirstNodeOf(_model.ColumnCount - 1, -1));
                break;
            case "Escape" when _keyNode >= 0 || _pointerTarget is not null:
                e.PreventDefault();
                _pointerTarget = null;
                _pointerAt = null;
                _keyNode = -1;
                ApplyTrace();
                break;
            case "Enter":
            case " ":
                if (_keyNode >= 0 && _keyNode < _model.Nodes.Count)
                {
                    e.PreventDefault();
                    InvokeNodeClick(_keyNode);
                }
                break;
        }
    }

    private int FirstNodeOf(int column, int direction)
    {
        if (_placement is null)
        {
            return -1;
        }
        var columns = _placement.Columns;
        for (int c = column; c >= 0 && c < columns.Length; c += direction)
        {
            if (columns[c].Length > 0)
            {
                return columns[c][0];
            }
        }
        return -1;
    }

    private void MoveKey(KeyEvent e, int columns, int rows)
    {
        e.PreventDefault();
        _focusVisible = true;
        if (_placement is null)
        {
            return;
        }
        if (_keyNode < 0)
        {
            SetKeyNode(FirstNodeOf(0, 1));
            return;
        }

        int column = _model.Nodes[_keyNode].Column;
        var members = _placement.Columns[column];
        if (rows != 0)
        {
            int at = Array.IndexOf(members, _keyNode);
            SetKeyNode(members[Math.Clamp(at + rows, 0, members.Length - 1)]);
            return;
        }

        for (int c = column + columns; c >= 0 && c < _placement.Columns.Length; c += columns)
        {
            var next = _placement.Columns[c];
            if (next.Length == 0)
            {
                continue;
            }
            double center = _placement.Nodes[_keyNode].CrossCenter;
            int best = next[0];
            foreach (int candidate in next)
            {
                if (Math.Abs(_placement.Nodes[candidate].CrossCenter - center) < Math.Abs(_placement.Nodes[best].CrossCenter - center))
                {
                    best = candidate;
                }
            }
            SetKeyNode(best);
            return;
        }
    }

    private void SetPointerTarget(SankeyTraceTarget? target, Point? at)
    {
        _pointerAt = at;
        if (_pointerTarget != target)
        {
            _pointerTarget = target;
            ApplyTrace();
        }
        else if (target is not null)
        {
            SyncTooltip(ArcThemeManager.Tokens);
            SyncLoop();
            InvalidateSurfacePaint();
        }
    }

    private void SetKeyNode(int node)
    {
        if (_keyNode != node)
        {
            _keyNode = node;
            ApplyTrace();
        }
    }

    private void ApplyTrace()
    {
        var next = EffectiveTarget;
        var tokens = ArcThemeManager.Tokens;
        if (next == _traced)
        {
            SyncTooltip(tokens);
            InvalidateSurfacePaint();
            return;
        }

        _traced = next;
        bool animate = CanAnimate;

        if (next is { } target)
        {
            _trace = target.IsNode ? _model.TraceNode(target.Node) : _model.TraceLink(target.Link);
            if (animate)
            {
                _pour.Jump(0.0);
                _pour.AnimateTo(1.0);
            }
            else
            {
                _pour.Jump(1.0);
            }
        }

        if (animate)
        {
            _dim.AnimateTo(next is null ? 0.0 : 1.0);
        }
        else
        {
            _dim.Jump(next is null ? 0.0 : 1.0);
        }

        _traceStamp++;
        SyncTooltip(tokens);
        SyncLoop();
        InvalidateSurfacePaint();
    }

    private static bool OnRibbon(in SankeyLinkPose pose, double main, double cross)
    {
        double half = Math.Max(pose.Thick * 0.5, 3.0);
        if (pose.M1 >= pose.M0)
        {
            if (main < pose.M0 || main > pose.M1)
            {
                return false;
            }
            double lo = 0.0;
            double hi = 1.0;
            for (int i = 0; i < 12; i++)
            {
                double mid = (lo + hi) * 0.5;
                if (pose.MainAt(mid) < main)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            return Math.Abs(pose.CrossAt((lo + hi) * 0.5) - cross) <= half;
        }

        for (int i = 0; i <= 24; i++)
        {
            double t = i / 24.0;
            if (Math.Abs(pose.MainAt(t) - main) <= half && Math.Abs(pose.CrossAt(t) - cross) <= half)
            {
                return true;
            }
        }
        return false;
    }

    // ---- formatting & floating tooltip -------------------------------------------------------------------------

    private string Format(double value)
    {
        if (ValueFormatter is { } formatter)
        {
            return formatter(value);
        }
        string grouped = value.ToString("#,0.#", s_enUs).Replace("-", "−", StringComparison.Ordinal);
        if (string.IsNullOrEmpty(Unit))
        {
            return grouped;
        }
        bool needsSpace = !char.IsWhiteSpace(Unit[0]) && Unit.Length > 2 && char.IsLetter(Unit[0]);
        return needsSpace ? grouped + " " + Unit : grouped + Unit;
    }

    private string ShareOf(double value)
    {
        double share = _model.Total > 0.0 ? Math.Min(1.0, value / _model.Total) : 0.0;
        return (share * 100.0).ToString("#,0.#", s_enUs) + "%";
    }

    private void SyncTooltip(ArcDesignTokens tokens)
    {
        if (!ShowTooltip || _traced is not { } target || _placement is null || _placedWidth <= 1f)
        {
            if (_tooltipOpen)
            {
                _tooltipOpen = false;
                if (CanAnimate)
                {
                    _tooltipPresence.AnimateTo(0.0);
                }
                else
                {
                    _tooltipPresence.Jump(0.0);
                }
            }
            return;
        }

        string title = target.IsNode
            ? _model.Nodes[target.Node].Label
            : $"{_model.Nodes[_model.Links[target.Link].Source].Label} → {_model.Nodes[_model.Links[target.Link].Target].Label}";
        double amount = _trace?.Amount ?? 0.0;
        string amountText = Format(amount);
        string shareLine = $"{ShareOf(amount)} of {TotalLabel}";
        string signature = title + "|" + amountText + "|" + shareLine + "|" + tokens.IsDark;

        if (!string.Equals(signature, _tipSignature, StringComparison.Ordinal))
        {
            _tipSignature = signature;
            float xs = (float)Math.Max(10.0, tokens.TypeXS);
            float sm = (float)Math.Max(12.0, tokens.TypeSM);
            _tooltipRows.Clear();
            _tooltipRows.Add(new SankeyTooltipRow
            {
                LeftText = title,
                LeftSize = xs,
                LeftColor = tokens.TextSecondary,
                MinHeight = xs * 1.5,
            });
            _tooltipRows.Add(new SankeyTooltipRow
            {
                MarginTop = 2.0,
                MinHeight = sm * 1.4,
                LeftText = "Value",
                LeftSize = xs,
                LeftColor = tokens.TextMuted,
                RightText = amountText,
                RightSize = sm,
                RightWeight = FontWeight.Medium,
                RightColor = tokens.Foreground,
                RightTabular = true,
            });
            _tooltipRows.Add(new SankeyTooltipRow
            {
                MinHeight = xs * 1.5,
                LeftText = shareLine,
                LeftSize = xs,
                LeftColor = tokens.TextMuted,
            });

            _tooltipLines.Clear();
            _tooltipLines.Add(title);
            _tooltipLines.Add("Value: " + amountText);
            _tooltipLines.Add(shareLine);
            _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows);
        }

        Point anchor;
        if (_pointerTarget is not null && _pointerAt is { } ptr)
        {
            anchor = ptr;
        }
        else if (target.IsNode)
        {
            var pose = _placement.Nodes[target.Node];
            anchor = SankeyFlowRenderer.At(_placedUpright, pose.Main + pose.Thickness, pose.CrossCenter);
        }
        else
        {
            var pose = _placement.Links[target.Link];
            anchor = SankeyFlowRenderer.At(_placedUpright, pose.MainAt(0.5), pose.CrossAt(0.5));
        }

        double width = _placedWidth;
        double height = _placedHeight;
        double left = anchor.X + TipGap;
        if (left + _tooltipSize.Width > width)
        {
            left = anchor.X - TipGap - _tooltipSize.Width;
        }
        double top = anchor.Y - _tooltipSize.Height - TipGap;
        if (top < 0.0)
        {
            top = anchor.Y + TipGap;
        }

        var clamped = new Point(
            (float)Math.Clamp(left, 0.0, Math.Max(0.0, width - _tooltipSize.Width)),
            (float)Math.Clamp(top, 0.0, Math.Max(0.0, height - _tooltipSize.Height)));
        _tooltipRect = new Rect(clamped.X, clamped.Y, _tooltipSize.Width, _tooltipSize.Height);

        bool animate = CanAnimate;
        if ((!_tooltipOpen && _tooltipPresence.Value <= 0.001) || !animate)
        {
            _tooltipPosition.Jump(clamped);
        }
        else if (MathF.Abs(_tooltipPosition.Target.X - clamped.X) > 0.25f || MathF.Abs(_tooltipPosition.Target.Y - clamped.Y) > 0.25f)
        {
            _tooltipPosition.AnimateTo(clamped);
        }

        if (!_tooltipOpen)
        {
            _tooltipOpen = true;
            if (animate)
            {
                _tooltipPresence.AnimateTo(1.0);
            }
            else
            {
                _tooltipPresence.Jump(1.0);
            }
        }
    }
}
