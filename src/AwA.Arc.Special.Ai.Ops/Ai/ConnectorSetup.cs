using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A "Connect your tools" card for an AI assistant (1:1 fidelity rebuild of official <c>TKCode.Arc.ConnectorSetup</c>)
/// engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>60 px fixed-height rows with 36 px <see cref="ConnectorMark"/> tiles, single-line retained status surfaces (crossfade 100 ms out / 160 ms in + 2 px rise, inline spinner, right-aligned tabular rolling sync counter in reserved width, or Danger <c>CircleAlert</c> error), and 2 px bottom progress hairlines.</item>
///   <item>Multi-step OAuth connect flow (<c>Redirecting → Authorizing → Syncing → Connected</c>) via custom <see cref="ConnectHandler"/> or deterministic <see cref="UIClock"/>-driven simulation, with Cancel, Retry on failure, spring-expanding scope details drawer, and two-step inline Disconnect confirmation (focusing Cancel first; Escape cancels).</item>
///   <item>Zero-DOM-rebuild search filtering across name, description, account, and keywords, optional scripted <see cref="Simulation"/> auto-play that halts on first interaction, polite live-region announcements, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.</item>
/// </list>
/// </summary>
public sealed partial class ConnectorSetup : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _searchWrapRef = new();
    private readonly Ref<Element> _searchInputRef = new();
    private readonly Ref<Element> _emptyRef = new();
    private readonly Ref<Element> _announcerRef = new();

    private readonly List<ConnectorSetupRowController> _rows = new();
    private readonly List<string> _announcementHistory = new();
    internal ConnectorIconCache IconCache { get; } = new();

    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;

    private IDisposable? _animLoop;
    private TimeSpan _lastFrameTime;
    private bool _hasLastFrameTime;
    private bool _themeSubscribed;

    // Scripted AutoPlay state
    private IDisposable? _scriptTimer;
    private DemoViewport? _scriptViewport;
    private bool _scriptPlaying;
    private bool _scriptPlayed;
    private int _scriptStepIndex;

    // Backing fields with explicit-set tracking (allows new ConnectorSetup() to show rich default showcase,
    // while new ConnectorSetup { Simulation = null } explicitly lists 0 apps matching TKCode.Arc).
    private IReadOnlyList<ConnectorApp>? _connectors;
    private bool _connectorsExplicit;
    private ConnectorSetupSimulation? _simulation;
    private bool _simulationExplicit;
    private ConnectorSetupSimulation? _cachedDefaultSim;
    private IReadOnlyList<string>? _connectedIds;
    private string _searchText = string.Empty;
    private IReadOnlyList<ConnectorApp>? _builtApps;
    private ConnectorSetupLabels? _customLabels;
    public ConnectorSetup()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = OnThemeChanged;
    }

    // ---- Public Properties (100% backward compatible + 1:1 TKCode.Arc API) ----

    /// <summary>The card's heading; <see cref="ConnectorSetupLabels.Title"/> ("Connect your tools") when null.</summary>
    public string? Title { get; set; }

    /// <summary>The line under the heading; built from <see cref="EffectiveAssistantName"/> when null.</summary>
    public string? Description { get; set; }

    /// <summary>The apps to list. Null lists <see cref="Simulation"/>'s apps (or the default Atlas showcase when neither is set).</summary>
    public IReadOnlyList<ConnectorApp>? Connectors
    {
        get => _connectors;
        set
        {
            _connectors = value;
            _connectorsExplicit = true;
        }
    }

    /// <summary>The simulation apps &amp; scripted run used when <see cref="Connectors"/> is null. Set explicitly to null to list no apps.</summary>
    public ConnectorSetupSimulation? Simulation
    {
        get => _simulation;
        set
        {
            _simulation = value;
            _simulationExplicit = true;
        }
    }

    /// <summary>Initial or controlled ids of connected apps.</summary>
    public IReadOnlyList<string>? ConnectedIds
    {
        get => _connectedIds;
        set => _connectedIds = value;
    }

    /// <summary>Runs your OAuth flow for an app. Null simulates it (nothing is sent).</summary>
    public ConnectorSetupConnectHandler? ConnectHandler { get; set; }

    /// <summary>Revokes access after the inline confirmation. Null simulates it.</summary>
    public ConnectorSetupDisconnectHandler? DisconnectHandler { get; set; }

    /// <summary>The assistant's name used in description, scopes heading, confirmation, and footer.</summary>
    public string? AssistantName { get; set; }

    /// <summary>Shows the search field.</summary>
    public bool IsSearchable { get; set; } = true;

    /// <summary>The search field's placeholder; "Search apps" when null.</summary>
    public string? SearchPlaceholder { get; set; }

    /// <summary>Current search filter text (matches name, description, account, and keywords).</summary>
    public string? SearchText
    {
        get => _searchText;
        set
        {
            string next = value ?? string.Empty;
            if (string.Equals(_searchText, next, StringComparison.Ordinal)) return;
            _searchText = next;
            if (IsMounted)
            {
                if (_searchInputRef.Current is { } inputEl)
                {
                    ArcSpecialAiParts.SyncInput(inputEl, next);
                }
                ApplyFilter();
            }
        }
    }

    /// <summary>
    /// Plays the <see cref="Simulation"/>'s scripted run once mounted. Stops at the first pointer or key interaction.
    /// Null plays when <see cref="Simulation"/> is explicitly provided and <see cref="ConnectHandler"/> is null.
    /// </summary>
    public bool? AutoPlay { get; set; }

    /// <summary>Optional custom footer (string or <see cref="Node"/>); a short privacy note when null.</summary>
    public object? Footer { get; set; }

    /// <summary>Shows the footer with lock glyph.</summary>
    public bool IsFooterVisible { get; set; } = true;

    /// <summary>All localized strings and formatters.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ConnectorSetupLabels Labels
    {
        get => _customLabels ?? ConnectorSetupLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set
        {
            if (ReferenceEquals(_customLabels, value)) return;
            _customLabels = value;
            if (IsMounted)
            {
                _ = _customLabels is null ? ConnectorSetupLabels.FromLocalization(ArcLocalization.ResolveManager(this)) : null;
                for (int i = 0; i < _rows.Count; i++)
                {
                    _rows[i].SyncVisuals(animate: false);
                }
            }
        }
    }

    /// <summary>Per-instance motion override (Full / Reduced / Off); inherits theme motion level when null.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked when an app finishes connecting (backward compatible callback).</summary>
    public Action<ConnectorApp>? OnConnected { get; set; }

    /// <summary>Invoked when an app finishes connecting with its full <see cref="ConnectorConnectResult"/>.</summary>
    public Action<ConnectorApp, ConnectorConnectResult>? OnAppConnected { get; set; }

    /// <summary>Invoked when an app is disconnected.</summary>
    public Action<ConnectorApp>? OnDisconnected { get; set; }

    /// <summary>Invoked with the updated list of connected ids after connect or disconnect finishes.</summary>
    public Action<IReadOnlyList<string>>? OnConnectedIdsChanged { get; set; }

    /// <summary>Invoked when the user types in the search field.</summary>
    public Action<string>? OnSearchTextChanged { get; set; }

    /// <summary>Invoked once mounted with this component instance (useful for imperative control &amp; tests).</summary>
    public Action<ConnectorSetup>? OnReady { get; set; }

    /// <summary>Optional extra CSS classes on the outer card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- Effective / Internal Inspection Properties ----

    internal ConnectorSetupLabels EffectiveLabels =>
        _customLabels ?? ConnectorSetupLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private ConnectorSetupSimulation? EffectiveSimulation
    {
        get
        {
            if (_connectorsExplicit && _connectors is not null) return null;
            if (_simulationExplicit) return _simulation;
            return _cachedDefaultSim ??= ConnectorSetupSimulation.CreateDefault();
        }
    }

    internal bool ShowsSimulation => _connectors is null && EffectiveSimulation is not null;

    internal bool IsSimulated => ConnectHandler is null;

    internal string EffectiveAssistantName => AssistantName ?? (ShowsSimulation ? EffectiveSimulation!.AssistantName : null) ?? string.Empty;

    internal IReadOnlyList<ConnectorApp> EffectiveConnectors => _connectors ?? EffectiveSimulation?.Apps ?? Array.Empty<ConnectorApp>();

    internal bool EffectiveAutoPlay
    {
        get
        {
            if (!ShowsSimulation) return false;
            if (AutoPlay.HasValue) return AutoPlay.Value;
            // Only auto-play by default when caller explicitly supplied a Simulation and no ConnectHandler
            return _simulationExplicit && _simulation is not null && ConnectHandler is null;
        }
    }

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _animLoop is not null;
    internal bool IsAutoPlaying => _scriptPlaying;
    internal IReadOnlyList<ConnectorSetupRowController> Rows => _rows;
    internal string? LastAnnouncement => _announcementHistory.Count > 0 ? _announcementHistory[^1] : null;
    internal IReadOnlyList<string> AnnouncementHistory => _announcementHistory;

    internal ConnectorSetupRowController? Find(string id)
    {
        for (int i = 0; i < _rows.Count; i++)
        {
            if (string.Equals(_rows[i].App.Id, id, StringComparison.Ordinal))
            {
                return _rows[i];
            }
        }
        return null;
    }

    // ---- Public Imperative API (1:1 TKCode.Arc) ----

    /// <summary>Returns the current phase of an app, or <see cref="ConnectorPhase.Idle"/> for an unknown id.</summary>
    public ConnectorPhase GetPhase(string id) => Find(id)?.Phase ?? ConnectorPhase.Idle;

    /// <summary>Starts connecting an app (Idle or Failed). Does nothing while busy or already connected.</summary>
    public void StartConnect(string id)
    {
        if (Find(id) is { Phase: ConnectorPhase.Idle or ConnectorPhase.Failed } row)
        {
            bool needsApproval = Workspace && IsSimulated && id == "salesforce" && !_approvalRequested;
            StartConnectRow(row, needsApproval ? "Needs admin approval" : null, onDone: null);
        }
    }

    /// <summary>Cancels a running connect: cancels the handler token and returns the row to Idle.</summary>
    public void CancelConnect(string id)
    {
        if (Find(id) is not { IsBusy: true } row) return;
        CancelRow(row);
        row.SetIdle(animate: true);
        Announce(EffectiveLabels.AnnounceCancelled(row.App.Name), IsSimulated);
    }

    /// <summary>Opens or closes the access details of a connected app.</summary>
    public void SetAccessOpen(string id, bool open)
    {
        if (Find(id) is not { } target) return;
        if (Workspace && open && target.Phase == ConnectorPhase.Connected)
        {
            foreach (var row in _rows)
                if (row != target && row.IsExpanded) row.SetExpanded(false);
        }
        target.SetExpanded(open, animate: true);
    }

    /// <summary>Whether the access details of an app are open.</summary>
    public bool IsAccessOpen(string id) => Find(id)?.IsExpanded == true;

    /// <summary>Revokes access to a connected app.</summary>
    public void Disconnect(string id)
    {
        if (Find(id) is { Phase: ConnectorPhase.Connected } row)
        {
            StartDisconnectRow(row);
        }
    }

    /// <summary>Stops the scripted AutoPlay run; any in-flight connect finishes normally.</summary>
    public void StopAutoPlay()
    {
        _scriptPlayed = true;
        _scriptPlaying = false;
        _scriptViewport?.Cancel();
        _scriptViewport = null;
        _scriptTimer?.Dispose();
        _scriptTimer = null;
    }

    /// <summary>Returns the currently connected app ids in list order (preserving any unlisted ids from <see cref="ConnectedIds"/>).</summary>
    public IReadOnlyList<string> CurrentConnectedIds()
    {
        var ids = new List<string>(_rows.Count);
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r.Phase is ConnectorPhase.Connected or ConnectorPhase.Disconnecting)
            {
                ids.Add(r.App.Id);
            }
        }
        if (_connectedIds is { } previous)
        {
            for (int i = 0; i < previous.Count; i++)
            {
                string pid = previous[i];
                if (Find(pid) is null && !ids.Contains(pid))
                {
                    ids.Add(pid);
                }
            }
        }
        return ids;
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].SyncVisuals(animate: false);
        }
        ApplyFilter();
        OnReady?.Invoke(this);
        MaybeStartAutoPlay();
    }

    protected override void OnUnmount()
    {
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        StopAutoPlay();
        StopAnimationLoop();
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (row.IsBusy)
            {
                CancelRow(row);
                row.SetIdle(animate: false);
            }
            else if (row.Phase == ConnectorPhase.Disconnecting)
            {
                CancelRow(row);
                row.SetConnected(row.Account, row.Scopes, row.Total, animate: false);
            }
            else
            {
                CancelRow(row);
            }
        }
        IconCache.Clear();
    }

    private void OnThemeChanged(ArcThemeState state)
    {
        if (!IsMounted) return;
        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].InvalidateSurfaces();
        }
        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].SnapAll();
            }
        }
        EnsureAnimationLoop();
    }

    // ---- Build (Called ONLY on mount or structural list change — 0 per-frame calls!) ----

    private void EnsureRowsBuilt()
    {
        var apps = EffectiveConnectors;
        if (ReferenceEquals(_builtApps, apps) && _rows.Count == apps.Count)
        {
            return;
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            CancelRow(_rows[i]);
        }
        _rows.Clear();
        _builtApps = apps;

        var initialConnected = InitialConnectedSet();
        for (int i = 0; i < apps.Count; i++)
        {
            var app = apps[i];
            var ctrl = new ConnectorSetupRowController(this, app);
            if (initialConnected.Contains(app.Id))
            {
                ctrl.SetConnected(app.Account, app.Scopes ?? Array.Empty<string>(), app.SyncCount, animate: false);
            }
            else
            {
                ctrl.SetIdle(animate: false);
            }
            _rows.Add(ctrl);
        }
    }

    private HashSet<string> InitialConnectedSet()
    {
        if (_connectedIds is { } ids)
        {
            return new HashSet<string>(ids, StringComparer.Ordinal);
        }
        if (ShowsSimulation && EffectiveSimulation?.Connected is { } simConnected)
        {
            return new HashSet<string>(simConnected, StringComparer.Ordinal);
        }
        return new HashSet<string>(StringComparer.Ordinal);
    }

    protected override Node Build()
    {
        BuildCount++;
        _ = _customLabels is null ? ConnectorSetupLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureRowsBuilt();
        if (IsMounted)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _rows[i].SyncVisuals(animate: false);
            }
        }

        var labels = EffectiveLabels;
        string assistant = EffectiveAssistantName;
        string titleText = Title ?? labels.Title;
        string descText = Description ?? labels.Description(assistant);
        string placeholder = SearchPlaceholder ?? labels.SearchPlaceholder;

        var cardChildren = new NodeList
        {
            // Heading (16/24 medium)
            new UIText(titleText)
            {
                Class = "truncate text-base font-medium leading-6 text-foreground",
            },
            // Description (14/20, 4px under heading)
            new UIText(descText)
            {
                Class = "mt-1 text-sm leading-5 text-secondary",
            },
        };

        if (Workspace)
        {
            cardChildren = [new WorkspaceHeading { Owner = this, Title = titleText }];
        }

        // Search field
        if (IsSearchable)
        {
            var searchInput = new UIInput
            {
                Ref = _searchInputRef,
                Value = _searchText,
                Placeholder = placeholder,
                AriaLabel = placeholder,
                Class = Workspace ? "h-[38px] flex-1 bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none"
                    : "h-8 flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                OnInput = e =>
                {
                    StopAutoPlay();
                    _searchText = e.Value ?? string.Empty;
                    OnSearchTextChanged?.Invoke(_searchText);
                    ApplyFilter();
                },
                OnKeyDown = e =>
                {
                    if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _searchText.Length > 0)
                    {
                        _searchText = string.Empty;
                        if (_searchInputRef.Current is { } el)
                        {
                            ArcSpecialAiParts.SyncInput(el, string.Empty);
                        }
                        OnSearchTextChanged?.Invoke(string.Empty);
                        ApplyFilter();
                        e.StopPropagation();
                    }
                },
            };
            searchInput.Attributes["data-slot"] = "arc-connector-setup-search";

            cardChildren.Add(new Div
            {
                Ref = _searchWrapRef,
                Class = Workspace
                    ? "mt-4 flex items-center gap-3 rounded-[14px] border border-border px-3 focus-within:ring-2 focus-within:ring-focus-ring"
                    : "mt-4 flex items-center gap-2 rounded-control border border-border bg-surface-muted/40 px-2.5 focus-within:ring-2 focus-within:ring-focus-ring",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                    searchInput,
                ],
            });
        }

        // Rows list
        var rowNodes = new NodeList(_rows.Count);
        for (int i = 0; i < _rows.Count; i++)
        {
            rowNodes.Add(_rows[i].BuildRowNode(i));
        }

        var listDiv = new Div
        {
            Class = "mt-2 flex w-full flex-col",
            Children = rowNodes,
        };
        listDiv.Attributes["role"] = "list";
        cardChildren.Add(listDiv);

        // Empty search message
        var emptyText = new UIText(labels.NoMatches(_searchText.Trim()))
        {
            Ref = _emptyRef,
            Class = "my-4 text-center text-sm text-muted truncate",
        };
        emptyText.Attributes["data-slot"] = "arc-connector-setup-empty";
        emptyText.Attributes["style"] = "display:none;";
        cardChildren.Add(emptyText);

        // Footer with lock icon
        if (IsFooterVisible)
        {
            Node footerContent = Footer switch
            {
                Node n => n,
                string s => new UIText(s) { Class = "text-xs leading-4 text-muted" },
                _ => new UIText(labels.Footer(assistant)) { Class = "text-xs leading-4 text-muted" },
            };

            var footerRow = new Div
            {
                Class = "mt-3 flex items-start gap-2",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Lock, "mt-px size-3.5 shrink-0 text-muted pointer-events-none"),
                    new Div { Class = "min-w-0 flex-1", Children = [footerContent] },
                ],
            };
            footerRow.Attributes["data-slot"] = "arc-connector-setup-footer";
            cardChildren.Add(footerRow);
        }

        // Hidden polite live region for screen-reader announcements
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["data-slot"] = "arc-connector-setup-announcer";
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        cardChildren.Add(announcer);

        if (Workspace)
        {
            cardChildren.Add(new DrawingSurface(static _ => { })
            {
                Class = "absolute inset-x-0 top-0 h-px pointer-events-none",
                OnContentBoxChanged = (box, _) => LayoutWorkspace(box.Width),
            });
            if (IsSimulated) cardChildren.Add(new WorkspaceConsent { Owner = this });
        }

        var root = new Div
        {
            Ref = _rootRef,
            OnPointerDown = _ => StopAutoPlay(),
            OnKeyDown = _ => StopAutoPlay(),
            Children = cardChildren,
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = titleText;

        return ArcSpecialAiParts.Style(
            root,
            "arc-connector-setup",
            Workspace ? "relative flex w-full max-w-[520px] flex-col rounded-[20px] border border-border bg-surface px-2 pt-5 pb-[6px] text-foreground"
                : "flex w-full max-w-[520px] flex-col rounded-[20px] border border-border bg-surface px-5 pt-5 pb-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    // ---- Zero-DOM-Rebuild Search Filtering ----

    internal static bool Matches(ConnectorSetupRowController row, string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        string q = query.Trim();
        bool Has(string? s) => !string.IsNullOrEmpty(s) && s.Contains(q, StringComparison.OrdinalIgnoreCase);

        var app = row.App;
        if (Has(app.Name) || Has(app.Description) || Has(row.Account ?? app.Account)) return true;
        if (app.Keywords is { Count: > 0 } kws)
        {
            for (int i = 0; i < kws.Count; i++)
            {
                if (Has(kws[i])) return true;
            }
        }
        return false;
    }

    private void ApplyFilter()
    {
        string q = _searchText;
        int visible = 0;
        for (int i = 0; i < _rows.Count; i++)
        {
            bool match = Matches(_rows[i], q);
            _rows[i].IsVisible = match;
            if (match) visible++;
        }

        int pos = 0;
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            if (r.IsVisible)
            {
                pos++;
                r.IsFirstVisible = pos == 1;
                if (r.RowRef.Current is { } rowEl)
                {
                    rowEl.SetStyleOverride("display", "flex");
                    rowEl.SetAttributeOverride("aria-posinset", pos.ToString(CultureInfo.InvariantCulture));
                    rowEl.SetAttributeOverride("aria-setsize", visible.ToString(CultureInfo.InvariantCulture));
                }
                if (r.DividerRef.Current is { } divEl)
                {
                    divEl.SetStyleOverride("display", Workspace || r.IsFirstVisible ? "none" : "block");
                }
            }
            else
            {
                r.IsFirstVisible = false;
                r.RowRef.Current?.SetStyleOverride("display", "none");
            }
        }

        if (_emptyRef.Current is { } emptyEl)
        {
            bool showEmpty = visible == 0 && _rows.Count > 0;
            emptyEl.SetStyleOverride("display", showEmpty ? "block" : "none");
            emptyEl.SetAttributeOverride("aria-label", EffectiveLabels.NoMatches(q.Trim()));
        }
    }

    // ---- Connect & Disconnect Flows (Custom Async Handler OR Deterministic UIClock Simulation) ----

    private static void CancelRow(ConnectorSetupRowController row)
    {
        row.Run++;
        row.OnSimComplete = null;
        row.SimTimer?.Dispose();
        row.SimTimer = null;
        var cts = row.Cts;
        row.Cts = null;
        if (cts is not null)
        {
            try { cts.Cancel(); } catch { }
            cts.Dispose();
        }
    }

    private void StartConnectRow(ConnectorSetupRowController row, string? failure, Action? onDone)
    {
        CancelRow(row);
        int run = row.Run;
        var handler = ConnectHandler;
        bool simulated = handler is null;

        row.BeginConnect(animate: true);
        Announce(EffectiveLabels.AnnounceConnecting(row.App.Name), simulated);

        if (handler is not null)
        {
            _ = RunCustomConnectAsync(row, handler, run, onDone);
            return;
        }

        // Deterministic UIClock-driven simulated OAuth flow
        var clock = Root?.Clock;
        if (clock is null)
        {
            if (failure is not null)
            {
                row.SetFailed(failure, animate: false);
                Announce(EffectiveLabels.AnnounceFailed(row.App.Name, failure), simulated: true);
            }
            else
            {
                long total = row.App.SyncCount is { } c && c > 0 ? c : 400;
                FinishConnectSuccess(row, new ConnectorConnectResult
                {
                    Account = row.App.Account,
                    Scopes = row.App.Scopes ?? Array.Empty<string>(),
                    Synced = total,
                }, simulated: true);
            }
            onDone?.Invoke();
            return;
        }

        row.OnSimComplete = onDone;
        row.SimTimer = ScheduleSimulation(clock, Workspace ? TimeSpan.FromMilliseconds(460) : ConnectorSetupSimulatedFlow.RedirectTime, () =>
        {
            row.SimTimer = null;
            if (!IsMounted || row.Run != run) return;
            row.Report(ConnectorPhase.Authorizing, null, null);

            row.SimTimer = ScheduleSimulation(clock, Workspace ? TimeSpan.FromMilliseconds(480) : ConnectorSetupSimulatedFlow.AuthorizeTime, () =>
            {
                row.SimTimer = null;
                if (!IsMounted || row.Run != run) return;
                if (failure is not null)
                {
                    var cb = row.OnSimComplete;
                    row.OnSimComplete = null;
                    if (Workspace && row.App.Id == "salesforce") _approvalRequested = true;
                    row.SetFailed(failure, animate: true);
                    Announce(EffectiveLabels.AnnounceFailed(row.App.Name, failure), simulated: true);
                    cb?.Invoke();
                    return;
                }

                long total = row.App.SyncCount is { } c && c > 0 ? c : 400;
                int tick = 0;
                int tickCount = Workspace ? 24 : ConnectorSetupSimulatedFlow.SyncTicks;
                row.Report(ConnectorPhase.Syncing, 0, total);
                Action? scheduleTick = null;
                scheduleTick = () =>
                {
                    row.SimTimer = ScheduleSimulation(clock, ConnectorSetupSimulatedFlow.SyncTick, () =>
                    {
                        row.SimTimer = null;
                        if (!IsMounted || row.Run != run) return;
                        tick++;
                        if (tick < tickCount)
                        {
                            row.Report(ConnectorPhase.Syncing, total * tick / tickCount, total);
                            scheduleTick!();
                        }
                        else
                        {
                            row.Report(ConnectorPhase.Syncing, total, total);
                            var cb = row.OnSimComplete;
                            row.OnSimComplete = null;
                            FinishConnectSuccess(row, new ConnectorConnectResult
                            {
                                Account = row.App.Account,
                                Scopes = row.App.Scopes ?? Array.Empty<string>(),
                                Synced = total,
                            }, simulated: true);
                            cb?.Invoke();
                        }
                    });
                };
                scheduleTick();
            });
        });
    }

    private async Task RunCustomConnectAsync(
        ConnectorSetupRowController row,
        ConnectorSetupConnectHandler handler,
        int run,
        Action? onDone)
    {
        var cts = new CancellationTokenSource();
        row.Cts = cts;
        var context = new ConnectorConnectContext(cts.Token, (phase, synced, total) =>
        {
            if (IsMounted && row.Run == run && !cts.IsCancellationRequested)
            {
                row.Report(phase, synced, total);
            }
        });

        try
        {
            var result = await handler(row.App, context);
            if (!IsMounted || row.Run != run) return;
            ReleaseCts(row, cts);
            result ??= new ConnectorConnectResult();
            FinishConnectSuccess(row, result, simulated: false);
            onDone?.Invoke();
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested || row.Run != run)
        {
            // CancelConnect already returned the row to Idle.
        }
        catch (Exception ex)
        {
            if (!IsMounted || row.Run != run) return;
            ReleaseCts(row, cts);
            string reason = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.ConnectFailed : ex.Message;
            row.SetFailed(reason, animate: true);
            Announce(EffectiveLabels.AnnounceFailed(row.App.Name, reason), simulated: false);
            onDone?.Invoke();
        }
    }

    private void FinishConnectSuccess(ConnectorSetupRowController row, ConnectorConnectResult result, bool simulated)
    {
        var scopes = result.Scopes ?? row.App.Scopes ?? Array.Empty<string>();
        long? synced = result.Synced ?? (row.Phase == ConnectorPhase.Syncing && row.Synced > 0 ? row.Synced : row.App.SyncCount);
        var finished = new ConnectorConnectResult
        {
            Account = result.Account ?? row.App.Account,
            Scopes = scopes,
            Synced = synced,
        };
        row.SetConnected(finished.Account, scopes, finished.Synced, animate: true);
        Announce(EffectiveLabels.AnnounceConnected(row.App.Name, row.ConnectedDetail()), simulated);
        WriteConnectedIds();
        OnConnected?.Invoke(row.App);
        OnAppConnected?.Invoke(row.App, finished);
    }

    private void StartDisconnectRow(ConnectorSetupRowController row)
    {
        CancelRow(row);
        int run = row.Run;
        var handler = DisconnectHandler;
        bool simulated = handler is null;

        row.SetDisconnecting(animate: true);

        if (handler is not null)
        {
            _ = RunCustomDisconnectAsync(row, handler, run);
            return;
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            FinishDisconnectSuccess(row, simulated: true);
            return;
        }

        row.SimTimer = ScheduleSimulation(clock, Workspace ? TimeSpan.FromMilliseconds(460) : ConnectorSetupSimulatedFlow.DisconnectTime, () =>
        {
            row.SimTimer = null;
            if (!IsMounted || row.Run != run) return;
            FinishDisconnectSuccess(row, simulated: true);
        });
    }

    private async Task RunCustomDisconnectAsync(
        ConnectorSetupRowController row,
        ConnectorSetupDisconnectHandler handler,
        int run)
    {
        var cts = new CancellationTokenSource();
        row.Cts = cts;
        try
        {
            await handler(row.App, cts.Token);
            if (!IsMounted || row.Run != run) return;
            ReleaseCts(row, cts);
            FinishDisconnectSuccess(row, simulated: false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested || row.Run != run)
        {
        }
        catch (Exception ex)
        {
            if (!IsMounted || row.Run != run) return;
            ReleaseCts(row, cts);
            row.SetConnected(row.Account, row.Scopes, row.Total, animate: true);
            string reason = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.ConnectFailed : ex.Message;
            Announce(EffectiveLabels.AnnounceFailed(row.App.Name, reason), simulated: false);
        }
    }

    private void FinishDisconnectSuccess(ConnectorSetupRowController row, bool simulated)
    {
        row.SetIdle(animate: true);
        Announce(EffectiveLabels.AnnounceDisconnected(row.App.Name), simulated);
        WriteConnectedIds();
        OnDisconnected?.Invoke(row.App);
    }

    private static void ReleaseCts(ConnectorSetupRowController row, CancellationTokenSource cts)
    {
        if (ReferenceEquals(row.Cts, cts))
        {
            row.Cts = null;
        }
        cts.Dispose();
    }

    private void WriteConnectedIds()
    {
        var ids = CurrentConnectedIds();
        _connectedIds = ids;
        if (Workspace) _connectedCount.Value = _rows.Count(r => r.Phase == ConnectorPhase.Connected);
        OnConnectedIdsChanged?.Invoke(ids);
    }

    // ---- Scripted AutoPlay ----

    private void MaybeStartAutoPlay()
    {
        if (!EffectiveAutoPlay || _scriptPlayed || _scriptPlaying) return;
        var steps = EffectiveSimulation?.Steps;
        if (steps is null || steps.Count == 0) return;

        _scriptPlayed = true;
        _scriptPlaying = true;
        _scriptStepIndex = 0;
        ScheduleNextScriptStep();
    }

    private IDisposable ScheduleSimulation(UIClock clock, TimeSpan delay, Action callback) =>
        _scriptPlaying && !DemoViewport.Enabled
            ? AiVisibleTimer.Schedule(Root, _rootRef, delay, callback)!
            : clock.Schedule(delay, callback);

    private void ScheduleNextScriptStep()
    {
        if (!_scriptPlaying || !IsMounted) return;
        var steps = EffectiveSimulation?.Steps;
        if (steps is null || _scriptStepIndex >= steps.Count)
        {
            _scriptPlaying = false;
            return;
        }

        var step = steps[_scriptStepIndex++];
        if (step is null)
        {
            ScheduleNextScriptStep();
            return;
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            ExecuteScriptStep(step);
            return;
        }

        _scriptTimer?.Dispose();
        Action onStepPause = () =>
        {
            _scriptTimer = null;
            if (!_scriptPlaying || !IsMounted) return;
            // Only defer the next scripted connection. In-flight operations,
            // user actions and custom providers keep their existing deadlines.
            if (DemoViewport.Enabled && IsSimulated &&
                (_scriptViewport = new(_rootRef, RunStep)).WaitIfHidden(Root))
                return;

            RunStep();
        };
        _scriptTimer = DemoViewport.Enabled
            ? clock.Schedule(step.Pause, onStepPause)
            : AiVisibleTimer.Schedule(Root, _rootRef, step.Pause, onStepPause);

        void RunStep()
        {
            _scriptViewport = null;
            if (_scriptPlaying && IsMounted) ExecuteScriptStep(step);
        }
    }

    private void ExecuteScriptStep(ConnectorSetupSimulationStep step)
    {
        if (Find(step.AppId) is { Phase: ConnectorPhase.Idle or ConnectorPhase.Failed } row)
        {
            StartConnectRow(row, step.Failure, () =>
            {
                if (_scriptPlaying && IsMounted)
                {
                    ScheduleNextScriptStep();
                }
            });
        }
        else
        {
            ScheduleNextScriptStep();
        }
    }

    // ---- Single Shared UIClock Animation Loop (0 idle timers when settled!) ----

    internal void EnsureAnimationLoop()
    {
        if (!IsMounted) return;
        var level = EffectiveMotionLevel;
        bool anyAnimating = false;
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].IsAnimating(level))
            {
                anyAnimating = true;
                break;
            }
        }

        if (!anyAnimating)
        {
            StopAnimationLoop();
            return;
        }

        if (_animLoop is not null) return;
        if (Root?.Clock is not { } clock) return;

        _lastFrameTime = clock.Now;
        _hasLastFrameTime = true;
        _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
    }

    private void StopAnimationLoop()
    {
        _animLoop?.Dispose();
        _animLoop = null;
        _hasLastFrameTime = false;
    }

    private void StepFrame()
    {
        _animLoop = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            StopAnimationLoop();
            return;
        }
        if (!DemoViewport.Enabled && _scriptPlaying && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _animLoop))
        {
            _hasLastFrameTime = false;
            return;
        }

        TimeSpan now = clock.Now;
        double dt = _hasLastFrameTime ? (now - _lastFrameTime).TotalSeconds : 0.016;
        _lastFrameTime = now;
        _hasLastFrameTime = true;
        dt = Math.Clamp(dt, 0.0, 0.05);

        var level = EffectiveMotionLevel;
        bool anyAnimating = false;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            row.Step(dt, level);
            SyncConsent(row);
            if (row.IsAnimating(level))
            {
                anyAnimating = true;
            }
        }

        if (anyAnimating)
        {
            _animLoop = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasLastFrameTime = false;
        }
    }

    // ---- Announcements ----

    private void Announce(string text, bool simulated)
    {
        string full = simulated ? text + " " + EffectiveLabels.AnnounceSimulated : text;
        _announcementHistory.Add(full);
        if (_announcementHistory.Count > 32)
        {
            _announcementHistory.RemoveAt(0);
        }
        _announcerRef.Current?.SetAttributeOverride("aria-label", full);
    }
}
