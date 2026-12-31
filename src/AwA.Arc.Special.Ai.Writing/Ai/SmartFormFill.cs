using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Extracts editable form values from a pasted message, with source highlights,
/// confidence review, cancellation and one-step undo. Transient animation state is
/// painted on retained surfaces so typing and playback preserve field focus.
/// </summary>
public sealed partial class SmartFormFill : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private sealed partial class IsolatedTextField : Component
    {
        private readonly State<int> _rev = new(0);
        private string _current = string.Empty;
        private bool _initialized;
        private readonly State<bool> _editing = new(false);

        public bool Multiline { get; set; }
        public string InitialValue { get; set; } = string.Empty;
        public string? Placeholder { get; set; }
        public string? Class { get; set; }
        public string? DataSlot { get; set; }
        public string? AriaLabel { get; set; }
        public Ref<Element>? ElementRef { get; set; }
        public Action<InputEvent>? OnInput { get; set; }
        public Action<FocusEvent>? OnFocus { get; set; }
        public Action<FocusEvent>? OnBlur { get; set; }
        public Action<ClipboardEvent>? OnPaste { get; set; }
        public Action<KeyEvent>? OnKeyDown { get; set; }
        public Action<IsolatedTextField>? OnAttach { get; set; }

        public void SetText(string value)
        {
            string next = value ?? string.Empty;
            if (!string.Equals(_current, next, StringComparison.Ordinal))
            {
                _current = next;
                _rev.Value = _rev.Peek() + 1;
            }
        }

        protected override void OnMount()
        {
            OnAttach?.Invoke(this);
        }

        protected override Node Build()
        {
            int revision = _rev.Value;
            // Programmatic replacements put the caret at the end, scrolling away
            // the start of long values. Preserve the editing caret only while focused.
            UseEffect(() =>
            {
                if (ElementRef?.Current is InputElement { IsFocused: false } input)
                    input.SetSelectionRange(0, 0);
                return null;
            }, revision);
            if (!_initialized)
            {
                _initialized = true;
                _current = InitialValue ?? string.Empty;
            }

            UIInput node = Multiline ? new TextArea() : new UIInput();
            node.Ref = ElementRef;
            node.Value = _current;
            node.Placeholder = Placeholder;
            node.Class = Class;
            node.OnInput = e =>
            {
                _current = e.Value ?? string.Empty;
                OnInput?.Invoke(e);
            };
            node.OnFocus = OnFocus;
            node.OnBlur = OnBlur;
            node.OnKeyDown = OnKeyDown;
            node.OnPaste = OnPaste;
            if (DataSlot is not null) node.Attributes["data-slot"] = DataSlot;
            if (AriaLabel is not null) node.Attributes["aria-label"] = AriaLabel;
            if (Multiline) return node;

            // Input scrolls horizontally to keep its caret visible. When idle the
            // value needs single-line ellipsis and must keep its full editable text.
            node.OnFocus = e =>
            {
                _editing.Value = true;
                OnFocus?.Invoke(e);
            };
            node.OnBlur = e =>
            {
                _editing.Value = false;
                OnBlur?.Invoke(e);
            };
            var field = new Div
            {
                Class = "relative flex h-[38px] min-w-0 flex-1 items-center",
                Children = [node],
            };
            if (!_editing.Value && _current.Length != 0)
            {
                node.Style = "opacity:0";
                var value = new UIText(_current)
                {
                    Class = "pointer-events-none absolute left-3 right-2 top-2.5 h-[18px] truncate text-[13px] leading-[18px] text-foreground",
                };
                value.Attributes["aria-hidden"] = "true";
                field.Children.Add(value);
            }
            return field;
        }
    }

    // Only the small caption changes on each field arrival. Keeping it in its own
    // component preserves input selection and the source view's scroll position.
    private sealed partial class WellCaption : Component
    {
        public required State<string> Caption { get; init; }
        public required State<bool> Shortcut { get; init; }

        protected override Node Build()
        {
            var label = new UIText(Caption.Value) { Class = "flex-1 min-w-0 truncate text-xs text-secondary" };
            label.Attributes["data-slot"] = "arc-smart-form-fill-caption";
            if (!Shortcut.Value) return label;
            return new Div
            {
                Class = "flex min-w-0 flex-1 items-center gap-1",
                Children =
                [
                    OperatingSystem.IsMacOS()
                        ? Keycap(ArcSpecialAiParts.Glyph(ArcIcons.Command, "size-2.5"))
                        : Keycap(new UIText("Ctrl") { Class = "text-[10px]" }),
                    Keycap(ArcSpecialAiParts.Glyph(ArcIcons.CornerDownLeft, "size-2.5")),
                    label,
                ],
            };
        }

        private static Div Keycap(Node content) => new()
        {
            Class = "inline-flex shrink-0 h-[18px] items-center justify-center rounded-[4px] border border-border bg-surface px-1 text-secondary",
            Children = [content],
        };
    }

    private sealed partial class ExtractLabel : Component
    {
        public required State<bool> Reading { get; init; }
        public required SmartFormFillLabels Labels { get; init; }
        protected override Node Build()
        {
            if (!Reading.Value) return new UIText(Labels.Fill) { Class = "text-surface" };
            return new Div
            {
                Class = "flex items-center gap-2 text-secondary",
                Children =
                [
                    new Div { Class = "flex size-3.5 items-center justify-center",
                        Children = [new Div { Class = "size-2.5 rounded-[3px]", Style = "background-color:currentColor" }] },
                    new UIText(Labels.Stop),
                ],
            };
        }
    }

    private sealed class FieldController
    {
        public required SmartFormFillField Field { get; init; }
        public required int Index { get; init; }
        public required SmartFormFillFieldTintEngine TintEngine { get; init; }
        public required SmartFormFillBadgeEngine BadgeEngine { get; init; }
        public SmartFormFillLogoEngine? LogoEngine { get; init; }
        public required Ref<Element> ContainerRef { get; init; }
        public required Ref<Element> InputRef { get; init; }
        public IsolatedTextField? InputHost { get; set; }
        public required Ref<Element> TintSurfaceRef { get; init; }
        public required Ref<Element> BadgeSurfaceRef { get; init; }
        public Ref<Element>? LogoSurfaceRef { get; init; }
        public required Ref<Element> CheckBtnRef { get; init; }
        public required Ref<Element> ClearBtnRef { get; init; }

        public SmartFormFillFieldState State { get; set; } = SmartFormFillFieldState.Manual;
        public SmartFormFillValue? ReadValue { get; set; }
        public string Value { get; set; } = string.Empty;
        public string NoteText { get; set; } = string.Empty;
    }

    private sealed class Runtime
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> ProgressSurfaceRef = new();
        public readonly Ref<Element> WellRef = new();
        public readonly Ref<Element> InnerRef = new();
        public readonly ScrollController SourceScroll = new();
        public readonly Ref<Element> BodyRef = new();
        public readonly Ref<Element> GridRef = new();
        public readonly Ref<Element> FooterRef = new();
        public readonly State<string> Caption = new(string.Empty);
        public readonly State<bool> Shortcut = new(false);
        public readonly State<bool> Reading = new(false);
        public readonly Ref<Element> EditorRef = new();
        public readonly Ref<Element> SourceFrameRef = new();
        public readonly Ref<Element> SourceSurfaceRef = new();
        public readonly Ref<Element> EditTextBtnRef = new();
        public readonly Ref<Element> TrySampleBtnRef = new();
        public readonly Ref<Element> ExtractBtnRef = new();
        public readonly Ref<Element> UndoBtnRef = new();
        public readonly Ref<Element> ResetBtnRef = new();
        public readonly Ref<Element> SubmitBtnRef = new();
        public readonly Ref<Element> SubmitSurfaceRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly AiGlyphCache IconCache = new();
        public readonly SmartFormFillProgressEngine ProgressEngine = new();
        public readonly SmartFormFillSourceViewEngine SourceViewEngine = new();
        public readonly SmartFormFillStatusEngine StatusEngine = new();
        public readonly SmartFormFillButtonSurfaceEngine SubmitBtnEngine = new();

        public readonly List<FieldController> Controllers = [];
        public readonly Dictionary<string, FieldController> ById = new(StringComparer.Ordinal);
        public readonly List<string> AnnouncementHistory = [];
        public readonly List<IDisposable> FillShots = [];
        public readonly State<int> StructuralRevision = new(0);

        public readonly Action StepFrameAction;
        public readonly Action<ArcThemeState> OnThemeChanged;

        public Runtime(SmartFormFill owner)
        {
            StepFrameAction = owner.StepFrame;
            OnThemeChanged = owner.OnThemeChanged;
        }
    }

    private Runtime? _rt;
    private Runtime Rt => _rt ??= new Runtime(this);

    // ---- Refs (lazily allocated so discarded parent-rebuild carriers allocate zero engines/caches/refs) ----
    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _progressSurfaceRef => Rt.ProgressSurfaceRef;
    private Ref<Element> _bodyRef => Rt.BodyRef;
    private Ref<Element> _gridRef => Rt.GridRef;
    private Ref<Element> _footerRef => Rt.FooterRef;
    private Ref<Element> _editorRef => Rt.EditorRef;
    private IsolatedTextField? _editorHost;
    private Ref<Element> _sourceFrameRef => Rt.SourceFrameRef;
    private Ref<Element> _sourceSurfaceRef => Rt.SourceSurfaceRef;
    private Ref<Element> _editTextBtnRef => Rt.EditTextBtnRef;
    private Ref<Element> _trySampleBtnRef => Rt.TrySampleBtnRef;
    private Ref<Element> _extractBtnRef => Rt.ExtractBtnRef;
    private Ref<Element> _undoBtnRef => Rt.UndoBtnRef;
    private Ref<Element> _resetBtnRef => Rt.ResetBtnRef;
    private Ref<Element> _submitBtnRef => Rt.SubmitBtnRef;
    private Ref<Element> _submitSurfaceRef => Rt.SubmitSurfaceRef;
    private Ref<Element> _statusSurfaceRef => Rt.StatusSurfaceRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    // ---- Retained engines & icon cache ----
    private AiGlyphCache _iconCache => Rt.IconCache;
    private SmartFormFillProgressEngine _progressEngine => Rt.ProgressEngine;
    private SmartFormFillSourceViewEngine _sourceViewEngine => Rt.SourceViewEngine;
    private SmartFormFillStatusEngine _statusEngine => Rt.StatusEngine;
    private SmartFormFillButtonSurfaceEngine _submitBtnEngine => Rt.SubmitBtnEngine;

    private List<FieldController> _controllers => Rt.Controllers;
    private Dictionary<string, FieldController> _byId => Rt.ById;
    private List<string> _announcementHistory => Rt.AnnouncementHistory;
    private List<IDisposable> _fillShots => Rt.FillShots;

    // ---- Structural revision (only increments if field schema changes, NEVER per-frame) ----
    private State<int> _structuralRevision => Rt.StructuralRevision;

    // ---- Backing fields for backward compat + Simulation fallback ----
    private string _title = "New contact";
    private bool _titleExplicit;
    private string _description = "Paste a signature or notes. AI fills each field and shows where it found it.";
    private bool _descriptionExplicit;
    private string _submitLabel = "Save contact";
    private bool _submitLabelExplicit;
    private string? _modelName;
    private bool _modelNameExplicit;
    private SmartFormFillSample[]? _cachedDefaultSamples;
    private SmartFormFillField[]? _cachedDefaultFields;

    // ---- Runtime state (zero per-frame State<T>!) ----
    private string _sourceText = string.Empty;
    private bool _sourceTextInitialized;
    private SmartFormFillPhase _phase = SmartFormFillPhase.Idle;
    private SmartFormFillPhase _phaseBeforeRead = SmartFormFillPhase.Idle;
    private int _reviewCount;
    private bool _canUndo;
    private bool _showingSource;
    private bool _simulatedRun;
    private int _sampleIndex;
    private int _readVersion;
    private int _filledCount;
    private int _totalToFill;
    private string _announcement = string.Empty;
    private Dictionary<string, string>? _beforeSnapshot;
    private SmartFormFillResult? _lastResult;
    private List<(FieldController Controller, SmartFormFillValue Value)> _pendingFills = [];
    private string? _hoveredFieldId;
    private string? _focusedFieldId;
    private string? _fillingFieldId;
    private string? _previewFieldId;

    // ---- Timers & cancellation ----
    private CancellationTokenSource? _readCts;
    private IDisposable? _readShot;
    private bool _pastePending;
    private int _saveVersion;
    private TaskCompletionSource? _saveCompletion;
    private IDisposable? _saveShot;
    private IDisposable? _autoplayShot;
    private bool _autoplayStopped;
    private bool _autoplayAwaitingFill;
    private SmartFormFillAutoplayStep _autoplayNext = SmartFormFillAutoplayStep.Paste;

    // ---- Unified UIClock animation loop ----
    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;
    private IDisposable? _animLoop;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _themeSubscribed;
    private bool _mounted;
    private SmartFormFillLayout? _measuredLayout;
    private bool _compact;

    public SmartFormFill()
    {
    }

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc parity) ----

    /// <summary>Card title.</summary>
    public string Title
    {
        get => _titleExplicit ? _title : (Simulation?.Title ?? _title);
        set { _title = value; _titleExplicit = true; }
    }

    /// <summary>One-line subtitle under the title; empty hides it.</summary>
    public string Description
    {
        get => _descriptionExplicit ? _description : (Simulation?.Description ?? _description);
        set { _description = value; _descriptionExplicit = true; }
    }

    /// <summary>Field schema. Null or empty uses <see cref="Simulation"/>'s fields or default contact fields.</summary>
    public IReadOnlyList<SmartFormFillField>? Fields { get; set; }

    /// <summary>Sample snippets shown as pills and cycled by Try sample.</summary>
    public IReadOnlyList<SmartFormFillSample>? Samples { get; set; }

    /// <summary>Confidence threshold below which a field asks for review and blocks Save (default 0.80).</summary>
    public double ReviewThreshold { get; set; } = 0.80;

    /// <summary>Primary action button label.</summary>
    public string SubmitLabel
    {
        get => _submitLabelExplicit ? _submitLabel : (Simulation?.SubmitLabel ?? _submitLabel);
        set { _submitLabel = value; _submitLabelExplicit = true; }
    }

    /// <summary>Backward-compatible synchronous extractor callback.</summary>
    public Func<string, IReadOnlyDictionary<string, SmartFormFillValue>>? Extractor { get; set; }

    /// <summary>Async extractor callback with cancellation token (1:1 with <c>TKCode.Arc.SmartFormFill.Extract</c>).</summary>
    public Func<string, CancellationToken, Task<SmartFormFillResult>>? ExtractAsync { get; set; }

    /// <summary>Optional async submit handler (1:1 with <c>TKCode.Arc.SmartFormFill.Submit</c>).</summary>
    public Func<IReadOnlyDictionary<string, string>, Task>? SubmitAsyncHandler { get; set; }

    /// <summary>Optional initial source text.</summary>
    public string? Text { get; set; }

    /// <summary>Optional starting field values keyed by field id.</summary>
    public IReadOnlyDictionary<string, string>? DefaultValues { get; set; }

    /// <summary>Optional simulation preset played when no external extractor is provided.</summary>
    public SmartFormFillSimulation? Simulation { get; set; }

    /// <summary>
    /// Loops paste, fill, review, undo, and clear until the user interacts with the card.
    /// Null (default) plays when <see cref="Simulation"/> is set and no external extractor is wired.
    /// Never plays in Reduced or Off motion.
    /// </summary>
    public bool? AutoPlay { get; set; }

    /// <summary>Model name shown beside the paste well (e.g. "Claude Sonnet 4").</summary>
    public string? ModelName
    {
        get => _modelNameExplicit ? _modelName : (Simulation?.ModelName ?? "Claude Sonnet 4");
        set { _modelName = value; _modelNameExplicit = true; }
    }

    /// <summary>Model icon shown beside <see cref="ModelName"/> (defaults to <see cref="ArcIcons.Sparkles"/>).</summary>
    public SvgDocument? ModelMark { get; set; }

    /// <summary>Localizable strings &amp; formatters (1:1 with <c>TKCode.Arc.SmartFormFillLabels</c>).</summary>
    private SmartFormFillLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public SmartFormFillLabels Labels
    {
        get => _labelsOverride ?? SmartFormFillLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    private SmartFormFillLabels EffectiveLabels =>
        _labelsOverride ?? SmartFormFillLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional responsive layout override (SideBySide, Stacked, SingleColumn).</summary>
    public SmartFormFillLayout? LayoutOverride { get; set; }

    /// <summary>Optional motion level override (Full, Reduced, Off).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when the form is submitted and saved.</summary>
    public Action<IReadOnlyDictionary<string, string>>? OnSubmitted { get; set; }

    /// <summary>Invoked when a fill completes with the current field values snapshot.</summary>
    public Action<IReadOnlyDictionary<string, string>>? OnFilled { get; set; }

    /// <summary>Detailed fill callback matching <c>TKCode.Arc.SmartFormFillFilledEventArgs</c>.</summary>
    public Action<SmartFormFillResult, int, int>? OnFilledDetailed { get; set; }

    /// <summary>Invoked whenever field values change (typed, filled, undone, or cleared).</summary>
    public Action<IReadOnlyDictionary<string, string>>? OnValuesChanged { get; set; }

    /// <summary>Invoked after Undo restores prior values.</summary>
    public Action<IReadOnlyDictionary<string, string>>? OnUndone { get; set; }

    /// <summary>Invoked once mounted with this component instance for imperative control.</summary>
    public Action<SmartFormFill>? OnReady { get; set; }

    /// <summary>Expose the sample picker, per-field clear buttons and a full reset action.</summary>
    public bool? ShowAdditionalActions { get; set; }
    private bool ContactExample => Simulation?.ContactExample == true && !HasExternalExtractor;
    private bool AdditionalActions => ShowAdditionalActions ?? Simulation is null;

    /// <summary>Override the paste hint, for example to illustrate a custom schema.</summary>
    public string? PastePlaceholder { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Read-only state inspection ----

    public SmartFormFillPhase Phase => _phase;
    public int ReviewCount => _reviewCount;
    public bool CanUndo => _canUndo;
    public bool ShowingSource => _showingSource;
    private string? _statusMessage;
    public string StatusText => _statusMessage ?? _statusEngine.Text;
    public string Announcement => _announcement;
    public string CurrentText => _sourceText;

    public IReadOnlyDictionary<string, string> Values => BuildValuesSnapshot();

    // ---- Internal inspection for fidelity & extreme-perf tests ----

    internal string DisplayedStatusText => _statusEngine.Text;
    internal int BuildCount { get; private set; }
    internal bool HasActiveAnimationLoop => _animLoop is not null;
    internal bool HasActiveTimers => _readShot is not null || _saveShot is not null || _fillShots.Count > 0 || _autoplayShot is not null;
    internal bool IsAutoplaying => _autoplayShot is not null || _autoplayAwaitingFill;
    internal bool AutoplayStopped => _autoplayStopped;
    internal SmartFormFillAutoplayStep AutoplayNext => _autoplayNext;
    internal string? ActiveHighlightFieldId => _hoveredFieldId ?? _focusedFieldId ?? _fillingFieldId ?? _previewFieldId;
    internal SmartFormFillLayout EffectiveLayout => LayoutOverride ?? _measuredLayout ?? SmartFormFillLayout.SideBySide;
    internal IReadOnlyList<string> AnnouncementHistory => _announcementHistory;

    internal SmartFormFillFieldState GetFieldState(string id) =>
        _byId.TryGetValue(id, out var ctrl) ? ctrl.State : SmartFormFillFieldState.Manual;

    internal double GetFieldTintOpacity(string id) =>
        _byId.TryGetValue(id, out var ctrl) ? ctrl.TintEngine.TintOpacity : 0.0;

    internal double GetHighlightOpacity(string id) => _sourceViewEngine.GetHighlightOpacity(id);

    internal bool HasHighlight(string id) => _sourceViewEngine.HasHighlight(id);

    internal int HighlightCount => _sourceViewEngine.HighlightCount;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    private bool HasExternalExtractor => ExtractAsync is not null || Extractor is not null;

    private IReadOnlyList<SmartFormFillField> EffectiveFields
    {
        get
        {
            if (Fields is { Count: > 0 } custom) return custom;
            if (Simulation?.Fields is { Count: > 0 } simFields) return simFields;
            return _cachedDefaultFields ??= SmartFormFillField.ContactFields();
        }
    }

    private IReadOnlyList<SmartFormFillSample> EffectiveSamples
    {
        get
        {
            if (Samples is not null) return Samples;
            if (Simulation?.Samples is not null) return Simulation.Samples;
            return _cachedDefaultSamples ??= SmartFormFillSimulation.DefaultContactSamples();
        }
    }

    private bool AutoplayEnabled =>
        !_autoplayStopped
        && (AutoPlay ?? (Simulation is not null && !HasExternalExtractor))
        && EffectiveSamples.Count > 0
        && EffectiveMotionLevel == ArcMotionLevel.Full;

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        _mounted = true;
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        SyncAllVisuals();
        OnReady?.Invoke(this);
        if (AutoplayEnabled)
        {
            ScheduleAutoplay(SmartFormFillAutoplayStep.Paste,
                ContactExample ? SmartFormFillTokens.ContactInitialDelay : SmartFormFillTokens.AutoplayPasteDelay);
        }
    }

    protected override void OnUnmount()
    {
        _mounted = false;
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        StopAnimLoop();
        CancelReadCore();
        DisposeFillShots();
        CancelSave();
        PauseAutoplay();
        _iconCache.Clear();
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        _iconCache.Clear();
        SyncChromeDom();
        InvalidateAllSurfaces();
        if (!AutoplayEnabled)
        {
            ClearPreviewField();
            PauseAutoplay();
        }
        else if (!_autoplayAwaitingFill && _autoplayShot is null)
        {
            ScheduleAutoplay(_autoplayNext, SmartFormFillTokens.AutoplayPasteDelay);
        }
        if (EffectiveMotionLevel != ArcMotionLevel.Full && _phase == SmartFormFillPhase.Filling)
            FinishFill();
        EnsureAnimLoopState();
    }

    // ---- Public Imperative Methods (1:1 TKCode.Arc parity) ----

    /// <summary>Gets the current string value of a field, or empty string.</summary>
    public string GetFieldValue(string id) =>
        _byId.TryGetValue(id, out var ctrl) ? ctrl.Value : string.Empty;

    /// <summary>Sets one field programmatically as plain typed text (Manual state, drops highlight).</summary>
    public void SetFieldValue(string id, string? value)
    {
        if (!_byId.TryGetValue(id, out var ctrl)) return;
        string next = value ?? string.Empty;
        ctrl.Value = next;
        ctrl.ReadValue = null;
        ctrl.State = SmartFormFillFieldState.Manual;
        ctrl.TintEngine.StopArrival();
        ctrl.TintEngine.SetReview(false, EffectiveMotionLevel);
        ctrl.BadgeEngine.SetBadge(SmartFormFillFieldState.Manual, string.Empty, EffectiveMotionLevel);
        _sourceViewEngine.DropHighlight(id);
        SyncFieldDom(ctrl, pushInputValue: true);
        UpdateReviewCount();
        InvalidateSourceAndFields();
        EnsureAnimLoopState();
        OnValuesChanged?.Invoke(BuildValuesSnapshot());
    }

    /// <summary>Clears a single field back to empty Manual state.</summary>
    public void ClearField(string id) => SetFieldValue(id, string.Empty);

    /// <summary>Marks a field in <see cref="SmartFormFillFieldState.Review"/> as <see cref="SmartFormFillFieldState.Checked"/>.</summary>
    public bool Check(string id)
    {
        if (!_byId.TryGetValue(id, out var ctrl) || ctrl.State != SmartFormFillFieldState.Review)
        {
            return false;
        }
        var motion = EffectiveMotionLevel;
        ctrl.State = SmartFormFillFieldState.Checked;
        ctrl.TintEngine.SetReview(false, motion);
        ctrl.BadgeEngine.SetBadge(SmartFormFillFieldState.Checked, EffectiveLabels.Checked, motion);
        SyncFieldDom(ctrl, pushInputValue: false);
        UpdateReviewCount();
        UpdateSourceHighlightTargets();

        string name = string.IsNullOrEmpty(ctrl.Field.Label) ? ctrl.Field.Id : ctrl.Field.Label;
        if (_reviewCount == 0)
        {
            ShowAllChecked();
        }
        else
        {
            SetStatus(EffectiveLabels.CheckedField(name, _reviewCount), ArcIcons.CircleAlert, SmartFormFillStatusTone.Warning, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
        }

        if (_phase is SmartFormFillPhase.Saved or SmartFormFillPhase.Failed)
        {
            _phase = SmartFormFillPhase.Filled;
            SyncChromeDom();
        }
        InvalidateAllSurfaces();
        EnsureAnimLoopState();
        return true;
    }

    /// <summary>Returns from the highlighted pasted-text view to the editable paste area.</summary>
    public void EditSourceText()
    {
        _showingSource = false;
        SyncChromeDom();
        _editorRef.Current?.Focus();
    }

    /// <summary>
    /// Pastes the next sample (or a specific <paramref name="sampleIndex"/>) and runs extraction.
    /// Returns false when no samples are available.
    /// </summary>
    public Task<bool> TrySampleAsync(int? sampleIndex = null)
    {
        var samples = EffectiveSamples;
        if (_phase == SmartFormFillPhase.Saving || samples.Count == 0) return Task.FromResult(false);

        int idx = sampleIndex.HasValue
            ? Math.Clamp(sampleIndex.Value, 0, samples.Count - 1)
            : _sampleIndex % samples.Count;
        _sampleIndex = (idx + 1) % samples.Count;
        var sample = samples[idx];

        SetSourceTextInternal(sample.Text, syncEditor: true);
        SyncChromeDom();
        return ReadAsync(sample.Text);
    }

    /// <summary>
    /// Reads <paramref name="text"/> (or current source text) and fills the form.
    /// Cancels any read already in flight.
    /// </summary>
    public async Task<bool> ReadAsync(string? text = null)
    {
        string input = text ?? _sourceText;
        if (string.IsNullOrWhiteSpace(input) || _phase == SmartFormFillPhase.Saving)
        {
            return false;
        }

        if (_phase == SmartFormFillPhase.Reading)
        {
            CancelReadCore();
        }
        FinishFill();

        SetSourceTextInternal(input, syncEditor: true);
        _showingSource = true;
        _sourceViewEngine.SetText(input);
        _sourceViewEngine.ClearHighlights();

        var cts = new CancellationTokenSource();
        _readCts = cts;
        int version = ++_readVersion;
        _phaseBeforeRead = _canUndo ? SmartFormFillPhase.Filled : SmartFormFillPhase.Idle;
        _simulatedRun = !HasExternalExtractor;
        _phase = SmartFormFillPhase.Reading;

        var motion = EffectiveMotionLevel;
        _sourceViewEngine.SetReading(true, motion);
        for (int i = 0; i < _controllers.Count; i++)
        {
            _controllers[i].TintEngine.SetReading(true, motion);
        }
        _progressEngine.SetState(SmartFormFillPhase.Reading, 0, 0, motion);
        if (ContactExample)
        {
            SetStatus(EffectiveLabels.ReadingLines(CountLines()), ArcIcons.Sparkles, SmartFormFillStatusTone.Muted,
                SmartFormFillStatusGlyphKind.Icon, shimmer: false);
        }
        else
        {
            SetStatus(EffectiveLabels.Reading(ModelName ?? string.Empty), ModelMark ?? ArcIcons.Sparkles,
                SmartFormFillStatusTone.Accent, SmartFormFillStatusGlyphKind.Spinner, shimmer: true);
        }
        SyncChromeDom();
        InvalidateAllSurfaces();
        EnsureAnimLoopState();

        SmartFormFillResult result;
        try
        {
            if (ExtractAsync is { } asyncExtractor)
            {
                result = await asyncExtractor(input, cts.Token);
            }
            else if (Extractor is { } syncExtractor)
            {
                result = new SmartFormFillResult(syncExtractor(input));
            }
            else
            {
                result = await SimulateReadAsync(input, cts.Token);
            }
        }
        catch (OperationCanceledException)
        {
            if (version == _readVersion) Stop();
            return false;
        }
        catch (Exception)
        {
            if (version != _readVersion) return false;
            _readCts = null;
            cts.Dispose();
            StopReadingVisuals();
            _phase = SmartFormFillPhase.Failed;
            _showingSource = false;
            _progressEngine.SetState(SmartFormFillPhase.Failed, 0, 0, EffectiveMotionLevel);
            SetStatus(EffectiveLabels.ReadFailed, ArcIcons.CircleAlert, SmartFormFillStatusTone.Danger, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
            SyncChromeDom();
            InvalidateAllSurfaces();
            EnsureAnimLoopState();
            return false;
        }

        if (version != _readVersion || cts.IsCancellationRequested || !_mounted)
        {
            return false;
        }

        _readCts = null;
        cts.Dispose();
        StopReadingVisuals();
        StartFill(input, result ?? new SmartFormFillResult());
        return true;
    }

    /// <summary>
    /// Stops a read in progress (cancelling its token and changing nothing), or lands an in-flight fill at once.
    /// </summary>
    public bool Stop()
    {
        if (_phase == SmartFormFillPhase.Reading)
        {
            CancelReadCore();
            StopReadingVisuals();
            _phase = _phaseBeforeRead;
            if (_phaseBeforeRead == SmartFormFillPhase.Idle)
            {
                _showingSource = false;
            }
            _progressEngine.SetState(_phase, 0, 0, EffectiveMotionLevel);
            SetStatus(EffectiveLabels.Stopped, ArcIcons.CircleMinus, SmartFormFillStatusTone.Muted, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
            SyncChromeDom();
            InvalidateAllSurfaces();
            EnsureAnimLoopState();
            return true;
        }
        if (_phase == SmartFormFillPhase.Filling)
        {
            FinishFill();
            return true;
        }
        return false;
    }

    /// <summary>Restores the values from before the last fill. Returns false when nothing can be undone.</summary>
    public bool Undo()
    {
        if (!_canUndo || _beforeSnapshot is null || _phase == SmartFormFillPhase.Saving)
        {
            return false;
        }
        if (_phase == SmartFormFillPhase.Reading)
        {
            CancelReadCore();
            StopReadingVisuals();
        }
        FinishFill();

        var restored = _beforeSnapshot;
        _beforeSnapshot = null;
        var motion = EffectiveMotionLevel;
        for (int i = 0; i < _controllers.Count; i++)
        {
            var ctrl = _controllers[i];
            ctrl.Value = restored.TryGetValue(ctrl.Field.Id, out var val) ? val : string.Empty;
            ctrl.ReadValue = null;
            ctrl.State = SmartFormFillFieldState.Manual;
            ctrl.TintEngine.StopArrival();
            ctrl.TintEngine.SetReview(false, motion);
            ctrl.BadgeEngine.SetBadge(SmartFormFillFieldState.Manual, string.Empty, motion);
            SyncFieldDom(ctrl, pushInputValue: true);
        }

        _sourceViewEngine.ClearHighlights();
        _showingSource = false;
        _canUndo = false;
        _phase = SmartFormFillPhase.Idle;
        UpdateReviewCount();
        _progressEngine.SetState(SmartFormFillPhase.Idle, 0, 0, motion);
        SetStatus(EffectiveLabels.Undone, ArcIcons.Undo2, SmartFormFillStatusTone.Muted, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
        SyncChromeDom();
        InvalidateAllSurfaces();
        EnsureAnimLoopState();

        var snapshot = BuildValuesSnapshot();
        OnValuesChanged?.Invoke(snapshot);
        OnUndone?.Invoke(snapshot);
        return true;
    }

    /// <summary>Resets all fields, highlights, source text, and undo snapshot back to clean Idle state.</summary>
    public void Reset()
    {
        if (_phase == SmartFormFillPhase.Reading)
        {
            CancelReadCore();
            StopReadingVisuals();
        }
        DisposeFillShots();
        CancelSave();
        _pendingFills.Clear();
        _fillingFieldId = null;
        _beforeSnapshot = null;
        _canUndo = false;
        _showingSource = false;
        _phase = SmartFormFillPhase.Idle;
        SetSourceTextInternal(string.Empty, syncEditor: true);
        _sourceViewEngine.ClearHighlights();

        var motion = EffectiveMotionLevel;
        for (int i = 0; i < _controllers.Count; i++)
        {
            var ctrl = _controllers[i];
            ctrl.Value = string.Empty;
            ctrl.ReadValue = null;
            ctrl.State = SmartFormFillFieldState.Manual;
            ctrl.TintEngine.StopArrival();
            ctrl.TintEngine.SetReview(false, motion);
            ctrl.BadgeEngine.SetBadge(SmartFormFillFieldState.Manual, string.Empty, motion);
            SyncFieldDom(ctrl, pushInputValue: true);
        }

        UpdateReviewCount();
        _progressEngine.SetState(SmartFormFillPhase.Idle, 0, 0, motion);
        SetStatus(EffectiveLabels.Ready, ArcIcons.ClipboardPaste, SmartFormFillStatusTone.Muted, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
        SyncChromeDom();
        InvalidateAllSurfaces();
        EnsureAnimLoopState();
        OnValuesChanged?.Invoke(BuildValuesSnapshot());
    }

    /// <summary>
    /// Submits the form. If any fields still require review, blocks submission, announces how many,
    /// and focuses the first review field.
    /// </summary>
    public async Task<bool> SubmitAsync()
    {
        if (_phase is SmartFormFillPhase.Saving or SmartFormFillPhase.Reading)
        {
            return false;
        }
        FinishFill();
        if (_reviewCount > 0)
        {
            SetStatus(
                EffectiveLabels.SaveBlocked(_reviewCount),
                ArcIcons.TriangleAlert,
                SmartFormFillStatusTone.Warning,
                SmartFormFillStatusGlyphKind.Icon,
                shimmer: false);
            for (int i = 0; i < _controllers.Count; i++)
            {
                if (_controllers[i].State == SmartFormFillFieldState.Review)
                {
                    _controllers[i].InputRef.Current?.Focus();
                    break;
                }
            }
            InvalidateAllSurfaces();
            EnsureAnimLoopState();
            return false;
        }

        var values = BuildValuesSnapshot();
        var motion = EffectiveMotionLevel;
        int version = ++_saveVersion;
        _phase = SmartFormFillPhase.Saving;
        _progressEngine.SetState(SmartFormFillPhase.Saving, 0, 0, motion);
        SetStatus(EffectiveLabels.Saving, ArcIcons.Clock, SmartFormFillStatusTone.Muted, SmartFormFillStatusGlyphKind.Spinner, shimmer: false);
        SyncChromeDom();
        InvalidateAllSurfaces();
        EnsureAnimLoopState();

        try
        {
            if (SubmitAsyncHandler is { } handler)
            {
                await handler(values);
            }
            else
            {
                await SimulateSaveAsync();
            }
        }
        catch (Exception)
        {
            if (version != _saveVersion || !_mounted) return false;
            _phase = SmartFormFillPhase.Failed;
            _progressEngine.SetState(SmartFormFillPhase.Failed, 0, 0, EffectiveMotionLevel);
            SetStatus(EffectiveLabels.SaveFailed, ArcIcons.CircleAlert, SmartFormFillStatusTone.Danger, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
            SyncChromeDom();
            InvalidateAllSurfaces();
            EnsureAnimLoopState();
            return false;
        }

        if (!_mounted || version != _saveVersion) return false;
        _phase = SmartFormFillPhase.Saved;
        _progressEngine.SetState(SmartFormFillPhase.Saved, 0, 0, EffectiveMotionLevel);
        SetStatus(EffectiveLabels.Saved, ArcIcons.CircleCheck, SmartFormFillStatusTone.Success, SmartFormFillStatusGlyphKind.CheckDraw, shimmer: false);
        SyncChromeDom();
        InvalidateAllSurfaces();
        EnsureAnimLoopState();
        OnSubmitted?.Invoke(values);
        return true;
    }

    // ---- Internal Read / Fill / Save mechanics ----

    private IDisposable ScheduleFill(UIClock clock, TimeSpan delay, Action callback) =>
        _autoplayAwaitingFill
            ? AiVisibleTimer.Schedule(Root, _rootRef, delay, callback)!
            : clock.Schedule(delay, callback);

    private Task<SmartFormFillResult> SimulateReadAsync(string text, CancellationToken token)
    {
        var fields = EffectiveFields;
        var samples = EffectiveSamples;
        var clock = Root?.Clock;
        if (clock is null || EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            return Task.FromResult(SmartFormFillReader.Read(text, fields, samples));
        }

        var tcs = new TaskCompletionSource<SmartFormFillResult>();
        _readShot?.Dispose();
        var delay = ContactExample ? SmartFormFillTokens.ContactReadTime : SmartFormFillTokens.SimulatedReadTime;
        _readShot = ScheduleFill(clock, delay, () =>
        {
            _readShot = null;
            tcs.TrySetResult(SmartFormFillReader.Read(text, fields, samples));
        });
        token.Register(() =>
        {
            _readShot?.Dispose();
            _readShot = null;
            tcs.TrySetCanceled(token);
        });
        return tcs.Task;
    }

    private Task SimulateSaveAsync()
    {
        var clock = Root?.Clock;
        if (clock is null || EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            return Task.CompletedTask;
        }

        var tcs = new TaskCompletionSource();
        _saveCompletion = tcs;
        _saveShot = clock.Schedule(SmartFormFillTokens.SimulatedSaveTime, () =>
        {
            _saveShot = null;
            _saveCompletion = null;
            tcs.TrySetResult();
        });
        return tcs.Task;
    }

    private void CancelSave()
    {
        _saveVersion++;
        _saveShot?.Dispose();
        _saveShot = null;
        var pending = _saveCompletion;
        _saveCompletion = null;
        pending?.TrySetCanceled();
    }

    private void CancelReadCore()
    {
        _readVersion++;
        _readShot?.Dispose();
        _readShot = null;
        var cts = _readCts;
        _readCts = null;
        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void StopReadingVisuals()
    {
        var motion = EffectiveMotionLevel;
        _sourceViewEngine.SetReading(false, motion);
        for (int i = 0; i < _controllers.Count; i++)
        {
            _controllers[i].TintEngine.SetReading(false, motion);
        }
    }

    private void StartFill(string text, SmartFormFillResult result)
    {
        _lastResult = result;
        var entries = new List<(FieldController Controller, SmartFormFillValue Value)>(_controllers.Count);
        for (int i = 0; i < _controllers.Count; i++)
        {
            var ctrl = _controllers[i];
            if (result.TryGetValue(ctrl.Field.Id, out var val) && !string.IsNullOrEmpty(val.Value))
            {
                entries.Add((ctrl, val));
            }
        }

        var motion = EffectiveMotionLevel;
        if (entries.Count == 0)
        {
            _phase = _phaseBeforeRead;
            _progressEngine.SetState(_phase, 0, 0, motion);
            SetStatus(EffectiveLabels.NothingFound, ArcIcons.Info, SmartFormFillStatusTone.Muted, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
            SyncChromeDom();
            InvalidateAllSurfaces();
            EnsureAnimLoopState();
            OnFilledDetailed?.Invoke(result, 0, 0);
            OnAutoplayFilled();
            return;
        }

        _beforeSnapshot = BuildValuesSnapshot();
        for (int i = 0; i < entries.Count; i++)
        {
            entries[i].Controller.ReadValue = null;
        }

        _canUndo = true;
        _filledCount = 0;
        _totalToFill = entries.Count;

        _sourceViewEngine.SetText(text);
        _sourceViewEngine.ClearHighlights();
        for (int i = 0; i < entries.Count; i++)
        {
            var (ctrl, val) = entries[i];
            string src = !string.IsNullOrEmpty(val.Source) ? val.Source! : val.Value;
            _sourceViewEngine.AddHighlight(ctrl.Field.Id, text, src, val.ClampedConfidence < ReviewThreshold);
        }

        _pendingFills = entries;
        _phase = SmartFormFillPhase.Filling;
        _progressEngine.SetState(SmartFormFillPhase.Filling, 0, _totalToFill, motion);
        if (!ContactExample)
            SetStatus(EffectiveLabels.Filling, ModelMark ?? ArcIcons.Sparkles, SmartFormFillStatusTone.Accent, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
        SyncChromeDom();

        var clock = Root?.Clock;
        if (motion != ArcMotionLevel.Full || clock is null)
        {
            FinishFill();
            return;
        }

        DisposeFillShots();
        for (int i = 0; i < entries.Count; i++)
        {
            int idx = i;
            TimeSpan delay = SmartFormFillTokens.FillStagger * i;
            if (delay <= TimeSpan.Zero)
            {
                FillAt(idx);
            }
            else
            {
                _fillShots.Add(ScheduleFill(clock, delay, () => FillAt(idx)));
            }
        }
        EnsureAnimLoopState();
    }

    private void FillAt(int index)
    {
        if (_phase != SmartFormFillPhase.Filling || index < 0 || index >= _pendingFills.Count)
        {
            return;
        }
        var (ctrl, val) = _pendingFills[index];
        if (ctrl.ReadValue is null)
        {
            ApplyFieldFill(ctrl, val, instant: false);
            _fillingFieldId = ctrl.Field.Id;
            _filledCount++;
            if (ContactExample) Rt.Caption.Value = EffectiveLabels.FillProgress(_filledCount, _totalToFill);
            UpdateReviewCount();
            _progressEngine.SetState(SmartFormFillPhase.Filling, _filledCount, _totalToFill, EffectiveMotionLevel);
            UpdateSourceHighlightTargets();
            InvalidateAllSurfaces();
            EnsureAnimLoopState();
            OnValuesChanged?.Invoke(BuildValuesSnapshot());
        }

        bool allDone = true;
        for (int i = 0; i < _pendingFills.Count; i++)
        {
            if (_pendingFills[i].Controller.ReadValue is null)
            {
                allDone = false;
                break;
            }
        }
        if (!allDone || _phase != SmartFormFillPhase.Filling) return;
        if (ContactExample && EffectiveMotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
        {
            _fillShots.Add(ScheduleFill(clock, SmartFormFillTokens.ContactArrivalHold, CompleteFill));
        }
        else CompleteFill();
    }

    private void FinishFill()
    {
        DisposeFillShots();
        if (_phase != SmartFormFillPhase.Filling) return;

        bool any = false;
        for (int i = 0; i < _pendingFills.Count; i++)
        {
            var (ctrl, val) = _pendingFills[i];
            if (ctrl.ReadValue is null)
            {
                ApplyFieldFill(ctrl, val, instant: true);
                _filledCount++;
                any = true;
            }
        }
        UpdateReviewCount();
        if (any)
        {
            OnValuesChanged?.Invoke(BuildValuesSnapshot());
        }
        CompleteFill();
    }

    private void CompleteFill()
    {
        if (_phase != SmartFormFillPhase.Filling) return;
        DisposeFillShots();
        int totalFilled = _pendingFills.Count;
        if (totalFilled > 0 && EffectiveMotionLevel != ArcMotionLevel.Full)
            RevealSource(_pendingFills[^1].Controller.Field.Id);
        _pendingFills.Clear();
        _fillingFieldId = null;
        UpdateReviewCount();
        UpdateSourceHighlightTargets();

        var motion = EffectiveMotionLevel;
        _phase = SmartFormFillPhase.Filled;
        _progressEngine.SetState(SmartFormFillPhase.Filled, totalFilled, totalFilled, motion);

        if (_reviewCount > 0)
        {
            SetStatus(
                ReviewSummary(totalFilled),
                ArcIcons.CircleAlert,
                SmartFormFillStatusTone.Warning,
                SmartFormFillStatusGlyphKind.Icon,
                shimmer: false);
        }
        else
        {
            SetStatus(
                EffectiveLabels.Filled(totalFilled, 0),
                ArcIcons.CircleCheck,
                SmartFormFillStatusTone.Success,
                SmartFormFillStatusGlyphKind.CheckDraw,
                shimmer: false);
        }

        SyncChromeDom();
        InvalidateAllSurfaces();
        EnsureAnimLoopState();

        var snap = BuildValuesSnapshot();
        OnFilled?.Invoke(snap);
        OnFilledDetailed?.Invoke(_lastResult ?? new SmartFormFillResult(), totalFilled, _reviewCount);
        OnAutoplayFilled();
    }

    private string ReviewSummary(int total)
    {
        if (_reviewCount == 2)
        {
            string? first = null;
            foreach (var ctrl in _controllers)
            {
                if (ctrl.State != SmartFormFillFieldState.Review) continue;
                string label = ctrl.Field.Label.ToLowerInvariant();
                if (first is not null) return EffectiveLabels.WithFieldsToReview(total, first, label);
                first = label;
            }
        }
        return EffectiveLabels.Filled(total, _reviewCount);
    }

    private void ShowAllChecked()
    {
        string text = EffectiveLabels.AllChecked;
        if (ContactExample && _labelsOverride is null && text == SmartFormFillLabels.Default.AllChecked)
            text += ".";
        SetStatus(text, ArcIcons.CircleCheck, SmartFormFillStatusTone.Success, SmartFormFillStatusGlyphKind.CheckDraw, shimmer: false);
    }

    private void ShowReviewNote()
    {
        if (_phase != SmartFormFillPhase.Filled || _reviewCount == 0) return;
        // Field hints are temporary. Leaving a field must restore the last action, not the original fill summary.
        string status = _statusMessage ?? ReviewSummary(_totalToFill);
        if (ActiveHighlightFieldId is { } id && _byId.TryGetValue(id, out var ctrl)
            && ctrl.State == SmartFormFillFieldState.Review)
        {
            status = $"{ctrl.Field.Label}: {ctrl.NoteText}";
            if (ContactExample && ctrl.NoteText is { Length: > 0 } note && !char.IsPunctuation(note[^1]))
                status += ".";
        }
        // Hover updates only the visual hint. Announce extraction and review actions once.
        _statusEngine.SetStatus(status, ArcIcons.CircleAlert, SmartFormFillStatusTone.Warning,
            SmartFormFillStatusGlyphKind.Icon, false, EffectiveMotionLevel);
        InvalidateSurface(_statusSurfaceRef);
    }

    private void ApplyFieldFill(FieldController ctrl, SmartFormFillValue val, bool instant)
    {
        var motion = EffectiveMotionLevel;
        bool needsReview = val.ClampedConfidence < ReviewThreshold;
        ctrl.ReadValue = val;
        ctrl.Value = val.Value;
        ctrl.State = needsReview ? SmartFormFillFieldState.Review : SmartFormFillFieldState.Filled;
        ctrl.TintEngine.SetReview(needsReview, motion);
        if (!instant)
        {
            ctrl.TintEngine.TriggerArrival(motion);
        }
        string badgeText = EffectiveLabels.Confidence(val.ClampedConfidence);
        if (needsReview) badgeText += " · " + EffectiveLabels.Review;
        ctrl.BadgeEngine.SetBadge(ctrl.State, badgeText, motion);
        SyncFieldDom(ctrl, pushInputValue: true);
    }

    private void DisposeFillShots()
    {
        for (int i = 0; i < _fillShots.Count; i++)
        {
            _fillShots[i].Dispose();
        }
        _fillShots.Clear();
    }

    // ---- User field interaction handlers (zero DOM rebuilds) ----

    private void OnFieldInput(FieldController ctrl, string nextValue)
    {
        StopAutoplayForGood();
        if (string.Equals(ctrl.Value, nextValue, StringComparison.Ordinal)) return;

        int beforeReview = _reviewCount;
        ctrl.Value = nextValue;
        var motion = EffectiveMotionLevel;

        if (ctrl.State is SmartFormFillFieldState.Filled or SmartFormFillFieldState.Review or SmartFormFillFieldState.Checked)
        {
            ctrl.State = SmartFormFillFieldState.Edited;
            ctrl.TintEngine.SetReview(false, motion);
            ctrl.BadgeEngine.SetBadge(SmartFormFillFieldState.Edited, EffectiveLabels.Edited, motion);
            _sourceViewEngine.DropHighlight(ctrl.Field.Id);
        }

        SyncFieldDom(ctrl, pushInputValue: false);
        UpdateReviewCount();

        if (_phase is SmartFormFillPhase.Saved or SmartFormFillPhase.Failed)
        {
            _phase = _canUndo ? SmartFormFillPhase.Filled : SmartFormFillPhase.Idle;
            SyncChromeDom();
        }

        if (beforeReview != _reviewCount && _reviewCount > 0)
        {
            SetStatus(ReviewSummary(_totalToFill), ArcIcons.CircleAlert, SmartFormFillStatusTone.Warning,
                SmartFormFillStatusGlyphKind.Icon, shimmer: false);
            ShowReviewNote();
        }
        if (beforeReview > 0 && _reviewCount == 0)
        {
            ShowAllChecked();
        }

        InvalidateAllSurfaces();
        EnsureAnimLoopState();
        OnValuesChanged?.Invoke(BuildValuesSnapshot());
    }

    private void OnFieldHover(FieldController ctrl, bool over)
    {
        if (over)
        {
            _hoveredFieldId = ctrl.Field.Id;
        }
        else if (string.Equals(_hoveredFieldId, ctrl.Field.Id, StringComparison.Ordinal))
        {
            _hoveredFieldId = null;
        }
        UpdateSourceHighlightTargets();
        ShowReviewNote();
        InvalidateSurface(_sourceSurfaceRef);
        EnsureAnimLoopState();
    }

    private void OnFieldFocus(FieldController ctrl, bool focused)
    {
        if (focused)
        {
            _focusedFieldId = ctrl.Field.Id;
        }
        else if (string.Equals(_focusedFieldId, ctrl.Field.Id, StringComparison.Ordinal))
        {
            _focusedFieldId = null;
        }
        UpdateSourceHighlightTargets();
        ShowReviewNote();
        InvalidateSurface(_sourceSurfaceRef);
        EnsureAnimLoopState();
    }

    // ---- Autoplay loop (1:1 TKCode.Arc SmartFormFill.Autoplay) ----

    private void ClearPreviewField()
    {
        if (_previewFieldId is null) return;
        _previewFieldId = null;
        UpdateSourceHighlightTargets();
        ShowReviewNote();
        InvalidateSurface(_sourceSurfaceRef);
        EnsureAnimLoopState();
    }

    private void PauseAutoplay()
    {
        _autoplayShot?.Dispose();
        _autoplayShot = null;
    }

    private void StopAutoplayForGood()
    {
        if (_autoplayStopped) return;
        _autoplayStopped = true;
        _autoplayAwaitingFill = false;
        ClearPreviewField();
        PauseAutoplay();
    }

    private void ScheduleAutoplay(SmartFormFillAutoplayStep step, TimeSpan delay)
    {
        PauseAutoplay();
        _autoplayNext = step;
        var clock = Root?.Clock;
        if (!_mounted || !AutoplayEnabled || clock is null) return;

        _autoplayShot = AiVisibleTimer.Schedule(Root, _rootRef, delay, () =>
        {
            _autoplayShot = null;
            RunAutoplayStep(step);
        });
    }

    private void RunAutoplayStep(SmartFormFillAutoplayStep step)
    {
        if (!_mounted || !AutoplayEnabled) return;
        switch (step)
        {
            case SmartFormFillAutoplayStep.Paste:
                _autoplayAwaitingFill = true;
                _autoplayNext = SmartFormFillAutoplayStep.Review;
                _ = PasteSampleForAutoplayAsync();
                break;

            case SmartFormFillAutoplayStep.PreviewReview:
                foreach (var ctrl in _controllers)
                {
                    if (ctrl.State != SmartFormFillFieldState.Review) continue;
                    _previewFieldId = ctrl.Field.Id;
                    UpdateSourceHighlightTargets();
                    ShowReviewNote();
                    InvalidateSurface(_sourceSurfaceRef);
                    EnsureAnimLoopState();
                    break;
                }
                ScheduleAutoplay(SmartFormFillAutoplayStep.Review, SmartFormFillTokens.ContactCheckDelay);
                break;

            case SmartFormFillAutoplayStep.Review:
                _previewFieldId = null;
                for (int i = 0; i < _controllers.Count; i++)
                {
                    if (_controllers[i].State == SmartFormFillFieldState.Review)
                    {
                        Check(_controllers[i].Field.Id);
                        break;
                    }
                }
                ScheduleAutoplay(SmartFormFillAutoplayStep.Undo,
                    ContactExample ? SmartFormFillTokens.ContactUndoDelay : SmartFormFillTokens.AutoplayUndoDelay);
                break;

            case SmartFormFillAutoplayStep.Undo:
                Undo();
                if (ContactExample) ScheduleAutoplay(SmartFormFillAutoplayStep.Paste, SmartFormFillTokens.ContactNextDelay);
                else ScheduleAutoplay(SmartFormFillAutoplayStep.Clear, SmartFormFillTokens.AutoplayClearDelay);
                break;

            case SmartFormFillAutoplayStep.Clear:
                SetSourceTextInternal(string.Empty, syncEditor: true);
                _showingSource = false;
                SetStatus(EffectiveLabels.Ready, ArcIcons.ClipboardPaste, SmartFormFillStatusTone.Muted, SmartFormFillStatusGlyphKind.Icon, shimmer: false);
                SyncChromeDom();
                InvalidateAllSurfaces();
                EnsureAnimLoopState();
                ScheduleAutoplay(SmartFormFillAutoplayStep.Paste,
                ContactExample ? SmartFormFillTokens.ContactInitialDelay : SmartFormFillTokens.AutoplayPasteDelay);
                break;
        }
    }

    private async Task PasteSampleForAutoplayAsync()
    {
        bool ok = await TrySampleAsync();
        if (!ok && _autoplayAwaitingFill)
        {
            _autoplayAwaitingFill = false;
            ScheduleAutoplay(SmartFormFillAutoplayStep.Clear, SmartFormFillTokens.AutoplayClearDelay);
        }
    }

    private void OnAutoplayFilled()
    {
        if (!_autoplayAwaitingFill) return;
        _autoplayAwaitingFill = false;
        if (ContactExample) ScheduleAutoplay(SmartFormFillAutoplayStep.PreviewReview, SmartFormFillTokens.ContactInspectDelay);
        else ScheduleAutoplay(SmartFormFillAutoplayStep.Review, SmartFormFillTokens.AutoplayReviewDelay);
    }

    // ---- Unified UIClock animation loop (0 idle timers when settled!) ----

    private bool NeedsAnimationTick()
    {
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off) return false;
        if (_progressEngine.IsAnimating) return true;
        if (_sourceViewEngine.IsAnimating) return true;
        if (_statusEngine.IsAnimating) return true;
        if (_submitBtnEngine.IsAnimating) return true;
        for (int i = 0; i < _controllers.Count; i++)
        {
            var ctrl = _controllers[i];
            if (ctrl.TintEngine.IsAnimating || ctrl.BadgeEngine.IsAnimating)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimLoopState()
    {
        if (!_mounted)
        {
            StopAnimLoop();
            return;
        }

        if (NeedsAnimationTick())
        {
            if (_animLoop is null && Root?.Clock is { } clock)
            {
                _hasLastFrameTime = false;
                _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopAnimLoop();
        }
    }

    private void StopAnimLoop()
    {
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        var clock = Root?.Clock;
        if (!_mounted || clock is null)
        {
            _hasLastFrameTime = false;
            return;
        }
        if (IsAutoplaying && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _animLoop))
        {
            _hasLastFrameTime = false;
            return;
        }

        var now = clock.Now;
        double dt = _hasLastFrameTime ? Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.001, 0.05) : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;

        var motion = EffectiveMotionLevel;

        if (_progressEngine.Step(dt, motion))
        {
            InvalidateSurface(_progressSurfaceRef);
        }
        if (_sourceViewEngine.Step(dt, motion))
        {
            InvalidateSurface(_sourceSurfaceRef);
        }
        if (_statusEngine.Step(dt, motion))
        {
            InvalidateSurface(_statusSurfaceRef);
        }
        if (_submitBtnEngine.Step(dt, motion))
        {
            InvalidateSurface(_submitSurfaceRef);
        }

        for (int i = 0; i < _controllers.Count; i++)
        {
            var ctrl = _controllers[i];
            if (ctrl.TintEngine.Step(dt, motion))
            {
                InvalidateSurface(ctrl.TintSurfaceRef);
            }
            if (ctrl.BadgeEngine.Step(dt))
            {
                InvalidateSurface(ctrl.BadgeSurfaceRef);
            }
        }

        if (NeedsAnimationTick())
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    // ---- Imperative DOM & Surface Synchronization (0 DOM rebuilds) ----

    private void SetSourceTextInternal(string text, bool syncEditor)
    {
        _sourceText = text ?? string.Empty;
        Rt.SourceScroll.JumpTo(0, 0);
        _sourceViewEngine.SetText(_sourceText);
        (_sourceSurfaceRef.Current as DrawingSurfaceElement)?.InvalidateLayout();
        _sourceSurfaceRef.Current?.SetAttributeOverride("aria-label", _sourceText);
        if (syncEditor)
        {
            _editorHost?.SetText(_sourceText);
        }
    }

    private void UpdateReviewCount()
    {
        int count = 0;
        for (int i = 0; i < _controllers.Count; i++)
        {
            if (_controllers[i].State == SmartFormFillFieldState.Review) count++;
        }
        _reviewCount = count;
    }

    private void UpdateSourceHighlightTargets()
    {
        string? activeId = ActiveHighlightFieldId;
        var motion = EffectiveMotionLevel;
        _sourceViewEngine.UpdateTargets(
            id => _byId.TryGetValue(id, out var c) && c.ReadValue is not null,
            id => _byId.TryGetValue(id, out var c) && c.State == SmartFormFillFieldState.Review,
            activeId,
            motion);
        if (activeId is not null) RevealSource(activeId);
    }

    private static readonly ScrollAnimation s_revealSource = new()
    {
        Duration = TimeSpan.FromMilliseconds(140),
        Easing = ScrollEasing.EaseOut,
    };

    private void RevealSource(string fieldId)
    {
        var scroll = Rt.SourceScroll;
        if (!_showingSource || scroll.MaxOffset.Y <= 0 || _sourceViewEngine.HighlightRange(fieldId) is not { } range)
            return;
        var offset = scroll.OffsetY;
        double top = range.Top - 8;
        double bottom = range.Bottom + 8 - scroll.ViewportSize.Height;
        double target = Math.Clamp(offset, Math.Max(0, Math.Min(bottom, top)), Math.Max(0, top));
        if (Math.Abs(target - offset) <= .5) return;
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
            _ = scroll.ScrollTo(0, target, s_revealSource);
        else scroll.JumpTo(0, target);
    }

    private void SetStatus(
        string text,
        SvgDocument glyph,
        SmartFormFillStatusTone tone,
        SmartFormFillStatusGlyphKind glyphKind,
        bool shimmer)
    {
        _statusMessage = text;
        _statusEngine.SetStatus(text, glyph, tone, glyphKind, shimmer, EffectiveMotionLevel);
        _announcement = _simulatedRun
            && _phase is not (SmartFormFillPhase.Idle or SmartFormFillPhase.Saving or SmartFormFillPhase.Saved)
            && !string.Equals(text, EffectiveLabels.Ready, StringComparison.Ordinal)
            ? text.TrimEnd('.') + ". " + EffectiveLabels.Simulated
            : text;
        if (_announcementHistory.Count == 64) _announcementHistory.RemoveAt(0);
        _announcementHistory.Add(_announcement);
        _announcerRef.Current?.SetAttributeOverride("aria-label", _announcement);
        _statusSurfaceRef.Current?.SetAttributeOverride("aria-label", _announcement);
        InvalidateSurface(_statusSurfaceRef);
    }

    private void SyncAllVisuals()
    {
        SyncChromeDom();
        for (int i = 0; i < _controllers.Count; i++)
        {
            SyncFieldDom(_controllers[i], pushInputValue: true);
        }
        InvalidateAllSurfaces();
    }

    private int CountLines()
    {
        int count = 0;
        foreach (var line in _sourceText.AsSpan().EnumerateLines())
            if (!line.Trim().IsEmpty) count++;
        return count;
    }

    private void SyncChromeDom()
    {
        var motion = EffectiveMotionLevel;
        bool reading = _phase == SmartFormFillPhase.Reading;
        bool saving = _phase == SmartFormFillPhase.Saving;
        bool saved = _phase == SmartFormFillPhase.Saved;
        bool hasText = !string.IsNullOrWhiteSpace(_sourceText);
        var samples = EffectiveSamples;

        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-phase", PhaseAttribute(_phase));
            root.SetAttributeOverride("data-layout", LayoutAttribute(EffectiveLayout));
            root.SetAttributeOverride("data-source", _showingSource ? "true" : "false");
        }

        bool filling = _phase == SmartFormFillPhase.Filling;
        Rt.Shortcut.Value = !reading && !_showingSource && hasText;
        Rt.Caption.Value = reading ? EffectiveLabels.Reading(string.Empty) + "…"
            : filling && ContactExample ? EffectiveLabels.FillProgress(Math.Max(1, _filledCount), _totalToFill)
            : _showingSource ? ModelName ?? string.Empty
            : hasText ? EffectiveLabels.ReadLines(CountLines())
            : EffectiveLabels.PasteHeading;
        _editorRef.Current?.SetStyleOverride("display", _showingSource ? "none" : "block");
        _sourceFrameRef.Current?.SetStyleOverride("display", _showingSource ? "block" : "none");
        if (_editTextBtnRef.Current is { } edit)
        {
            edit.SetStyleOverride("display", _showingSource && !reading ? "inline-flex" : "none");
            edit.SetStyleOverride("pointer-events", filling || saving ? "none" : "auto");
            edit.SetStyleOverride("opacity", filling || saving ? "0.5" : "1");
            edit.SetAttributeOverride("aria-disabled", filling || saving ? "true" : "false");
        }

        if (_trySampleBtnRef.Current is { } sampleBtn)
        {
            sampleBtn.SetStyleOverride("display", !_showingSource && samples.Count > 0 ? "inline-flex" : "none");
            sampleBtn.SetStyleOverride("opacity", saving ? "0.45" : "1");
            sampleBtn.SetStyleOverride("pointer-events", saving ? "none" : "auto");
            if (samples.Count > 0)
            {
                sampleBtn.SetAttributeOverride("aria-label", EffectiveLabels.TrySampleNamed(samples[_sampleIndex % samples.Count].Label));
            }
        }

        bool extractEnabled = reading || (hasText && !saving);
        Rt.Reading.Value = reading;
        if (_extractBtnRef.Current is { } extractBtn)
        {
            extractBtn.SetStyleOverride("display", reading || !_showingSource ? "inline-flex" : "none");
            extractBtn.SetStyleOverride("background-color", reading ? "transparent" : ArcSpecialAiParts.CssColor(ArcThemeManager.PeekTokens().Foreground));
            extractBtn.SetAttributeOverride("aria-disabled", extractEnabled ? "false" : "true");
            extractBtn.SetStyleOverride("opacity", extractEnabled ? "1" : "0.5");
            extractBtn.SetStyleOverride("pointer-events", extractEnabled ? "auto" : "none");
            extractBtn.SetAttributeOverride("aria-label", reading ? EffectiveLabels.Stop : EffectiveLabels.Fill);
        }

        bool undoEnabled = _canUndo && !saving && !reading && !filling;
        if (_undoBtnRef.Current is { } undoBtn)
        {
            undoBtn.SetAttributeOverride("aria-disabled", undoEnabled ? "false" : "true");
            undoBtn.SetStyleOverride("opacity", undoEnabled ? "1" : "0.5");
            undoBtn.SetStyleOverride("pointer-events", undoEnabled ? "auto" : "none");
        }

        bool hasAnyValue = _canUndo || hasText;
        for (int i = 0; i < _controllers.Count && !hasAnyValue; i++)
        {
            if (_controllers[i].Value.Length > 0) hasAnyValue = true;
        }
        if (_resetBtnRef.Current is { } resetBtn)
        {
            resetBtn.SetStyleOverride("display", (AdditionalActions && hasAnyValue && !saving && !reading) ? "inline-flex" : "none");
        }

        bool submitEnabled = _phase is not (SmartFormFillPhase.Reading or SmartFormFillPhase.Filling or SmartFormFillPhase.Saving);
        _submitBtnEngine.SetState(
            saved ? EffectiveLabels.Saved : saving ? EffectiveLabels.Saving : SubmitLabel,
            saved ? ArcIcons.Check : null,
            spinning: saving,
            motion);
        if (_submitBtnRef.Current is { } submitBtn)
        {
            submitBtn.SetAttributeOverride("aria-disabled", submitEnabled ? "false" : "true");
            submitBtn.SetStyleOverride("opacity", submitEnabled ? "1" : "0.55");
            submitBtn.SetStyleOverride("pointer-events", submitEnabled ? "auto" : "none");
            submitBtn.SetAttributeOverride("aria-label", saved ? EffectiveLabels.Saved : SubmitLabel);
        }
        InvalidateSurface(_submitSurfaceRef);
    }

    private void SyncFieldDom(FieldController ctrl, bool pushInputValue)
    {
        bool review = ctrl.State == SmartFormFillFieldState.Review;
        bool hasValue = ctrl.Value.Length > 0;

        if (pushInputValue)
        {
            ctrl.InputHost?.SetText(ctrl.Value);
        }

        if (ctrl.InputRef.Current is { } inputEl)
        {
            inputEl.SetAttributeOverride("aria-invalid", review ? "true" : "false");
            string desc = ctrl.State switch
            {
                SmartFormFillFieldState.Filled => EffectiveLabels.ConfidenceDescription(ctrl.ReadValue?.ClampedConfidence ?? 1.0),
                SmartFormFillFieldState.Review => EffectiveLabels.ReviewDescription(ctrl.ReadValue?.ClampedConfidence ?? 0.0, ctrl.ReadValue?.Note ?? string.Empty),
                SmartFormFillFieldState.Checked => EffectiveLabels.Checked,
                SmartFormFillFieldState.Edited => EffectiveLabels.Edited,
                _ => string.Empty,
            };
            inputEl.SetAttributeOverride("aria-description", desc);
        }

        if (!review && ctrl.CheckBtnRef.Current is { IsFocused: true } check)
        {
            // The confirmation button disappears. Preserve a keyboard user's place without leaving a pointer focus ring.
            if ((check.States & PseudoStates.FocusVisible) != 0)
                ctrl.InputRef.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
            else
                check.Blur();
        }
        ctrl.CheckBtnRef.Current?.SetStyleOverride("display", review ? "inline-flex" : "none");
        ctrl.ClearBtnRef.Current?.SetStyleOverride("display", (AdditionalActions && !review && hasValue) ? "inline-flex" : "none");

        string note = review
            ? (string.IsNullOrWhiteSpace(ctrl.ReadValue?.Note) ? EffectiveLabels.ReviewNote : ctrl.ReadValue!.Note!)
            : string.Empty;
        ctrl.NoteText = note;
        InvalidateSurface(ctrl.BadgeSurfaceRef);
        InvalidateSurface(ctrl.TintSurfaceRef);
        if (ctrl.LogoSurfaceRef is not null) InvalidateSurface(ctrl.LogoSurfaceRef);
    }

    private static void InvalidateSurface(Ref<Element> r)
    {
        if (r.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void InvalidateSourceAndFields()
    {
        InvalidateSurface(_sourceSurfaceRef);
        for (int i = 0; i < _controllers.Count; i++)
        {
            InvalidateSurface(_controllers[i].TintSurfaceRef);
            InvalidateSurface(_controllers[i].BadgeSurfaceRef);
            if (_controllers[i].LogoSurfaceRef is { } logoRef) InvalidateSurface(logoRef);
        }
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_progressSurfaceRef);
        InvalidateSurface(_sourceSurfaceRef);
        InvalidateSurface(_statusSurfaceRef);
        InvalidateSurface(_submitSurfaceRef);
        InvalidateSourceAndFields();
    }

    private void UpdateResponsiveLayout(float cardWidth)
    {
        if (LayoutOverride is not null) return;
        // The short source well is independent of the one-column form breakpoint.
        bool compact = cardWidth <= 592 && !AdditionalActions;
        float padding = compact ? 8f : SmartFormFillTokens.CardPadding;
        var next = SmartFormFillTokens.LayoutFor(MathF.Max(0f, cardWidth - padding * 2f));
        if (_measuredLayout == next && _compact == compact) return;
        _measuredLayout = next;
        _compact = compact;

        bool sideBySide = next == SmartFormFillLayout.SideBySide;
        bool singleCol = next == SmartFormFillLayout.SingleColumn;

        _rootRef.Current?.SetAttributeOverride("data-layout", LayoutAttribute(next));
        Rt.InnerRef.Current?.SetStyleOverride("padding", compact ? "8px" : "20px");
        Rt.InnerRef.Current?.SetStyleOverride("gap", compact ? "12px" : "16px");
        Rt.WellRef.Current?.SetStyleOverride("height", sideBySide || AdditionalActions ? "auto" : compact ? "168px" : "232px");
        string editorHeight = compact ? "118px" : "182px";
        _editorRef.Current?.SetStyleOverride("height", editorHeight);
        _editorRef.Current?.SetStyleOverride("min-height", editorHeight);
        _sourceFrameRef.Current?.SetStyleOverride("height", editorHeight);
        _sourceFrameRef.Current?.SetStyleOverride("min-height", editorHeight);
        _sourceSurfaceRef.Current?.SetStyleOverride("min-height", editorHeight);
        _bodyRef.Current?.SetStyleOverride("gap", compact ? "12px" : "16px");
        _footerRef.Current?.SetStyleOverride("gap", compact ? "8px" : "12px");
        _statusSurfaceRef.Current?.SetStyleOverride("height", singleCol && compact ? "36px" : "24px");
        _bodyRef.Current?.SetStyleOverride("grid-template-columns",
            sideBySide ? "minmax(0, 5fr) minmax(0, 7fr)" : "minmax(0, 1fr)");
        _gridRef.Current?.SetStyleOverride("grid-template-columns", singleCol
            ? "minmax(0, 1fr)" : "repeat(2, minmax(0, 1fr))");

        _footerRef.Current?.SetStyleOverride("flex-direction", singleCol ? "column" : "row");
        _footerRef.Current?.SetStyleOverride("align-items", singleCol ? "stretch" : "center");
        _statusSurfaceRef.Current?.SetStyleOverride("flex", singleCol ? "none" : "1 1 0%");
    }

    private Dictionary<string, string> BuildValuesSnapshot()
    {
        var dict = new Dictionary<string, string>(_controllers.Count, StringComparer.Ordinal);
        for (int i = 0; i < _controllers.Count; i++)
        {
            dict[_controllers[i].Field.Id] = _controllers[i].Value;
        }
        return dict;
    }

    private void EnsureControllers(IReadOnlyList<SmartFormFillField> fields)
    {
        bool match = _controllers.Count == fields.Count;
        for (int i = 0; match && i < fields.Count; i++)
        {
            if (_controllers[i].Field != fields[i])
            {
                match = false;
            }
        }
        if (match) return;

        var prior = BuildValuesSnapshot();
        _controllers.Clear();
        _byId.Clear();

        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            string initialVal = prior.TryGetValue(f.Id, out var prev)
                ? prev
                : (DefaultValues is not null && DefaultValues.TryGetValue(f.Id, out var def) ? def : string.Empty);

            var ctrl = new FieldController
            {
                Field = f,
                Index = i,
                TintEngine = new SmartFormFillFieldTintEngine(i),
                BadgeEngine = new SmartFormFillBadgeEngine(),
                LogoEngine = f.Kind == SmartFormFillFieldKind.Company ? new SmartFormFillLogoEngine() : null,
                ContainerRef = new Ref<Element>(),
                InputRef = new Ref<Element>(),
                TintSurfaceRef = new Ref<Element>(),
                BadgeSurfaceRef = new Ref<Element>(),
                LogoSurfaceRef = f.Kind == SmartFormFillFieldKind.Company ? new Ref<Element>() : null,
                CheckBtnRef = new Ref<Element>(),
                ClearBtnRef = new Ref<Element>(),
                Value = initialVal,
            };
            _controllers.Add(ctrl);
            _byId[f.Id] = ctrl;
        }
    }

    // ---- Build (executes ONCE; strictly 0 per-frame DOM rebuilds!) ----

    protected override Node Build()
    {
        BuildCount++;
        _ = _labelsOverride is null ? SmartFormFillLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _ = _structuralRevision.Value;

        var fields = EffectiveFields;
        var samples = EffectiveSamples;
        EnsureControllers(fields);
        _sourceViewEngine.Contact = _progressEngine.Contact = _statusEngine.Contact = ContactExample;
        foreach (var ctrl in _controllers) ctrl.TintEngine.Contact = ctrl.BadgeEngine.Contact = ContactExample;

        if (!_sourceTextInitialized)
        {
            _sourceTextInitialized = true;
            if (Text is not null)
            {
                _sourceText = Text;
            }
            else if (Simulation is null && samples.Count > 0)
            {
                // Preserve backward-compatible default prefilled text when no Simulation autoplay is configured
                _sourceText = samples[0].Text;
            }
            else
            {
                _sourceText = string.Empty;
            }
            _sourceViewEngine.SetText(_sourceText);
            _statusEngine.SetStatus(
                EffectiveLabels.Ready,
                ArcIcons.ClipboardPaste,
                SmartFormFillStatusTone.Muted,
                SmartFormFillStatusGlyphKind.Icon,
                shimmer: false,
                ArcMotionLevel.Off);
            _submitBtnEngine.SetState(SubmitLabel, null, spinning: false, EffectiveMotionLevel);
        }

        var layout = EffectiveLayout;
        bool sideBySide = layout == SmartFormFillLayout.SideBySide;
        bool singleCol = layout == SmartFormFillLayout.SingleColumn;
        bool compact = (singleCol || (LayoutOverride is null && _compact)) && !AdditionalActions;
        string editorSize = compact ? "h-[118px] min-h-[118px]" : "h-[182px] min-h-[182px]";
        string modelName = ModelName ?? string.Empty;
        bool claude = ModelMark is null && modelName.StartsWith("Claude", StringComparison.OrdinalIgnoreCase);
        var modelMark = ModelMark ?? (claude ? AiMarks.Claude : ArcIcons.Sparkles);

        // 1. Top 2px progress hairline
        var progressSurface = new DrawingSurface(ctx =>
        {
            _progressEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = _progressSurfaceRef,
            Class = "absolute top-0 left-0 block w-full h-[2px] pointer-events-none",
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 640f, SmartFormFillTokens.ProgressHairlineHeight),
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width > 1f)
                {
                    UpdateResponsiveLayout(box.Width);
                }
            },
            Role = Role.Image,
        };
        progressSurface.Attributes["data-slot"] = "arc-smart-form-fill-progress";
        progressSurface.Attributes["aria-hidden"] = "true";

        // 2. Card header
        var headerChildren = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            headerChildren.Add(new UIText(Title) { Class = "arc-ai-display text-[15px] leading-[17px] font-medium tracking-[-0.03em] text-foreground truncate" });
        }
        if (!string.IsNullOrEmpty(Description))
        {
            headerChildren.Add(new UIText(Description) { Class = "text-[13px] leading-[20px] text-secondary" });
        }
        var header = new Div
        {
            Class = "flex flex-col gap-1",
            Children = headerChildren,
        };

        // Keep the optional direct sample picker separate from the main editing controls.
        var sampleRow = new Div { Class = AdditionalActions ? "flex flex-wrap items-center gap-1.5 px-3 pt-3" : "hidden" };
        sampleRow.Attributes["data-slot"] = "arc-smart-form-fill-samples";
        for (int i = 0; AdditionalActions && i < samples.Count; i++)
        {
            int idx = i;
            var sample = samples[i];
            var pill = new UIButton
            {
                Key = "sample-" + sample.Id + "-" + i,
                Class = "inline-flex items-center gap-1 rounded-pill border border-border-subtle bg-surface/80 px-2.5 py-1 text-[11px] font-medium text-secondary hover:bg-surface hover:text-foreground cursor-pointer transition-colors",
                OnClick = ev =>
                {
                    StopAutoplayForGood();
                    _ = TrySampleAsync(idx);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.FileText, "size-3 shrink-0 text-muted"),
                    new UIText(sample.Label),
                ],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["data-slot"] = "arc-smart-form-fill-sample-" + sample.Id;
            sampleRow.Children.Add(pill);
        }

        // Editable paste TextArea (isolated leaf so text sync never rebuilds SmartFormFill)
        var editor = new IsolatedTextField
        {
            Key = "editor-host",
            Multiline = true,
            ElementRef = _editorRef,
            InitialValue = _sourceText,
            Placeholder = PastePlaceholder ?? (Simulation?.Example is { } example
                ? EffectiveLabels.PastePlaceholder + "\n\n" + example : EffectiveLabels.PastePlaceholder),
            DataSlot = "arc-smart-form-fill-source",
            AriaLabel = EffectiveLabels.PastedText,
            Class = editorSize + " block w-full flex-1 resize-none bg-transparent px-4 py-[14px] text-[13px] leading-[22px] text-foreground placeholder:text-muted outline-none",
            OnPaste = _ => _pastePending = true,
            OnBlur = _ => _pastePending = false,
            OnAttach = h => _editorHost = h,
            OnInput = e =>
            {
                StopAutoplayForGood();
                SetSourceTextInternal(e.Value, syncEditor: false);
                SyncChromeDom();
                if (_pastePending)
                {
                    _pastePending = false;
                    _ = ReadAsync();
                }
            },
            OnKeyDown = e =>
            {
                StopAutoplayForGood();
                _pastePending = false;
                bool hasCmd = e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta);
                if (hasCmd && string.Equals(e.Key, "Enter", StringComparison.OrdinalIgnoreCase))
                {
                    e.PreventDefault();
                    _ = ReadAsync();
                }
            },
        };

        // Highlighted pasted-text DrawingSurface (DecoratedTextBlock parity)
        var sourceSurface = new DrawingSurface(ctx =>
        {
            _sourceViewEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = _sourceSurfaceRef,
            OnContentBoxChanged = (box, _) =>
            {
                // Instant fills can finish before the first source layout.
                if (box.Height > 0 && _showingSource && _phase == SmartFormFillPhase.Filled
                    && EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    for (int i = _controllers.Count - 1; i >= 0; i--)
                    {
                        if (_controllers[i].ReadValue is null) continue;
                        RevealSource(_controllers[i].Field.Id);
                        break;
                    }
                }
            },
            Class = compact ? "block w-full shrink-0 min-h-[118px]" : "block w-full shrink-0 min-h-[182px]",
            Measure = ctx =>
            {
                float width = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 280f;
                return new Size(width, _sourceViewEngine.MeasureHeight(ctx.TextEngine, width, ArcThemeManager.PeekTokens()));
            },
            Role = Role.Image,
        };
        sourceSurface.Attributes["data-slot"] = "arc-smart-form-fill-source-view";
        sourceSurface.Attributes["aria-label"] = EffectiveLabels.PastedText;

        var sourceFrame = new Div
        {
            Ref = _sourceFrameRef,
            ScrollController = Rt.SourceScroll,
            Class = editorSize + " w-full flex-1 overflow-y-auto overflow-x-hidden scrollbar-none",
            TabIndex = 0,
            Style = _showingSource ? "display:block" : "display:none",
            Children = [sourceSurface],
        };

        sourceFrame.Attributes["data-slot"] = "arc-smart-form-fill-source-frame";
        sourceFrame.Attributes["role"] = "region";
        sourceFrame.Attributes["aria-label"] = EffectiveLabels.PastedText;

        // Well footer actions: Try sample, Edit text, Fill/Stop
        var trySampleBtn = new UIButton
        {
            Ref = _trySampleBtnRef,
            Class = "inline-flex h-[32px] shrink-0 items-center gap-2 rounded-[11px] px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            Style = samples.Count > 0 ? "display:inline-flex" : "display:none",
            OnClick = ev =>
            {
                StopAutoplayForGood();
                _ = TrySampleAsync();
            },
            Children = [new UIText(EffectiveLabels.TrySample)],
        };
        trySampleBtn.Attributes["type"] = "button";
        trySampleBtn.Attributes["data-slot"] = "arc-smart-form-fill-try-sample";

        var editTextBtn = new UIButton
        {
            Ref = _editTextBtnRef,
            Class = "inline-flex h-[32px] shrink-0 items-center gap-2 rounded-[11px] px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            Style = "display:none",
            OnClick = _ =>
            {
                if (_phase is SmartFormFillPhase.Filling or SmartFormFillPhase.Saving) return;
                StopAutoplayForGood();
                EditSourceText();
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.SquarePen, "size-3.5 shrink-0"), new UIText(EffectiveLabels.EditText)],
        };
        editTextBtn.Attributes["type"] = "button";
        editTextBtn.Attributes["data-slot"] = "arc-smart-form-fill-edit-text";

        var extractBtn = new UIButton
        {
            Ref = _extractBtnRef,
            Class = "inline-flex h-8 shrink-0 items-center justify-center rounded-[12px] bg-foreground px-3 text-xs font-medium text-secondary hover:opacity-90 transition-colors cursor-pointer",
            OnClick = ev =>
            {
                StopAutoplayForGood();
                if (_phase == SmartFormFillPhase.Reading) Stop();
                else _ = ReadAsync();
            },
            Children = [new ExtractLabel { Reading = Rt.Reading, Labels = EffectiveLabels }],
        };
        extractBtn.Attributes["type"] = "button";
        extractBtn.Attributes["data-slot"] = "arc-smart-form-fill-extract";
        extractBtn.Attributes["aria-label"] = EffectiveLabels.Fill;

        var wellActions = new Div
        {
            Class = "flex h-[48px] shrink-0 items-center justify-between gap-1 border-t border-border-subtle pl-4 pr-1.5",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 flex-1 items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(modelMark, claude ? "size-3.5 shrink-0 text-[#d97757]" : "size-3.5 shrink-0 text-accent"),
                        new WellCaption { Caption = Rt.Caption, Shortcut = Rt.Shortcut },
                    ],
                },
                trySampleBtn, editTextBtn, extractBtn,
            ],
        };

        var well = new Div
        {
            Ref = Rt.WellRef,
            Style = sideBySide || AdditionalActions ? null : compact ? "height:168px" : "height:232px",
            Class = "flex w-full min-w-0 flex-col overflow-hidden rounded-[14px] border border-border bg-surface-muted/70 focus-within:border-secondary",
            Children = [sampleRow, editor, sourceFrame, wellActions],
        };
        well.Attributes["data-slot"] = "arc-smart-form-fill-well";

        // 4. Form grid (2-column or 1-column)
        var grid = new Div
        {
            Ref = _gridRef,
            Class = singleCol ? "grid w-full min-w-0 grid-cols-1 gap-3 content-start" : "grid w-full min-w-0 grid-cols-2 gap-3 content-start",
        };
        grid.Attributes["data-slot"] = "arc-smart-form-fill-fields";

        for (int i = 0; i < _controllers.Count; i++)
        {
            var ctrl = _controllers[i];
            grid.Children.Add(BuildFieldView(ctrl));
        }

        // Body container: SideBySide (5* / 7*) vs Stacked
        var body = new Div
        {
            Ref = _bodyRef,
            Class = sideBySide
                ? "grid w-full min-w-0 grid-cols-[5fr_7fr] gap-4"
                : compact ? "grid w-full min-w-0 grid-cols-1 gap-3" : "grid w-full min-w-0 grid-cols-1 gap-4",
            Children = [well, grid],
        };

        // 5. Footer: animated status surface + Undo / Reset / Submit
        var statusSurface = new DrawingSurface(ctx =>
        {
            _statusEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), _iconCache, EffectiveMotionLevel);
        })
        {
            Ref = _statusSurfaceRef,
            Class = compact && singleCol ? "block h-9 w-full min-w-0" : singleCol ? "block h-6 w-full min-w-0" : "block h-6 min-w-0 flex-1",
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 240f, 24f),
            Role = Role.Image,
        };
        statusSurface.Attributes["data-slot"] = "arc-smart-form-fill-status";
        statusSurface.Attributes["aria-label"] = EffectiveLabels.Ready;

        var resetBtn = new UIButton
        {
            Ref = _resetBtnRef,
            Class = "inline-flex h-[30px] items-center gap-1 rounded-control px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            Style = "display:none",
            OnClick = _ =>
            {
                StopAutoplayForGood();
                Reset();
            },
            Children = [new UIText(EffectiveLabels.Reset)],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["data-slot"] = "arc-smart-form-fill-reset";

        var undoBtn = new UIButton
        {
            Ref = _undoBtnRef,
            Class = "inline-flex h-9 items-center gap-2 rounded-[12px] px-3 text-[13px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            Style = "opacity:0.45;pointer-events:none",
            OnClick = _ =>
            {
                if (_phase is SmartFormFillPhase.Filling or SmartFormFillPhase.Saving or SmartFormFillPhase.Reading) return;
                StopAutoplayForGood();
                Undo();
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5 shrink-0"), new UIText(EffectiveLabels.Undo)],
        };
        undoBtn.Attributes["type"] = "button";
        undoBtn.Attributes["data-slot"] = "arc-smart-form-fill-undo";

        var submitSurface = new DrawingSurface(ctx =>
        {
            var tokens = ArcThemeManager.PeekTokens();
            Color fg = _phase == SmartFormFillPhase.Saved ? tokens.Success : tokens.Surface;
            _submitBtnEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), fg, _iconCache);
        })
        {
            Ref = _submitSurfaceRef,
            Class = "block h-[20px] w-[86px] pointer-events-none",
            Measure = _ => new Size(86f, 20f),
            Role = Role.Image,
        };
        submitSurface.Attributes["aria-hidden"] = "true";

        var submitBtn = new UIButton
        {
            Ref = _submitBtnRef,
            Class = "inline-flex h-9 items-center justify-center rounded-[12px] bg-foreground px-2.5 text-[13px] font-medium text-surface hover:opacity-90 transition-opacity cursor-pointer",
            OnClick = ev =>
            {
                StopAutoplayForGood();
                _ = SubmitAsync();
            },
            Children = [submitSurface],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = "arc-smart-form-fill-submit";
        submitBtn.Attributes["aria-label"] = SubmitLabel;

        var footer = new Div
        {
            Ref = _footerRef,
            Class = singleCol
                ? compact ? "flex w-full flex-col gap-2 pt-4" : "flex w-full flex-col gap-3 pt-4"
                : "flex w-full items-center justify-between gap-3 pt-4",
            Children =
            [
                statusSurface,
                new Div
                {
                    Class = "flex shrink-0 flex-wrap items-center justify-end gap-2",
                    Children = [resetBtn, undoBtn, submitBtn],
                },
            ],
        };

        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["data-slot"] = "arc-smart-form-fill-announcer";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var inner = new Div
        {
            Ref = Rt.InnerRef,
            Class = compact ? "flex w-full flex-col gap-3 p-2" : "flex w-full flex-col gap-4 p-5",
            Children = [header, body, footer, announcer],
        };

        var card = new Div
        {
            Ref = _rootRef,
            OnPointerDown = _ => StopAutoplayForGood(),
            OnKeyDown = e =>
            {
                StopAutoplayForGood();
                if (string.Equals(e.Key, "Escape", StringComparison.OrdinalIgnoreCase)
                    && _phase is SmartFormFillPhase.Reading or SmartFormFillPhase.Filling)
                {
                    e.PreventDefault();
                    Stop();
                }
            },
            Children = [progressSurface, inner],
        };

        return ArcSpecialAiParts.Style(
            card,
            "arc-smart-form-fill",
            "relative flex w-full min-w-0 max-w-[920px] flex-col",
            Class,
            Rest);
    }

    private Node BuildFieldView(FieldController ctrl)
    {
        var field = ctrl.Field;
        bool isCompany = field.Kind == SmartFormFillFieldKind.Company;

        // 1. Label + retained confidence/status badge
        var badgeSurface = new DrawingSurface(ctx =>
        {
            ctrl.BadgeEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        })
        {
            Ref = ctrl.BadgeSurfaceRef,
            Class = "block h-[18px] w-[106px] shrink-0 pointer-events-none",
            Measure = _ => new Size(106f, 18f),
            Role = Role.Image,
        };
        badgeSurface.Attributes["data-slot"] = "arc-smart-form-fill-badge-" + field.Id;
        badgeSurface.Attributes["aria-hidden"] = "true";

        var labelRow = new Div
        {
            Class = "flex h-[18px] items-center justify-between gap-1 px-0.5",
            Children =
            [
                new UIText(field.Label) { Class = "truncate text-xs leading-[18px] text-secondary" },
                badgeSurface,
            ],
        };

        // 2. Input wrapper with optional Company logo prefix, arrival tint + review ring overlay, and Check/Clear suffix
        var input = new IsolatedTextField
        {
            Key = "input-host-" + field.Id,
            Multiline = false,
            ElementRef = ctrl.InputRef,
            InitialValue = ctrl.Value,
            Placeholder = field.Placeholder,
            DataSlot = "arc-smart-form-fill-field-" + field.Id,
            AriaLabel = field.Label,
            Class = "block min-w-0 h-[38px] flex-1 bg-transparent pl-3 pr-2 text-[13px] text-foreground placeholder:text-muted outline-none",
            OnAttach = h => ctrl.InputHost = h,
            OnInput = e => OnFieldInput(ctrl, e.Value),
            OnFocus = _ => OnFieldFocus(ctrl, true),
            OnBlur = _ => OnFieldFocus(ctrl, false),
        };

        var tintSurface = new DrawingSurface(ctx =>
        {
            ctrl.TintEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ArcThemeManager.PeekTokens());
        })
        {
            Ref = ctrl.TintSurfaceRef,
            Class = "pointer-events-none absolute inset-0 rounded-[12px]",
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 1f ? ctx.AvailableWidth : 180f, 40f),
            Role = Role.Image,
        };
        tintSurface.Attributes["data-slot"] = "arc-smart-form-fill-tint-" + field.Id;
        tintSurface.Attributes["aria-hidden"] = "true";

        var checkBtn = new UIButton
        {
            Ref = ctrl.CheckBtnRef,
            Class = "mr-1 inline-flex size-8 shrink-0 items-center justify-center rounded-[10px] text-secondary hover:bg-warning-subtle cursor-pointer transition-colors",
            Style = "display:none",
            OnClick = _ =>
            {
                StopAutoplayForGood();
                Check(field.Id);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0")],
        };
        checkBtn.Attributes["type"] = "button";
        checkBtn.Attributes["data-slot"] = "arc-smart-form-fill-check-" + field.Id;
        checkBtn.Attributes["aria-label"] = EffectiveLabels.CheckField(field.Label);

        var clearBtn = new UIButton
        {
            Ref = ctrl.ClearBtnRef,
            Class = "mr-2 inline-flex size-[24px] shrink-0 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors",
            Style = "display:none",
            OnClick = _ =>
            {
                StopAutoplayForGood();
                ClearField(field.Id);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3 shrink-0")],
        };
        clearBtn.Attributes["type"] = "button";
        clearBtn.Attributes["data-slot"] = "arc-smart-form-fill-clear-" + field.Id;
        clearBtn.Attributes["aria-label"] = EffectiveLabels.ClearField(field.Label);

        var inputStackChildren = new NodeList();
        if (isCompany && ctrl.LogoEngine is not null && ctrl.LogoSurfaceRef is not null)
        {
            var logoSurface = new DrawingSurface(ctx =>
            {
                ctrl.LogoEngine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), ctrl.Value, ArcThemeManager.PeekTokens());
            })
            {
                Ref = ctrl.LogoSurfaceRef,
                Class = "pointer-events-none ml-3 size-4 shrink-0",
                Measure = _ => new Size(SmartFormFillTokens.LogoSize, SmartFormFillTokens.LogoSize),
                Role = Role.Image,
            };
            logoSurface.Attributes["data-slot"] = "arc-smart-form-fill-logo-" + field.Id;
            logoSurface.Attributes["aria-hidden"] = "true";
            inputStackChildren.Add(logoSurface);
        }
        inputStackChildren.Add(input);
        inputStackChildren.Add(checkBtn);
        inputStackChildren.Add(clearBtn);

        var inputWrap = new Div
        {
            Class = "relative flex h-[40px] w-full min-w-0",
            Children =
            [
                new Div
                {
                    Class = "flex h-10 min-w-0 flex-1 items-center overflow-hidden rounded-[12px] border border-border bg-surface focus-within:border-foreground",
                    Children = inputStackChildren,
                },
                tintSurface,
            ],
        };

        // Use grid lines rather than a fixed two-column span. When the container
        // shrinks to one column, a span of two would create an implicit extra track.
        var col = new Div
        {
            Key = "field-" + field.Id,
            Ref = ctrl.ContainerRef,
            Class = ArcSpecialAiParts.Cn(
                "flex min-w-0 flex-col gap-1.5",
                field.FullSpan ? "col-span-full" : "col-span-1"),
            OnPointerEnter = _ => OnFieldHover(ctrl, true),
            OnPointerLeave = _ => OnFieldHover(ctrl, false),
            Children = [labelRow, inputWrap],
        };
        col.Attributes["data-slot"] = "arc-smart-form-fill-field-wrap-" + field.Id;
        return col;
    }

    private static string PhaseAttribute(SmartFormFillPhase phase) => phase switch
    {
        SmartFormFillPhase.Reading => "reading",
        SmartFormFillPhase.Filling => "filling",
        SmartFormFillPhase.Filled => "filled",
        SmartFormFillPhase.Saving => "saving",
        SmartFormFillPhase.Saved => "saved",
        SmartFormFillPhase.Failed => "failed",
        _ => "idle",
    };

    private static string LayoutAttribute(SmartFormFillLayout layout) => layout switch
    {
        SmartFormFillLayout.Stacked => "stacked",
        SmartFormFillLayout.SingleColumn => "single-column",
        _ => "side-by-side",
    };
}
