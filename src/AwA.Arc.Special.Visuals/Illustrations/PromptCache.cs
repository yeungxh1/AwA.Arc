using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Animated explainer of prompt caching matching official <c>TKCode.Arc.PromptCache</c> 1:1.
/// Up to four requests share a prompt prefix (tool schemas, instructions, knowledge base, chat history)
/// and add a new message each. The first processes every segment in one steady sweep and carries the
/// prefix into the cache panel where a time-to-live ring fills; later requests read the prefix back
/// under one passing band and only process their message while tokens, cost and first-token time roll down.
/// Toggling the edit button breaks the prefix match at that segment on the next request, raising a warning
/// break marker and re-storing the changed suffix. Continuous 60fps animations paint via
/// <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class PromptCache : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly IReadOnlyList<PromptCacheSegment> s_defaultSegments = PromptCacheDefaults.CreateSegments();
    private static readonly IReadOnlyList<PromptCacheRequest> s_defaultRequests = PromptCacheDefaults.CreateRequests();
    private static readonly PromptCacheModel s_defaultModel = PromptCacheDefaults.CreateModel();

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _statsRef = new();
    private readonly State<int> _chromeRev = new(0);

    private readonly PromptCacheEngine _engine = new();
    private readonly PromptCachePainter _painter = new();
    private Action<DrawingSurfacePaintContext>? _paintStageDelegate;
    private Action<DrawingSurfacePaintContext>? _paintStatsDelegate;

    private bool _configured;
    private double _speed = 1.0;
    private bool _userSetSpeed;
    private double _measuredContentWidth = 694.0;
    private float _stageHeight = 382f;
    private float _statsHeight = 68f;
    private bool _resizeScheduled;
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private IDisposable? _resizeTimer;
    private Action? _onFrameTickAction;
    private Action? _onResizeSyncAction;

    // Chrome snapshot so DOM rebuilds only on discrete control changes
    private bool _lastChromePlaying;
    private bool _lastChromeFinished;
    private bool _lastChromeCanStep;
    private bool _lastChromeArmed;

    // ------------------------------------------------------------------ Public Props (Official + Backwards-Compatible)

    /// <summary>Card title (default "Prompt cache").</summary>
    public string Title { get; set; } = "Prompt cache";

    /// <summary>Model name shown in the header when <see cref="Model"/> is not set (default "Nimbus 4 Pro").</summary>
    public string ModelName { get; set; } = PromptCacheDefaults.ModelName;

    /// <summary>Structured model descriptor (name, custom mark, mark color). Overrides <see cref="ModelName"/>.</summary>
    public PromptCacheModel? Model { get; set; }

    /// <summary>When true, hides the model mark and name from the header.</summary>
    public bool HideModel { get; set; }

    /// <summary>The stable prefix segments in prompt order. Null or empty uses the built-in 4-segment story.</summary>
    public IReadOnlyList<PromptCacheSegment>? Segments { get; set; }

    /// <summary>Up to four requests per round. Null or empty uses the built-in 4-question story.</summary>
    public IReadOnlyList<PromptCacheRequest>? Requests { get; set; }

    /// <summary>Dollars per million tokens (input / cache write / cache read). Null uses $3.00 / $3.75 / $0.30.</summary>
    public PromptCachePricing? Pricing { get; set; }

    /// <summary>Simulated seconds the cache lives after its last use (default 300).</summary>
    public double TtlSeconds { get; set; } = PromptCacheDefaults.Ttl;

    /// <summary>Optional alias for <see cref="TtlSeconds"/> matching official <c>TKCode.Arc.PromptCache.Ttl</c>.</summary>
    public double? Ttl { get; set; }

    /// <summary>Id of the segment the edit toggle invalidates (default "rules"). Null or unmatched hides the toggle.</summary>
    public string? ChangeSegmentId { get; set; } = PromptCacheDefaults.ChangeSegmentId;

    /// <summary>Optional initial/controlled armed state for the prefix edit toggle.</summary>
    public bool IsChangeArmed { get; set; }

    /// <summary>Custom TTFT estimator (seconds from processed and cached tokens). Null uses the built-in model.</summary>
    public PromptCacheFirstTokenEstimator? FirstTokenEstimator { get; set; }

    /// <summary>Localized or customized copy.</summary>
    private PromptCacheLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public PromptCacheLabels Labels
    {
        get => _labelsOverride ?? PromptCacheLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Localized or customized playback button labels.</summary>
    private PromptCachePlaybackLabels? _playbacklabelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public PromptCachePlaybackLabels PlaybackLabels
    {
        get => _playbacklabelsOverride ?? PromptCachePlaybackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _playbacklabelsOverride = value; }
    }

    /// <summary>Starts playback automatically on mount in Full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Loops into a new round after the cache expires (default true, matching official Arc).</summary>
    public bool IsLooping { get; set; } = true;

    /// <summary>Story playback speed multiplier (0..4, default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Whether header playback buttons (Play/Pause, Step, Restart) are shown (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Optional fixed card width in pixels (e.g. 420 for narrow layout). Default responsive up to 744px.</summary>
    public float? Width { get; set; }

    /// <summary>Optional per-instance motion level override (e.g. <see cref="ArcMotionLevel.Reduced"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Backwards-compatible request completion callback: (requestIndex, state, costDollars).</summary>
    public Action<int, PromptCacheState, double>? OnRequestCompleted { get; set; }

    /// <summary>Rich official request completion callback with the full <see cref="PromptCacheResult"/>.</summary>
    public Action<PromptCacheResult>? OnRequestResult { get; set; }

    /// <summary>Raised when the cache expires.</summary>
    public Action? OnExpired { get; set; }

    /// <summary>Raised whenever the armed state of the edit toggle changes (including automatic reset when consumed).</summary>
    public Action<bool>? OnChangeArmedChanged { get; set; }

    /// <summary>Raised whenever <see cref="IsPlaying"/> changes.</summary>
    public Action<bool>? OnPlayingChanged { get; set; }

    /// <summary>Raised on mount with this live <see cref="PromptCache"/> instance for imperative playback control.</summary>
    public Action<PromptCache>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Live State & Imperative API

    public PromptCacheState CacheState => _engine.CacheState;
    public IReadOnlyList<PromptCacheResult> Results => _engine.Results;
    public bool IsPlaying => _engine.IsPlaying;
    public bool IsStepping => _engine.IsStepping;
    public bool IsFinished => _engine.IsFinished;
    public bool CanStep => _engine.CanStep;
    public bool ChangeArmed => _engine.IsChangeArmed;
    public double StoryTime => _engine.StoryTime;
    public double SimulatedTime => _engine.SimulatedTime;
    public double RingShown => _engine.RingShown;
    public bool IsLow => _engine.IsLow;
    public string Caption => _engine.Caption;
    public int HoveredRow => _engine.HoveredRow;
    public int HoveredSegment => _engine.HoveredSegment;
    public PromptCacheWidthMode WidthMode => _painter.LastMode;

    internal PromptCacheEngine Engine => _engine;

    private PromptCacheLabels EffectiveLabels =>
        _labelsOverride ?? PromptCacheLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private PromptCachePlaybackLabels EffectivePlaybackLabels =>
        _playbacklabelsOverride ?? PromptCachePlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotion => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsTravelEnabled => EffectiveMotion == ArcMotionLevel.Full;
    private double EffectiveSpeed => _userSetSpeed ? _speed : ClampSpeed(Speed);

    private PromptCacheModel? EffectiveModel
    {
        get
        {
            if (HideModel) return null;
            if (Model is not null) return Model;
            if (string.IsNullOrEmpty(ModelName)) return null;
            return string.Equals(ModelName, s_defaultModel.Name, StringComparison.Ordinal)
                ? s_defaultModel
                : new PromptCacheModel(ModelName, ArcIcons.Sparkles);
        }
    }

    public PromptCache()
    {
        _engine.RequestCompleted = HandleEngineRequestCompleted;
        _engine.Expired = HandleEngineExpired;
        _engine.ChangeArmedChanged = HandleEngineArmedChanged;
        _engine.PlayingChanged = p => OnPlayingChanged?.Invoke(p);
        _engine.ChromeChanged = SyncChromeIfNeeded;
    }

    protected override void OnMount()
    {
        _speed = ClampSpeed(Speed);
        if (Width is { } w && w > 0f)
        {
            _measuredContentWidth = Math.Max(160.0, w - 50.0);
        }

        EnsureConfigured();
        if (IsChangeArmed && !_engine.IsChangeArmed)
        {
            _engine.SetChangeArmed(true, notify: false);
        }

        var mode = PromptCacheMath.ModeForContentWidth(_measuredContentWidth);
        _stageHeight = _painter.MeasureStageHeight(null, (float)_measuredContentWidth, _engine);
        _statsHeight = PromptCachePainter.EstimateStatsHeight(mode);

        if (_engine.Rows.Length > 0 && _engine.Segments.Length > 0)
        {
            if (!IsTravelEnabled)
            {
                // Official Explainer behavior: Reduced/Off motion opens directly on the finished round
                _engine.JumpToEnd();
            }
            else if (AutoPlay)
            {
                _engine.Play(notify: false);
            }
        }

        SyncChromeSnapshot();
        OnReady?.Invoke(this);
        UpdateLoop();
    }

    protected override void OnUnmount()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _resizeTimer?.Dispose();
        _resizeTimer = null;
        _resizeScheduled = false;
    }

    /// <summary>Plays the story from its current time (or restarts if finished).</summary>
    public void Play()
    {
        EnsureConfigured();
        _engine.Play(notify: true);
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Pauses the story clock where it is.</summary>
    public void Pause()
    {
        EnsureConfigured();
        _engine.Pause(notify: true);
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Sends the next request and pauses once its numbers finish rolling.</summary>
    public void StepForward()
    {
        EnsureConfigured();
        _engine.StepForward();
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Restarts the round from an empty cache (keeps playing state if paused).</summary>
    public void Restart()
    {
        EnsureConfigured();
        _engine.Restart(notify: true);
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Sets the playback speed multiplier (0..4).</summary>
    public void SetSpeed(double speed)
    {
        _userSetSpeed = true;
        _speed = ClampSpeed(speed);
        UpdateLoop();
    }

    /// <summary>Arms or clears the prefix edit for the next request.</summary>
    public void SetChangeArmed(bool armed)
    {
        EnsureConfigured();
        _engine.SetChangeArmed(armed, notify: true);
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Advances the story clock deterministically by <paramref name="seconds"/> (tests &amp; visual snapshots).</summary>
    public void AdvanceStory(double seconds)
    {
        EnsureConfigured();
        _engine.Advance(seconds);
        SyncChromeIfNeeded();
        InvalidateSurfaces();
    }

    /// <summary>Jumps directly to the end of the current round.</summary>
    public void JumpToEnd()
    {
        EnsureConfigured();
        _engine.JumpToEnd();
        SyncChromeIfNeeded();
        InvalidateSurfaces();
    }

    /// <summary>Sets the hovered row and segment programmatically (tests &amp; visual snapshots).</summary>
    public void SetHoveredSegment(int row, int segment, bool instant = false)
    {
        EnsureConfigured();
        _engine.SetHover(row, segment, instant);
        InvalidateSurfaces();
        UpdateLoop();
    }

    // ------------------------------------------------------------------ Internal Engine & Loop Wiring

    private void EnsureConfigured()
    {
        if (_configured)
        {
            _engine.SetLooping(IsLooping);
            _engine.SetMotionLevel(IsTravelEnabled);
            _engine.SetLabels(EffectiveLabels);
            return;
        }
        _configured = true;
        if (Width is { } w && w > 0f)
        {
            _measuredContentWidth = Math.Max(160.0, w - 50.0);
        }
        var segs = Segments is { Count: > 0 } s ? s : s_defaultSegments;
        var reqs = Requests is { Count: > 0 } r ? r : s_defaultRequests;
        var pricing = Pricing ?? PromptCacheDefaults.CreatePricing();
        var estimator = FirstTokenEstimator ?? PromptCacheMath.DefaultFirstToken;
        _engine.Configure(
            segs,
            reqs,
            pricing,
            estimator,
            Ttl ?? TtlSeconds,
            ChangeSegmentId,
            EffectiveLabels,
            IsTravelEnabled,
            IsLooping);
        var mode = PromptCacheMath.ModeForContentWidth(_measuredContentWidth);
        _stageHeight = _painter.MeasureStageHeight(null, (float)_measuredContentWidth, _engine);
        _statsHeight = PromptCachePainter.EstimateStatsHeight(mode);
    }

    private void HandleEngineRequestCompleted(PromptCacheResult result)
    {
        OnRequestResult?.Invoke(result);
        if (OnRequestCompleted is not null)
        {
            var legacyState = result.Kind switch
            {
                PromptCacheRequestKind.Hit => PromptCacheState.Hit,
                PromptCacheRequestKind.Partial => PromptCacheState.Invalidated,
                _ => result.IsCold ? PromptCacheState.Warm : PromptCacheState.Writing,
            };
            OnRequestCompleted.Invoke(result.Index, legacyState, result.Cost);
        }
    }

    private void HandleEngineExpired()
    {
        OnExpired?.Invoke();
    }

    private void HandleEngineArmedChanged(bool armed)
    {
        OnChangeArmedChanged?.Invoke(armed);
    }

    private void UpdateLoop()
    {
        if (!IsMounted) return;
        if (_engine.WantsFrames(EffectiveSpeed))
        {
            if (_timer is null && Root?.Clock is { } clock)
            {
                _onFrameTickAction ??= OnFrameTick;
                _timer = clock.Schedule(s_frameStep, _onFrameTickAction);
            }
        }
        else
        {
            _viewport?.Cancel();
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void OnFrameTick()
    {
        _timer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && !_engine.IsStepping &&
            (_viewport ??= new(_stageRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        bool keepGoing = _engine.Tick(s_frameStep.TotalSeconds, EffectiveSpeed);
        InvalidateSurfaces();
        SyncChromeIfNeeded();

        if (keepGoing && Root?.Clock is { } clock)
        {
            _onFrameTickAction ??= OnFrameTick;
            _timer = clock.Schedule(s_frameStep, _onFrameTickAction);
        }
    }

    private void InvalidateSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SyncChromeSnapshot()
    {
        _lastChromePlaying = _engine.IsPlaying;
        _lastChromeFinished = _engine.IsFinished;
        _lastChromeCanStep = _engine.CanStep;
        _lastChromeArmed = _engine.IsChangeArmed;
    }

    private void SyncChromeIfNeeded()
    {
        if (!IsMounted) return;
        bool playing = _engine.IsPlaying;
        bool finished = _engine.IsFinished;
        bool canStep = _engine.CanStep;
        bool armed = _engine.IsChangeArmed;
        if (playing == _lastChromePlaying
            && finished == _lastChromeFinished
            && canStep == _lastChromeCanStep
            && armed == _lastChromeArmed)
        {
            return;
        }
        _lastChromePlaying = playing;
        _lastChromeFinished = finished;
        _lastChromeCanStep = canStep;
        _lastChromeArmed = armed;
        _chromeRev.Update(static v => v + 1);
    }

    private void ScheduleResizeSync(double contentWidth, float requiredStageHeight, float requiredStatsHeight)
    {
        bool widthChanged = Math.Abs(contentWidth - _measuredContentWidth) > 2.0;
        bool stageChanged = MathF.Abs(requiredStageHeight - _stageHeight) > 1.5f;
        bool statsChanged = MathF.Abs(requiredStatsHeight - _statsHeight) > 1.5f;
        if (!widthChanged && !stageChanged && !statsChanged) return;

        _measuredContentWidth = contentWidth;
        _stageHeight = requiredStageHeight;
        _statsHeight = requiredStatsHeight;

        if (_resizeScheduled || !IsMounted || Root?.Clock is null) return;
        _resizeScheduled = true;
        _resizeTimer?.Dispose();
        _onResizeSyncAction ??= OnResizeSyncTimer;
        _resizeTimer = Root.Clock.Schedule(TimeSpan.FromMilliseconds(1), _onResizeSyncAction);
    }

    private void OnResizeSyncTimer()
    {
        _resizeTimer = null;
        _resizeScheduled = false;
        if (IsMounted)
        {
            _chromeRev.Update(static v => v + 1);
        }
    }

    // ------------------------------------------------------------------ Pointer Hover

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);

        int hitRow = -1;
        int hitSeg = -1;
        var boxes = _painter.HitBoxes;
        for (int i = 0; i < boxes.Count; i++)
        {
            if (boxes[i].Bounds.Contains(local))
            {
                hitRow = boxes[i].RowIndex;
                hitSeg = boxes[i].SegmentIndex;
                break;
            }
        }
        if (hitRow != _engine.HoveredRow || hitSeg != _engine.HoveredSegment)
        {
            _engine.SetHover(hitRow, hitSeg);
            InvalidateSurfaces();
            UpdateLoop();
        }
    }

    private void HandleStagePointerLeave(PointerEvent _)
    {
        if (_engine.HoveredRow == -1) return;
        _engine.SetHover(-1, -1);
        InvalidateSurfaces();
        UpdateLoop();
    }

    private static double ClampSpeed(double value) => double.IsFinite(value) ? Math.Clamp(value, 0.0, 4.0) : 1.0;

    // ------------------------------------------------------------------ Build

    protected override Node Build()
    {
        _ = _chromeRev.Value;
        _ = _labelsOverride is null ? PromptCacheLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _ = _playbacklabelsOverride is null ? PromptCachePlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureConfigured();

        var labels = EffectiveLabels;
        var playbackLabels = EffectivePlaybackLabels;
        var model = EffectiveModel;
        bool hasData = _engine.Rows.Length > 0 && _engine.Segments.Length > 0;
        double contentW = Width is { } ew && ew > 0f ? Math.Max(160.0, ew - 50.0) : _measuredContentWidth;
        var mode = PromptCacheMath.ModeForContentWidth(contentW);
        bool isCompact = mode == PromptCacheWidthMode.Compact;
        bool isTiny = contentW < 260.0;

        // 1. Header: Title + Model line (left) and 36px circular playback buttons (right)
        var titleBlock = new UIText(Title)
        {
            Class = "text-base font-medium text-foreground truncate",
            Style = "line-height: 17.6px; letter-spacing: -0.16px;",
        };

        var modelLineChildren = new NodeList();
        if (model is not null)
        {
            var markGlyph = ArcSpecialParts.Glyph(model.Mark ?? ArcIcons.Sparkles, "size-3.5 shrink-0");
            if (model.MarkColor is { } mc)
            {
                markGlyph.Style = $"color: {Oklch.ToCssHex(mc)};";
            }
            else
            {
                markGlyph.Class = "size-3.5 shrink-0 text-series-1";
            }
            modelLineChildren.Add(new Div
            {
                Class = "inline-flex items-center",
                Style = "gap: 6px;",
                Children =
                [
                    markGlyph,
                    new UIText(model.Name) { Class = "text-sm text-secondary", Style = "line-height: 19.6px;" },
                ],
            });
            if (!isCompact)
            {
                modelLineChildren.Add(new Div
                {
                    Class = "rounded-pill bg-muted shrink-0",
                    Style = "width: 3px; height: 3px;",
                });
            }
        }
        modelLineChildren.Add(new UIText(labels.TtlNote(_engine.Ttl))
        {
            Class = "text-sm text-secondary",
            Style = "line-height: 19.6px;",
        });

        var modelLine = new Div
        {
            Class = isCompact ? "flex flex-col items-start" : "flex flex-wrap items-center",
            Style = isCompact ? "gap: 0px;" : "gap: 8px;",
            Children = modelLineChildren,
        };

        var headerLeft = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col",
            Style = "gap: 4px;",
            Children = [titleBlock, modelLine],
        };

        var headerChildren = new NodeList { headerLeft };
        if (AreControlsVisible)
        {
            string playAria = _engine.IsPlaying
                ? playbackLabels.Pause
                : _engine.IsFinished ? playbackLabels.Replay : playbackLabels.Play;
            var playBtn = BuildIconButton(
                _engine.IsPlaying ? ArcIcons.Pause : ArcIcons.Play,
                playAria,
                "arc-prompt-cache-play",
                disabled: !hasData,
                onClick: () =>
                {
                    if (_engine.IsPlaying) Pause();
                    else Play();
                });

            var stepBtn = BuildIconButton(
                PromptCacheIcons.StepForward,
                playbackLabels.Step,
                "arc-prompt-cache-step",
                disabled: !hasData || !_engine.CanStep,
                onClick: StepForward);

            var restartBtn = BuildIconButton(
                ArcIcons.RotateCcw,
                playbackLabels.Restart,
                "arc-prompt-cache-restart",
                disabled: !hasData,
                onClick: Restart);

            headerChildren.Add(new Div
            {
                Class = "flex items-center shrink-0",
                Style = isTiny ? "gap: 8px; margin-top: 12px;" : "gap: 8px;",
                Children = [playBtn, stepBtn, restartBtn],
            });
        }

        var header = new Div
        {
            Class = isTiny ? "flex flex-col items-start" : "flex items-start justify-between",
            Style = isTiny ? "" : "gap: 16px;",
            Children = headerChildren,
        };

        // 2. Unified Stage DrawingSurface (Legend + Split Table & Cache Panel + Caption + Flight Overlay + Hover)
        _paintStageDelegate ??= PaintStageSurface;
        _paintStatsDelegate ??= PaintStatsSurface;
        float stageH = MathF.Max(220f, MathF.Ceiling(_stageHeight));
        var stageSurface = new DrawingSurface(_paintStageDelegate)
        {
            Ref = _stageRef,
            Height = stageH,
            ClipToBounds = false,
            Style = FormattableString.Invariant($"width: 100%; height: {stageH:0.##}px;"),
            Class = "block w-full",
            OnPointerMove = HandleStagePointerMove,
            OnPointerLeave = HandleStagePointerLeave,
        };
        stageSurface.Attributes["data-slot"] = "arc-prompt-cache-stage";

        // 3. Hairline divider
        var divider = new Div
        {
            Class = "w-full bg-border-subtle",
            Style = "height: 1px;",
        };

        // 4. Footer: Rolling Statistics DrawingSurface + Edit segment toggle button
        float statsH = MathF.Max(66f, MathF.Ceiling(_statsHeight));
        float statsW = isCompact ? (float)contentW : MathF.Min(408f, (float)contentW);
        var statsSurface = new DrawingSurface(_paintStatsDelegate)
        {
            Ref = _statsRef,
            Width = statsW,
            Height = statsH,
            ClipToBounds = false,
            Style = isCompact
                ? FormattableString.Invariant($"width: 100%; height: {statsH:0.##}px;")
                : FormattableString.Invariant($"width: {statsW:0.##}px; height: {statsH:0.##}px;"),
            Class = "block shrink-0",
        };
        statsSurface.Attributes["data-slot"] = "arc-prompt-cache-stats";

        var footerChildren = new NodeList { statsSurface };
        bool showToggle = _engine.ChangeIndex >= 0 && _engine.ChangeIndex < _engine.Segments.Length;
        if (showToggle)
        {
            bool armed = _engine.IsChangeArmed;
            var tokens = ArcThemeManager.PeekTokens();
            string toggleLabel = labels.ChangeToggle(_engine.Segments[_engine.ChangeIndex].Label);
            var toggleIcon = ArcSpecialParts.Glyph(ArcIcons.PenLine, "shrink-0 pointer-events-none");
            toggleIcon.Style = FormattableString.Invariant(
                $"width: 15px; height: 15px; color: {Oklch.ToCssHex(armed ? tokens.AccentStrong : tokens.TextSecondary)};");
            string armedStyle = armed
                ? FormattableString.Invariant(
                    $"height: 36px; padding: 0 12px; gap: 8px; line-height: 19.6px; background-color: {Oklch.ToCssHex(tokens.AccentSubtle)}; border-color: {Oklch.ToCssHex(tokens.AccentStrong)}; color: {Oklch.ToCssHex(tokens.AccentStrong)};")
                : "height: 36px; padding: 0 12px; gap: 8px; line-height: 19.6px;";
            var toggleBtn = new UIButton
            {
                AriaLabel = toggleLabel,
                Class = ArcSpecialParts.Cn(
                    "inline-flex items-center justify-center rounded-control border text-sm font-medium cursor-pointer select-none transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    armed
                        ? "hover:bg-surface-muted"
                        : "bg-surface border-border text-secondary hover:bg-surface-muted",
                    isCompact ? "w-full" : "shrink-0"),
                Style = armedStyle,
                OnClick = _ => SetChangeArmed(!_engine.IsChangeArmed),
                Children =
                [
                    toggleIcon,
                    new UIText(toggleLabel) { Class = "text-foreground font-medium", Style = "line-height: 19.6px;" },
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["aria-pressed"] = armed ? "true" : "false";
            toggleBtn.Attributes["data-slot"] = "arc-prompt-cache-invalidate";
            footerChildren.Add(toggleBtn);
        }

        bool footerBeside = mode == PromptCacheWidthMode.Wide;
        var footer = new Div
        {
            Class = footerBeside
                ? "flex flex-wrap items-end justify-between"
                : "flex flex-col items-start",
            Style = footerBeside ? "gap: 16px 24px;" : "gap: 16px;",
            Children = footerChildren,
        };

        var root = new Div
        {
            Style = Width is { } fixedW && fixedW > 0f
                ? FormattableString.Invariant($"width: {fixedW:0.##}px; padding: 24px; gap: 20px;")
                : "width: 100%; max-width: 744px; padding: 24px; gap: 20px;",
            Children =
            [
                header,
                stageSurface,
                divider,
                footer,
            ],
        };
        root.Attributes["aria-label"] = labels.CardName(Title);

        return ArcSpecialParts.Style(
            root,
            "arc-prompt-cache",
            "flex flex-col rounded-surface border border-border bg-surface",
            Class,
            Rest);
    }

    private void PaintStageSurface(DrawingSurfacePaintContext ctx)
    {
        float reqH = _painter.PaintStage(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            _engine,
            ArcThemeManager.PeekTokens());
        if (ctx.ContentBox.Width > 32f)
        {
            var prevMode = PromptCacheMath.ModeForContentWidth(_measuredContentWidth);
            var nextMode = PromptCacheMath.ModeForContentWidth(ctx.ContentBox.Width);
            float targetStatsH = nextMode != prevMode
                ? PromptCachePainter.EstimateStatsHeight(nextMode)
                : _statsHeight;
            ScheduleResizeSync(ctx.ContentBox.Width, reqH, targetStatsH);
        }
    }

    private void PaintStatsSurface(DrawingSurfacePaintContext ctx)
    {
        double contentW = Width is { } ew && ew > 0f ? Math.Max(160.0, ew - 50.0) : _measuredContentWidth;
        var curMode = PromptCacheMath.ModeForContentWidth(contentW);
        float reqStatsH = _painter.PaintStats(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            _engine,
            ArcThemeManager.PeekTokens(),
            curMode);
        if (MathF.Abs(reqStatsH - _statsHeight) > 1.5f)
        {
            ScheduleResizeSync(_measuredContentWidth, _stageHeight, reqStatsH);
        }
    }

    private static UIButton BuildIconButton(
        SvgDocument icon,
        string ariaLabel,
        string slot,
        bool disabled,
        Action onClick)
    {
        var glyph = ArcSpecialParts.Glyph(icon, "size-4 shrink-0 pointer-events-none");
        var btn = new UIButton
        {
            AriaLabel = ariaLabel,
            Disabled = disabled,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center justify-center rounded-pill border border-border bg-surface text-foreground transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                disabled ? "opacity-40 cursor-default" : "hover:bg-surface-muted cursor-pointer"),
            Style = "width: 36px; height: 36px; padding: 0;",
            OnClick = _ => { if (!disabled) onClick(); },
            Children = [glyph],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["title"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
