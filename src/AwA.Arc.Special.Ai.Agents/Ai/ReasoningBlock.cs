using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Collapsible AI reasoning / chain-of-thought block (1:1 fidelity rebuild of official <c>TKCode.Arc.ReasoningBlock</c>)
/// engineered on retained <see cref="DrawingSurface"/> layers and imperative style/attribute overrides driven by a
/// single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Head row (44 px): 18 px mark (<c>Sparkles</c> in Accent / <c>CircleAlert</c> in Danger on Error), <c>ToolCallTextEngine</c> shimmering label with Lift swap (<c>"Thinking"</c> → <c>"Thought"</c> / <c>"Thought process"</c> / <c>"Stopped"</c> / <c>"Thinking interrupted"</c>), live tabular duration (<c>"for 7s"</c>, <c>"for 1m 5s"</c>, <c>"after 4s"</c>), inline pill Stop / Retry / optional Replay actions, and 16 px spring-rotating chevron.</item>
///   <item>Live 2-line streaming preview while thinking and collapsed: fixed 40 px bottom-aligned box with 0.24 s bounce-free line-wrap upward glide and smooth 140 ms per-chunk fade-in.</item>
///   <item>Expanded reasoning body on a 0.26 s critically damped settle spring: vertical 1 px hairline rail with 7 px hollow dots, step headings + multi-paragraph text with per-step and per-chunk fade-in, inline Error reason, and 32 px Done/Stopped footer with morphing Copy → Check button (1.9 s hold).</item>
///   <item>100% backward compatible with legacy <c>AwA.Arc.Special.Ai.ReasoningBlock</c> APIs, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ReasoningBlock : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Element refs for zero-DOM-rebuild imperative updates
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _backdropRef = new();
    private readonly Ref<Element> _headRowRef = new();
    private readonly Ref<Element> _toggleBtnRef = new();
    private readonly Ref<Element> _alertRef = new();
    private readonly Ref<Element> _markSurfaceRef = new();
    private readonly Ref<Element> _labelSurfaceRef = new();
    private readonly Ref<Element> _timeSurfaceRef = new();
    private readonly Ref<Element> _stopBtnRef = new();
    private readonly Ref<Element> _retryBtnRef = new();
    private readonly Ref<Element> _replayBtnRef = new();
    private readonly Ref<Element> _chevronSurfaceRef = new();
    private readonly Ref<Element> _previewClipRef = new();
    private readonly Ref<Element> _previewSurfaceRef = new();
    private readonly Ref<Element> _bodyClipRef = new();
    private readonly Ref<Element> _bodyInnerRef = new();
    private readonly Ref<Element> _stepsSurfaceRef = new();
    private readonly Ref<Element> _errorSurfaceRef = new();
    private readonly Ref<Element> _footerRef = new();
    private readonly Ref<Element> _footerStatusRef = new();
    private readonly Ref<Element> _copyBtnRef = new();
    private readonly Ref<Element> _copySurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained rendering engines
    private readonly ToolCallIconCache _icons = new();
    private readonly ReasoningBackdropEngine _backdropEngine = new();
    private readonly ReasoningMarkEngine _markEngine = new();
    private readonly ToolCallTextEngine _labelEngine = new()
    {
        SwapMode = ToolCallTextSwap.Lift,
        FontSize = ReasoningBlockTokens.LabelFontSize,
        LineHeight = ReasoningBlockTokens.LabelLineHeight,
        LetterSpacing = ReasoningBlockTokens.LabelLetterSpacing,
        FontWeight = FontWeight.Normal,
    };
    private readonly ReasoningTimeEngine _timeEngine = new();
    private readonly ToolCallChevronEngine _chevronEngine = new();
    private readonly ReasoningHeightEngine _previewHeightEngine = new()
    {
        FadeInSec = ReasoningBlockTokens.FadeInSec,
        FadeOutSec = ReasoningBlockTokens.PreviewFadeOutSec,
    };
    private readonly ReasoningHeightEngine _bodyHeightEngine = new()
    {
        FadeInSec = ReasoningBlockTokens.FadeInSec,
        FadeOutSec = ReasoningBlockTokens.BodyFadeOutSec,
    };
    private readonly ReasoningPreviewEngine _previewEngine = new();
    private readonly ReasoningStepsEngine _stepsEngine = new();
    private readonly ReasoningErrorEngine _errorEngine = new();
    private readonly ReasoningFooterStatusEngine _footerStatusEngine = new();
    private readonly ToolCallCopyGlyphEngine _copyEngine = new();

    // Cached delegates (zero steady-state per-frame delegate allocation)
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly EventHandler _onSimulationChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintBackdrop;
    private readonly Action<DrawingSurfacePaintContext> _paintMark;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureLabel;
    private readonly Action<DrawingSurfacePaintContext> _paintLabel;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureTime;
    private readonly Action<DrawingSurfacePaintContext> _paintTime;
    private readonly Action<DrawingSurfacePaintContext> _paintChevron;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measurePreview;
    private readonly Action<DrawingSurfacePaintContext> _paintPreview;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureSteps;
    private readonly Action<DrawingSurfacePaintContext> _paintSteps;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureError;
    private readonly Action<DrawingSurfacePaintContext> _paintError;
    private readonly Func<DrawingSurfaceMeasureContext, Size> _measureFooterStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintFooterStatus;
    private readonly Action<DrawingSurfacePaintContext> _paintCopy;

    // Property backing fields
    private ReasoningStatus? _status;
    private ReasoningBlockVariant _variant = ReasoningBlockVariant.Card;
    private IReadOnlyList<ReasoningStep>? _steps;
    private string? _reasoning;
    private TimeSpan? _elapsed;
    private double? _elapsedSeconds;
    private bool _isExpanded;
    private string? _errorText;
    private bool _allowsStop = true;
    private bool _autoPlay = true;
    private bool _autoCollapse;
    private TimeSpan _autoCollapseDelay = ReasoningBlockTokens.DefaultAutoCollapseDelay;
    private bool _showReplay;
    private SvgDocument? _mark;
    private Color? _markColor;
    private ReasoningBlockLabels? _labels;
    private ReasoningBlockSimulation? _simulation;
    private bool _simulationExplicit;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state
    private ReasoningBlockSimulation? _autoSimulation;
    private ReasoningBlockSimulation? _playing;
    private ReasoningBlockSimulation? _hooked;
    private readonly List<ReasoningStep> _parsedCache = new(6);
    private double _counted;
    private ReasoningStatus _lastObservedStatus = ReasoningStatus.Done;
    private bool _headHovered;
    private bool _copyHovered;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private float _bodyNaturalHeight;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = new(8);
    private string? _lastCopiedText;
    private int _buildCount;

    // Single UIClock frame loop & optional auto-collapse timer
    private IDisposable? _frameTimer;
    internal bool ShowStepStatus { get; init; }
    private IDisposable? _tourTimer;
    private bool _manualExpansion;
    private DemoViewport? _viewport;
    private IDisposable? _autoCollapseTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;

    public ReasoningBlock()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
        _onSimulationChanged = HandleSimulationChanged;

        _paintBackdrop = PaintBackdropSurface;
        _paintMark = PaintMarkSurface;
        _measureLabel = ctx =>
        {
            ApplyLabelStyle(ctx.Style);
            return _labelEngine.Measure(ctx.TextEngine, ctx.AvailableWidth);
        };
        _paintLabel = PaintLabelSurface;
        _measureTime = ctx =>
        {
            ApplyTimeStyle(ctx.Style);
            return _timeEngine.Measure(ctx.TextEngine);
        };
        _paintTime = PaintTimeSurface;
        _paintChevron = PaintChevronSurface;
        _measurePreview = ctx =>
        {
            ApplyPreviewStyle(ctx.Style);
            return _previewEngine.Measure(ctx.AvailableWidth);
        };
        _paintPreview = PaintPreviewSurface;
        _measureSteps = ctx =>
        {
            ApplyStepsStyle(ctx.Style);
            return _stepsEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        };
        _paintSteps = PaintStepsSurface;
        _measureError = ctx => _errorEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, ArcThemeManager.PeekTokens(), ctx.Style);
        _paintError = PaintErrorSurface;
        _measureFooterStatus = ctx => _footerStatusEngine.Measure(ctx.TextEngine, ctx.Style);
        _paintFooterStatus = PaintFooterStatusSurface;
        _paintCopy = PaintCopySurface;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>
    /// Explicit status. Leave <c>null</c> to play <see cref="Simulation"/> or (when <see cref="AutoPlay"/> is true and
    /// no own data is provided) the built-in default simulation; when own data is supplied with <c>Status == null</c>,
    /// defaults to <see cref="ReasoningStatus.Done"/>.
    /// </summary>
    public ReasoningStatus? Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            var prevDisplayed = DisplayedStatus;
            _status = value;
            if (value == ReasoningStatus.Thinking && prevDisplayed != ReasoningStatus.Thinking)
            {
                _counted = 0.0;
            }
            if (IsMounted)
            {
                SyncSimulation();
                RefreshAll(animate: true);
            }
        }
    }

    /// <summary>Visual chrome variant: <see cref="ReasoningBlockVariant.Card"/>, <see cref="ReasoningBlockVariant.Minimal"/>, or <see cref="ReasoningBlockVariant.Plain"/>.</summary>
    public ReasoningBlockVariant Variant
    {
        get => _variant;
        set
        {
            if (_variant == value) return;
            _variant = value;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Structured reasoning steps (used when <see cref="Reasoning"/> is not set).</summary>
    public IReadOnlyList<ReasoningStep>? Steps
    {
        get => _steps;
        set
        {
            _steps = value;
            if (IsMounted)
            {
                SyncSimulation();
                RefreshAll(animate: true);
            }
        }
    }

    /// <summary>
    /// Streamed reasoning as one growing string (blank lines split paragraphs; <c>**Heading**</c> or <c>## Heading</c>
    /// starts a new step). Takes precedence over <see cref="Steps"/>.
    /// </summary>
    public string? Reasoning
    {
        get => _reasoning;
        set
        {
            if (string.Equals(_reasoning, value, StringComparison.Ordinal)) return;
            _reasoning = value;
            if (IsMounted)
            {
                SyncSimulation();
                RefreshAll(animate: true);
            }
        }
    }

    /// <summary>Explicit elapsed thinking duration (<c>TimeSpan</c>); null counts live while thinking and keeps the count after.</summary>
    public TimeSpan? Elapsed
    {
        get => _elapsed;
        set
        {
            if (_elapsed == value) return;
            _elapsed = value;
            if (IsMounted)
            {
                SyncSimulation();
                RefreshAll(animate: false);
            }
        }
    }

    /// <summary>Explicit elapsed thinking duration in seconds (backward-compatible alias for <see cref="Elapsed"/>).</summary>
    public double? ElapsedSeconds
    {
        get => _elapsedSeconds;
        set
        {
            if (_elapsedSeconds == value) return;
            _elapsedSeconds = value;
            if (IsMounted)
            {
                SyncSimulation();
                RefreshAll(animate: false);
            }
        }
    }

    /// <summary>Whether the full reasoning body is expanded.</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        set => SetExpanded(value, fromUser: false);
    }

    /// <summary>Error message rendered at the end of the reasoning when status is <see cref="ReasoningStatus.Error"/>.</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted)
            {
                RefreshAll(animate: false);
            }
        }
    }

    /// <summary>Shows a Stop pill button while thinking (defaults to <c>true</c> for backward compatibility).</summary>
    public bool AllowsStop
    {
        get => _allowsStop;
        set
        {
            if (_allowsStop == value) return;
            _allowsStop = value;
            if (IsMounted)
            {
                SyncImperativeDom();
            }
        }
    }

    /// <summary>
    /// Automatically streams the built-in 4-step simulation on mount when <see cref="Status"/>, <see cref="Simulation"/>,
    /// <see cref="Steps"/>, <see cref="Reasoning"/>, and <see cref="Elapsed"/> are all unset. Set to <c>false</c> to
    /// display the exact <c>TKCode.Arc</c> empty state (<c>"Thought process"</c>).
    /// </summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted)
            {
                SyncSimulation();
                RefreshAll(animate: false);
            }
        }
    }

    /// <summary>When true, automatically collapses an expanded drawer after <see cref="AutoCollapseDelay"/> once thinking finishes.</summary>
    public bool AutoCollapse
    {
        get => _autoCollapse;
        set
        {
            _autoCollapse = value;
            if (!value)
            {
                CancelAutoCollapse();
            }
        }
    }

    /// <summary>Delay before <see cref="AutoCollapse"/> folds a settled drawer (defaults to 450 ms).</summary>
    public TimeSpan AutoCollapseDelay
    {
        get => _autoCollapseDelay;
        set => _autoCollapseDelay = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>When true, displays a Replay pill button in the head when settled (Done or Stopped).</summary>
    public bool ShowReplay
    {
        get => _showReplay;
        set
        {
            if (_showReplay == value) return;
            _showReplay = value;
            if (IsMounted)
            {
                SyncImperativeDom();
            }
        }
    }

    /// <summary>The 18 px mark icon at the left of the head (defaults to <see cref="ArcIcons.Sparkles"/>).</summary>
    public SvgDocument? Mark
    {
        get => _mark;
        set
        {
            if (ReferenceEquals(_mark, value)) return;
            _mark = value;
            if (IsMounted)
            {
                RefreshAll(animate: false);
            }
        }
    }

    /// <summary>Optional custom color for <see cref="Mark"/> (defaults to theme <c>Accent</c>, switching to <c>Danger</c> on Error).</summary>
    public Color? MarkColor
    {
        get => _markColor;
        set
        {
            if (_markColor.Equals(value)) return;
            _markColor = value;
            if (IsMounted)
            {
                (_markSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }
    }

    /// <summary>Every word the block shows or announces (replace to localize).</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ReasoningBlockLabels Labels
    {
        get => _labels ?? ReasoningBlockLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                RefreshAll(animate: false);
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Optional <see cref="ReasoningBlockSimulation"/> played while the block has no data of its own.
    /// Setting it to <c>null</c> stops playback and disables auto-play fallback.
    /// </summary>
    public ReasoningBlockSimulation? Simulation
    {
        get => _simulation;
        set
        {
            _simulationExplicit = true;
            if (ReferenceEquals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted)
            {
                HookSimulation();
                SyncSimulation();
                RefreshAll(animate: true);
            }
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

    /// <summary>Invoked when the drawer expands or collapses.</summary>
    public Action<bool>? OnExpandedChanged { get; set; }

    /// <summary>Invoked when the user clicks Stop while thinking.</summary>
    public Action? OnStop { get; set; }

    /// <summary>Invoked when the user clicks Retry or Replay.</summary>
    public Action? OnRetry { get; set; }

    /// <summary>Invoked when the user copies the plain-text reasoning from the footer.</summary>
    public Action<string>? OnCopied { get; set; }

    /// <summary>Invoked once on mount with this component instance.</summary>
    public Action<ReasoningBlock>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Computed Display State (1:1 TKCode.Arc)

    private TimeSpan? EffectiveElapsed
        => _elapsed ?? (_elapsedSeconds.HasValue ? TimeSpan.FromSeconds(_elapsedSeconds.Value) : null);

    /// <summary>Whether the caller supplied own data (non-Done status, steps, reasoning text, elapsed time, or counted seconds).</summary>
    public bool HasOwnData =>
        (_status.HasValue && _status.Value != ReasoningStatus.Done)
        || (_steps is { Count: > 0 })
        || _reasoning is not null
        || _elapsed.HasValue
        || _elapsedSeconds.HasValue
        || _counted > 0.0;

    /// <summary>The simulation currently driving the block, or null when showing own data / empty state.</summary>
    public ReasoningBlockSimulation? ActiveSimulation
    {
        get
        {
            if (HasOwnData || (_status.HasValue && _status.Value == ReasoningStatus.Done))
            {
                return null;
            }
            if (_simulation is not null)
            {
                return _simulation;
            }
            if (!_simulationExplicit && _autoPlay)
            {
                return _autoSimulation ??= ReasoningBlockSimulation.CreateDefault();
            }
            return null;
        }
    }

    /// <summary>Whether the block is currently driven by a simulation.</summary>
    public bool IsSimulating => ActiveSimulation is not null;

    /// <summary>Effective status shown on screen.</summary>
    public ReasoningStatus DisplayedStatus => ActiveSimulation?.Status ?? _status ?? ReasoningStatus.Done;

    /// <summary>Whole seconds shown in the head, or null when no duration is known.</summary>
    public long? DisplayedSeconds
    {
        get
        {
            if (ActiveSimulation is { } sim)
            {
                return sim.HasStarted ? sim.DisplayedSeconds : null;
            }
            if (EffectiveElapsed is { } elapsed)
            {
                return ReasoningBlockText.WholeSecondsFloor(elapsed);
            }
            return _counted > 0.0 || DisplayedStatus == ReasoningStatus.Thinking ? (long)_counted : null;
        }
    }

    /// <summary>The primary head word ("Thinking", "Thought", "Thought process", "Stopped", "Thinking interrupted", or "Reasoning ready").</summary>
    public string DisplayedLabel
    {
        get
        {
            var labels = EffectiveLabels;
            return DisplayedStatus switch
            {
                ReasoningStatus.Thinking => labels.Thinking,
                ReasoningStatus.Stopped => labels.Stopped,
                ReasoningStatus.Error => labels.Interrupted,
                ReasoningStatus.Idle => labels.Ready,
                _ => DisplayedSeconds is null ? labels.ThoughtProcess : labels.Thought,
            };
        }
    }

    /// <summary>The duration phrase after the head word, or empty when hidden.</summary>
    public string DisplayedTime
    {
        get
        {
            var labels = EffectiveLabels;
            return (DisplayedStatus, DisplayedSeconds) switch
            {
                (ReasoningStatus.Error, _) or (ReasoningStatus.Idle, _) or (_, null) => string.Empty,
                (ReasoningStatus.Thinking, { } s) when ShowStepStatus => ReasoningBlockLabels.FormatWholeTime(s),
                (ReasoningStatus.Stopped, _) when ShowStepStatus => string.Empty,
                (ReasoningStatus.Thinking, < 1) => string.Empty,
                (ReasoningStatus.Stopped, { } s) => labels.After(s),
                (_, { } s) => labels.Duration(s),
            };
        }
    }

    /// <summary>Accessible name of the head toggle button.</summary>
    public string ToggleAccessibleName
    {
        get
        {
            var labels = EffectiveLabels;
            string label = DisplayedLabel;
            string time = DisplayedTime;
            string head = time.Length > 0 ? label + " " + time : label;
            return head + ", " + (_isExpanded ? labels.Hide : labels.Show);
        }
    }

    // Internal accessors for Fidelity & Performance tests
    internal int BuildCount => _buildCount;
    internal bool IsClockRunning => _frameTimer is not null;
    internal bool IsAutoCollapsePending => _autoCollapseTimer is not null;
    internal string? LastCopiedText => _lastCopiedText;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal ToolCallTextEngine LabelEngine => _labelEngine;
    internal ReasoningTimeEngine TimeEngine => _timeEngine;
    internal ReasoningMarkEngine MarkEngine => _markEngine;
    internal ToolCallChevronEngine ChevronEngine => _chevronEngine;
    internal ReasoningBackdropEngine BackdropEngine => _backdropEngine;
    internal ReasoningHeightEngine PreviewHeightEngine => _previewHeightEngine;
    internal ReasoningHeightEngine BodyHeightEngine => _bodyHeightEngine;
    internal ReasoningPreviewEngine PreviewEngine => _previewEngine;
    internal ReasoningStepsEngine StepsEngine => _stepsEngine;
    internal ReasoningErrorEngine ErrorEngine => _errorEngine;
    internal ReasoningFooterStatusEngine FooterStatusEngine => _footerStatusEngine;
    internal ToolCallCopyGlyphEngine CopyEngine => _copyEngine;

    internal void Advance(double seconds) => StepEngines(Math.Max(0.0, seconds), EffectiveMotionLevel);

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.MotionLevel;
    private ReasoningBlockLabels EffectiveLabels =>
        _labels ?? ReasoningBlockLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    // ------------------------------------------------------------------ Public Actions

    /// <summary>Toggles the reasoning drawer open/closed smoothly with 0 DOM rebuilds.</summary>
    public void Toggle() => SetExpanded(!_isExpanded, fromUser: true);

    /// <summary>Stops an active simulation and raises <see cref="OnStop"/>.</summary>
    public void Stop()
    {
        ActiveSimulation?.Stop();
        OnStop?.Invoke();
    }

    /// <summary>Invokes <see cref="OnRetry"/> (and restarts the active simulation when status is uncontrolled).</summary>
    public void Retry()
    {
        OnRetry?.Invoke();
        if (ActiveSimulation is { } sim)
        {
            CancelAutoCollapse();
            sim.Restart();
        }
    }

    /// <summary>Restarts playback on the active simulation (or fires <see cref="OnRetry"/>).</summary>
    public void Replay()
    {
        CancelAutoCollapse();
        OnRetry?.Invoke();
        if (ActiveSimulation is { } sim)
        {
            sim.Restart();
        }
        else if (_status is null && !HasOwnData)
        {
            _autoSimulation ??= ReasoningBlockSimulation.CreateDefault();
            HookSimulation();
            SyncSimulation();
            _autoSimulation.Restart();
        }
    }

    /// <summary>Copies the plain-text reasoning to the clipboard and triggers the Copy → Check morph.</summary>
    public void CopyReasoning()
    {
        var steps = DisplayedSteps();
        string plain = ReasoningBlockText.PlainText(steps);
        _lastCopiedText = plain;

        bool copied = true;
        try
        {
            if (Root?.Input.Clipboard is { } clipboard)
            {
                _ = clipboard.SetTextAsync(plain);
            }
        }
        catch
        {
            copied = false;
        }

        var labels = EffectiveLabels;
        Announce($"{labels.CopyReasoning}: {(copied ? labels.Copied : labels.CopyFailed)}");
        OnCopied?.Invoke(plain);

        if (copied)
        {
            _copyEngine.TriggerCopied(EffectiveMotionLevel);
            (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            UpdateClock();
        }
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        EnsureInitialized();
        HookSimulation();
        SyncSimulation();
        RefreshAll(animate: false);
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
        CancelAutoCollapse();
        CancelTour();
        UnhookSimulation();
        _copyEngine.Reset();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        var motion = EffectiveMotionLevel;
        _lastObservedStatus = DisplayedStatus;
        _chevronEngine.SetExpanded(_isExpanded, motion, animate: false);
        _previewHeightEngine.SetExpanded(ShouldShowPreview(DisplayedSteps()), motion, animate: false);
        _bodyHeightEngine.SetExpanded(ShouldShowBody(DisplayedSteps()), motion, animate: false);
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _icons.Clear();
        _previewEngine.InvalidateTheme();
        _stepsEngine.InvalidateTheme();
        _errorEngine.InvalidateTheme();
        RefreshAll(animate: false);
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void OnMotionLevelChanged()
    {
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            CancelTour();
            _labelEngine.Snap(motion);
            _markEngine.Snap();
            _chevronEngine.Snap();
            _backdropEngine.Snap();
            _previewHeightEngine.Snap();
            _bodyHeightEngine.Snap();
            _previewEngine.Snap();
            _stepsEngine.Snap();
            SyncImperativeDom();
        }
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void HookSimulation()
    {
        var wanted = IsMounted ? ActiveSimulation : null;
        if (ReferenceEquals(wanted, _hooked))
        {
            return;
        }
        if (_hooked is not null)
        {
            _hooked.Changed -= _onSimulationChanged;
        }
        _hooked = wanted;
        if (_hooked is not null)
        {
            _hooked.Changed += _onSimulationChanged;
        }
    }

    private void UnhookSimulation()
    {
        if (_hooked is not null)
        {
            _hooked.Changed -= _onSimulationChanged;
            _hooked = null;
        }
    }

    private void HandleSimulationChanged(object? sender, EventArgs e)
    {
        if (!IsMounted || !ReferenceEquals(sender, ActiveSimulation))
        {
            return;
        }
        RefreshAll(animate: true);
        UpdateClock();
    }

    private void SyncSimulation()
    {
        var active = ActiveSimulation;
        HookSimulation();
        if (!ReferenceEquals(active, _playing))
        {
            CancelTour();
            _manualExpansion = false;
            _playing = active;
            active?.Restart();
        }
        UpdateClock();
    }

    // ------------------------------------------------------------------ Build (static structural DOM — 0 per-frame rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _ = Labels is null ? ReasoningBlockLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureInitialized();

        var labels = EffectiveLabels;
        var status = DisplayedStatus;
        var steps = DisplayedSteps();
        bool previewOpen = ShouldShowPreview(steps);
        bool bodyOpen = ShouldShowBody(steps);

        SyncVisualEngines(steps, animate: false);

        // 1. Retained backdrop surface (head 60% SurfaceMuted hover wash)
        var backdrop = new DrawingSurface(_paintBackdrop)
        {
            Ref = _backdropRef,
            ClipToBounds = false,
            Class = "pointer-events-none absolute inset-0 block",
            OnContentBoxChanged = (_, _) =>
            {
                if (_headRowRef.Current is { } headEl && headEl.BoundingRect.IsFinite && headEl.BoundingRect.Height > 1f)
                {
                    _backdropEngine.HeadHeight = headEl.BoundingRect.Height;
                }
            },
        };
        backdrop.Attributes["aria-hidden"] = "true";

        // 2. Head row (44 px): full-row toggle button + mark, shimmering label, live time, actions, chevron
        var toggleBtn = new UIButton
        {
            Ref = _toggleBtnRef,
            AriaLabel = ToggleAccessibleName,
            Class = ArcSpecialAiParts.Cn(
                "absolute inset-0 h-full w-full cursor-pointer border-0 bg-transparent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                _variant == ReasoningBlockVariant.Plain ? "rounded-[8px]" : "rounded-[16px]"),
            OnClick = _ => Toggle(),
            OnPointerEnter = _ => SetHeadHovered(true),
            OnPointerLeave = _ => SetHeadHovered(false),
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["aria-expanded"] = _isExpanded ? "true" : "false";
        toggleBtn.Attributes["data-slot"] = "arc-reasoning-block-toggle";

        var markSurface = new DrawingSurface(_paintMark)
        {
            Ref = _markSurfaceRef,
            Measure = static ctx =>
            {
                float sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-reasoning-mark-size", "--arc-reasoning-icon-size", ReasoningBlockTokens.MarkSize);
                return new Size(sz, sz);
            },
            ClipToBounds = false,
            Class = "block shrink-0 pointer-events-none",
        };
        markSurface.Attributes["aria-hidden"] = "true";
        markSurface.Attributes["data-slot"] = "arc-reasoning-block-mark";

        var labelSurface = new DrawingSurface(_paintLabel)
        {
            Ref = _labelSurfaceRef,
            Measure = _measureLabel,
            ClipToBounds = false,
            Class = "block shrink-0 text-[13px] leading-[20px] select-none pointer-events-none",
        };
        labelSurface.Attributes["data-slot"] = "arc-reasoning-block-label";

        var timeSurface = new DrawingSurface(_paintTime)
        {
            Ref = _timeSurfaceRef,
            Measure = _measureTime,
            ClipToBounds = false,
            Class = "block shrink-0 text-[13px] leading-[20px] select-none pointer-events-none",
            Style = DisplayedTime.Length > 0 ? "display:block;" : "display:none;",
        };
        timeSurface.Attributes["data-slot"] = "arc-reasoning-block-time";

        var labelGroup = new Div
        {
            Class = ShowStepStatus
                ? "flex min-w-0 flex-1 items-center pl-px gap-[11px] pointer-events-none"
                : "flex min-w-0 flex-1 items-center gap-[8px] pointer-events-none",
            Children =
            [
                markSurface,
                new Div
                {
                    Class = ShowStepStatus ? "flex min-w-0 items-center gap-1.5 pointer-events-none" : "flex min-w-0 items-center gap-[5px] pointer-events-none",
                    Children =
                    [
                        new Div
                        {
                            Ref = _alertRef,
                            Style = "display:none;",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-danger")],
                        },
                        labelSurface, timeSurface,
                    ],
                },
            ],
        };

        // Action buttons (always mounted, visibility toggled imperatively via display -> 0 DOM rebuilds!)
        var stopBtn = new UIButton
        {
            Ref = _stopBtnRef,
            Class = ShowStepStatus
                ? "pointer-events-auto inline-flex h-7 cursor-pointer items-center gap-2.5 rounded-full border-0 bg-transparent px-2.5 text-xs font-medium text-secondary transition-colors hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "pointer-events-auto inline-flex h-[28px] cursor-pointer items-center gap-1 rounded-full border border-border bg-surface-muted px-[10px] text-xs font-medium text-foreground transition-colors hover:bg-border/60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = (status == ReasoningStatus.Thinking && _allowsStop) ? "display:inline-flex;" : "display:none;",
            OnClick = e =>
            {
                e.StopPropagation();
                Stop();
            },
            Children = ShowStepStatus
                ? [new Div { Class = "size-2 shrink-0 rounded-[2px] bg-foreground/65" }, new UIText(labels.Stop)]
                : [new UIText(labels.Stop)],
        };
        stopBtn.Attributes["type"] = "button";
        stopBtn.Attributes["data-slot"] = "arc-reasoning-block-stop";

        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            Class = ShowStepStatus
                ? "pointer-events-auto inline-flex h-7 cursor-pointer items-center rounded-[12px] border border-border bg-surface px-2.5 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "pointer-events-auto inline-flex h-[28px] cursor-pointer items-center gap-1 rounded-full border border-border bg-surface-muted px-[10px] text-xs font-medium text-foreground transition-colors hover:bg-border/60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = status == ReasoningStatus.Error ? "display:inline-flex;" : "display:none;",
            OnClick = e =>
            {
                e.StopPropagation();
                Retry();
            },
            Children = [new UIText(labels.Retry)],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-reasoning-block-retry";

        var replayBtn = new UIButton
        {
            Ref = _replayBtnRef,
            Class = "pointer-events-auto inline-flex h-[28px] cursor-pointer items-center gap-1 rounded-full border border-border bg-surface-muted px-[10px] text-xs font-medium text-secondary transition-colors hover:text-foreground hover:bg-border/60 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Style = (_showReplay && status is ReasoningStatus.Done or ReasoningStatus.Stopped) ? "display:inline-flex;" : "display:none;",
            OnClick = e =>
            {
                e.StopPropagation();
                Replay();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0 pointer-events-none"),
                new UIText(labels.Replay),
            ],
        };
        replayBtn.Attributes["type"] = "button";
        replayBtn.Attributes["data-slot"] = "arc-reasoning-block-replay";

        var chevronSurface = new DrawingSurface(_paintChevron)
        {
            Ref = _chevronSurfaceRef,
            Measure = static ctx =>
            {
                float sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-reasoning-chevron-size", "--arc-reasoning-icon-size", ReasoningBlockTokens.ChevronSize);
                return new Size(sz, sz);
            },
            ClipToBounds = false,
            Class = "block shrink-0 pointer-events-none",
        };
        chevronSurface.Attributes["aria-hidden"] = "true";
        chevronSurface.Attributes["data-slot"] = "arc-reasoning-block-chevron";

        string rowPad = _variant == ReasoningBlockVariant.Plain ? "px-0" : "px-4";

        var headContent = new Div
        {
            Class = ArcSpecialAiParts.Cn("relative z-10 flex h-full w-full items-center gap-[6px] pointer-events-none", rowPad),
            Children =
            [
                labelGroup,
                new Div
                {
                    Class = "flex shrink-0 items-center gap-[6px] ml-2 mr-[2px] pointer-events-none",
                    Children = [stopBtn, retryBtn, replayBtn],
                },
                chevronSurface,
            ],
        };

        var headRow = new Div
        {
            Ref = _headRowRef,
            Class = "relative w-full",
            Children = [toggleBtn, headContent],
        };
        headRow.Attributes["data-slot"] = "arc-reasoning-block-head";

        // 3. Live 2-line streaming preview clip box (0 DOM rebuilds while streaming!)
        var previewSurface = new DrawingSurface(_paintPreview)
        {
            Ref = _previewSurfaceRef,
            Measure = _measurePreview,
            ClipToBounds = true,
            Role = Role.Image,
            AriaLabel = _previewEngine.Text,
            Class = "block w-full text-[13px] leading-[20px] select-none pointer-events-none",
        };
        previewSurface.Attributes["data-slot"] = "arc-reasoning-block-preview-text";

        var previewClip = new Div
        {
            Ref = _previewClipRef,
            Class = ShowStepStatus ? "-mt-2 mb-2 w-full overflow-hidden" : "w-full overflow-hidden",
            Style = BuildPreviewClipStyle(previewOpen),
            Children =
            [
                new Div
                {
                    Class = ArcSpecialAiParts.Cn("w-full", rowPad),
                    Children =
                    [
                        new Div
                        {
                            Class = ShowStepStatus ? "pl-[30px] pb-1 w-full" : "pl-[26px] pb-[12px] w-full",
                            Children = [previewSurface],
                        },
                    ],
                },
            ],
        };
        previewClip.Attributes["data-slot"] = "arc-reasoning-block-preview";
        previewClip.Attributes["data-open"] = previewOpen ? "true" : "false";
        previewClip.Attributes["aria-hidden"] = previewOpen ? "false" : "true";

        // 4. Expanded reasoning body: retained vertical-rail steps + error surface + Done/Stopped footer with Copy morph
        var stepsSurface = new DrawingSurface(_paintSteps)
        {
            Ref = _stepsSurfaceRef,
            Measure = _measureSteps,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = ReasoningBlockText.PlainText(steps),
            Class = "block w-full text-[13px] leading-[22px] select-none",
        };
        stepsSurface.Attributes["data-slot"] = "arc-reasoning-block-steps";
        stepsSurface.Attributes["data-step-count"] = steps.Count.ToString(CultureInfo.InvariantCulture);

        bool showsError = ShouldShowError();
        var errorSurface = new DrawingSurface(_paintError)
        {
            Ref = _errorSurfaceRef,
            Measure = _measureError,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = _errorEngine.Text,
            Class = "block w-full pb-[6px] select-none",
            Style = showsError ? "display:block;" : "display:none;",
        };
        errorSurface.Attributes["data-slot"] = "arc-reasoning-block-error";
        errorSurface.Attributes["data-visible"] = showsError ? "true" : "false";

        var footerStatusSurface = new DrawingSurface(_paintFooterStatus)
        {
            Ref = _footerStatusRef,
            Measure = _measureFooterStatus,
            ClipToBounds = false,
            Role = Role.Image,
            AriaLabel = _footerStatusEngine.Text,
            Class = "block shrink-0 select-none pointer-events-none",
        };
        footerStatusSurface.Attributes["data-slot"] = "arc-reasoning-block-footer-status";

        var copySurface = new DrawingSurface(_paintCopy)
        {
            Ref = _copySurfaceRef,
            Measure = static _ => new Size(ToolCallTokens.CopyIconSize, ToolCallTokens.CopyIconSize),
            ClipToBounds = false,
            Class = "block size-4 pointer-events-none",
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            AriaLabel = labels.CopyReasoning,
            Class = "inline-flex size-7 cursor-pointer items-center justify-center rounded-[9px] border-0 bg-transparent text-secondary transition-colors hover:bg-surface-muted hover:text-foreground focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnPointerEnter = _ =>
            {
                _copyHovered = true;
                (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
            OnPointerLeave = _ =>
            {
                _copyHovered = false;
                (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            },
            OnClick = _ => CopyReasoning(),
            Children = [copySurface],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-reasoning-block-copy";

        bool showsFooter = ShowFooter(status);
        var footerRow = new Div
        {
            Ref = _footerRef,
            Class = "flex h-[32px] w-full items-center justify-between mt-3 mb-[6px]",
            Style = showsFooter ? "display:flex;" : "display:none;",
            Children = [footerStatusSurface, copyBtn],
        };
        footerRow.Attributes["data-slot"] = "arc-reasoning-block-footer";
        footerRow.Attributes["data-visible"] = showsFooter ? "true" : "false";

        var bodyInner = new Div
        {
            Ref = _bodyInnerRef,
            Class = ArcSpecialAiParts.Cn("flex w-full flex-col pt-[4px] pb-[6px]", rowPad),
            Children = [stepsSurface, errorSurface, footerRow],
        };

        var bodyClip = new Div
        {
            Ref = _bodyClipRef,
            Class = "w-full overflow-hidden",
            Style = BuildBodyClipStyle(bodyOpen),
            Children = [bodyInner],
        };
        bodyClip.Attributes["data-slot"] = "arc-reasoning-block-body";
        bodyClip.Attributes["data-open"] = bodyOpen ? "true" : "false";
        bodyClip.Attributes["aria-hidden"] = bodyOpen ? "false" : "true";

        // 5. Polite screen-reader announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
            AriaLabel = _lastAnnouncement,
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-reasoning-block-announcer";

        string cardClasses = _variant switch
        {
            ReasoningBlockVariant.Plain => "relative flex w-full max-w-2xl flex-col bg-transparent p-0 text-foreground",
            ReasoningBlockVariant.Minimal => "relative flex w-full max-w-2xl flex-col overflow-hidden rounded-[14px] border border-border-subtle bg-surface-muted/40 text-foreground",
            _ => "relative flex w-full max-w-2xl flex-col overflow-hidden rounded-[16px] border border-border bg-surface text-foreground",
        };

        var root = new Div
        {
            Ref = _rootRef,
            Children = [backdrop, headRow, previewClip, bodyClip, announcer],
        };
        ApplyRootDataAttributes(root, status, steps.Count, previewOpen, bodyOpen);

        return ArcSpecialAiParts.Style(root, "arc-reasoning-block", cardClasses, Class, Rest);
    }

    // ------------------------------------------------------------------ Steps Resolution & State Refresh (0 DOM rebuilds!)

    private IReadOnlyList<ReasoningStep> DisplayedSteps()
    {
        string? raw = _reasoning ?? ActiveSimulation?.Text;
        if (raw is not null)
        {
            var parsed = ReasoningBlockText.Parse(raw);
            _parsedCache.Clear();
            for (int i = 0; i < parsed.Count; i++)
            {
                _parsedCache.Add(parsed[i]);
            }
            return _parsedCache;
        }
        return _steps ?? Array.Empty<ReasoningStep>();
    }

    private bool ShowFooter(ReasoningStatus status)
        => status is ReasoningStatus.Done or ReasoningStatus.Stopped || (ShowStepStatus && status == ReasoningStatus.Error);

    private bool ShouldShowError()
        => DisplayedStatus == ReasoningStatus.Error && !string.IsNullOrEmpty(_errorText);

    private bool ShouldShowPreview(IReadOnlyList<ReasoningStep> steps)
    {
        if (DisplayedStatus != ReasoningStatus.Thinking || _isExpanded || steps.Count == 0)
        {
            return false;
        }
        string latest = ReasoningBlockText.Tail(steps[^1].Text, ReasoningBlockTokens.PreviewCharacters);
        return latest.Length > 0;
    }

    private bool ShouldShowBody(IReadOnlyList<ReasoningStep> steps)
        => _isExpanded && (steps.Count > 0 || ShouldShowError());

    private void SetExpanded(bool expanded, bool fromUser)
    {
        if (fromUser)
        {
            if (ShowStepStatus && DisplayedSteps().Count == 0) return;
            _manualExpansion = true;
            CancelTour();
            CancelAutoCollapse();
        }
        if (_isExpanded == expanded)
        {
            return;
        }
        _isExpanded = expanded;

        if (IsMounted)
        {
            var steps = DisplayedSteps();
            var motion = EffectiveMotionLevel;
            _chevronEngine.SetExpanded(expanded, motion, animate: true);
            _previewHeightEngine.SetExpanded(ShouldShowPreview(steps), motion, animate: true);
            _bodyHeightEngine.SetExpanded(ShouldShowBody(steps), motion, animate: true);
            SyncImperativeDom(steps);
            (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            UpdateClock();
        }

        OnExpandedChanged?.Invoke(expanded);
    }

    private void SetHeadHovered(bool hovered)
    {
        if (_headHovered == hovered) return;
        _headHovered = hovered;
        var motion = EffectiveMotionLevel;
        _backdropEngine.SetHovered(hovered, motion);
        _chevronEngine.SetHovered(hovered, motion);
        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        UpdateClock();
    }

    private void RefreshAll(bool animate)
    {
        var steps = DisplayedSteps();
        var status = DisplayedStatus;
        var prevStatus = _lastObservedStatus;
        _lastObservedStatus = status;

        if (status == ReasoningStatus.Thinking && prevStatus != ReasoningStatus.Thinking)
        {
            CancelAutoCollapse();
            CancelTour();
        }
        else if (_autoCollapse && prevStatus == ReasoningStatus.Thinking && status == ReasoningStatus.Done && _isExpanded)
        {
            ScheduleAutoCollapse();
        }

        if (prevStatus == ReasoningStatus.Thinking && ActiveSimulation is { CycleExamples: true } simulation)
        {
            if (status == ReasoningStatus.Done)
            {
                ScheduleTour(simulation, 1050, () =>
                {
                    SetExpanded(true, fromUser: false);
                    ScheduleTour(simulation, 5000, () =>
                    {
                        SetExpanded(false, fromUser: false);
                        ScheduleTour(simulation, 500, simulation.NextExample);
                    });
                });
            }
            else if (status == ReasoningStatus.Stopped)
            {
                ScheduleTour(simulation, 2800, simulation.NextExample);
            }
        }

        SyncVisualEngines(steps, animate);
        SyncImperativeDom(steps);
        UpdateClock();
    }

    private void SyncVisualEngines(IReadOnlyList<ReasoningStep> steps, bool animate)
    {
        var status = DisplayedStatus;
        var labels = EffectiveLabels;
        var tokens = ArcThemeManager.PeekTokens();
        var motion = EffectiveMotionLevel;
        bool thinking = status == ReasoningStatus.Thinking;
        bool isError = status == ReasoningStatus.Error;

        if (_markEngine.Configure(_mark, isError && !ShowStepStatus, motion, animate))
        {
            (_markSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        string label = DisplayedLabel;
        var headColor = ShowStepStatus && !isError ? tokens.TextSecondary : tokens.Foreground;
        if (_labelEngine.Configure(label, headColor, thinking, motion, animate))
        {
            if (_labelSurfaceRef.Current is DrawingSurfaceElement lblEl)
            {
                lblEl.InvalidateLayout();
                lblEl.InvalidatePaint();
            }
        }
        else
        {
            (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        string time = DisplayedTime;
        if (_timeEngine.Configure(time))
        {
            if (_timeSurfaceRef.Current is DrawingSurfaceElement timeEl)
            {
                timeEl.InvalidateLayout();
                timeEl.InvalidatePaint();
            }
        }

        string latest = steps.Count > 0
            ? ReasoningBlockText.Tail(steps[^1].Text, ReasoningBlockTokens.PreviewCharacters)
            : string.Empty;
        _previewEngine.AlignTop = ShowStepStatus;
        if (_previewEngine.Configure(latest, motion, animate))
        {
            (_previewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        if (_stepsEngine.SyncSteps(steps, _isExpanded, motion, animate, ShowStepStatus ? status : null))
        {
            if (_stepsSurfaceRef.Current is DrawingSurfaceElement stepsEl)
            {
                stepsEl.InvalidateLayout();
                stepsEl.InvalidatePaint();
            }
        }

        string? errorMsg = ShouldShowError() ? _errorText : string.Empty;
        if (_errorEngine.Configure(errorMsg))
        {
            if (_errorSurfaceRef.Current is DrawingSurfaceElement errEl)
            {
                errEl.InvalidateLayout();
                errEl.InvalidatePaint();
            }
        }

        bool isDone = status == ReasoningStatus.Done;
        string footerLabel = isDone ? labels.Done : isError ? labels.ErrorFallback : labels.StoppedStatus;
        if (_footerStatusEngine.Configure(isDone, footerLabel, isError && ShowStepStatus))
        {
            if (_footerStatusRef.Current is DrawingSurfaceElement fEl)
            {
                fEl.InvalidateLayout();
                fEl.InvalidatePaint();
            }
        }

        bool showPreview = ShouldShowPreview(steps);
        bool showBody = ShouldShowBody(steps);
        _previewHeightEngine.SetExpanded(showPreview, motion, animate);
        _bodyHeightEngine.SetExpanded(showBody, motion, animate);
        _chevronEngine.SetExpanded(_isExpanded, motion, animate);
    }

    private void SyncImperativeDom(IReadOnlyList<ReasoningStep>? steps = null)
    {
        steps ??= DisplayedSteps();
        var status = DisplayedStatus;
        bool previewOpen = ShouldShowPreview(steps);
        bool bodyOpen = ShouldShowBody(steps);
        bool showsError = ShouldShowError();
        bool showsFooter = ShowFooter(status);

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-status", StatusAttribute(status));
            root.SetAttributeOverride("data-expanded", _isExpanded ? "true" : "false");
            root.SetAttributeOverride("data-variant", VariantAttribute(_variant));
            root.SetAttributeOverride("data-simulating", IsSimulating ? "true" : "false");
            root.SetAttributeOverride("data-step-count", steps.Count.ToString(CultureInfo.InvariantCulture));
            root.SetAttributeOverride("data-preview-open", previewOpen ? "true" : "false");
            root.SetAttributeOverride("data-body-open", bodyOpen ? "true" : "false");
        }

        if (ShowStepStatus)
        {
            var model = ActiveSimulation?.ExampleModel ?? "Claude Opus 5.5";
            _rootRef.Current?.SetAttributeOverride("aria-label", model + " reasoning");
            _alertRef.Current?.SetStyleOverride("display", status == ReasoningStatus.Error ? "flex" : "none");
            _toggleBtnRef.Current?.SetStyleOverride("display", steps.Count > 0 ? "block" : "none");
            _chevronSurfaceRef.Current?.SetStyleOverride("display", steps.Count > 0 ? "block" : "none");
        }
        if (_toggleBtnRef.Current is { } toggle)
        {
            toggle.SetAttributeOverride("aria-expanded", _isExpanded ? "true" : "false");
            toggle.SetAttributeOverride("aria-label", ToggleAccessibleName);
        }

        if (_timeSurfaceRef.Current is { } timeEl)
        {
            timeEl.SetStyleOverride("display", DisplayedTime.Length > 0 ? "block" : "none");
        }

        if (_stopBtnRef.Current is { } stopBtn)
        {
            stopBtn.SetStyleOverride("display", status == ReasoningStatus.Thinking && _allowsStop ? "inline-flex" : "none");
        }

        if (_retryBtnRef.Current is { } retryBtn)
        {
            retryBtn.SetStyleOverride("display", status == ReasoningStatus.Error ? "inline-flex" : "none");
        }

        if (_replayBtnRef.Current is { } replayBtn)
        {
            replayBtn.SetStyleOverride("display", _showReplay && status is ReasoningStatus.Done or ReasoningStatus.Stopped ? "inline-flex" : "none");
        }

        if (_previewSurfaceRef.Current is { } prevSurf)
        {
            prevSurf.SetAttributeOverride("aria-label", _previewEngine.Text);
        }

        if (_stepsSurfaceRef.Current is { } stepsEl)
        {
            stepsEl.SetAttributeOverride("data-step-count", steps.Count.ToString(CultureInfo.InvariantCulture));
            stepsEl.SetAttributeOverride("aria-label", ReasoningBlockText.PlainText(steps));
        }

        if (_errorSurfaceRef.Current is { } errEl)
        {
            errEl.SetStyleOverride("display", showsError ? "block" : "none");
            errEl.SetAttributeOverride("data-visible", showsError ? "true" : "false");
            errEl.SetAttributeOverride("aria-label", _errorEngine.Text);
        }

        if (_footerRef.Current is { } footerEl)
        {
            footerEl.SetStyleOverride("display", showsFooter ? "flex" : "none");
            footerEl.SetAttributeOverride("data-visible", showsFooter ? "true" : "false");
        }

        if (_footerStatusRef.Current is { } footerStEl)
        {
            footerStEl.SetAttributeOverride("aria-label", _footerStatusEngine.Text);
        }

        if (_copyBtnRef.Current is { } copyBtn)
        {
            copyBtn.SetAttributeOverride("aria-label", EffectiveLabels.CopyReasoning);
        }

        SyncPreviewClipImperative(previewOpen);
        SyncBodyClipImperative(bodyOpen);
    }

    private void SyncPreviewClipImperative(bool open)
    {
        if (_previewClipRef.Current is not { } clip) return;
        double p = _previewHeightEngine.Progress;
        double op = _previewHeightEngine.Opacity;
        bool animating = _previewHeightEngine.IsAnimating(EffectiveMotionLevel);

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
        float fullH = ReasoningBlockTokens.PreviewHeight + (ShowStepStatus ? 4f : ReasoningBlockTokens.PreviewMarginBottom);
        if (open && !animating && p >= 0.995)
        {
            clip.SetStyleOverride("max-height", FormattableString.Invariant($"{fullH:0.##}px"));
            clip.SetStyleOverride("opacity", "1");
        }
        else
        {
            float curH = MathF.Max(0f, fullH * (float)p);
            clip.SetStyleOverride("max-height", FormattableString.Invariant($"{curH:0.##}px"));
            clip.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(op, 0.0, 1.0):0.###}"));
        }
    }

    private string BuildPreviewClipStyle(bool open)
    {
        double p = _previewHeightEngine.Progress;
        double op = _previewHeightEngine.Opacity;
        if (!open && p <= 0.005)
        {
            return "display:none;max-height:0px;opacity:0;";
        }
        float fullH = ReasoningBlockTokens.PreviewHeight + (ShowStepStatus ? 4f : ReasoningBlockTokens.PreviewMarginBottom);
        if (open && p >= 0.995)
        {
            return FormattableString.Invariant($"display:block;max-height:{fullH:0.##}px;opacity:1;");
        }
        float curH = MathF.Max(0f, fullH * (float)p);
        return FormattableString.Invariant($"display:block;max-height:{curH:0.##}px;opacity:{Math.Clamp(op, 0.0, 1.0):0.###};");
    }

    private void SyncBodyClipImperative(bool open)
    {
        if (_bodyClipRef.Current is not { } clip) return;
        double p = _bodyHeightEngine.Progress;
        double op = _bodyHeightEngine.Opacity;
        bool animating = _bodyHeightEngine.IsAnimating(EffectiveMotionLevel);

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
        if (_bodyInnerRef.Current is { } bodyEl && bodyEl.BoundingRect.IsFinite && bodyEl.BoundingRect.Height > 10f)
        {
            _bodyNaturalHeight = bodyEl.BoundingRect.Height;
        }

        if (open && !animating && p >= 0.995)
        {
            clip.SetStyleOverride("max-height", "none");
            clip.SetStyleOverride("opacity", "1");
        }
        else
        {
            float targetH = _bodyNaturalHeight > 10f ? _bodyNaturalHeight : EstimateBodyHeight();
            float curH = MathF.Max(0f, targetH * (float)p);
            clip.SetStyleOverride("max-height", FormattableString.Invariant($"{curH:0.##}px"));
            clip.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(op, 0.0, 1.0):0.###}"));
        }
    }

    private string BuildBodyClipStyle(bool open)
    {
        double p = _bodyHeightEngine.Progress;
        double op = _bodyHeightEngine.Opacity;
        if (!open && p <= 0.005)
        {
            return "display:none;max-height:0px;opacity:0;";
        }
        if (open && p >= 0.995)
        {
            return "display:block;max-height:none;opacity:1;";
        }
        float curH = MathF.Max(0f, EstimateBodyHeight() * (float)p);
        return FormattableString.Invariant($"display:block;max-height:{curH:0.##}px;opacity:{Math.Clamp(op, 0.0, 1.0):0.###};");
    }

    private float EstimateBodyHeight()
    {
        float stepsH = _stepsEngine.NaturalHeight > 0f
            ? _stepsEngine.NaturalHeight
            : Math.Max(1, _stepsEngine.StepCount) * 72f;
        float footerH = ShowFooter(DisplayedStatus)
            ? ReasoningBlockTokens.FooterHeight + ReasoningBlockTokens.FooterMarginTop + ReasoningBlockTokens.FooterMarginBottom
            : 0f;
        float errH = ShouldShowError() ? 28f : 0f;
        return MathF.Max(56f, ReasoningBlockTokens.BodyPadTop + stepsH + errH + footerH + ReasoningBlockTokens.BodyPadBottom);
    }

    private void ScheduleTour(ReasoningBlockSimulation simulation, int ms, Action next)
    {
        CancelTour();
        if (_manualExpansion || EffectiveMotionLevel != ArcMotionLevel.Full || Root?.Clock is not { } clock) return;
        _tourTimer = AiVisibleTimer.Schedule(Root, _rootRef, TimeSpan.FromMilliseconds(ms), () =>
        {
            _tourTimer = null;
            if (IsMounted && !_manualExpansion && EffectiveMotionLevel == ArcMotionLevel.Full
                && ReferenceEquals(ActiveSimulation, simulation))
                next();
        });
    }

    private void CancelTour()
    {
        _tourTimer?.Dispose();
        _tourTimer = null;
    }

    private void ScheduleAutoCollapse()
    {
        CancelAutoCollapse();
        if (_autoCollapseDelay <= TimeSpan.Zero || Root?.Clock is not { } clock)
        {
            SetExpanded(false, fromUser: false);
            return;
        }
        _autoCollapseTimer = clock.Schedule(_autoCollapseDelay, () =>
        {
            _autoCollapseTimer = null;
            if (IsMounted && _autoCollapse && DisplayedStatus == ReasoningStatus.Done && _isExpanded)
            {
                SetExpanded(false, fromUser: false);
            }
        });
    }

    private void CancelAutoCollapse()
    {
        _autoCollapseTimer?.Dispose();
        _autoCollapseTimer = null;
    }

    private void Announce(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _lastAnnouncement = text;
        _announcements.Add(text);
        if (_announcerRef.Current is { } el)
        {
            el.SetAttributeOverride("aria-label", text);
        }
    }

    private void ApplyRootDataAttributes(Div root, ReasoningStatus status, int stepCount, bool previewOpen, bool bodyOpen)
    {
        root.Attributes["data-status"] = StatusAttribute(status);
        root.Attributes["data-expanded"] = _isExpanded ? "true" : "false";
        root.Attributes["data-variant"] = VariantAttribute(_variant);
        root.Attributes["data-simulating"] = IsSimulating ? "true" : "false";
        root.Attributes["data-step-count"] = stepCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-preview-open"] = previewOpen ? "true" : "false";
        root.Attributes["data-body-open"] = bodyOpen ? "true" : "false";
    }

    private static string StatusAttribute(ReasoningStatus status) => status switch
    {
        ReasoningStatus.Thinking => "thinking",
        ReasoningStatus.Done => "done",
        ReasoningStatus.Stopped => "stopped",
        ReasoningStatus.Error => "error",
        _ => "idle",
    };

    private static string VariantAttribute(ReasoningBlockVariant variant) => variant switch
    {
        ReasoningBlockVariant.Plain => "plain",
        ReasoningBlockVariant.Minimal => "minimal",
        _ => "card",
    };

    // ------------------------------------------------------------------ Surface Paint Callbacks

    private void PaintBackdropSurface(DrawingSurfacePaintContext ctx)
    {
        if (_headRowRef.Current is { } headEl && headEl.BoundingRect.IsFinite && headEl.BoundingRect.Height > 1f)
        {
            _backdropEngine.HeadHeight = headEl.BoundingRect.Height;
        }
        _backdropEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _variant);
    }

    private void PaintMarkSurface(DrawingSurfacePaintContext ctx)
        => _markEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _markColor, _icons);

    private void ApplyLabelStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-reasoning-label-size",
            "--arc-reasoning-label-line-height",
            ReasoningBlockTokens.LabelFontSize,
            ReasoningBlockTokens.LabelLineHeight);
        _labelEngine.FontSize = fs;
        _labelEngine.LineHeight = lh;
    }

    private void ApplyTimeStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-reasoning-label-size",
            "--arc-reasoning-label-line-height",
            ReasoningBlockTokens.LabelFontSize,
            ReasoningBlockTokens.LabelLineHeight);
        _timeEngine.FontSize = fs;
        _timeEngine.LineHeight = lh;
    }

    private void ApplyPreviewStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-reasoning-preview-size",
            "--arc-reasoning-preview-line-height",
            ReasoningBlockTokens.PreviewFontSize,
            ReasoningBlockTokens.PreviewLineHeight);
        _previewEngine.FontSize = fs;
        _previewEngine.LineHeight = lh;
    }

    private void ApplyStepsStyle(AwAUI.Css.ComputedStyle? style)
    {
        var (fs, lh) = ToolCallTokens.ResolveFontMetrics(
            style,
            "--arc-reasoning-step-size",
            "--arc-reasoning-step-line-height",
            ReasoningBlockTokens.StepFontSize,
            ReasoningBlockTokens.StepTextLineHeight);
        _stepsEngine.FontSize = fs;
        _stepsEngine.LineHeight = lh;
    }

    private void PaintLabelSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyLabelStyle(ctx.Style);
        _labelEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens().TextMuted, EffectiveMotionLevel);
    }

    private void PaintTimeSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyTimeStyle(ctx.Style);
        _timeEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
    }

    private void PaintChevronSurface(DrawingSurfacePaintContext ctx)
    {
        float sz = MathF.Min(ctx.ContentBox.Width, ctx.ContentBox.Height);
        if (sz <= 0.5f) sz = ToolCallTokens.ResolveIconSize(ctx.Style, "--arc-reasoning-chevron-size", "--arc-reasoning-icon-size", ReasoningBlockTokens.ChevronSize);
        _chevronEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons, sz);
    }

    private void PaintPreviewSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyPreviewStyle(ctx.Style);
        _previewEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
    }

    private void PaintStepsSurface(DrawingSurfacePaintContext ctx)
    {
        ApplyStepsStyle(ctx.Style);
        _stepsEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _variant, EffectiveMotionLevel, _icons);
    }

    private void PaintErrorSurface(DrawingSurfacePaintContext ctx)
        => _errorEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), ctx.Style);

    private void PaintFooterStatusSurface(DrawingSurfacePaintContext ctx)
        => _footerStatusEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _icons, ctx.Style);

    private void PaintCopySurface(DrawingSurfacePaintContext ctx)
        => _copyEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _copyHovered, _icons);

    private void InvalidateAllSurfaces()
    {
        (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_markSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_timeSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_previewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_stepsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_errorSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_footerStatusRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 idle timers, 0 DOM rebuilds!)

    private bool NeedsLiveTimer()
    {
        if (ActiveSimulation is { } sim)
        {
            return sim.IsPlaying;
        }
        return DisplayedStatus == ReasoningStatus.Thinking && EffectiveElapsed is null;
    }

    private bool NeedsClock()
    {
        if (!IsMounted) return false;
        if (NeedsLiveTimer()) return true;
        var motion = EffectiveMotionLevel;
        return _labelEngine.IsAnimating(motion)
            || _markEngine.IsAnimating(motion)
            || _chevronEngine.IsAnimating(motion)
            || _backdropEngine.IsAnimating(motion)
            || _previewHeightEngine.IsAnimating(motion)
            || _bodyHeightEngine.IsAnimating(motion)
            || _previewEngine.IsAnimating(motion)
            || _stepsEngine.IsAnimating(motion)
            || _copyEngine.IsAnimating(motion);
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
        if (!DemoViewport.Enabled && IsSimulating && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && _autoPlay && IsSimulating &&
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
            if (_frameTimer is null)
            {
                _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StepEngines(double dt, ArcMotionLevel motion)
    {
        // 1. Live simulation or live seconds counter (runs at every motion level, 1:1 with TKCode.Arc MinimumLevel = Off)
        if (ActiveSimulation is { IsPlaying: true } sim)
        {
            sim.Advance(TimeSpan.FromSeconds(dt));
        }
        else if (ActiveSimulation is null && DisplayedStatus == ReasoningStatus.Thinking && EffectiveElapsed is null)
        {
            long before = (long)_counted;
            _counted += dt;
            if ((long)_counted != before)
            {
                string time = DisplayedTime;
                if (_timeEngine.Configure(time))
                {
                    if (_timeSurfaceRef.Current is DrawingSurfaceElement timeEl)
                    {
                        timeEl.InvalidateLayout();
                        timeEl.InvalidatePaint();
                    }
                }
                if (_timeSurfaceRef.Current is { } tNode)
                {
                    tNode.SetStyleOverride("display", time.Length > 0 ? "block" : "none");
                }
                if (_toggleBtnRef.Current is { } toggle)
                {
                    toggle.SetAttributeOverride("aria-label", ToggleAccessibleName);
                }
            }
        }

        // 2. Visual retained surface engines (0 DOM rebuilds!)
        if (_labelEngine.Step(dt, motion))
        {
            (_labelSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_markEngine.Step(dt, motion))
        {
            (_markSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_chevronEngine.Step(dt, motion))
        {
            (_chevronSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_backdropEngine.Step(dt, motion))
        {
            (_backdropRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_previewHeightEngine.Step(dt, motion))
        {
            SyncPreviewClipImperative(_previewHeightEngine.IsExpanded);
        }
        if (_bodyHeightEngine.Step(dt, motion))
        {
            SyncBodyClipImperative(_bodyHeightEngine.IsExpanded);
        }
        if (_previewEngine.Step(dt, motion))
        {
            (_previewSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_stepsEngine.Step(dt, motion))
        {
            (_stepsSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_copyEngine.Step(dt, motion))
        {
            (_copySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }
}
