using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Bring-your-own-key settings card (1:1 fidelity port of official <c>TKCode.Arc.ProviderKeys</c>) built on retained
/// <see cref="DrawingSurface"/> layers and imperative DOM overrides driven by a single <see cref="UIClock"/> loop with
/// <b>zero per-frame DOM rebuilds</b>:
/// <list type="bullet">
///   <item>Per-provider rows with tinted mark/monogram, crossfading masked key (<c>sk-••••4f2a</c>), icon+label status (<c>Connected</c>, <c>Invalid</c>, <c>Not set</c>, <c>Testing</c>), and relative last-used metadata.</item>
///   <item>Timed 5-second reveal with Eye/EyeOff scale+fade swap and linearly draining hairline countdown ring, one-click Copy with 1.5 s check morph, Rotate, and Remove with inline draining Undo ring.</item>
///   <item>Spring-animated inline Add/Rotate form drawer with live prefix/character/length validation, async <see cref="TestKey"/> or <see cref="Simulation"/> verification, 270° spinner, animated green checkmark draw-in, 650 ms Connected hold, and cancellation on close/unmount.</item>
///   <item>Loading skeleton shimmer rows, <see cref="ProviderKeysLabels"/> localization, responsive wide/narrow layout, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ProviderKeys : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    internal sealed class RowState
    {
        public required ProviderKeyProvider Provider { get; set; }
        public ProviderKey? Key { get; set; }
        public ProviderKey? PendingRemoval { get; set; }

        public bool IsRevealed { get; set; }
        public double RevealRemaining { get; set; }
        public double RevealTotal { get; set; }

        public double UndoRemaining { get; set; }
        public double UndoTotal { get; set; }

        public double CopyFeedbackRemaining { get; set; }

        public bool IsRetesting { get; set; }
        public CancellationTokenSource? RetestCts { get; set; }
        public double RetestSimRemaining { get; set; }
        public bool RetestSimActive { get; set; }

        public ProviderKeysFormPhase FormPhase { get; set; } = ProviderKeysFormPhase.Closed;
        public ProviderKeySaveMode FormMode { get; set; } = ProviderKeySaveMode.Add;
        public readonly State<int> EditorRevision = new(0);
        public readonly string HelperId = "provider-key-help-" + Guid.NewGuid().ToString("N");
        public Ref<Element>? FormTrigger;
        public string DraftKey { get; set; } = string.Empty;
        public string? FormError { get; set; }
        public string? FormDetail { get; set; }
        public bool FormErrorIsRejection { get; set; }
        public string? ErrorFor { get; set; }
        public CancellationTokenSource? FormCts { get; set; }
        public double FormSimRemaining { get; set; }
        public bool FormSimActive { get; set; }
        public double ConnectedHoldRemaining { get; set; }
        public bool ConnectedHoldActive { get; set; }
        public string? PendingSavedKey { get; set; }

        public bool RemoveHovered { get; set; }

        public required ProviderKeysRowInfoEngine InfoEngine { get; init; }
        public required ProviderKeysStatusEngine StatusEngine { get; init; }
        public required ProviderKeysActionIconEngine RevealIconEngine { get; init; }
        public required ProviderKeysActionIconEngine CopyIconEngine { get; init; }
        public required ProviderKeysActionIconEngine RotateIconEngine { get; init; }
        public required ProviderKeysActionIconEngine RemoveIconEngine { get; init; }
        public required ProviderKeysUndoEngine UndoEngine { get; init; }
        public required ProviderKeysSaveButtonEngine SaveBtnEngine { get; init; }
        public required ProviderKeysHelperEngine HelperEngine { get; init; }
        public ProviderKeysDrawerSpring DrawerSpring;

        public readonly Ref<Element> RowRootRef = new();
        public readonly Ref<Element> InfoSurfaceRef = new();
        public readonly AiTabStop StatusBtnRef = new();
        public readonly Ref<Element> StatusSurfaceRef = new();
        public readonly Ref<Element> MetaSurfaceRef = new();
        public readonly Ref<Element> KeyActionsRef = new();
        public readonly Ref<Element> RevealBtnRef = new();
        public readonly Ref<Element> RevealSurfaceRef = new();
        public readonly Ref<Element> CopyBtnRef = new();
        public readonly Ref<Element> CopySurfaceRef = new();
        public readonly Ref<Element> RotateBtnRef = new();
        public readonly Ref<Element> RotateSurfaceRef = new();
        public readonly Ref<Element> RemoveBtnRef = new();
        public readonly Ref<Element> RemoveSurfaceRef = new();
        public readonly Ref<Element> AddBtnRef = new();
        public readonly Ref<Element> UndoBtnRef = new();
        public readonly Ref<Element> UndoSurfaceRef = new();
        public readonly Ref<Element> FormDrawerRef = new();
        public readonly Ref<Element> InputRef = new();
        public readonly Ref<Element> CancelBtnRef = new();
        public readonly Ref<Element> SaveBtnRef = new();
        public readonly Ref<Element> SaveSurfaceRef = new();
        public readonly Ref<Element> HelperSurfaceRef = new();
        public readonly Ref<Element> SampleRef = new();

        public string ShownKey { get; set; } = string.Empty;
        public string ShownStatus { get; set; } = string.Empty;
        public string ShownMeta { get; set; } = string.Empty;
        public string ShownHelper { get; set; } = string.Empty;

        public Func<DrawingSurfaceMeasureContext, Size>? MeasureInfo;
        public Action<DrawingSurfacePaintContext>? PaintInfo;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureStatus;
        public Action<DrawingSurfacePaintContext>? PaintStatus;
        public Action<DrawingSurfacePaintContext>? PaintMeta;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureReveal;
        public Action<DrawingSurfacePaintContext>? PaintReveal;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureCopy;
        public Action<DrawingSurfacePaintContext>? PaintCopy;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureRotate;
        public Action<DrawingSurfacePaintContext>? PaintRotate;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureRemove;
        public Action<DrawingSurfacePaintContext>? PaintRemove;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureUndo;
        public Action<DrawingSurfacePaintContext>? PaintUndo;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureSave;
        public Action<DrawingSurfacePaintContext>? PaintSave;
        public Func<DrawingSurfaceMeasureContext, Size>? MeasureHelper;
        public Action<DrawingSurfacePaintContext>? PaintHelper;
    }

    private sealed class RuntimeState
    {
        public readonly Ref<Element> RootRef = new();
        public readonly Ref<Element> HeaderRef = new();
        public readonly Ref<Element> TitleTextRef = new();
        public readonly Ref<Element> DescTextRef = new();
        public readonly Ref<Element> FooterRef = new();
        public readonly Ref<Element> AnnouncerRef = new();

        public readonly ProviderKeysIconCache Icons = new();
        public readonly List<RowState> Rows = new(8);
        public readonly Dictionary<string, ProviderKey> Keys = new(8, StringComparer.OrdinalIgnoreCase);
        public readonly List<string> Announcements = new(8);

        public Action StepFrameAction = null!;
        public Action<ArcThemeState> OnThemeChanged = null!;
    }

    private RuntimeState? _rt;
    private RuntimeState Rt => _rt ??= CreateRuntime();

    private RuntimeState CreateRuntime()
    {
        var rt = new RuntimeState();
        rt.StepFrameAction = StepFrame;
        rt.OnThemeChanged = HandleThemeChanged;
        return rt;
    }

    private Ref<Element> _rootRef => Rt.RootRef;
    private Ref<Element> _headerRef => Rt.HeaderRef;
    private Ref<Element> _titleTextRef => Rt.TitleTextRef;
    private Ref<Element> _descTextRef => Rt.DescTextRef;
    private Ref<Element> _footerRef => Rt.FooterRef;
    private Ref<Element> _announcerRef => Rt.AnnouncerRef;

    private ProviderKeysIconCache _icons => Rt.Icons;
    private List<RowState> _rows => Rt.Rows;
    private Dictionary<string, ProviderKey> _keys => Rt.Keys;
    private List<string> _announcements => Rt.Announcements;

    private Action _stepFrameAction => Rt.StepFrameAction;
    private Action<ArcThemeState> _onThemeChanged => Rt.OnThemeChanged;

    // Backing fields for public properties
    private string? _title = "Provider API Keys";
    private string? _description = "Keys are encrypted at rest and verified before saving.";
    private string? _footer = "Keys are encrypted at rest and only used for requests you make.";
    private IReadOnlyList<ProviderKeyProvider>? _providers;
    private IReadOnlyList<ProviderKey>? _keysProp;
    private bool _keysPropSet;
    private Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>? _testKey;
    private ProviderKeysSimulation? _simulation;
    private bool _simulationExplicit;
    private ProviderKeysSimulation? _defaultSimulation;
    private TimeSpan _revealDuration = TimeSpan.FromSeconds(5);
    private TimeSpan _undoDuration = TimeSpan.FromSeconds(5);
    private bool _isLoading;
    private double _narrowWidth = ProviderKeysTokens.NarrowBreakpoint;
    private ProviderKeysLabels? _labels;
    private ArcMotionLevel? _motionLevelOverride;

    // Runtime & clock state
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _seeded;
    private bool _readyFired;
    private int _buildCount;
    private string _lastAnnouncement = string.Empty;
    private bool _isNarrow;

    public ProviderKeys()
    {
    }

    protected override bool PropsEqual(Component other)
    {
        if (other is not ProviderKeys o) return false;
        return _example == o._example
            && string.Equals(_title, o._title, StringComparison.Ordinal)
            && string.Equals(_description, o._description, StringComparison.Ordinal)
            && string.Equals(_footer, o._footer, StringComparison.Ordinal)
            && ReferenceEquals(_providers, o._providers)
            && _keysPropSet == o._keysPropSet
            && ReferenceEquals(_keysProp, o._keysProp)
            && ReferenceEquals(_testKey, o._testKey)
            && _simulationExplicit == o._simulationExplicit
            && (!_simulationExplicit || ReferenceEquals(_simulation, o._simulation))
            && _revealDuration == o._revealDuration
            && _undoDuration == o._undoDuration
            && _isLoading == o._isLoading
            && _narrowWidth == o._narrowWidth
            && ReferenceEquals(_labels, o._labels)
            && _motionLevelOverride == o._motionLevelOverride
            && Equals(OnKeySaved, o.OnKeySaved)
            && Equals(OnKeySavedDetail, o.OnKeySavedDetail)
            && Equals(OnKeyRemoved, o.OnKeyRemoved)
            && Equals(OnKeyCopied, o.OnKeyCopied)
            && Equals(OnKeysChanged, o.OnKeysChanged)
            && Equals(OnReady, o.OnReady)
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && EqualityComparer<AttributeDictionary?>.Default.Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (ProviderKeys)other;
        _example = o._example;
        Title = o._title;
        Description = o._description;
        Footer = o._footer;
        Providers = o._providers;
        if (o._keysPropSet)
        {
            Keys = o._keysProp;
        }
        else if (_keysPropSet)
        {
            _keysPropSet = false;
            _keysProp = null;
        }
        TestKey = o._testKey;
        if (o._simulationExplicit)
        {
            Simulation = o._simulation;
        }
        else if (_simulationExplicit)
        {
            _simulationExplicit = false;
            _simulation = null;
        }
        RevealDuration = o._revealDuration;
        UndoDuration = o._undoDuration;
        IsLoading = o._isLoading;
        NarrowWidth = o._narrowWidth;
        if (!ReferenceEquals(_labels, o._labels))
        {
            _labels = o._labels;
            if (IsMounted) RefreshAllRows(instant: true);
        }
        MotionLevelOverride = o._motionLevelOverride;
        OnKeySaved = o.OnKeySaved;
        OnKeySavedDetail = o.OnKeySavedDetail;
        OnKeyRemoved = o.OnKeyRemoved;
        OnKeyCopied = o.OnKeyCopied;
        OnKeysChanged = o.OnKeysChanged;
        OnReady = o.OnReady;
        Class = o.Class;
        Rest = o.Rest;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Card heading; null or empty hides it.</summary>
    public string? Title
    {
        get => _title;
        set
        {
            if (string.Equals(_title, value, StringComparison.Ordinal)) return;
            _title = value;
            if (IsMounted) SyncChrome();
        }
    }

    /// <summary>Subtitle text under the heading; null or empty hides it.</summary>
    public string? Description
    {
        get => _description;
        set
        {
            if (string.Equals(_description, value, StringComparison.Ordinal)) return;
            _description = value;
            if (IsMounted) SyncChrome();
        }
    }

    /// <summary>Quiet encryption note under the list; null or empty hides it.</summary>
    public string? Footer
    {
        get => _footer;
        set
        {
            if (string.Equals(_footer, value, StringComparison.Ordinal)) return;
            _footer = value;
            if (IsMounted) SyncChrome();
        }
    }

    /// <summary>Provider catalog; defaults to OpenAI, Anthropic, Google AI, Groq.</summary>
    public IReadOnlyList<ProviderKeyProvider>? Providers
    {
        get => _providers;
        set
        {
            if (ReferenceEquals(_providers, value)) return;
            _providers = value;
            if (IsMounted)
            {
                bool structuralChange = HasProviderStructureChanged();
                if (structuralChange)
                {
                    SyncRowsFromProviders();
                    Invalidate();
                }
                else
                {
                    SyncProviderMetadataInPlace();
                }
            }
        }
    }

    /// <summary>Initial or controlled stored keys; defaults to sample connected/invalid/unset rows when omitted.</summary>
    public IReadOnlyList<ProviderKey>? Keys
    {
        get => _keysProp;
        set
        {
            _keysProp = value;
            _keysPropSet = true;
            if (_seeded)
            {
                LoadKeysIntoMap(value);
                if (IsMounted)
                {
                    ApplyKeysToRows(instant: false);
                }
            }
        }
    }

    /// <summary>
    /// Tests a key and returns whether the provider accepted it. Null uses <see cref="Simulation"/>;
    /// when <see cref="Simulation"/> is explicitly set to null as well, every test fails with <see cref="ProviderKeysLabels.NoKeyTest"/>.
    /// </summary>
    public Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>? TestKey
    {
        get => _testKey;
        set => _testKey = value;
    }

    /// <summary>
    /// Simulated key tests while <see cref="TestKey"/> is null. Defaults to a built-in <see cref="ProviderKeysSimulation"/>
    /// unless explicitly assigned (set explicitly to <c>null</c> to require <see cref="TestKey"/>).
    /// </summary>
    public ProviderKeysSimulation? Simulation
    {
        get => _simulationExplicit ? _simulation : (_defaultSimulation ??= new ProviderKeysSimulation());
        set
        {
            _simulation = value;
            _simulationExplicit = true;
        }
    }

    /// <summary>How long a revealed key stays visible before masking itself again (default 5 seconds).</summary>
    public TimeSpan RevealDuration
    {
        get => _revealDuration;
        set => _revealDuration = value > TimeSpan.Zero ? value : TimeSpan.FromSeconds(5);
    }

    /// <summary>How long Undo stays after a removal before <see cref="OnKeyRemoved"/> is invoked (default 5 seconds).</summary>
    public TimeSpan UndoDuration
    {
        get => _undoDuration;
        set => _undoDuration = value > TimeSpan.Zero ? value : TimeSpan.FromSeconds(5);
    }

    /// <summary>Shows placeholder skeleton rows with real row geometry while keys load.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value) return;
            _isLoading = value;
            if (IsMounted)
            {
                if (_isLoading)
                {
                    foreach (var row in _rows)
                    {
                        HideReveal(row, announce: false);
                        CloseForm(row);
                    }
                }
                RefreshAllRows(instant: false);
                EnsureTimerState();
            }
        }
    }

    /// <summary>Card width below which rows and form stack (default 560 px).</summary>
    public double NarrowWidth
    {
        get => _narrowWidth;
        set => _narrowWidth = value > 0 ? value : ProviderKeysTokens.NarrowBreakpoint;
    }

    /// <summary>Every word the card shows or announces.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ProviderKeysLabels Labels
    {
        get => _labels ?? ProviderKeysLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_labels, value)) return;
            _labels = value;
            if (IsMounted) RefreshAllRows(instant: true);
        }
    }

    private ProviderKeysLabels EffectiveLabels =>
        _labels ?? ProviderKeysLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager.Current"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                RefreshAllRows(instant: false);
                EnsureTimerState();
            }
        }
    }

    /// <summary>Invoked when a key is added, rotated, or retested and connected (backward-compatible callback).</summary>
    public Action<ProviderKey>? OnKeySaved { get; set; }

    /// <summary>Invoked when a new or rotated key passed its test with mode detail (1:1 TKCode.Arc).</summary>
    public Action<ProviderKeySavedEventArgs>? OnKeySavedDetail { get; set; }

    /// <summary>Invoked when a removal's undo window closes and sticks (or immediately when UndoDuration is zero).</summary>
    public Action<string>? OnKeyRemoved { get; set; }

    /// <summary>Invoked when a key is copied to the clipboard.</summary>
    public Action<string>? OnKeyCopied { get; set; }

    /// <summary>Invoked on every change to the keys list (Added, Rotated, Removed, Restored, Retested).</summary>
    public Action<ProviderKeysChangedEventArgs>? OnKeysChanged { get; set; }

    /// <summary>Optional mount callback exposing the live component instance for inspection/testing.</summary>
    public Action<ProviderKeys>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Internal inspection hooks (for fidelity tests)

    internal Func<DateTimeOffset> Now { get; set; } = static () => DateTimeOffset.Now;
    internal TimeSpan ConnectedHold { get; set; } = TimeSpan.FromSeconds(ProviderKeysTokens.ConnectedHoldSeconds);
    internal int BuildCount => _buildCount;
    internal bool HasActiveTimer => _timer is not null;
    internal IReadOnlyList<RowState> Rows => _rows;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> Announcements => _announcements;
    internal bool IsNarrow => _isNarrow;

    internal RowState? RowOf(string providerId)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (string.Equals(_rows[i].Provider.Id, providerId, StringComparison.OrdinalIgnoreCase))
            {
                return _rows[i];
            }
        }
        return null;
    }

    internal IReadOnlyList<ProviderKey> SnapshotKeys()
    {
        var list = new List<ProviderKey>(_rows.Count);
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_keys.TryGetValue(_rows[i].Provider.Id, out var k) && k.Status != ProviderKeyStatus.Unset)
            {
                list.Add(k);
            }
        }
        return list;
    }

    internal void SetNarrowForTest(bool narrow)
    {
        if (_isNarrow == narrow) return;
        _isNarrow = narrow;
        if (IsMounted)
        {
            RefreshAllRows(instant: true);
        }
    }

    internal void RefreshTimes()
    {
        if (IsMounted) RefreshAllRows(instant: false);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        SyncChrome();
        RefreshAllRows(instant: true);
        EnsureTimerState();

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        StopTimer();

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.RetestCts?.Cancel();
            row.RetestCts = null;
            row.IsRetesting = false;
            row.RetestSimActive = false;

            row.FormCts?.Cancel();
            row.FormCts = null;
            row.FormSimActive = false;
            row.ConnectedHoldActive = false;
            if (row.FormPhase is ProviderKeysFormPhase.Testing or ProviderKeysFormPhase.Connected)
            {
                row.FormPhase = ProviderKeysFormPhase.Editing;
            }

            row.IsRevealed = false;
            row.RevealRemaining = 0;

            if (row.PendingRemoval is not null)
            {
                row.PendingRemoval = null;
                row.UndoRemaining = 0;
                OnKeyRemoved?.Invoke(row.Provider.Id);
            }
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        _icons.Clear();
        InvalidateAllSurfaces();
        EnsureTimerState();
    }

    private ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private IReadOnlyList<ProviderKeyProvider> EffectiveProviders =>
        _providers is not null ? _providers : ProviderKeysPresets.DefaultProviders;

    private ProviderKeysSimulation? EffectiveSimulation =>
        _simulationExplicit ? _simulation : (_defaultSimulation ??= new ProviderKeysSimulation());

    private void EnsureSeeded()
    {
        if (_seeded) return;
        _seeded = true;
        var initialKeys = _keysPropSet ? _keysProp : ProviderKeysPresets.DefaultKeys;
        LoadKeysIntoMap(initialKeys);
        SyncRowsFromProviders();
    }

    private void LoadKeysIntoMap(IReadOnlyList<ProviderKey>? source)
    {
        _keys.Clear();
        if (source is null) return;
        for (int i = 0; i < source.Count; i++)
        {
            var k = source[i];
            if (k is not null && !string.IsNullOrEmpty(k.Provider))
            {
                _keys[k.Provider] = k;
            }
        }
    }

    private bool HasProviderStructureChanged()
    {
        var providers = EffectiveProviders;
        if (providers.Count != _rows.Count) return true;
        for (int i = 0; i < providers.Count; i++)
        {
            if (!string.Equals(providers[i].Id, _rows[i].Provider.Id, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private void SyncProviderMetadataInPlace()
    {
        var providers = EffectiveProviders;
        for (int i = 0; i < _rows.Count && i < providers.Count; i++)
        {
            _rows[i].Provider = providers[i];
        }
        RefreshAllRows(instant: true);
    }

    private void SyncRowsFromProviders()
    {
        _rows.Clear();
        var providers = EffectiveProviders;
        for (int i = 0; i < providers.Count; i++)
        {
            var p = providers[i];
            var key = LookupKey(p.Id);
            var row = new RowState
            {
                Provider = p,
                Key = key,
                InfoEngine = new ProviderKeysRowInfoEngine(_icons, p),
                StatusEngine = new ProviderKeysStatusEngine(_icons),
                RevealIconEngine = new ProviderKeysActionIconEngine(_icons, ArcIcons.Eye),
                CopyIconEngine = new ProviderKeysActionIconEngine(_icons, ArcIcons.Copy),
                RotateIconEngine = new ProviderKeysActionIconEngine(_icons, ArcIcons.RotateCw),
                RemoveIconEngine = new ProviderKeysActionIconEngine(_icons, ArcIcons.Trash2),
                UndoEngine = new ProviderKeysUndoEngine(),
                SaveBtnEngine = new ProviderKeysSaveButtonEngine(),
                HelperEngine = new ProviderKeysHelperEngine(_icons),
            };
            row.DrawerSpring.Snap(0.0);
            WireRowDelegates(row);
            _rows.Add(row);
        }
    }

    private void WireRowDelegates(RowState row)
    {
        row.MeasureInfo = ctx => row.InfoEngine.Measure(ctx.AvailableWidth);
        row.PaintInfo = ctx => row.InfoEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureStatus = ctx => row.StatusEngine.Measure(ctx.AvailableWidth);
        row.PaintStatus = ctx => row.StatusEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
        row.PaintMeta = ctx => row.StatusEngine.PaintMeta(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureReveal = _ => row.RevealIconEngine.Measure();
        row.PaintReveal = ctx => row.RevealIconEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureCopy = _ => row.CopyIconEngine.Measure();
        row.PaintCopy = ctx => row.CopyIconEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureRotate = _ => row.RotateIconEngine.Measure();
        row.PaintRotate = ctx => row.RotateIconEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureRemove = _ => row.RemoveIconEngine.Measure();
        row.PaintRemove = ctx => row.RemoveIconEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureUndo = _ => row.UndoEngine.Measure();
        row.PaintUndo = ctx => row.UndoEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);

        row.MeasureSave = _ => row.SaveBtnEngine.Measure();
        row.PaintSave = ctx => row.SaveBtnEngine.Paint(ctx, ArcThemeManager.PeekTokens(), _example ? _icons : null);

        row.MeasureHelper = ctx => row.HelperEngine.Measure(ctx.AvailableWidth);
        row.PaintHelper = ctx => row.HelperEngine.Paint(ctx, ArcThemeManager.PeekTokens(), EffectiveMotionLevel);
    }

    private ProviderKey? LookupKey(string providerId)
    {
        if (_keys.TryGetValue(providerId, out var stored) && stored.Status != ProviderKeyStatus.Unset)
        {
            return stored;
        }
        return null;
    }

    private void ApplyKeysToRows(bool instant)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            var next = LookupKey(row.Provider.Id);
            bool lostValue = row.IsRevealed && string.IsNullOrEmpty(next?.Value);
            row.Key = next;
            if (next is null || lostValue)
            {
                HideReveal(row, announce: false);
            }
            if (next is null && row.FormPhase != ProviderKeysFormPhase.Closed && row.FormMode == ProviderKeySaveMode.Rotate)
            {
                CloseForm(row);
            }
            RefreshRow(row, instant);
        }
        EnsureTimerState();
    }

    // ------------------------------------------------------------------ Interactions (100% imperative, 0 Build calls)

    internal void ToggleReveal(RowState row)
    {
        if (_isLoading || row.Key is null || string.IsNullOrEmpty(row.Key.Value))
        {
            return;
        }
        if (row.IsRevealed)
        {
            HideReveal(row, announce: true);
            return;
        }
        RevealRow(row);
    }

    internal void RevealRow(RowState row)
    {
        if (_isLoading || row.Key is null || string.IsNullOrEmpty(row.Key.Value) || row.IsRevealed)
        {
            return;
        }
        row.IsRevealed = true;
        row.RevealTotal = Math.Max(0.1, _revealDuration.TotalSeconds);
        row.RevealRemaining = row.RevealTotal;
        Announce(EffectiveLabels.RevealedAnnouncement(row.Provider.Name, (int)Math.Round(row.RevealTotal)), simulated: false);
        RefreshRow(row, instant: false);
        EnsureTimerState();
    }

    internal void HideReveal(RowState row, bool announce)
    {
        if (!row.IsRevealed) return;
        row.IsRevealed = false;
        row.RevealRemaining = 0;
        if (announce)
        {
            Announce(EffectiveLabels.HiddenAnnouncement(row.Provider.Name), simulated: false);
        }
        RefreshRow(row, instant: false);
        EnsureTimerState();
    }

    internal void CopyRowKey(RowState row)
    {
        if (_isLoading || row.Key is null || string.IsNullOrEmpty(row.Key.Value))
        {
            return;
        }
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(row.Key.Value);
        }
        row.CopyFeedbackRemaining = ProviderKeysTokens.CopyFeedbackDuration;
        OnKeyCopied?.Invoke(row.Provider.Id);
        Announce(EffectiveLabels.CopiedAnnouncement(row.Provider.Name), simulated: false);
        RefreshRow(row, instant: false);
        EnsureTimerState();
    }

    internal void RemoveRowKey(RowState row)
    {
        if (_isLoading || row.Key is not { } existing)
        {
            return;
        }
        CommitPendingRemoval(row);
        HideReveal(row, announce: false);
        CloseForm(row);
        CancelRetest(row);

        row.PendingRemoval = existing;
        row.Key = null;
        _keys[row.Provider.Id] = new ProviderKey(row.Provider.Id, ProviderKeyStatus.Unset);
        row.UndoTotal = Math.Max(0.0, _undoDuration.TotalSeconds);
        row.UndoRemaining = row.UndoTotal;

        EmitKeysChanged(row.Provider.Id, ProviderKeysChange.Removed);
        Announce(EffectiveLabels.RemovedAnnouncement(row.Provider.Name, (int)Math.Round(row.UndoTotal)), simulated: false);

        if (row.UndoTotal <= 0.001)
        {
            CommitPendingRemoval(row);
        }
        else
        {
            RefreshRow(row, instant: false);
            row.UndoBtnRef.Current?.Focus();
            EnsureTimerState();
        }
    }

    internal void UndoRowRemoval(RowState row)
    {
        if (row.PendingRemoval is not { } removed)
        {
            return;
        }
        row.PendingRemoval = null;
        row.UndoRemaining = 0;
        row.Key = removed;
        _keys[row.Provider.Id] = removed;
        EmitKeysChanged(row.Provider.Id, ProviderKeysChange.Restored);
        Announce(EffectiveLabels.RestoredAnnouncement(row.Provider.Name), simulated: false);
        RefreshRow(row, instant: false);
        row.RemoveBtnRef.Current?.Focus();
        EnsureTimerState();
    }

    internal void CommitPendingRemoval(RowState row)
    {
        if (row.PendingRemoval is null) return;
        row.PendingRemoval = null;
        row.UndoRemaining = 0;
        RefreshRow(row, instant: false);
        OnKeyRemoved?.Invoke(row.Provider.Id);
        EnsureTimerState();
    }

    internal void ToggleForm(RowState row, ProviderKeySaveMode mode)
    {
        if (_isLoading) return;
        if (row.FormPhase != ProviderKeysFormPhase.Closed && row.FormMode == mode)
        {
            CloseForm(row);
        }
        else
        {
            OpenForm(row, mode);
        }
    }

    internal void OpenForm(RowState row, ProviderKeySaveMode mode, Ref<Element>? trigger = null)
    {
        if (_isLoading) return;
        if (_example)
            foreach (var other in _rows)
                if (!ReferenceEquals(other, row)) CloseForm(other);
        CancelFormWork(row);
        row.FormTrigger = trigger ?? (mode == ProviderKeySaveMode.Add ? row.AddBtnRef : row.RotateBtnRef);
        row.FormMode = mode;
        row.FormPhase = ProviderKeysFormPhase.Editing;
        row.DraftKey = string.Empty;
        row.FormError = null;
        row.FormDetail = null;
        row.FormErrorIsRejection = false;
        row.ErrorFor = null;
        row.DrawerSpring.SetTarget(1.0, EffectiveMotionLevel);

        row.EditorRevision.Value = row.EditorRevision.Peek() + 1;
        RefreshRow(row, instant: false);
        row.InputRef.Current?.Focus();
        EnsureTimerState();
    }

    private void CancelEditing(RowState row)
    {
        CloseForm(row);
        row.FormTrigger?.Current?.Focus();
    }

    internal void CloseForm(RowState row)
    {
        if (row.FormPhase == ProviderKeysFormPhase.Closed) return;
        CancelFormWork(row);
        row.FormPhase = ProviderKeysFormPhase.Closed;
        row.DrawerSpring.SetTarget(0.0, EffectiveMotionLevel);
        RefreshRow(row, instant: false);
        EnsureTimerState();
    }

    internal void HandleDraftInput(RowState row, string value)
    {
        if (row.FormPhase != ProviderKeysFormPhase.Editing) return;
        row.DraftKey = value ?? string.Empty;
        if (row.FormError is not null && string.Equals(row.DraftKey.Trim(), row.ErrorFor, StringComparison.Ordinal))
        {
            return;
        }
        row.FormError = null;
        row.FormErrorIsRejection = false;
        RefreshForm(row, instant: false);
        EnsureTimerState();
    }

    internal void RetestRow(RowState row)
    {
        if (_isLoading || row.Key is not { } existing || row.IsRetesting || row.PendingRemoval is not null)
        {
            return;
        }
        CancelRetest(row);
        row.IsRetesting = true;
        var cts = row.RetestCts = new CancellationTokenSource();
        RefreshRow(row, instant: false);
        EnsureTimerState();

        if (_testKey is { } tester)
        {
            _ = RunExternalRetestAsync(row, existing, tester, cts);
            return;
        }

        if (EffectiveSimulation is { } sim)
        {
            double delaySec = Math.Max(0.0, sim.Delay.TotalSeconds);
            if (delaySec <= 0.001 || Root?.Clock is null)
            {
                CompleteRetest(row, existing, sim.EvaluateImmediate(existing, null), cts);
            }
            else
            {
                row.RetestSimActive = true;
                row.RetestSimRemaining = delaySec;
                EnsureTimerState();
            }
            return;
        }

        CompleteRetest(row, existing, ProviderKeyTestResult.Fail(EffectiveLabels.NoKeyTest), cts);
    }

    private async Task RunExternalRetestAsync(
        RowState row,
        ProviderKey existing,
        Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>> tester,
        CancellationTokenSource cts)
    {
        ProviderKeyTestResult result;
        try
        {
            result = await tester(new ProviderKeyTestRequest(row.Provider.Id, null, cts.Token));
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            result = ProviderKeyTestResult.Fail(string.IsNullOrEmpty(ex.Message) ? EffectiveLabels.UnknownError : ex.Message);
        }

        if (IsMounted)
        {
            CompleteRetest(row, existing, result, cts);
        }
    }

    private void CompleteRetest(RowState row, ProviderKey existing, ProviderKeyTestResult result, CancellationTokenSource cts)
    {
        if (ReferenceEquals(row.RetestCts, cts))
        {
            row.RetestCts = null;
            row.IsRetesting = false;
            row.RetestSimActive = false;
        }
        if (cts.IsCancellationRequested || !ReferenceEquals(row.Key, existing))
        {
            RefreshRow(row, instant: false);
            EnsureTimerState();
            return;
        }

        string err = ErrorOf(result);
        var updated = existing with
        {
            Status = result.IsOk ? ProviderKeyStatus.Connected : ProviderKeyStatus.Invalid,
            Error = result.IsOk ? null : err,
            CheckedAt = Now(),
            LastUsed = result.IsOk ? EffectiveLabels.LastUsed(TimeSpan.Zero) : existing.LastUsed,
            LastUsedAt = result.IsOk ? Now() : existing.LastUsedAt,
        };
        row.Key = updated;
        _keys[row.Provider.Id] = updated;
        EmitKeysChanged(row.Provider.Id, ProviderKeysChange.Retested);
        if (result.IsOk)
        {
            OnKeySaved?.Invoke(updated);
        }
        Announce(
            result.IsOk
                ? EffectiveLabels.PassedAnnouncement(row.Provider.Name)
                : EffectiveLabels.FailedAnnouncement(row.Provider.Name, err),
            simulated: true);
        RefreshRow(row, instant: false);
        EnsureTimerState();
    }

    internal void SubmitForm(RowState row)
    {
        if (row.FormPhase != ProviderKeysFormPhase.Editing) return;
        string trimmed = row.DraftKey.Trim();
        var fmt = row.Provider.CheckFormat(trimmed);
        if (fmt != ProviderKeyFormat.Valid)
        {
            row.FormError = fmt switch
            {
                ProviderKeyFormat.Empty => EffectiveLabels.FormHint(row.Provider.Name, row.Provider.KeyPrefix),
                ProviderKeyFormat.TooShort => EffectiveLabels.TooShort,
                ProviderKeyFormat.WrongPrefix => EffectiveLabels.WrongPrefix(row.Provider.Name, row.Provider.KeyPrefix),
                ProviderKeyFormat.BadCharacters => EffectiveLabels.BadCharacters,
                _ => EffectiveLabels.FormHint(row.Provider.Name, row.Provider.KeyPrefix),
            };
            row.FormErrorIsRejection = false;
            row.ErrorFor = trimmed;
            RefreshForm(row, instant: false);
            Announce(row.FormError, simulated: false);
            EnsureTimerState();
            return;
        }

        CancelFormWork(row);
        var cts = row.FormCts = new CancellationTokenSource();
        row.FormPhase = ProviderKeysFormPhase.Testing;
        row.FormError = null;
        row.FormErrorIsRejection = false;
        row.PendingSavedKey = trimmed;
        RefreshForm(row, instant: false);
        EnsureTimerState();

        if (_testKey is { } tester)
        {
            _ = RunExternalFormTestAsync(row, trimmed, tester, cts);
            return;
        }

        if (EffectiveSimulation is { } sim)
        {
            double delaySec = Math.Max(0.0, sim.Delay.TotalSeconds);
            if (delaySec <= 0.001 || Root?.Clock is null)
            {
                HandleFormTestResult(row, trimmed, sim.EvaluateImmediate(row.Key, trimmed), cts);
            }
            else
            {
                row.FormSimActive = true;
                row.FormSimRemaining = delaySec;
                EnsureTimerState();
            }
            return;
        }

        HandleFormTestResult(row, trimmed, ProviderKeyTestResult.Fail(EffectiveLabels.NoKeyTest), cts);
    }

    private async Task RunExternalFormTestAsync(
        RowState row,
        string trimmed,
        Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>> tester,
        CancellationTokenSource cts)
    {
        ProviderKeyTestResult result;
        try
        {
            result = await tester(new ProviderKeyTestRequest(row.Provider.Id, trimmed, cts.Token));
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            result = ProviderKeyTestResult.Fail(string.IsNullOrEmpty(ex.Message) ? EffectiveLabels.UnknownError : ex.Message);
        }

        if (IsMounted)
        {
            HandleFormTestResult(row, trimmed, result, cts);
        }
    }

    private void HandleFormTestResult(RowState row, string trimmed, ProviderKeyTestResult result, CancellationTokenSource cts)
    {
        if (cts.IsCancellationRequested || row.FormPhase != ProviderKeysFormPhase.Testing)
        {
            return;
        }
        row.FormSimActive = false;

        if (!result.IsOk)
        {
            string err = ErrorOf(result);
            row.FormPhase = ProviderKeysFormPhase.Editing;
            row.FormError = EffectiveLabels.RejectedDetail(err);
            row.FormErrorIsRejection = true;
            row.ErrorFor = trimmed;
            row.FormCts = null;
            RefreshForm(row, instant: false);
            Announce(EffectiveLabels.FailedAnnouncement(row.Provider.Name, err), simulated: true);
            EnsureTimerState();
            return;
        }

        row.FormPhase = ProviderKeysFormPhase.Connected;
        row.FormDetail = result.Detail ?? (_example && _testKey is null && row.Provider.Id == "xai"
            ? "Grok 4.7 answered in 379 ms" : null);
        row.PendingSavedKey = trimmed;
        RefreshForm(row, instant: false);

        double holdSec = Math.Max(0.0, ConnectedHold.TotalSeconds);
        if (holdSec <= 0.001 || Root?.Clock is null)
        {
            FinalizeFormSave(row);
        }
        else
        {
            row.ConnectedHoldActive = true;
            row.ConnectedHoldRemaining = holdSec;
            EnsureTimerState();
        }
    }

    private void FinalizeFormSave(RowState row)
    {
        if (row.FormPhase != ProviderKeysFormPhase.Connected) return;
        string trimmed = row.PendingSavedKey ?? row.DraftKey.Trim();
        var mode = row.FormMode;
        string last4 = trimmed.Length >= 4 ? trimmed.Substring(trimmed.Length - 4) : trimmed;
        var now = Now();
        var saved = new ProviderKey(
            row.Provider.Id,
            ProviderKeyStatus.Connected,
            trimmed,
            last4,
            _example ? "Not used yet" : EffectiveLabels.LastUsed(TimeSpan.Zero),
            null)
        {
            LastUsedAt = _example ? null : now,
            CheckedAt = now,
        };

        row.FormCts = null;
        row.ConnectedHoldActive = false;
        row.PendingSavedKey = null;
        row.FormPhase = ProviderKeysFormPhase.Closed;
        row.DraftKey = string.Empty;
        row.EditorRevision.Value = row.EditorRevision.Peek() + 1;
        row.DrawerSpring.SetTarget(0.0, EffectiveMotionLevel);

        row.Key = saved;
        _keys[row.Provider.Id] = saved;

        EmitKeysChanged(row.Provider.Id, mode == ProviderKeySaveMode.Add ? ProviderKeysChange.Added : ProviderKeysChange.Rotated);
        OnKeySaved?.Invoke(saved);
        OnKeySavedDetail?.Invoke(new ProviderKeySavedEventArgs(row.Provider.Id, trimmed, mode));
        Announce(EffectiveLabels.SavedAnnouncement(row.Provider.Name, mode), simulated: true);
        RefreshRow(row, instant: false);
        EnsureTimerState();
    }

    private void CancelRetest(RowState row)
    {
        row.RetestCts?.Cancel();
        row.RetestCts = null;
        row.IsRetesting = false;
        row.RetestSimActive = false;
        row.RetestSimRemaining = 0;
    }

    private void CancelFormWork(RowState row)
    {
        row.FormCts?.Cancel();
        row.FormCts = null;
        row.FormSimActive = false;
        row.FormSimRemaining = 0;
        row.ConnectedHoldActive = false;
        row.ConnectedHoldRemaining = 0;
    }

    private string ErrorOf(ProviderKeyTestResult result) =>
        string.IsNullOrEmpty(result.Error) ? EffectiveLabels.UnknownError : result.Error!;

    private void EmitKeysChanged(string providerId, ProviderKeysChange change)
    {
        OnKeysChanged?.Invoke(new ProviderKeysChangedEventArgs(SnapshotKeys(), providerId, change));
    }

    private void Announce(string? text, bool simulated)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (simulated && _testKey is null && EffectiveSimulation is not null)
        {
            text = text + ". " + EffectiveLabels.Simulated;
        }
        _lastAnnouncement = text;
        _announcements.Add(text);
        if (_announcements.Count > 32)
        {
            _announcements.RemoveAt(0);
        }
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ------------------------------------------------------------------ Imperative DOM & Surface Synchronization

    private void SyncChrome()
    {
        bool hasTitle = !string.IsNullOrEmpty(_title);
        bool hasDesc = !string.IsNullOrEmpty(_description);
        _headerRef.Current?.SetStyleOverride("display", hasTitle || hasDesc ? "flex" : "none");
        _titleTextRef.Current?.SetStyleOverride("display", hasTitle ? "block" : "none");
        _descTextRef.Current?.SetStyleOverride("display", hasDesc ? "block" : "none");
        _footerRef.Current?.SetStyleOverride("display", !string.IsNullOrEmpty(_footer) ? "flex" : "none");
        if (hasTitle)
        {
            _rootRef.Current?.SetAttributeOverride("aria-label", _title!);
        }
    }

    private void RefreshAllRows(bool instant)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            RefreshRow(_rows[i], instant);
        }
    }

    private void RefreshRow(RowState row, bool instant)
    {
        var motion = EffectiveMotionLevel;
        var key = row.Key;
        bool hasKey = key is not null && !_isLoading;
        bool hasValue = hasKey && !string.IsNullOrEmpty(key!.Value);
        bool hasPending = row.PendingRemoval is not null && !_isLoading;

        // 1. Key line text
        string keyText;
        bool keyMono = false;
        bool keyStrong = false;
        if (_isLoading)
        {
            keyText = string.Empty;
        }
        else if (_example && key is null)
        {
            keyText = "Get one at " + ConsoleName(row);
        }
        else if (hasPending)
        {
            keyText = EffectiveLabels.KeyRemoved;
        }
        else if (key is null)
        {
            keyText = EffectiveLabels.NoKey;
        }
        else if (row.IsRevealed && !string.IsNullOrEmpty(key.Value))
        {
            keyText = key.Value!;
            keyMono = true;
            keyStrong = true;
        }
        else
        {
            keyText = ProviderKey.Mask(key, row.Provider);
            keyMono = true;
        }
        RefreshAddButton();
        row.InfoEngine.Example = row.StatusEngine.Example = _example;
        row.StatusEngine.SeparateMeta = _example && _isNarrow;
        row.ShownKey = keyText;
        row.InfoEngine.Update(row.Provider, keyText, keyMono, keyStrong, _isLoading, motion, instant);
        InvalidateSurface(row.InfoSurfaceRef);

        // 2. Status + Meta
        var (statusKind, statusText) = ResolveStatus(row);
        string metaText = _isLoading ? string.Empty : ResolveMeta(row);
        row.ShownStatus = statusText;
        row.ShownMeta = metaText;
        row.StatusEngine.Update(statusKind, statusText, metaText, _isLoading, motion, instant);
        InvalidateSurface(row.StatusSurfaceRef);
        InvalidateSurface(row.MetaSurfaceRef);

        bool retestable = hasKey && !row.IsRetesting && !hasPending;
        row.StatusBtnRef.SetTabStop(retestable);
        if (row.StatusBtnRef.Current is { } statusBtn)
        {
            statusBtn.SetStyleOverride("cursor", retestable ? "pointer" : "default");
            statusBtn.SetAttributeOverride("aria-disabled", retestable ? "false" : "true");
            statusBtn.SetAttributeOverride("aria-label", key is null
                ? row.Provider.Name + ": " + statusText
                : EffectiveLabels.RetestName(row.Provider.Name, statusText, key.Status == ProviderKeyStatus.Invalid ? key.Error : null));
        }

        // 3. Actions visibility & states
        row.KeyActionsRef.Current?.SetStyleOverride("display", hasKey ? "flex" : "none");
        row.AddBtnRef.Current?.SetStyleOverride("display", !hasKey && !hasPending && !_isLoading ? "inline-flex" : "none");
        row.UndoBtnRef.Current?.SetStyleOverride("display", hasPending ? "inline-flex" : "none");

        // Reveal icon + countdown ring
        double revealFrac = row.IsRevealed && row.RevealTotal > 0 ? row.RevealRemaining / row.RevealTotal : 0.0;
        row.RevealIconEngine.SetIcon(row.IsRevealed ? ArcIcons.EyeOff : ArcIcons.Eye, motion, instant);
        row.RevealIconEngine.SetState(isActiveTint: row.IsRevealed, isDangerHover: false, isDisabled: !hasValue, showRing: row.IsRevealed, ringFraction: revealFrac);
        InvalidateSurface(row.RevealSurfaceRef);
        if (row.RevealBtnRef.Current is { } revBtn)
        {
            revBtn.SetAttributeOverride("aria-pressed", row.IsRevealed ? "true" : "false");
            revBtn.SetAttributeOverride("aria-disabled", hasValue ? "false" : "true");
            revBtn.SetAttributeOverride("aria-label", _example
                ? row.IsRevealed ? $"Hide the {row.Provider.Name} key" : $"{EffectiveLabels.RevealName(row.Provider.Name)} for {_revealDuration.TotalSeconds:0} seconds"
                : EffectiveLabels.RevealName(row.Provider.Name));
            revBtn.SetStyleOverride("cursor", hasValue ? "pointer" : "not-allowed");
        }

        // Copy icon
        bool isCopied = row.CopyFeedbackRemaining > 0.001;
        row.CopyIconEngine.SetIcon(isCopied ? ArcIcons.CopyCheck : ArcIcons.Copy, motion, instant);
        row.CopyIconEngine.SetState(isActiveTint: isCopied, isDangerHover: false, isDisabled: !hasValue);
        InvalidateSurface(row.CopySurfaceRef);
        if (row.CopyBtnRef.Current is { } cpBtn)
        {
            cpBtn.SetAttributeOverride("aria-disabled", hasValue ? "false" : "true");
            cpBtn.SetAttributeOverride("aria-label", EffectiveLabels.CopyName(row.Provider.Name));
            cpBtn.SetStyleOverride("cursor", hasValue ? "pointer" : "not-allowed");
        }

        // Rotate icon
        bool rotateExpanded = row.FormPhase != ProviderKeysFormPhase.Closed && row.FormMode == ProviderKeySaveMode.Rotate;
        row.RotateIconEngine.SetState(isActiveTint: rotateExpanded, isDangerHover: false, isDisabled: false);
        InvalidateSurface(row.RotateSurfaceRef);
        if (row.RotateBtnRef.Current is { } rotBtn)
        {
            rotBtn.SetAttributeOverride("aria-expanded", rotateExpanded ? "true" : "false");
            rotBtn.SetAttributeOverride("aria-label", EffectiveLabels.RotateName(row.Provider.Name));
        }

        // Remove icon
        row.RemoveIconEngine.SetState(isActiveTint: false, isDangerHover: row.RemoveHovered, isDisabled: false);
        InvalidateSurface(row.RemoveSurfaceRef);
        row.RemoveBtnRef.Current?.SetAttributeOverride("aria-label", EffectiveLabels.RemoveName(row.Provider.Name));

        // Add button
        if (row.AddBtnRef.Current is { } addBtn)
        {
            bool addExpanded = row.FormPhase != ProviderKeysFormPhase.Closed && row.FormMode == ProviderKeySaveMode.Add;
            addBtn.SetAttributeOverride("aria-expanded", addExpanded ? "true" : "false");
            addBtn.SetAttributeOverride("aria-label", EffectiveLabels.AddName(row.Provider.Name));
        }

        // Undo button
        double undoFrac = hasPending && row.UndoTotal > 0 ? row.UndoRemaining / row.UndoTotal : 0.0;
        row.UndoEngine.Update(EffectiveLabels.Undo, undoFrac);
        InvalidateSurface(row.UndoSurfaceRef);
        row.UndoBtnRef.Current?.SetAttributeOverride("aria-label", EffectiveLabels.UndoName(row.Provider.Name));

        RefreshForm(row, instant);
        ApplyDrawerStyle(row);
    }

    private void RefreshForm(RowState row, bool instant)
    {
        var motion = EffectiveMotionLevel;
        var phase = row.FormPhase;
        bool busy = phase is ProviderKeysFormPhase.Testing or ProviderKeysFormPhase.Connected;

        string kind;
        string text;
        bool invalid = false;

        switch (phase)
        {
            case ProviderKeysFormPhase.Testing:
                kind = "testing";
                text = EffectiveLabels.TestingConnection;
                break;
            case ProviderKeysFormPhase.Connected:
                kind = "connected";
                text = EffectiveLabels.ConnectedDetail(row.FormDetail);
                break;
            default:
                if (row.FormError is not null)
                {
                    kind = "invalid";
                    text = row.FormError;
                    invalid = true;
                }
                else
                {
                    var fmt = row.Provider.CheckFormat(row.DraftKey);
                    switch (fmt)
                    {
                        case ProviderKeyFormat.Valid:
                            kind = "valid";
                            text = _example ? "Format looks right" : EffectiveLabels.LooksRight;
                            break;
                        case ProviderKeyFormat.WrongPrefix:
                            kind = "invalid";
                            text = EffectiveLabels.WrongPrefix(row.Provider.Name, row.Provider.KeyPrefix);
                            invalid = true;
                            break;
                        case ProviderKeyFormat.BadCharacters:
                            kind = "invalid";
                            text = EffectiveLabels.BadCharacters;
                            invalid = true;
                            break;
                        default:
                            kind = "hint";
                            text = _example ? ExampleHint(row) : EffectiveLabels.FormHint(row.Provider.Name, row.Provider.KeyPrefix);
                            break;
                    }
                }
                break;
        }

        row.ShownHelper = text;
        row.HelperSurfaceRef.Current?.SetAttributeOverride("aria-label", text);
        row.HelperEngine.Example = _example;
        row.HelperEngine.Update(kind, text, motion, instant);
        InvalidateSurface(row.HelperSurfaceRef);

        bool rotating = row.FormMode == ProviderKeySaveMode.Rotate;
        string saveText = !_example ? EffectiveLabels.Save : phase == ProviderKeysFormPhase.Connected
            ? rotating ? "Rotated" : "Saved" : rotating ? "Rotate" : "Save key";
        if (_example && phase == ProviderKeysFormPhase.Testing) saveText = EffectiveLabels.Testing;
        row.SaveBtnEngine.Update(saveText, phase == ProviderKeysFormPhase.Testing, phase == ProviderKeysFormPhase.Connected);
        InvalidateSurface(row.SaveSurfaceRef);

        if (row.InputRef.Current is { } inp)
        {
            inp.SetAttributeOverride("aria-invalid", invalid ? "true" : "false");
            inp.SetAttributeOverride("aria-label", EffectiveLabels.InputLabel(row.Provider.Name));
            inp.SetStyleOverride("border-color", invalid ? "var(--arc-danger)"
                : _example && phase == ProviderKeysFormPhase.Connected ? "var(--arc-success)" : "var(--arc-border)");
            inp.SetStyleOverride("opacity", busy ? "0.7" : "1");
        }

        if (row.SampleRef.Current is { } sampleBtn)
        {
            sampleBtn.SetStyleOverride("opacity", busy ? "0.4" : "1");
            sampleBtn.SetAttributeOverride("aria-disabled", busy ? "true" : "false");
        }

        if (row.SaveBtnRef.Current is { } saveBtn)
        {
            saveBtn.SetAttributeOverride("aria-label", saveText);
            saveBtn.SetAttributeOverride("aria-disabled", busy ? "true" : "false");
            saveBtn.SetStyleOverride("opacity", busy && !_example ? "0.75" : "1");
        }
    }

    private void ApplyDrawerStyle(RowState row)
    {
        if (row.FormDrawerRef.Current is not { } drawer) return;
        double progress = Math.Clamp(row.DrawerSpring.Value, 0.0, 1.0);
        if (progress <= 0.002 && row.FormPhase == ProviderKeysFormPhase.Closed && !row.DrawerSpring.IsAnimating)
        {
            drawer.SetStyleOverride("display", "none");
            drawer.SetStyleOverride("height", "0px");
            drawer.SetStyleOverride("opacity", "0");
            return;
        }

        float targetH = _example ? (_isNarrow ? (_touch ? 150f : 126f) : 106f) : _isNarrow ? ProviderKeysTokens.FormHeightNarrow : ProviderKeysTokens.FormHeightWide;
        float h = (float)(targetH * progress);
        drawer.SetStyleOverride("display", "flex");
        drawer.SetStyleOverride("height", FormattableString.Invariant($"{h:0.##}px"));
        drawer.SetStyleOverride("opacity", FormattableString.Invariant($"{Math.Clamp(progress * 1.25, 0.0, 1.0):0.###}"));
    }

    private (string Kind, string Text) ResolveStatus(RowState row)
    {
        if (row.IsRetesting)
        {
            return ("testing", EffectiveLabels.Testing);
        }
        return row.Key?.Status switch
        {
            ProviderKeyStatus.Connected => ("connected", EffectiveLabels.Connected),
            ProviderKeyStatus.Invalid => ("invalid", EffectiveLabels.Invalid),
            _ => ("unset", EffectiveLabels.NotSet),
        };
    }

    private string ResolveMeta(RowState row)
    {
        var key = row.Key;
        if (key is null) return _example && row.PendingRemoval is not null ? "Removed just now" : string.Empty;
        if (key.Status == ProviderKeyStatus.Invalid)
        {
            if (_example) return key.CheckedAt is not null ? "Rejected just now" : key.LastUsed ?? EffectiveLabels.Rejected;
            return string.IsNullOrEmpty(key.Error) ? EffectiveLabels.Rejected : key.Error!;
        }
        if (key.LastUsedAt is { } usedAt)
        {
            var age = Now() - usedAt;
            return EffectiveLabels.LastUsed(age < TimeSpan.Zero ? TimeSpan.Zero : age);
        }
        if (!string.IsNullOrEmpty(key.LastUsed))
        {
            return key.LastUsed!;
        }
        return EffectiveLabels.NeverUsed;
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
        => (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            InvalidateSurface(row.InfoSurfaceRef);
            InvalidateSurface(row.StatusSurfaceRef);
            InvalidateSurface(row.MetaSurfaceRef);
            InvalidateSurface(row.RevealSurfaceRef);
            InvalidateSurface(row.CopySurfaceRef);
            InvalidateSurface(row.RotateSurfaceRef);
            InvalidateSurface(row.RemoveSurfaceRef);
            InvalidateSurface(row.UndoSurfaceRef);
            InvalidateSurface(row.SaveSurfaceRef);
            InvalidateSurface(row.HelperSurfaceRef);
        }
    }

    // ------------------------------------------------------------------ Single UIClock Frame Loop (zero idle timers)

    // Hiding a skeleton must not extend a key reveal, undo window or pending verification.
    private static bool HasDeadline(RowState row) =>
        row.IsRevealed || row.PendingRemoval is not null || row.CopyFeedbackRemaining > 0.001 ||
        row.RetestSimActive || row.FormSimActive || row.ConnectedHoldActive;

    private bool NeedsFrameLoop()
    {
        var motion = EffectiveMotionLevel;
        if (_isLoading && motion != ArcMotionLevel.Off)
        {
            return true;
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (HasDeadline(row)
                || row.DrawerSpring.IsAnimating
                || row.InfoEngine.IsAnimating(motion)
                || row.StatusEngine.IsAnimating(motion)
                || row.RevealIconEngine.IsAnimating
                || row.CopyIconEngine.IsAnimating
                || row.HelperEngine.IsAnimating(motion)
                || row.SaveBtnEngine.IsAnimating(motion))
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureTimerState()
    {
        if (!IsMounted)
        {
            StopTimer();
            return;
        }
        if (NeedsFrameLoop())
        {
            StartTimer();
        }
        else
        {
            StopTimer();
        }
    }

    private void StartTimer()
    {
        if (_timer is not null) return;
        if (Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasClock = true;
        _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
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

        if (DemoViewport.Enabled && _isLoading && !_rows.Exists(HasDeadline) &&
            (_viewport ??= new(_rootRef, EnsureTimerState)).WaitIfHidden(Root))
            return;

        TimeSpan now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : 0.016;
        _lastClock = now;
        _hasClock = true;
        if (dt < 0.0 || dt > 0.25) dt = 0.016;

        var motion = EffectiveMotionLevel;

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];

            // 1. Reveal countdown
            if (row.IsRevealed)
            {
                row.RevealRemaining -= dt;
                if (row.RevealRemaining <= 0.0)
                {
                    HideReveal(row, announce: true);
                }
                else
                {
                    double frac = row.RevealTotal > 0 ? row.RevealRemaining / row.RevealTotal : 0.0;
                    row.RevealIconEngine.SetState(isActiveTint: true, isDangerHover: false, isDisabled: false, showRing: true, ringFraction: frac);
                    InvalidateSurface(row.RevealSurfaceRef);
                }
            }

            // 2. Undo countdown
            if (row.PendingRemoval is not null)
            {
                row.UndoRemaining -= dt;
                if (row.UndoRemaining <= 0.0)
                {
                    CommitPendingRemoval(row);
                }
                else
                {
                    double frac = row.UndoTotal > 0 ? row.UndoRemaining / row.UndoTotal : 0.0;
                    row.UndoEngine.Update(EffectiveLabels.Undo, frac);
                    InvalidateSurface(row.UndoSurfaceRef);
                }
            }

            // 3. Copy morph feedback countdown
            if (row.CopyFeedbackRemaining > 0.0)
            {
                row.CopyFeedbackRemaining -= dt;
                if (row.CopyFeedbackRemaining <= 0.0)
                {
                    row.CopyFeedbackRemaining = 0.0;
                    row.CopyIconEngine.SetIcon(ArcIcons.Copy, motion, instant: false);
                    row.CopyIconEngine.SetState(isActiveTint: false, isDangerHover: false, isDisabled: string.IsNullOrEmpty(row.Key?.Value));
                    InvalidateSurface(row.CopySurfaceRef);
                }
            }

            // 4. Simulated retest timer
            if (row.RetestSimActive)
            {
                row.RetestSimRemaining -= dt;
                if (row.RetestSimRemaining <= 0.0)
                {
                    row.RetestSimActive = false;
                    if (row.Key is { } existing && row.RetestCts is { } cts && EffectiveSimulation is { } sim)
                    {
                        CompleteRetest(row, existing, sim.EvaluateImmediate(existing, null), cts);
                    }
                }
            }

            // 5. Simulated form verification timer
            if (row.FormSimActive)
            {
                row.FormSimRemaining -= dt;
                if (row.FormSimRemaining <= 0.0)
                {
                    row.FormSimActive = false;
                    if (row.FormCts is { } cts && EffectiveSimulation is { } sim)
                    {
                        string pasted = row.PendingSavedKey ?? row.DraftKey.Trim();
                        HandleFormTestResult(row, pasted, sim.EvaluateImmediate(row.Key, pasted), cts);
                    }
                }
            }

            // 6. Connected 650ms hold timer
            if (row.ConnectedHoldActive)
            {
                row.ConnectedHoldRemaining -= dt;
                if (row.ConnectedHoldRemaining <= 0.0)
                {
                    row.ConnectedHoldActive = false;
                    FinalizeFormSave(row);
                }
            }

            // 7. Spring drawer animation
            if (row.DrawerSpring.IsAnimating)
            {
                row.DrawerSpring.Step(dt, motion);
                ApplyDrawerStyle(row);
            }

            // 8. Surface micro-animations
            if (row.InfoEngine.Step(dt, motion))
            {
                InvalidateSurface(row.InfoSurfaceRef);
            }
            if (row.StatusEngine.Step(dt, motion))
            {
                InvalidateSurface(row.StatusSurfaceRef);
                InvalidateSurface(row.MetaSurfaceRef);
            }
            if (row.RevealIconEngine.Step(dt, motion))
            {
                InvalidateSurface(row.RevealSurfaceRef);
            }
            if (row.CopyIconEngine.Step(dt, motion))
            {
                InvalidateSurface(row.CopySurfaceRef);
            }
            if (row.HelperEngine.Step(dt, motion))
            {
                InvalidateSurface(row.HelperSurfaceRef);
            }
            if (row.SaveBtnEngine.Step(dt, motion))
            {
                InvalidateSurface(row.SaveSurfaceRef);
            }
        }

        if (NeedsFrameLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    // ------------------------------------------------------------------ Build (structural mount once; 0 per-frame rebuilds)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? ProviderKeysLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureSeeded();

        var rowNodes = new NodeList();
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            rowNodes.Add(BuildRowNode(row, isFirst: i == 0));
        }

        var header = _example ? BuildExampleHeader() : new Div
        {
            Ref = _headerRef,
            Class = "flex flex-col gap-0.5 border-b border-border-subtle px-5 pt-[18px] pb-3",
            Children =
            [
                new Div
                {
                    Ref = _titleTextRef,
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.Key, "size-4 shrink-0 text-accent pointer-events-none"),
                        new UIText(_title ?? string.Empty) { Class = "text-[16px] leading-6 font-medium text-foreground" },
                    ],
                },
                new UIText(_description ?? string.Empty)
                {
                    Ref = _descTextRef,
                    Class = "text-[13px] leading-5 text-muted",
                },
            ],
        };

        var footer = new Div
        {
            Ref = _footerRef,
            Class = "flex items-center gap-2 border-t border-border-subtle px-5 pt-3 pb-[14px] text-[12px] text-muted",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Lock, "size-[13px] shrink-0 text-muted pointer-events-none"),
                new UIText(_footer ?? string.Empty) { Class = "text-[12px] leading-4 text-muted" },
            ],
        };
        footer.Attributes["data-slot"] = "arc-provider-keys-footer";

        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                header,
                new Div { Class = "flex flex-col", Children = rowNodes },
                footer,
                announcer,
            ],
        };

        root.Children.Add(new DrawingSurface
        {
            Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
            OnContentBoxChanged = (box, _) =>
            {
                if (box.Width <= 0) return;
                bool narrow = box.Width < _narrowWidth;
                bool touch = _example && box.Width < 553;
                bool tight = _example && box.Width < 336;
                if (_isNarrow == narrow && _touch == touch && _tight == tight) return;
                _isNarrow = narrow;
                _touch = touch;
                _tight = tight;
                Invalidate();
            },
        });
        UseEffect(() =>
        {
            SyncChrome();
            RefreshAllRows(instant: true);
            return null;
        }, _buildCount);

        return ArcSpecialAiParts.Style(
            root,
            "arc-provider-keys",
            _example ? "relative flex w-full max-w-[680px] flex-col overflow-hidden rounded-[24px] border border-border bg-surface" :
            "relative flex w-full max-w-2xl flex-col overflow-hidden rounded-[20px] border border-border bg-surface shadow-resting",
            Class,
            Rest);
    }

    private Node BuildRowNode(RowState row, bool isFirst)
    {
        var infoSurface = new DrawingSurface(row.PaintInfo!)
        {
            Ref = row.InfoSurfaceRef,
            Class = _example ? "min-w-0 flex-1 h-[42px] pointer-events-none" : "min-w-0 flex-1 h-10 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureInfo,
        };
        infoSurface.Attributes["aria-hidden"] = "true";

        var statusSurface = new DrawingSurface(row.PaintStatus!)
        {
            Ref = row.StatusSurfaceRef,
            Class = !_example ? "w-[138px] h-10 pointer-events-none" : _isNarrow
                ? "w-[108px] h-[22px] pointer-events-none" : "w-[132px] h-[42px] pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureStatus,
        };
        statusSurface.Attributes["aria-hidden"] = "true";

        var statusBtn = row.StatusBtnRef.Render("provider-status", row.Key is not null && !_isLoading && !row.IsRetesting && row.PendingRemoval is null, enabled =>
        {
            var inner = new UIButton
            {
                Disabled = !enabled,
                Class = _example && _isNarrow
                    ? "absolute top-0 right-0 inline-flex h-[22px] items-center rounded-pill text-left hover:bg-surface-muted"
                    : _example
                    ? "inline-flex shrink-0 items-center rounded-[10px] text-left transition-colors hover:bg-surface-muted/60"
                    : "inline-flex items-center rounded-[10px] px-1.5 py-0.5 text-left transition-colors hover:bg-surface-muted/60 focus-visible:outline-none",
                OnClick = _ => RetestRow(row),
                Children = [statusSurface],
            };
            inner.Attributes["data-slot"] = "arc-provider-keys-status";
            return inner;
        });

        // Reveal icon button
        var revealSurface = new DrawingSurface(row.PaintReveal!)
        {
            Ref = row.RevealSurfaceRef,
            Class = "size-8 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureReveal,
        };
        revealSurface.Attributes["aria-hidden"] = "true";

        var revealBtn = new UIButton
        {
            Ref = row.RevealBtnRef,
            Class = "inline-flex size-8 items-center justify-center rounded-[10px] hover:bg-surface-muted transition-colors",
            OnClick = _ => ToggleReveal(row),
            Children = [revealSurface],
        };
        revealBtn.Attributes["data-slot"] = "arc-provider-keys-reveal";

        // Copy icon button
        var copySurface = new DrawingSurface(row.PaintCopy!)
        {
            Ref = row.CopySurfaceRef,
            Class = "size-8 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureCopy,
        };
        copySurface.Attributes["aria-hidden"] = "true";

        var copyBtn = new UIButton
        {
            Ref = row.CopyBtnRef,
            Class = "inline-flex size-8 items-center justify-center rounded-[10px] hover:bg-surface-muted transition-colors",
            OnClick = _ => CopyRowKey(row),
            Children = [copySurface],
        };
        copyBtn.Attributes["data-slot"] = "arc-provider-keys-copy";

        // Rotate icon button
        var rotateSurface = new DrawingSurface(row.PaintRotate!)
        {
            Ref = row.RotateSurfaceRef,
            Class = "size-8 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureRotate,
        };
        rotateSurface.Attributes["aria-hidden"] = "true";

        var rotateBtn = new UIButton
        {
            Ref = row.RotateBtnRef,
            Class = "inline-flex size-8 items-center justify-center rounded-[10px] hover:bg-surface-muted transition-colors cursor-pointer",
            OnClick = _ => ToggleForm(row, ProviderKeySaveMode.Rotate),
            Children = [rotateSurface],
        };
        rotateBtn.Attributes["data-slot"] = "arc-provider-keys-rotate";

        // Remove icon button
        var removeSurface = new DrawingSurface(row.PaintRemove!)
        {
            Ref = row.RemoveSurfaceRef,
            Class = "size-8 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureRemove,
        };
        removeSurface.Attributes["aria-hidden"] = "true";

        var removeBtn = new UIButton
        {
            Ref = row.RemoveBtnRef,
            Class = "inline-flex size-8 items-center justify-center rounded-[10px] hover:bg-surface-muted transition-colors cursor-pointer",
            OnPointerEnter = _ =>
            {
                row.RemoveHovered = true;
                row.RemoveIconEngine.SetState(false, true, false);
                InvalidateSurface(row.RemoveSurfaceRef);
            },
            OnPointerLeave = _ =>
            {
                row.RemoveHovered = false;
                row.RemoveIconEngine.SetState(false, false, false);
                InvalidateSurface(row.RemoveSurfaceRef);
            },
            OnClick = _ => RemoveRowKey(row),
            Children = [removeSurface],
        };
        removeBtn.Attributes["data-slot"] = "arc-provider-keys-remove";

        var keyActions = new Div
        {
            Ref = row.KeyActionsRef,
            Style = _example ? _touch ? "width:156px;" : "width:128px;" : null,
            Class = _example ? "flex shrink-0 items-center gap-0.5" : "flex items-center gap-[2px]",
            Children = _example
                ? [
                    new Tooltip { Content = "Reveal key", Children = [revealBtn] },
                    new Tooltip { Content = "Copy key", Children = [copyBtn] },
                    new Tooltip { Content = "Rotate key", Children = [rotateBtn] },
                    new Tooltip { Content = "Remove key", Children = [removeBtn] },
                ]
                : [revealBtn, copyBtn, rotateBtn, removeBtn],
        };

        var addBtn = new UIButton
        {
            Ref = row.AddBtnRef,
            Class = _example ? ExampleAddClass : "inline-flex h-8 items-center gap-1.5 rounded-[10px] border border-border bg-surface-muted px-3 text-[12.5px] font-medium text-foreground hover:bg-surface-muted/80 cursor-pointer",
            OnClick = _ => ToggleForm(row, ProviderKeySaveMode.Add),
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3.5 shrink-0 pointer-events-none"),
                new UIText(EffectiveLabels.AddKey),
            ],
        };
        addBtn.Attributes["data-slot"] = "arc-provider-keys-add";

        var undoSurface = new DrawingSurface(row.PaintUndo!)
        {
            Ref = row.UndoSurfaceRef,
            Class = "w-[76px] h-7 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureUndo,
        };
        undoSurface.Attributes["aria-hidden"] = "true";

        var undoBtn = new UIButton
        {
            Ref = row.UndoBtnRef,
            Class = "inline-flex h-8 items-center justify-center rounded-[10px] border border-border bg-surface-muted px-2 cursor-pointer hover:bg-surface-muted/80",
            OnClick = _ => UndoRowRemoval(row),
            Children = [undoSurface],
        };
        undoBtn.Attributes["data-slot"] = "arc-provider-keys-undo";

        var actionsCol = new Div
        {
            Class = "flex w-[134px] shrink-0 items-center justify-end",
            Children = [keyActions, addBtn, undoBtn],
        };

        var headRow = new Div { Class = "flex items-center gap-3", Children = [infoSurface, statusBtn, actionsCol] };
        if (_example && _isNarrow)
        {
            if (_touch)
            {
                foreach (var action in new[] { revealBtn, copyBtn, rotateBtn, removeBtn })
                    action.Class = "inline-flex size-10 shrink-0 items-center justify-center rounded-full hover:bg-surface-muted transition-colors cursor-pointer";
                undoBtn.Class = "inline-flex h-11 items-center justify-center rounded-[12px] border border-border bg-surface cursor-pointer hover:bg-surface-muted";
            }
            actionsCol.Class = "flex shrink-0 items-center justify-end";
            headRow = BuildStackedExampleRow(row, infoSurface, statusBtn, actionsCol);
        }
        else if (_isNarrow)
        {
            headRow = new Div
            {
                Class = "flex min-w-0 flex-col gap-1",
                Children =
                [
                    new Div { Class = "flex min-w-0 flex-wrap items-center gap-1", Children = [infoSurface, statusBtn] },
                    new Div { Class = "flex justify-end", Children = [actionsCol] },
                ],
            };
        }

        // Inline Add / Rotate form drawer (always mounted, spring-driven imperatively)
        UIInput MakeInput()
        {
            var field = new UIInput
            {
                Ref = row.InputRef,
                Value = row.DraftKey,
                Placeholder = _example ? ExamplePlaceholder(row) : row.Provider.KeyPrefix.Length > 0 ? row.Provider.KeyPrefix + "…" : "Paste API key…",
                Class = _example
                    ? (_isNarrow ? "w-full " : "min-w-0 flex-1 ") + (_touch ? "h-11 text-base " : "h-8 text-[12.5px] ") +
                        "rounded-[6px] border border-border bg-surface px-3.5 font-mono text-foreground"
                    : "min-w-0 flex-1 h-9 rounded-[10px] border border-border bg-background px-3 font-mono text-[12.5px] text-foreground outline-none",
                OnInput = e => HandleDraftInput(row, e.Value),
                OnSubmit = _ => SubmitForm(row),
            };
            field.Attributes["data-slot"] = "arc-provider-keys-input";
            field.Attributes["aria-describedby"] = row.HelperId;
            return field;
        }
        var keyInput = new KeyEditor { Row = row, CreateField = MakeInput };

        var cancelBtn = new UIButton
        {
            Ref = row.CancelBtnRef,
            Class = "inline-flex h-9 items-center justify-center rounded-[10px] border border-border bg-surface-muted px-3 text-[12.5px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => CancelEditing(row),
            Children = [new UIText(EffectiveLabels.Cancel)],
        };
        cancelBtn.Attributes["data-slot"] = "arc-provider-keys-cancel";

        var saveSurface = new DrawingSurface(row.PaintSave!)
        {
            Ref = row.SaveSurfaceRef,
            Class = _example ? "w-full h-5 pointer-events-none" : "w-16 h-5 pointer-events-none",
            Role = Role.Image,
            Measure = row.MeasureSave,
        };
        saveSurface.Attributes["aria-hidden"] = "true";

        var saveBtn = new UIButton
        {
            Ref = row.SaveBtnRef,
            Class = "inline-flex h-9 items-center justify-center rounded-[10px] bg-accent px-3.5 text-[12.5px] font-medium text-accent-foreground cursor-pointer",
            OnClick = _ => SubmitForm(row),
            Children = [saveSurface],
        };
        saveBtn.Attributes["data-slot"] = "arc-provider-keys-save";

        var helperSurface = new DrawingSurface(row.PaintHelper!)
        {
            Ref = row.HelperSurfaceRef,
            Id = row.HelperId,
            Class = "w-full h-[22px] pointer-events-none",
            Measure = row.MeasureHelper,
        };
        helperSurface.Attributes["data-slot"] = "arc-provider-keys-helper";
        helperSurface.Attributes["role"] = "status";

        var formDrawer = new Div
        {
            Ref = row.FormDrawerRef,
            OnKeyDown = e =>
            {
                if (e.Key != "Escape" || row.FormPhase == ProviderKeysFormPhase.Closed) return;
                e.PreventDefault();
                e.StopPropagation();
                CancelEditing(row);
            },
            Class = "flex flex-col gap-2 overflow-hidden pl-[44px] pt-3",
            Style = "display: none; height: 0px; opacity: 0;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children = [keyInput, cancelBtn, saveBtn],
                },
                helperSurface,
            ],
        };
        if (_example)
        {
            formDrawer.Class = !_isNarrow ? "flex flex-col overflow-hidden ml-8 mr-[-12px] pt-[14px]" : _tight
                ? "flex flex-col overflow-hidden pt-2 -mx-2"
                : "flex flex-col overflow-hidden pt-2 ml-8 -mr-2";
            formDrawer.Children = [BuildExampleForm(row, keyInput, cancelBtn, saveBtn, helperSurface)];
        }
        else if (_isNarrow)
        {
            formDrawer.Class = "flex flex-col gap-1 overflow-hidden pt-3";
            formDrawer.Children =
            [
                new Div { Class = "flex w-full min-w-0", Children = [keyInput] },
                new Div { Class = "flex items-center justify-end gap-2", Children = [cancelBtn, saveBtn] },
                helperSurface,
            ];
        }
        formDrawer.Attributes["data-slot"] = "arc-provider-keys-form";

        var rowRoot = new Div
        {
            Key = "pk-row-" + row.Provider.Id,
            Ref = row.RowRootRef,
            Class = isFirst
                ? "flex flex-col px-5 py-[14px]"
                : "flex flex-col border-t border-border-subtle px-5 py-[14px]",
            Children = [headRow, formDrawer],
        };
        rowRoot.Attributes["data-slot"] = "arc-provider-keys-row";
        return rowRoot;
    }
}
