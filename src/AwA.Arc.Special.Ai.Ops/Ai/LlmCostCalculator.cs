using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Interactive LLM workload pricing calculator (1:1 port of official <c>TKCode.Arc.LlmCostCalculator</c>)
/// rebuilt on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with
/// strictly zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Headline monthly total with 240 ms ease-out rolling odometer digits, crossfading selected model subtitle,
///     and monthly prompt-cache savings callout.</item>
///   <item>Workload preset pills (<c>Support bot</c>, <c>Code assistant</c>, <c>Document RAG</c>,
///     <c>Batch classifier</c>) plus an automatic <c>Custom</c> indicator when inputs diverge.</item>
///   <item>Interactive drag &amp; keyboard stepped sliders (with <c>-</c>/<c>+</c> steppers) for input tokens, output
///     tokens, requests/day, and prompt cache hit rate %, plus a prompt-caching switch.</item>
///   <item>Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s
///     spring (<c>translateY</c>) without reflow or focus loss, spring-animated relative spend bars with cache-savings
///     ghost segments, provider marks/monograms, and rolling monthly figures.</item>
///   <item>Loading skeleton pulse, error + retry, and empty states holding constant list height; 4-column (2×2 compact)
///     rolling breakdown; responsive Narrow (&lt; 600 px) and Compact (&lt; 520 px) breakpoints; 450 ms debounced
///     status announcements; Light/Dark OKLCH palette; and <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class LlmCostCalculator : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Structural refs (zero DOM rebuilds on interaction or animation frames)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _headerTotalSurfaceRef = new();
    private readonly Ref<Element> _presetsRowRef = new();
    private readonly Ref<Element> _customPillRef = new();
    private readonly Ref<Element> _cacheBtnRef = new();
    private readonly Ref<Element> _cacheShareRef = new();
    private readonly Ref<Element> _inputSliderSurfaceRef = new();
    private readonly Ref<Element> _outputSliderSurfaceRef = new();
    private readonly Ref<Element> _requestsSliderSurfaceRef = new();
    private readonly Ref<Element> _cacheRateSliderSurfaceRef = new();
    private readonly Ref<Element> _listAreaRef = new();
    private readonly Ref<Element> _listContainerRef = new();
    private readonly Ref<Element> _skeletonSurfaceRef = new();
    private readonly Ref<Element> _errorLayerRef = new();
    private readonly Ref<Element> _emptyLayerRef = new();
    private readonly Ref<Element> _retryBtnRef = new();
    private readonly Ref<Element> _breakdownSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private readonly List<Ref<Element>> _presetBtnRefs = [];
    private readonly List<AiTabStop> _rowBtnRefs = [];
    private readonly List<Ref<Element>> _rowSurfaceRefs = [];
    private readonly List<LlmModelRowEngine> _rowEngines = [];

    // Retained visual engines
    private readonly LlmHeaderTotalEngine _headerTotal = new();
    private readonly LlmSliderEngine _inputSlider = new();
    private readonly LlmSliderEngine _outputSlider = new();
    private readonly LlmSliderEngine _requestsSlider = new();
    private readonly LlmSliderEngine _cacheRateSlider = new();
    private readonly LlmSkeletonEngine _skeleton = new();
    private readonly LlmBreakdownEngine _breakdown = new();

    // Cached delegates
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;

    // Backing fields for public properties
    private string? _title;
    private string? _description;
    private string? _note;
    private IReadOnlyList<LlmModelPrice>? _models;
    private bool _modelsExplicit;
    private IReadOnlyList<LlmUsagePreset>? _presets;
    private bool _presetsExplicit;
    private LlmUsage _usage = new(4_000, 800, 2_500, true);
    private bool _usageInitialized;
    private string? _selectedId;
    private bool _selectedIdExplicit;
    private double _cacheHitRate = 0.60;
    private double _daysPerMonth = 30.0;
    private bool _isLoading;
    private string? _errorText;
    private bool _allowsRetry;
    private bool _showCacheHitRateSlider = true;
    private LlmCostCalculatorLabels? _customLabels;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    // Computed state
    private LlmCost[] _costs = [];
    private int[] _ranked = [];
    private int _selectedIndex = -1;
    private LlmModelPrice? _selectedModel;
    private LlmCost _selectedCost;
    private double _selectedSavings;
    private bool _narrow;
    private bool _compact;
    private int _buildCount;

    // Single UIClock loop & debounced announcement timer
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _announcePending;
    private double _announceElapsed;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = [];

    private bool _comparison;
    private readonly State<string> _workload = new("rag");
    private readonly State<bool> _cached = new(true);

    private ArcDesignTokens PaintTokens => _comparison
        ? ArcSpecialAiParts.ExampleTokens
        : ArcThemeManager.PeekTokens();

    /// <summary>October 2026 sample prices for the eight-model comparison. No live billing data is fetched.</summary>
    public static LlmCostCalculator CreateMonthlyComparison() => new()
    {
        _comparison = true,
        Description = "Sample prices · October 2026",
        Usage = new LlmUsage(16_000, 500, 5_000, true),
        SelectedId = "sonnet",
        ShowCacheHitRateSlider = false,
        Models =
        [
            new("v4-flash", "DeepSeek V4.1 Flash", "DeepSeek", .20, .80, .020) { Mark = AiMarks.DeepSeek },
            new("luna", "GPT-6 Luna", "OpenAI", .25, 3, .025) { Mark = AiMarks.OpenAi },
            new("flash", "Gemini 3.8 Flash", "Google", .30, 2.50, .075) { Mark = AiMarks.Gemini },
            new("haiku", "Claude Haiku 5.5", "Anthropic", 1, 5, .10) { Mark = AiMarks.Claude },
            new("argon", "Gemini 4 Argon", "Google", 2, 12, .50) { Mark = AiMarks.Gemini },
            new("sol", "GPT-6.1 Sol", "OpenAI", 2.50, 20, .25) { Mark = AiMarks.OpenAi },
            new("sonnet", "Claude Sonnet 5.5", "Anthropic", 3, 15, .30) { Mark = AiMarks.Claude },
            new("opus", "Claude Opus 5.5", "Anthropic", 5, 25, .50) { Mark = AiMarks.Claude },
        ],
        Presets =
        [
            new("chat", "Chat", new LlmUsage(2_000, 500, 10_000, false)),
            new("rag", "RAG", new LlmUsage(16_000, 500, 5_000, true)),
            new("agent", "Agent", new LlmUsage(64_000, 2_000, 2_500, true)),
            new("batch", "Batch", new LlmUsage(8_000, 250, 50_000, false)),
        ],
        Labels = new LlmCostCalculatorLabels
        {
            PerMonth = "",
            CacheShare = rate => FormattableString.Invariant($"{rate * 100:0}% cache hits"),
            Selected = (name, _) => name + " per month",
            Row = (name, provider, rank, _, cost) => $"{name} by {provider}, rank {rank}, {cost} per month",
            EmptyText = "Add models with input and output prices to rank them.",
        },
    };

    public LlmCostCalculator()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
    }

    // ------------------------------------------------------------------ Public API (100% backward-compatible + 1:1 TKCode.Arc)

    /// <summary>Card heading. Defaults to <see cref="LlmCostCalculatorLabels.Title"/>.</summary>
    public string Title
    {
        get => _title ?? EffectiveLabels.Title;
        set
        {
            if (string.Equals(_title, value, StringComparison.Ordinal)) return;
            _title = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Subtitle / pricing source note. Defaults to <see cref="LlmCostCalculatorLabels.Description"/>.</summary>
    public string Description
    {
        get => _description ?? EffectiveLabels.Description;
        set
        {
            if (string.Equals(_description, value, StringComparison.Ordinal)) return;
            _description = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Fine print at the bottom of the panel. Defaults to <see cref="LlmCostCalculatorLabels.Note"/>.</summary>
    public string Note
    {
        get => _note ?? EffectiveLabels.Note;
        set
        {
            if (string.Equals(_note, value, StringComparison.Ordinal)) return;
            _note = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>
    /// Models to rank and compare. When unset (null), uses curated default models;
    /// when set to an empty list, renders the empty state.
    /// </summary>
    public IReadOnlyList<LlmModelPrice>? Models
    {
        get => _models;
        set
        {
            if (ReferenceEquals(_models, value) && _modelsExplicit) return;
            _models = value;
            _modelsExplicit = value is not null;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>
    /// Quick workload presets. When unset (null), uses curated default presets;
    /// when set to an empty list, hides the presets row.
    /// </summary>
    public IReadOnlyList<LlmUsagePreset>? Presets
    {
        get => _presets;
        set
        {
            if (ReferenceEquals(_presets, value) && _presetsExplicit) return;
            _presets = value;
            _presetsExplicit = value is not null;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Current or initial workload usage (tokens in/out, requests/day, caching).</summary>
    public LlmUsage? Usage
    {
        get => _usage;
        set
        {
            if (!value.HasValue) return;
            if (_usageInitialized && _usage.Equals(value.Value)) return;
            _usage = value.Value;
            _usageInitialized = true;
            if (IsMounted)
            {
                RefreshImperative(animate: true, scheduleAnnounce: true);
            }
        }
    }

    /// <summary>Selected model id. Null selects the default model; unknown id falls back to the cheapest model.</summary>
    public string? SelectedId
    {
        get => _selectedId;
        set
        {
            if (_selectedIdExplicit && string.Equals(_selectedId, value, StringComparison.Ordinal)) return;
            _selectedId = value;
            _selectedIdExplicit = value is not null;
            if (IsMounted)
            {
                RefreshImperative(animate: true, scheduleAnnounce: true);
            }
        }
    }

    /// <summary>Fraction of input tokens served from prompt cache when caching is enabled (0..1, default 0.60).</summary>
    public double CacheHitRate
    {
        get => _cacheHitRate;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 0.60;
            if (Math.Abs(_cacheHitRate - clamped) < 1e-9) return;
            _cacheHitRate = clamped;
            if (IsMounted)
            {
                RefreshImperative(animate: true, scheduleAnnounce: true);
            }
        }
    }

    /// <summary>Days per billing month (default 30).</summary>
    public double DaysPerMonth
    {
        get => _daysPerMonth;
        set
        {
            double clamped = double.IsFinite(value) ? Math.Max(0.0, value) : 30.0;
            if (Math.Abs(_daysPerMonth - clamped) < 1e-9) return;
            _daysPerMonth = clamped;
            if (IsMounted)
            {
                RefreshImperative(animate: true, scheduleAnnounce: true);
            }
        }
    }

    /// <summary>Shows pulsing placeholder rows with exact list geometry and disables controls while prices load.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            if (_isLoading == value) return;
            _isLoading = value;
            if (IsMounted)
            {
                RefreshImperative(animate: true, scheduleAnnounce: false);
            }
        }
    }

    /// <summary>Shows the error state with this reason in place of the list. Null or empty shows the list.</summary>
    public string? ErrorText
    {
        get => _errorText;
        set
        {
            if (string.Equals(_errorText, value, StringComparison.Ordinal)) return;
            _errorText = value;
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>Adds a Try again button to the error state that invokes <see cref="OnRetryRequested"/>.</summary>
    public bool AllowsRetry
    {
        get => _allowsRetry;
        set
        {
            if (_allowsRetry == value) return;
            _allowsRetry = value;
            if (IsMounted)
            {
                RefreshImperative(animate: false, scheduleAnnounce: false);
            }
        }
    }

    /// <summary>Whether to show the interactive prompt cache hit rate % slider alongside token/request sliders (default true).</summary>
    public bool ShowCacheHitRateSlider
    {
        get => _showCacheHitRateSlider;
        set
        {
            if (_showCacheHitRateSlider == value) return;
            _showCacheHitRateSlider = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Localization and formatting labels.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public LlmCostCalculatorLabels Labels
    {
        get => _customLabels ?? LlmCostCalculatorLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_customLabels, value)) return;
            _customLabels = value;
            if (IsMounted)
            {
                _ = _customLabels is null ? LlmCostCalculatorLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
                Invalidate();
            }
        }
    }

    /// <summary>Optional motion level override for testing and showcase demos.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted) HandleMotionChanged();
        }
    }

    /// <summary>Optional explicit panel width in pixels for deterministic Narrow/Compact breakpoint testing.</summary>
    public double? ContainerWidthOverride
    {
        get => _containerWidthOverride;
        set
        {
            if (_containerWidthOverride == value) return;
            _containerWidthOverride = value;
            if (value is > 0)
            {
                ApplyBreakpoints((float)value.Value, rebuildIfChanged: IsMounted);
            }
        }
    }

    /// <summary>The currently selected model, or null when in loading/error/empty state.</summary>
    public LlmModelPrice? SelectedModel => _selectedModel;

    /// <summary>The computed monthly and per-request cost for <see cref="SelectedModel"/>.</summary>
    public LlmCost SelectedCost => _selectedCost;

    /// <summary>Monthly US-dollar savings from prompt caching for <see cref="SelectedModel"/>.</summary>
    public double SelectedCacheSavings => _selectedSavings;

    /// <summary>Invoked when any usage slider, preset, or cache toggle changes.</summary>
    public Action<LlmUsage>? OnUsageChanged { get; set; }

    /// <summary>Invoked when the cache hit rate slider changes.</summary>
    public Action<double>? OnCacheHitRateChanged { get; set; }

    /// <summary>Invoked when the user picks a different model row.</summary>
    public Action<LlmModelPrice, LlmCost>? OnSelectedModelChanged { get; set; }

    /// <summary>Invoked when the user clicks Try again in the error state.</summary>
    public Action? OnRetryRequested { get; set; }

    /// <summary>Invoked once mounted (useful for imperative control and fidelity testing).</summary>
    public Action<LlmCostCalculator>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Computes exact monthly and per-request cost for <paramref name="model"/> and <paramref name="usage"/>.</summary>
    public static LlmCost ComputeCost(LlmModelPrice model, LlmUsage usage, double cacheHitRate = 0.60, double daysPerMonth = 30.0)
    {
        ArgumentNullException.ThrowIfNull(model);
        return LlmCostCalculatorMath.Compute(model, usage, cacheHitRate, daysPerMonth);
    }

    // ------------------------------------------------------------------ Internal inspection & test hooks

    internal LlmCostCalculatorLabels EffectiveLabels =>
        _customLabels ?? LlmCostCalculatorLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    internal IReadOnlyList<LlmModelPrice> DisplayedModels => _modelsExplicit ? (_models ?? []) : LlmCostCalculatorDefaults.Models;
    internal IReadOnlyList<LlmUsagePreset> DisplayedPresets => _presetsExplicit ? (_presets ?? []) : LlmCostCalculatorDefaults.Presets;
    internal LlmCostCalculatorViewState CurrentViewState =>
        _isLoading ? LlmCostCalculatorViewState.Loading
        : !string.IsNullOrEmpty(_errorText) ? LlmCostCalculatorViewState.Error
        : DisplayedModels.Count == 0 ? LlmCostCalculatorViewState.Empty
        : LlmCostCalculatorViewState.List;

    internal int BuildCount => _buildCount;
    internal bool IsClockActive => _timer is not null;
    internal bool IsNarrow => _narrow;
    internal bool IsCompact => _compact;
    internal bool IsAnnouncePending => _announcePending;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> AnnouncementHistory => _announcements;
    internal string ShownName => _headerTotal.ShownName;
    internal string ShownPriceLine => _breakdown.ShownPriceLine;
    internal LlmRollingFigureEngine TotalEngine => _headerTotal.TotalFigure;
    internal LlmBreakdownEngine BreakdownEngine => _breakdown;
    internal LlmSkeletonEngine SkeletonEngine => _skeleton;
    internal IReadOnlyList<LlmModelRowEngine> RowEngines => _rowEngines;

    internal IReadOnlyList<LlmModelRowEngine> RankedRowEngines
    {
        get
        {
            var list = new List<LlmModelRowEngine>(_ranked.Length);
            for (int i = 0; i < _ranked.Length; i++)
            {
                int idx = _ranked[i];
                if (idx >= 0 && idx < _rowEngines.Count)
                {
                    list.Add(_rowEngines[idx]);
                }
            }
            return list;
        }
    }

    internal string? MatchedPresetId
    {
        get
        {
            var presets = DisplayedPresets;
            for (int i = 0; i < presets.Count; i++)
            {
                if (presets[i].Usage.Equals(_usage))
                {
                    return presets[i].Id;
                }
            }
            return null;
        }
    }

    /// <summary>Imperatively updates workload usage (same path as user interaction, zero DOM rebuilds).</summary>
    internal void SetUsageImperative(LlmUsage next, bool fromUser = true)
    {
        if (_usage.Equals(next))
        {
            if (_comparison) SyncPresetAndCacheStyles();
            return;
        }
        _usage = next;
        _usageInitialized = true;
        if (fromUser)
        {
            OnUsageChanged?.Invoke(next);
        }
        RefreshImperative(animate: true, scheduleAnnounce: true);
    }

    /// <summary>Imperatively updates prompt cache hit rate % (0..1) with zero DOM rebuilds.</summary>
    internal void SetCacheHitRateImperative(double rate, bool fromUser = true)
    {
        double clamped = double.IsFinite(rate) ? Math.Clamp(rate, 0.0, 1.0) : 0.60;
        if (Math.Abs(_cacheHitRate - clamped) < 1e-9) return;
        _cacheHitRate = clamped;
        if (fromUser)
        {
            OnCacheHitRateChanged?.Invoke(clamped);
        }
        RefreshImperative(animate: true, scheduleAnnounce: true);
    }

    /// <summary>Imperatively selects a model by index in <see cref="DisplayedModels"/> (zero DOM rebuilds).</summary>
    internal void SelectModelByIndex(int modelIndex, bool fromUser = true)
    {
        var models = DisplayedModels;
        if (modelIndex < 0 || modelIndex >= models.Count || CurrentViewState != LlmCostCalculatorViewState.List)
        {
            return;
        }
        bool changed = modelIndex != _selectedIndex;
        _selectedId = models[modelIndex].Id;
        _selectedIdExplicit = true;
        RefreshImperative(animate: true, scheduleAnnounce: true);
        if (fromUser && changed && modelIndex < _costs.Length)
        {
            OnSelectedModelChanged?.Invoke(models[modelIndex], _costs[modelIndex]);
        }
    }

    /// <summary>Handles keyboard navigation on the ranked list (Up/Down/Home/End/Enter/Space).</summary>
    internal bool HandleRowKey(string key, int sourceModelIndex)
    {
        if (CurrentViewState != LlmCostCalculatorViewState.List || _ranked.Length == 0)
        {
            return false;
        }
        int currentRank = -1;
        for (int r = 0; r < _ranked.Length; r++)
        {
            if (_ranked[r] == sourceModelIndex)
            {
                currentRank = r;
                break;
            }
        }
        if (currentRank < 0) return false;

        int? nextRank = key switch
        {
            "ArrowDown" or "Down" => Math.Min(_ranked.Length - 1, currentRank + 1),
            "ArrowUp" or "Up" => Math.Max(0, currentRank - 1),
            "Home" => 0,
            "End" => _ranked.Length - 1,
            "Enter" or " " or "Space" => currentRank,
            _ => null,
        };
        if (nextRank is not { } target)
        {
            return false;
        }
        int modelIndex = _ranked[target];
        SelectModelByIndex(modelIndex, fromUser: true);
        if (modelIndex < _rowBtnRefs.Count)
        {
            _rowBtnRefs[modelIndex].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        }
        return true;
    }

    /// <summary>Flushes any pending debounced status announcement immediately.</summary>
    internal void AnnounceNow()
    {
        _announcePending = false;
        _announceElapsed = 0.0;
        if (CurrentViewState != LlmCostCalculatorViewState.List
            || _selectedIndex < 0
            || _selectedIndex >= _rowEngines.Count
            || _selectedIndex >= _costs.Length)
        {
            UpdateClock();
            return;
        }
        var row = _rowEngines[_selectedIndex];
        string text = EffectiveLabels.Status(
            row.Model.Name,
            (_comparison ? LlmCostCalculatorMath.Monthly(_costs[_selectedIndex].Total) : LlmCostCalculatorMath.Total(_costs[_selectedIndex].Total)).Text,
            row.Rank + 1,
            _rowEngines.Count);
        if (!string.Equals(text, _lastAnnouncement, StringComparison.Ordinal))
        {
            _lastAnnouncement = text;
            _announcements.Add(text);
            _announcerRef.Current?.SetAttributeOverride("aria-label", text);
        }
        UpdateClock();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        if (_containerWidthOverride is > 0)
        {
            ApplyBreakpoints((float)_containerWidthOverride.Value, rebuildIfChanged: false);
        }

        RefreshImperative(animate: false, scheduleAnnounce: false);
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        _announcePending = false;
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
        if (_announcePending) return true;

        var motion = EffectiveMotionLevel;
        if (CurrentViewState == LlmCostCalculatorViewState.Loading && motion == ArcMotionLevel.Full)
        {
            return true;
        }
        if (_headerTotal.IsAnimating || _breakdown.IsAnimating)
        {
            return true;
        }
        if (_inputSlider.IsAnimating || _outputSlider.IsAnimating || _requestsSlider.IsAnimating || _cacheRateSlider.IsAnimating)
        {
            return true;
        }
        for (int i = 0; i < _rowEngines.Count; i++)
        {
            if (_rowEngines[i].IsAnimating) return true;
        }
        return false;
    }

    private void UpdateClock()
    {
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

        double dt = _hasClock ? (clock.Now - _lastClock).TotalSeconds : s_frameInterval.TotalSeconds;
        _lastClock = clock.Now;
        if (dt <= 0.0001 || dt > 0.25)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        StepVisuals(dt);

        if (WantsFrameLoop())
        {
            _timer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepVisuals(double dt)
    {
        var motion = EffectiveMotionLevel;

        if (_headerTotal.Step(dt, motion))
        {
            InvalidateSurface(_headerTotalSurfaceRef);
        }

        if (_inputSlider.Step(dt, motion)) InvalidateSurface(_inputSliderSurfaceRef);
        if (_outputSlider.Step(dt, motion)) InvalidateSurface(_outputSliderSurfaceRef);
        if (_requestsSlider.Step(dt, motion)) InvalidateSurface(_requestsSliderSurfaceRef);
        if (_cacheRateSlider.Step(dt, motion)) InvalidateSurface(_cacheRateSliderSurfaceRef);

        if (_skeleton.Step(dt, motion))
        {
            InvalidateSurface(_skeletonSurfaceRef);
        }

        for (int i = 0; i < _rowEngines.Count; i++)
        {
            var row = _rowEngines[i];
            if (row.Step(dt, motion, out bool yMoved))
            {
                if (yMoved && i < _rowBtnRefs.Count)
                {
                    ApplyRowTransform(_rowBtnRefs[i].Current, row.ShownY);
                }
                if (i < _rowSurfaceRefs.Count)
                {
                    InvalidateSurface(_rowSurfaceRefs[i]);
                }
            }
        }

        if (_breakdown.Step(dt, motion))
        {
            InvalidateSurface(_breakdownSurfaceRef);
        }

        if (_announcePending)
        {
            _announceElapsed += dt;
            if (_announceElapsed >= LlmCostCalculatorTokens.AnnounceDelaySeconds)
            {
                AnnounceNow();
            }
        }
    }

    private void HandleThemeChanged(ArcThemeState _)
    {
        if (!IsMounted) return;
        SyncPresetAndCacheStyles();
        InvalidateAllSurfaces();
    }

    private void HandleMotionChanged()
    {
        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            SnapAllEngines();
            SyncRowTransforms();
        }
        _skeleton.SetPulsing(CurrentViewState == LlmCostCalculatorViewState.Loading, motion);
        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void ApplyBreakpoints(float width, bool rebuildIfChanged)
    {
        if (width <= 0f) return;
        bool insetChanged = _comparison && UpdateComparisonSize(width);
        bool narrow = _comparison ? width <= 650 : width < LlmCostCalculatorTokens.NarrowWidth;
        bool compact = _comparison ? width <= 570 : width < LlmCostCalculatorTokens.CompactWidth;
        if (_narrow == narrow && _compact == compact && !insetChanged) return;
        _narrow = narrow;
        _compact = compact;
        for (int i = 0; i < _rowEngines.Count; i++)
        {
            _rowEngines[i].SetCompact(_compact);
            _rowEngines[i].JumpY(_rowEngines[i].Rank * CurrentRowHeight);
        }
        if (rebuildIfChanged && IsMounted)
        {
            Invalidate();
        }
    }

    private float CurrentRowHeight => !_compact ? LlmCostCalculatorTokens.RowHeight
        : _comparison ? 48f : LlmCostCalculatorTokens.CompactRowHeight;

    private int SkeletonRowCount => _rowEngines.Count > 0 ? _rowEngines.Count : _comparison ? 8 : LlmCostCalculatorTokens.PlaceholderRows;

    private void SnapAllEngines()
    {
        _headerTotal.Snap();
        _breakdown.Snap();
        for (int i = 0; i < _rowEngines.Count; i++)
        {
            _rowEngines[i].Snap();
        }
    }

    // ------------------------------------------------------------------ Imperative Refresh (ZERO DOM rebuilds!)

    private void RefreshImperative(bool animate, bool scheduleAnnounce, bool syncInputs = true)
    {
        var models = DisplayedModels;
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        var state = CurrentViewState;
        bool isList = state == LlmCostCalculatorViewState.List;
        bool isDisabled = state == LlmCostCalculatorViewState.Loading;

        // Ensure row engines match current models
        EnsureRowEngines(models);

        // Compute costs & stable ranking
        _costs = new LlmCost[models.Count];
        double maxTotal = 0.0;
        double maxUncachedTotal = 0.0;
        for (int i = 0; i < models.Count; i++)
        {
            var cost = LlmCostCalculatorMath.Compute(models[i], _usage, _cacheHitRate, _daysPerMonth);
            _costs[i] = cost;
            if (cost.Total > maxTotal) maxTotal = cost.Total;

            double uncachedTotal = _usage.Cached
                ? LlmCostCalculatorMath.Compute(models[i], _usage with { Cached = false }, _cacheHitRate, _daysPerMonth).Total
                : cost.Total;
            if (uncachedTotal > maxUncachedTotal) maxUncachedTotal = uncachedTotal;
        }
        _ranked = LlmCostCalculatorMath.Rank(_costs);
        _selectedIndex = ResolveSelectedIndex(models);

        double barDenom = maxTotal > 0.0 ? maxTotal : 1.0;
        float rowHeight = CurrentRowHeight;

        for (int rank = 0; rank < _ranked.Length; rank++)
        {
            int idx = _ranked[rank];
            var row = _rowEngines[idx];
            var cost = _costs[idx];
            var figure = LlmCostCalculatorMath.Monthly(cost.Total);
            double frac = maxTotal > 0.0 ? cost.Total / barDenom : 0.0;
            double uncachedCost = _usage.Cached
                ? LlmCostCalculatorMath.Compute(models[idx], _usage with { Cached = false }, _cacheHitRate, _daysPerMonth).Total
                : cost.Total;
            double uncachedFrac = maxTotal > 0.0 ? Math.Min(1.0, uncachedCost / barDenom) : frac;

            row.SetCompact(_compact);
            row.SetCost(figure, frac, uncachedFrac, animate, motion);
            row.SetRank(rank, rowHeight, animate, motion);
            row.SetSelected(idx == _selectedIndex, animate, motion);

            if (idx < _rowBtnRefs.Count && _rowBtnRefs[idx].Current is { } btnEl)
            {
                ApplyRowTransform(btnEl, row.ShownY);
                _rowBtnRefs[idx].SetTabStop(isList && idx == _selectedIndex);
                btnEl.SetAttributeOverride("aria-label", labels.Row(row.Model.Name, row.Model.Provider, rank + 1, _ranked.Length, figure.Text));
            }
        }

        _selectedModel = isList && _selectedIndex >= 0 ? models[_selectedIndex] : null;
        _selectedCost = isList && _selectedIndex >= 0 ? _costs[_selectedIndex] : default;
        _selectedSavings = isList && _selectedModel is not null
            ? LlmCostCalculatorMath.ComputeCacheSavings(_selectedModel, _usage, _cacheHitRate, _daysPerMonth)
            : 0.0;

        // Headline rolling total + selected model crossfade + cache savings callout
        string selectedName = _selectedModel is not null
            ? labels.Selected(_selectedModel.Name, _selectedModel.Provider)
            : string.Empty;
        if (_comparison && !isList)
        {
            selectedName = state switch
            {
                LlmCostCalculatorViewState.Error => "Prices unavailable",
                LlmCostCalculatorViewState.Empty => "No model selected",
                _ => labels.Loading,
            };
        }
        string savingsText = !_comparison && _selectedSavings >= 0.5
            ? labels.CacheSavings(LlmCostCalculatorMath.Monthly(_selectedSavings).Text)
            : string.Empty;
        _headerTotal.Update(
            _comparison ? (isDisabled ? null : LlmCostCalculatorMath.Monthly(_selectedCost.Total))
                : isList && _selectedModel is not null ? LlmCostCalculatorMath.Total(_selectedCost.Total) : null,
            labels.PerMonth,
            selectedName,
            savingsText,
            animate,
            motion);

        // Sliders
        _inputSlider.Update(
            labels.InputTokens,
            labels.Count(_usage.InputTokens),
            LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.InputStops, _usage.InputTokens),
            LlmCostCalculatorMath.InputStops.Length,
            isDisabled,
            animate,
            motion);
        _outputSlider.Update(
            labels.OutputTokens,
            labels.Count(_usage.OutputTokens),
            LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.OutputStops, _usage.OutputTokens),
            LlmCostCalculatorMath.OutputStops.Length,
            isDisabled,
            animate,
            motion);
        _requestsSlider.Update(
            labels.RequestsPerDay,
            labels.Count(_usage.RequestsPerDay),
            LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.RequestStops, _usage.RequestsPerDay),
            LlmCostCalculatorMath.RequestStops.Length,
            isDisabled,
            animate,
            motion);
        int cachePct = (int)Math.Round(_cacheHitRate * 100.0);
        _cacheRateSlider.Update(
            labels.CacheHitRate,
            FormattableString.Invariant($"{cachePct}%"),
            LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.CacheRateStops, cachePct),
            LlmCostCalculatorMath.CacheRateStops.Length,
            isDisabled || !_usage.Cached,
            animate,
            motion);

        // Breakdown + price line
        void UpdateReadout(Ref<Element> target, LlmSliderEngine slider, int value)
        {
            if (target.Current is not { } node) return;
            node.SetAttributeOverride("aria-valuenow", slider.StopIndex.ToString(CultureInfo.InvariantCulture));
            node.SetAttributeOverride("aria-valuetext", labels.Count(value));
            node.SetAttributeOverride("aria-disabled", isDisabled ? "true" : "false");
        }
        UpdateReadout(_inputSliderSurfaceRef, _inputSlider, _usage.InputTokens);
        UpdateReadout(_outputSliderSurfaceRef, _outputSlider, _usage.OutputTokens);
        UpdateReadout(_requestsSliderSurfaceRef, _requestsSlider, _usage.RequestsPerDay);

        string priceLine = _selectedModel is not null
            ? labels.PriceLine(
                LlmCostCalculatorMath.Price(_selectedModel.Input),
                _selectedModel.CachedInput is { } c ? LlmCostCalculatorMath.Price(c) : null,
                LlmCostCalculatorMath.Price(_selectedModel.Output))
            : string.Empty;
        if (_comparison && _selectedModel is { } model)
        {
            static string Rate(double price) => price.ToString(price is > 0 and < .1 ? "$0.000" : "$0.00", CultureInfo.InvariantCulture);
            string cache = model.CachedInput is { } cached ? Rate(cached) + " cached, " : "";
            priceLine = $"{model.Name}: {Rate(model.Input)} in, {cache}{Rate(model.Output)} out per 1M tokens.";
        }
        _breakdown.Update(_comparison || isList && _selectedModel is not null ? _selectedCost : null, priceLine, labels, animate, motion);

        // Skeleton pulse & view-state layer visibility
        _skeleton.SetPulsing(state == LlmCostCalculatorViewState.Loading, motion);
        SyncViewStateLayers(state);
        if (syncInputs) SyncPresetAndCacheStyles();
        SyncRootAttributes(state);

        if (scheduleAnnounce && isList && IsMounted)
        {
            _announcePending = true;
            _announceElapsed = 0.0;
        }
        else if (!isList)
        {
            _announcePending = false;
        }

        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void EnsureRowEngines(IReadOnlyList<LlmModelPrice> models)
    {
        bool match = _rowEngines.Count == models.Count;
        if (match)
        {
            for (int i = 0; i < models.Count; i++)
            {
                if (!ReferenceEquals(_rowEngines[i].Model, models[i]))
                {
                    match = false;
                    break;
                }
            }
        }
        if (match) return;

        _rowEngines.Clear();
        for (int i = 0; i < models.Count; i++)
        {
            var engine = new LlmModelRowEngine(models[i]) { Comparison = _comparison };
            engine.SetCompact(_compact);
            _rowEngines.Add(engine);
        }
    }

    private int ResolveSelectedIndex(IReadOnlyList<LlmModelPrice> models)
    {
        if (models.Count == 0) return -1;
        if (_selectedId is { Length: > 0 } id)
        {
            for (int i = 0; i < models.Count; i++)
            {
                if (string.Equals(models[i].Id, id, StringComparison.Ordinal))
                {
                    return i;
                }
            }
            return _ranked.Length > 0 ? _ranked[0] : 0;
        }
        // Default: Claude Sonnet 4 in default catalog or index 1 (matches TKCode.Arc when >= 2 models)
        for (int i = 0; i < models.Count; i++)
        {
            if (string.Equals(models[i].Id, "claude-sonnet-4", StringComparison.Ordinal))
            {
                return i;
            }
        }
        return models.Count > 1 ? 1 : 0;
    }

    private void SyncViewStateLayers(LlmCostCalculatorViewState state)
    {
        SetLayerVisible(_listContainerRef.Current, state == LlmCostCalculatorViewState.List);
        SetLayerVisible(_skeletonSurfaceRef.Current, state == LlmCostCalculatorViewState.Loading);
        SetLayerVisible(_errorLayerRef.Current, state == LlmCostCalculatorViewState.Error);
        SetLayerVisible(_emptyLayerRef.Current, state == LlmCostCalculatorViewState.Empty);

        if (_retryBtnRef.Current is { } retryEl)
        {
            retryEl.SetStyleOverride("display", _allowsRetry && state == LlmCostCalculatorViewState.Error ? "inline-flex" : "none");
        }
    }

    private static void SetLayerVisible(Element? el, bool visible)
    {
        if (el is null) return;
        el.SetStyleOverride("opacity", visible ? "1" : "0");
        el.SetStyleOverride("pointer-events", visible ? "auto" : "none");
        el.SetAttributeOverride("aria-hidden", visible ? "false" : "true");
    }

    private void SyncPresetAndCacheStyles()
    {
        if (_comparison)
        {
            var preset = MatchedPresetId ?? "custom";
            if (_workload.Peek() != preset) _workload.Value = preset;
            if (_cached.Peek() != _usage.Cached) _cached.Value = _usage.Cached;
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        var presets = DisplayedPresets;
        string? matched = MatchedPresetId;
        bool disabled = CurrentViewState == LlmCostCalculatorViewState.Loading;

        string accentBg = ArcSpecialAiParts.CssColor(tokens.Accent);
        string accentFg = ArcSpecialAiParts.CssColor(tokens.AccentForeground);
        string mutedBg = ArcSpecialAiParts.CssColor(tokens.SurfaceMuted);
        string secFg = ArcSpecialAiParts.CssColor(tokens.TextSecondary);
        string borderSubtle = ArcSpecialAiParts.CssColor(tokens.BorderSubtle);

        for (int i = 0; i < _presetBtnRefs.Count && i < presets.Count; i++)
        {
            var el = _presetBtnRefs[i].Current;
            if (el is null) continue;
            bool active = string.Equals(presets[i].Id, matched, StringComparison.Ordinal);
            el.SetStyleOverride("background-color", active ? accentBg : mutedBg);
            el.SetStyleOverride("color", active ? accentFg : secFg);
            el.SetStyleOverride("border-color", active ? accentBg : borderSubtle);
            el.SetStyleOverride("opacity", disabled ? "0.5" : "1");
            el.SetAttributeOverride("aria-pressed", active ? "true" : "false");
            el.SetAttributeOverride("data-active", active ? "true" : "false");
        }

        if (_customPillRef.Current is { } customEl)
        {
            bool isCustom = matched is null;
            customEl.SetStyleOverride("background-color", isCustom ? accentBg : mutedBg);
            customEl.SetStyleOverride("color", isCustom ? accentFg : secFg);
            customEl.SetStyleOverride("border-color", isCustom ? accentBg : borderSubtle);
            customEl.SetStyleOverride("opacity", isCustom ? (disabled ? "0.5" : "1") : "0.45");
            customEl.SetAttributeOverride("data-active", isCustom ? "true" : "false");
        }

        if (_cacheBtnRef.Current is { } cacheEl)
        {
            bool on = _usage.Cached;
            cacheEl.SetStyleOverride("background-color", on ? ArcSpecialAiParts.CssColor(tokens.AccentSubtle) : mutedBg);
            cacheEl.SetStyleOverride("color", on ? accentBg : ArcSpecialAiParts.CssColor(tokens.TextMuted));
            cacheEl.SetStyleOverride("border-color", on ? accentBg : borderSubtle);
            cacheEl.SetStyleOverride("opacity", disabled ? "0.5" : "1");
            cacheEl.SetAttributeOverride("aria-pressed", on ? "true" : "false");
            cacheEl.SetAttributeOverride("data-cached", on ? "true" : "false");
        }

        if (_cacheShareRef.Current is { } shareEl)
        {
            shareEl.SetStyleOverride("opacity", _usage.Cached ? "1" : "0.55");
            shareEl.SetAttributeOverride("data-cache-share", EffectiveLabels.CacheShare(_cacheHitRate));
        }
    }

    private void SyncRootAttributes(LlmCostCalculatorViewState state)
    {
        if (_rootRef.Current is not { } root) return;
        root.SetAttributeOverride("data-state", state switch
        {
            LlmCostCalculatorViewState.Loading => "loading",
            LlmCostCalculatorViewState.Error => "error",
            LlmCostCalculatorViewState.Empty => "empty",
            _ => "list",
        });
        root.SetAttributeOverride("data-cached", _usage.Cached ? "true" : "false");
        root.SetAttributeOverride("data-narrow", _narrow ? "true" : "false");
        root.SetAttributeOverride("data-compact", _compact ? "true" : "false");
    }

    private void SyncRowTransforms()
    {
        for (int i = 0; i < _rowEngines.Count && i < _rowBtnRefs.Count; i++)
        {
            ApplyRowTransform(_rowBtnRefs[i].Current, _rowEngines[i].ShownY);
        }
    }

    private static void ApplyRowTransform(Element? el, double y)
    {
        if (el is null) return;
        el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({y:0.##}px)"));
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
        => (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_headerTotalSurfaceRef);
        InvalidateSurface(_inputSliderSurfaceRef);
        InvalidateSurface(_outputSliderSurfaceRef);
        InvalidateSurface(_requestsSliderSurfaceRef);
        InvalidateSurface(_cacheRateSliderSurfaceRef);
        InvalidateSurface(_skeletonSurfaceRef);
        InvalidateSurface(_breakdownSurfaceRef);
        for (int i = 0; i < _rowSurfaceRefs.Count; i++)
        {
            InvalidateSurface(_rowSurfaceRefs[i]);
        }
    }

    // ------------------------------------------------------------------ Build (Constructed ONCE; 0 per-frame DOM rebuilds!)

    protected override Node Build()
    {
        _buildCount++;
        _headerTotal.Comparison = _breakdown.Comparison = _comparison;
        _inputSlider.Comparison = _outputSlider.Comparison = _requestsSlider.Comparison = _comparison;
        _ = _customLabels is null ? LlmCostCalculatorLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var models = DisplayedModels;
        var presets = DisplayedPresets;
        var labels = EffectiveLabels;
        if (IsMounted)
        {
            RefreshImperative(animate: false, scheduleAnnounce: false, syncInputs: false);
        }

        if (_containerWidthOverride is > 0)
        {
            ApplyBreakpoints((float)_containerWidthOverride.Value, rebuildIfChanged: false);
        }

        EnsureRowEngines(models);

        // Pre-compute initial state so first paint is 100% accurate with zero flicker
        _costs = new LlmCost[models.Count];
        double maxTotal = 0.0;
        for (int i = 0; i < models.Count; i++)
        {
            _costs[i] = LlmCostCalculatorMath.Compute(models[i], _usage, _cacheHitRate, _daysPerMonth);
            if (_costs[i].Total > maxTotal) maxTotal = _costs[i].Total;
        }
        _ranked = LlmCostCalculatorMath.Rank(_costs);
        _selectedIndex = ResolveSelectedIndex(models);

        var state = CurrentViewState;
        bool isList = state == LlmCostCalculatorViewState.List;
        float rowHeight = CurrentRowHeight;
        int listRows = Math.Max(models.Count, SkeletonRowCount);
        float listAreaHeight = (models.Count > 0 ? models.Count : SkeletonRowCount) * rowHeight;

        // 1. Preset pills + Custom indicator
        _presetBtnRefs.Clear();
        var presetNodes = new NodeList();
        string? matched = MatchedPresetId;
        for (int i = 0; i < presets.Count; i++)
        {
            var preset = presets[i];
            var btnRef = new Ref<Element>();
            _presetBtnRefs.Add(btnRef);
            bool active = string.Equals(preset.Id, matched, StringComparison.Ordinal);

            var btn = new UIButton
            {
                Key = "preset-" + preset.Id,
                Ref = btnRef,
                Class = ArcSpecialAiParts.Cn(
                    "rounded-pill border px-2.5 py-1 text-xs font-medium transition-colors cursor-pointer",
                    active
                        ? "border-accent bg-accent text-accent-foreground"
                        : "border-border-subtle bg-surface-muted text-secondary hover:text-foreground"),
                OnClick = _ =>
                {
                    if (CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                    SetUsageImperative(preset.Usage, fromUser: true);
                },
                Children = [new UIText(preset.Label)],
            };
            btn.Attributes["data-slot"] = "arc-llm-cost-calculator-preset";
            btn.Attributes["data-preset-id"] = preset.Id;
            btn.Attributes["aria-pressed"] = active ? "true" : "false";
            presetNodes.Add(btn);
        }

        if (presets.Count > 0)
        {
            var customPill = new Span
            {
                Key = "preset-custom",
                Ref = _customPillRef,
                Class = ArcSpecialAiParts.Cn(
                    "inline-flex items-center rounded-pill border px-2.5 py-1 text-xs font-medium select-none",
                    matched is null
                        ? "border-accent bg-accent text-accent-foreground"
                        : "border-border-subtle bg-surface-muted text-secondary opacity-45"),
                Children = [new UIText(labels.Custom)],
            };
            customPill.Attributes["data-slot"] = "arc-llm-cost-calculator-custom";
            presetNodes.Add(customPill);
        }

        // 2. Prompt cache toggle button + share readout
        var cacheBtn = new UIButton
        {
            Ref = _cacheBtnRef,
            Class = ArcSpecialAiParts.Cn(
                "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer",
                _usage.Cached
                    ? "border-accent bg-accent-subtle text-accent"
                    : "border-border-subtle bg-surface-muted text-muted"),
            OnClick = _ =>
            {
                if (CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                SetUsageImperative(_usage with { Cached = !_usage.Cached }, fromUser: true);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Zap, "size-3 shrink-0"),
                new UIText(labels.CachedInput),
            ],
        };
        cacheBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-cache";
        cacheBtn.Attributes["aria-pressed"] = _usage.Cached ? "true" : "false";

        var cacheShareText = new Span
        {
            Ref = _cacheShareRef,
            Class = "text-xs text-muted tabular-nums",
            Children = [new UIText(labels.CacheShare(_cacheHitRate))],
        };

        // 3. Interactive sliders (with retained DrawingSurface + pointer scrub + -/+ steppers)
        var sliderItems = new NodeList
        {
            BuildInteractiveSlider(
                "input",
                "arc-llm-cost-calculator-slider-input",
                _inputSlider,
                _inputSliderSurfaceRef,
                LlmCostCalculatorMath.InputStops,
                () => LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.InputStops, _usage.InputTokens),
                stopIdx => SetUsageImperative(_usage with { InputTokens = LlmCostCalculatorMath.InputStops[stopIdx] }, fromUser: true)),
            BuildInteractiveSlider(
                "output",
                "arc-llm-cost-calculator-slider-output",
                _outputSlider,
                _outputSliderSurfaceRef,
                LlmCostCalculatorMath.OutputStops,
                () => LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.OutputStops, _usage.OutputTokens),
                stopIdx => SetUsageImperative(_usage with { OutputTokens = LlmCostCalculatorMath.OutputStops[stopIdx] }, fromUser: true)),
            BuildInteractiveSlider(
                "requests",
                "arc-llm-cost-calculator-slider-requests",
                _requestsSlider,
                _requestsSliderSurfaceRef,
                LlmCostCalculatorMath.RequestStops,
                () => LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.RequestStops, _usage.RequestsPerDay),
                stopIdx => SetUsageImperative(_usage with { RequestsPerDay = LlmCostCalculatorMath.RequestStops[stopIdx] }, fromUser: true)),
        };

        if (_showCacheHitRateSlider)
        {
            sliderItems.Add(BuildInteractiveSlider(
                "cache-rate",
                "arc-llm-cost-calculator-slider-cache",
                _cacheRateSlider,
                _cacheRateSliderSurfaceRef,
                LlmCostCalculatorMath.CacheRateStops,
                () => LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.CacheRateStops, (int)Math.Round(_cacheHitRate * 100.0)),
                stopIdx =>
                {
                    if (!_usage.Cached)
                    {
                        SetUsageImperative(_usage with { Cached = true }, fromUser: true);
                    }
                    SetCacheHitRateImperative(LlmCostCalculatorMath.CacheRateStops[stopIdx] / 100.0, fromUser: true);
                }));
        }

        // 4. Ranked model comparison rows (stable DOM order, animated translateY on RankSpring, retained DrawingSurface)
        _rowBtnRefs.Clear();
        _rowSurfaceRefs.Clear();
        var rowNodes = new NodeList();
        for (int i = 0; i < models.Count; i++)
        {
            int modelIndex = i;
            var model = models[i];
            var engine = _rowEngines[i];
            var btnRef = new AiTabStop();
            var surfRef = new Ref<Element>();
            _rowBtnRefs.Add(btnRef);
            _rowSurfaceRefs.Add(surfRef);

            int initialRank = Array.IndexOf(_ranked, i);
            if (initialRank < 0) initialRank = i;
            double initY = initialRank * rowHeight;

            var rowSurface = new DrawingSurface(ctx => engine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PaintTokens))
            {
                Ref = surfRef,
                Role = Role.Image,
                Class = "w-full h-full block pointer-events-none",
                Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 640f, CurrentRowHeight),
            };

            rowNodes.Add(btnRef.Render("model-" + model.Id, isList && i == _selectedIndex, active =>
            {
                var rowBtn = new UIButton
                {
                    Role = Role.Radio,
                    Class = "block w-full p-0 border-0 bg-transparent text-left cursor-pointer focus-visible:outline-none",
                    Style = FormattableString.Invariant($"position: absolute; left: 0; right: 0; top: 0; height: {rowHeight:0}px; transform: translateY({initY:0.##}px);"),
                    OnClick = _ => SelectModelByIndex(modelIndex, fromUser: true),
                    OnPointerEnter = _ =>
                    {
                        if (engine.SetHovered(true, EffectiveMotionLevel))
                        {
                            InvalidateSurface(surfRef);
                            UpdateClock();
                        }
                    },
                    OnPointerLeave = _ =>
                    {
                        if (engine.SetHovered(false, EffectiveMotionLevel))
                        {
                            InvalidateSurface(surfRef);
                            UpdateClock();
                        }
                    },
                    OnKeyDown = e =>
                    {
                        if (HandleRowKey(e.Key, modelIndex))
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                        }
                    },
                    Children = [rowSurface],
                };
                rowBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-model";
                rowBtn.Attributes["data-model-id"] = model.Id;
                rowBtn.Attributes["aria-checked"] = active ? "true" : "false";
                return rowBtn;
            }));
        }

        var listContainer = new Div
        {
            Ref = _listContainerRef,
            Role = Role.Group,
            Class = "w-full",
            Style = FormattableString.Invariant($"position: relative; height: {listAreaHeight:0}px; opacity: {(isList ? 1 : 0)}; pointer-events: {(isList ? "auto" : "none")};"),
            Children = rowNodes,
        };
        listContainer.Attributes["aria-label"] = labels.ModelList;

        // 5. Loading skeleton surface (exact list geometry)
        var skeletonSurface = new DrawingSurface(ctx => _skeleton.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), SkeletonRowCount, CurrentRowHeight, _compact, PaintTokens))
        {
            Ref = _skeletonSurfaceRef,
            Role = Role.Image,
            Class = "w-full block",
            Style = FormattableString.Invariant($"position: absolute; inset: 0; height: {listAreaHeight:0}px; opacity: {(state == LlmCostCalculatorViewState.Loading ? 1 : 0)}; pointer-events: none;"),
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 640f, SkeletonRowCount * CurrentRowHeight),
        };
        skeletonSurface.Attributes["aria-label"] = labels.Loading;

        // 6. Error overlay
        var retryBtn = new UIButton
        {
            Ref = _retryBtnRef,
            Class = "mt-1.5 inline-flex h-7 items-center justify-center rounded-control border border-border bg-surface-muted px-3 text-xs font-medium text-foreground hover:bg-surface cursor-pointer",
            Style = _allowsRetry && state == LlmCostCalculatorViewState.Error ? "display: inline-flex;" : "display: none;",
            OnClick = _ => OnRetryRequested?.Invoke(),
            Children = [new UIText(labels.TryAgain)],
        };
        retryBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-retry";

        var errorLayer = new Div
        {
            Ref = _errorLayerRef,
            Class = "flex flex-col items-center justify-center gap-1.5 text-center px-4",
            Style = FormattableString.Invariant($"position: absolute; inset: 0; opacity: {(state == LlmCostCalculatorViewState.Error ? 1 : 0)}; pointer-events: {(state == LlmCostCalculatorViewState.Error ? "auto" : "none")};"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-center gap-2",
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 text-danger"),
                        new UIText(labels.ErrorTitle) { Class = "text-sm font-medium text-foreground" },
                    ],
                },
                new UIText(_errorText ?? string.Empty) { Class = "max-w-sm text-xs text-muted" },
                retryBtn,
            ],
        };

        // 7. Empty overlay
        var emptyLayer = new Div
        {
            Ref = _emptyLayerRef,
            Class = "flex flex-col items-center justify-center gap-1 text-center px-4",
            Style = FormattableString.Invariant($"position: absolute; inset: 0; opacity: {(state == LlmCostCalculatorViewState.Empty ? 1 : 0)}; pointer-events: {(state == LlmCostCalculatorViewState.Empty ? "auto" : "none")};"),
            Children =
            [
                new UIText(labels.EmptyTitle) { Class = "text-sm font-medium text-foreground" },
                new UIText(labels.EmptyText) { Class = "text-xs text-muted" },
            ],
        };

        // 8. Header total DrawingSurface
        var headerTotalSurface = new DrawingSurface(ctx => _headerTotal.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), _compact, PaintTokens))
        {
            Ref = _headerTotalSurfaceRef,
            Role = Role.Image,
            Class = _compact ? (_comparison ? "w-full block mt-3" : "w-full block mt-2") : "shrink-0 block",
            Measure = ctx => _headerTotal.Measure(ctx.TextEngine, ctx.AvailableWidth, _compact),
        };

        // 9. Footer breakdown DrawingSurface
        var breakdownSurface = new DrawingSurface(ctx => _breakdown.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), _compact, PaintTokens))
        {
            Ref = _breakdownSurfaceRef,
            Role = Role.Image,
            Class = "w-full block",
            Measure = ctx => _breakdown.Measure(ctx.AvailableWidth, _compact),
        };
        breakdownSurface.Attributes["data-slot"] = "arc-llm-cost-calculator-breakdown";

        // 10. Accessible live-region announcer
        var announcer = new Span
        {
            Ref = _announcerRef,
            Role = Role.Status,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";

        if (_comparison)
        {
            return BuildComparison(new Div
            {
                Ref = _listAreaRef,
                Class = "relative -mx-2",
                Style = FormattableString.Invariant($"height:{listAreaHeight:0}px"),
                Children = [skeletonSurface, listContainer, errorLayer, emptyLayer],
            }, sliderItems, headerTotalSurface, breakdownSurface, announcer);
        }

        string sliderGridClass = _narrow
            ? "grid grid-cols-1 gap-3"
            : _showCacheHitRateSlider
                ? "grid grid-cols-2 gap-3.5"
                : "grid grid-cols-3 gap-3.5";

        var bodyChildren = new NodeList
        {
            // Header
            new Div
            {
                Class = _compact
                    ? "flex flex-col gap-1 border-b border-border-subtle pb-3.5"
                    : "flex items-start justify-between gap-4 border-b border-border-subtle pb-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0 flex-1",
                        Children =
                        [
                            new UIText(Title) { Class = "text-base font-medium leading-snug text-foreground" },
                            new UIText(Description) { Class = "text-xs leading-relaxed text-muted" },
                        ],
                    },
                    headerTotalSurface,
                ],
            },
        };

        // Presets row (hidden when Presets explicitly empty)
        if (presets.Count > 0)
        {
            var presetsRow = new Div
            {
                Ref = _presetsRowRef,
                Class = "flex flex-wrap items-center gap-1.5",
                Children = presetNodes,
            };
            presetsRow.Attributes["aria-label"] = labels.Workload;
            bodyChildren.Add(presetsRow);
        }

        // Sliders grid
        bodyChildren.Add(new Div
        {
            Class = sliderGridClass,
            Children = sliderItems,
        });

        // Cache toggle + cache share note
        bodyChildren.Add(new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                cacheBtn,
                cacheShareText,
            ],
        });

        // List area (constant height across List / Loading / Error / Empty)
        bodyChildren.Add(new Div
        {
            Ref = _listAreaRef,
            Class = "w-full",
            Style = FormattableString.Invariant($"position: relative; min-height: {listAreaHeight:0}px;"),
            Children =
            [
                skeletonSurface,
                listContainer,
                errorLayer,
                emptyLayer,
            ],
        });

        // Hairline divider
        bodyChildren.Add(new Div { Class = "h-px w-full bg-border-subtle" });

        // Breakdown + price line
        bodyChildren.Add(breakdownSurface);

        // Fine print note with Info icon
        bodyChildren.Add(new Div
        {
            Class = "flex items-start gap-1.5 text-xs text-muted leading-relaxed",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Info, "size-3.5 shrink-0 mt-0.5 text-muted"),
                new UIText(Note) { Class = "text-xs text-muted leading-relaxed" },
            ],
        });

        bodyChildren.Add(announcer);

        var root = new Div
        {
            Ref = _rootRef,
            Style = _containerWidthOverride is > 0
                ? FormattableString.Invariant($"max-width: {_containerWidthOverride.Value:0}px;")
                : FormattableString.Invariant($"max-width: {LlmCostCalculatorTokens.PanelMaxWidth:0}px;"),
            Children = bodyChildren,
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-llm-cost-calculator",
            "flex w-full flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private Div BuildInteractiveSlider(
        string key,
        string slotName,
        LlmSliderEngine engine,
        Ref<Element> surfaceRef,
        int[] stops,
        Func<int> getStopIndex,
        Action<int> setStopIndex)
    {
        var surface = new DrawingSurface(ctx => engine.Paint(ctx.DrawingContext, ctx.TextEngine, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), PaintTokens))
        {
            Ref = surfaceRef,
            Role = Role.Slider,
            Class = "w-full block cursor-pointer select-none",
            Style = FormattableString.Invariant($"height: {LlmCostCalculatorTokens.SliderSurfaceHeight:0}px;"),
            Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 180f, LlmCostCalculatorTokens.SliderSurfaceHeight),
            OnPointerEnter = _ =>
            {
                if (engine.SetHovered(true)) InvalidateSurface(surfaceRef);
            },
            OnPointerLeave = _ =>
            {
                bool dirty = engine.SetHovered(false);
                if (dirty) InvalidateSurface(surfaceRef);
            },
            OnPointerDown = e =>
            {
                if (CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                engine.SetDragging(true);
                float left = surfaceRef.Current is { } el ? el.GetBoundingClientRect().Left : 0f;
                int idx = engine.HitTestStop(e.Position.X - left);
                setStopIndex(idx);
                InvalidateSurface(surfaceRef);
            },
            OnPointerMove = e =>
            {
                if (!engine.IsDragging || CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                float left = surfaceRef.Current is { } el ? el.GetBoundingClientRect().Left : 0f;
                int idx = engine.HitTestStop(e.Position.X - left);
                if (idx != getStopIndex())
                {
                    setStopIndex(idx);
                }
            },
            OnPointerUp = _ =>
            {
                if (engine.SetDragging(false)) InvalidateSurface(surfaceRef);
            },
            OnKeyDown = e =>
            {
                if (CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                int cur = getStopIndex();
                int step = (e.Modifiers & KeyModifiers.Shift) != 0 ? 2 : 1;
                int? next = e.Key switch
                {
                    "ArrowLeft" or "ArrowDown" => Math.Max(0, cur - step),
                    "ArrowRight" or "ArrowUp" => Math.Min(stops.Length - 1, cur + step),
                    "PageDown" => Math.Max(0, cur - 2),
                    "PageUp" => Math.Min(stops.Length - 1, cur + 2),
                    "Home" => 0,
                    "End" => stops.Length - 1,
                    _ => null,
                };
                if (next is { } n)
                {
                    if (n != cur) setStopIndex(n);
                    e.PreventDefault();
                    e.StopPropagation();
                }
            },
        };
        surface.Attributes["data-slot"] = slotName;
        surface.TabIndex = 0;

        surface.Attributes["aria-label"] = engine == _inputSlider ? EffectiveLabels.InputTokens
            : engine == _outputSlider ? EffectiveLabels.OutputTokens
            : engine == _requestsSlider ? EffectiveLabels.RequestsPerDay : EffectiveLabels.CacheHitRate;
        surface.Attributes["aria-valuemin"] = "0";
        surface.Attributes["aria-valuemax"] = (stops.Length - 1).ToString(CultureInfo.InvariantCulture);
        if (_comparison)
        {
            surface.Style = "height:57px";
            surface.Measure = ctx => new Size(float.IsFinite(ctx.AvailableWidth) ? ctx.AvailableWidth : 320, 57);
            return new Div { Class = "w-full", Children = [surface] };
        }
        var decBtn = new UIButton
        {
            Key = key + "-dec",
            Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-pill border border-border-subtle bg-surface text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                int cur = getStopIndex();
                if (cur > 0) setStopIndex(cur - 1);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Minus, "size-3 shrink-0")],
        };
        decBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-step";

        var incBtn = new UIButton
        {
            Key = key + "-inc",
            Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-pill border border-border-subtle bg-surface text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ =>
            {
                if (CurrentViewState == LlmCostCalculatorViewState.Loading) return;
                int cur = getStopIndex();
                if (cur < stops.Length - 1) setStopIndex(cur + 1);
            },
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3 shrink-0")],
        };
        incBtn.Attributes["data-slot"] = "arc-llm-cost-calculator-step";

        return new Div
        {
            Key = "slider-card-" + key,
            Class = "flex flex-col gap-1 rounded-control border border-border-subtle bg-surface-muted/40 px-2.5 py-2",
            Children =
            [
                surface,
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children = [decBtn, incBtn],
                },
            ],
        };
    }
}
