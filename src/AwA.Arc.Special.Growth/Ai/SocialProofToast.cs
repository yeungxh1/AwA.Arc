using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Depth-stacked live social proof notifications for landing and pricing pages
/// (1:1 fidelity rebuild of official <c>TKCode.Arc.SocialProofToast</c>) engineered for extreme performance
/// with strictly 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Single retained <see cref="DrawingSurface"/> rendering the depth-stacked toast deck, avatar/monogram/logo marks, single-line title, meta/time + verified badge row, dismiss button, and subtle bottom dwell progress hairline.</item>
///   <item>Bounce-free <c>MoveSpring (0.24 s, bounce 0)</c> for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.</item>
///   <item>Hover and keyboard focus pause the dwell countdown while preserving remaining time and fan the stack out; <c>Escape</c> dismisses the focused or front toast and announces politely via <c>aria-live="polite"</c>.</item>
///   <item>Supports real event feeds (<see cref="Events"/>), <see cref="Push"/> for live incoming events, <see cref="Simulation"/> passes with non-drifting relative times, <see cref="Prefill"/>, <see cref="Limit"/>, <see cref="Loop"/>, <see cref="Labels"/> localization, Light/Dark OKLCH parity, and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class SocialProofToast : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly SocialProofEvent[] s_defaultEvents =
    [
        new("sp-1", "Claire Bennett", "started a Pro trial", "San Francisco", "Just now", SocialProofActor.Person, true, "Verified"),
        new("sp-2", "Northwind Labs", "upgraded to 16 seats", "Team plan", "3 min ago", SocialProofActor.Company, true, "Verified purchase"),
        new("sp-3", "Kenji Takahashi", "deployed 4 AI agents", "Tokyo", "8 min ago", SocialProofActor.Person, true, "Verified"),
        new("sp-4", "Kestrel Studio", "switched to Annual Pro", "London", "14 min ago", SocialProofActor.Company, true, "Verified purchase"),
        new("sp-5", "Sofia Morales", "bought the Team plan", "Madrid", "19 min ago", SocialProofActor.Person, true, "Verified purchase"),
    ];

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> SurfaceRef = new();
        public readonly Ref<Element> StatusRef = new();
        public readonly SocialProofToastEngine Engine = new();
        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
        public Action<DrawingSurfacePaintContext> PaintAction = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;
        rt.PaintAction = PaintSurface;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _surfaceRef => Rt.SurfaceRef;
    private Ref<Element> _statusRef => Rt.StatusRef;
    private SocialProofToastEngine _engine => Rt.Engine;
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action<DrawingSurfacePaintContext> _paintAction => Rt.PaintAction;

    // ---- Backing fields for public properties ----
    private IReadOnlyList<SocialProofEvent>? _events;
    private bool _eventsExplicit;
    private SocialProofToastSimulation? _simulation;
    private bool _simulationExplicit;
    private int _maxVisible = 3;
    private int _prefill;
    private bool _prefillExplicit;
    private TimeSpan _interval = TimeSpan.FromMilliseconds(3600);
    private TimeSpan _initialDelay = TimeSpan.FromMilliseconds(800);
    private SocialProofToastPosition _position = SocialProofToastPosition.Inline;
    private bool _autoPlay = true;
    private bool _loop = true;
    private bool _expandOnHover = true;
    private int? _limit;
    private bool _isPaused;
    private bool _isSelectable;
    private bool _isSelectableExplicit;
    private bool _showDwellHairline = true;
    private SocialProofToastLabels? _customLabels;
    private SocialProofToastLabels _labels = SocialProofToastLabels.Default;
    private ArcMotionLevel? _motionLevelOverride;

    // ---- Internal Mutable State (never triggers per-frame DOM rebuilds!) ----
    private SocialProofEvent[]? _simulated;
    private bool _started;
    private bool _usingSimulation;
    private double _remaining;
    private double _currentCycleDuration = 3.6;
    private int _next;
    private int _shownCount;
    private bool _hovered;
    private bool _keyboardFocus;
    private bool _pointerDownFocusing;
    private bool _touch;
    private int _hoveredCardIndex = -1;
    private int _hoveredDismissIndex = -1;
    private int _focusedIndex = -1;
    private Size _lastSurfaceSize = new(SocialProofToastTokens.CornerWidth, SocialProofToastTokens.ReservedHeight(3));

    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private AiVisibleTimer? _dwellTimer;
    private bool _hasClock;
    private bool _themeSubscribed;
    private int _buildCount;
    private string _lastAnnouncement = string.Empty;

    public SocialProofToast()
    {
    }

    private bool _activity;

    /// <summary>Creates the live, three-deep recent activity example with two initial notifications.</summary>
    public static SocialProofToast CreateActivity() => new()
    {
        _activity = true,
        Simulation = SocialProofToastSimulation.Activity(),
        Prefill = 2,
        Interval = TimeSpan.FromMilliseconds(3200),
        ShowDwellHairline = false,
    };

    protected override bool PropsEqual(Component other)
    {
        if (other is not SocialProofToast o) return false;
        return _activity == o._activity && _eventsExplicit == o._eventsExplicit
            && ReferenceEquals(_events, o._events)
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || SocialProofToastSimulation.ContentEquals(_simulation, o._simulation))
            && _maxVisible == o._maxVisible
            && _prefillExplicit == o._prefillExplicit
            && _prefill == o._prefill
            && _interval == o._interval
            && _initialDelay == o._initialDelay
            && _position == o._position
            && _autoPlay == o._autoPlay
            && _loop == o._loop
            && _expandOnHover == o._expandOnHover
            && _limit == o._limit
            && _isPaused == o._isPaused
            && _isSelectableExplicit == o._isSelectableExplicit
            && _isSelectable == o._isSelectable
            && _showDwellHairline == o._showDwellHairline
            && ReferenceEquals(_customLabels, o._customLabels)
            && _motionLevelOverride == o._motionLevelOverride
            && Equals(OnShown, o.OnShown)
            && Equals(OnSelect, o.OnSelect)
            && Equals(OnDismiss, o.OnDismiss)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (SocialProofToast)other;
        _activity = o._activity;
        _engine.Activity = _activity;
        if (_eventsExplicit != o._eventsExplicit || !ReferenceEquals(_events, o._events))
        {
            if (o._eventsExplicit) Events = o._events;
            else { _eventsExplicit = false; _events = null; }
        }
        if (_simulationExplicit != o._simulationExplicit || !SocialProofToastSimulation.ContentEquals(_simulation, o._simulation))
        {
            if (o._simulationExplicit) Simulation = o._simulation;
            else { _simulationExplicit = false; _simulation = null; }
        }
        MaxVisible = o._maxVisible;
        if (o._prefillExplicit) Prefill = o._prefill;
        else { _prefillExplicit = false; _prefill = 0; }
        Interval = o._interval;
        InitialDelay = o._initialDelay;
        Position = o._position;
        AutoPlay = o._autoPlay;
        Loop = o._loop;
        ExpandOnHover = o._expandOnHover;
        Limit = o._limit;
        IsPaused = o._isPaused;
        if (o._isSelectableExplicit) IsSelectable = o._isSelectable;
        else { _isSelectableExplicit = false; _isSelectable = false; }
        ShowDwellHairline = o._showDwellHairline;
        if (!ReferenceEquals(_customLabels, o._customLabels)) Labels = o._customLabels;
        MotionLevelOverride = o._motionLevelOverride;
        OnShown = o.OnShown;
        OnSelect = o.OnSelect;
        OnDismiss = o.OnDismiss;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ---- Public Properties (100% backward compatible + 1:1 TKCode.Arc API) ----

    /// <summary>The feed, oldest first. When unset and <see cref="Simulation"/> is null, uses a curated default feed.</summary>
    public IReadOnlyList<SocialProofEvent>? Events
    {
        get => _events;
        set
        {
            bool wasUsingSim = _usingSimulation;
            _events = value;
            _eventsExplicit = true;
            if (IsMounted)
            {
                if (wasUsingSim || _events is null || _events.Count == 0)
                {
                    Restart();
                }
                else
                {
                    if (_next > _events.Count) _next = _events.Count;
                    UpdateLoop();
                    InvalidateSurface();
                }
            }
        }
    }

    /// <summary>A simulated feed to play while <see cref="Events"/> is empty, with times measured back from each pass.</summary>
    public SocialProofToastSimulation? Simulation
    {
        get => _simulation;
        set
        {
            bool changed = !ReferenceEquals(_simulation, value) || !_simulationExplicit;
            _simulation = value;
            _simulationExplicit = true;
            if (changed && IsMounted && (_events is null || _events.Count == 0))
            {
                Restart();
            }
        }
    }

    /// <summary>How many toasts stack at once (1..5, default 3). Older ones fade out from the back.</summary>
    public int MaxVisible
    {
        get => _maxVisible;
        set
        {
            int clamped = Math.Clamp(value, 1, 5);
            if (_maxVisible == clamped) return;
            _maxVisible = clamped;
            if (IsMounted)
            {
                UpdateSurfaceHeight();
                _engine.TrimOverflow(_maxVisible, IsTopAnchored, IsFanned, EffectiveMotion);
                Restack(animate: true);
                UpdateLoop();
            }
        }
    }

    /// <summary>How many toasts already show when the stack appears, without an entrance.</summary>
    public int Prefill
    {
        get => _prefill;
        set
        {
            int coerced = Math.Max(0, value);
            _prefill = coerced;
            _prefillExplicit = true;
        }
    }

    /// <summary>Time between toasts in milliseconds (default 3600). Synced with <see cref="Interval"/>.</summary>
    public int IntervalMs
    {
        get => (int)Math.Round(_interval.TotalMilliseconds);
        set => _interval = TimeSpan.FromMilliseconds(Math.Max(50, value));
    }

    /// <summary>Time between toasts (default 3.6 s). The countdown keeps its remaining time across hover and focus pauses.</summary>
    public TimeSpan Interval
    {
        get => _interval;
        set
        {
            var clamped = value < TimeSpan.FromMilliseconds(50) ? TimeSpan.FromMilliseconds(50) : value;
            if (_interval == clamped) return;
            _interval = clamped;
        }
    }

    /// <summary>Time before the first toast when not prefilled (default 800 ms).</summary>
    public TimeSpan InitialDelay
    {
        get => _initialDelay;
        set => _initialDelay = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>Inline in the layout (default), or pinned to a viewport corner 24px from the edges.</summary>
    public SocialProofToastPosition Position
    {
        get => _position;
        set
        {
            if (_position == value) return;
            _position = value;
            if (IsMounted)
            {
                ApplyRootPositionStyle();
                Restack(animate: false);
            }
        }
    }

    /// <summary>Whether the stack automatically cycles through events (default true).</summary>
    public bool AutoPlay
    {
        get => _autoPlay;
        set
        {
            if (_autoPlay == value) return;
            _autoPlay = value;
            if (IsMounted) UpdateLoop();
        }
    }

    /// <summary>Starts the feed over when it ends. False stops after the last event (default true).</summary>
    public bool Loop
    {
        get => _loop;
        set
        {
            if (_loop == value) return;
            _loop = value;
            if (IsMounted) UpdateLoop();
        }
    }

    /// <summary>Fans the stack out while it is hovered or holds keyboard focus (default true).</summary>
    public bool ExpandOnHover
    {
        get => _expandOnHover;
        set
        {
            if (_expandOnHover == value) return;
            _expandOnHover = value;
            if (IsMounted) Restack(animate: true);
        }
    }

    /// <summary>Stops after this many toasts in a session, so the page stays calm. Null shows toasts indefinitely.</summary>
    public int? Limit
    {
        get => _limit;
        set
        {
            if (_limit == value) return;
            _limit = value;
            if (IsMounted) UpdateLoop();
        }
    }

    /// <summary>Pauses the cycle from outside, for example while a modal or cookie banner is open.</summary>
    public bool IsPaused
    {
        get => _isPaused;
        set
        {
            if (_isPaused == value) return;
            _isPaused = value;
            if (IsMounted)
            {
                UpdateLoop();
                InvalidateSurface();
            }
        }
    }

    /// <summary>Makes each toast clickable to raise <see cref="OnSelect"/>.</summary>
    public bool IsSelectable
    {
        get => _isSelectable;
        set
        {
            _isSelectable = value;
            _isSelectableExplicit = true;
            if (IsMounted) InvalidateSurface();
        }
    }

    /// <summary>Shows a subtle dwell progress hairline along the bottom edge of the front toast (default true).</summary>
    public bool ShowDwellHairline
    {
        get => _showDwellHairline;
        set
        {
            if (_showDwellHairline == value) return;
            _showDwellHairline = value;
            if (IsMounted)
            {
                UpdateLoop();
                InvalidateSurface();
            }
        }
    }

    /// <summary>Every word the stack shows or announces.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SocialProofToastLabels Labels
    {
        get => _customLabels ?? SocialProofToastLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _customLabels = value;
            var next = value ?? SocialProofToastLabels.FromLocalization(ArcLocalization.ResolveManager(this));
            if (ReferenceEquals(_labels, next)) return;
            _labels = next;
            if (IsMounted)
            {
                _rootRef.Current?.SetAttributeOverride("aria-label", _labels.Region);
                _engine.RefreshAllCopy(_labels, Now());
                InvalidateSurface();
            }
        }
    }

    /// <summary>Overrides the global <see cref="ArcMotionLevel"/> for this stack.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotion == ArcMotionLevel.Off)
                {
                    _engine.SnapAll();
                }
                UpdateLoop();
                InvalidateSurface();
            }
        }
    }

    /// <summary>Raised each time a toast appears, for impression tracking.</summary>
    public Action<SocialProofEvent>? OnShown { get; set; }

    /// <summary>Raised when a visitor clicks/activates a toast while selectable.</summary>
    public Action<SocialProofEvent>? OnSelect { get; set; }

    /// <summary>Raised when a visitor dismisses a toast.</summary>
    public Action<SocialProofEvent>? OnDismiss { get; set; }

    /// <summary>Optional callback invoked after mount with this instance (useful for imperative control &amp; tests).</summary>
    public Action<SocialProofToast>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only State & Inspection API ----

    /// <summary>The clock relative times are measured against (tests may replace it).</summary>
    internal Func<DateTimeOffset> Now { get; set; } = static () => DateTimeOffset.Now;

    /// <summary>The events currently on screen, front first (excluding exiting toasts).</summary>
    public IReadOnlyList<SocialProofEvent> VisibleEvents
    {
        get
        {
            var cards = _engine.LiveCards;
            if (cards.Count == 0) return [];
            var arr = new SocialProofEvent[cards.Count];
            for (int i = 0; i < cards.Count; i++) arr[i] = cards[i].Event;
            return arr;
        }
    }

    /// <summary>Whether the stack is currently fanned out due to hover or keyboard focus.</summary>
    public bool IsFanned => _expandOnHover && (_hovered || _keyboardFocus) && _engine.LiveCards.Count > 0;

    /// <summary>Whether the pointer is currently over the stack.</summary>
    public bool IsHovered => _hovered;

    /// <summary>Whether the cycle timer wants to run (nothing pauses it and the feed has more).</summary>
    public bool IsCycling => _started && IsMounted && _autoPlay && !_isPaused && !_hovered && !_keyboardFocus && HasMore;

    /// <summary>How many toasts this session has shown (prefilled and cycled ones; pushed ones do not count).</summary>
    public int ShownCount => _shownCount;

    /// <summary>The seconds until the next toast.</summary>
    public double Remaining => _dwellTimer?.Remaining.TotalSeconds ?? _remaining;

    /// <summary>Toasts currently fading away.</summary>
    internal int ExitingCount => _engine.ExitingCount;

    internal IReadOnlyList<SocialProofCardSlot> LiveCards => _engine.LiveCards;
    internal SocialProofToastEngine Engine => _engine;
    internal int BuildCount => _buildCount;
    internal bool HasActiveLoop => _frameTimer is not null;
    internal string LastAnnouncement => _lastAnnouncement;

    private bool IsTopAnchored => _position is SocialProofToastPosition.TopLeft or SocialProofToastPosition.TopRight;
    private bool EffectiveSelectable => _isSelectableExplicit ? _isSelectable : OnSelect is not null;
    private ArcMotionLevel EffectiveMotion => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private IReadOnlyList<SocialProofEvent> Feed
    {
        get
        {
            if (_events is { Count: > 0 })
            {
                return _events;
            }
            if (_eventsExplicit && _simulation is null)
            {
                return [];
            }
            if (_simulation is not null)
            {
                return _simulated ??= _simulation.Pass(Now());
            }
            if (_simulationExplicit)
            {
                return [];
            }
            return s_defaultEvents;
        }
    }

    private bool HasMore
    {
        get
        {
            var feed = Feed;
            if (feed.Count == 0)
            {
                return false;
            }
            if (_limit is { } limit && _shownCount >= limit)
            {
                return false;
            }
            return _loop || _next < feed.Count;
        }
    }

    // ---- Public Imperative Commands (1:1 TKCode.Arc) ----

    /// <summary>Shows <paramref name="socialProofEvent"/> at the front now, and resets the countdown to the next toast.</summary>
    public void Push(SocialProofEvent socialProofEvent)
    {
        ArgumentNullException.ThrowIfNull(socialProofEvent);
        if (_dwellTimer is not null) StopLoop();
        ShowEvent(socialProofEvent, animate: true);
        _remaining = _interval.TotalSeconds;
        _currentCycleDuration = Math.Max(0.05, _interval.TotalSeconds);
        UpdateLoop();
    }

    /// <summary>Clears the stack and starts the feed again from its first event (prefill, initial delay and limit included).</summary>
    public void Restart()
    {
        StopLoop();
        _engine.Clear();
        _started = false;
        _simulated = null;
        _hoveredCardIndex = -1;
        _hoveredDismissIndex = -1;
        _focusedIndex = -1;
        if (IsMounted)
        {
            StartSession();
            InvalidateSurface();
        }
    }

    /// <summary>Dismisses the live toast at <paramref name="index"/> (0 = front).</summary>
    public void DismissAt(int index)
    {
        var dismissed = _engine.DismissAt(index, _maxVisible, IsTopAnchored, IsFanned, EffectiveMotion);
        if (dismissed is null)
        {
            return;
        }
        Announce(_labels.DismissedStatus(dismissed.Sentence));
        if (_engine.LiveCards.Count == 0)
        {
            _focusedIndex = -1;
            _hoveredCardIndex = -1;
            _hoveredDismissIndex = -1;
        }
        else if (_focusedIndex >= _engine.LiveCards.Count)
        {
            _focusedIndex = _engine.LiveCards.Count - 1;
        }
        Restack(animate: true);
        if (_activity && _keyboardFocus && _focusedIndex >= 0) FocusToast(_focusedIndex);
        UpdateLoop();
        OnDismiss?.Invoke(dismissed);
    }

    /// <summary>Dismisses the first live toast matching <paramref name="eventId"/>.</summary>
    public void Dismiss(string eventId)
    {
        var cards = _engine.LiveCards;
        for (int i = 0; i < cards.Count; i++)
        {
            if (string.Equals(cards[i].Event.Id, eventId, StringComparison.Ordinal))
            {
                DismissAt(i);
                return;
            }
        }
    }

    /// <summary>Advances the cycle by <paramref name="seconds"/> (deterministic test &amp; clock driver).</summary>
    internal bool Advance(double seconds)
    {
        if (!HasMore)
        {
            UpdateLoop();
            return false;
        }
        _remaining -= seconds;
        if (_remaining > 0.0)
        {
            InvalidateSurface();
            return true;
        }
        ShowNext();
        _remaining = Math.Max(0.05, _interval.TotalSeconds);
        _currentCycleDuration = _remaining;
        if (!HasMore)
        {
            UpdateLoop();
            return false;
        }
        return true;
    }

    internal Rect GetCardVisualRect(int index) =>
        _engine.GetCardVisualRect(index, _lastSurfaceSize, IsTopAnchored);

    internal Rect GetDismissVisualRect(int index) =>
        _engine.GetDismissVisualRect(index, _lastSurfaceSize, IsTopAnchored);

    internal void SetTouchMode(bool touch)
    {
        if (_touch == touch) return;
        _touch = touch;
        if (IsMounted)
        {
            _engine.UpdateDismissVisibility(_hoveredCardIndex, _keyboardFocus, _focusedIndex, _touch, IsFanned, EffectiveMotion);
            InvalidateSurface();
            UpdateLoop();
        }
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        if (!_started)
        {
            StartSession();
        }
        else
        {
            UpdateLoop();
        }
        InvalidateSurface();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        StopLoop();
        _engine.DisposeResources();
    }

    // ---- Single-Pass Build (BuildCount == 1 across all frames & interactions!) ----

    protected override Node Build()
    {
        _buildCount++;
        _engine.Activity = _activity;
        _labels = _customLabels ?? SocialProofToastLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        _engine.RefreshAllCopy(_labels, Now());
        float reservedHeight = SocialProofToastTokens.ReservedHeight(_maxVisible);

        var surface = new DrawingSurface(_paintAction)
        {
            Ref = _surfaceRef,
            ClipToBounds = !_activity,
            Class = "block w-full select-none outline-none",
            Style = FormattableString.Invariant($"height: {reservedHeight:0}px;"),
            TabIndex = _activity ? -1 : 0,
            Role = Role.Image,
            OnPointerEnter = OnSurfacePointerEnter,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerLeave = OnSurfacePointerLeave,
            OnPointerDown = OnSurfacePointerDown,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-social-proof-toast-stack";
        surface.Attributes["aria-label"] = _labels.Region;

        var status = new Div
        {
            Ref = _statusRef,
            Class = "sr-only",
            Style = "position: absolute; width: 1px; height: 1px; overflow: hidden; opacity: 0; pointer-events: none;",
        };
        status.Attributes["role"] = "status";
        status.Attributes["aria-live"] = "polite";
        status.Attributes["data-slot"] = "arc-social-proof-toast-status";

        var root = new Div
        {
            Ref = _rootRef,
            Children = [surface, status],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = _labels.Region;
        if (_activity)
        {
            surface.Attributes["aria-hidden"] = "true";
            _actions ??= [new(), new(), new(), new(), new()];
            for (int i = 0; i < _actions.Length; i++)
                root.Children.Add(DismissButton(i));
            Root?.RequestAfterLayout(SyncDismissButtons);
        }

        return ArcSpecialAiParts.Style(
            root,
            "arc-social-proof-toast",
            _activity && _position == SocialProofToastPosition.Inline
                ? "relative block w-full max-w-[360px]" : PositionClasses(_position),
            Class,
            Rest);
    }

    // ---- Session & Cycle ----

    private void StartSession()
    {
        _started = true;
        _usingSimulation = (_events is null || _events.Count == 0) && _simulation is not null;
        _next = 0;
        _shownCount = 0;
        var feed = Feed;

        int defaultPrefill = _prefillExplicit
            ? _prefill
            : (_simulationExplicit ? 0 : Math.Min(3, _maxVisible));

        int count = Math.Min(Math.Min(defaultPrefill, _maxVisible), feed.Count);
        if (_limit is { } limit)
        {
            count = Math.Min(count, Math.Max(0, limit));
        }

        for (int i = 0; i < count; i++)
        {
            ShowEvent(feed[i], animate: false);
            _shownCount++;
        }
        _next = count;
        _remaining = count > 0 ? _interval.TotalSeconds : _initialDelay.TotalSeconds;
        _currentCycleDuration = Math.Max(0.05, _remaining);
        UpdateLoop();
    }

    private void ShowNext()
    {
        var feed = Feed;
        if (feed.Count == 0)
        {
            return;
        }
        if (_next >= feed.Count)
        {
            _next = 0;
            if ((_events is null || _events.Count == 0) && _simulation is not null)
            {
                // Simulation times are measured fresh on each pass so they never drift.
                _simulated = _simulation.Pass(Now());
                feed = _simulated;
                if (feed.Count == 0)
                {
                    return;
                }
            }
        }
        var ev = feed[_next++];
        _shownCount++;
        ShowEvent(ev, animate: true);
    }

    private void ShowEvent(SocialProofEvent ev, bool animate)
    {
        var motion = EffectiveMotion;
        var now = Now();
        _engine.InsertFront(ev, _labels, now, animate, IsTopAnchored, IsFanned, _touch, motion);
        _engine.TrimOverflow(_maxVisible, IsTopAnchored, IsFanned, motion);
        Restack(animate);
        UpdateLoop();
        OnShown?.Invoke(ev);
    }

    private void Restack(bool animate)
    {
        _engine.Restack(
            animate,
            IsTopAnchored,
            IsFanned,
            _hoveredCardIndex,
            _keyboardFocus,
            _focusedIndex,
            _touch,
            EffectiveMotion);
        _rootRef.Current?.SetAttributeOverride("data-expanded", IsFanned ? "true" : "false");
        SyncDismissButtons();
        InvalidateSurface();
        UpdateLoop();
    }

    // ---- Pointer, Focus & Keyboard Handlers ----

    private Ref<Element>[]? _actions;

    // The canvas animates the visual stack. Stable, individually labelled buttons
    // keep native Tab order and assistive activation in sync with the visible cards.
    private AwAUI.UI.Button DismissButton(int index)
    {
        var button = new AwAUI.UI.Button
        {
            Ref = _actions![index],
            Class = "absolute right-[7px] size-8 opacity-0 pointer-events-none",
            Style = $"display:none;bottom:{24 + index * 72}px",
            OnFocus = _ =>
            {
                _pointerDownFocusing = false;
                _keyboardFocus = true;
                _focusedIndex = index;
                OnPauseChanged();
            },
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
            OnClick = _ => DismissAt(index),
        };
        button.Attributes["data-slot"] = "arc-social-proof-toast-dismiss";
        button.Attributes["type"] = "button";
        return button;
    }

    private void SyncDismissButtons()
    {
        if (!_activity || _actions is null) return;
        for (int i = 0; i < _actions.Length; ++i)
        {
            if (_actions[i].Current is not { } element) continue;
            bool visible = i < _engine.LiveCards.Count;
            if (visible)
                element.SetAttributeOverride("aria-label", _engine.LiveCards[i].DismissLabel);
            element.SetStyleOverride("display", visible ? "flex" : "none");
        }
    }

    private void FocusToast(int index)
    {
        if (_actions is null || (uint)index >= (uint)_actions.Length) return;
        _actions[index].Current?.Focus();
    }

    private void OnSurfacePointerEnter(PointerEvent e) => OnSurfacePointerMove(e);

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (_activity && _surfaceRef.Current is { } element)
        {
            // The reserved fan-out area above a collapsed stack is not a hover target.
            var bounds = element.GetBoundingClientRect();
            int count = _engine.LiveCards.Count;
            float depth = IsFanned ? SocialProofToastTokens.CardHeight + SocialProofToastTokens.FanGap
                : SocialProofToastTokens.StackStep;
            float height = SocialProofToastTokens.CardHeight + (count - 1) * depth;
            float bottom = bounds.Bottom - SocialProofToastTokens.ShadowPadBottom;
            if (count == 0 || e.Position.Y < bottom - height || e.Position.Y > bottom)
            {
                OnSurfacePointerLeave(e);
                return;
            }
        }
        if (!_hovered)
        {
            _hovered = true;
            OnPauseChanged();
        }
        UpdatePointerHover(e);
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        bool changed = _hovered || _hoveredCardIndex != -1 || _hoveredDismissIndex != -1;
        _hovered = false;
        _hoveredCardIndex = -1;
        _hoveredDismissIndex = -1;
        if (changed)
        {
            OnPauseChanged();
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        // A pointer click that focuses the surface must not keep the stack fanned out after the pointer leaves
        // (1:1 TKCode.Arc SocialProofToast.OnStackGotFocus).
        _pointerDownFocusing = true;
        _keyboardFocus = false;
        if (_surfaceRef.Current is not { } el)
        {
            return;
        }
        var bounds = el.GetBoundingClientRect();
        var size = bounds.Width > 1f && bounds.Height > 1f ? new Size(bounds.Width, bounds.Height) : _lastSurfaceSize;
        var local = new Point(e.Position.X - bounds.X, e.Position.Y - bounds.Y);

        if (!_engine.HitTest(local, size, IsTopAnchored, out int cardIdx, out bool isDismiss))
        {
            return;
        }

        if (isDismiss)
        {
            if (_activity) FocusToast(cardIdx);
            DismissAt(cardIdx);
            return;
        }

        if (EffectiveSelectable && (uint)cardIdx < (uint)_engine.LiveCards.Count)
        {
            var ev = _engine.LiveCards[cardIdx].Event;
            OnSelect?.Invoke(ev);
        }
    }

    private void UpdatePointerHover(PointerEvent e)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return;
        }
        var bounds = el.GetBoundingClientRect();
        var size = bounds.Width > 1f && bounds.Height > 1f ? new Size(bounds.Width, bounds.Height) : _lastSurfaceSize;
        var local = new Point(e.Position.X - bounds.X, e.Position.Y - bounds.Y);

        int nextCard = -1;
        int nextDismiss = -1;
        if (_engine.HitTest(local, size, IsTopAnchored, out int cardIdx, out bool isDismiss))
        {
            nextCard = cardIdx;
            if (isDismiss) nextDismiss = cardIdx;
        }

        if (nextCard != _hoveredCardIndex || nextDismiss != _hoveredDismissIndex)
        {
            _hoveredCardIndex = nextCard;
            _hoveredDismissIndex = nextDismiss;
            _engine.UpdateDismissVisibility(_hoveredCardIndex, _keyboardFocus, _focusedIndex, _touch, IsFanned, EffectiveMotion);
            bool pointerCursor = nextDismiss >= 0 || (nextCard >= 0 && EffectiveSelectable);
            el.SetStyleOverride("cursor", pointerCursor ? "pointer" : "default");
            InvalidateSurface();
            UpdateLoop();
        }
    }

    private void OnSurfaceFocus(FocusEvent e)
    {
        if (_pointerDownFocusing)
        {
            _pointerDownFocusing = false;
            return;
        }
        if (!_keyboardFocus)
        {
            _keyboardFocus = true;
            if (_focusedIndex < 0 && _engine.LiveCards.Count > 0)
            {
                _focusedIndex = 0;
            }
            OnPauseChanged();
        }
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _pointerDownFocusing = false;
        if (_keyboardFocus)
        {
            _keyboardFocus = false;
            _focusedIndex = -1;
            OnPauseChanged();
        }
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        int count = _engine.LiveCards.Count;
        if (count == 0)
        {
            return;
        }

        if (e.Key == "Escape")
        {
            int target = _focusedIndex >= 0 && _focusedIndex < count ? _focusedIndex : 0;
            DismissAt(target);
            e.PreventDefault();
            return;
        }

        if (e.Key is "ArrowDown" or "ArrowUp")
        {
            int cur = _focusedIndex >= 0 && _focusedIndex < count ? _focusedIndex : 0;
            int delta = e.Key == "ArrowDown" ? (IsTopAnchored ? 1 : -1) : (IsTopAnchored ? -1 : 1);
            int next = Math.Clamp(cur + delta, 0, count - 1);
            if (next != _focusedIndex)
            {
                _focusedIndex = next;
                if (_activity) FocusToast(next);
                _engine.UpdateDismissVisibility(_hoveredCardIndex, _keyboardFocus, _focusedIndex, _touch, IsFanned, EffectiveMotion);
                InvalidateSurface();
                UpdateLoop();
            }
            e.PreventDefault();
            return;
        }

        if ((e.Key == "Enter" || e.Key == " ") && (_activity || EffectiveSelectable))
        {
            int target = _focusedIndex >= 0 && _focusedIndex < count ? _focusedIndex : 0;
            if (EffectiveSelectable) OnSelect?.Invoke(_engine.LiveCards[target].Event);
            else DismissAt(target);
            e.PreventDefault();
        }
    }

    private void OnPauseChanged()
    {
        Restack(animate: true);
        UpdateLoop();
    }

    // ---- Retained Paint & Clock Loop (0 idle timers!) ----

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var size = new Size(ctx.ContentBox.Width, ctx.ContentBox.Height);
        if (size.Width > 1f && size.Height > 1f)
        {
            _lastSurfaceSize = size;
        }

        double dwellProgress = 0.0;
        if (_showDwellHairline && _currentCycleDuration > 0.01 && HasMore && _autoPlay)
        {
            dwellProgress = Math.Clamp(1.0 - (_remaining / _currentCycleDuration), 0.0, 1.0);
        }

        var tokens = _activity ? ArcSpecialAiParts.ExampleTokens : ArcThemeManager.PeekTokens();
        _engine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            size,
            tokens,
            IsTopAnchored,
            EffectiveSelectable,
            _keyboardFocus,
            _focusedIndex,
            _hoveredCardIndex,
            _hoveredDismissIndex,
            dwellProgress,
            dwellPaused: _isPaused || _hovered || _keyboardFocus,
            showDwellHairline: _showDwellHairline && HasMore && _autoPlay);
    }

    private void UpdateLoop()
    {
        if (_dwellTimer is not null && (!IsCycling || _engine.HasActiveAnimations || _showDwellHairline))
            StopLoop();
        bool needsLoop = IsMounted && (IsCycling || _engine.HasActiveAnimations);
        if (needsLoop)
        {
            StartLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void StartLoop()
    {
        if (_frameTimer is not null)
        {
            return;
        }
        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasClock = true;
        // The activity example has no progress track. Let the renderer idle
        // between arrivals and retain the exact deadline if the reader pauses.
        if (!_showDwellHairline && IsCycling && !_engine.HasActiveAnimations && _remaining > .016)
        {
            var delay = TimeSpan.FromSeconds(_remaining);
            _frameTimer = _dwellTimer = AiVisibleTimer.Schedule(Root, _rootRef, delay, _stepFrameAction);
        }
        else
        {
            _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        if (_dwellTimer is not null)
        {
            _remaining = Remaining;
            _dwellTimer = null;
        }
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (_dwellTimer is not null)
        {
            _remaining = 0;
            _dwellTimer = null;
        }
        if (!IsMounted)
        {
            return;
        }
        if (DemoViewport.Enabled && _events is not { Count: > 0 } && OnShown is null &&
            (_viewport ??= new(_rootRef, UpdateLoop)).WaitIfHidden(Root))
        {
            _hasClock = false;
            return;
        }
        if (!DemoViewport.Enabled && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }
        var clock = Root?.Clock;
        double dt = 0.016;
        if (clock is not null)
        {
            var now = clock.Now;
            if (_hasClock)
            {
                double elapsed = (now - _lastClock).TotalSeconds;
                if (elapsed > 0.0)
                {
                    dt = Math.Min(elapsed, 0.1);
                }
            }
            _lastClock = now;
            _hasClock = true;
        }

        bool dirty = _engine.Step(dt);

        if (IsCycling)
        {
            Advance(dt);
            dirty = true;
        }

        if (dirty)
        {
            InvalidateSurface();
        }

        if (_frameTimer is null && (IsCycling || _engine.HasActiveAnimations))
        {
            StartLoop();
        }
        else if (_frameTimer is null)
        {
            _hasClock = false;
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        if (EffectiveMotion == ArcMotionLevel.Off)
        {
            _engine.SnapAll();
        }
        InvalidateSurface();
    }

    private void InvalidateSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void UpdateSurfaceHeight()
    {
        float h = SocialProofToastTokens.ReservedHeight(_maxVisible);
        _surfaceRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{h:0}px"));
    }

    private void ApplyRootPositionStyle()
    {
        if (_rootRef.Current is not { } root) return;
        bool isCorner = _position != SocialProofToastPosition.Inline;
        root.SetStyleOverride("position", isCorner ? "fixed" : "relative");
        root.SetStyleOverride("width", isCorner ? "360px" : "100%");
    }

    private void Announce(string message)
    {
        _lastAnnouncement = message ?? string.Empty;
        _statusRef.Current?.SetAttributeOverride("aria-label", _lastAnnouncement);
    }

    private static string PositionClasses(SocialProofToastPosition position) => position switch
    {
        SocialProofToastPosition.BottomLeft => "fixed bottom-6 left-6 z-40 w-[360px] max-w-[calc(100%-32px)]",
        SocialProofToastPosition.BottomRight => "fixed bottom-6 right-6 z-40 w-[360px] max-w-[calc(100%-32px)]",
        SocialProofToastPosition.TopLeft => "fixed top-6 left-6 z-40 w-[360px] max-w-[calc(100%-32px)]",
        SocialProofToastPosition.TopRight => "fixed top-6 right-6 z-40 w-[360px] max-w-[calc(100%-32px)]",
        _ => "relative block w-full max-w-[400px]",
    };
}
