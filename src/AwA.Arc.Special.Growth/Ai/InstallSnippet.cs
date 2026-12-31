using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Interactive SDK quickstart &amp; API-key onboarding card (1:1 port of official <c>TKCode.Arc.InstallSnippet</c>)
/// rebuilt on retained <see cref="DrawingSurface"/> layers driven by a single <see cref="UIClock"/> loop with
/// strictly zero per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>Gliding framework tabs (Node.js, Python, Go, cURL, .NET, or custom) and JS package-manager tabs
///     (npm, pnpm, yarn, bun) with a critically damped 0.24 s spring highlight pill and roving keyboard focus.</item>
///   <item>Three numbered steps on a vertical rail (Install, Add your key, Ship) whose markers smoothly morph
///     into accented checkmarks as each step is copied.</item>
///   <item>Syntax-highlighted monospace code blocks (Arc Light/Dark OKLCH palette) reserving the tallest snippet's
///     line count so switching frameworks never shifts layout, with live inline <c>{{key}}</c> wipe-in (340 ms) +
///     tint fade (240 ms) and live API key Mask/Reveal toggle.</item>
///   <item>One-click Copy → Check spring-morphing buttons on every step, Generate / New / Try again key workflow
///     with sync or async <see cref="AsyncKeyGenerator"/> + simulated demo fallback, crossfading key status line,
///     responsive Narrow (&lt; 460 px) and Compact (&lt; 380 px) breakpoints, and <c>Full</c>/<c>Reduced</c>/<c>Off</c>
///     motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class InstallSnippet : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private static readonly InstallSnippetPackageManager[] s_managers =
    [
        InstallSnippetPackageManager.Npm,
        InstallSnippetPackageManager.Pnpm,
        InstallSnippetPackageManager.Yarn,
        InstallSnippetPackageManager.Bun,
    ];

    private static readonly InstallSnippetStep[] s_steps =
    [
        InstallSnippetStep.Install,
        InstallSnippetStep.Key,
        InstallSnippetStep.Code,
    ];

    // Structural refs (zero DOM rebuilds on interaction or animation frames)
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _versionRef = new();
    private readonly Ref<Element> _fwStripRef = new();
    private readonly Ref<Element> _fwGlideSurfaceRef = new();
    private readonly Ref<Element> _pmWrapperRef = new();
    private readonly Ref<Element> _pmStripRef = new();
    private readonly Ref<Element> _pmGlideSurfaceRef = new();

    private readonly List<AiTabStop> _fwTabRefs = [];
    private readonly List<Ref<Element>> _fwMarkRefs = [];
    private readonly AiTabStop[] _pmTabRefs = [new(), new(), new(), new()];
    private readonly Ref<Element>[] _pmLabelRefs = [new(), new(), new(), new()];

    private readonly Ref<Element>[] _stepElRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepMarkerSurfaceRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepDescSurfaceRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepFileSurfaceRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepCodeSurfaceRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepCopyBtnRefs = [new(), new(), new()];
    private readonly Ref<Element>[] _stepCopySurfaceRefs = [new(), new(), new()];

    private readonly Ref<Element> _generateBtnRef = new();
    private readonly Ref<Element> _generateLabelIdleRef = new();
    private readonly Ref<Element> _generateLabelBusyRef = new();
    private readonly Ref<Element> _generateLabelReadyRef = new();
    private readonly Ref<Element> _generateLabelFailedRef = new();

    private readonly Ref<Element> _maskBtnRef = new();
    private readonly Ref<Element> _maskLabelHideRef = new();
    private readonly Ref<Element> _maskLabelRevealRef = new();

    private readonly Ref<Element> _keyStatusSurfaceRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // Retained visual engines
    private readonly InstallSnippetTabsGlideEngine _fwGlide = new() { IsSmall = false };
    private readonly InstallSnippetTabsGlideEngine _pmGlide = new() { IsSmall = true };
    private readonly InstallSnippetStepMarkerEngine[] _markers =
    [
        new() { Number = 1, IsLast = false },
        new() { Number = 2, IsLast = false },
        new() { Number = 3, IsLast = true },
    ];
    private readonly InstallSnippetTextSwapEngine[] _descEngines =
    [
        new(isMono: false, fontSize: InstallSnippetToken.StepDescriptionFontSize, hasFileIcon: false),
        new(isMono: false, fontSize: InstallSnippetToken.StepDescriptionFontSize, hasFileIcon: false),
        new(isMono: false, fontSize: InstallSnippetToken.StepDescriptionFontSize, hasFileIcon: false),
    ];
    private readonly InstallSnippetTextSwapEngine[] _fileEngines =
    [
        new(isMono: true, fontSize: InstallSnippetToken.FileFontSize, hasFileIcon: true),
        new(isMono: true, fontSize: InstallSnippetToken.FileFontSize, hasFileIcon: true),
        new(isMono: true, fontSize: InstallSnippetToken.FileFontSize, hasFileIcon: true),
    ];
    private readonly InstallSnippetCodeEngine[] _codeEngines =
    [
        new(),
        new(),
        new(),
    ];
    private readonly InstallSnippetCopyEngine[] _copyEngines =
    [
        new(),
        new(),
        new(),
    ];
    private readonly InstallSnippetKeyStatusEngine _keyStatusEngine = new();

    // Cached delegates
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;

    // Backing fields for public properties
    private string _title = "Get started in 30 seconds";
    private string _description = "Three steps to your first event.";
    private string? _version = "v2.4.0";
    private IReadOnlyList<InstallSnippetFramework>? _frameworks;
    private InstallSnippetSimulation? _simulation;
    private string? _selectedFramework;
    private InstallSnippetPackageManager _pm = InstallSnippetPackageManager.Npm;
    private string? _apiKey;
    private string _keyPlaceholder = "YOUR_API_KEY";
    private InstallSnippetLabels? _labels;
    private double _narrowWidth = InstallSnippetToken.NarrowBreakpoint;
    private double _compactWidth = InstallSnippetToken.CompactBreakpoint;
    private bool _maskApiKey;
    private ArcMotionLevel? _motionLevelOverride;
    private double? _containerWidthOverride;

    // Runtime state (zero State<T> so interactions & animations cause 0 DOM rebuilds)
    private string _activeFrameworkId = "node";
    private bool _frameworkInitialized;
    private string? _generatedKey;
    private bool _generatedSimulated;
    private InstallSnippetKeyState _keyState = InstallSnippetKeyState.Idle;
    private string? _keyError;
    private int _keyCounter;
    private readonly bool[] _done = new bool[3];
    private readonly string[] _copyValues = [string.Empty, string.Empty, string.Empty];
    private bool _narrow;
    private bool _compact;
    private int _buildCount;

    // Single UIClock loop & async/simulated key generation state
    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private bool _simKeyPending;
    private double _simKeyElapsed;
    private double _simKeyDurationSeconds = InstallSnippetBuiltIns.DefaultGenerateDelay.TotalSeconds;
    private CancellationTokenSource? _asyncKeyCts;
    private string _lastAnnouncement = string.Empty;
    private readonly List<string> _announcements = [];

    public InstallSnippet()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = HandleThemeChanged;
    }

    // ------------------------------------------------------------------ Public API (100% backward compatible + 1:1 TKCode.Arc)

    /// <summary>Card heading.</summary>
    public string Title
    {
        get => _title;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_title, next, StringComparison.Ordinal)) return;
            _title = next;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Short subtitle under the title.</summary>
    public string Description
    {
        get => _description;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_description, next, StringComparison.Ordinal)) return;
            _description = next;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>SDK version pill text; null or empty hides the pill.</summary>
    public string? Version
    {
        get => _version;
        set
        {
            if (string.Equals(_version, value, StringComparison.Ordinal)) return;
            _version = value;
            if (IsMounted)
            {
                RefreshImperative(animateSwap: false, animateKey: false);
            }
        }
    }

    /// <summary>Framework tabs; defaults to <see cref="Simulation"/> or built-in Node.js, Python, Go, cURL, and .NET.</summary>
    public IReadOnlyList<InstallSnippetFramework>? Frameworks
    {
        get => _frameworks;
        set
        {
            if (ReferenceEquals(_frameworks, value)) return;
            _frameworks = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Optional simulated SDK shown when <see cref="Frameworks"/> is not set.</summary>
    public InstallSnippetSimulation? Simulation
    {
        get => _simulation;
        set
        {
            if (ReferenceEquals(_simulation, value)) return;
            _simulation = value;
            if (IsMounted) Invalidate();
        }
    }

    /// <summary>Initially or programmatically selected framework id.</summary>
    public string? SelectedFramework
    {
        get => _selectedFramework;
        set
        {
            if (string.Equals(_selectedFramework, value, StringComparison.Ordinal)) return;
            _selectedFramework = value;
            if (!string.IsNullOrEmpty(value))
            {
                _activeFrameworkId = value;
                _frameworkInitialized = true;
            }
            if (IsMounted)
            {
                RefreshImperative(animateSwap: true, animateKey: false);
            }
        }
    }

    /// <summary>JavaScript package manager for step 1.</summary>
    public InstallSnippetPackageManager PackageManager
    {
        get => _pm;
        set
        {
            if (_pm == value) return;
            _pm = value;
            if (IsMounted)
            {
                RefreshImperative(animateSwap: true, animateKey: false);
            }
        }
    }

    /// <summary>Optional pre-supplied API key (hides Generate key button when non-empty).</summary>
    public string? ApiKey
    {
        get => _apiKey;
        set
        {
            if (string.Equals(_apiKey, value, StringComparison.Ordinal)) return;
            _apiKey = value;
            if (!string.IsNullOrEmpty(_apiKey))
            {
                CancelPendingGeneration();
                _keyState = InstallSnippetKeyState.Ready;
            }
            else if (_generatedKey is null)
            {
                _keyState = InstallSnippetKeyState.Idle;
            }
            if (IsMounted)
            {
                RefreshImperative(animateSwap: false, animateKey: false);
            }
        }
    }

    /// <summary>Placeholder token shown before generating a key (default <c>"YOUR_API_KEY"</c>).</summary>
    public string KeyPlaceholder
    {
        get => _keyPlaceholder;
        set
        {
            string next = string.IsNullOrEmpty(value) ? "YOUR_API_KEY" : value;
            if (string.Equals(_keyPlaceholder, next, StringComparison.Ordinal)) return;
            _keyPlaceholder = next;
            if (IsMounted)
            {
                RefreshImperative(animateSwap: false, animateKey: false);
            }
        }
    }

    /// <summary>Whether the active API key is masked in the displayed code snippets (copy always copies the real key).</summary>
    public bool MaskApiKey
    {
        get => _maskApiKey;
        set
        {
            if (_maskApiKey == value) return;
            _maskApiKey = value;
            if (IsMounted)
            {
                RefreshImperative(animateSwap: false, animateKey: true);
            }
        }
    }

    /// <summary>Localized labels for all UI strings and announcements.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public InstallSnippetLabels Labels
    {
        get => _labels ?? InstallSnippetLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            _labels = value;
            if (IsMounted)
            {
                RefreshImperative(animateSwap: false, animateKey: false);
            }
        }
    }

    /// <summary>Below this width padding tightens and package manager tabs show monograms only (default 460 px).</summary>
    public double NarrowWidth
    {
        get => _narrowWidth;
        set
        {
            _narrowWidth = value;
            if (IsMounted)
            {
                ApplyBreakpoints((float)(_containerWidthOverride ?? 640.0));
            }
        }
    }

    /// <summary>Below this width framework tabs drop marks and version pill hides (default 380 px).</summary>
    public double CompactWidth
    {
        get => _compactWidth;
        set
        {
            _compactWidth = value;
            if (IsMounted)
            {
                ApplyBreakpoints((float)(_containerWidthOverride ?? 640.0));
            }
        }
    }

    /// <summary>Optional synchronous custom key factory (existing API).</summary>
    public Func<string>? KeyGenerator { get; set; }

    /// <summary>Optional asynchronous custom key factory supporting cancellation &amp; failure recovery (official TKCode.Arc API).</summary>
    public Func<CancellationToken, Task<string>>? AsyncKeyGenerator { get; set; }

    /// <summary>Invoked when the user switches frameworks.</summary>
    public Action<string>? OnFrameworkChanged { get; set; }

    /// <summary>Invoked when the user switches JS package managers.</summary>
    public Action<InstallSnippetPackageManager>? OnPackageManagerChanged { get; set; }

    /// <summary>Invoked when a new API key is generated.</summary>
    public Action<string>? OnKeyGenerated { get; set; }

    /// <summary>Invoked when a new API key is generated, including whether it was simulated.</summary>
    public Action<string, bool>? OnKeyGeneratedDetail { get; set; }

    /// <summary>Invoked when the user copies a command or snippet (<c>"install"</c> / <c>"key"</c> / <c>"code"</c>, text).</summary>
    public Action<string, string>? OnCopied { get; set; }

    /// <summary>Invoked when a step's snippet is copied (official step enum + exact clipboard text).</summary>
    public Action<InstallSnippetStep, string>? OnStepCopied { get; set; }

    /// <summary>Invoked once mounted (useful for imperative control and fidelity testing).</summary>
    public Action<InstallSnippet>? OnReady { get; set; }

    /// <summary>Optional motion level override for demos &amp; testing.</summary>
    public ArcMotionLevel? MotionLevelOverride
    {
        get => _motionLevelOverride;
        set
        {
            if (_motionLevelOverride == value) return;
            _motionLevelOverride = value;
            if (IsMounted)
            {
                if (EffectiveMotionLevel == ArcMotionLevel.Off) SnapAllEngines();
                UpdateClock();
            }
        }
    }

    /// <summary>Optional container width override for responsive breakpoint testing.</summary>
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

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Imperative Methods

    /// <summary>The active key in the snippets (<see cref="ApiKey"/>, else generated key, else null).</summary>
    public string? CurrentKey => !string.IsNullOrEmpty(_apiKey) ? _apiKey : _generatedKey;

    /// <summary>Current key provisioning state.</summary>
    public InstallSnippetKeyState KeyState => _keyState;

    /// <summary>Whether the active key is currently masked in the displayed code.</summary>
    public bool IsKeyMasked => _maskApiKey;

    /// <summary>Whether a step has been marked done (copied; for step 2, while a key is present).</summary>
    public bool IsStepDone(InstallSnippetStep step) => _done[(int)step];

    /// <summary>Clears the done marks of every step with zero DOM rebuilds.</summary>
    public void ResetProgress()
    {
        Array.Clear(_done);
        if (IsMounted)
        {
            RefreshImperative(animateSwap: false, animateKey: false);
        }
    }

    /// <summary>Selects a framework tab imperatively (zero DOM rebuilds).</summary>
    public void SelectFramework(string id)
    {
        var list = EffectiveFrameworks;
        InstallSnippetFramework? match = null;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].TabId, id, StringComparison.OrdinalIgnoreCase))
            {
                match = list[i];
                break;
            }
        }
        if (match is null || string.Equals(_activeFrameworkId, match.TabId, StringComparison.Ordinal))
        {
            return;
        }
        _activeFrameworkId = match.TabId;
        _selectedFramework = match.TabId;
        _frameworkInitialized = true;
        OnFrameworkChanged?.Invoke(match.TabId);
        Announce(EffectiveLabels.FrameworkShown(match.Name));
        if (IsMounted)
        {
            RefreshImperative(animateSwap: true, animateKey: false);
        }
    }

    /// <summary>Selects a JS package manager tab imperatively (zero DOM rebuilds).</summary>
    public void SelectPackageManager(InstallSnippetPackageManager pm)
    {
        if (_pm == pm) return;
        _pm = pm;
        OnPackageManagerChanged?.Invoke(pm);
        Announce(EffectiveLabels.PackageManagerShown(EffectiveLabels.NameOf(pm)));
        if (IsMounted)
        {
            RefreshImperative(animateSwap: true, animateKey: false);
        }
    }

    /// <summary>Toggles live API key masking/revealing in the code snippets (zero DOM rebuilds).</summary>
    public void ToggleKeyMask()
    {
        _maskApiKey = !_maskApiKey;
        if (IsMounted)
        {
            RefreshImperative(animateSwap: false, animateKey: true);
        }
    }

    /// <summary>Triggers key generation (sync, async, or simulated) with zero DOM rebuilds.</summary>
    public void TriggerGenerateKey()
    {
        if (!string.IsNullOrEmpty(_apiKey) || (_lumen && _keyState == InstallSnippetKeyState.Generating))
        {
            return;
        }

        CancelPendingGeneration();
        _keyError = null;
        _keyState = InstallSnippetKeyState.Generating;

        if (AsyncKeyGenerator is { } asyncGen)
        {
            var cts = new CancellationTokenSource();
            _asyncKeyCts = cts;
            RefreshImperative(animateSwap: false, animateKey: false);
            _ = RunAsyncKeyGenerator(asyncGen, cts);
            return;
        }

        // Simulated or synchronous key generator runs via the single UIClock loop (zero extra timers)
        if (!IsMounted || Root?.Clock is null)
        {
            CommitSyncOrSimulatedKey();
            return;
        }

        _simKeyPending = true;
        _simKeyElapsed = 0.0;
        RefreshImperative(animateSwap: false, animateKey: false);
    }

    /// <summary>Copies the given step's snippet, marks it done (when eligible), and triggers the Copy → Check morph.</summary>
    public void CopyStep(InstallSnippetStep step)
    {
        int idx = (int)step;
        string value = _copyValues[idx];
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(value);
        }

        var fw = ResolveFramework(_activeFrameworkId);
        var snippet = SnippetOf(fw, step);
        if (step != InstallSnippetStep.Key || CurrentKey is not null || !InstallSnippetText.HasKey(snippet.Code))
        {
            _done[idx] = true;
        }

        _copyEngines[idx].TriggerCopied(EffectiveMotionLevel);
        InvalidateSurface(_stepCopySurfaceRefs[idx]);

        string target = step switch
        {
            InstallSnippetStep.Install => "install",
            InstallSnippetStep.Key => "key",
            _ => "code",
        };
        OnCopied?.Invoke(target, value);
        OnStepCopied?.Invoke(step, value);

        if (IsMounted)
        {
            RefreshImperative(animateSwap: false, animateKey: false);
        }
    }

    // ------------------------------------------------------------------ Internal Inspection & Test Hooks

    internal InstallSnippetLabels EffectiveLabels =>
        _labels ?? InstallSnippetLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    internal ArcMotionLevel EffectiveMotionLevel => _motionLevelOverride ?? ArcThemeManager.Current.MotionLevel;
    internal IReadOnlyList<InstallSnippetFramework> EffectiveFrameworks =>
        _frameworks is { Count: > 0 } ? _frameworks
        : _simulation?.Frameworks is { Count: > 0 } ? _simulation.Frameworks
        : InstallSnippetBuiltIns.DefaultFrameworks;
    internal bool IsSimulated => KeyGenerator is null && AsyncKeyGenerator is null;
    internal int BuildCount => _buildCount;
    internal bool IsClockActive => _timer is not null;
    internal bool IsNarrow => _narrow;
    internal bool IsCompact => _compact;
    internal string ActiveFrameworkId => _activeFrameworkId;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> AnnouncementHistory => _announcements;
    internal InstallSnippetTabsGlideEngine FrameworkGlideEngine => _fwGlide;
    internal InstallSnippetTabsGlideEngine PackageManagerGlideEngine => _pmGlide;
    internal InstallSnippetStepMarkerEngine StepMarkerEngine(InstallSnippetStep step) => _markers[(int)step];
    internal InstallSnippetCodeEngine CodeEngine(InstallSnippetStep step) => _codeEngines[(int)step];
    internal InstallSnippetCopyEngine CopyEngine(InstallSnippetStep step) => _copyEngines[(int)step];
    internal InstallSnippetKeyStatusEngine KeyStatusEngine => _keyStatusEngine;
    internal string StepCopyValue(InstallSnippetStep step) => _copyValues[(int)step];

    internal double SimulatedGenerateDelaySeconds
    {
        get => _simKeyDurationSeconds;
        set => _simKeyDurationSeconds = Math.Max(0.0, value);
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        if (Root is { } root)
        {
            _layoutRoot = root;
            _measureTabs = true;
            root.LayoutCompleted += MeasureTabs;
        }
        if (_containerWidthOverride is > 0)
        {
            ApplyBreakpoints((float)_containerWidthOverride.Value);
        }

        RefreshImperative(animateSwap: false, animateKey: false);
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        StopClock();
        CancelPendingGeneration();
        if (_layoutRoot is { } root)
        {
            root.LayoutCompleted -= MeasureTabs;
            _layoutRoot = null;
        }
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
        if (_simKeyPending || (_lumen && ResizingButton)) return true;

        var motion = EffectiveMotionLevel;
        if (_fwGlide.IsAnimating || _pmGlide.IsAnimating) return true;
        if (_keyStatusEngine.IsAnimating(motion)) return true;

        for (int i = 0; i < 3; i++)
        {
            if (_markers[i].IsAnimating) return true;
            if (_descEngines[i].IsAnimating) return true;
            if (_fileEngines[i].IsAnimating) return true;
            if (_codeEngines[i].IsAnimating) return true;
            if (_copyEngines[i].IsAnimating(motion)) return true;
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
        _hasClock = true;

        var motion = EffectiveMotionLevel;

        // Check responsive width if not overridden
        if (!_containerWidthOverride.HasValue && _rootRef.Current is { } rootEl)
        {
            float w = rootEl.GetBoundingClientRect().Width;
            if (w > 1f) ApplyBreakpoints(w);
        }

        // Simulated key timer inside the single clock loop
        if (_simKeyPending)
        {
            _simKeyElapsed += dt;
            if (_simKeyElapsed >= _simKeyDurationSeconds)
            {
                _simKeyPending = false;
                _simKeyElapsed = 0.0;
                CommitSyncOrSimulatedKey();
            }
        }

        if (_lumen && ResizingButton) SizeGenerateButton(dt, snap: motion != ArcMotionLevel.Full);
        if (_fwGlide.Step(dt, motion)) InvalidateSurface(_fwGlideSurfaceRef);
        if (_pmGlide.Step(dt, motion)) InvalidateSurface(_pmGlideSurfaceRef);
        if (_keyStatusEngine.Step(dt, motion)) InvalidateSurface(_keyStatusSurfaceRef);

        for (int i = 0; i < 3; i++)
        {
            if (_markers[i].Step(dt, motion))
            {
                if (_lumen) UpdateMarker(i);
                InvalidateSurface(_stepMarkerSurfaceRefs[i]);
            }
            if (_descEngines[i].Step(dt, motion)) InvalidateSurface(_stepDescSurfaceRefs[i]);
            if (_fileEngines[i].Step(dt, motion)) InvalidateSurface(_stepFileSurfaceRefs[i]);
            if (_codeEngines[i].Step(dt, motion)) InvalidateSurface(_stepCodeSurfaceRefs[i]);
            if (_copyEngines[i].Step(dt, motion)) InvalidateSurface(_stepCopySurfaceRefs[i]);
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

    private void SnapAllEngines()
    {
        _fwGlide.Snap();
        if (_lumen) SizeGenerateButton(0, snap: true);
        _pmGlide.Snap();
        _keyStatusEngine.Snap();
        for (int i = 0; i < 3; i++)
        {
            _markers[i].Snap();
            _descEngines[i].Snap();
            _fileEngines[i].Snap();
            _codeEngines[i].Snap();
            _copyEngines[i].Snap();
        }
        InvalidateAllSurfaces();
    }

    private void HandleThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            SnapAllEngines();
        }
        RefreshImperative(animateSwap: false, animateKey: false);
    }

    // ------------------------------------------------------------------ Key Generation Logic

    private void CancelPendingGeneration()
    {
        _simKeyPending = false;
        _simKeyElapsed = 0.0;
        if (_asyncKeyCts is { } cts)
        {
            _asyncKeyCts = null;
            try { cts.Cancel(); } catch { /* ignore */ }
            cts.Dispose();
        }
    }

    private void CommitSyncOrSimulatedKey()
    {
        bool simulated = KeyGenerator is null;
        string? key;
        try
        {
            if (KeyGenerator is { } gen)
            {
                key = gen();
            }
            else
            {
                _keyCounter++;
                string prefix = _simulation?.KeyPrefix ?? InstallSnippetBuiltIns.DefaultKeyPrefix;
                key = _lumen
                    ? prefix + Random.Shared.GetString("0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ", 24)
                    : InstallSnippetBuiltIns.CreateDeterministicKey(_keyCounter, prefix);
            }
        }
        catch (Exception ex)
        {
            FailKeyGeneration(string.IsNullOrWhiteSpace(ex.Message) ? null : ex.Message);
            return;
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            FailKeyGeneration(null);
            return;
        }

        CompleteKeyGeneration(key.Trim(), simulated);
    }

    private async Task RunAsyncKeyGenerator(Func<CancellationToken, Task<string>> generator, CancellationTokenSource cts)
    {
        string? key;
        try
        {
            key = await generator(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            ReleaseCts(cts);
            return;
        }
        catch (Exception ex)
        {
            if (!ReleaseCts(cts) || !IsMounted) return;
            FailKeyGeneration(string.IsNullOrWhiteSpace(ex.Message) ? null : ex.Message);
            return;
        }

        if (!ReleaseCts(cts) || cts.IsCancellationRequested || !IsMounted)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            FailKeyGeneration(null);
            return;
        }

        CompleteKeyGeneration(key.Trim(), simulated: false);
    }

    private bool ReleaseCts(CancellationTokenSource cts)
    {
        bool current = ReferenceEquals(_asyncKeyCts, cts);
        if (current) _asyncKeyCts = null;
        cts.Dispose();
        return current;
    }

    private void CompleteKeyGeneration(string key, bool simulated)
    {
        _generatedKey = key;
        _generatedSimulated = simulated;
        _keyError = null;
        _keyState = InstallSnippetKeyState.Ready;
        if (_lumen) _done[(int)InstallSnippetStep.Key] = true;
        Announce(simulated ? EffectiveLabels.SimulatedKeyAnnouncement : EffectiveLabels.KeyAnnouncement);
        OnKeyGenerated?.Invoke(key);
        OnKeyGeneratedDetail?.Invoke(key, simulated);
        if (IsMounted)
        {
            RefreshImperative(animateSwap: false, animateKey: true);
        }
    }

    private void FailKeyGeneration(string? message)
    {
        _keyError = message;
        _keyState = InstallSnippetKeyState.Failed;
        Announce(message ?? EffectiveLabels.KeyError);
        if (IsMounted)
        {
            RefreshImperative(animateSwap: false, animateKey: false);
        }
    }

    // ------------------------------------------------------------------ Snippet Resolution

    private InstallSnippetFramework ResolveFramework(string id)
    {
        var list = EffectiveFrameworks;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].TabId, id, StringComparison.OrdinalIgnoreCase))
            {
                return list[i];
            }
        }
        return list[0];
    }

    internal (string FileName, string Code, string Language, string Description, bool IsCommand) SnippetOf(
        InstallSnippetFramework framework,
        InstallSnippetStep step)
    {
        var labels = EffectiveLabels;
        if (step == InstallSnippetStep.Install)
        {
            if (framework.UsesPackages)
            {
                return (
                    labels.Terminal,
                    InstallSnippetText.InstallCommand(_pm, framework.PackageName),
                    "bash",
                    framework.PackagesDescription ?? labels.InstallDescription,
                    true);
            }
            if (framework.Install is { } instFile)
            {
                string fname = instFile.FileName ?? labels.Terminal;
                string lang = InstallSnippetText.LanguageOf(fname, instFile.Language);
                bool cmd = fname.Equals(labels.Terminal, StringComparison.OrdinalIgnoreCase)
                    || fname.Equals("Terminal", StringComparison.OrdinalIgnoreCase);
                return (fname, InstallSnippetText.Normalize(instFile.Code), lang, instFile.Description ?? labels.InstallDescription, cmd);
            }
            return (labels.Terminal, InstallSnippetText.Normalize(framework.InstallCommand), "bash", labels.InstallDescription, true);
        }

        if (step == InstallSnippetStep.Key)
        {
            if (framework.Key is { } keyFile)
            {
                string fname = keyFile.FileName ?? ".env";
                string lang = InstallSnippetText.LanguageOf(fname, keyFile.Language);
                bool cmd = fname.Equals(labels.Terminal, StringComparison.OrdinalIgnoreCase)
                    || fname.Equals("Terminal", StringComparison.OrdinalIgnoreCase);
                return (fname, InstallSnippetText.Normalize(keyFile.Code), lang, keyFile.Description ?? labels.KeyDescription, cmd);
            }
            return (".env", "ARC_API_KEY={{key}}", "bash", labels.KeyDescription, false);
        }

        // Step 3: Code
        if (framework.Code is { } codeFile)
        {
            string fname = codeFile.FileName ?? framework.FileName;
            string lang = InstallSnippetText.LanguageOf(fname, codeFile.Language ?? framework.Language);
            bool cmd = fname.Equals(labels.Terminal, StringComparison.OrdinalIgnoreCase)
                || fname.Equals("Terminal", StringComparison.OrdinalIgnoreCase);
            return (fname, InstallSnippetText.Normalize(codeFile.Code), lang, codeFile.Description ?? labels.CodeDescription, cmd);
        }
        string defaultName = framework.FileName;
        string defaultLang = InstallSnippetText.LanguageOf(defaultName, framework.Language);
        bool defaultCmd = defaultName.Equals(labels.Terminal, StringComparison.OrdinalIgnoreCase)
            || defaultName.Equals("Terminal", StringComparison.OrdinalIgnoreCase);
        return (defaultName, InstallSnippetText.Normalize(framework.CodeTemplate), defaultLang, labels.CodeDescription, defaultCmd);
    }

    // ------------------------------------------------------------------ Imperative DOM & Engine Sync (Zero DOM Rebuilds)

    private void ApplyBreakpoints(float width)
    {
        if (width <= 0f) return;
        // The Lumen example switches at the content width inside its two 1 px borders.
        float innerWidth = _lumen ? width - 2 : width;
        bool narrow = _lumen ? innerWidth <= _narrowWidth : width < _narrowWidth;
        bool compact = _lumen ? innerWidth <= _compactWidth : width < _compactWidth;
        bool fullWidthCode = _lumen && innerWidth <= 360;
        if (narrow == _narrow && compact == _compact && fullWidthCode == _fullWidthCode) return;
        _fullWidthCode = fullWidthCode;
        _narrow = narrow;
        _compact = compact;
        SyncBreakpointStyles();
    }

    private void SyncBreakpointStyles()
    {
        if (_rootRef.Current is { } root)
        {
            root.SetAttributeOverride("data-narrow", _narrow ? "true" : "false");
            root.SetAttributeOverride("data-compact", _compact ? "true" : "false");
            float pad = _fullWidthCode ? 8 : _narrow ? InstallSnippetToken.CardPaddingNarrow
                : _lumen ? 20 : InstallSnippetToken.CardPadding;
            root.SetStyleOverride("padding", FormattableString.Invariant($"{pad:0}px"));
        }

        if (_versionRef.Current is { } ver)
        {
            bool showVersion = !_compact && !string.IsNullOrEmpty(_version);
            ver.SetStyleOverride("display", showVersion ? "inline-flex" : "none");
        }

        if (_lumen)
        {
            _stepListRef.Current?.SetStyleOverride("margin-top", _fullWidthCode ? "8px" : _narrow ? "16px" : "20px");
            for (int i = 0; i < _stepElRefs.Length; i++)
            {
                _stepElRefs[i].Current?.SetStyleOverride("column-gap", _narrow ? "10px" : "12px");
                _stepHeaderRefs[i].Current?.SetStyleOverride("height", _fullWidthCode ? "48px" : "40px");
                _stepCodePanelRefs[i].Current?.SetStyleOverride("margin-left", _fullWidthCode ? "-30px" : "0px");
                _markers[i].HideConnector = _fullWidthCode;
                InvalidateSurface(_stepMarkerSurfaceRefs[i]);
            }
        }
        for (int i = 0; i < _fwMarkRefs.Count; i++)
        {
            _fwMarkRefs[i].Current?.SetStyleOverride("display", _compact ? "none" : "inline-flex");
        }

        for (int i = 0; i < _pmLabelRefs.Length; i++)
        {
            _pmLabelRefs[i].Current?.SetStyleOverride("display", _narrow ? "none" : "inline");
            if (_lumen) _pmTabRefs[i].Current?.SetStyleOverride("width", _narrow ? "32px" : ManagerWidth(i));
        }

        PlaceGlidingHighlights(animate: false);
    }

    private void RefreshImperative(bool animateSwap, bool animateKey)
    {
        var list = EffectiveFrameworks;
        var fw = ResolveFramework(_activeFrameworkId);
        _activeFrameworkId = fw.TabId;
        var labels = EffectiveLabels;
        var motion = EffectiveMotionLevel;
        var tokens = Palette;

        string? rawKey = CurrentKey;
        string? displayKey = rawKey is not null ? (_maskApiKey ? InstallSnippetText.MaskKey(rawKey) : rawKey) : null;
        string copyKey = rawKey ?? _keyPlaceholder;

        // Root attributes
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-framework", fw.TabId);
            rootEl.SetAttributeOverride("data-pm", labels.NameOf(_pm));
            rootEl.SetAttributeOverride("data-key-state", _keyState.ToString().ToLowerInvariant());
            rootEl.SetAttributeOverride("data-key-masked", _maskApiKey ? "true" : "false");
            rootEl.SetAttributeOverride("data-narrow", _narrow ? "true" : "false");
            rootEl.SetAttributeOverride("data-compact", _compact ? "true" : "false");
        }

        // Version pill visibility
        if (_versionRef.Current is { } verEl)
        {
            bool showVersion = !_compact && !string.IsNullOrEmpty(_version);
            verEl.SetStyleOverride("display", showVersion ? "inline-flex" : "none");
        }

        // Framework tabs styling & roving tabindex
        string fgActive = ArcSpecialAiParts.CssColor(_lumen ? tokens.Accent : tokens.Foreground);
        string fgSecondary = ArcSpecialAiParts.CssColor(tokens.TextSecondary);
        for (int i = 0; i < list.Count && i < _fwTabRefs.Count; i++)
        {
            bool active = string.Equals(list[i].TabId, fw.TabId, StringComparison.Ordinal);
            if (_fwTabRefs[i].Current is { } tabEl)
            {
                tabEl.SetStyleOverride("color", active ? fgActive : fgSecondary);
                _fwTabRefs[i].SetTabStop(active);
            }
        }

        // Package manager visibility & tabs styling
        if (_pmWrapperRef.Current is { } pmWrap)
        {
            pmWrap.SetStyleOverride("display", fw.UsesPackages ? "inline-flex" : "none");
        }
        for (int i = 0; i < s_managers.Length; i++)
        {
            bool active = s_managers[i] == _pm;
            if (_pmTabRefs[i].Current is { } pmEl)
            {
                pmEl.SetStyleOverride("color", active ? fgActive : fgSecondary);
                _pmTabRefs[i].SetTabStop(active);
            }
        }

        PlaceGlidingHighlights(animate: animateSwap);

        // Update all 3 numbered steps
        for (int i = 0; i < s_steps.Length; i++)
        {
            var step = s_steps[i];
            var snippet = SnippetOf(fw, step);
            int minLines = 1;
            for (int f = 0; f < list.Count; f++)
            {
                int lc = InstallSnippetText.LineCount(SnippetOf(list[f], step).Code);
                if (lc > minLines) minLines = lc;
            }

            _markers[i].SetDone(_done[i], motion, animate: true);
            string description = snippet.Description;
            if (_lumen && step == InstallSnippetStep.Key)
            {
                if (_keyState == InstallSnippetKeyState.Failed) description = _keyError ?? labels.KeyError;
                else if (rawKey is not null) description = _generatedSimulated ? labels.CreatedSimulated : labels.Created;
            }
            _stepDescSurfaceRefs[i].Current?.SetAttributeOverride("aria-label", description);
            _descEngines[i].Show(description, isCommand: false, motion, animate: animateSwap || animateKey);
            if (_lumen) UpdateMarker(i);
            _fileEngines[i].Show(snippet.FileName, snippet.IsCommand, motion, animate: animateSwap);
            _codeEngines[i].SetSnippet(snippet.Code, snippet.Language, _keyPlaceholder, displayKey, minLines, motion, animateSwap: animateSwap || animateKey);

            // Ensure code surface height matches reserved MinLines height
            if (_stepCodeSurfaceRefs[i].Current is { } codeSurfEl)
            {
                codeSurfEl.SetStyleOverride("height", FormattableString.Invariant($"{_codeEngines[i].DesiredHeight:0}px"));
                codeSurfEl.SetStyleOverride("min-width", FormattableString.Invariant($"{_codeEngines[i].DesiredWidth:0}px"));
            }

            // Copy payload always uses the real unmasked key (or placeholder if no key yet)
            _copyValues[i] = InstallSnippetText.Fill(snippet.Code, copyKey);
            _stepFileSurfaceRefs[i].Current?.SetAttributeOverride("aria-label", snippet.FileName);
            _stepCodeSurfaceRefs[i].Current?.SetAttributeOverride("aria-label", _codeEngines[i].ShownText);
            if (_stepCopyBtnRefs[i].Current is { } copyBtnEl)
            {
                copyBtnEl.SetAttributeOverride("aria-label", labels.CopyOf(step));
            }
            if (_stepElRefs[i].Current is { } stepEl)
            {
                stepEl.SetAttributeOverride("data-done", _done[i] ? "true" : "false");
            }
        }

        // Key controls: Generate / New / Try again button + Mask/Reveal button + Key status line
        bool hasOwnKey = !string.IsNullOrEmpty(_apiKey);
        if (_generateBtnRef.Current is { } genBtn)
        {
            genBtn.SetStyleOverride("display", hasOwnKey ? "none" : "inline-flex");
            genBtn.SetStyleOverride("opacity", _keyState == InstallSnippetKeyState.Generating ? "0.65" : "1");
            genBtn.SetAttributeOverride("aria-busy", _keyState == InstallSnippetKeyState.Generating ? "true" : "false");
            genBtn.SetAttributeOverride("data-state", _keyState.ToString().ToLowerInvariant());
        }

        bool showBusy = _keyState == InstallSnippetKeyState.Generating;
        bool showFailed = _keyState == InstallSnippetKeyState.Failed;
        bool showReady = _keyState == InstallSnippetKeyState.Ready || (showBusy && _generatedKey is not null);
        bool showIdle = !showBusy && !showFailed && !showReady;

        SetInlineDisplay(_generateLabelIdleRef, showIdle);
        SetInlineDisplay(_generateLabelBusyRef, showBusy && (_lumen || _generatedKey is null));
        SetInlineDisplay(_generateLabelReadyRef, showReady && !(_lumen && showBusy));
        if (_lumen) SyncQuickStart(fw, showBusy, showReady, showFailed);
        SetInlineDisplay(_generateLabelFailedRef, showFailed);

        bool hasAnyKey = rawKey is not null;
        if (_maskBtnRef.Current is { } maskBtn)
        {
            maskBtn.SetStyleOverride("display", hasAnyKey ? "inline-flex" : "none");
            maskBtn.SetAttributeOverride("aria-pressed", _maskApiKey ? "true" : "false");
            maskBtn.SetAttributeOverride("aria-label", _maskApiKey ? labels.RevealKey : labels.MaskKey);
        }
        SetInlineDisplay(_maskLabelHideRef, !_maskApiKey);
        SetInlineDisplay(_maskLabelRevealRef, _maskApiKey);

        if (_keyStatusSurfaceRef.Current is { } statusEl)
        {
            statusEl.SetStyleOverride("display", hasOwnKey ? "none" : "block");
        }

        string statusText = _keyState switch
        {
            InstallSnippetKeyState.Generating => labels.Creating,
            InstallSnippetKeyState.Ready => _generatedSimulated ? labels.CreatedSimulated : labels.Created,
            InstallSnippetKeyState.Failed => _keyError ?? labels.KeyError,
            _ => IsSimulated ? labels.SimulatedHint : labels.KeyHint,
        };
        _keyStatusEngine.Show(statusText, _keyState, motion, animate: animateSwap || animateKey || _keyState != InstallSnippetKeyState.Idle);

        InvalidateAllSurfaces();
        UpdateClock();
    }

    private void PlaceGlidingHighlights(bool animate)
    {
        var motion = EffectiveMotionLevel;

        // Framework tabs highlight
        var list = EffectiveFrameworks;
        int activeFwIdx = 0;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].TabId, _activeFrameworkId, StringComparison.Ordinal))
            {
                activeFwIdx = i;
                break;
            }
        }
        if (activeFwIdx < _fwTabRefs.Count)
        {
            PlaceHighlightFor(_fwGlide, _fwStripRef.Current, _fwTabRefs[activeFwIdx].Current, activeFwIdx, list.Count, isSmall: false, motion, animate);
        }

        // Package manager tabs highlight
        int activePmIdx = (int)_pm;
        if (activePmIdx >= 0 && activePmIdx < _pmTabRefs.Length)
        {
            PlaceHighlightFor(_pmGlide, _pmStripRef.Current, _pmTabRefs[activePmIdx].Current, activePmIdx, s_managers.Length, isSmall: true, motion, animate);
        }
    }

    private static void PlaceHighlightFor(
        InstallSnippetTabsGlideEngine engine,
        Element? stripEl,
        Element? tabEl,
        int index,
        int count,
        bool isSmall,
        ArcMotionLevel motion,
        bool animate)
    {
        float pad = isSmall ? engine.QuickStart ? 0 : InstallSnippetToken.SmallTrackPadding : InstallSnippetToken.TrackPadding;
        double targetX;
        double targetW;

        if (stripEl is not null && tabEl is not null)
        {
            var stripBox = stripEl.GetBoundingClientRect();
            var tabBox = tabEl.GetBoundingClientRect();
            if (tabBox.Width > 1f)
            {
                targetX = Math.Max(pad, tabBox.Left - stripBox.Left);
                targetW = tabBox.Width;
                engine.MoveTo(targetX, targetW, motion, animate && engine.HasTarget);
                return;
            }
        }

        // Deterministic fallback before first layout pass (ensures glide math works immediately)
        double estW = isSmall ? 54.0 : 86.0;
        targetX = pad + index * estW;
        targetW = estW;
        engine.MoveTo(targetX, targetW, motion, animate && engine.HasTarget);
    }

    private static void SetInlineDisplay(Ref<Element> elRef, bool visible)
        => elRef.Current?.SetStyleOverride("display", visible ? "inline" : "none");

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text) || string.Equals(text, _lastAnnouncement, StringComparison.Ordinal))
        {
            return;
        }
        _lastAnnouncement = text;
        _announcements.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    private static void InvalidateSurface(Ref<Element> surfaceRef)
        => (surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void InvalidateAllSurfaces()
    {
        InvalidateSurface(_fwGlideSurfaceRef);
        InvalidateSurface(_pmGlideSurfaceRef);
        InvalidateSurface(_keyStatusSurfaceRef);
        for (int i = 0; i < 3; i++)
        {
            InvalidateSurface(_stepMarkerSurfaceRefs[i]);
            InvalidateSurface(_stepDescSurfaceRefs[i]);
            InvalidateSurface(_stepFileSurfaceRefs[i]);
            InvalidateSurface(_stepCodeSurfaceRefs[i]);
            InvalidateSurface(_stepCopySurfaceRefs[i]);
        }
    }

    // ------------------------------------------------------------------ Keyboard Roving Focus

    private bool HandleFrameworkKey(string key, int index)
    {
        var list = EffectiveFrameworks;
        if (list.Count == 0) return false;
        int next = key switch
        {
            "ArrowRight" => (index + 1) % list.Count,
            "ArrowLeft" => (index - 1 + list.Count) % list.Count,
            "Home" => 0,
            "End" => list.Count - 1,
            _ => -1,
        };
        if (next < 0) return false;
        SelectFramework(list[next].TabId);
        _fwTabRefs[next].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        return true;
    }

    private bool HandlePmKey(string key, int index)
    {
        int next = key switch
        {
            "ArrowRight" => (index + 1) % s_managers.Length,
            "ArrowLeft" => (index - 1 + s_managers.Length) % s_managers.Length,
            "Home" => 0,
            "End" => s_managers.Length - 1,
            _ => -1,
        };
        if (next < 0) return false;
        SelectPackageManager(s_managers[next]);
        _pmTabRefs[next].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
        return true;
    }

    // ------------------------------------------------------------------ Structural Build (Runs Once)

    protected override Node Build()
    {
        _buildCount++;
        _ = _labels is null ? InstallSnippetLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        var list = EffectiveFrameworks;
        if (!_frameworkInitialized)
        {
            _frameworkInitialized = true;
            _activeFrameworkId = !string.IsNullOrEmpty(_selectedFramework) ? _selectedFramework : list[0].TabId;
            if (!string.IsNullOrEmpty(_apiKey))
            {
                _keyState = InstallSnippetKeyState.Ready;
            }
        }

        var fw = ResolveFramework(_activeFrameworkId);
        var labels = EffectiveLabels;

        // Framework tabs (gliding pill background + interactive tab buttons)
        _fwTabRefs.Clear();
        _fwMarkRefs.Clear();
        var fwTabNodes = new NodeList();
        for (int i = 0; i < list.Count; i++)
        {
            int tabIdx = i;
            var item = list[i];
            var tabRef = new AiTabStop();
            var markRef = new Ref<Element>();
            _fwTabRefs.Add(tabRef);
            _fwMarkRefs.Add(markRef);

            var markDoc = item.Mark ?? InstallSnippetBuiltIns.MarkOf(item.Id);
            var tabChildren = new NodeList();
            if (markDoc is not null)
            {
                var markWrap = new Span
                {
                    Ref = markRef,
                    Class = "inline-flex items-center justify-center shrink-0",
                    Children = [ArcSpecialAiParts.Glyph(markDoc, _lumen ? "size-4 shrink-0 pointer-events-none" : "size-3.5 shrink-0 pointer-events-none")],
                };
                tabChildren.Add(markWrap);
            }
            tabChildren.Add(new UIText(item.Name));

            bool active = string.Equals(item.TabId, fw.TabId, StringComparison.Ordinal);
            fwTabNodes.Add(tabRef.Render("fw-" + item.TabId, active, selected =>
            {
                var tabBtn = new UIButton
                {
                    Class = _lumen
                        ? "relative z-10 inline-flex min-w-0 flex-1 h-[34px] justify-center items-center gap-2 rounded-[11px] text-[13px] cursor-pointer bg-transparent border-0 transition-colors"
                        : "relative z-10 inline-flex h-[30px] items-center gap-1.5 rounded-[7px] px-3 text-[13px] font-medium cursor-pointer bg-transparent border-0 transition-colors",
                    OnClick = _ => SelectFramework(item.TabId),
                    OnKeyDown = e =>
                    {
                        if (HandleFrameworkKey(e.Key, tabIdx))
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                        }
                    },
                    Children = tabChildren,
                };
                tabBtn.Attributes["data-slot"] = "arc-install-snippet-framework";
                tabBtn.Attributes["role"] = "tab";
                tabBtn.Attributes["aria-selected"] = selected ? "true" : "false";
                tabBtn.Attributes["data-active"] = selected ? "true" : "false";
                return tabBtn;
            }));
        }

        var fwGlideSurface = new DrawingSurface(ctx =>
        {
            if (!_fwGlide.HasTarget)
            {
                PlaceGlidingHighlights(animate: false);
            }
            _fwGlide.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette);
        })
        {
            Ref = _fwGlideSurfaceRef,
            Class = "pointer-events-none absolute inset-0 w-full h-full",
        };
        fwGlideSurface.Attributes["aria-hidden"] = "true";

        var fwTabTrack = new Div
        {
            Ref = _fwStripRef,
            Class = _lumen
                    ? "relative flex w-full h-10 mt-4 shrink-0 items-center rounded-[14px] bg-surface-muted p-[3px]"
                    : "relative inline-flex flex-wrap items-center rounded-[10px] bg-surface-muted p-[3px]",
            Children = [fwGlideSurface, .. fwTabNodes],
        };
        fwTabTrack.Attributes["role"] = "tablist";
        fwTabTrack.Attributes["aria-label"] = labels.Frameworks;

        // Package manager tabs (small gliding strip for step 1)
        var pmTabNodes = new NodeList();
        for (int i = 0; i < s_managers.Length; i++)
        {
            int pmIdx = i;
            var manager = s_managers[i];
            string pmName = labels.NameOf(manager);
            string monogram = pmName.Length > 0 ? pmName[..1] : "?";
            bool active = manager == _pm;

            var monoBadge = new Span
            {
                Class = "inline-flex size-3.5 items-center justify-center rounded-[4px] border border-current text-[9px] font-medium leading-none shrink-0",
                Children = [new UIText(monogram)],
            };
            monoBadge.Attributes["aria-hidden"] = "true";

            var pmLabelSpan = new Span
            {
                Ref = _pmLabelRefs[i],
                Children = [new UIText(pmName)],
            };

            pmTabNodes.Add(_pmTabRefs[i].Render("pm-" + pmName, active, selected =>
            {
                var pmBtn = new UIButton
                {
                    Style = _lumen ? "width:" + (_narrow ? "32px" : ManagerWidth(pmIdx)) : null,
                    Class = _lumen
                        ? "relative z-10 inline-flex h-7 items-center justify-center gap-1.5 rounded-[10px] text-[12px] cursor-pointer bg-transparent border-0"
                        : "relative z-10 inline-flex h-6 items-center gap-1 rounded-[6px] px-2 text-[12px] font-medium cursor-pointer bg-transparent border-0",
                    OnClick = _ => SelectPackageManager(manager),
                    OnKeyDown = e =>
                    {
                        if (HandlePmKey(e.Key, pmIdx))
                        {
                            e.PreventDefault();
                            e.StopPropagation();
                        }
                    },
                    Children = [_lumen
                        ? ArcSpecialAiParts.Glyph(Lumen.Managers[pmIdx], "size-3.5 shrink-0 pointer-events-none")
                        : monoBadge, pmLabelSpan],
                };
                pmBtn.Attributes["data-slot"] = "arc-install-snippet-pm";
                pmBtn.Attributes["role"] = "tab";
                pmBtn.Attributes["aria-label"] = pmName;
                pmBtn.Attributes["aria-selected"] = selected ? "true" : "false";
                pmBtn.Attributes["data-active"] = selected ? "true" : "false";
                return pmBtn;
            }));
        }

        var pmGlideSurface = new DrawingSurface(ctx =>
        {
            if (!_pmGlide.HasTarget)
            {
                PlaceGlidingHighlights(animate: false);
            }
            _pmGlide.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette);
        })
        {
            Ref = _pmGlideSurfaceRef,
            Class = "pointer-events-none absolute inset-0 w-full h-full",
        };
        pmGlideSurface.Attributes["aria-hidden"] = "true";

        var pmTrack = new Div
        {
            Ref = _pmStripRef,
            Class = _lumen
                    ? "relative inline-flex items-center gap-0.5 rounded-[10px]"
                    : "relative inline-flex items-center rounded-[8px] bg-surface-muted p-[2px]",
            Children = [pmGlideSurface, .. pmTabNodes],
        };
        pmTrack.Attributes["role"] = "tablist";
        pmTrack.Attributes["aria-label"] = labels.PackageManagers;

        var pmWrapper = new Div
        {
            Ref = _pmWrapperRef,
            Class = "inline-flex items-center",
            Children = [pmTrack],
        };

        // Step 2 accessory: Mask/Reveal toggle + Generate key button
        var maskBtn = new UIButton
        {
            Ref = _maskBtnRef,
            Class = "inline-flex h-7 items-center gap-1 rounded-pill border border-border-subtle bg-surface px-2.5 text-[12px] font-medium text-secondary hover:text-foreground cursor-pointer",
            OnClick = _ => ToggleKeyMask(),
            Children =
            [
                new Span { Ref = _maskLabelHideRef, Children = [new UIText(labels.MaskKey)] },
                new Span { Ref = _maskLabelRevealRef, Children = [new UIText(labels.RevealKey)] },
            ],
        };
        maskBtn.Attributes["data-slot"] = "arc-install-snippet-toggle-key";

        var generateBtn = new UIButton
        {
            Ref = _generateBtnRef,
            Class = _lumen
                    ? "inline-flex h-8 w-[109px] shrink-0 items-center justify-center self-center rounded-[13px] border border-transparent bg-accent text-[13px] font-medium text-accent-foreground hover:opacity-90 cursor-pointer transition-colors"
                    : "inline-flex h-7 items-center gap-1.5 rounded-pill border border-border-subtle bg-surface-muted px-2.5 text-[12px] font-medium text-foreground hover:bg-surface cursor-pointer",
            OnClick = _ => TriggerGenerateKey(),
            Children =
            [
                _lumen ? null : ArcSpecialAiParts.Glyph(ArcIcons.Key, "size-3 shrink-0 pointer-events-none"),
                new Span { Ref = _generateLabelIdleRef, Children = [new UIText(labels.GenerateKey)] },
                new Span
                {
                    Ref = _generateLabelBusyRef,
                    Children = [_lumen ? ArcSpecialAiParts.Glyph(ArcIcons.LoaderCircle,
                        EffectiveMotionLevel == ArcMotionLevel.Full ? "size-4 animate-arc-spin" : "size-4") : new UIText(labels.Creating)],
                },
                new Span { Ref = _generateLabelReadyRef, Children = [new UIText(labels.NewKey)] },
                new Span { Ref = _generateLabelFailedRef, Children = [new UIText(labels.TryAgain)] },
            ],
        };
        generateBtn.Attributes["data-slot"] = "arc-install-snippet-generate-key";

        var step2Accessory = new Div
        {
            Class = "inline-flex items-center gap-1.5",
            Children = [maskBtn, generateBtn],
        };

        // Step 2 footer: retained key status line
        var keyStatusSurface = new DrawingSurface(ctx =>
            _keyStatusEngine.Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, ctx.TextEngine))
        {
            Ref = _keyStatusSurfaceRef,
            Class = "mt-2 block w-full h-[20px]",
        };
        keyStatusSurface.Attributes["data-slot"] = "arc-install-snippet-key-status";
        keyStatusSurface.Attributes["role"] = "img";

        // Build the 3 numbered steps
        var stepNodes = new NodeList();
        for (int i = 0; i < s_steps.Length; i++)
        {
            int idx = i;
            var step = s_steps[i];
            bool isLast = i == s_steps.Length - 1;
            string copySlot = step switch
            {
                InstallSnippetStep.Install => "arc-install-snippet-copy-install",
                InstallSnippetStep.Key => "arc-install-snippet-copy-key",
                _ => "arc-install-snippet-copy-code",
            };

            var markerSurface = new DrawingSurface(ctx =>
                _markers[idx].Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, ctx.TextEngine))
            {
                Ref = _stepMarkerSurfaceRefs[idx],
                Class = "w-6 shrink-0 self-stretch",
            };
            markerSurface.Attributes["aria-hidden"] = "true";

            var descSurface = new DrawingSurface(ctx =>
                _descEngines[idx].Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, ctx.TextEngine))
            {
                Ref = _stepDescSurfaceRefs[idx],
                Class = "mt-0.5 block w-full h-[20px]",
            };
            descSurface.Attributes["role"] = "img";

            var fileSurface = new DrawingSurface(ctx =>
                _fileEngines[idx].Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, ctx.TextEngine))
            {
                Ref = _stepFileSurfaceRefs[idx],
                Class = "block flex-1 h-[20px] min-w-0",
            };
            fileSurface.Attributes["role"] = "img";

            var copySurface = new DrawingSurface(ctx =>
                _copyEngines[idx].Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette))
            {
                Ref = _stepCopySurfaceRefs[idx],
                Class = "block size-4 pointer-events-none",
            };
            copySurface.Attributes["aria-hidden"] = "true";

            var copyBtn = new UIButton
            {
                Ref = _stepCopyBtnRefs[idx],
                Class = "inline-flex size-7 items-center justify-center rounded-[7px] bg-transparent border-0 hover:bg-surface cursor-pointer shrink-0",
                OnClick = _ => CopyStep(step),
                OnPointerEnter = _ => { _copyEngines[idx].SetHovered(true); InvalidateSurface(_stepCopySurfaceRefs[idx]); },
                OnPointerLeave = _ => { _copyEngines[idx].SetHovered(false); InvalidateSurface(_stepCopySurfaceRefs[idx]); },
                Children = [copySurface],
            };
            copyBtn.Attributes["data-slot"] = copySlot;
            copyBtn.Attributes["aria-label"] = labels.CopyOf(step);

            var codeSurface = new DrawingSurface(ctx =>
                _codeEngines[idx].Paint(ctx.DrawingContext, new Rect(0f, 0f, ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, ctx.TextEngine))
            {
                Ref = _stepCodeSurfaceRefs[idx],
                Class = "block w-full h-[44px]",
            };
            codeSurface.Attributes["role"] = "img";
            codeSurface.Attributes["data-slot"] = "arc-install-snippet-code";

            if (_lumen)
            {
                stepNodes.Add(QuickStartStep(i, markerSurface, descSurface, fileSurface, copyBtn, codeSurface, pmWrapper, generateBtn));
                continue;
            }

            var titleRowChildren = new NodeList
            {
                new UIText(labels.TitleOf(step)) { Class = "text-[14px] font-medium leading-[20px] text-foreground truncate" },
            };
            if (step == InstallSnippetStep.Install)
            {
                titleRowChildren.Add(pmWrapper);
            }
            else if (step == InstallSnippetStep.Key)
            {
                titleRowChildren.Add(step2Accessory);
            }

            var bodyChildren = new NodeList
            {
                new Div
                {
                    Class = "flex min-h-[28px] items-center justify-between gap-3",
                    Children = titleRowChildren,
                },
                descSurface,
                new Div
                {
                    Class = "mt-2.5 flex flex-col overflow-hidden rounded-[12px] border border-border-subtle bg-surface-muted",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex h-9 items-center justify-between gap-2 border-b border-border-subtle pl-3 pr-1.5",
                            Children = [fileSurface, copyBtn],
                        },
                        new Div
                        {
                            Class = "overflow-x-auto",
                            Children = [codeSurface],
                        },
                    ],
                },
            };

            if (step == InstallSnippetStep.Key)
            {
                bodyChildren.Add(keyStatusSurface);
            }

            var stepRow = new Div
            {
                Key = "step-" + idx.ToString(CultureInfo.InvariantCulture),
                Ref = _stepElRefs[idx],
                Class = isLast ? "flex items-stretch gap-3.5" : "flex items-stretch gap-3.5 pb-5",
                Children =
                [
                    markerSurface,
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 flex-col",
                        Children = bodyChildren,
                    },
                ],
            };
            stepRow.Attributes["data-slot"] = "arc-install-snippet-step";
            stepRow.Attributes["data-step"] = step.ToString().ToLowerInvariant();
            stepRow.Attributes["aria-label"] = labels.StepName(i + 1, s_steps.Length);
            stepNodes.Add(stepRow);
        }

        // Version badge
        var versionBadge = new Span
        {
            Ref = _versionRef,
            Class = "inline-flex shrink-0 items-center rounded-pill border border-border-subtle px-2 py-0.5 font-mono text-[12px] text-muted tabular-nums",
            Children = [new UIText(_version ?? string.Empty)],
        };
        versionBadge.Attributes["data-slot"] = "arc-install-snippet-version";

        // Polite screen-reader live region
        var announcer = new Span
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        if (_lumen) return QuickStartCard(fwTabTrack, stepNodes, announcer);

        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                // Header
                new Div
                {
                    Class = "flex items-start justify-between gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 flex-col gap-0.5",
                            Children =
                            [
                                new UIText(_title) { Class = "text-[16px] font-medium leading-[24px] text-foreground" },
                                new UIText(_description) { Class = "text-[13px] leading-[20px] text-muted" },
                            ],
                        },
                        versionBadge,
                    ],
                },
                // Framework tabs
                new Div
                {
                    Class = "mt-4 flex items-center",
                    Children = [fwTabTrack],
                },
                // Three numbered steps
                new Div
                {
                    Class = "mt-5 flex flex-col",
                    Children = stepNodes,
                },
                announcer,
            ],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-install-snippet",
            "flex w-full max-w-[640px] flex-col rounded-[20px] border border-border bg-surface p-6 shadow-resting",
            Class,
            Rest);
    }
}
