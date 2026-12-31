using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Inline AI ghost-text autocomplete editor (1:1 fidelity rebuild of official <c>TKCode.Arc.GhostText</c>)
/// engineered on retained <see cref="DrawingSurface"/> layers and imperative style/attribute overrides
/// driven by a single <see cref="UIClock"/> loop with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Unified single-paragraph text + dimmed inline ghost completion (<see cref="GhostTextEditorEngine"/>) using <c>ParagraphBuilder</c> fast recolor reuse: 140 ms per-chunk opacity fade-in, 110 ms exit fade-out, 200 ms OKLab ink-merge from ghost ink to text ink with subtle accept flash, and smooth 530 ms blinking caret.</item>
///   <item>180 ms bounce-free multi-line height tween (<c>Rows</c> to <c>MaxRows</c>) and single-line inline chip layout.</item>
///   <item>Retained 24 px pill chip (<see cref="GhostTextChipEngine"/>) with 200 ms right-edge-anchored width tween, 100/160 ms state crossfade, shimmering <c>Thinking</c>, <c>Tab to accept</c> / <c>Tap to accept</c>, 1400 ms <c>Accepted</c> hold, and <c>No suggestion · Retry</c>.</item>
///   <item>Full keyboard workflow: <c>Tab</c> full accept, <c>Cmd/Ctrl/Alt+Right</c> word-by-word partial accept, <c>Escape</c> dismiss, <c>Alt+]</c> candidate cycling, and typing through the ghost in place without re-requesting.</item>
///   <item>Debounced suggestion pipeline supporting sync resolvers, <see cref="Task{TResult}"/>, <see cref="IAsyncEnumerable{T}"/> streams, multi-candidate lists, and deterministic <see cref="GhostTextSimulation"/>.</item>
/// </list>
/// </summary>
public sealed partial class GhostText : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly (string Prefix, string[] Candidates)[] s_defaultPairs =
    [
        (
            "Thanks for sending",
            [
                " over the Q3 metrics — I've reviewed the funnel and added two comments.",
                " the updated roadmap deck — let's align on the Q4 milestones tomorrow.",
                " the benchmark report — cold-start latency looks right on target.",
            ]
        ),
        (
            "Let's schedule",
            [
                " a 20-minute sync tomorrow afternoon to finalize the rollout checklist.",
                " a quick design review before we freeze the public API this week.",
                " time with the infra team to walk through the deployment plan.",
            ]
        ),
        (
            "Please review",
            [
                " the updated API contract before we cut the release branch this Friday.",
                " the migration notes and let me know if any edge cases stand out.",
                " the accessibility audit results ahead of Monday's sign-off.",
            ]
        ),
        (
            "We shipped",
            [
                " native AOT trimming support and reduced cold-start latency by 42%.",
                " retained surface rendering with zero per-frame DOM rebuilds.",
                " full Light and Dark OKLCH palette parity across all AI components.",
            ]
        ),
    ];

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> ShellRef = new();
        public readonly Ref<Element> FocusRingRef = new();
        public readonly Ref<Element> LabelRef = new();
        public readonly Ref<Element> HeightBoxRef = new();
        public readonly Ref<Element> EditorSurfaceRef = new();
        public readonly Ref<Element> InputRef = new();
        public readonly Ref<Element> SuggestionRef = new();
        public readonly Ref<Element> FooterRowRef = new();
        public readonly Ref<Element> FooterNoteRef = new();
        public readonly Ref<Element> TrailRef = new();
        public readonly Ref<Element> HintsSurfaceRef = new();
        public readonly AiTabStop ChipBtnRef = new();
        public readonly Ref<Element> ChipSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly ToolCallIconCache Icons = new();
        public readonly GhostTextEditorEngine EditorEngine = new();
        public readonly GhostTextHeightTween HeightTween = new();
        public readonly GhostTextChipEngine ChipEngine = new();
        public readonly GhostTextHintsEngine HintsEngine = new();

        public readonly List<string> Candidates = new(4);
        public readonly List<string> Announcements = new(8);

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;
        public readonly Action OnSimulationFinished;
        public readonly Func<DrawingSurfaceMeasureContext, Size> MeasureEditor;
        public readonly Action<DrawingSurfacePaintContext> PaintEditor;
        public readonly Func<DrawingSurfaceMeasureContext, Size> MeasureChip;
        public readonly Action<DrawingSurfacePaintContext> PaintChip;
        public readonly Func<DrawingSurfaceMeasureContext, Size> MeasureHints;
        public readonly Action<DrawingSurfacePaintContext> PaintHints;

        public Runtime(GhostText owner)
        {
            EditorEngine.Placeholder = owner._placeholder;
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.HandleThemeChanged;
            OnSimulationFinished = owner.HandleSimulationFinished;
            MeasureEditor = ctx => EditorEngine.Measure(ctx.TextEngine, ctx.AvailableWidth, ArcThemeManager.PeekTokens(), owner.EffectiveMotionLevel);
            PaintEditor = owner.PaintEditorSurface;
            MeasureChip = ctx => ChipEngine.Measure(ctx.TextEngine, owner.EffectiveMotionLevel);
            PaintChip = owner.PaintChipSurface;
            MeasureHints = ctx => HintsEngine.Measure(ctx.TextEngine);
            PaintHints = owner.PaintHintsSurface;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // Element refs (lazily allocated so discarded parent-rebuild carriers allocate zero refs/engines/caches)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _shellRef => Rt.ShellRef;
    private Ref<Element> _focusRingRef => Rt.FocusRingRef;
    private Ref<Element> _labelRef => Rt.LabelRef;
    private Ref<Element> _heightBoxRef => Rt.HeightBoxRef;
    private Ref<Element> _editorSurfaceRef => Rt.EditorSurfaceRef;
    private Ref<Element> _inputRef => Rt.InputRef;
    private Ref<Element> _suggestionRef => Rt.SuggestionRef;
    private Ref<Element> _footerRowRef => Rt.FooterRowRef;
    private Ref<Element> _footerNoteRef => Rt.FooterNoteRef;
    private Ref<Element> _trailRef => Rt.TrailRef;
    private Ref<Element> _hintsSurfaceRef => Rt.HintsSurfaceRef;
    private AiTabStop _chipBtnRef => Rt.ChipBtnRef;
    private Ref<Element> _chipSurfaceRef => Rt.ChipSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // Retained rendering engines
    private ToolCallIconCache _icons => Rt.Icons;
    private GhostTextEditorEngine _editorEngine => Rt.EditorEngine;
    private GhostTextHeightTween _heightTween => Rt.HeightTween;
    private GhostTextChipEngine _chipEngine => Rt.ChipEngine;
    private GhostTextHintsEngine _hintsEngine => Rt.HintsEngine;

    // Cached delegates (zero steady-state per-frame delegate allocation)
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private Action _onSimulationFinished => Rt.OnSimulationFinished;
    private Func<DrawingSurfaceMeasureContext, Size> _measureEditor => Rt.MeasureEditor;
    private Action<DrawingSurfacePaintContext> _paintEditor => Rt.PaintEditor;
    private Func<DrawingSurfaceMeasureContext, Size> _measureChip => Rt.MeasureChip;
    private Action<DrawingSurfacePaintContext> _paintChip => Rt.PaintChip;
    private Func<DrawingSurfaceMeasureContext, Size> _measureHints => Rt.MeasureHints;
    private Action<DrawingSurfacePaintContext> _paintHints => Rt.PaintHints;

    // Property backing fields
    private string? _textProp;
    private bool _textPropSet;
    private string _placeholder = "Start typing to trigger inline AI completion...";
    private string _modelName = "GPT-4o mini";
    private GhostTextModel? _model;
    private GhostTextVariant _variant = GhostTextVariant.Default;
    private Func<string, string?>? _suggestLegacy;
    private GhostTextSuggest? _suggestAsync;
    private Func<string, IReadOnlyList<string>?>? _suggestCandidates;
    private TimeSpan _delay = TimeSpan.FromMilliseconds(220);
    private int _minLength = 3;
    private bool _isMultiline = true;
    private int _rows = 3;
    private int _maxRows = 10;
    private string? _label;
    private string? _footer;
    private string? _notice;
    private GhostTextSimulation? _simulationProp;
    private GhostTextLabels? _labels;
    private bool _isHintVisible = true;
    private bool _disabled;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime state (no State<T> → strictly 0 per-frame DOM rebuilds!)
    private string _text = string.Empty;
    private string _lastInputElementValue = string.Empty;
    private bool _inputDesynced;
    private string _suggestion = string.Empty;
    private GhostTextStatus _status = GhostTextStatus.Idle;
    private bool _isStreaming;
    private List<string> _candidates => Rt.Candidates;
    private int _candidateIndex;
    private double _lastAppliedHeight = double.NaN;

    // Request & debounce state
    private CancellationTokenSource? _cancel;
    private int _requestId;
    private bool _firstChunk;
    private bool _debounceActive;
    private double _debounceRemaining;

    // Chip accepted hold & focus / interaction state
    private bool _showingAccepted;
    private double _acceptedHoldRemaining;
    private bool _isFocused;
    private bool _isKeyboardFocus;
    private bool _isShellHovered;
    private bool _isTouch;
    private bool _isNarrow;

    // Simulation state
    private GhostTextSimulation? _simulation;
    private GhostTextSampleState _sampleState;

    // Lifecycle & clock
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _initialized;
    private bool _themeSubscribed;
    private bool _readyFired;
    private int _buildCount;
    private string _lastAnnouncement = string.Empty;
    private List<string> _announcements => Rt.Announcements;

    public GhostText()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not GhostText o) return false;
        return _textPropSet == o._textPropSet
            && (!_textPropSet || string.Equals(_textProp, o._textProp, StringComparison.Ordinal))
            && string.Equals(_placeholder, o._placeholder, StringComparison.Ordinal)
            && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
            && Equals(_model, o._model)
            && _variant == o._variant
            && ReferenceEquals(_suggestLegacy, o._suggestLegacy)
            && ReferenceEquals(_suggestAsync, o._suggestAsync)
            && ReferenceEquals(_suggestCandidates, o._suggestCandidates)
            && _delay == o._delay
            && _minLength == o._minLength
            && _isMultiline == o._isMultiline
            && _rows == o._rows
            && _maxRows == o._maxRows
            && string.Equals(_label, o._label, StringComparison.Ordinal)
            && string.Equals(_footer, o._footer, StringComparison.Ordinal)
            && string.Equals(_notice, o._notice, StringComparison.Ordinal)
            && SimulationConfigEquals(_simulationProp, o._simulationProp)
            && ReferenceEquals(_labels, o._labels)
            && _isHintVisible == o._isHintVisible
            && _disabled == o._disabled
            && _motionLevelOverride == o._motionLevelOverride
            && Equals(OnReady, o.OnReady)
            && Equals(OnTextChanged, o.OnTextChanged)
            && Equals(OnAccepted, o.OnAccepted)
            && Equals(OnAcceptedDetail, o.OnAcceptedDetail)
            && Equals(OnDismissed, o.OnDismissed)
            && Equals(OnDismissedDetail, o.OnDismissedDetail)
            && Equals(OnStatusChanged, o.OnStatusChanged)
            && Equals(OnStatusChangedDetail, o.OnStatusChangedDetail)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (GhostText)other;
        if (o._textPropSet)
        {
            Text = o._textProp;
        }
        else if (_textPropSet)
        {
            _textPropSet = false;
            _textProp = null;
        }
        Placeholder = o._placeholder;
        ModelName = o._modelName;
        Model = o._model;
        Variant = o._variant;
        Suggest = o._suggestLegacy;
        SuggestAsync = o._suggestAsync;
        SuggestCandidates = o._suggestCandidates;
        Delay = o._delay;
        MinLength = o._minLength;
        IsMultiline = o._isMultiline;
        Rows = o._rows;
        MaxRows = o._maxRows;
        Label = o._label;
        Footer = o._footer;
        Notice = o._notice;
        if (!SimulationConfigEquals(_simulationProp, o._simulationProp))
        {
            Simulation = o._simulationProp;
        }
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels;
        IsHintVisible = o._isHintVisible;
        Disabled = o._disabled;
        MotionLevelOverride = o._motionLevelOverride;
        OnReady = o.OnReady;
        OnTextChanged = o.OnTextChanged;
        OnAccepted = o.OnAccepted;
        OnAcceptedDetail = o.OnAcceptedDetail;
        OnDismissed = o.OnDismissed;
        OnDismissedDetail = o.OnDismissedDetail;
        OnStatusChanged = o.OnStatusChanged;
        OnStatusChangedDetail = o.OnStatusChangedDetail;
        Class = o.Class;
        Rest = o.Rest;
    }

    private static bool SimulationConfigEquals(GhostTextSimulation? a, GhostTextSimulation? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (!ReferenceEquals(a.Suggest, b.Suggest)) return false;
        var sa = a.Script;
        var sb = b.Script;
        if (ReferenceEquals(sa, sb)) return true;
        if (sa is null || sb is null || sa.Count != sb.Count) return false;
        for (int i = 0; i < sa.Count; i++)
        {
            if (!string.Equals(sa[i].Typed, sb[i].Typed, StringComparison.Ordinal)
                || !string.Equals(sa[i].Reply, sb[i].Reply, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Initial or controlled text in the field.</summary>
    public string? Text
    {
        get => _initialized ? _text : _textProp;
        set
        {
            _textProp = value;
            _textPropSet = true;
            if (!_initialized)
            {
                return;
            }
            string next = _isMultiline ? (value ?? string.Empty) : SingleLine(value ?? string.Empty);
            if (string.Equals(_text, next, StringComparison.Ordinal))
            {
                return;
            }
            StopSimulation(takeOver: false);
            ApplyTextMutation(next, fromUserInput: false, notify: true);
        }
    }

    /// <summary>Placeholder shown when the field is empty.</summary>
    public string Placeholder
    {
        get => _placeholder;
        set
        {
            value ??= string.Empty;
            if (string.Equals(_placeholder, value, StringComparison.Ordinal)) return;
            _placeholder = value;
            if (_rt is not null) _rt.EditorEngine.Placeholder = value;
            if (IsMounted) InvalidateEditorSurface();
        }
    }

    /// <summary>Model name shown in the idle chip (legacy convenience property; overridden by <see cref="Model"/> when set).</summary>
    public string ModelName
    {
        get => _modelName;
        set
        {
            value ??= string.Empty;
            if (string.Equals(_modelName, value, StringComparison.Ordinal)) return;
            _modelName = value;
            if (IsMounted) SyncChip(animate: false);
        }
    }

    /// <summary>Model metadata (name + optional 12 px mark + mark color) matching official <c>TKCode.Arc.GhostText.Model</c>.</summary>
    public GhostTextModel? Model
    {
        get => _model;
        set
        {
            if (Equals(_model, value)) return;
            _model = value;
            if (IsMounted) SyncChip(animate: false);
        }
    }

    /// <summary>Visual variant: <see cref="GhostTextVariant.Default"/> / <see cref="GhostTextVariant.Field"/>, <see cref="GhostTextVariant.Compact"/>, or <see cref="GhostTextVariant.Plain"/>.</summary>
    public GhostTextVariant Variant
    {
        get => _variant;
        set
        {
            if (_variant == value) return;
            _variant = value;
            if (IsMounted) SyncChromeImperative();
        }
    }

    /// <summary>Legacy synchronous completion resolver given the current text.</summary>
    public Func<string, string?>? Suggest
    {
        get => _suggestLegacy;
        set
        {
            if (ReferenceEquals(_suggestLegacy, value)) return;
            _suggestLegacy = value;
            if (IsMounted)
            {
                CancelRequest();
                ClearSuggestion(fade: false);
                UpdateSimulation();
            }
        }
    }

    /// <summary>Official 1:1 suggestion resolver supporting text, <see cref="Task{TResult}"/>, <see cref="IAsyncEnumerable{T}"/> streams, or candidates.</summary>
    public GhostTextSuggest? SuggestAsync
    {
        get => _suggestAsync;
        set
        {
            if (ReferenceEquals(_suggestAsync, value)) return;
            _suggestAsync = value;
            if (IsMounted)
            {
                CancelRequest();
                ClearSuggestion(fade: false);
                UpdateSimulation();
            }
        }
    }

    /// <summary>Optional multi-candidate resolver for <c>Alt+]</c> candidate cycling.</summary>
    public Func<string, IReadOnlyList<string>?>? SuggestCandidates
    {
        get => _suggestCandidates;
        set
        {
            if (ReferenceEquals(_suggestCandidates, value)) return;
            _suggestCandidates = value;
            if (IsMounted)
            {
                CancelRequest();
                ClearSuggestion(fade: false);
            }
        }
    }

    /// <summary>Debounce delay in milliseconds before requesting a new completion.</summary>
    public int DelayMs
    {
        get => (int)Math.Round(_delay.TotalMilliseconds);
        set => _delay = TimeSpan.FromMilliseconds(Math.Max(0, value));
    }

    /// <summary>Debounce delay before calling the suggest function (official 1:1 alias for <see cref="DelayMs"/>).</summary>
    public TimeSpan Delay
    {
        get => _delay;
        set => _delay = value < TimeSpan.Zero ? TimeSpan.Zero : value;
    }

    /// <summary>Minimum trimmed characters required before requesting a suggestion.</summary>
    public int MinLength
    {
        get => _minLength;
        set => _minLength = Math.Max(0, value);
    }

    /// <summary>Multi-line growing field with label and footer rows (true), or single-line field with inline chip (false).</summary>
    public bool IsMultiline
    {
        get => _isMultiline;
        set
        {
            if (_isMultiline == value) return;
            _isMultiline = value;
            _editorEngine.IsMultiline = value;
            if (!value && (_text.Contains('\n') || _text.Contains('\r')))
            {
                _text = SingleLine(_text);
                _editorEngine.Text = _text;
            }
            if (IsMounted) SyncChromeImperative();
        }
    }

    /// <summary>Minimum visible lines in multi-line mode (default 3).</summary>
    public int Rows
    {
        get => _rows;
        set
        {
            int next = Math.Max(1, value);
            if (_rows == next) return;
            _rows = next;
            _editorEngine.Rows = next;
            if (IsMounted) InvalidateEditorSurface();
        }
    }

    /// <summary>Maximum visible lines before scrolling in multi-line mode (default 10).</summary>
    public int MaxRows
    {
        get => _maxRows;
        set
        {
            int next = Math.Max(1, value);
            if (_maxRows == next) return;
            _maxRows = next;
            _editorEngine.MaxRows = next;
            if (IsMounted) InvalidateEditorSurface();
        }
    }

    /// <summary>Optional quiet label shown above a multi-line field.</summary>
    public string? Label
    {
        get => _label;
        set
        {
            if (string.Equals(_label, value, StringComparison.Ordinal)) return;
            _label = value;
            if (IsMounted) SyncChromeImperative();
        }
    }

    /// <summary>Optional note shown at the start of the footer row in multi-line mode.</summary>
    public string? Footer
    {
        get => _footer;
        set
        {
            if (string.Equals(_footer, value, StringComparison.Ordinal)) return;
            _footer = value;
            if (IsMounted) SyncChromeImperative();
        }
    }

    /// <summary>A one-off polite screen-reader announcement.</summary>
    public string? Notice
    {
        get => _notice;
        set
        {
            _notice = value;
            if (!string.IsNullOrEmpty(value))
            {
                Announce(value);
            }
        }
    }

    /// <summary>Optional scripted simulation that types, pauses, streams, and accepts when no custom suggest or text is supplied.</summary>
    public GhostTextSimulation? Simulation
    {
        get => _simulationProp;
        set
        {
            if (ReferenceEquals(_simulationProp, value)) return;
            _simulationProp = value;
            if (IsMounted) UpdateSimulation();
        }
    }

    /// <summary>Localization and accessibility strings.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public GhostTextLabels Labels
    {
        get => _labels ?? GhostTextLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                SyncChip(animate: false);
                SyncHintsImperative();
            }
        }
    }

    private GhostTextLabels EffectiveLabels =>
        _labels ?? GhostTextLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Shows the chip and keyboard shortcut hints.</summary>
    public bool IsHintVisible
    {
        get => _isHintVisible;
        set
        {
            if (_isHintVisible == value) return;
            _isHintVisible = value;
            if (IsMounted)
            {
                SyncChromeImperative();
                SyncHintsImperative();
            }
        }
    }

    /// <summary>Disables interaction and reduces opacity to 0.55.</summary>
    public bool Disabled
    {
        get => _disabled;
        set
        {
            if (_disabled == value) return;
            _disabled = value;
            if (value)
            {
                _debounceActive = false;
                CancelRequest();
                ClearSuggestion(fade: false);
            }
            if (IsMounted) SyncChromeImperative();
        }
    }

    /// <summary>Optional motion level override for demos and tests.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    _editorEngine.Step(0.0, EffectiveMotionLevel);
                    _heightTween.Snap();
                    _chipEngine.Step(0.0, EffectiveMotionLevel);
                    _hintsEngine.Step(0.0, EffectiveMotionLevel);
                }
                InvalidateAllSurfaces();
                EnsureClock();
            }
        }
    }

    /// <summary>Current suggestion status.</summary>
    public GhostTextStatus Status => _status;

    /// <summary>Current suggestion at the caret (what Tab would accept), or empty.</summary>
    public string Suggestion => _suggestion;

    /// <summary>True while a streamed suggestion is still arriving.</summary>
    public bool IsStreaming => _isStreaming;

    /// <summary>Active candidate index (0-based) when multiple candidates are available.</summary>
    public int CandidateIndex => _candidateIndex;

    /// <summary>Total number of available candidates for the current text.</summary>
    public int CandidateCount => _candidates.Count;

    /// <summary>Invoked once when the component has mounted (useful for imperative handles and tests).</summary>
    public Action<GhostText>? OnReady { get; set; }

    /// <summary>Invoked whenever the text changes.</summary>
    public Action<string>? OnTextChanged { get; set; }

    /// <summary>Invoked when a completion (or next word) is accepted (legacy callback).</summary>
    public Action<string>? OnAccepted { get; set; }

    /// <summary>Invoked with full <see cref="GhostTextAcceptedEventArgs"/> when a completion or word is accepted.</summary>
    public Action<GhostTextAcceptedEventArgs>? OnAcceptedDetail { get; set; }

    /// <summary>Invoked when a completion is dismissed (legacy callback).</summary>
    public Action? OnDismissed { get; set; }

    /// <summary>Invoked with full <see cref="GhostTextDismissedEventArgs"/> when a completion is dismissed.</summary>
    public Action<GhostTextDismissedEventArgs>? OnDismissedDetail { get; set; }

    /// <summary>Invoked when the suggestion status changes (legacy callback).</summary>
    public Action<GhostTextStatus>? OnStatusChanged { get; set; }

    /// <summary>Invoked with full <see cref="GhostTextStatusChangedEventArgs"/> when the status changes.</summary>
    public Action<GhostTextStatusChangedEventArgs>? OnStatusChangedDetail { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection properties (for fidelity tests)

    internal int BuildCount => _buildCount;
    internal bool IsClockRunning => _frameTimer is not null;
    internal bool IsWaitingForPause => _debounceActive;
    internal bool HasSuggestion => _editorEngine.Ghost.Length > 0 && !_editorEngine.IsGhostLeaving && _status == GhostTextStatus.Ready;
    internal GhostTextChipState ChipState => _status switch
    {
        GhostTextStatus.Thinking => GhostTextChipState.Thinking,
        GhostTextStatus.Ready => GhostTextChipState.Ready,
        GhostTextStatus.Error => GhostTextChipState.Error,
        _ => _showingAccepted ? GhostTextChipState.Accepted : GhostTextChipState.Idle,
    };
    internal GhostTextSampleState SampleState => _sampleState;
    internal GhostTextSimulation? PlayingSimulation => _simulation;
    internal GhostTextEditorEngine EditorEngine => _editorEngine;
    internal GhostTextChipEngine ChipEngine => _chipEngine;
    internal GhostTextHintsEngine HintsEngine => _hintsEngine;
    internal GhostTextHeightTween HeightTween => _heightTween;
    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal bool IsNarrow => _isNarrow;

    // ------------------------------------------------------------------ Public Handle Methods (1:1 TKCode.Arc)

    /// <summary>Moves keyboard focus into the field.</summary>
    public bool FocusField()
    {
        if (_disabled || _inputRef.Current is not { } inp)
        {
            return false;
        }
        inp.Focus();
        return true;
    }

    /// <summary>Accepts the whole suggestion (<c>Tab</c>). Returns false when none shows.</summary>
    public bool AcceptAll()
    {
        if (!HasSuggestion || _disabled)
        {
            return false;
        }
        string accepted = _editorEngine.Ghost;
        int start = _text.Length;
        _debounceActive = false;
        CancelRequest();

        _editorEngine.ClearGhost();
        AppendAcceptedText(accepted);
        _editorEngine.Text = _text;
        _editorEngine.MergeInk(start, accepted.Length, EffectiveMotionLevel);

        _candidates.Clear();
        _candidateIndex = 0;
        _suggestion = string.Empty;
        SetStatus(GhostTextStatus.Idle);
        ShowAccepted();
        _chipEngine.StrikeTabKey(EffectiveMotionLevel);
        Announce(EffectiveLabels.AcceptedAnnouncement);

        SyncDataAttributes();
        SyncHintsImperative();
        InvalidateAllSurfaces();
        EnsureClock();

        OnTextChanged?.Invoke(_text);
        OnAccepted?.Invoke(accepted);
        OnAcceptedDetail?.Invoke(new GhostTextAcceptedEventArgs(accepted, GhostTextAcceptMode.All));
        return true;
    }

    /// <summary>Accepts the next word of the suggestion (<c>Cmd/Ctrl/Alt+Right</c>). Returns false when none shows.</summary>
    public bool AcceptWord()
    {
        if (!HasSuggestion || _disabled)
        {
            return false;
        }
        string ghost = _editorEngine.Ghost;
        string word = NextWord(ghost);
        if (word.Length == 0)
        {
            return false;
        }
        int start = _text.Length;
        _debounceActive = false;

        AppendAcceptedText(word);
        _editorEngine.Text = _text;
        _editorEngine.ConsumeGhost(word.Length);
        _editorEngine.MergeInk(start, word.Length, EffectiveMotionLevel);
        _hintsEngine.StrikeWord(EffectiveMotionLevel);

        string rest = _editorEngine.Ghost;
        if (rest.Trim().Length == 0 && !_isStreaming)
        {
            CancelRequest();
            _editorEngine.ClearGhost();
            _candidates.Clear();
            _candidateIndex = 0;
            _suggestion = string.Empty;
            SetStatus(GhostTextStatus.Idle);
            ShowAccepted();
            Announce(EffectiveLabels.AcceptedAnnouncement);
        }
        else
        {
            _suggestion = rest;
        }

        SyncDataAttributes();
        SyncHintsImperative();
        InvalidateAllSurfaces();
        EnsureClock();

        OnTextChanged?.Invoke(_text);
        OnAccepted?.Invoke(word);
        OnAcceptedDetail?.Invoke(new GhostTextAcceptedEventArgs(word, GhostTextAcceptMode.Word));
        return true;
    }

    /// <summary>Dismisses the current suggestion (<c>Escape</c>). Returns false when none shows.</summary>
    public bool Dismiss()
    {
        if (!HasSuggestion)
        {
            return false;
        }
        string dismissed = _editorEngine.Ghost;
        CancelRequest();
        ClearSuggestion(fade: true);
        _hintsEngine.StrikeEscape(EffectiveMotionLevel);
        Announce(EffectiveLabels.DismissedAnnouncement);

        SyncDataAttributes();
        SyncHintsImperative();
        InvalidateAllSurfaces();
        EnsureClock();

        OnDismissed?.Invoke();
        OnDismissedDetail?.Invoke(new GhostTextDismissedEventArgs(dismissed));
        return true;
    }

    /// <summary>Cycles to the next alternative suggestion candidate (<c>Alt+]</c>). Returns false if fewer than 2 candidates exist.</summary>
    public bool NextCandidate()
    {
        if (!HasSuggestion || _candidates.Count <= 1 || _disabled)
        {
            return false;
        }
        _candidateIndex = (_candidateIndex + 1) % _candidates.Count;
        string next = _candidates[_candidateIndex];
        if (!_isMultiline)
        {
            next = SingleLine(next);
        }
        next = StripLeadingSpaceIfNeeded(_text, next);

        _editorEngine.ClearGhost();
        _editorEngine.AppendGhost(next, fade: true, EffectiveMotionLevel);
        _suggestion = _editorEngine.Ghost;
        _hintsEngine.StrikeNext(EffectiveMotionLevel);

        SyncDataAttributes();
        SyncHintsImperative();
        InvalidateAllSurfaces();
        EnsureClock();
        return true;
    }

    /// <summary>Asks for a suggestion now without waiting for the debounce pause. Returns false when nothing was asked.</summary>
    public bool Request()
    {
        _debounceActive = false;
        return StartRequest();
    }

    /// <summary>Fires the pending debounce timer immediately (tests).</summary>
    internal bool FlushPause()
    {
        if (!_debounceActive)
        {
            return false;
        }
        _debounceActive = false;
        return StartRequest();
    }

    /// <summary>Ends the 1400 ms "Accepted" chip hold immediately (tests).</summary>
    internal void EndAcceptedHold() => HideAccepted();

    /// <summary>Forces narrow/wide layout mode for tests.</summary>
    internal void SetMeasuredWidth(float width)
    {
        bool narrow = width < GhostTextTokens.NarrowWidth;
        if (_isNarrow == narrow) return;
        _isNarrow = narrow;
        _rootRef.Current?.SetAttributeOverride("data-narrow", narrow ? "true" : "false");
        SyncHintsImperative();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            _themeSubscribed = true;
            ArcThemeManager.Changed += _onThemeChanged;
        }

        if (!_initialized)
        {
            _initialized = true;
            InitializeInitialState();
        }

        SyncChromeImperative();
        SyncChip(animate: false);
        SyncHintsImperative();
        SyncDataAttributes();
        UpdateSimulation();
        EnsureClock();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelRequest();
        if (_themeSubscribed)
        {
            _themeSubscribed = false;
            ArcThemeManager.Changed -= _onThemeChanged;
        }
        if (_simulation is not null)
        {
            _simulation.Finished -= _onSimulationFinished;
            _simulation.Detach();
            _simulation = null;
        }
    }

    private void InitializeInitialState()
    {
        _editorEngine.IsMultiline = _isMultiline;
        _editorEngine.Rows = _rows;
        _editorEngine.MaxRows = _maxRows;
        _editorEngine.Placeholder = _placeholder;

        if (_textPropSet)
        {
            _text = _isMultiline ? (_textProp ?? string.Empty) : SingleLine(_textProp ?? string.Empty);
            _lastInputElementValue = _text;
            _editorEngine.Text = _text;
            if (_text.Trim().Length >= _minLength && _simulationProp is null)
            {
                if (_suggestLegacy is not null)
                {
                    string? initial = _suggestLegacy(_text);
                    if (!string.IsNullOrEmpty(initial))
                    {
                        _firstChunk = true;
                        ReceiveChunk(_requestId, initial, fade: false);
                        CompleteRequest(_requestId);
                    }
                }
                else if (_suggestCandidates is not null)
                {
                    ApplyCandidates(_requestId, _suggestCandidates(_text), fade: false);
                }
                else if (_suggestAsync is null)
                {
                    ApplyImmediateSuggestion(_text, fade: false);
                }
            }
            return;
        }

        // If a Simulation was passed with no explicit Text, start empty so Simulation plays 1:1 with official TKCode.Arc!
        if (_simulationProp is not null)
        {
            _text = string.Empty;
            _lastInputElementValue = string.Empty;
            _editorEngine.Text = string.Empty;
            return;
        }

        // Backward-compatible default starter when constructed as `new GhostText()` with no props
        if (_suggestLegacy is null && _suggestAsync is null && _suggestCandidates is null)
        {
            _text = s_defaultPairs[0].Prefix;
            _lastInputElementValue = _text;
            _editorEngine.Text = _text;
            ApplyImmediateSuggestion(_text, fade: false);
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        SyncChromeImperative();
        InvalidateAllSurfaces();
        EnsureClock();
    }

    // ------------------------------------------------------------------ Request Pipeline (GhostText.Requests.cs 1:1)

    private bool HasAnySuggestSource =>
        _suggestAsync is not null
        || _suggestCandidates is not null
        || _suggestLegacy is not null
        || _simulation is not null
        || (_simulationProp is null);

    private void ScheduleRequest()
    {
        _debounceActive = false;
        if (_disabled || _simulation?.IsRunning == true)
        {
            return;
        }
        if (_text.Trim().Length < _minLength)
        {
            SetStatus(GhostTextStatus.Idle);
            return;
        }
        if (_delay <= TimeSpan.Zero || Root?.Clock is null)
        {
            StartRequest();
            return;
        }
        _debounceActive = true;
        _debounceRemaining = _delay.TotalSeconds;
        EnsureClock();
    }

    private void CancelRequest()
    {
        _requestId++;
        if (_cancel is not null)
        {
            _cancel.Cancel();
            _cancel.Dispose();
            _cancel = null;
        }
        _simulation?.CancelScriptedStream();
        _isStreaming = false;
        if (_status == GhostTextStatus.Thinking)
        {
            SetStatus(GhostTextStatus.Idle);
        }
    }

    private bool StartRequest()
    {
        CancelRequest();
        if (_disabled)
        {
            return false;
        }
        if (_text.Trim().Length < _minLength)
        {
            return false;
        }

        ClearSuggestion(fade: false);
        var cancel = new CancellationTokenSource();
        _cancel = cancel;
        int id = _requestId;

        // 1. Active or taken-over Simulation scripted reply (clock-driven deterministic stream!)
        if (_suggestAsync is null && _suggestLegacy is null && _suggestCandidates is null && _simulation is not null)
        {
            string? scripted = _simulation.MatchScriptedReply(_text);
            if (!string.IsNullOrEmpty(scripted))
            {
                _firstChunk = true;
                SetStatus(GhostTextStatus.Thinking);
                _simulation.BeginScriptedStream(id, scripted);
                EnsureClock();
                return true;
            }
            if (_simulation.Suggest is { } simFallback)
            {
                return ExecuteSuggestDelegate(id, simFallback, cancel.Token);
            }
            SetStatus(GhostTextStatus.Idle);
            return false;
        }

        // 2. Official GhostTextSuggest (supports text, Task, IAsyncEnumerable stream, or candidates)
        if (_suggestAsync is not null)
        {
            return ExecuteSuggestDelegate(id, _suggestAsync, cancel.Token);
        }

        // 3. Multi-candidate resolver
        if (_suggestCandidates is not null)
        {
            try
            {
                var list = _suggestCandidates(_text);
                return ApplyCandidates(id, list, fade: true);
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception)
            {
                FailRequest(id);
                return true;
            }
        }

        // 4. Legacy Func<string, string?> resolver
        if (_suggestLegacy is not null)
        {
            try
            {
                string? result = _suggestLegacy(_text);
                if (string.IsNullOrEmpty(result))
                {
                    SetStatus(GhostTextStatus.Idle);
                    return false;
                }
                _firstChunk = true;
                ReceiveChunk(id, result, fade: true);
                CompleteRequest(id);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception)
            {
                FailRequest(id);
                return true;
            }
        }

        // 5. Built-in default pairs (with multi-candidate Alt+] support!)
        return ApplyImmediateSuggestion(_text, fade: true);
    }

    private bool ExecuteSuggestDelegate(int id, GhostTextSuggest suggest, CancellationToken token)
    {
        GhostTextResponse? response;
        try
        {
            response = suggest(_text, token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception)
        {
            FailRequest(id);
            return true;
        }

        if (response is null)
        {
            SetStatus(GhostTextStatus.Idle);
            return false;
        }

        _firstChunk = true;
        if (response.Candidates is { } candidates)
        {
            return ApplyCandidates(id, candidates, fade: true);
        }
        if (response.Text is { } whole)
        {
            ReceiveChunk(id, whole, fade: true);
            CompleteRequest(id);
            return true;
        }

        SetStatus(GhostTextStatus.Thinking);
        if (response.Task is { } task)
        {
            _ = AwaitTask(id, task, token);
        }
        else if (response.Stream is { } stream)
        {
            _ = AwaitStream(id, stream, token);
        }
        EnsureClock();
        return true;
    }

    private async Task AwaitTask(int id, Task<string?> task, CancellationToken token)
    {
        string? result;
        try
        {
            result = await task;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || id != _requestId)
        {
            return;
        }
        catch (Exception)
        {
            FailRequest(id);
            return;
        }
        if (id != _requestId || !IsMounted) return;
        ReceiveChunk(id, result ?? string.Empty, fade: true);
        CompleteRequest(id);
    }

    private async Task AwaitStream(int id, IAsyncEnumerable<string> stream, CancellationToken token)
    {
        try
        {
            await foreach (string chunk in stream.WithCancellation(token))
            {
                if (id != _requestId || !IsMounted) return;
                ReceiveChunk(id, chunk, fade: true);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested || id != _requestId)
        {
            return;
        }
        catch (Exception)
        {
            FailRequest(id);
            return;
        }
        if (IsMounted) CompleteRequest(id);
    }

    internal void ReceiveScriptedChunk(int id, string chunk) => ReceiveChunk(id, chunk, fade: true);

    internal void CompleteScriptedStream(int id) => CompleteRequest(id);

    private void ReceiveChunk(int id, string chunk, bool fade)
    {
        if (id != _requestId || string.IsNullOrEmpty(chunk))
        {
            return;
        }
        if (!_isMultiline)
        {
            chunk = SingleLine(chunk);
        }
        if (_editorEngine.Ghost.Length == 0 || _editorEngine.IsGhostLeaving)
        {
            chunk = StripLeadingSpaceIfNeeded(_text, chunk);
            if (chunk.Length == 0)
            {
                return;
            }
        }
        _editorEngine.AppendGhost(chunk, fade, EffectiveMotionLevel);
        _suggestion = _editorEngine.Ghost;
        if (_firstChunk)
        {
            _firstChunk = false;
            _isStreaming = true;
            SetStatus(GhostTextStatus.Ready);
        }
        SyncDataAttributes();
        SyncHintsImperative();
        InvalidateAllSurfaces();
        EnsureClock();
    }

    private void CompleteRequest(int id)
    {
        if (id != _requestId) return;
        _isStreaming = false;
        _cancel?.Dispose();
        _cancel = null;
        if (_editorEngine.Ghost.Length == 0)
        {
            if (_status != GhostTextStatus.Error)
            {
                SetStatus(GhostTextStatus.Idle);
            }
            return;
        }
        Announce(EffectiveLabels.SuggestionAnnouncement(_editorEngine.Ghost.Trim()));
    }

    private void FailRequest(int id)
    {
        if (id != _requestId) return;
        _cancel?.Dispose();
        _cancel = null;
        _editorEngine.ClearGhost();
        _candidates.Clear();
        _candidateIndex = 0;
        _suggestion = string.Empty;
        _isStreaming = false;
        SetStatus(GhostTextStatus.Error);
        Announce(EffectiveLabels.ErrorAnnouncement);
        SyncDataAttributes();
        InvalidateAllSurfaces();
        EnsureClock();
    }

    private bool ApplyCandidates(int id, IReadOnlyList<string>? list, bool fade)
    {
        _candidates.Clear();
        _candidateIndex = 0;
        if (list is not null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (!string.IsNullOrEmpty(list[i]))
                {
                    _candidates.Add(list[i]);
                }
            }
        }
        if (_candidates.Count == 0)
        {
            SetStatus(GhostTextStatus.Idle);
            return false;
        }
        _firstChunk = true;
        ReceiveChunk(id, _candidates[0], fade);
        CompleteRequest(id);
        return true;
    }

    private bool ApplyImmediateSuggestion(string current, bool fade)
    {
        _candidates.Clear();
        _candidateIndex = 0;
        if (current.Trim().Length < _minLength)
        {
            SetStatus(GhostTextStatus.Idle);
            return false;
        }

        for (int i = 0; i < s_defaultPairs.Length; i++)
        {
            var pair = s_defaultPairs[i];
            for (int c = 0; c < pair.Candidates.Length; c++)
            {
                string full = pair.Prefix + pair.Candidates[c];
                if (full.StartsWith(current, StringComparison.OrdinalIgnoreCase) && full.Length > current.Length)
                {
                    _candidates.Add(full.Substring(current.Length));
                }
            }
            if (_candidates.Count > 0)
            {
                break;
            }
        }

        if (_candidates.Count == 0 && !current.EndsWith('.') && !current.EndsWith('!') && !current.EndsWith('?'))
        {
            _candidates.Add(" and follow up with the team once testing passes.");
            _candidates.Add(" so we can ship the release before Friday.");
        }

        if (_candidates.Count == 0)
        {
            SetStatus(GhostTextStatus.Idle);
            return false;
        }

        int id = _requestId;
        _firstChunk = true;
        ReceiveChunk(id, _candidates[0], fade);
        CompleteRequest(id);
        return true;
    }

    // ------------------------------------------------------------------ Simulation Management

    private void UpdateSimulation()
    {
        if (_suggestLegacy is not null || _suggestAsync is not null || _suggestCandidates is not null)
        {
            if (_sampleState is GhostTextSampleState.Playing or GhostTextSampleState.Finished or GhostTextSampleState.None)
            {
                StopSimulation(takeOver: false);
            }
            return;
        }

        if (_simulation is not null && !ReferenceEquals(_simulation, _simulationProp))
        {
            ReleaseSimulation();
        }

        if (_simulationProp is null)
        {
            return;
        }

        if (_sampleState == GhostTextSampleState.None && IsMounted)
        {
            if (!string.IsNullOrEmpty(_text))
            {
                _sampleState = GhostTextSampleState.Declined;
                return;
            }
            _sampleState = GhostTextSampleState.Playing;
            _simulation = _simulationProp;
            _simulation.Attach(this);
            _simulation.Finished += _onSimulationFinished;
            _editorEngine.SetShowCaret(true);
            SyncChip(animate: false);
        }

        if (_sampleState == GhostTextSampleState.Playing && IsMounted)
        {
            _simulation?.Start();
            EnsureClock();
        }
    }

    private void HandleSimulationFinished()
    {
        _sampleState = GhostTextSampleState.Finished;
        _editorEngine.SetShowCaret(_isFocused);
        InvalidateEditorSurface();
        EnsureClock();
    }

    private void ReleaseSimulation()
    {
        if (_simulation is null) return;
        bool played = _sampleState is GhostTextSampleState.Playing or GhostTextSampleState.Finished;
        _simulation.Finished -= _onSimulationFinished;
        _simulation.Detach();
        _simulation = null;
        if (played)
        {
            SimulateReset();
        }
        if (_sampleState != GhostTextSampleState.Declined)
        {
            _sampleState = GhostTextSampleState.None;
        }
        _editorEngine.SetShowCaret(_isFocused);
        SyncChip(animate: false);
    }

    private void StopSimulation(bool takeOver)
    {
        if (_sampleState is not (GhostTextSampleState.Playing or GhostTextSampleState.Finished or GhostTextSampleState.None))
        {
            return;
        }
        if (_sampleState == GhostTextSampleState.None && takeOver)
        {
            return;
        }
        bool wasPlaying = _simulation?.IsRunning == true;
        _simulation?.Stop();
        _sampleState = takeOver ? GhostTextSampleState.TakenOver : GhostTextSampleState.Declined;
        if (wasPlaying)
        {
            CancelRequest();
            ClearSuggestion(fade: false);
            HideAccepted();
        }
        SyncChip(animate: false);
        EnsureClock();
    }

    internal void SimulateTyping(string ch)
    {
        if (string.IsNullOrEmpty(ch)) return;
        string next = _text + (_isMultiline ? ch : SingleLine(ch));
        ApplyTextMutation(next, fromUserInput: false, notify: true, isSimulatedTyping: true);
    }

    internal void SimulateReset()
    {
        CancelRequest();
        ClearSuggestion(fade: false);
        HideAccepted();
        _editorEngine.EndMerges();
        _text = string.Empty;
        _inputDesynced = true;
        _editorEngine.Text = string.Empty;
        SyncDataAttributes();
        InvalidateAllSurfaces();
    }

    // ------------------------------------------------------------------ Text & Interaction Handling

    private bool _applyingCompletion;

    private void AppendAcceptedText(string completion)
    {
        string previous = _text;
        _text += completion;
        _inputDesynced = true;
        // The transparent native input owns selection, undo and the accessible
        // value. Painting the completion alone would leave all three behind.
        if (_inputRef.Current is not InputElement { IsComposing: false } input) return;
        _applyingCompletion = true;
        try
        {
            int end = input.Value.Length;
            if (input.Value == previous)
                input.ReplaceRange(end, end, completion);
            else
                input.ReplaceRange(0, end, _text);

            _lastInputElementValue = input.Value;
            _inputDesynced = input.Value != _text;
        }
        finally
        {
            _applyingCompletion = false;
        }
    }

    private void HandleNativeInput(InputEvent e)
    {
        // ReplaceRange synchronously raises Input. AcceptAll/Word owns the
        // completion event; routing it as typed text would consume it twice.
        if (_applyingCompletion) return;
        if (_disabled) return;
        StopSimulation(takeOver: true);

        string raw = e.Value ?? string.Empty;
        string next;
        if (!_inputDesynced)
        {
            next = raw;
        }
        else
        {
            // Reconcile delta against last known InputElement value with 0 DOM rebuilds
            if (raw.StartsWith(_lastInputElementValue, StringComparison.Ordinal) && raw.Length >= _lastInputElementValue.Length)
            {
                next = _text + raw.Substring(_lastInputElementValue.Length);
            }
            else if (_lastInputElementValue.StartsWith(raw, StringComparison.Ordinal) && raw.Length < _lastInputElementValue.Length)
            {
                int removed = _lastInputElementValue.Length - raw.Length;
                next = removed >= _text.Length ? string.Empty : _text.Substring(0, _text.Length - removed);
            }
            else
            {
                next = raw;
                _inputDesynced = false;
            }
        }
        _lastInputElementValue = raw;

        if (!_isMultiline)
        {
            next = SingleLine(next);
        }

        ApplyTextMutation(next, fromUserInput: true, notify: true);
    }

    private void ApplyTextMutation(string newText, bool fromUserInput, bool notify, bool isSimulatedTyping = false)
    {
        string oldText = _text;
        if (string.Equals(oldText, newText, StringComparison.Ordinal))
        {
            return;
        }

        _text = newText;
        if (!fromUserInput)
        {
            _inputDesynced = true;
        }
        _editorEngine.EndMerges();
        _editorEngine.Text = newText;
        HideAccepted();

        // Typing through the ghost consumes it in place without asking again!
        string ghost = _editorEngine.Ghost;
        int added = newText.Length - oldText.Length;
        if (HasSuggestion
            && added > 0
            && newText.StartsWith(oldText, StringComparison.Ordinal)
            && ghost.AsSpan().StartsWith(newText.AsSpan(oldText.Length), StringComparison.Ordinal))
        {
            _editorEngine.ConsumeGhost(added);
            _suggestion = _editorEngine.Ghost;
            if (_editorEngine.Ghost.Length == 0 && !_isStreaming)
            {
                ClearSuggestion(fade: false);
                if (!isSimulatedTyping)
                {
                    ScheduleRequest();
                }
            }
            SyncDataAttributes();
            SyncHintsImperative();
            InvalidateAllSurfaces();
            EnsureClock();
            if (notify) OnTextChanged?.Invoke(_text);
            return;
        }

        CancelRequest();
        ClearSuggestion(fade: false);
        if (_status == GhostTextStatus.Error)
        {
            SetStatus(GhostTextStatus.Idle);
        }

        if (!isSimulatedTyping)
        {
            ScheduleRequest();
        }

        SyncDataAttributes();
        SyncHintsImperative();
        InvalidateAllSurfaces();
        EnsureClock();

        if (notify) OnTextChanged?.Invoke(_text);
    }

    private void HandleEditorKeyDown(KeyEvent e)
    {
        if (_disabled || !HasSuggestion)
        {
            return;
        }
        var mods = e.Modifiers;
        if ((string.Equals(e.Key, "Tab", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.Tab)
            && mods == KeyModifiers.None)
        {
            e.PreventDefault();
            AcceptAll();
            return;
        }
        if ((string.Equals(e.Key, "Escape", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.Escape)
            && mods == KeyModifiers.None)
        {
            e.PreventDefault();
            Dismiss();
            return;
        }
        if ((string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.ArrowRight)
            && (mods & (KeyModifiers.Meta | KeyModifiers.Control | KeyModifiers.Alt)) != 0
            && (mods & KeyModifiers.Shift) == 0)
        {
            e.PreventDefault();
            AcceptWord();
            return;
        }
        if ((string.Equals(e.Key, "]", StringComparison.Ordinal) || e.PhysicalKey == PhysicalKey.BracketRight)
            && (mods & KeyModifiers.Alt) != 0)
        {
            e.PreventDefault();
            NextCandidate();
        }
    }

    private void HandleEditorFocus(FocusEvent _)
    {
        _isFocused = true;
        _isKeyboardFocus = !_isTouch;
        StopSimulation(takeOver: true);
        _editorEngine.SetShowCaret(true);
        SyncChromeImperative();
        InvalidateEditorSurface();
        EnsureClock();
    }

    private void HandleEditorBlur(FocusEvent _)
    {
        _isFocused = false;
        _isKeyboardFocus = false;
        if (_simulation?.IsRunning == true)
        {
            SyncChromeImperative();
            return;
        }
        _editorEngine.SetShowCaret(false);
        _debounceActive = false;
        if (_status is GhostTextStatus.Thinking or GhostTextStatus.Ready)
        {
            CancelRequest();
            ClearSuggestion(fade: true);
        }
        SyncChromeImperative();
        InvalidateAllSurfaces();
        EnsureClock();
    }

    private bool ChipActionable => !_disabled && _isHintVisible && ChipState is GhostTextChipState.Ready or GhostTextChipState.Error;

    private void HandleChipClick()
    {
        if (_disabled) return;
        StopSimulation(takeOver: true);
        if (_status == GhostTextStatus.Error)
        {
            Request();
            FocusField();
        }
        else if (HasSuggestion)
        {
            AcceptAll();
        }
        else
        {
            FocusField();
        }
    }

    private void HandleHintsPointerDown(PointerEvent e)
    {
        if (_disabled || !HasSuggestion) return;
        if (_hintsSurfaceRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        float lx = e.Position.X - rect.X;
        float ly = e.Position.Y - rect.Y;
        var pt = new Point(lx, ly);

        if (_hintsEngine.WordHitRect.Contains(pt))
        {
            AcceptWord();
        }
        else if (_hintsEngine.NextHitRect.Contains(pt))
        {
            NextCandidate();
        }
        else if (_hintsEngine.EscHitRect.Contains(pt))
        {
            Dismiss();
        }
    }

    // ------------------------------------------------------------------ Status, Chip & Accepted Hold

    private void SetStatus(GhostTextStatus next)
    {
        if (_status == next) return;
        var old = _status;
        _status = next;
        if (next is GhostTextStatus.Thinking or GhostTextStatus.Ready or GhostTextStatus.Error)
        {
            HideAccepted();
        }
        SyncChip(animate: true);
        SyncHintsImperative();
        SyncDataAttributes();
        OnStatusChanged?.Invoke(next);
        OnStatusChangedDetail?.Invoke(new GhostTextStatusChangedEventArgs(old, next));
    }

    private void ClearSuggestion(bool fade)
    {
        if (fade)
        {
            _editorEngine.FadeOutGhost(EffectiveMotionLevel);
        }
        else
        {
            _editorEngine.ClearGhost();
        }
        _candidates.Clear();
        _candidateIndex = 0;
        _suggestion = string.Empty;
        _isStreaming = false;
        if (_status == GhostTextStatus.Ready)
        {
            SetStatus(GhostTextStatus.Idle);
        }
    }

    private void ShowAccepted()
    {
        _showingAccepted = true;
        _acceptedHoldRemaining = GhostTextTokens.AcceptedHoldSec;
        SyncChip(animate: true);
        EnsureClock();
    }

    private void HideAccepted()
    {
        _acceptedHoldRemaining = 0.0;
        if (_showingAccepted)
        {
            _showingAccepted = false;
            SyncChip(animate: true);
        }
    }

    private string EffectiveModelName
    {
        get
        {
            if (!string.IsNullOrEmpty(_model?.Name)) return _model!.Name;
            if (!string.IsNullOrEmpty(_modelName)) return _modelName;
            return EffectiveLabels.DefaultModelName;
        }
    }

    private void SyncChip(bool animate)
    {
        var state = ChipState;
        _chipEngine.Configure(
            state,
            EffectiveModelName,
            _model?.Mark,
            _model?.MarkColor,
            EffectiveLabels,
            _isTouch,
            EffectiveMotionLevel,
            animate);

        _chipBtnRef.SetTabStop(ChipActionable);
        if (_chipBtnRef.Current is { } chipBtn)
        {
            string accessibleName = state switch
            {
                GhostTextChipState.Thinking => EffectiveLabels.Thinking,
                GhostTextChipState.Ready => EffectiveLabels.AcceptSuggestion,
                GhostTextChipState.Accepted => EffectiveLabels.Accepted,
                GhostTextChipState.Error => EffectiveLabels.RetrySuggestion,
                _ => EffectiveLabels.ModelChip(EffectiveModelName),
            };
            chipBtn.SetAttributeOverride("aria-disabled", ChipActionable ? "false" : "true");
            chipBtn.SetAttributeOverride("aria-label", accessibleName);
            chipBtn.SetAttributeOverride("data-chip-state", state.ToString().ToLowerInvariant());
            chipBtn.SetStyleOverride("display", _isHintVisible ? "inline-flex" : "none");
        }
        InvalidateChipSurface();
    }

    private void SyncHintsImperative()
    {
        _hintsEngine.Configure(EffectiveLabels, _candidateIndex, candidateCount: _candidates.Count);
        bool show = _isHintVisible && !_isNarrow && _status == GhostTextStatus.Ready && !_isTouch;
        if (_hintsSurfaceRef.Current is { } hintsEl)
        {
            hintsEl.SetStyleOverride("display", show ? "block" : "none");
            hintsEl.SetAttributeOverride("data-visible", show ? "true" : "false");
        }
        InvalidateHintsSurface();
    }

    private void SyncChromeImperative()
    {
        var tokens = ArcThemeManager.PeekTokens();
        bool isPlain = _variant == GhostTextVariant.Plain;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-variant", _variant.ToString().ToLowerInvariant());
            root.SetAttributeOverride("data-multiline", _isMultiline ? "true" : "false");
            root.SetAttributeOverride("data-focused", _isFocused ? "true" : "false");
            root.SetStyleOverride("opacity", _disabled ? GhostTextTokens.DisabledOpacity.ToString("0.##", CultureInfo.InvariantCulture) : "1");
        }

        if (_shellRef.Current is { } shell)
        {
            if (isPlain)
            {
                shell.SetStyleOverride("background-color", "transparent");
                shell.SetStyleOverride("border-color", "transparent");
                shell.SetStyleOverride("border-width", "0px");
                shell.SetStyleOverride("border-radius", "0px");
            }
            else
            {
                shell.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.Surface));
                Color borderCol = (_isShellHovered || _isFocused) ? tokens.BorderStrong : tokens.Border;
                shell.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(borderCol));
                shell.SetStyleOverride("border-width", "1px");
                shell.SetStyleOverride("border-radius", "10px");
            }
        }

        if (_focusRingRef.Current is { } ring)
        {
            bool showRing = !isPlain && _isFocused && _isKeyboardFocus;
            ring.SetStyleOverride("display", showRing ? "block" : "none");
            ring.SetStyleOverride("border-color", ArcSpecialAiParts.CssColor(tokens.FocusRing));
        }

        if (_labelRef.Current is { } labelEl)
        {
            bool showLabel = _isMultiline && !string.IsNullOrEmpty(_label);
            labelEl.SetStyleOverride("display", showLabel ? "block" : "none");
            labelEl.SetStyleOverride("padding", isPlain ? "0px 0px 2px 0px" : "10px 14px 0px 14px");
        }

        if (_footerRowRef.Current is { } footerRow)
        {
            footerRow.SetStyleOverride("display", _isMultiline ? "flex" : "none");
            footerRow.SetStyleOverride("padding", isPlain ? "0px" : "0px 8px 0px 14px");
        }

        if (_heightBoxRef.Current is { } heightBox)
        {
            if (!_isMultiline)
            {
                heightBox.SetStyleOverride("padding", "0px 8px 0px 14px");
                heightBox.SetStyleOverride("min-height", FormattableString.Invariant($"{GhostTextTokens.SingleLineHeight:0}px"));
            }
            else
            {
                heightBox.SetStyleOverride("padding", isPlain ? "4px 0px 4px 0px" : "12px 14px 4px 14px");
            }
        }
    }

    private void SyncDataAttributes()
    {
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-status", _status.ToString().ToLowerInvariant());
            root.SetAttributeOverride("data-ready", HasSuggestion ? "true" : "false");
            root.SetAttributeOverride("data-streaming", _isStreaming ? "true" : "false");
            root.SetAttributeOverride("data-candidate-index", _candidateIndex.ToString(CultureInfo.InvariantCulture));
            root.SetAttributeOverride("data-candidate-count", _candidates.Count.ToString(CultureInfo.InvariantCulture));
        }
        if (_inputRef.Current is { } inp)
        {
            inp.SetAttributeOverride("data-value", _text);
        }
        if (_suggestionRef.Current is { } sug)
        {
            sug.SetAttributeOverride("data-suggestion", _suggestion);
        }
    }

    private void Announce(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        _lastAnnouncement = message;
        _announcements.Add(message);
        _announcerRef.Current?.SetAttributeOverride("data-announcement", message);
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (0 idle timers!)

    private bool NeedsClock()
    {
        var level = EffectiveMotionLevel;
        if (_debounceActive) return true;
        if (_acceptedHoldRemaining > 0.0) return true;
        if (_simulation is { IsRunning: true } or { IsStreamActive: true }) return true;
        if (_editorEngine.HasActiveVisualMotion(level)) return true;
        if (_heightTween.IsMoving) return true;
        if (_chipEngine.IsAnimating(level)) return true;
        if (_hintsEngine.IsAnimating(level)) return true;
        return false;
    }

    private void EnsureClock()
    {
        if (!IsMounted || Root?.Clock is null)
        {
            return;
        }
        if (!NeedsClock())
        {
            StopClock();
            return;
        }
        if (_frameTimer is null)
        {
            _lastClock = Root.Clock.Now;
            _hasClock = true;
            _frameTimer = Root.Clock.Schedule(s_frameInterval, _stepFrameAction);
        }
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
        if (!IsMounted || Root?.Clock is null)
        {
            StopClock();
            return;
        }
        if (!DemoViewport.Enabled && _simulation is not null && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && !_isFocused && !_debounceActive &&
            _simulation is { IsRunning: true } &&
            (_viewport ??= new(_rootRef, EnsureClock)).WaitIfHidden(Root))
            return;

        var now = Root.Clock.Now;
        double dt = _hasClock ? Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.25) : 0.016;
        _lastClock = now;
        _hasClock = true;

        var level = EffectiveMotionLevel;

        // 1. Debounce pause countdown
        if (_debounceActive)
        {
            _debounceRemaining -= dt;
            if (_debounceRemaining <= 0.0)
            {
                _debounceActive = false;
                StartRequest();
            }
        }

        // 2. Accepted chip hold countdown (1400 ms)
        if (_acceptedHoldRemaining > 0.0)
        {
            _acceptedHoldRemaining -= dt;
            if (_acceptedHoldRemaining <= 0.0)
            {
                HideAccepted();
            }
        }

        // 3. Scripted simulation & deterministic chunk stream
        if (_simulation is not null && (_simulation.IsRunning || _simulation.IsStreamActive))
        {
            _simulation.Advance(dt);
        }

        // 4. Retained rendering engines (zero DOM rebuilds!)
        bool editorDirty = _editorEngine.Step(dt, level);
        bool heightDirty = _heightTween.Step(dt, level);
        bool chipWasWidthMoving = _chipEngine.IsWidthMoving;
        bool chipDirty = _chipEngine.Step(dt, level);
        bool hintsDirty = _hintsEngine.Step(dt, level);

        if (editorDirty)
        {
            InvalidateEditorSurface(layoutChanged: false);
        }
        if (heightDirty && _isMultiline)
        {
            ApplyHeightOverrideIfChanged(_heightTween.Current);
        }
        if (chipDirty)
        {
            InvalidateChipSurface(layoutChanged: chipWasWidthMoving || _chipEngine.IsWidthMoving);
        }
        if (hintsDirty)
        {
            InvalidateHintsSurface(layoutChanged: false);
        }

        if (NeedsClock() && IsMounted && Root?.Clock is { } nextClock)
        {
            if (_frameTimer is null)
            {
                _frameTimer = nextClock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else if (_frameTimer is null)
        {
            _hasClock = false;
        }
    }

    private void ApplyHeightOverrideIfChanged(double height)
    {
        if (double.IsNaN(_lastAppliedHeight) || Math.Abs(height - _lastAppliedHeight) > 0.05)
        {
            _lastAppliedHeight = height;
            _heightBoxRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{height:0.##}px"));
        }
    }

    // ------------------------------------------------------------------ DrawingSurface Paint & Invalidate

    private void PaintEditorSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var level = EffectiveMotionLevel;
        _editorEngine.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox.Size, tokens, level);

        if (_isMultiline)
        {
            bool isPlain = _variant == GhostTextVariant.Plain;
            float padV = isPlain ? GhostTextTokens.PlainEditorPadY * 2f : (GhostTextTokens.EditorPadTop + GhostTextTokens.EditorPadBottom);
            double targetH = _editorEngine.LastContentHeight + padV;
            _heightTween.SetTarget(targetH, animate: level == ArcMotionLevel.Full);
            ApplyHeightOverrideIfChanged(_heightTween.Current);
            if (_heightTween.IsMoving)
            {
                EnsureClock();
            }
        }
    }

    private void PaintChipSurface(DrawingSurfacePaintContext ctx)
    {
        _chipEngine.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox.Size, ArcThemeManager.PeekTokens(), EffectiveMotionLevel, _icons);
    }

    private void PaintHintsSurface(DrawingSurfacePaintContext ctx)
    {
        _hintsEngine.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox.Size, ArcThemeManager.PeekTokens());
    }

    private void InvalidateEditorSurface(bool layoutChanged = true)
    {
        if (_editorSurfaceRef.Current is DrawingSurfaceElement el)
        {
            if (layoutChanged) el.InvalidateLayout();
            el.InvalidatePaint();
        }
    }

    private void InvalidateChipSurface(bool layoutChanged = true)
    {
        if (_chipSurfaceRef.Current is DrawingSurfaceElement el)
        {
            if (layoutChanged) el.InvalidateLayout();
            el.InvalidatePaint();
        }
    }

    private void InvalidateHintsSurface(bool layoutChanged = true)
    {
        if (_hintsSurfaceRef.Current is DrawingSurfaceElement el)
        {
            if (layoutChanged) el.InvalidateLayout();
            el.InvalidatePaint();
        }
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateEditorSurface();
        InvalidateChipSurface();
        InvalidateHintsSurface();
    }

    // ------------------------------------------------------------------ Build (runs ONCE on mount → BuildCount == 1!)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? GhostTextLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        if (!_initialized)
        {
            _initialized = true;
            InitializeInitialState();
        }

        // 1. Unified editor DrawingSurface (text + ink merge + fading ghost chunks + blinking caret)
        var editorSurface = new DrawingSurface(_paintEditor)
        {
            Measure = _measureEditor,
            Ref = _editorSurfaceRef,
            Class = "block w-full pointer-events-none select-none",
            Role = Role.Image,
            AriaLabel = EffectiveLabels.KeysDescription,
        };
        editorSurface.Attributes["data-slot"] = "arc-ghost-text-editor";

        // 2. Transparent overlaid native Input/TextArea for real keyboard focus, IME, OnInput & OnKeyDown
        UIInput nativeInput = _isMultiline
            ? new UITextArea()
            : new UIInput();
        nativeInput.Ref = _inputRef;
        nativeInput.Value = _text;
        nativeInput.Placeholder = string.Empty;
        nativeInput.Disabled = _disabled;
        nativeInput.Class = "absolute inset-0 w-full h-full opacity-0 cursor-text outline-none resize-none";
        nativeInput.AriaLabel = _label ?? "Ghost text editor";
        nativeInput.OnInput = HandleNativeInput;
        nativeInput.OnKeyDown = HandleEditorKeyDown;
        nativeInput.OnFocus = HandleEditorFocus;
        nativeInput.OnBlur = HandleEditorBlur;
        nativeInput.Attributes["data-slot"] = "arc-ghost-text-input";
        nativeInput.Attributes["data-value"] = _text;

        // Hidden semantic mirror for backward-compatible slot lookup
        var suggestionMirror = new Span
        {
            Ref = _suggestionRef,
            Class = "sr-only",
        };
        suggestionMirror.Attributes["data-slot"] = "arc-ghost-text-suggestion";
        suggestionMirror.Attributes["data-suggestion"] = _suggestion;

        // Height box wrapping editor surface + native input overlay
        var heightBox = new Div
        {
            Ref = _heightBoxRef,
            Class = "relative w-full overflow-hidden",
            Children = [editorSurface, nativeInput, suggestionMirror],
        };

        // 3. Retained keycap hints strip (⌘ → word · Alt+] 1/3 · Esc dismiss)
        var hintsSurface = new DrawingSurface(_paintHints)
        {
            Measure = _measureHints,
            Ref = _hintsSurfaceRef,
            Class = "block shrink-0 cursor-pointer",
            Role = Role.Image,
            AriaLabel = "Keyboard hints",
            OnPointerDown = HandleHintsPointerDown,
        };
        hintsSurface.Attributes["data-slot"] = "arc-ghost-text-hints";

        // 4. Retained 24 px pill chip (Idle / Thinking / Ready / Accepted / Error)
        var chipSurface = new DrawingSurface(_paintChip)
        {
            Measure = _measureChip,
            Ref = _chipSurfaceRef,
            Class = "block shrink-0 pointer-events-none",
            Role = Role.Image,
            AriaLabel = EffectiveLabels.AcceptSuggestion,
        };

        var chipBtn = _chipBtnRef.Render("chip", ChipActionable, enabled =>
        {
            var inner = new UIButton
            {
                Class = "inline-flex items-center justify-end p-0 border-0 bg-transparent outline-none shrink-0" + (enabled ? " cursor-pointer" : ""),
                OnClick = _ => HandleChipClick(),
                OnPointerEnter = _ =>
                {
                    if (_chipEngine.SetHovered(true, EffectiveMotionLevel))
                    {
                        InvalidateChipSurface(layoutChanged: false);
                        EnsureClock();
                    }
                },
                OnPointerLeave = _ =>
                {
                    if (_chipEngine.SetHovered(false, EffectiveMotionLevel))
                    {
                        InvalidateChipSurface(layoutChanged: false);
                        EnsureClock();
                    }
                },
                Children = [chipSurface],
            };
            inner.Attributes["data-slot"] = "arc-ghost-text-chip";
            return inner;
        });

        // Trail row: hints + chip
        var trail = new Div
        {
            Ref = _trailRef,
            Class = "flex items-center gap-2.5 shrink-0",
            Children = [hintsSurface, chipBtn],
        };

        // Optional quiet label row (multi-line)
        var labelRow = new Div
        {
            Ref = _labelRef,
            Class = "text-xs font-medium text-secondary select-none",
            Style = string.IsNullOrEmpty(_label) || !_isMultiline ? "display: none;" : "padding: 10px 14px 0px 14px;",
            Children = [new UIText(_label ?? string.Empty)],
        };

        // Footer row (multi-line): optional footer note at left + trail at right
        var footerNote = new Span
        {
            Ref = _footerNoteRef,
            Class = "text-xs text-muted truncate",
            Children = [new UIText(_footer ?? string.Empty)],
        };

        var footerRow = new Div
        {
            Ref = _footerRowRef,
            Class = "flex items-center justify-between gap-2.5 min-h-10",
            Style = _isMultiline ? "padding: 0px 8px 0px 14px;" : "display: none;",
            Children = [footerNote, trail],
        };

        // Shell container (bordered surface in Field/Compact, transparent in Plain)
        var shellChildren = _isMultiline
            ? new NodeList { labelRow, heightBox, footerRow }
            : new NodeList
            {
                heightBox,
                new Div
                {
                    Class = "flex items-center pr-2.5 shrink-0",
                    Children = [trail],
                },
            };
        var shell = new Div
        {
            Ref = _shellRef,
            Class = _isMultiline
                ? "relative flex w-full flex-col overflow-hidden cursor-text"
                : "relative flex w-full flex-row items-center overflow-hidden cursor-text",
            OnPointerEnter = _ =>
            {
                _isShellHovered = true;
                SyncChromeImperative();
            },
            OnPointerLeave = _ =>
            {
                _isShellHovered = false;
                SyncChromeImperative();
            },
            OnPointerDown = e =>
            {
                _isTouch = e.PointerType == PointerType.Touch;
                StopSimulation(takeOver: true);
            },
            Children = shellChildren,
        };

        // Keyboard focus ring (2px outside shell, visible only on keyboard focus in non-Plain variants)
        var focusRing = new Div
        {
            Ref = _focusRingRef,
            Class = "pointer-events-none absolute -inset-1 rounded-[12px] border-2",
            Style = "display: none;",
        };

        // Polite announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["data-slot"] = "arc-ghost-text-announcer";

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                shell,
                focusRing,
                announcer,
                new DrawingSurface
                {
                    Class = "pointer-events-none absolute inset-x-0 top-0 h-px",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Width > 0) SetMeasuredWidth(box.Width);
                    },
                },
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-ghost-text",
            "relative flex w-full max-w-2xl flex-col",
            Class,
            Rest);
    }

    // ------------------------------------------------------------------ Pure Helpers (1:1 TKCode.Arc)

    /// <summary>Converts line breaks into single spaces for single-line mode.</summary>
    internal static string SingleLine(string text)
        => text.Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ').Replace('\r', ' ');

    /// <summary>Returns the next word of <paramref name="ghost"/>: its leading whitespace plus characters up to the next whitespace.</summary>
    internal static string NextWord(string ghost)
    {
        if (string.IsNullOrEmpty(ghost)) return string.Empty;
        int i = 0;
        while (i < ghost.Length && char.IsWhiteSpace(ghost[i])) i++;
        while (i < ghost.Length && !char.IsWhiteSpace(ghost[i])) i++;
        return ghost[..i];
    }

    /// <summary>Strips leading whitespace from <paramref name="chunk"/> when <paramref name="text"/> already ends with whitespace.</summary>
    internal static string StripLeadingSpaceIfNeeded(string text, string chunk)
    {
        if (!string.IsNullOrEmpty(text) && char.IsWhiteSpace(text[^1]))
        {
            return chunk.TrimStart();
        }
        return chunk;
    }
}
