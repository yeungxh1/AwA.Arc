using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Grouped agent tool calls for one assistant turn (1:1 fidelity port of official <c>TKCode.Arc.ToolCallGroup</c>):
/// <list type="bullet">
///   <item>Quiet 1 px Border Surface card (radius 16) that takes zero space when empty and grows in on the first call.</item>
///   <item>48 px header with overlapping <see cref="ToolCallMarkStackEngine"/> tool discs (up to 4, 20 px, 4 px overlap, 0.42 s spring join), shimmering/swapping status label (<c>"Waiting for approval"</c> / <c>"Using N tools"</c> / <c>"Used N tools"</c>), crossfading tabular meta (<c>"K failed"</c> or summed successful duration), and spring-rotating chevron.</item>
///   <item>Spring-height collapsible list of flush <see cref="ToolCall"/> rows with 20 ms staggered 6 px entrance settling, automatic expansion on Error/Approval, and 450 ms <see cref="AutoCollapse"/> after all calls settle (skipped once the user toggles the group or any row).</item>
///   <item>Built-in <see cref="ToolCallSimulation"/> lifecycle binding and action bubbling for Allow / Deny / Retry with 0 per-frame DOM rebuilds and 0 idle timers.</item>
/// </list>
/// </summary>
public sealed partial class ToolCallGroup : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed class RowEntranceState
    {
        public readonly Ref<Element> WrapRef = new();
        public double Delay;
        public double FadeElapsed;
        public ToolCallSpringScalar OffsetY;
        public double Opacity = 1.0;
        public bool Animating;
    }

    // Element refs
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerHoverRef = new();
    private readonly Ref<Element> _headerBtnRef = new();
    private readonly Ref<Element> _stackSurfaceRef = new();
    private readonly Ref<Element> _labelSurfaceRef = new();
    private readonly Ref<Element> _metaSurfaceRef = new();
    private readonly Ref<Element> _chevronSurfaceRef = new();
    private readonly Ref<Element> _listClipRef = new();
    private readonly Ref<Element> _listInnerRef = new();

    // Retained engines
    private readonly ToolCallIconCache _icons = new();
    private readonly ToolCallMarkStackEngine _stackEngine = new();
    private readonly ToolCallTextEngine _labelEngine = new()
    {
        SwapMode = ToolCallTextSwap.Rise,
        FontSize = ToolCallTokens.TitleFontSize,
        LineHeight = ToolCallTokens.GroupLabelLineHeight,
        LetterSpacing = ToolCallTokens.TitleLetterSpacing,
        FontWeight = FontWeight.Normal,
    };
    private readonly ToolCallTextEngine _metaEngine = new()
    {
        SwapMode = ToolCallTextSwap.Fade,
        FontSize = ToolCallTokens.MetaFontSize,
        LineHeight = ToolCallTokens.MetaLineHeight,
        LetterSpacing = 0f,
        FontWeight = FontWeight.Normal,
        Tabular = true,
        AlignRight = true,
    };
    private readonly ToolCallChevronEngine _chevronEngine = new();
    private readonly ToolCallHeightEngine _listHeightEngine = new();

    private readonly Dictionary<string, RowEntranceState> _entrances = new(8, StringComparer.Ordinal);
    private readonly Dictionary<string, ToolCallStatus> _seenStatuses = new(8, StringComparer.Ordinal);
    private readonly List<ToolCallItem> _shownItems = new(8);

    // Cached delegates
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action _onSimSnapshot;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureStack;
    private readonly Action<DrawingSurfacePaintContext> _paintStack;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureMeta;
    private readonly Action<DrawingSurfacePaintContext> _paintMeta;
    private readonly Action<DrawingSurfacePaintContext> _paintChevron;
    private readonly Action<DrawingSurfacePaintContext> _paintHeaderHover;
    private readonly IToolCallScheduler _uiScheduler;

    // Property backing fields
    private IReadOnlyList<ToolCallItem>? _itemsProp;
    private ToolCallSimulation? _simulation;
    private ToolCallSimulation? _observedSim;
    private bool? _isActiveProp;
    private bool? _isExpandedProp;
    private bool _autoCollapse = true;
    private TimeSpan _autoCollapseDelay = ToolCallTokens.DefaultAutoCollapseDelay;
    private ToolCallLabels? _labels;
    private Func<ToolCallItem, Node?>? _outputTemplate;
    private ArcMotionLevel? _motionLevelOverride;
    private bool _showLiveDuration;
    private ToolCallGroupHeaderMarkMode _headerMarkMode = ToolCallGroupHeaderMarkMode.Stack;
    private AwAUI.Svg.SvgDocument? _headerMark;
    private Color? _headerMarkColor;
    private int _maxHeaderMarks = ToolCallTokens.MarkStackMaxDiscs;
    private Action<ToolCallItem>? _onRetry;
    private bool? _showRetry;

    // Runtime state
    private bool _uncontrolledExpanded;
    private bool _hasUncontrolledExpanded;
    private bool _touched;
    private bool _wasSettled;
    private bool _wasEmpty = true;
    private bool _headerHovered;
    private double _headerHoverStrength;
    private double _headerHoverTarget;
    private float _listNaturalHeight;
    private TimeSpan _totalDuration;
    private int _failedCount;
    private string _headerText = string.Empty;
    private bool _themeSubscribed;
    private bool _initialized;
    private bool _readyFired;
    private int _buildCount;

    // Timers
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private IDisposable? _collapseTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private IToolCallScheduler? _collapseSchedulerOverride;

    public ToolCallGroup()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _onSimSnapshot = HandleSimulationSnapshot;
        _measureStack = MeasureStackSurface;
        _paintStack = PaintStackSurface;
        _measureLabel = ctx =>
        {
            ApplyLabelStyle(ctx.Style);
            return _labelEngine.Measure(ctx.TextEngine, ctx.AvailableWidth);
        };
        _paintLabel = PaintLabelSurface;
        _measureMeta = ctx =>
        {
            ApplyMetaStyle(ctx.Style);
            return _metaEngine.Measure(ctx.TextEngine, float.PositiveInfinity);
        };
        _paintMeta = PaintMetaSurface;
        _paintChevron = PaintChevronSurface;
        _paintHeaderHover = PaintHeaderHoverSurface;
        _uiScheduler = new ToolCallUiClockScheduler(() => Root?.Clock);
    }

    protected override bool PropsEqual(Component other) => other is ToolCallGroup o
        && ReferenceEquals(_itemsProp, o._itemsProp)
        && ReferenceEquals(_simulation, o._simulation)
        && _isActiveProp == o._isActiveProp
        && _isExpandedProp == o._isExpandedProp
        && _autoCollapse == o._autoCollapse
        && _autoCollapseDelay == o._autoCollapseDelay
        && ReferenceEquals(_labels, o._labels)
        && _outputTemplate == o._outputTemplate
        && _showLiveDuration == o._showLiveDuration
        && _headerMarkMode == o._headerMarkMode
        && ReferenceEquals(_headerMark, o._headerMark)
        && Nullable.Equals(_headerMarkColor, o._headerMarkColor)
        && _maxHeaderMarks == o._maxHeaderMarks
        && _showRetry == o._showRetry
        && _motionLevelOverride == o._motionLevelOverride
        && OnApprove == o.OnApprove
        && OnDeny == o.OnDeny
        && OnRetry == o.OnRetry
        && OnExpandedChanged == o.OnExpandedChanged
        && OnReady == o.OnReady
        && string.Equals(Class, o.Class, StringComparison.Ordinal)
        && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);

    protected override void AdoptProps(Component other)
    {
        var o = (ToolCallGroup)other;
        Items = o._itemsProp;
        Simulation = o._simulation;
        IsActive = o._isActiveProp;
        IsExpanded = o._isExpandedProp;
        AutoCollapse = o._autoCollapse;
        AutoCollapseDelay = o._autoCollapseDelay;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels!;
        OutputTemplate = o._outputTemplate;
        ShowLiveDuration = o._showLiveDuration;
        HeaderMarkMode = o._headerMarkMode;
        HeaderMark = o._headerMark;
        HeaderMarkColor = o._headerMarkColor;
        MaxHeaderMarks = o._maxHeaderMarks;
        ShowRetry = o._showRetry;
        MotionLevelOverride = o._motionLevelOverride;
        OnApprove = o.OnApprove;
        OnDeny = o.OnDeny;
        OnRetry = o.OnRetry;
        OnExpandedChanged = o.OnExpandedChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (1:1 TKCode.Arc.ToolCallGroup)

    /// <summary>Ordered calls shown in the group. Wins over <see cref="Simulation"/> when set.</summary>
    public IReadOnlyList<ToolCallItem>? Items
    {
        get => _itemsProp;
        set
        {
            if (ReferenceEquals(_itemsProp, value)) return;
            _itemsProp = value;
            if (IsMounted)
            {
                if (value is not null)
                {
                    _simulation?.Stop();
                }
                ObserveSimulation();
                SyncSource(animate: true);
                StartSimulationIfIdle();
            }
        }
    }

    /// <summary>Scripted turn played while <see cref="Items"/> is null. Starts when mounted and stops when unmounted.</summary>
    public ToolCallSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (ReferenceEquals(_simulation, value)) return;
            var old = _simulation;
            _simulation = value;
            if (IsMounted)
            {
                old?.Stop();
                ObserveSimulation();
                SyncSource(animate: false);
                StartSimulationIfIdle();
            }
        }
    }

    /// <summary>Whether the agent is actively working between calls; null follows any running call or active simulation.</summary>
    public bool? IsActive
    {
        get => _isActiveProp;
        set
        {
            if (_isActiveProp == value) return;
            _isActiveProp = value;
            if (IsMounted)
            {
                RefreshHeader(animate: true);
                CheckSettled();
                UpdateClock();
            }
        }
    }

    /// <summary>Controlled expanded state; null lets the group auto-open on active/error/approval and auto-collapse when settled.</summary>
    public bool? IsExpanded
    {
        get => _isExpandedProp;
        set
        {
            if (_isExpandedProp == value) return;
            _isExpandedProp = value;
            if (IsMounted && value.HasValue)
            {
                ApplyExpanded(value.Value, animate: true, automatic: false);
            }
        }
    }

    /// <summary>Folds the group <see cref="AutoCollapseDelay"/> after all calls settle (unless user toggled group/row).</summary>
    public bool AutoCollapse
    {
        get => _autoCollapse;
        set => _autoCollapse = value;
    }

    /// <summary>Delay before auto-collapsing once settled (default 450 ms).</summary>
    public TimeSpan AutoCollapseDelay
    {
        get => _autoCollapseDelay;
        set => _autoCollapseDelay = value;
    }

    /// <summary>Localizable labels shared with all child rows.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ToolCallLabels Labels
    {
        get => _labels ?? ToolCallLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                RefreshHeader(animate: false);
                Invalidate();
            }
        }
    }

    /// <summary>Optional custom output renderer forwarded to every child <see cref="ToolCall"/>.</summary>
    public Func<ToolCallItem, Node?>? OutputTemplate
    {
        get => _outputTemplate;
        set
        {
            _outputTemplate = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Forwards live elapsed duration display while running to child rows.</summary>
    public bool ShowLiveDuration
    {
        get => _showLiveDuration;
        set
        {
            if (_showLiveDuration == value) return;
            _showLiveDuration = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Controls how tool marks render in the group header (<see cref="ToolCallGroupHeaderMarkMode.Stack"/> by default).</summary>
    public ToolCallGroupHeaderMarkMode HeaderMarkMode
    {
        get => _headerMarkMode;
        set
        {
            if (_headerMarkMode == value) return;
            _headerMarkMode = value;
            if (IsMounted)
            {
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                Invalidate();
            }
        }
    }

    /// <summary>Optional single icon used when <see cref="HeaderMarkMode"/> is <see cref="ToolCallGroupHeaderMarkMode.Single"/> (defaults to <see cref="ArcIcons.Wrench"/>).</summary>
    public AwAUI.Svg.SvgDocument? HeaderMark
    {
        get => _headerMark;
        set
        {
            if (ReferenceEquals(_headerMark, value)) return;
            _headerMark = value;
            if (IsMounted)
            {
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
    }

    /// <summary>Controls whether failed child rows show a Retry button. Defaults to showing Retry only when <see cref="OnRetry"/> or a <see cref="Simulation"/> is attached.</summary>
    public bool? ShowRetry
    {
        get => _showRetry;
        set
        {
            if (_showRetry == value) return;
            _showRetry = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Optional per-instance motion override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                OnMotionLevelChanged();
            }
        }
    }

    /// <summary>Optional custom tint for <see cref="HeaderMark"/> in <see cref="ToolCallGroupHeaderMarkMode.Single"/> mode.</summary>
    public Color? HeaderMarkColor
    {
        get => _headerMarkColor;
        set
        {
            if (Nullable.Equals(_headerMarkColor, value)) return;
            _headerMarkColor = value;
            if (IsMounted)
            {
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
    }

    /// <summary>Maximum number of distinct tool mark discs shown in <see cref="ToolCallGroupHeaderMarkMode.Stack"/> mode (default 4).</summary>
    public int MaxHeaderMarks
    {
        get => _maxHeaderMarks;
        set
        {
            int clamped = Math.Max(0, value);
            if (_maxHeaderMarks == clamped) return;
            _maxHeaderMarks = clamped;
            if (IsMounted)
            {
                _stackEngine.SetMarks(_shownItems, EffectiveMotionLevel, animate: false, maxDiscs: _maxHeaderMarks);
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
                (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
    }

    // Callbacks (1:1 bubbling from child rows)
    public Action<ToolCallItem>? OnApprove { get; set; }
    public Action<ToolCallItem>? OnDeny { get; set; }
    public Action<ToolCallItem>? OnRetry
    {
        get => _onRetry;
        set
        {
            bool had = _onRetry is not null;
            bool has = value is not null;
            _onRetry = value;
            if (IsMounted && had != has) Invalidate();
        }
    }
    public Action<bool, bool>? OnExpandedChanged { get; set; }
    public Action<ToolCallGroup>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Live list of calls shown.</summary>
    public IReadOnlyList<ToolCallItem> ShownItems => _shownItems;

    /// <summary>Sum of successful calls' durations.</summary>
    public TimeSpan TotalDuration => _totalDuration;

    /// <summary>Number of failed calls.</summary>
    public int FailedCount => _failedCount;

    /// <summary>Accessible header summary text (e.g. <c>"Used 3 tools 1 failed"</c>).</summary>
    public string HeaderText => _headerText;

    /// <summary>Whether the group list is currently expanded.</summary>
    public bool EffectiveIsExpanded => _isExpandedProp ?? _uncontrolledExpanded;

    /// <summary>Whether the user has manually toggled the group or any child row in this run.</summary>
    public bool IsTouched => _touched;

    /// <summary>Whether an auto-collapse timer is currently pending.</summary>
    public bool IsCollapsePending => _collapseTimer is not null;

    /// <summary>The active simulation when <see cref="Items"/> is null.</summary>
    public ToolCallSimulation? ShownSimulation => _itemsProp is null ? _simulation : null;

    // Internal testing hooks
    internal int BuildCount => _buildCount;
    internal bool IsClockRunning => _frameTimer is not null;
    internal ToolCallMarkStackEngine MarkStackEngine => _stackEngine;
    internal ToolCallTextEngine LabelEngine => _labelEngine;
    internal ToolCallTextEngine MetaEngine => _metaEngine;
    internal ToolCallChevronEngine ChevronEngine => _chevronEngine;
    internal ToolCallHeightEngine ListHeightEngine => _listHeightEngine;
    internal IToolCallScheduler? CollapseSchedulerOverride { get => _collapseSchedulerOverride; set => _collapseSchedulerOverride = value; }

    internal void Advance(double seconds) => StepEngines(Math.Max(0.0, seconds), EffectiveMotionLevel);

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;
    private ToolCallLabels EffectiveLabels =>
        _labels ?? ToolCallLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private bool? EffectiveActive => _isActiveProp ?? ShownSimulation?.IsWorking;

    // ------------------------------------------------------------------ Public actions

    /// <summary>Opens or closes the group list as the user would (marks touched and cancels auto-collapse).</summary>
    public void Toggle()
    {
        _touched = true;
        CancelCollapse();
        bool next = !EffectiveIsExpanded;
        if (!_isExpandedProp.HasValue)
        {
            _uncontrolledExpanded = next;
            _hasUncontrolledExpanded = true;
        }
        ApplyExpanded(next, animate: true, automatic: false);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        ObserveSimulation();
        SyncSource(animate: false);
        StartSimulationIfIdle();
        UpdateClock();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelCollapse();
        ShownSimulation?.Stop();
        DetachSimulation();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void ObserveSimulation()
    {
        var sim = ShownSimulation;
        if (ReferenceEquals(sim, _observedSim)) return;
        DetachSimulation();
        _observedSim = sim;
        if (sim is not null)
        {
            sim.AttachScheduler(_collapseSchedulerOverride ?? _uiScheduler);
            sim.SnapshotChanged += _onSimSnapshot;
        }
    }

    private void DetachSimulation()
    {
        if (_observedSim is not null)
        {
            _observedSim.SnapshotChanged -= _onSimSnapshot;
            _observedSim = null;
        }
    }

    private void StartSimulationIfIdle()
    {
        if (IsMounted && ShownSimulation is { State: ToolCallSimulationState.Idle } sim)
        {
            sim.AttachScheduler(_collapseSchedulerOverride ?? _uiScheduler);
            sim.Start();
        }
    }

    private void HandleSimulationSnapshot()
    {
        if (!IsMounted) return;
        // A zero-delay script can publish its entire initial group inside Start().
        SyncSource(animate: _readyFired);
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _icons.Clear();
        RefreshHeader(animate: false);
        InvalidateHeaderSurfaces();
    }

    private void OnMotionLevelChanged()
    {
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            _stackEngine.Snap();
            _labelEngine.Snap(motion);
            _metaEngine.Snap(motion);
            _chevronEngine.Snap();
            _listHeightEngine.Snap();
            _headerHoverStrength = _headerHoverTarget;
            foreach (var ent in _entrances.Values)
            {
                ent.Animating = false;
                ent.OffsetY.Jump(0.0);
                ent.Opacity = 1.0;
                ApplyRowEntranceImperative(ent);
            }
            SyncListClipImperative();
        }
        InvalidateHeaderSurfaces();
        UpdateClock();
    }

    // ------------------------------------------------------------------ Source Synchronization

    private IReadOnlyList<ToolCallItem> ResolveSourceItems()
        => _itemsProp ?? ShownSimulation?.Items ?? Array.Empty<ToolCallItem>();

    private void SyncSource(bool animate)
    {
        var next = ResolveSourceItems();
        bool wasEmpty = _shownItems.Count == 0;
        bool becameEmpty = next.Count == 0 && !wasEmpty;
        bool becameFilled = next.Count > 0 && wasEmpty;

        if (becameEmpty || (becameFilled && _wasEmpty))
        {
            _touched = false;
            _wasSettled = false;
            CancelCollapse();
        }

        bool listChanged = next.Count != _shownItems.Count;
        if (!listChanged)
        {
            for (int i = 0; i < next.Count; i++)
            {
                if (!Equals(next[i], _shownItems[i]))
                {
                    listChanged = true;
                    break;
                }
            }
        }

        _shownItems.Clear();
        for (int i = 0; i < next.Count; i++)
        {
            _shownItems.Add(next[i]);
            if (!_entrances.ContainsKey(next[i].Id))
            {
                var ent = new RowEntranceState();
                ent.OffsetY.Jump(0.0);
                _entrances[next[i].Id] = ent;
            }
        }

        // Default expand decision on first fill (when not controlled)
        if (!_initialized || becameFilled)
        {
            _initialized = true;
            if (!_isExpandedProp.HasValue && !_hasUncontrolledExpanded)
            {
                _uncontrolledExpanded = ToolCallFormat.OpensByDefault(_shownItems, EffectiveActive);
            }
            var motion = EffectiveMotionLevel;
            _listHeightEngine.SetExpanded(EffectiveIsExpanded, motion, animate: false);
            _chevronEngine.SetExpanded(EffectiveIsExpanded, motion, animate: false);
        }
        else if (becameEmpty && !_isExpandedProp.HasValue)
        {
            _uncontrolledExpanded = false;
            _hasUncontrolledExpanded = false;
            var motion = EffectiveMotionLevel;
            _listHeightEngine.SetExpanded(false, motion, animate: false);
            _chevronEngine.SetExpanded(false, motion, animate: false);
        }

        _wasEmpty = _shownItems.Count == 0;

        bool marksChanged = _stackEngine.SetMarks(_shownItems, EffectiveMotionLevel, animate && !becameFilled, _maxHeaderMarks);
        if (marksChanged)
        {
            (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        RefreshHeader(animate);
        CheckDecisions();
        CheckSettled();

        if (IsMounted && listChanged)
        {
            Invalidate();
        }
        else if (IsMounted)
        {
            SyncImperativeDom();
        }
        UpdateClock();
    }

    private void CheckDecisions()
    {
        bool shouldOpen = false;
        for (int i = 0; i < _shownItems.Count; i++)
        {
            var item = _shownItems[i];
            if (_seenStatuses.TryGetValue(item.Id, out var prev))
            {
                if (ToolCallFormat.NeedsDecision(item.Status) && (!ToolCallFormat.NeedsDecision(prev) || prev != item.Status))
                {
                    shouldOpen = true;
                }
            }
            else if (ToolCallFormat.NeedsDecision(item.Status) && _initialized)
            {
                shouldOpen = true;
            }
            _seenStatuses[item.Id] = item.Status;
        }

        if (shouldOpen && !EffectiveIsExpanded && _shownItems.Count > 0 && !_isExpandedProp.HasValue)
        {
            _uncontrolledExpanded = true;
            ApplyExpanded(true, animate: true, automatic: true);
        }
    }

    private void CheckSettled()
    {
        bool settled = ToolCallFormat.IsSettled(_shownItems, EffectiveActive);
        if (!settled)
        {
            _wasSettled = false;
            CancelCollapse();
            return;
        }
        if (_wasSettled) return;
        _wasSettled = true;

        if (!_autoCollapse || _touched || !EffectiveIsExpanded || !IsMounted || _isExpandedProp.HasValue)
        {
            return;
        }

        CancelCollapse();
        var scheduler = _collapseSchedulerOverride ?? _uiScheduler;
        _collapseTimer = scheduler.Schedule(_autoCollapseDelay, () =>
        {
            _collapseTimer = null;
            if (!_touched && EffectiveIsExpanded && !_isExpandedProp.HasValue && ToolCallFormat.IsSettled(_shownItems, EffectiveActive))
            {
                _uncontrolledExpanded = false;
                ApplyExpanded(false, animate: true, automatic: true);
            }
        });
    }

    private void CancelCollapse()
    {
        _collapseTimer?.Dispose();
        _collapseTimer = null;
    }

    private void ApplyExpanded(bool open, bool animate, bool automatic)
    {
        var motion = EffectiveMotionLevel;
        if (!open)
        {
            CancelCollapse();
        }

        bool stagger = open && animate && motion == ArcMotionLevel.Full && !_listHeightEngine.IsExpanded && _shownItems.Count > 0;
        _listHeightEngine.SetExpanded(open, motion, animate);
        _chevronEngine.SetExpanded(open, motion, animate);

        if (stagger)
        {
            for (int i = 0; i < _shownItems.Count; i++)
            {
                if (_entrances.TryGetValue(_shownItems[i].Id, out var ent))
                {
                    ent.Delay = i * ToolCallTokens.GroupStaggerStepSec;
                    ent.FadeElapsed = 0.0;
                    ent.Opacity = 0.0;
                    ent.OffsetY.Jump(-ToolCallTokens.GroupSettleOffsetPx);
                    ent.OffsetY.AnimateTo(0.0, ToolCallTokens.GroupSettleSpring, animate: true);
                    ent.Animating = true;
                    ApplyRowEntranceImperative(ent);
                }
            }
        }

        SyncImperativeDom();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        OnExpandedChanged?.Invoke(open, automatic);
        UpdateClock();
    }

    private void RefreshHeader(bool animate)
    {
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        var header = ToolCallFormat.Header(_shownItems, EffectiveActive, labels);

        _totalDuration = ToolCallFormat.TotalDuration(_shownItems);
        _failedCount = ToolCallFormat.FailedCount(_shownItems);
        _headerText = header.Meta is null ? header.Label : header.Label + " " + header.Meta;

        if (_labelEngine.Configure(header.Label, tokens.TextSecondary, header.Shimmers, motion, animate))
        {
            (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        Color metaColor = header.MetaIsFailure
            ? Oklch.MixOklab(tokens.TextSecondary, tokens.Danger, 0.85)
            : tokens.TextMuted;
        if (_metaEngine.Configure(header.Meta ?? string.Empty, metaColor, isShimmering: false, motion, animate))
        {
            (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        }
        (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        SyncImperativeDom();
    }

    // ------------------------------------------------------------------ Build (structural DOM only — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ToolCallLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var labels = EffectiveLabels;
        if (!_initialized)
        {
            SyncSource(animate: false);
        }

        bool empty = _shownItems.Count == 0;
        bool expanded = EffectiveIsExpanded;
        bool active = ToolCallFormat.IsActive(_shownItems, EffectiveActive);
        bool waiting = false;
        for (int i = 0; i < _shownItems.Count; i++)
        {
            if (_shownItems[i].Status == ToolCallStatus.Approval) { waiting = true; break; }
        }

        // 1. Header bar (48 px outer with 4 px padding around 40 px button)
        var hoverSurface = new DrawingSurface(_paintHeaderHover)
        {
            Ref = _headerHoverRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
        };
        hoverSurface.Attributes["aria-hidden"] = "true";

        var stackSurface = new DrawingSurface(_paintStack)
        {
            Ref = _stackSurfaceRef,
            Measure = _measureStack,
            ClipToBounds = false,
            Class = _headerMarkMode == ToolCallGroupHeaderMarkMode.None
                ? "hidden"
                : _headerMarkMode == ToolCallGroupHeaderMarkMode.Single
                    ? "block shrink-0 select-none pointer-events-none"
                    : "block shrink-0 -ml-0.5 select-none pointer-events-none",
        };
        stackSurface.Attributes["aria-hidden"] = "true";
        stackSurface.Attributes["data-slot"] = "arc-tool-call-group-stack";
        stackSurface.Attributes["data-mark-mode"] = _headerMarkMode.ToString().ToLowerInvariant();

        var labelSurface = new DrawingSurface(_paintLabel)
        {
            Ref = _labelSurfaceRef,
            Measure = _measureLabel,
            ClipToBounds = false,
            Class = "block min-w-0 flex-1 text-[13px] leading-[19.6px] select-none pointer-events-none",
        };
        labelSurface.Attributes["data-slot"] = "arc-tool-call-group-label";

        var metaSurface = new DrawingSurface(_paintMeta)
        {
            Ref = _metaSurfaceRef,
            Measure = _measureMeta,
            ClipToBounds = false,
            Class = "block shrink-0 text-[12px] leading-[16.8px] select-none pointer-events-none",
        };
        metaSurface.Attributes["data-slot"] = "arc-tool-call-group-meta";

        var chevronSurface = new DrawingSurface(_paintChevron)
        {
            Ref = _chevronSurfaceRef,
            Measure = static ctx =>
            {
                float sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-chevron-size", "--arc-tool-call-icon-size", ToolCallTokens.HeadCell);
                return new Size(sz, sz);
            },
            ClipToBounds = false,
            Class = "block shrink-0 select-none pointer-events-none",
        };
        chevronSurface.Attributes["aria-hidden"] = "true";
        chevronSurface.Attributes["data-slot"] = "arc-tool-call-group-chevron";

        var headerBtn = new UIButton
        {
            Ref = _headerBtnRef,
            AriaLabel = _headerText,
            Class = "relative flex w-full cursor-pointer items-center gap-2.5 rounded-[14px] border-0 bg-transparent px-3 text-left focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
            OnClick = _ => Toggle(),
            OnPointerEnter = _ => SetHeaderHovered(true),
            OnPointerLeave = _ => SetHeaderHovered(false),
            Children = [hoverSurface, stackSurface, labelSurface, metaSurface, chevronSurface],
        };
        headerBtn.Attributes["type"] = "button";
        headerBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";
        headerBtn.Attributes["data-slot"] = "arc-tool-call-group-header";

        var headerPad = new Div
        {
            Class = "w-full p-1",
            Children = [headerBtn],
        };

        // 2. Collapsible rows list
        var rowNodes = new NodeList(_shownItems.Count);
        for (int i = 0; i < _shownItems.Count; i++)
        {
            var item = _shownItems[i];
            if (!_entrances.TryGetValue(item.Id, out var ent))
            {
                ent = new RowEntranceState();
                ent.OffsetY.Jump(0.0);
                _entrances[item.Id] = ent;
            }

            var call = new ToolCall
            {
                Key = FormattableString.Invariant($"tcg-row-{item.Id}"),
                Item = item,
                IsFlush = true,
                ReleaseReview = ShownSimulation?.IsReleaseReview == true,
                Labels = labels,
                OutputTemplate = _outputTemplate,
                ShowLiveDuration = _showLiveDuration,
                ShowRetry = _showRetry ?? (OnRetry is not null || ShownSimulation is not null),
                MotionLevelOverride = _motionLevelOverride,
                ManagedActions = true,
                OnUserToggledInternal = OnChildRowToggled,
                OnGroupActionInternal = HandleChildRowAction,
            };

            var rowWrap = new Div
            {
                Key = FormattableString.Invariant($"tcg-wrap-{item.Id}"),
                Ref = ent.WrapRef,
                Class = "w-full",
                Children = [call],
            };
            rowNodes.Add(rowWrap);
        }

        var listInner = new Div
        {
            Ref = _listInnerRef,
            Class = "flex w-full flex-col p-1",
            Children = rowNodes,
        };

        var listClip = new Div
        {
            Ref = _listClipRef,
            Class = "w-full overflow-hidden",
            Style = BuildListClipStyle(),
            Children = [listInner],
        };
        listClip.Attributes["data-slot"] = "arc-tool-call-group-list";
        listClip.Attributes["data-open"] = expanded ? "true" : "false";
        listClip.Attributes["aria-hidden"] = expanded ? "false" : "true";

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Group,
            AriaLabel = _headerText,
            Style = empty ? "display:none;" : null,
            Children = [headerPad, listClip],
        };
        root.Attributes["data-empty"] = empty ? "true" : "false";
        root.Attributes["data-expanded"] = expanded ? "true" : "false";
        root.Attributes["data-active"] = active ? "true" : "false";
        root.Attributes["data-waiting"] = waiting ? "true" : "false";
        root.Attributes["data-failed"] = _failedCount > 0 ? "true" : "false";

        return ArcSpecialAiParts.Style(
            root,
            "arc-tool-call-group",
            "relative flex w-full max-w-[560px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private void OnChildRowToggled()
    {
        _touched = true;
        CancelCollapse();
    }

    private bool HandleChildRowAction(ToolCallItem item, ToolCall.ToolCallActionKind kind)
    {
        switch (kind)
        {
            case ToolCall.ToolCallActionKind.Approve:
                OnApprove?.Invoke(item);
                break;
            case ToolCall.ToolCallActionKind.Deny:
                OnDeny?.Invoke(item);
                break;
            case ToolCall.ToolCallActionKind.Retry:
                OnRetry?.Invoke(item);
                break;
        }

        if (ShownSimulation is { } sim)
        {
            bool taken = kind switch
            {
                ToolCall.ToolCallActionKind.Approve => sim.Approve(item),
                ToolCall.ToolCallActionKind.Deny => sim.Deny(item),
                _ => sim.Retry(item),
            };
            if (taken) return true;
        }

        return true;
    }

    private void SetHeaderHovered(bool hovered)
    {
        if (_headerHovered == hovered) return;
        _headerHovered = hovered;
        _headerHoverTarget = hovered ? 1.0 : 0.0;
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            _headerHoverStrength = _headerHoverTarget;
        }
        _chevronEngine.SetHovered(hovered, motion);
        (_headerHoverRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    private void SyncImperativeDom()
    {
        bool empty = _shownItems.Count == 0;
        bool expanded = EffectiveIsExpanded;
        bool active = ToolCallFormat.IsActive(_shownItems, EffectiveActive);
        bool waiting = false;
        for (int i = 0; i < _shownItems.Count; i++)
        {
            if (_shownItems[i].Status == ToolCallStatus.Approval) { waiting = true; break; }
        }

        if (_rootRef.Current is { } root)
        {
            root.SetStyleOverride("display", empty ? "none" : "flex");
            root.SetAttributeOverride("aria-label", _headerText);
            root.SetAttributeOverride("data-empty", empty ? "true" : "false");
            root.SetAttributeOverride("data-expanded", expanded ? "true" : "false");
            root.SetAttributeOverride("data-active", active ? "true" : "false");
            root.SetAttributeOverride("data-waiting", waiting ? "true" : "false");
            root.SetAttributeOverride("data-failed", _failedCount > 0 ? "true" : "false");
        }
        if (_headerBtnRef.Current is { } btn)
        {
            btn.SetAttributeOverride("aria-expanded", expanded ? "true" : "false");
            btn.SetAttributeOverride("aria-label", _headerText);
        }

        SyncListClipImperative();
    }

    private void SyncListClipImperative()
    {
        if (_listClipRef.Current is not { } clip) return;
        double p = _listHeightEngine.Progress;
        bool open = EffectiveIsExpanded;
        bool animating = _listHeightEngine.IsAnimating(EffectiveMotionLevel);

        clip.SetAttributeOverride("data-open", open ? "true" : "false");
        clip.SetAttributeOverride("aria-hidden", open ? "false" : "true");

        if (!open && !animating && p <= 0.005)
        {
            clip.SetStyleOverride("display", "none");
            clip.SetStyleOverride("max-height", "0px");
            clip.SetStyleOverride("opacity", "0");
            return;
        }

        clip.SetStyleOverride("display", "block");
        if (_listInnerRef.Current is { } listEl && listEl.BoundingRect.IsFinite && listEl.BoundingRect.Height > 10f)
        {
            _listNaturalHeight = listEl.BoundingRect.Height;
        }
        if (open && !animating && p >= 0.995)
        {
            clip.SetStyleOverride("max-height", "none");
            clip.SetStyleOverride("opacity", "1");
        }
        else
        {
            float targetH = _listNaturalHeight > 10f ? _listNaturalHeight : MathF.Max(48f, _shownItems.Count * 48f + 10f);
            float curH = MathF.Max(0f, targetH * (float)p);
            clip.SetStyleOverride("max-height", FormattableString.Invariant($"{curH:0.##}px"));
            clip.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(p, 0.0, 1.0):0.###}"));
        }
    }

    private string BuildListClipStyle()
    {
        double p = _listHeightEngine.Progress;
        bool open = EffectiveIsExpanded;
        if (!open && p <= 0.005) return "display:none;max-height:0px;opacity:0;";
        if (open && p >= 0.995) return "display:block;max-height:none;opacity:1;";
        float h = MathF.Max(48f, _shownItems.Count * 48f + 10f) * (float)p;
        return FormattableString.Invariant($"display:block;max-height:{h:0.##}px;opacity:{Math.Clamp(p, 0.0, 1.0):0.###};");
    }

    private static void ApplyRowEntranceImperative(RowEntranceState ent)
    {
        if (ent.WrapRef.Current is not { } el) return;
        double y = Math.Abs(ent.OffsetY.Value) < 0.13 ? 0.0 : ent.OffsetY.Value;
        el.SetStyleOverride("transform", Math.Abs(y) < 0.01 ? "none" : FormattableString.Invariant($"translateY({y:0.##}px)"));
        el.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(ent.Opacity, 0.0, 1.0):0.###}"));
    }

    // ------------------------------------------------------------------ Paint callbacks

    private void PaintHeaderHoverSurface(DrawingSurfacePaintContext ctx)
    {
        if (_headerHoverStrength <= 0.002) return;
        var tokens = ArcThemeManager.PeekTokens();
        var rr = new RoundRect(new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ToolCallTokens.RowCornerRadius);
        ctx.DrawingContext.FillRoundRect(
            rr,
            ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * ToolCallTokens.HoverOpacity * (float)_headerHoverStrength));
    }

    private Size MeasureStackSurface(DrawingSurfaceMeasureContext ctx)
    {
        if (_headerMarkMode == ToolCallGroupHeaderMarkMode.None)
        {
            return default;
        }
        if (_headerMarkMode == ToolCallGroupHeaderMarkMode.Single)
        {
            float sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-icon-size", null, ToolCallTokens.HeadCell);
            return new Size(sz, sz);
        }
        return _stackEngine.Measure(ctx.Style);
    }

    private void ApplyLabelStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-tool-call-title-size",
            "--arc-tool-call-title-line-height",
            ToolCallTokens.TitleFontSize,
            ToolCallTokens.GroupLabelLineHeight);
        _labelEngine.FontSize = fs;
        _labelEngine.LineHeight = lh;
    }

    private void ApplyMetaStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-tool-call-meta-size",
            "--arc-tool-call-meta-line-height",
            ToolCallTokens.MetaFontSize,
            ToolCallTokens.MetaLineHeight);
        _metaEngine.FontSize = fs;
        _metaEngine.LineHeight = lh;
    }

    private void PaintStackSurface(DrawingSurfacePaintContext ctx)
    {
        if (_headerMarkMode == ToolCallGroupHeaderMarkMode.None) return;
        var tokens = ArcThemeManager.PeekTokens();
        if (_headerMarkMode == ToolCallGroupHeaderMarkMode.Single)
        {
            float sz = MathF.Min(ctx.ContentBox.Width, ctx.ContentBox.Height);
            if (sz <= 0.5f) sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-icon-size", null, ToolCallTokens.HeadCell);
            float x = (ctx.ContentBox.Width - sz) * 0.5f;
            float y = (ctx.ContentBox.Height - sz) * 0.5f;
            var color = _headerMarkColor ?? tokens.TextSecondary;
            _icons.Draw(ctx.DrawingContext, _headerMark ?? ArcIcons.Wrench, new Rect(x, y, sz, sz), color);
            return;
        }
        _stackEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), tokens, _icons, ctx.Style);
    }

    private void PaintLabelSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyLabelStyle(ctx.Style);
        _labelEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens().TextMuted, EffectiveMotionLevel);
    }

    private void PaintMetaSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyMetaStyle(ctx.Style);
        _metaEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens().TextMuted, EffectiveMotionLevel);
    }

    private void PaintChevronSurface(DrawingSurfacePaintContext ctx)
    {
        float sz = MathF.Min(ctx.ContentBox.Width, ctx.ContentBox.Height);
        if (sz <= 0.5f) sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-tool-call-chevron-size", "--arc-tool-call-icon-size", 16f);
        _chevronEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons, sz);
    }

    private void InvalidateHeaderSurfaces()
    {
        (_headerHoverRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_stackSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        var motion = EffectiveMotionLevel;
        if (_stackEngine.IsMoving && motion == ArcMotionLevel.Full) return true;
        if (_labelEngine.IsAnimating(motion)) return true;
        if (_metaEngine.IsAnimating(motion)) return true;
        if (_chevronEngine.IsAnimating(motion)) return true;
        if (_listHeightEngine.IsAnimating(motion)) return true;
        if (motion == ArcMotionLevel.Full && Math.Abs(_headerHoverStrength - _headerHoverTarget) > 0.002) return true;
        if (motion == ArcMotionLevel.Full)
        {
            foreach (var ent in _entrances.Values)
            {
                if (ent.Animating) return true;
            }
        }
        return false;
    }

    private void UpdateClock()
    {
        if (!NeedsClock())
        {
            StopClock();
            return;
        }
        if (_frameTimer is not null) return;
        if (Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;
        _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopClock()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted)
        {
            _hasClock = false;
            return;
        }

        // Let row height settle so the page keeps its layout while offscreen.
        if (DemoViewport.Enabled && !_listHeightEngine.IsAnimating(EffectiveMotionLevel) &&
            (_viewport ??= new(_rootRef, UpdateClock)).WaitIfHidden(Root))
            return;

        double dt = 0.016;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                dt = Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1);
            }
            _lastClock = now;
            _hasClock = true;
        }

        StepEngines(dt, EffectiveMotionLevel);

        if (NeedsClock() && Root?.Clock is { } nextClock)
        {
            _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepEngines(double dt, ArcMotionLevel motion)
    {
        if (_stackEngine.Step(dt, motion))
        {
            if (_stackSurfaceRef.Current is DrawingSurfaceElement stEl)
            {
                stEl.InvalidateLayout();
                stEl.InvalidatePaint();
            }
        }
        if (_labelEngine.Step(dt, motion))
        {
            (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_metaEngine.Step(dt, motion))
        {
            (_metaSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_chevronEngine.Step(dt, motion))
        {
            (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_listHeightEngine.Step(dt, motion))
        {
            SyncListClipImperative();
        }
        if (motion == ArcMotionLevel.Full && Math.Abs(_headerHoverStrength - _headerHoverTarget) > 0.002)
        {
            double step = dt / ToolCallTokens.HoverFadeSec;
            _headerHoverStrength = _headerHoverTarget > _headerHoverStrength
                ? Math.Min(_headerHoverTarget, _headerHoverStrength + step)
                : Math.Max(_headerHoverTarget, _headerHoverStrength - step);
            (_headerHoverRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        foreach (var ent in _entrances.Values)
        {
            if (!ent.Animating) continue;
            if (ent.Delay > 0.0)
            {
                ent.Delay -= dt;
                continue;
            }
            bool yMoving = ent.OffsetY.Step(dt, restDelta: 0.1, restVelocity: 0.2);
            ent.FadeElapsed += dt;
            double p = Math.Clamp(ent.FadeElapsed / ToolCallTokens.EntranceFadeSec, 0.0, 1.0);
            ent.Opacity = ToolCallTokens.EaseOut(p);
            if (!yMoving && p >= 1.0)
            {
                ent.Opacity = 1.0;
                ent.Animating = false;
            }
            ApplyRowEntranceImperative(ent);
        }
    }
}
