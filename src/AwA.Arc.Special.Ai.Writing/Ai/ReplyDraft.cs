using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Tiny isolated editor bridge so syncing the <see cref="TextArea"/> value when a draft completes
/// never triggers a rebuild of the parent <see cref="ReplyDraft"/> component (<c>BuildCount</c> stays strictly constant).
/// </summary>
internal sealed partial class ReplyDraftEditorHost : Component
{
    private string _value = string.Empty;
    private bool _readOnly;
    private string _placeholder = "Write or refine your reply...";
    private string _ariaLabel = "Draft reply";

    public Action<string>? OnUserInput { get; set; }
    public Action<ReplyDraftEditorHost>? OnHostMounted { get; set; }
    public bool AutoSize { get; set; }
    private int _layoutVersion;
    public string InitialValue { get; set; } = string.Empty;
    public bool InitiallyReadOnly { get; set; }
    public string InitialAriaLabel { get; set; } = "Draft reply";

    protected override void OnMount()
    {
        _value = InitialValue;
        _readOnly = InitiallyReadOnly;
        _ariaLabel = InitialAriaLabel;
        OnHostMounted?.Invoke(this);
    }

    public void CommitDraft(string value, bool readOnly, string? ariaLabel = null)
    {
        value ??= string.Empty;
        bool changed = !string.Equals(_value, value, StringComparison.Ordinal)
            || _readOnly != readOnly
            || (ariaLabel is not null && !string.Equals(_ariaLabel, ariaLabel, StringComparison.Ordinal));
        _value = value;
        _readOnly = readOnly;
        if (ariaLabel is not null) _ariaLabel = ariaLabel;
        if (changed && IsMounted)
        {
            _layoutVersion++;
            Invalidate();
        }
    }

    protected override Node Build()
    {
        var editor = new TextArea
        {
            Value = _value,
            ReadOnly = _readOnly,
            TabIndex = _readOnly ? -1 : null,
            Placeholder = _placeholder,
            Class = "min-h-[84px] w-full resize-none border-0 bg-transparent p-0 text-[14px] leading-[22px] text-foreground placeholder:text-muted outline-none",
            OnInput = e =>
            {
                _value = e.Value;
                OnUserInput?.Invoke(e.Value);
                if (AutoSize)
                {
                    _layoutVersion++;
                    Invalidate();
                }
            },
        };
        editor.Attributes["data-slot"] = "arc-reply-draft-editor";
        editor.Attributes["aria-label"] = _ariaLabel;
        if (!AutoSize) return editor;
        editor.Class = "absolute inset-0 h-full w-full resize-none border-0 bg-transparent p-0 text-[13px] leading-[22px] text-foreground outline-none";
        editor.Style = "min-height:0;resize:none";
        var measure = new DrawingSurface
        {
            Class = "block w-full pointer-events-none",
            LayoutVersion = _layoutVersion,
            Measure = ctx =>
            {
                float width = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1 ? ctx.AvailableWidth : 480;
                var layout = ctx.TextEngine.CreateLayout(_value, new ParagraphStyle
                {
                    TextStyle = new TextStyle
                    {
                        FontFamilies = ReplyDraftToken.UiFonts,
                        FontSize = 13,
                        LineHeight = new LineHeight(new PixelLineHeight(22)),
                    },
                    WhiteSpace = WhiteSpace.PreWrap,
                }, width);
                return new Size(width, Math.Clamp(MathF.Ceiling(layout.Height), 22, 484));
            },
        };
        measure.Attributes["aria-hidden"] = "true";
        return new Div { Class = "relative w-full", Children = [measure, editor] };
    }
}

/// <summary>
/// AI email/message reply drafter (1:1 port of official <c>TKCode.Arc.ReplyDraft</c>) rebuilt on retained
/// <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with strictly zero
/// per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Incoming email context header with source mail mark, subject, arrival timestamp, sender avatar/initials,
///     name, address, recipient line, and multi-paragraph body indented under the avatar (drops below 480 px).</item>
///   <item>AI reply section with model mark, heading, right-aligned retained status line (glyph + crossfading word
///     with calm shimmer while Drafting/Rewriting/Inserting), and quick-reply intent chips.</item>
///   <item>Retained streaming draft surface with shimmering "Reading Maya's email" line, 3–8 word chunks fading in
///     over 140 ms via <c>ParagraphBuilder.BuildOrUpdateInPlace</c>, dimmed rewrite crossfade (100 ms out / 160 ms in + 2 px rise),
///     critically damped 0.26 s settle-spring height box, empty prompt, error alert with Try again, and editable plain-text editor.</item>
///   <item>Gliding Tone (Friendly/Concise/Formal) and Length (Short/Medium/Long) option groups on muted pill tracks
///     with 0.26 s settle-spring pill, roving tabindex, arrow/Home/End keyboard navigation, and responsive Narrow stacking (&lt; 460 px).</item>
///   <item>Footer with platform shortcut hint (<c>⌘ Enter</c> / <c>Ctrl Enter</c>), Regenerate, Copy → Check spring-morph
///     button, and Insert button (with async <see cref="InsertHandler"/> support and Cmd/Ctrl+Enter shortcut).</item>
/// </list>
/// </summary>
public sealed partial class ReplyDraft : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly ReplyDraftTone[] s_tones =
    [
        ReplyDraftTone.Friendly,
        ReplyDraftTone.Concise,
        ReplyDraftTone.Formal,
    ];

    private static readonly ReplyDraftLength[] s_lengths =
    [
        ReplyDraftLength.Short,
        ReplyDraftLength.Medium,
        ReplyDraftLength.Long,
    ];

    private static readonly ReplyDraftMessage s_defaultMessage = new(
        "Maya Chen",
        "Q4 design review schedule",
        "Hi team, could we lock in Thursday at 2:00 PM for the Q4 design review? Let me know if you want to walk through the mobile navigation prototypes first.",
        "maya@arcstudio.dev",
        "10:24 AM");

    private static readonly ReplyDraftSuggestion[] s_defaultSuggestions =
    [
        new("confirm", "Sounds good"),
        new("reschedule", "Propose Friday"),
        new("agenda", "Confirm agenda"),
    ];

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> BodyRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> DraftBoxRef = new();
        public readonly Ref<Element> StreamWrapRef = new();
        public readonly Ref<Element> StreamSurfaceRef = new();
        public readonly Ref<Element> EditorWrapRef = new();
        public readonly Ref<Element> EmptyWrapRef = new();
        public readonly Ref<Element> AlertWrapRef = new();
        public readonly Ref<Element> AlertMsgRef = new();
        public readonly Ref<Element> ControlsRef = new();
        public readonly Ref<Element> ControlsDividerRef = new();
        public readonly Ref<Element> ToneStripRef = new();
        public readonly Ref<Element> ToneGlideSurfaceRef = new();
        public readonly Ref<Element> LengthStripRef = new();
        public readonly Ref<Element> LengthGlideSurfaceRef = new();
        public readonly Ref<Element> RegenBtnRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> InsertBtnRef = new();
        public readonly Ref<Element> InsertLabelReadyRef = new();
        public readonly Ref<Element> InsertLabelInsertedRef = new();
        public readonly Ref<Element> InsertLabelBusyRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly List<Ref<Element>> ChipRefs = [];
        public readonly AiTabStop[] ToneBtnRefs = [new(), new(), new()];
        public readonly AiTabStop[] LengthBtnRefs = [new(), new(), new()];

        public readonly ReplyDraftOptionGlideEngine ToneGlide = new();
        public readonly ReplyDraftOptionGlideEngine LengthGlide = new();
        public readonly ReplyDraftStatusEngine StatusEngine = new();
        public readonly ReplyDraftStreamEngine StreamEngine = new();
        public readonly ReplyDraftCopyEngine CopyEngine = new();
        public readonly List<string> Announcements = [];

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;

        public Runtime(ReplyDraft owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.HandleThemeChanged;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // Structural refs (lazily allocated so discarded parent-rebuild carriers allocate zero refs/engines)
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _bodyRef => Rt.BodyRef;
    private readonly Ref<Element> _replySectionRef = new();
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _draftBoxRef => Rt.DraftBoxRef;
    private Ref<Element> _streamWrapRef => Rt.StreamWrapRef;
    private Ref<Element> _streamSurfaceRef => Rt.StreamSurfaceRef;
    private Ref<Element> _editorWrapRef => Rt.EditorWrapRef;
    private Ref<Element> _emptyWrapRef => Rt.EmptyWrapRef;
    private Ref<Element> _alertWrapRef => Rt.AlertWrapRef;
    private Ref<Element> _alertMsgRef => Rt.AlertMsgRef;
    private Ref<Element> _controlsRef => Rt.ControlsRef;
    private Ref<Element> _controlsDividerRef => Rt.ControlsDividerRef;
    private Ref<Element> _toneStripRef => Rt.ToneStripRef;
    private Ref<Element> _toneGlideSurfaceRef => Rt.ToneGlideSurfaceRef;
    private Ref<Element> _lengthStripRef => Rt.LengthStripRef;
    private Ref<Element> _lengthGlideSurfaceRef => Rt.LengthGlideSurfaceRef;
    private Ref<Element> _regenBtnRef => Rt.RegenBtnRef;
    private Ref<Element> _copyBtnRef => Rt.CopyBtnRef;
    private Ref<Element> _copySurfaceRef => Rt.CopySurfaceRef;
    private Ref<Element> _insertBtnRef => Rt.InsertBtnRef;
    private Ref<Element> _insertLabelReadyRef => Rt.InsertLabelReadyRef;
    private Ref<Element> _insertLabelInsertedRef => Rt.InsertLabelInsertedRef;
    private Ref<Element> _insertLabelBusyRef => Rt.InsertLabelBusyRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private List<Ref<Element>> _chipRefs => Rt.ChipRefs;
    private AiTabStop[] _toneBtnRefs => Rt.ToneBtnRefs;
    private AiTabStop[] _lengthBtnRefs => Rt.LengthBtnRefs;

    // Retained visual engines
    private ReplyDraftOptionGlideEngine _toneGlide => Rt.ToneGlide;
    private ReplyDraftOptionGlideEngine _lengthGlide => Rt.LengthGlide;
    private ReplyDraftStatusEngine _statusEngine => Rt.StatusEngine;
    private ReplyDraftStreamEngine _streamEngine => Rt.StreamEngine;
    private ReplyDraftCopyEngine _copyEngine => Rt.CopyEngine;

    // Isolated editor host
    private bool InlineControls => PlayingSimulation?.RenewalTour == true;
    private readonly Ref<Element> _normalRegen = new();
    private readonly Ref<Element> _retryRegen = new();
    private ReplyDraftEditorHost? _editorHost;

    // Cached delegates
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;

    // Backing fields for public properties
    private ReplyDraftMessage? _message;
    private IReadOnlyList<ReplyDraftSuggestion>? _suggestions;
    private string? _selectedSuggestionId;
    private string? _selectedSuggestionIdProp;
    private bool _selectedSuggestionIdExplicit;
    private ReplyDraftModel? _model;
    private string _modelName = "Arc Writer";
    private ReplyDraftTone _tone = ReplyDraftTone.Friendly;
    private ReplyDraftTone _toneProp = ReplyDraftTone.Friendly;
    private bool _toneExplicit;
    private ReplyDraftLength _length = ReplyDraftLength.Medium;
    private ReplyDraftLength _lengthProp = ReplyDraftLength.Medium;
    private bool _lengthExplicit;
    private ReplyDraftSimulation? _simulation;
    private ReplyDraftLabels? _labels;
    private ReplyDraftLabels EffectiveLabels =>
        _labels ?? ReplyDraftLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private bool _autoStart = true;
    private bool? _autoPlay;
    private bool? _isSimulated;
    private SvgDocument? _sourceMark;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;
    private bool _showCopyButton = true;

    // Runtime state (zero State<T> so interactions & animations cause 0 DOM rebuilds)
    private ReplyDraftStatus _status = ReplyDraftStatus.Ready;
    private string _draft = string.Empty;
    private bool _compact;
    private bool _narrow;
    private int _buildCount;
    private int _lastStreamMinHeight = -1;

    // Single UIClock loop
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _inStepFrame;
    private bool _themeSubscribed;
    private string _lastAnnouncement = string.Empty;
    private List<string> _announcements => Rt.Announcements;

    public ReplyDraft()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not ReplyDraft o) return false;
        return Equals(_message, o._message)
            && ReferenceEquals(_suggestions, o._suggestions)
            && _selectedSuggestionIdExplicit == o._selectedSuggestionIdExplicit
            && (!_selectedSuggestionIdExplicit || string.Equals(_selectedSuggestionIdProp, o._selectedSuggestionIdProp, StringComparison.Ordinal))
            && Equals(_model, o._model)
            && string.Equals(_modelName, o._modelName, StringComparison.Ordinal)
            && _toneExplicit == o._toneExplicit
            && (!_toneExplicit || _toneProp == o._toneProp)
            && _lengthExplicit == o._lengthExplicit
            && (!_lengthExplicit || _lengthProp == o._lengthProp)
            && ReferenceEquals(DraftBuilder, o.DraftBuilder)
            && ReferenceEquals(Generator, o.Generator)
            && ReferenceEquals(InsertHandler, o.InsertHandler)
            && Equals(_simulation, o._simulation)
            && _autoStart == o._autoStart
            && _autoPlay == o._autoPlay
            && _isSimulated == o._isSimulated
            && ReferenceEquals(_sourceMark, o._sourceMark)
            && ReferenceEquals(_labels, o._labels)
            && _showCopyButton == o._showCopyButton
            && _motionLevelOverride == o._motionLevelOverride
            && _containerWidthOverride == o._containerWidthOverride
            && Equals(OnInsert, o.OnInsert)
            && Equals(OnCopy, o.OnCopy)
            && Equals(OnToneChanged, o.OnToneChanged)
            && Equals(OnLengthChanged, o.OnLengthChanged)
            && Equals(OnSuggestionSelected, o.OnSuggestionSelected)
            && Equals(OnDraftCompleted, o.OnDraftCompleted)
            && Equals(OnInsertRequested, o.OnInsertRequested)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (ReplyDraft)other;
        Message = o._message;
        Suggestions = o._suggestions;
        if (o._selectedSuggestionIdExplicit)
        {
            SelectedSuggestionId = o._selectedSuggestionIdProp;
        }
        else if (_selectedSuggestionIdExplicit)
        {
            _selectedSuggestionIdExplicit = false;
            _selectedSuggestionIdProp = null;
        }
        Model = o._model;
        ModelName = o._modelName;
        if (o._toneExplicit)
        {
            Tone = o._toneProp;
        }
        else if (_toneExplicit)
        {
            _toneExplicit = false;
            _toneProp = ReplyDraftTone.Friendly;
        }
        if (o._lengthExplicit)
        {
            Length = o._lengthProp;
        }
        else if (_lengthExplicit)
        {
            _lengthExplicit = false;
            _lengthProp = ReplyDraftLength.Medium;
        }
        DraftBuilder = o.DraftBuilder;
        Generator = o.Generator;
        InsertHandler = o.InsertHandler;
        Simulation = o._simulation;
        AutoStart = o._autoStart;
        AutoPlay = o._autoPlay;
        IsSimulated = o._isSimulated;
        SourceMark = o._sourceMark;
        if (!ReferenceEquals(_labels, o._labels)) Labels = o._labels;
        ShowCopyButton = o._showCopyButton;
        MotionLevelOverride = o._motionLevelOverride;
        ContainerWidthOverride = o._containerWidthOverride;
        OnInsert = o.OnInsert;
        OnCopy = o.OnCopy;
        OnToneChanged = o.OnToneChanged;
        OnLengthChanged = o.OnLengthChanged;
        OnSuggestionSelected = o.OnSuggestionSelected;
        OnDraftCompleted = o.OnDraftCompleted;
        OnInsertRequested = o.OnInsertRequested;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Incoming message to compose a reply to; null falls back to <see cref="Simulation"/> or built-in default.</summary>
    public ReplyDraftMessage? Message
    {
        get => _message;
        set
        {
            if (Equals(_message, value)) return;
            _message = value;
            if (IsMounted)
            {
                Reset();
                Invalidate();
            }
        }
    }

    /// <summary>Quick-reply intent chips shown above the draft.</summary>
    public IReadOnlyList<ReplyDraftSuggestion>? Suggestions
    {
        get => _suggestions;
        set
        {
            if (ReferenceEquals(_suggestions, value)) return;
            _suggestions = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Id of the selected quick-reply chip; null or unknown falls back to the first suggestion.</summary>
    public string? SelectedSuggestionId
    {
        get => _selectedSuggestionId;
        set
        {
            _selectedSuggestionIdProp = value;
            _selectedSuggestionIdExplicit = true;
            if (string.Equals(_selectedSuggestionId, value, StringComparison.Ordinal)) return;
            _selectedSuggestionId = value;
            if (IsMounted)
            {
                SyncChipsImperative();
                if (_started)
                {
                    Begin(ReplyDraftMode.Draft, hold: true);
                }
            }
        }
    }

    /// <summary>Model credit (name, optional mark glyph and color).</summary>
    public ReplyDraftModel? Model
    {
        get => _model;
        set
        {
            if (Equals(_model, value)) return;
            _model = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Model name credited on the reply (backward-compatible string shortcut for <see cref="Model"/>).</summary>
    public string ModelName
    {
        get => _modelName;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_modelName, next, StringComparison.Ordinal)) return;
            _modelName = next;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Voice tone (Friendly, Concise, Formal).</summary>
    public ReplyDraftTone Tone
    {
        get => _tone;
        set
        {
            _toneProp = value;
            _toneExplicit = true;
            if (_tone == value) return;
            SetToneInternal(value, fromReader: false);
        }
    }

    /// <summary>Length target (Short, Medium, Long).</summary>
    public ReplyDraftLength Length
    {
        get => _length;
        set
        {
            _lengthProp = value;
            _lengthExplicit = true;
            if (_length == value) return;
            SetLengthInternal(value, fromReader: false);
        }
    }

    /// <summary>Synchronous legacy draft builder (<c>(intentId, tone, length) =&gt; text</c>).</summary>
    public Func<string, ReplyDraftTone, ReplyDraftLength, string>? DraftBuilder { get; set; }

    /// <summary>Async streaming draft generator (1:1 TKCode.Arc <see cref="ReplyDraftGenerator"/>).</summary>
    public ReplyDraftGenerator? Generator { get; set; }

    /// <summary>Async insert handler showing Inserting status while running.</summary>
    public ReplyDraftInsertHandler? InsertHandler { get; set; }

    /// <summary>Showcase simulation (message, suggestions, model, and pre-written replies).</summary>
    public ReplyDraftSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (Equals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted)
            {
                Reset();
                Invalidate();
            }
        }
    }

    /// <summary>Starts the first draft automatically on mount when using <see cref="Simulation"/> or <see cref="Generator"/>.</summary>
    public bool AutoStart
    {
        get => _autoStart;
        set => _autoStart = value;
    }

    /// <summary>
    /// Tours Concise -> Formal -> Short -> 2nd quick reply -> Insert -> reset on a loop; stops on first pointer or key interaction.
    /// Null turns it on only while a <see cref="Simulation"/> plays.
    /// </summary>
    public bool? AutoPlay
    {
        get => _autoPlay;
        set
        {
            _autoPlay = value;
            if (IsMounted) ScheduleTour();
        }
    }

    /// <summary>Adds "Simulated, nothing was sent" to announcements and errors.</summary>
    public bool? IsSimulated
    {
        get => _isSimulated;
        set => _isSimulated = value;
    }

    /// <summary>Optional custom mail/source mark glyph shown before the subject.</summary>
    public SvgDocument? SourceMark
    {
        get => _sourceMark;
        set
        {
            if (ReferenceEquals(_sourceMark, value)) return;
            _sourceMark = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Localization table for every visible string and announcement.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ReplyDraftLabels Labels
    {
        get => _labels ?? ReplyDraftLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            var labels = EffectiveLabels;
            _copyEngine.SetLabels(labels.Copy, labels.Copied);
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Whether the Copy button is shown alongside Regenerate and Insert (default true for backward compatibility).</summary>
    public bool ShowCopyButton
    {
        get => _showCopyButton;
        set
        {
            if (_showCopyButton == value) return;
            _showCopyButton = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Per-instance motion level override (<c>Full</c>, <c>Reduced</c>, <c>Off</c>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    SnapAllEngines();
                }
                UpdateClock();
            }
        }
    }

    /// <summary>Optional container width override for deterministic responsive testing.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            _containerWidthOverride = value;
            if (IsMounted && value is > 0)
            {
                ApplyBreakpoints((float)value.Value);
            }
        }
    }

    /// <summary>The current draft text, including user edits.</summary>
    public string Draft => _draft;

    /// <summary>Current lifecycle status.</summary>
    public ReplyDraftStatus Status => _status;

    /// <summary>Invoked when Insert is clicked with the current draft string (backward compatible).</summary>
    public Action<string>? OnInsert { get; set; }

    /// <summary>Invoked when Copy is clicked with the current draft string (backward compatible).</summary>
    public Action<string>? OnCopy { get; set; }

    /// <summary>Invoked when the reader picks a new tone.</summary>
    public Action<ReplyDraftTone>? OnToneChanged { get; set; }

    /// <summary>Invoked when the reader picks a new length.</summary>
    public Action<ReplyDraftLength>? OnLengthChanged { get; set; }

    /// <summary>Invoked when the reader selects a quick-reply chip.</summary>
    public Action<ReplyDraftSuggestion>? OnSuggestionSelected { get; set; }

    /// <summary>Invoked each time a draft or rewrite finishes.</summary>
    public Action<ReplyDraftEventArgs>? OnDraftCompleted { get; set; }

    /// <summary>Invoked when Insert is triggered (click or Cmd/Ctrl+Enter) before <see cref="InsertHandler"/> runs.</summary>
    public Action<ReplyDraftEventArgs>? OnInsertRequested { get; set; }

    /// <summary>Invoked once mounted (useful for tests &amp; imperative controllers).</summary>
    public Action<ReplyDraft>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public imperative helpers

    /// <summary>Selects a quick-reply chip by id and streams a fresh draft.</summary>
    public void SelectSuggestion(string suggestionId)
    {
        var list = DisplayedSuggestions;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, suggestionId, StringComparison.Ordinal))
            {
                SelectSuggestionInternal(list[i], fromReader: true);
                return;
            }
        }
    }

    /// <summary>Sets the tone and triggers a rewrite (or restarts an active draft).</summary>
    public void SetTone(ReplyDraftTone tone) => SetToneInternal(tone, fromReader: true);

    /// <summary>Sets the length and triggers a rewrite (or restarts an active draft).</summary>
    public void SetLength(ReplyDraftLength length) => SetLengthInternal(length, fromReader: true);

    // ------------------------------------------------------------------ Internal test & fidelity inspection

    internal int BuildCount => _buildCount;
    internal bool IsClockActive => _timer is not null;
    internal bool IsCompact => _compact;
    internal bool IsNarrow => _narrow;
    internal ReplyDraftOptionGlideEngine ToneGlideEngine => _toneGlide;
    internal ReplyDraftOptionGlideEngine LengthGlideEngine => _lengthGlide;
    internal ReplyDraftStreamEngine StreamEngine => _streamEngine;
    internal ReplyDraftStatusEngine StatusEngine => _statusEngine;
    internal ReplyDraftCopyEngine CopyEngine => _copyEngine;
    internal double SimulatedReadDelaySeconds { get; set; } = ReplyDraftToken.ReadDelaySeconds;
    internal double SimulatedRewriteDelaySeconds { get; set; } = ReplyDraftToken.RewriteDelaySeconds;

    internal ReplyDraftSimulation? PlayingSimulation => _message is null ? _simulation : null;

    internal ReplyDraftMessage DisplayedMessage => _message ?? PlayingSimulation?.Message ?? s_defaultMessage;

    internal IReadOnlyList<ReplyDraftSuggestion> DisplayedSuggestions =>
        _suggestions ?? PlayingSimulation?.Suggestions ?? s_defaultSuggestions;

    internal ReplyDraftModel DisplayedModel =>
        _model ?? PlayingSimulation?.Model ?? new ReplyDraftModel(_modelName, ArcIcons.Sparkles);

    internal bool CanDraft =>
        PlayingSimulation is { Message: not null }
        || _message is not null
        || Generator is not null
        || DraftBuilder is not null
        || true; // Built-in default message & composer is always available

    internal ReplyDraftSuggestion? EffectiveSuggestion
    {
        get
        {
            var list = DisplayedSuggestions;
            if (list.Count == 0) return null;
            if (!string.IsNullOrEmpty(_selectedSuggestionId))
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (string.Equals(list[i].Id, _selectedSuggestionId, StringComparison.Ordinal))
                    {
                        return list[i];
                    }
                }
            }
            return list[0];
        }
    }

    internal bool EffectiveSimulated => _isSimulated ?? (PlayingSimulation is not null || Generator is null);

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        var labels = EffectiveLabels;
        _copyEngine.SetLabels(labels.Copy, labels.Copied);

        if (_containerWidthOverride is > 0)
        {
            ApplyBreakpoints((float)_containerWidthOverride.Value);
        }

        // Initialize starting state cleanly:
        // - If AutoStart == false -> start Idle showing empty prompt + "Draft reply" button.
        // - If Simulation or Generator is explicitly configured -> start 1:1 streaming lifecycle on mount.
        // - Otherwise (default new ReplyDraft() or legacy DraftBuilder) -> start Ready immediately so
        //   immediate clicks on arc-reply-draft-insert work on frame 0 (100% backward compatible).
        if (!_autoStart)
        {
            _started = false;
            _draft = string.Empty;
            _status = ReplyDraftStatus.Idle;
            _statusEngine.SetStatus(ReplyDraftStatusKind.Idle, labels.NoDraft, EffectiveMotionLevel, animate: false);
            SyncDraftVisuals();
        }
        else if (PlayingSimulation is not null || Generator is not null)
        {
            StartDraft();
        }
        else
        {
            _started = true;
            var msg = DisplayedMessage;
            string intentId = EffectiveSuggestion?.Id ?? "confirm";
            _draft = DraftBuilder is not null
                ? DraftBuilder(intentId, _tone, _length)
                : ReplyDraftSimulation.ComposeDefaultReply(intentId, _tone, _length, msg);
            _status = ReplyDraftStatus.Ready;
            _statusEngine.SetStatus(ReplyDraftStatusKind.Ready, labels.Ready, EffectiveMotionLevel, animate: false);
            _editorHost?.CommitDraft(_draft, readOnly: false, ariaLabel: labels.DraftText);
            SyncDraftVisuals();
            ScheduleTour();
        }

        SyncChipsImperative();
        SyncOptionGroupsImperative(animate: false);
        SyncButtonsImperative();
        UpdateClock();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelRun();
        StopTourTimer();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        SnapAllEngines();
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (Zero Idle Timers)

    private bool WantsFrameLoop()
    {
        if (!IsMounted) return false;
        if (_clockStreamActive || _tourScheduled) return true;

        var motion = EffectiveMotionLevel;
        if (_toneGlide.IsAnimating || _lengthGlide.IsAnimating) return true;
        if (_statusEngine.IsAnimating(motion)) return true;
        if (_streamEngine.IsAnimating(motion)) return true;
        if (_copyEngine.IsAnimating(motion)) return true;
        return false;
    }

    private void UpdateClock()
    {
        if (_inStepFrame) return;
        if (WantsFrameLoop())
        {
            if (_timer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopClock();
        }
    }

    private void StopClock()
    {
        _timer?.Dispose();
        _timer = null;
        _hasClock = false;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }
        if (PlayingSimulation is not null && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _timer))
        {
            _hasClock = false;
            return;
        }

        _inStepFrame = true;
        try
        {
            double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
            _lastClock = clock.Now;
            if (dt <= 0.0001 || dt > 0.25)
            {
                dt = s_frameInterval.TotalSeconds;
            }
            _hasClock = true;

            var motion = EffectiveMotionLevel;

            if (!_containerWidthOverride.HasValue && _rootRef.Current is { } rootEl)
            {
                float w = rootEl.GetBoundingClientRect().Width;
                if (w > 1f) ApplyBreakpoints(w);
            }

            if (_clockStreamActive)
            {
                StepClockStream(dt);
            }

            if (_tourScheduled)
            {
                StepTour(dt);
            }

            if (_toneGlide.Step(dt, motion)) InvalidateSurface(_toneGlideSurfaceRef);
            if (_lengthGlide.Step(dt, motion)) InvalidateSurface(_lengthGlideSurfaceRef);
            if (_statusEngine.Step(dt, motion)) InvalidateSurface(_statusSurfaceRef);

            if (_streamEngine.Step(dt, motion, out bool rewriteFinished))
            {
                InvalidateSurface(_streamSurfaceRef);
                SyncStreamHeightImperative();
                if (rewriteFinished)
                {
                    SyncDraftVisuals();
                }
            }

            if (_copyEngine.Step(dt, motion)) InvalidateSurface(_copySurfaceRef);
        }
        finally
        {
            _inStepFrame = false;
        }

        if (WantsFrameLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void HandleThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            SnapAllEngines();
        }
        InvalidateSurface(_toneGlideSurfaceRef);
        InvalidateSurface(_lengthGlideSurfaceRef);
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_streamSurfaceRef);
        InvalidateSurface(_copySurfaceRef);
        SyncChipsImperative();
        SyncOptionGroupsImperative(animate: false);
        UpdateClock();
    }

    private void SnapAllEngines()
    {
        _toneGlide.Snap();
        _lengthGlide.Snap();
        _statusEngine.Snap();
        _streamEngine.Snap();
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
        => (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ------------------------------------------------------------------ Imperative State & Style Updates (0 DOM Rebuilds)

    private void SetStatus(ReplyDraftStatus status)
    {
        _status = status;
        var labels = EffectiveLabels;
        var (kind, text) = status switch
        {
            ReplyDraftStatus.Drafting => (ReplyDraftStatusKind.Working, labels.Drafting),
            ReplyDraftStatus.Rewriting => (ReplyDraftStatusKind.Working, labels.Rewriting),
            ReplyDraftStatus.Inserting => (ReplyDraftStatusKind.Working, labels.Inserting),
            ReplyDraftStatus.Inserted => (ReplyDraftStatusKind.Done, labels.Inserted),
            ReplyDraftStatus.Failed => (ReplyDraftStatusKind.Failed, labels.Failed),
            ReplyDraftStatus.Ready when _readyFailure is { } fail => (ReplyDraftStatusKind.Failed, fail),
            ReplyDraftStatus.Ready => (ReplyDraftStatusKind.Ready, labels.Ready),
            _ => (ReplyDraftStatusKind.Idle, labels.NoDraft),
        };

        if (_statusEngine.SetStatus(kind, text, EffectiveMotionLevel, animate: IsMounted))
        {
            InvalidateSurface(_statusSurfaceRef);
        }

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("aria-busy", IsRunning ? "true" : "false");
            rootEl.SetAttributeOverride("data-status", status.ToString().ToLowerInvariant());
        }

        SyncDraftVisuals();
        SyncButtonsImperative();
        UpdateClock();
    }

    private (bool Stream, bool Editor, bool Empty, bool Alert) DraftLayers()
    {
        bool showStream = _streamEngine.Mode != ReplyDraftStreamVisualMode.Hidden;
        bool showEmpty = _status == ReplyDraftStatus.Idle && !showStream;
        bool showAlert = _status == ReplyDraftStatus.Failed && !showStream;
        bool showEditor = !showEmpty && !showAlert
            && (_status is ReplyDraftStatus.Ready or ReplyDraftStatus.Rewriting or ReplyDraftStatus.Inserting or ReplyDraftStatus.Inserted)
            && !_streamEngine.IsRewriteCrossfading;

        return (showStream, showEditor, showEmpty, showAlert);
    }

    private void SyncDraftVisuals()
    {
        var (showStream, showEditor, showEmpty, showAlert) = DraftLayers();
        _streamWrapRef.Current?.SetStyleOverride("display", showStream ? "block" : "none");
        _editorWrapRef.Current?.SetStyleOverride("display", showEditor ? "block" : "none");
        _emptyWrapRef.Current?.SetStyleOverride("display", showEmpty ? "flex" : "none");
        _alertWrapRef.Current?.SetStyleOverride("display", showAlert ? "flex" : "none");

        if (_editorWrapRef.Current is { } editorWrap)
        {
            bool dimmed = _status == ReplyDraftStatus.Rewriting;
            editorWrap.SetStyleOverride("opacity", dimmed ? "0.5" : "1");
            editorWrap.SetStyleOverride("pointer-events", dimmed ? "none" : "auto");
        }

        if (showAlert && _alertMsgRef.Current is { } alertEl && _failure is not null)
        {
            alertEl.SetAttributeOverride("data-failure", _failure);
        }

        if (showStream)
        {
            SyncStreamHeightImperative();
            InvalidateSurface(_streamSurfaceRef);
        }
    }

    private void SyncStreamHeightImperative()
    {
        if (_streamWrapRef.Current is { } wrap)
        {
            int h = Math.Max((int)ReplyDraftToken.DraftMinHeight, (int)Math.Ceiling(_streamEngine.CurrentHeight));
            if (h != _lastStreamMinHeight)
            {
                _lastStreamMinHeight = h;
                wrap.SetStyleOverride("min-height", h.ToString(CultureInfo.InvariantCulture) + "px");
            }
        }
    }

    private void SyncChipsImperative()
    {
        var list = DisplayedSuggestions;
        var current = EffectiveSuggestion;
        var tokens = ArcThemeManager.PeekTokens();
        string accentBg = ArcSpecialAiParts.CssColor(tokens.AccentSubtle);
        string accentBorder = ArcSpecialAiParts.CssColor(tokens.Accent);
        string accentFg = ArcSpecialAiParts.CssColor(tokens.Accent);
        string surfaceBg = ArcSpecialAiParts.CssColor(tokens.Surface);
        string borderCol = ArcSpecialAiParts.CssColor(tokens.Border);
        string secondaryFg = ArcSpecialAiParts.CssColor(tokens.TextSecondary);

        int count = Math.Min(_chipRefs.Count, list.Count);
        for (int i = 0; i < count; i++)
        {
            if (_chipRefs[i].Current is not { } btn) continue;
            bool active = current is not null && string.Equals(list[i].Id, current.Id, StringComparison.Ordinal);
            btn.SetAttributeOverride("aria-pressed", active ? "true" : "false");
            btn.SetStyleOverride("background-color", active ? accentBg : surfaceBg);
            btn.SetStyleOverride("border-color", active ? accentBorder : borderCol);
            btn.SetStyleOverride("color", active ? accentFg : secondaryFg);
        }
    }

    private void SyncOptionGroupsImperative(bool animate)
    {
        var tokens = ArcThemeManager.PeekTokens();
        string activeFg = ArcSpecialAiParts.CssColor(tokens.Foreground);
        string mutedFg = ArcSpecialAiParts.CssColor(tokens.TextMuted);

        int toneIdx = (int)_tone;
        for (int i = 0; i < _toneBtnRefs.Length; i++)
        {
            if (_toneBtnRefs[i].Current is not { } btn) continue;
            bool selected = i == toneIdx;
            _toneBtnRefs[i].SetTabStop(selected);
            btn.SetStyleOverride("color", selected ? activeFg : mutedFg);
        }

        int lenIdx = (int)_length;
        for (int i = 0; i < _lengthBtnRefs.Length; i++)
        {
            if (_lengthBtnRefs[i].Current is not { } btn) continue;
            bool selected = i == lenIdx;
            _lengthBtnRefs[i].SetTabStop(selected);
            btn.SetStyleOverride("color", selected ? activeFg : mutedFg);
        }

        PlaceGlidingPills(animate);
    }

    private void PlaceGlidingPills(bool animate)
    {
        var motion = EffectiveMotionLevel;

        if (TryMeasureOption(_toneStripRef, _toneBtnRefs[(int)_tone], out double tx, out double tw))
        {
            if (_toneGlide.MoveTo(tx, tw, motion, animate))
            {
                InvalidateSurface(_toneGlideSurfaceRef);
            }
        }

        if (TryMeasureOption(_lengthStripRef, _lengthBtnRefs[(int)_length], out double lx, out double lw))
        {
            if (_lengthGlide.MoveTo(lx, lw, motion, animate))
            {
                InvalidateSurface(_lengthGlideSurfaceRef);
            }
        }

        UpdateClock();
    }

    private static bool TryMeasureOption(Ref<Element> stripRef, AiTabStop optionRef, out double x, out double width)
    {
        x = 0.0;
        width = 0.0;
        if (stripRef.Current is not { } strip || optionRef.Current is not { } option)
        {
            return false;
        }
        var stripRect = strip.GetBoundingClientRect();
        var optRect = option.GetBoundingClientRect();
        if (optRect.Width <= 0.5f)
        {
            return false;
        }
        x = optRect.X - stripRect.X;
        width = optRect.Width;
        return true;
    }

    private void SyncButtonsImperative()
    {
        var tokens = ArcThemeManager.PeekTokens();
        bool canRegen = _started && _status != ReplyDraftStatus.Inserting;
        bool canInsert = _status is ReplyDraftStatus.Ready or ReplyDraftStatus.Inserting
            && !_failedWithDraft && !string.IsNullOrWhiteSpace(_draft);
        if (InlineControls)
        {
            SetDisplay(_normalRegen, !_failedWithDraft);
            SetDisplay(_retryRegen, _failedWithDraft);
            _draftBoxRef.Current?.SetStyleOverride("border-color", _failedWithDraft ? ArcSpecialAiParts.CssColor(tokens.Danger, .5f) : null);
            _regenBtnRef.Current?.SetAttributeOverride("aria-label", _failedWithDraft ? EffectiveLabels.TryAgain : EffectiveLabels.Regenerate);
        }
        bool isInserted = _status == ReplyDraftStatus.Inserted;
        bool isInserting = _status == ReplyDraftStatus.Inserting;
        bool canCopy = !string.IsNullOrWhiteSpace(_draft);

        if (_regenBtnRef.Current is { } regenBtn)
        {
            regenBtn.SetAttributeOverride("aria-disabled", canRegen ? "false" : "true");
            regenBtn.SetStyleOverride("opacity", canRegen ? "1" : "0.45");
            regenBtn.SetStyleOverride("pointer-events", canRegen ? "auto" : "none");
        }

        if (_copyBtnRef.Current is { } copyBtn)
        {
            copyBtn.SetAttributeOverride("aria-disabled", canCopy ? "false" : "true");
            copyBtn.SetStyleOverride("opacity", canCopy ? "1" : "0.45");
            copyBtn.SetStyleOverride("pointer-events", canCopy ? "auto" : "none");
        }

        if (_insertBtnRef.Current is { } insertBtn)
        {
            insertBtn.SetAttributeOverride("aria-disabled", canInsert ? "false" : "true");
            insertBtn.SetStyleOverride("opacity", (canInsert || isInserted) ? "1" : "0.5");
            insertBtn.SetStyleOverride("pointer-events", canInsert ? "auto" : "none");
            if (isInserted)
            {
                insertBtn.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(tokens.SuccessSubtle));
                insertBtn.SetStyleOverride("color", ArcSpecialAiParts.CssColor(tokens.Success));
            }
            else
            {
                insertBtn.SetStyleOverride("background-color", InlineControls ? null : ArcSpecialAiParts.CssColor(tokens.Accent));
                insertBtn.SetStyleOverride("color", InlineControls ? null : ArcSpecialAiParts.CssColor(tokens.AccentForeground));
            }
        }

        SetDisplay(_insertLabelReadyRef, !isInserted && !isInserting);
        SetDisplay(_insertLabelInsertedRef, isInserted);
        SetDisplay(_insertLabelBusyRef, isInserting);

        for (int i = 0; i < _chipRefs.Count; i++)
        {
            if (_chipRefs[i].Current is { } chip)
            {
                bool chipEnabled = !isInserting;
                chip.SetAttributeOverride("aria-disabled", chipEnabled ? "false" : "true");
                chip.SetStyleOverride("opacity", chipEnabled ? "1" : "0.5");
                chip.SetStyleOverride("pointer-events", chipEnabled ? "auto" : "none");
            }
        }
    }

    private void ApplyBreakpoints(float width)
    {
        bool compact = width < ReplyDraftToken.CompactWidth;
        bool narrow = width < (InlineControls ? 443 : ReplyDraftToken.NarrowWidth);
        if (compact == _compact && narrow == _narrow) return;

        _compact = compact;
        _narrow = narrow;

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetStyleOverride("padding", compact ? "16px" : InlineControls ? "24px" : "20px");
            rootEl.SetAttributeOverride("data-compact", compact ? "true" : "false");
            rootEl.SetAttributeOverride("data-narrow", narrow ? "true" : "false");
        }

        if (_bodyRef.Current is { } bodyEl)
        {
            bodyEl.SetStyleOverride("margin-left", compact ? "0px" : InlineControls ? "48px" : "44px");
        }

        if (_controlsRef.Current is { } controlsEl)
        {
            controlsEl.SetStyleOverride("flex-direction", narrow ? "column" : "row");
            controlsEl.SetStyleOverride("align-items", narrow ? "flex-start" : "center");
            controlsEl.SetStyleOverride("gap", InlineControls ? narrow ? "4px" : "8px" : narrow ? "10px" : "16px");
        }

        if (InlineControls && _replySectionRef.Current is { } section)
        {
            section.SetStyleOverride("margin-top", compact ? "16px" : "24px");
            section.SetStyleOverride("padding-top", compact ? "16px" : "24px");
        }
        SetDisplay(_controlsDividerRef, !narrow && !InlineControls);
    }

    private static void SetDisplay(Ref<Element> r, bool visible)
    {
        if (r.Current is { } el)
        {
            el.SetStyleOverride("display", visible ? null : "none");
        }
    }

    // ------------------------------------------------------------------ User Interactions

    private void SelectSuggestionInternal(ReplyDraftSuggestion suggestion, bool fromReader)
    {
        if (fromReader) StopTour();
        _selectedSuggestionId = suggestion.Id;
        SyncChipsImperative();
        if (fromReader)
        {
            OnSuggestionSelected?.Invoke(suggestion);
        }
        Begin(ReplyDraftMode.Draft, hold: true);
    }

    private void SetToneInternal(ReplyDraftTone tone, bool fromReader)
    {
        if (fromReader) StopTour();
        if (_tone == tone) return;
        _tone = tone;
        SyncOptionGroupsImperative(animate: true);
        if (fromReader)
        {
            OnToneChanged?.Invoke(tone);
        }
        OnStyleChanged();
    }

    private void SetLengthInternal(ReplyDraftLength length, bool fromReader)
    {
        if (fromReader) StopTour();
        if (_length == length) return;
        _length = length;
        SyncOptionGroupsImperative(animate: true);
        if (fromReader)
        {
            OnLengthChanged?.Invoke(length);
        }
        OnStyleChanged();
    }

    private static bool HandleOptionKey(string key, int index, int count, Action<int> pick, AiTabStop[] buttons)
    {
        int target = key switch
        {
            "ArrowLeft" or "ArrowUp" => (index - 1 + count) % count,
            "ArrowRight" or "ArrowDown" => (index + 1) % count,
            "Home" => 0,
            "End" => count - 1,
            _ => -1,
        };
        if (target < 0) return false;
        pick(target);
        buttons[target].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        return true;
    }

    private void HandleUserEdit(string newValue)
    {
        StopTour();
        _draft = newValue ?? string.Empty;
        if (_status == ReplyDraftStatus.Inserted)
        {
            SetStatus(ReplyDraftStatus.Ready);
        }
        else
        {
            SyncButtonsImperative();
        }
    }

    // ------------------------------------------------------------------ Build (Single Pass, Zero Per-Frame Rebuilds)

    protected override Node Build()
    {
        _buildCount++;
        _ = Labels is null ? ReplyDraftLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var message = DisplayedMessage;
        var suggestions = DisplayedSuggestions;
        var model = DisplayedModel;
        var labels = EffectiveLabels;
        var effectiveSuggestion = EffectiveSuggestion;

        // 1. Email header: mail mark, subject, arrival timestamp
        string? timeText = !string.IsNullOrWhiteSpace(message.ReceivedLabel)
            ? message.ReceivedLabel
            : message.ReceivedAt is { } at
                ? labels.ReceivedAt(at)
                : null;

        var subjectRowChildren = new NodeList();
        if (!InlineControls)
            subjectRowChildren.Add(ArcSpecialAiParts.Glyph(_sourceMark ?? ArcIcons.Mail, "size-4 shrink-0 text-muted"));
        subjectRowChildren.Add(new UIText(message.Subject)
        {
            Class = InlineControls ? "min-w-0 flex-1 text-[15px] leading-[18px] font-medium text-foreground"
                : "min-w-0 flex-1 text-[16px] leading-[22px] font-medium text-foreground",
        });
        if (InlineControls)
            subjectRowChildren.Add(ArcSpecialAiParts.Glyph(AiMarks.MailMono, "size-4 shrink-0"));
        else if (!string.IsNullOrWhiteSpace(timeText))
        {
            subjectRowChildren.Add(new UIText(timeText) { Class = "shrink-0 text-[12px] text-muted" });
        }

        var subjectRow = new Div
        {
            Class = "flex items-center gap-2",
            Children = subjectRowChildren,
        };

        // 2. Sender row: 32px avatar initials, sender name + <address>, recipient line
        var senderLineChildren = new NodeList
        {
            new UIText(message.FromName) { Class = "shrink-0 text-[14px] font-medium text-foreground" },
        };
        if (!string.IsNullOrWhiteSpace(message.FromEmail))
        {
            senderLineChildren.Add(new UIText(InlineControls ? message.FromEmail : "<" + message.FromEmail + ">") { Class = "min-w-0 truncate text-[12px] text-muted" });
        }

        string recipientText = string.IsNullOrWhiteSpace(message.To) ? labels.ToMe : message.To;

        var senderRow = new Div
        {
            Class = "flex items-center gap-3",
            Children =
            [
                InlineControls ? AiAvatar.Teal.Surface("size-9") : new Div
                {
                    Class = "flex size-8 shrink-0 items-center justify-center rounded-pill bg-accent-subtle text-[12px] font-semibold text-accent",
                    Children = [new UIText(Initials(message.FromName))],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-1.5 min-w-0", Children = senderLineChildren },
                        new UIText(recipientText) { Class = "truncate text-[12px] text-muted" },
                    ],
                },
            ],
        };

        if (InlineControls && !string.IsNullOrWhiteSpace(timeText))
            senderRow.Children.Add(new UIText(timeText) { Class = "shrink-0 self-start text-xs text-muted" });

        // 3. Multi-paragraph email body (indented 44px under avatar; drops below 480px)
        var bodyChildren = new NodeList();
        var paragraphs = message.Paragraphs;
        for (int i = 0; i < paragraphs.Count; i++)
        {
            bodyChildren.Add(new UIText(paragraphs[i])
            {
                Class = InlineControls ? "text-[13px] leading-[22px] text-secondary" : "text-[14px] leading-[22px] text-secondary",
                Style = InlineControls ? "font-size:13.4px" : null,
            });
        }

        var bodyStack = new Div
        {
            Ref = _bodyRef,
            Class = InlineControls ? "ml-12 flex flex-col gap-2" : "flex flex-col gap-[10px] ml-[44px]",
            Children = bodyChildren,
        };

        var emailSection = new Div
        {
            Class = InlineControls ? "flex flex-col gap-[16px]" : "flex flex-col gap-3",
            Children = [subjectRow, senderRow, bodyStack],
        };

        // 4. Reply section header: model mark + "Reply with ..." + retained status DrawingSurface
        var statusSurface = new DrawingSurface(ctx =>
        {
            _statusEngine.SimpleCheck = InlineControls;
            _statusEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                ctx.TextEngine,
                EffectiveMotionLevel);
        })
        {
            Ref = _statusSurfaceRef,
            Role = Role.Image,
            Class = InlineControls ? "h-5 w-24 shrink-0" : "h-[20px] w-[140px] shrink-0",
        };
        statusSurface.Attributes["data-slot"] = "arc-reply-draft-status";
        statusSurface.Attributes["aria-hidden"] = "true";

        var replyHeader = new Div
        {
            Class = "flex items-center gap-2",
            Children =
            [
                ArcSpecialAiParts.Glyph(model.Mark ?? ArcIcons.Sparkles, "size-4 shrink-0 text-accent"),
                new UIText(InlineControls ? model.Name : labels.ReplyWith(model.Name))
                {
                    Class = InlineControls ? "min-w-0 flex-1 truncate text-xs text-secondary"
                        : "min-w-0 flex-1 truncate text-[13px] font-medium text-foreground",
                },
                statusSurface,
            ],
        };

        // 5. Quick reply suggestion chips
        _chipRefs.Clear();
        var chipNodes = new NodeList();
        for (int i = 0; i < suggestions.Count; i++)
        {
            var s = suggestions[i];
            var chipRef = new Ref<Element>();
            _chipRefs.Add(chipRef);
            bool active = effectiveSuggestion is not null && string.Equals(s.Id, effectiveSuggestion.Id, StringComparison.Ordinal);

            var chip = new UIButton
            {
                Key = "chip-" + s.Id,
                Ref = chipRef,
                Class = "inline-flex h-[32px] items-center gap-1.5 rounded-pill border px-3 text-[13px] font-medium cursor-pointer transition-colors",
                OnClick = _ => SelectSuggestionInternal(s, fromReader: true),
                Children = [new UIText(s.Label)],
            };
            chip.Attributes["type"] = "button";
            chip.Attributes["data-slot"] = "arc-reply-draft-suggestion";
            chip.Attributes["aria-pressed"] = active ? "true" : "false";
            chipNodes.Add(chip);
        }

        var chipsRow = new Div
        {
            Class = suggestions.Count > 0 ? "flex flex-wrap items-center gap-2" : "hidden",
            Children = chipNodes,
        };
        chipsRow.Attributes["data-slot"] = "arc-reply-draft-suggestions";
        chipsRow.Attributes["aria-label"] = labels.QuickReplies;

        // 6. Draft box: retained stream/reading/crossfade surface + isolated editable TextArea + Empty + Alert
        var streamSurface = new DrawingSurface(ctx =>
        {
            _streamEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                ctx.TextEngine,
                EffectiveMotionLevel);
        })
        {
            Ref = _streamSurfaceRef,
            Role = Role.Image,
            Class = "w-full min-h-[22px]",
        };
        streamSurface.Attributes["data-slot"] = "arc-reply-draft-stream";

        // Match the retained surfaces on the first layout, before the stream emits its first word.
        var layers = DraftLayers();
        var streamWrap = new Div
        {
            Ref = _streamWrapRef,
            Style = layers.Stream ? "display:block" : "display:none",
            Class = "w-full min-h-[22px]",
            Children = [streamSurface],
        };

        var editorWrap = new Div
        {
            Ref = _editorWrapRef,
            Style = layers.Editor ? "display:block" : "display:none",
            Class = "w-full",
            Children =
            [
                new ReplyDraftEditorHost
                {
                    Key = "reply-draft-editor-host",
                    AutoSize = InlineControls,
                    InitialValue = _draft,
                    InitiallyReadOnly = _status is ReplyDraftStatus.Drafting or ReplyDraftStatus.Rewriting,
                    InitialAriaLabel = labels.DraftText,
                    OnUserInput = HandleUserEdit,
                    OnHostMounted = h => _editorHost = h,
                },
            ],
        };

        var startBtn = new UIButton
        {
            Class = "inline-flex h-[32px] shrink-0 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                StopTour();
                StartDraft();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0 text-accent"),
                new UIText(labels.DraftReply),
            ],
        };
        startBtn.Attributes["type"] = "button";
        startBtn.Attributes["data-slot"] = "arc-reply-draft-start";

        var emptyWrap = new Div
        {
            Ref = _emptyWrapRef,
            Style = layers.Empty ? "display:flex" : "display:none",
            Class = "flex items-center justify-between gap-3",
            Children =
            [
                new UIText(labels.EmptyPrompt(model.Name)) { Class = "text-[14px] leading-[22px] text-muted" },
                startBtn,
            ],
        };
        emptyWrap.Attributes["data-slot"] = "arc-reply-draft-empty";

        var retryBtn = new UIButton
        {
            Class = "inline-flex h-[32px] items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-[13px] font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ =>
            {
                StopTour();
                Begin(ReplyDraftMode.Draft, hold: true);
            },
            Children = [new UIText(labels.TryAgain)],
        };
        retryBtn.Attributes["type"] = "button";
        retryBtn.Attributes["data-slot"] = "arc-reply-draft-retry";

        var alertWrap = new Div
        {
            Ref = _alertWrapRef,
            Style = layers.Alert ? "display:flex" : "display:none",
            Class = "flex items-start gap-2",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "mt-1 size-3.5 shrink-0 text-danger"),
                new Div
                {
                    Ref = _alertMsgRef,
                    Class = "flex flex-col items-start gap-2",
                    Children =
                    [
                        new UIText(labels.FailedMessage) { Class = "text-[14px] leading-[22px] text-foreground" },
                        retryBtn,
                    ],
                },
            ],
        };
        alertWrap.Attributes["data-slot"] = "arc-reply-draft-alert";

        var draftBox = new Div
        {
            Ref = _draftBoxRef,
            Class = "rounded-[14px] border border-border-subtle bg-surface-muted/60 px-[14px] py-[12px]",
            Children = [streamWrap, editorWrap, emptyWrap, alertWrap],
        };
        draftBox.Attributes["data-slot"] = "arc-reply-draft-draft-box";

        // 7. Tone & Length gliding option groups
        var toneGroup = BuildOptionGroup(
            slot: "arc-reply-draft-tone",
            optionSlot: "arc-reply-draft-tone-option",
            groupLabel: labels.Tone,
            stripRef: _toneStripRef,
            glideSurfaceRef: _toneGlideSurfaceRef,
            glideEngine: _toneGlide,
            btnRefs: _toneBtnRefs,
            optionLabels: [labels.Friendly, labels.Concise, labels.Formal],
            selectedIndex: (int)_tone,
            onPick: idx => SetToneInternal(s_tones[idx], fromReader: true));

        var lengthGroup = BuildOptionGroup(
            slot: "arc-reply-draft-length",
            optionSlot: "arc-reply-draft-length-option",
            groupLabel: labels.Length,
            stripRef: _lengthStripRef,
            glideSurfaceRef: _lengthGlideSurfaceRef,
            glideEngine: _lengthGlide,
            btnRefs: _lengthBtnRefs,
            optionLabels: [labels.Short, labels.Medium, labels.Long],
            selectedIndex: (int)_length,
            onPick: idx => SetLengthInternal(s_lengths[idx], fromReader: true));

        var controlsDivider = new Div
        {
            Ref = _controlsDividerRef,
            Class = "h-[20px] w-[1px] bg-border-subtle shrink-0",
        };
        controlsDivider.Attributes["aria-hidden"] = "true";

        var controlsRow = new Div
        {
            Ref = _controlsRef,
            Class = "flex flex-wrap items-center gap-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new UIText(labels.Tone) { Class = "text-[12px] text-muted" },
                        toneGroup,
                    ],
                },
                controlsDivider,
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new UIText(labels.Length) { Class = "text-[12px] text-muted" },
                        lengthGroup,
                    ],
                },
            ],
        };
        controlsRow.Attributes["data-slot"] = "arc-reply-draft-controls";

        // 8. Footer: shortcut hint + Regenerate + Copy (retained morph) + Insert
        var regenBtn = new UIButton
        {
            Ref = _regenBtnRef,
            Class = "inline-flex h-[32px] items-center gap-1.5 rounded-pill border border-border-subtle bg-transparent px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                StopTour();
                Regenerate();
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.RefreshCw, "size-3.5 shrink-0"),
                new UIText(labels.Regenerate),
            ],
        };
        regenBtn.Attributes["type"] = "button";
        regenBtn.Attributes["data-slot"] = "arc-reply-draft-regenerate";

        var copySurface = new DrawingSurface(ctx =>
        {
            _copyEngine.Paint(
                ctx.DrawingContext,
                new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height),
                ArcThemeManager.PeekTokens(),
                ctx.TextEngine);
        })
        {
            Ref = _copySurfaceRef,
            Role = Role.Image,
            Class = "h-[20px] w-[62px] pointer-events-none",
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = new UIButton
        {
            Ref = _copyBtnRef,
            Class = "inline-flex h-[32px] items-center rounded-pill border border-border-subtle bg-surface px-3 cursor-pointer hover:bg-surface-muted",
            OnClick = _ =>
            {
                StopTour();
                CopyDraft();
            },
            Children = [copySurface],
        };
        copyBtn.Attributes["type"] = "button";
        copyBtn.Attributes["data-slot"] = "arc-reply-draft-copy";
        copyBtn.Attributes["aria-label"] = labels.Copy;

        var insertReadyWrap = new Div
        {
            Ref = _insertLabelReadyRef,
            Class = "inline-flex items-center gap-1.5",
            Children =
            [
                new UIText(labels.Insert),
                ArcSpecialAiParts.Glyph(ArcIcons.CornerDownLeft, "size-3.5 shrink-0"),
            ],
        };

        var insertInsertedWrap = new Div
        {
            Ref = _insertLabelInsertedRef,
            Class = "inline-flex items-center gap-1.5",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0"),
                new UIText(labels.Inserted),
            ],
        };

        var insertBusyWrap = new Div
        {
            Ref = _insertLabelBusyRef,
            Class = "inline-flex items-center gap-1.5",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Sparkles, "size-3.5 shrink-0"),
                new UIText(labels.Inserting),
            ],
        };

        var insertBtn = new UIButton
        {
            Ref = _insertBtnRef,
            Class = "inline-flex h-[32px] items-center gap-1.5 rounded-pill bg-accent px-3 text-[13px] font-medium text-accent-foreground cursor-pointer",
            OnClick = _ =>
            {
                StopTour();
                TriggerInsert();
            },
            Children = [insertReadyWrap, insertInsertedWrap, insertBusyWrap],
        };
        insertBtn.Attributes["type"] = "button";
        insertBtn.Attributes["data-slot"] = "arc-reply-draft-insert";
        insertBtn.Attributes["aria-label"] = labels.Insert;

        var actionButtons = new NodeList { regenBtn };
        if (_showCopyButton)
        {
            actionButtons.Add(copyBtn);
        }
        actionButtons.Add(insertBtn);

        var footer = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 pt-0.5",
            Children =
            [
                new UIText(labels.EffectiveInsertShortcut) { Class = "text-[12px] text-muted" },
                new Div { Class = "flex min-w-0 max-w-full flex-wrap items-center justify-end gap-2", Children = actionButtons },
            ],
        };

        // 9. Reply section container under subtle hairline
        var replySection = new Div
        {
            Class = "mt-[18px] flex flex-col gap-3 border-t border-border-subtle pt-[16px]",
            Children = [replyHeader, chipsRow, draftBox, controlsRow, footer],
        };
        if (InlineControls)
        {
            replySection.Ref = _replySectionRef;
            replyHeader.Class = "flex items-center gap-2 px-4 pt-3";
            controlsRow.Class = "flex flex-wrap items-center gap-2 border-t border-border-subtle p-2";
            controlsRow.Children = [toneGroup, lengthGroup];
            toneGroup.Class = lengthGroup.Class = "relative inline-flex items-center gap-0.5 rounded-pill";
            draftBox.Class = "flex flex-col gap-2 rounded-[14px] border border-border bg-surface-muted/50";
            draftBox.Children =
            [
                replyHeader,
                new Div { Class = "flex w-full flex-col px-4 pb-2", Children = [streamWrap, editorWrap, emptyWrap, alertWrap] },
                controlsRow,
            ];
            insertReadyWrap.Children = [new UIText(labels.Insert)];
            insertBtn.Class = "inline-flex h-8 min-w-[88px] items-center justify-center rounded-[12px] bg-foreground px-3 text-[13px] font-medium text-background hover:opacity-90 cursor-pointer";
            regenBtn.Class = "-ml-2 inline-flex h-8 items-center gap-2 rounded-[12px] px-2 text-[13px] text-secondary hover:bg-surface-muted cursor-pointer";
            regenBtn.Children =
            [
                ArcSpecialAiParts.Glyph(AiMarks.Regenerate, "size-4 shrink-0"),
                new UIText(labels.Regenerate) { Ref = _normalRegen },
                new UIText(labels.TryAgain) { Ref = _retryRegen },
            ];
            footer.Class = "flex w-full items-center justify-between gap-2";
            footer.Children = [regenBtn, insertBtn];
            replySection.Class = "mt-6 flex flex-col gap-3 border-t border-border-subtle pt-6";
            replySection.Children = [chipsRow, draftBox, footer];
        }
        replySection.Attributes["aria-label"] = labels.ReplySection;

        // 10. Polite screen-reader live region
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["data-slot"] = "arc-reply-draft-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var card = new Div
        {
            Ref = _rootRef,
            OnPointerDown = _ => StopTour(),
            OnKeyDown = e =>
            {
                StopTour();
                if (e.Key == "Enter" && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    TriggerInsert();
                }
            },
            Children = [emailSection, replySection, announcer],
        };
        if (InlineControls)
        {
            card.Children.Add(new DrawingSurface
            {
                Class = "pointer-events-none absolute top-0 left-0 h-px w-full",
                OnContentBoxChanged = (box, _) =>
                {
                    if (box.Width > 0 && !_containerWidthOverride.HasValue) ApplyBreakpoints(box.Width + 2);
                },
            });
        }
        card.Attributes["aria-label"] = labels.Article(message.FromName);
        card.Attributes["aria-busy"] = IsRunning ? "true" : "false";
        card.Attributes["data-status"] = _status.ToString().ToLowerInvariant();

        return ArcSpecialAiParts.Style(
            card,
            "arc-reply-draft",
            InlineControls
                ? "relative flex w-full max-w-[600px] flex-col rounded-[20px] border border-border bg-surface p-6"
                : "flex w-full max-w-[600px] flex-col rounded-[20px] border border-border bg-surface p-[20px] shadow-resting",
            Class,
            Rest);
    }

    private Div BuildOptionGroup(
        string slot,
        string optionSlot,
        string groupLabel,
        Ref<Element> stripRef,
        Ref<Element> glideSurfaceRef,
        ReplyDraftOptionGlideEngine glideEngine,
        AiTabStop[] btnRefs,
        string[] optionLabels,
        int selectedIndex,
        Action<int> onPick)
    {
        var glideSurface = new DrawingSurface(ctx =>
        {
            if (!glideEngine.HasTarget)
            {
                PlaceGlidingPills(animate: false);
            }
            glideEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = glideSurfaceRef,
            Role = Role.Image,
            Class = "pointer-events-none absolute inset-0 w-full h-full",
        };
        glideSurface.Attributes["aria-hidden"] = "true";

        var items = new NodeList { glideSurface };
        for (int i = 0; i < optionLabels.Length; i++)
        {
            int capturedIndex = i;
            items.Add(btnRefs[i].Render(optionSlot + "-" + i.ToString(CultureInfo.InvariantCulture), i == selectedIndex, active =>
            {
                var btn = new UIButton
                {
                    Class = InlineControls
                        ? "relative z-10 inline-flex h-[28px] items-center justify-center rounded-pill bg-transparent border-0 px-[12px] text-[12px] cursor-pointer"
                        : "relative z-10 inline-flex h-[28px] items-center justify-center rounded-pill bg-transparent border-0 px-[10px] text-[12px] font-medium cursor-pointer",
                    OnClick = _ => onPick(capturedIndex),
                    OnKeyDown = e =>
                    {
                        if (HandleOptionKey(e.Key, capturedIndex, optionLabels.Length, onPick, btnRefs))
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                        }
                    },
                    Children = [new UIText(optionLabels[capturedIndex])],
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["role"] = "radio";
                btn.Attributes["data-slot"] = optionSlot;
                btn.Attributes["aria-checked"] = active ? "true" : "false";
                return btn;
            }));
        }

        var track = new Div
        {
            Ref = stripRef,
            Class = "relative inline-flex items-center gap-[2px] rounded-pill bg-surface-muted p-[2px]",
            Children = items,
        };
        track.Attributes["data-slot"] = slot;
        track.Attributes["role"] = "radiogroup";
        track.Attributes["aria-label"] = groupLabel;
        return track;
    }

    private void TriggerInsert() => _ = Insert();

    private static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "?";
        string trimmed = name.Trim();
        int space = trimmed.IndexOf(' ', StringComparison.Ordinal);
        return space > 0 && space + 1 < trimmed.Length
            ? string.Concat(char.ToUpperInvariant(trimmed[0]), char.ToUpperInvariant(trimmed[space + 1]))
            : new string(char.ToUpperInvariant(trimmed[0]), 1);
    }
}
