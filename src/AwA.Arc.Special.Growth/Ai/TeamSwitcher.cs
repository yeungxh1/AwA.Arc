using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Multi-tenant SaaS workspace &amp; team switcher (1:1 fidelity rebuild of official <c>TKCode.Arc.TeamSwitcher</c>)
/// engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers:
/// <list type="bullet">
///   <item>Trigger with retained <see cref="DrawingSurface"/> face (32 px brand/monogram tile, workspace name, plan &amp; member count) with independent label-swap crossfades (<c>100 ms</c> out / <c>160 ms</c> in + <c>2 px</c> rise), shimmering <c>Switching…</c> state, Danger <c>CircleAlert</c> error recovery, and spring-rotated <c>ChevronsUpDown</c> / rotating <c>LoaderCircle</c> spinner.</item>
///   <item>Dropdown popover with <c>180 ms</c> enter / <c>120 ms</c> exit scale+fade presence, zero-DOM-rebuild search filter (name, plan, role), single bounce-free spring gliding highlight (<c>0.24 s</c>), stroke-drawn active check, <c>⌘1..9</c> / <c>Ctrl 1..9</c> shortcut keycaps &amp; keyboard handler, and full <c>ArrowUp</c>/<c>ArrowDown</c>/<c>PageUp</c>/<c>PageDown</c>/<c>Home</c>/<c>End</c>/<c>Enter</c>/<c>Escape</c>/<c>Tab</c> navigation.</item>
///   <item>Inline Create workspace and Join with invite forms crossfading in place (<c>±6 px</c> directional slide, fixed panel height) with custom async delegates or deterministic <see cref="UIClock"/> simulation.</item>
///   <item>Light/Dark OKLCH parity, <c>Full</c>/<c>Reduced</c>/<c>Off</c> motion compliance, NativeAOT safe, and 100% backward compatible.</item>
/// </list>
/// </summary>
public sealed partial class TeamSwitcher : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly bool s_mac = OperatingSystem.IsMacOS() || OperatingSystem.IsIOS();

    private enum NavItemKind : byte
    {
        Workspace,
        CreateAction,
        JoinAction,
    }

    private readonly record struct NavItem(NavItemKind Kind, int RowIndex);

    private sealed class RowSlot
    {
        public required TeamSwitcherWorkspace Workspace { get; init; }
        public required int FullIndex { get; init; }
        public Ref<Element> RowRef { get; } = new();
        public Ref<Element> CheckRef { get; } = new();
        public Ref<Element> KeycapRef { get; } = new();
        public Ref<Element> NameRef { get; } = new();
        public TeamSwitcherCheckEngine CheckEngine { get; } = new();
        public bool IsVisible { get; set; } = true;
    }

    // ---- Element Refs (imperative zero-DOM-rebuild updates) ----
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _triggerRef = new();
    private readonly Ref<Element> _faceRef = new();
    private readonly Ref<Element> _chevronRef = new();
    private readonly Ref<Element> _menuRef = new();
    private readonly Ref<Element> _listViewRef = new();
    private readonly Ref<Element> _searchInputRef = new();
    private readonly Ref<Element> _highlightRef = new();
    private readonly Ref<Element> _listRef = new();
    private readonly Ref<Element> _emptyRef = new();
    private readonly Ref<Element> _emptySurfaceRef = new();
    private readonly Ref<Element> _createRowRef = new();
    private readonly Ref<Element> _joinRowRef = new();
    private readonly Ref<Element> _createViewRef = new();
    private readonly Ref<Element> _nameInputRef = new();
    private readonly Ref<Element> _createErrorSurfaceRef = new();
    private readonly Ref<Element> _createSubmitRef = new();
    private readonly Ref<Element> _joinViewRef = new();
    private readonly Ref<Element> _inviteInputRef = new();
    private readonly Ref<Element> _joinErrorSurfaceRef = new();
    private readonly Ref<Element> _joinSubmitRef = new();
    private readonly Ref<Element> _announcerRef = new();

    // ---- Retained Rendering Engines ----
    private readonly TeamSwitcherIconCache _iconCache = new();
    private readonly TeamSwitcherFaceEngine _faceEngine = new();
    private readonly TeamSwitcherChevronEngine _chevronEngine = new();
    private readonly TeamSwitcherHighlightEngine _highlightEngine = new();

    // ---- Cached Delegates (zero per-frame allocations) ----
    private readonly Action _stepFrameAction;
    private readonly Action<ArcThemeState> _onThemeChanged;
    private readonly Action<DrawingSurfacePaintContext> _paintFaceAction;
    private readonly Action<DrawingSurfacePaintContext> _paintChevronAction;
    private readonly Action<DrawingSurfacePaintContext> _paintHighlightAction;
    private readonly Action<DrawingSurfacePaintContext> _paintEmptyAction;
    private readonly Action<DrawingSurfacePaintContext> _paintCreateErrorAction;
    private readonly Action<DrawingSurfacePaintContext> _paintJoinErrorAction;

    // ---- Backing fields with explicit-set tracking ----
    private IReadOnlyList<TeamSwitcherWorkspace>? _workspaces;
    private bool _workspacesExplicit;
    private TeamSwitcherSimulation? _simulation;
    private bool _simulationExplicit;
    private TeamSwitcherSimulation? _cachedDefaultSim;

    // ---- Internal Mutable State (never triggers per-frame DOM rebuilds!) ----
    private readonly List<TeamSwitcherWorkspace> _added = new();
    private readonly List<TeamSwitcherWorkspace> _effective = new();
    private readonly List<RowSlot> _rows = new();
    private readonly List<NavItem> _navItems = new();
    private readonly List<string> _announcementHistory = new();

    private string? _activeId;
    private bool _isOpen;
    private double _menuPresence;
    private double _menuPresenceTarget;
    private TeamSwitcherView _view = TeamSwitcherView.List;
    private double _viewListPresence = 1.0;
    private double _viewCreatePresence;
    private double _viewJoinPresence;
    private double _viewListSide;
    private double _viewCreateSide;
    private double _viewJoinSide;
    private bool _viewTransitioning;

    private string _searchQuery = string.Empty;
    private int _highlightIndex = -1;
    private string _createInput = string.Empty;
    private string _joinInput = string.Empty;
    private string? _createError;
    private string? _joinError;
    private bool _isSubmitting;

    // Switching & Error state
    private CancellationTokenSource? _switchCts;
    private TeamSwitcherWorkspace? _pending;
    private string? _error;
    private double _errorRemaining;
    private double _simSwitchRemaining;
    private TeamSwitcherWorkspace? _simSwitchTarget;
    private TaskCompletionSource? _simSwitchTcs;

    // Form submit state
    private CancellationTokenSource? _formCts;
    private double _simFormRemaining;
    private TeamSwitcherAddKind _simFormKind;
    private string _simFormText = string.Empty;
    private TaskCompletionSource? _simFormTcs;

    // Single UIClock loop
    private IDisposable? _frameTimer;
    private TimeSpan _lastClock;
    private bool _hasClock;
    private bool _themeSubscribed;
    private int _buildCount;
    private string _lastAnnouncement = string.Empty;
    public TeamSwitcher()
    {
        _stepFrameAction = StepFrame;
        _onThemeChanged = OnThemeChanged;
        _paintFaceAction = PaintFace;
        _paintChevronAction = PaintChevron;
        _paintHighlightAction = PaintHighlight;
        _paintEmptyAction = PaintEmpty;
        _paintCreateErrorAction = PaintCreateError;
        _paintJoinErrorAction = PaintJoinError;
    }

    // ---- Public Properties (100% backward compatible + 1:1 TKCode.Arc API) ----

    /// <summary>The workspaces you belong to, in order (first nine get Cmd/Ctrl+1..9). Null falls back to <see cref="Simulation"/>.</summary>
    public IReadOnlyList<TeamSwitcherWorkspace>? Workspaces
    {
        get => _workspaces;
        set
        {
            _workspaces = value;
            _workspacesExplicit = true;
        }
    }

    /// <summary>
    /// Demo workspaces, invites, and create defaults used while <see cref="Workspaces"/> is null.
    /// Set explicitly to null to show the empty "No workspace" state.
    /// </summary>
    public TeamSwitcherSimulation? Simulation
    {
        get => _simulation;
        set
        {
            _simulation = value;
            _simulationExplicit = true;
        }
    }

    /// <summary>Controlled or initial active workspace id (backward-compatible alias for <see cref="Value"/>).</summary>
    public string? SelectedId { get; set; }

    /// <summary>The id of the active workspace (1:1 TKCode.Arc alias for <see cref="SelectedId"/>).</summary>
    public string? Value
    {
        get => _activeId ?? SelectedId;
        set
        {
            if (string.Equals(_activeId, value, StringComparison.Ordinal)) return;
            CancelSwitch();
            _error = null;
            _errorRemaining = 0.0;
            _activeId = value;
            if (IsMounted)
            {
                SyncFaceAndChecks(animate: true);
                EnsureLoopIfNeeded();
            }
        }
    }

    /// <summary>Whether the menu starts open.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Whether the menu is currently open.</summary>
    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (value) Open(focusSearch: false);
            else Close(returnFocus: false);
        }
    }

    /// <summary>Shows the Create workspace action row in the menu (default true).</summary>
    public bool AllowCreate { get; set; } = true;

    /// <summary>Shows the Join with invite action row in the menu (default true).</summary>
    public bool AllowJoin { get; set; } = true;

    /// <summary>
    /// Custom async handler to load a workspace. While running, the trigger crossfades to the target workspace with
    /// shimmering "Switching…" and a spinner; throwing reverts and shows the exception's message for 4 seconds.
    /// </summary>
    public Func<TeamSwitcherWorkspace, CancellationToken, Task>? SwitchHandler { get; set; }

    /// <summary>
    /// Custom async handler to create a workspace from its name. Return the created workspace to add and switch to it
    /// (or null to only close the menu); throw to display the error under the field.
    /// </summary>
    public Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>? CreateHandler { get; set; }

    /// <summary>
    /// Custom async handler to join a workspace from an invite link or code. Return the joined workspace to add and
    /// switch to it; throw to display the error under the field.
    /// </summary>
    public Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>? JoinHandler { get; set; }

    /// <summary>
    /// Duration of simulated switch, create, and join when no async handler is set.
    /// Defaults to <see cref="TimeSpan.Zero"/> for instant synchronous switching; set e.g. 650 ms to showcase
    /// the shimmering "Switching…" loading state and spinner.
    /// </summary>
    public TimeSpan SimulatedDelay { get; set; } = TimeSpan.Zero;

    /// <summary>All localized strings and formatters; null uses the active localization catalogs.</summary>
    private TeamSwitcherLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public TeamSwitcherLabels Labels
    {
        get => _labelsOverride ?? TeamSwitcherLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Per-instance motion override (<c>Full</c>/<c>Reduced</c>/<c>Off</c>); inherits theme motion level when null.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Backward-compatible callback invoked when a workspace switch completes.</summary>
    public Action<TeamSwitcherWorkspace>? OnSwitch { get; set; }

    /// <summary>Backward-compatible callback invoked when a new workspace is created.</summary>
    public Action<TeamSwitcherWorkspace>? OnWorkspaceCreated { get; set; }

    /// <summary>Invoked when a workspace switch completes with new and previous workspaces.</summary>
    public Action<TeamSwitcherValueChangedEventArgs>? OnValueChanged { get; set; }

    /// <summary>Invoked when <see cref="SwitchHandler"/> throws and the switcher reverts.</summary>
    public Action<TeamSwitcherSwitchFailedEventArgs>? OnSwitchFailed { get; set; }

    /// <summary>Invoked when a workspace is created or joined from the menu.</summary>
    public Action<TeamSwitcherWorkspaceAddedEventArgs>? OnWorkspaceAdded { get; set; }

    /// <summary>Invoked when the menu opens or closes.</summary>
    public Action<TeamSwitcherOpenChangedEventArgs>? OnOpenChanged { get; set; }

    /// <summary>Invoked once mounted with this component instance (useful for imperative control &amp; tests).</summary>
    public Action<TeamSwitcher>? OnReady { get; set; }

    /// <summary>Optional extra CSS classes on the outer root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    // ---- Effective & Internal Inspection Properties ----

    internal TeamSwitcherLabels EffectiveLabels =>
        _labelsOverride ?? TeamSwitcherLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Current.MotionLevel;

    private TeamSwitcherSimulation? EffectiveSimulation
    {
        get
        {
            if (_workspacesExplicit && _workspaces is not null) return null;
            if (_simulationExplicit) return _simulation;
            return _cachedDefaultSim ??= TeamSwitcherSimulation.CreateDefault();
        }
    }

    internal bool UsesSimulation => _workspaces is null && EffectiveSimulation is not null;

    internal IReadOnlyList<TeamSwitcherSimulationInvite> SimulatedInvites => EffectiveSimulation?.Invites ?? [];

    internal IReadOnlyList<TeamSwitcherWorkspace> EffectiveWorkspaces
    {
        get
        {
            RebuildEffectiveList();
            return _effective;
        }
    }

    internal TeamSwitcherWorkspace? CurrentWorkspace
    {
        get
        {
            var list = EffectiveWorkspaces;
            string? id = _activeId ?? SelectedId;
            if (id is not null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (string.Equals(list[i].Id, id, StringComparison.Ordinal))
                    {
                        return list[i];
                    }
                }
            }
            return list.Count > 0 ? list[0] : null;
        }
    }

    internal TeamSwitcherWorkspace? PendingWorkspace => _pending;
    internal bool IsSwitching => _pending is not null;
    internal string? ErrorText => _error;
    internal TeamSwitcherView CurrentView => _view;
    internal int HighlightIndex => _highlightIndex;
    internal int NavItemCount => _navItems.Count;
    internal string SearchQuery => _searchQuery;
    internal string? FormError => _view == TeamSwitcherView.Create ? _createError : _view == TeamSwitcherView.Join ? _joinError : null;
    internal bool IsSubmitting => _isSubmitting;
    internal string LastAnnouncement => _lastAnnouncement;
    internal IReadOnlyList<string> AnnouncementHistory => _announcementHistory;
    internal int BuildCount => _buildCount;
    internal bool HasActiveLoop => _frameTimer is not null;
    internal TeamSwitcherFaceEngine FaceEngine => _faceEngine;
    internal TeamSwitcherChevronEngine ChevronEngine => _chevronEngine;
    internal TeamSwitcherHighlightEngine HighlightEngine => _highlightEngine;
    internal double MenuPresence => _menuPresence;

    internal string? HighlightedLabel
    {
        get
        {
            if (_highlightIndex < 0 || _highlightIndex >= _navItems.Count) return null;
            var item = _navItems[_highlightIndex];
            return item.Kind switch
            {
                NavItemKind.Workspace => _rows[item.RowIndex].Workspace.Name,
                NavItemKind.CreateAction => EffectiveLabels.CreateWorkspace,
                NavItemKind.JoinAction => EffectiveLabels.JoinWorkspace,
                _ => null,
            };
        }
    }

    // ---- Lifecycle ----

    protected override void OnMount()
    {
        if (_directory && Root is { } root)
        {
            _directoryRoot = root;
            root.Input.PreviewPointerDown += OnOutsidePointer;
        }
        if (!_themeSubscribed)
        {
            ArcThemeManager.Changed += _onThemeChanged;
            _themeSubscribed = true;
        }

        if (_activeId is null && SelectedId is not null)
        {
            _activeId = SelectedId;
        }

        SyncFaceAndChecks(animate: false);
        ApplyFilter(resetHighlight: false, animateHighlight: false);

        if (DefaultOpen && !_isOpen)
        {
            Open(focusSearch: false);
        }
        else
        {
            ApplyMenuPresenceStyles();
            ApplyViewStyles();
        }

        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        if (_directoryRoot is { } root)
        {
            root.Input.PreviewPointerDown -= OnOutsidePointer;
            _directoryRoot = null;
        }
        StopLoop();
        CancelSwitch();
        CancelForm();
        if (_themeSubscribed)
        {
            ArcThemeManager.Changed -= _onThemeChanged;
            _themeSubscribed = false;
        }
        _iconCache.Clear();
    }

    private void OnThemeChanged(ArcThemeState _)
    {
        _iconCache.Clear();
        InvalidateAllSurfaces();
    }

    // ---- Build (Executed once per structural list change; 0 per-frame DOM rebuilds!) ----

    protected override Node Build()
    {
        _buildCount++;
        _ = _labelsOverride is null ? TeamSwitcherLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        RebuildEffectiveList();

        if (_activeId is null && SelectedId is not null)
        {
            _activeId = SelectedId;
        }

        var labels = EffectiveLabels;
        var current = CurrentWorkspace;
        var shown = _pending ?? current;

        // Build row slots matching current effective workspaces
        _rows.Clear();
        for (int i = 0; i < _effective.Count; i++)
        {
            var ws = _effective[i];
            var slot = new RowSlot
            {
                Workspace = ws,
                FullIndex = i,
                IsVisible = true,
            };
            slot.CheckEngine.SetCurrent(current is not null && string.Equals(ws.Id, current.Id, StringComparison.Ordinal), animate: false, EffectiveMotionLevel);
            _rows.Add(slot);
        }

        _faceEngine.Compact = _directory;
        _chevronEngine.Compact = _directory;
        _highlightEngine.Compact = _directory;
        // Initialize face & chevron engines synchronously before first paint
        string planText = _pending is not null
            ? labels.Switching
            : _error is not null
                ? _error
                : shown is null ? string.Empty : labels.PlanLine(shown.Plan, shown.Members);
        var lineKind = _pending is not null
            ? TeamSwitcherFaceLine.Switching
            : _error is not null
                ? TeamSwitcherFaceLine.Error
                : TeamSwitcherFaceLine.Plan;
        _faceEngine.Show(shown, labels.NoWorkspace, lineKind, planText, EffectiveMotionLevel);
        _chevronEngine.SetState(_isOpen, _pending is not null, EffectiveMotionLevel);

        // 1. Trigger button
        var faceSurface = new DrawingSurface(_paintFaceAction)
        {
            Ref = _faceRef,
            ClipToBounds = true,
            Role = Role.Image,
            Class = "block flex-1 min-w-0 h-[36px] pointer-events-none select-none",
        };
        faceSurface.Attributes["aria-hidden"] = "true";

        var chevronSurface = new DrawingSurface(_paintChevronAction)
        {
            Ref = _chevronRef,
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block size-4 shrink-0 pointer-events-none select-none",
        };
        chevronSurface.Attributes["aria-hidden"] = "true";

        var trigger = new UIButton
        {
            Ref = _triggerRef,
            Class = _directory
                ? "flex w-full h-14 shrink-0 items-center justify-between gap-3 rounded-[14px] border border-border bg-surface hover:bg-surface-muted pl-3 pr-4 text-left transition-colors cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring"
                : "flex w-full h-[52px] items-center justify-between gap-2.5 rounded-[14px] border border-border bg-transparent hover:bg-surface-muted pl-2 pr-3 text-left transition-colors cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring outline-none",
            OnClick = _ => ToggleOpen(),
            OnKeyDown = OnTriggerKeyDown,
            Children = [faceSurface, chevronSurface],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["aria-haspopup"] = "dialog";
        trigger.Attributes["aria-expanded"] = _isOpen ? "true" : "false";
        trigger.Attributes["aria-busy"] = _pending is not null ? "true" : "false";
        trigger.Attributes["aria-label"] = DirectoryTrigger(shown);
        trigger.Attributes["data-slot"] = "arc-team-switcher-trigger";

        // 2. Menu Popover (always mounted, shown/hidden imperatively via SetStyleOverride for 0 DOM rebuilds)
        float listAreaHeight = ComputeListAreaHeight();
        float actionCount = (AllowCreate ? 1 : 0) + (AllowJoin ? 1 : 0);
        float highlightAreaHeight = listAreaHeight + (actionCount > 0 ? TeamSwitcherTokens.SeparatorHeight + actionCount * TeamSwitcherTokens.ActionHeight : 0f);

        // 2a. Search Input
        var searchInput = new UIInput
        {
            Ref = _searchInputRef,
            Value = _searchQuery,
            Placeholder = labels.Search,
            Class = "min-w-0 flex-1 bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none",
            OnInput = e => SetSearchQuery(e.Value ?? string.Empty),
            OnKeyDown = OnSearchKeyDown,
        };
        searchInput.Attributes["data-slot"] = "arc-team-switcher-search";
        searchInput.Attributes["aria-label"] = labels.Search;

        var searchWrap = new Div
        {
            Class = _directory
                ? "flex h-12 shrink-0 items-center gap-4 border-b border-border-subtle px-[18px]"
                : "mb-1 flex h-[32px] items-center gap-2 rounded-[10px] border border-border-subtle bg-surface-muted/40 px-2.5 focus-within:border-accent",
            Children =
            [
                ArcSpecialAiParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                searchInput,
            ],
        };

        // 2b. Section heading ("Workspaces")
        var sectionHeading = new Div
        {
            Class = "flex h-[26px] items-center px-2.5 text-[12px] font-medium text-muted select-none",
            Children = [new UIText(labels.Workspaces)],
        };

        // 2c. Gliding Highlight Surface (sits behind rows + action rows)
        var highlightSurface = new DrawingSurface(_paintHighlightAction)
        {
            Ref = _highlightRef,
            ClipToBounds = true,
            Role = Role.Image,
            Class = "absolute inset-0 w-full h-full pointer-events-none select-none",
        };
        highlightSurface.Attributes["aria-hidden"] = "true";

        // 2d. Workspace Rows
        var rowNodes = new NodeList(_rows.Count + 1);
        for (int i = 0; i < _rows.Count; i++)
        {
            var slot = _rows[i];
            var ws = slot.Workspace;
            int rowIdx = i;
            string planLine = labels.PlanLine(ws.Plan, ws.Members);
            string? shortcut = i < 9 ? labels.Shortcut(i + 1, s_mac) : null;

            var checkSurface = new DrawingSurface(ctx =>
            {
                slot.CheckEngine.Paint(ctx.DrawingContext, new Size(ctx.ContentBox.Width, ctx.ContentBox.Height), Palette, EffectiveMotionLevel);
            })
            {
                Ref = slot.CheckRef,
                ClipToBounds = false,
                Role = Role.Image,
                Class = "block size-4 shrink-0 pointer-events-none select-none",
            };
            checkSurface.Attributes["aria-hidden"] = "true";
            if (_directory && !slot.CheckEngine.IsCurrent) checkSurface.Style = "display:none";

            var rowChildren = new NodeList(5)
            {
                new TeamSwitcherTile
                {
                    Key = "tile-" + ws.Id,
                    Workspace = ws,
                    TileSize = TeamSwitcherTokens.RowTileSize,
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col justify-center",
                    Children =
                    [
                        new UIText(ws.Name)
                        {
                            Ref = slot.NameRef,
                            Class = _directory ? "truncate text-[13px] leading-[18px] font-medium"
                                : "truncate text-[14px] leading-[18px] font-medium text-foreground",
                            Style = _directory && slot.CheckEngine.IsCurrent ? "color:var(--arc-accent)" : "",
                        },
                        new UIText(planLine) { Class = "truncate text-[12px] leading-[16px] text-muted" },
                    ],
                },
            };

            if (!string.IsNullOrEmpty(ws.Role))
            {
                rowChildren.Add(new UIText(ws.Role) { Class = "shrink-0 text-[12px] text-secondary" });
            }

            if (_directory)
            {
                var keys = new Div
                {
                    Ref = slot.KeycapRef,
                    Style = slot.CheckEngine.IsCurrent ? "display:none" : "display:flex",
                    Children = [i < 9 ? ShortcutCaps(i + 1) : null],
                };
                rowChildren.Add(new Div
                {
                    Class = "flex w-10 shrink-0 items-center justify-end",
                    Children = [keys, checkSurface],
                });
            }
            else if (shortcut is not null)
            {
                var keycap = new Div
                {
                    Class = "flex h-[20px] shrink-0 items-center rounded-[6px] border border-border-subtle bg-surface px-[5px] font-mono text-[11px] text-muted select-none",
                    Children = [new UIText(shortcut)],
                };
                keycap.Attributes["data-slot"] = "arc-team-switcher-keycap";
                rowChildren.Add(keycap);
            }

            if (!_directory) rowChildren.Add(checkSurface);

            var rowBtn = new UIButton
            {
                Key = "row-" + ws.Id,
                Ref = slot.RowRef,
                TabIndex = _directory ? -1 : null,
                Class = _directory
                    ? "relative z-10 flex h-12 shrink-0 w-full items-center gap-3 rounded-[14px] bg-transparent px-2 text-left cursor-pointer outline-none"
                    : "relative z-10 flex h-[48px] w-full items-center gap-2.5 rounded-[12px] bg-transparent px-2.5 text-left cursor-pointer outline-none",
                OnPointerEnter = _ => OnRowPointerEnter(rowIdx),
                OnClick = _ => Choose(ws),
                Children = rowChildren,
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["role"] = "option";
            rowBtn.Attributes["aria-selected"] = slot.CheckEngine.IsCurrent ? "true" : "false";
            rowBtn.Attributes["data-slot"] = "arc-team-switcher-item";
            rowBtn.Attributes["data-workspace-id"] = ws.Id;
            rowNodes.Add(rowBtn);
        }

        // Empty state inside list area
        var emptySurface = new DrawingSurface(_paintEmptyAction)
        {
            Ref = _emptySurfaceRef,
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block w-full h-[56px] pointer-events-none select-none",
        };
        emptySurface.Attributes["aria-hidden"] = "true";

        var emptyBox = new Div
        {
            Ref = _emptyRef,
            Class = "flex h-full w-full items-center justify-center px-3",
            Style = _rows.Count == 0 ? "display:flex;" : "display:none;",
            Children = [emptySurface],
        };
        emptyBox.Attributes["data-slot"] = "arc-team-switcher-empty";
        rowNodes.Add(emptyBox);

        var listArea = new Div
        {
            Ref = _listRef,
            Class = "relative z-10 flex shrink-0 flex-col overflow-y-auto" + (_directory ? " scrollbar-none" : ""),
            ScrollController = _directory ? _directoryScroll : null,
            OnScroll = _ => UpdateScrolledHighlight(),
            Style = FormattableString.Invariant($"height:{listAreaHeight:0.##}px;"),
            Children = rowNodes,
        };
        listArea.Attributes["role"] = "listbox";
        listArea.Attributes["aria-label"] = labels.ListName;
        listArea.Attributes["data-slot"] = "arc-team-switcher-list";

        var stackChildren = new NodeList(5) { highlightSurface, listArea };

        if (AllowCreate || AllowJoin)
        {
            stackChildren.Add(new Div { Class = _directory ? "my-1 h-px bg-border-subtle" : "relative z-10 mx-1 my-1 h-px bg-border" });

            if (AllowCreate)
            {
                var createBtn = new UIButton
                {
                    Ref = _createRowRef,
                    TabIndex = _directory ? -1 : null,
                    Class = _directory
                        ? "relative z-10 flex h-10 shrink-0 w-full items-center justify-start gap-3 rounded-[14px] bg-transparent px-2 text-[13px] text-secondary cursor-pointer"
                        : "relative z-10 flex h-[40px] w-full items-center gap-2.5 rounded-[12px] bg-transparent px-2.5 text-left text-[13px] font-medium text-foreground cursor-pointer outline-none",
                    OnPointerEnter = _ => OnActionPointerEnter(NavItemKind.CreateAction),
                    OnClick = _ => OpenForm(TeamSwitcherView.Create),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex w-[28px] shrink-0 items-center justify-center",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-4 text-secondary")],
                        },
                        new UIText(labels.CreateWorkspace),
                    ],
                };
                createBtn.Attributes["type"] = "button";
                createBtn.Attributes["data-slot"] = "arc-team-switcher-create";
                stackChildren.Add(createBtn);
            }

            if (AllowJoin)
            {
                var joinBtn = new UIButton
                {
                    Ref = _joinRowRef,
                    TabIndex = _directory ? -1 : null,
                    Class = _directory
                        ? "relative z-10 flex h-10 shrink-0 w-full items-center justify-start gap-3 rounded-[14px] bg-transparent px-2 text-[13px] text-secondary cursor-pointer"
                        : "relative z-10 flex h-[40px] w-full items-center gap-2.5 rounded-[12px] bg-transparent px-2.5 text-left text-[13px] font-medium text-foreground cursor-pointer outline-none",
                    OnPointerEnter = _ => OnActionPointerEnter(NavItemKind.JoinAction),
                    OnClick = _ => OpenForm(TeamSwitcherView.Join),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex w-[28px] shrink-0 items-center justify-center",
                            Children = [ArcSpecialAiParts.Glyph(ArcIcons.Link, "size-4 text-secondary")],
                        },
                        new UIText(labels.JoinWorkspace),
                    ],
                };
                joinBtn.Attributes["type"] = "button";
                joinBtn.Attributes["data-slot"] = "arc-team-switcher-join";
                stackChildren.Add(joinBtn);
            }
        }

        var interactiveStack = new Div
        {
            Class = _directory ? "relative mx-1 mt-1 flex flex-col" : "relative flex flex-col",
            Style = FormattableString.Invariant($"min-height:{highlightAreaHeight:0.##}px;"),
            Children = stackChildren,
        };

        var listView = new Div
        {
            Ref = _listViewRef,
            Class = "flex w-full flex-col",
            Children = [searchWrap, _directory ? null : sectionHeading, interactiveStack],
        };
        listView.Attributes["data-slot"] = "arc-team-switcher-list-view";

        // 2e. Create Workspace Inline Form View
        var createView = BuildFormView(
            isCreate: true,
            viewRef: _createViewRef,
            inputRef: _nameInputRef,
            errorSurfaceRef: _createErrorSurfaceRef,
            submitRef: _createSubmitRef,
            paintError: _paintCreateErrorAction,
            title: labels.CreateWorkspace,
            fieldLabel: labels.NameLabel,
            placeholder: labels.NamePlaceholder,
            description: labels.NameDescription,
            submitText: labels.Create,
            cancelText: labels.Cancel,
            backLabel: labels.Back,
            inputSlot: "arc-team-switcher-create-input",
            backSlot: "arc-team-switcher-create-back",
            submitSlot: "arc-team-switcher-create-submit",
            viewSlot: "arc-team-switcher-create-view");

        // 2f. Join With Invite Inline Form View
        string joinDesc = JoinHandler is null && SimulatedInvites.Count > 0
            ? labels.SampleInvites(TeamSwitcherLogic.InviteCodes(SimulatedInvites))
            : labels.InviteDescription;

        var joinView = BuildFormView(
            isCreate: false,
            viewRef: _joinViewRef,
            inputRef: _inviteInputRef,
            errorSurfaceRef: _joinErrorSurfaceRef,
            submitRef: _joinSubmitRef,
            paintError: _paintJoinErrorAction,
            title: labels.JoinWorkspace,
            fieldLabel: labels.InviteLabel,
            placeholder: labels.InvitePlaceholder,
            description: joinDesc,
            submitText: labels.Join,
            cancelText: labels.Cancel,
            backLabel: labels.Back,
            inputSlot: "arc-team-switcher-join-input",
            backSlot: "arc-team-switcher-join-back",
            submitSlot: "arc-team-switcher-join-submit",
            viewSlot: "arc-team-switcher-join-view");

        var viewsStage = new Div
        {
            Class = _directory ? "relative h-[432px] w-full overflow-hidden" : "relative overflow-hidden",
            Children = [listView, createView, joinView],
        };

        var menu = new Div
        {
            Ref = _menuRef,
            Class = _directory
                ? "w-full h-[434px] shrink-0 overflow-hidden rounded-[20px] border border-border bg-surface shadow-raised"
                : "w-full min-w-[288px] rounded-[18px] border border-border bg-surface-raised p-1.5 shadow-raised",
            Style = _isOpen ? "display:block;opacity:1;" : "display:none;opacity:0;pointer-events:none;",
            Children = [viewsStage],
        };
        menu.Attributes["role"] = "dialog";
        menu.Attributes["aria-label"] = labels.Workspaces;
        menu.Attributes["data-slot"] = "arc-team-switcher-menu";

        // 3. Polite Live Region Announcer
        var announcer = new Div
        {
            Ref = _announcerRef,
            Class = "sr-only",
        };
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-team-switcher-live";

        var root = new Div
        {
            Ref = _rootRef,
            OnKeyDown = OnRootKeyDown,
            Children = [announcer, trigger, menu],
        };

        return ArcSpecialAiParts.Style(
            root,
            "arc-team-switcher",
            _directory ? "flex w-full max-w-[360px] flex-col gap-2 text-foreground"
                : "flex w-full max-w-[360px] flex-col gap-1.5 text-foreground",
            Class,
            Rest);
    }

    private Div BuildFormView(
        bool isCreate,
        Ref<Element> viewRef,
        Ref<Element> inputRef,
        Ref<Element> errorSurfaceRef,
        Ref<Element> submitRef,
        Action<DrawingSurfacePaintContext> paintError,
        string title,
        string fieldLabel,
        string placeholder,
        string description,
        string submitText,
        string cancelText,
        string backLabel,
        string inputSlot,
        string backSlot,
        string submitSlot,
        string viewSlot)
    {
        if (_directory)
        {
            var form = new Div
            {
                Ref = viewRef,
                Class = "absolute inset-0 flex flex-col bg-surface",
                Style = "display:none;opacity:0;pointer-events:none",
                Children = [new WorkspaceForm { Owner = this, Creating = isCreate }],
            };
            form.Attributes["data-slot"] = viewSlot;
            return form;
        }
        var backBtn = new UIButton
        {
            Class = "flex size-8 shrink-0 items-center justify-center rounded-[10px] text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
            OnClick = _ => BackToList(),
            Children = [ArcSpecialAiParts.Glyph(ArcIcons.ArrowLeft, "size-4")],
        };
        backBtn.Attributes["type"] = "button";
        backBtn.Attributes["aria-label"] = backLabel;
        backBtn.Attributes["data-slot"] = backSlot;

        var header = new Div
        {
            Class = "flex h-[44px] items-center gap-1.5",
            Children =
            [
                backBtn,
                new UIText(title) { Class = "truncate text-[14px] font-medium text-foreground" },
            ],
        };

        var input = new UIInput
        {
            Ref = inputRef,
            Value = isCreate ? _createInput : _joinInput,
            Placeholder = placeholder,
            Class = "w-full rounded-[10px] border border-border bg-surface px-2.5 py-2 text-[13px] text-foreground placeholder:text-muted outline-none focus:border-accent",
            OnInput = e =>
            {
                if (isCreate)
                {
                    _createInput = e.Value ?? string.Empty;
                    if (_createError is not null) SetFormError(TeamSwitcherView.Create, null);
                }
                else
                {
                    _joinInput = e.Value ?? string.Empty;
                    if (_joinError is not null) SetFormError(TeamSwitcherView.Join, null);
                }
            },
            OnSubmit = e => { _ = SubmitFormAsync(); },
            OnKeyDown = OnFormKeyDown,
        };
        input.Attributes["data-slot"] = inputSlot;
        input.Attributes["aria-label"] = fieldLabel;

        var errorSurface = new DrawingSurface(paintError)
        {
            Ref = errorSurfaceRef,
            ClipToBounds = false,
            Role = Role.Image,
            Class = "block w-full h-[20px] pointer-events-none select-none",
        };
        errorSurface.Attributes["aria-live"] = "polite";

        var cancelBtn = new UIButton
        {
            Class = "rounded-[10px] px-3 py-1.5 text-[12px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => BackToList(),
            Children = [new UIText(cancelText)],
        };
        cancelBtn.Attributes["type"] = "button";

        var submitBtn = new UIButton
        {
            Ref = submitRef,
            Class = "rounded-[10px] bg-accent px-3 py-1.5 text-[12px] font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
            OnClick = e => { _ = SubmitFormAsync(); },
            Children = [new UIText(submitText)],
        };
        submitBtn.Attributes["type"] = "button";
        submitBtn.Attributes["data-slot"] = submitSlot;

        var view = new Div
        {
            Ref = viewRef,
            Class = "absolute inset-0 flex flex-col justify-between p-1.5 bg-surface-raised",
            Style = "display:none;opacity:0;pointer-events:none;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-2",
                    Children =
                    [
                        header,
                        new Div
                        {
                            Class = "flex flex-col gap-1.5 px-1.5",
                            Children =
                            [
                                new UIText(fieldLabel) { Class = "text-[12px] font-medium text-secondary" },
                                input,
                                new UIText(description) { Class = "text-[11px] leading-[15px] text-muted" },
                                errorSurface,
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-end gap-2 px-1.5 pb-1",
                    Children = [cancelBtn, submitBtn],
                },
            ],
        };
        view.Attributes["data-slot"] = viewSlot;
        return view;
    }

    // ---- Public & Imperative Actions (0 DOM Rebuilds!) ----

    /// <summary>Opens the menu, resets to the list view, and highlights the active workspace.</summary>
    public void Open(bool focusSearch = true)
    {
        if (_isOpen)
        {
            if (focusSearch) FocusCurrentField();
            return;
        }
        _isOpen = true;
        if (_directory) _triggerRef.Current?.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(Palette.SurfaceMuted));
        _menuPresenceTarget = 1.0;
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _menuPresence = 1.0;
        }

        // Reset menu to list view & empty search
        CancelForm();
        _view = TeamSwitcherView.List;
        _viewListPresence = 1.0;
        _viewCreatePresence = 0.0;
        _viewJoinPresence = 0.0;
        _viewTransitioning = false;
        _searchQuery = string.Empty;
        ArcSpecialAiParts.SyncInput(_searchInputRef.Current, string.Empty);

        ApplyFilter(resetHighlight: false, animateHighlight: false);
        var current = CurrentWorkspace;
        int startIdx = FindNavIndexForWorkspace(current?.Id);
        MoveHighlightTo(startIdx >= 0 ? startIdx : (_navItems.Count > 0 ? 0 : -1), animate: false);

        _triggerRef.Current?.SetAttributeOverride("aria-expanded", "true");
        _chevronEngine.SetState(isOpen: true, isSwitching: _pending is not null, EffectiveMotionLevel);
        ApplyMenuPresenceStyles();
        ApplyViewStyles();
        // A hidden menu still has the previous scroll extent until the next layout.
        if (_directory && startIdx >= TeamSwitcherTokens.VisibleRows)
        {
            Root?.RequestAfterLayout(() =>
            {
                if (IsMounted && _isOpen && _highlightIndex == startIdx && _view == TeamSwitcherView.List)
                    MoveHighlightTo(startIdx, animate: false);
            });
        }
        InvalidateAllSurfaces();
        EnsureLoopIfNeeded();

        if (focusSearch)
        {
            FocusCurrentField();
        }
        OnOpenChanged?.Invoke(new TeamSwitcherOpenChangedEventArgs(true));
    }

    /// <summary>Closes the menu and optionally returns focus to the trigger.</summary>
    public void Close(bool returnFocus = true)
    {
        if (!_isOpen)
        {
            return;
        }
        _isOpen = false;
        if (_directory) _triggerRef.Current?.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(Palette.Surface));
        _menuPresenceTarget = 0.0;
        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _menuPresence = 0.0;
        }
        CancelForm();
        _highlightEngine.Hide(animate: false, EffectiveMotionLevel);
        _triggerRef.Current?.SetAttributeOverride("aria-expanded", "false");
        _chevronEngine.SetState(isOpen: false, isSwitching: _pending is not null, EffectiveMotionLevel);
        ApplyMenuPresenceStyles();
        InvalidateAllSurfaces();
        EnsureLoopIfNeeded();

        if (returnFocus)
        {
            _triggerRef.Current?.Focus();
        }
        OnOpenChanged?.Invoke(new TeamSwitcherOpenChangedEventArgs(false));
    }

    public void ToggleOpen()
    {
        if (_isOpen) Close(returnFocus: true);
        else Open(focusSearch: true);
    }

    /// <summary>
    /// Switches to the workspace with <paramref name="id"/>: runs <see cref="SwitchHandler"/> (or simulated delay)
    /// with shimmering "Switching…" state, then commits <see cref="Value"/>. Unknown ids do nothing.
    /// </summary>
    public Task SwitchToAsync(string id)
    {
        var list = EffectiveWorkspaces;
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal))
            {
                return SwitchToAsync(list[i]);
            }
        }
        return Task.CompletedTask;
    }

    /// <summary>Picks a workspace from the menu or a shortcut: closes the menu and switches to it.</summary>
    public void Choose(TeamSwitcherWorkspace workspace)
    {
        if (_isOpen)
        {
            Close(returnFocus: true);
        }
        _ = SwitchToAsync(workspace);
    }

    /// <summary>Updates the search query with 0 DOM rebuilds.</summary>
    public void SetSearchQuery(string query)
    {
        string next = query ?? string.Empty;
        if (string.Equals(_searchQuery, next, StringComparison.Ordinal))
        {
            return;
        }
        _searchQuery = next;
        if (_directory) _directoryScroll.JumpTo(0, 0);
        ArcSpecialAiParts.SyncInput(_searchInputRef.Current, next);
        ApplyFilter(resetHighlight: true, animateHighlight: true);
        EnsureLoopIfNeeded();
    }

    /// <summary>Opens the inline Create workspace or Join with invite form (0 DOM rebuilds).</summary>
    public void OpenForm(TeamSwitcherView view)
    {
        if (view == TeamSwitcherView.List || _view != TeamSwitcherView.List)
        {
            return;
        }
        _view = view;
        if (view == TeamSwitcherView.Create)
        {
            _createInput = _searchQuery.Trim();
            ArcSpecialAiParts.SyncInput(_nameInputRef.Current, _createInput);
            SetFormError(TeamSwitcherView.Create, null);
        }
        else
        {
            _joinInput = string.Empty;
            ArcSpecialAiParts.SyncInput(_inviteInputRef.Current, string.Empty);
            SetFormError(TeamSwitcherView.Join, null);
        }

        StartViewTransition(TeamSwitcherView.List, view, direction: 1);
        FocusCurrentField();
        EnsureLoopIfNeeded();
    }

    /// <summary>Returns from Create or Join form back to the list view (0 DOM rebuilds).</summary>
    public void BackToList()
    {
        if (_view == TeamSwitcherView.List)
        {
            return;
        }
        CancelForm();
        var from = _view;
        _view = TeamSwitcherView.List;
        StartViewTransition(from, TeamSwitcherView.List, direction: -1);
        FocusCurrentField();
        EnsureLoopIfNeeded();
    }

    /// <summary>Sets the Create form name input text (useful for imperative tests &amp; demos).</summary>
    public void SetCreateName(string name)
    {
        _createInput = name ?? string.Empty;
        ArcSpecialAiParts.SyncInput(_nameInputRef.Current, _createInput);
        if (_createError is not null) SetFormError(TeamSwitcherView.Create, null);
        else _createForm?.Refresh();
    }

    /// <summary>Sets the Join form invite code/link text (useful for imperative tests &amp; demos).</summary>
    public void SetJoinInvite(string invite)
    {
        _joinInput = invite ?? string.Empty;
        ArcSpecialAiParts.SyncInput(_inviteInputRef.Current, _joinInput);
        if (_joinError is not null) SetFormError(TeamSwitcherView.Join, null);
        else _joinForm?.Refresh();
    }

    /// <summary>Submits the currently open Create or Join form.</summary>
    public Task SubmitFormAsync()
    {
        if (_view == TeamSwitcherView.List || _isSubmitting)
        {
            return Task.CompletedTask;
        }
        bool isCreate = _view == TeamSwitcherView.Create;
        string raw = isCreate ? _createInput : _joinInput;
        string trimmed = raw.Trim();
        var labels = EffectiveLabels;

        if (trimmed.Length == 0)
        {
            SetFormError(_view, isCreate ? labels.NameRequired : labels.InviteRequired);
            return Task.CompletedTask;
        }

        SetFormError(_view, null);
        var kind = isCreate ? TeamSwitcherAddKind.Created : TeamSwitcherAddKind.Joined;
        var handler = isCreate ? CreateHandler : JoinHandler;

        if (handler is null)
        {
            if (SimulatedDelay <= TimeSpan.Zero)
            {
                CompleteSimulatedForm(kind, trimmed);
                return Task.CompletedTask;
            }
            _isSubmitting = true;
            (isCreate ? _createForm : _joinForm)?.Refresh();
            _simFormKind = kind;
            _simFormText = trimmed;
            _simFormRemaining = SimulatedDelay.TotalSeconds;
            _simFormTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            EnsureLoopIfNeeded();
            return _simFormTcs.Task;
        }

        return RunDelegatedFormAsync(kind, trimmed, handler);
    }

    /// <summary>Moves highlight by <paramref name="delta"/> with wrap-around (0 DOM rebuilds).</summary>
    public void MoveHighlight(int delta, bool animate = true)
    {
        if (_navItems.Count == 0) return;
        int next;
        if (_highlightIndex < 0)
        {
            next = delta < 0 ? _navItems.Count - 1 : 0;
        }
        else
        {
            next = ((_highlightIndex + delta) % _navItems.Count + _navItems.Count) % _navItems.Count;
        }
        MoveHighlightTo(next, animate);
        EnsureLoopIfNeeded();
    }

    /// <summary>Activates the currently highlighted row or action (or opens Create with search text when empty).</summary>
    public void ActivateHighlighted()
    {
        if (_highlightIndex < 0 || _highlightIndex >= _navItems.Count)
        {
            if (_searchQuery.Trim().Length > 0 && AllowCreate)
            {
                OpenForm(TeamSwitcherView.Create);
            }
            return;
        }
        var item = _navItems[_highlightIndex];
        switch (item.Kind)
        {
            case NavItemKind.Workspace:
                Choose(_rows[item.RowIndex].Workspace);
                break;
            case NavItemKind.CreateAction:
                OpenForm(TeamSwitcherView.Create);
                break;
            case NavItemKind.JoinAction:
                OpenForm(TeamSwitcherView.Join);
                break;
        }
    }

    // ---- Switching Internals ----

    internal Task SwitchToAsync(TeamSwitcherWorkspace workspace)
    {
        var current = CurrentWorkspace;
        if (current is not null && string.Equals(workspace.Id, current.Id, StringComparison.Ordinal))
        {
            if (_pending is not null)
            {
                CancelSwitch();
                SyncFaceAndChecks(animate: true);
                EnsureLoopIfNeeded();
            }
            return Task.CompletedTask;
        }
        if (_pending is not null && string.Equals(_pending.Id, workspace.Id, StringComparison.Ordinal))
        {
            return _simSwitchTcs?.Task ?? Task.CompletedTask;
        }

        CancelSwitch();
        _error = null;
        _errorRemaining = 0.0;

        var handler = SwitchHandler;
        if (handler is null && SimulatedDelay <= TimeSpan.Zero)
        {
            CommitSwitch(workspace, current, simulated: true);
            return Task.CompletedTask;
        }

        _pending = workspace;
        SyncFaceAndChecks(animate: true);
        Announce(EffectiveLabels.SwitchingTo(workspace.Name));
        EnsureLoopIfNeeded();

        if (handler is null)
        {
            _simSwitchTarget = workspace;
            _simSwitchRemaining = SimulatedDelay.TotalSeconds;
            _simSwitchTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _simSwitchTcs.Task;
        }

        return RunDelegatedSwitchAsync(workspace, current, handler);
    }

    private async Task RunDelegatedSwitchAsync(
        TeamSwitcherWorkspace workspace,
        TeamSwitcherWorkspace? previous,
        Func<TeamSwitcherWorkspace, CancellationToken, Task> handler)
    {
        var cts = new CancellationTokenSource();
        _switchCts = cts;
        try
        {
            await handler(workspace, cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(_switchCts, cts)) return;
            _switchCts = null;
            _pending = null;
            string msg = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.GenericError : ex.Message;
            _error = msg;
            _errorRemaining = TeamSwitcherTokens.ErrorDurationSeconds;
            SyncFaceAndChecks(animate: true);
            Announce(EffectiveLabels.SwitchFailed(workspace.Name, msg));
            OnSwitchFailed?.Invoke(new TeamSwitcherSwitchFailedEventArgs(workspace, ex));
            EnsureLoopIfNeeded();
            return;
        }

        if (!ReferenceEquals(_switchCts, cts)) return;
        _switchCts = null;
        _pending = null;
        CommitSwitch(workspace, previous, simulated: false);
    }

    private void CommitSwitch(TeamSwitcherWorkspace workspace, TeamSwitcherWorkspace? previous, bool simulated)
    {
        _pending = null;
        _error = null;
        _errorRemaining = 0.0;
        _activeId = workspace.Id;
        SyncFaceAndChecks(animate: true);
        Announce(_directory && simulated
            ? $"Switched to {workspace.Name}. Simulated, nothing was loaded."
            : EffectiveLabels.WithSimulated(EffectiveLabels.SwitchedTo(workspace.Name), simulated));
        OnSwitch?.Invoke(workspace);
        OnValueChanged?.Invoke(new TeamSwitcherValueChangedEventArgs(workspace, previous));
        EnsureLoopIfNeeded();
    }

    private void CancelSwitch()
    {
        _pending = null;
        _simSwitchTarget = null;
        _simSwitchRemaining = 0.0;
        if (_simSwitchTcs is { } tcs)
        {
            _simSwitchTcs = null;
            tcs.TrySetResult();
        }
        if (_switchCts is { } cts)
        {
            _switchCts = null;
            cts.Cancel();
            cts.Dispose();
        }
    }

    // ---- Form Submit Internals ----

    private void CompleteSimulatedForm(TeamSwitcherAddKind kind, string trimmed)
    {
        _isSubmitting = false;
        var labels = EffectiveLabels;
        try
        {
            var existing = EffectiveWorkspaces;
            var made = _directory ? DirectorySubmission(kind, trimmed) : kind == TeamSwitcherAddKind.Created
                ? TeamSwitcherLogic.Create(trimmed, existing, labels, EffectiveSimulation?.CreatedPlan, EffectiveSimulation?.CreatedRole)
                : TeamSwitcherLogic.Join(trimmed, existing, labels, SimulatedInvites);
            FinishAdded(made, kind, simulated: true);
        }
        catch (Exception ex)
        {
            string msg = string.IsNullOrWhiteSpace(ex.Message) ? labels.GenericError : ex.Message;
            SetFormError(kind == TeamSwitcherAddKind.Created ? TeamSwitcherView.Create : TeamSwitcherView.Join, msg);
        }
    }

    private async Task RunDelegatedFormAsync(
        TeamSwitcherAddKind kind,
        string trimmed,
        Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>> handler)
    {
        var cts = new CancellationTokenSource();
        _formCts = cts;
        _isSubmitting = true;
        try
        {
            var made = await handler(trimmed, cts.Token);
            if (!ReferenceEquals(_formCts, cts)) return;
            _formCts = null;
            _isSubmitting = false;
            FinishAdded(made, kind, simulated: false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            if (!ReferenceEquals(_formCts, cts)) return;
            _formCts = null;
            _isSubmitting = false;
            string msg = string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.GenericError : ex.Message;
            SetFormError(kind == TeamSwitcherAddKind.Created ? TeamSwitcherView.Create : TeamSwitcherView.Join, msg);
        }
    }

    private void FinishAdded(TeamSwitcherWorkspace? workspace, TeamSwitcherAddKind kind, bool simulated)
    {
        Close(returnFocus: true);
        if (workspace is null)
        {
            return;
        }
        var existing = EffectiveWorkspaces;
        bool exists = false;
        for (int i = 0; i < existing.Count; i++)
        {
            if (string.Equals(existing[i].Id, workspace.Id, StringComparison.Ordinal))
            {
                exists = true;
                workspace = existing[i];
                break;
            }
        }
        if (!exists)
        {
            _added.Add(workspace);
            Invalidate(); // Structural list addition (new row)
        }
        var labels = EffectiveLabels;
        string said = kind == TeamSwitcherAddKind.Created ? labels.Created(workspace.Name) : labels.Joined(workspace.Name);
        Announce(labels.WithSimulated(said, simulated));
        if (kind == TeamSwitcherAddKind.Created)
        {
            OnWorkspaceCreated?.Invoke(workspace);
        }
        OnWorkspaceAdded?.Invoke(new TeamSwitcherWorkspaceAddedEventArgs(workspace, kind, simulated));
        _ = SwitchToAsync(workspace);
    }

    private void CancelForm()
    {
        _isSubmitting = false;
        _simFormRemaining = 0.0;
        if (_simFormTcs is { } tcs)
        {
            _simFormTcs = null;
            tcs.TrySetResult();
        }
        if (_formCts is { } cts)
        {
            _formCts = null;
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void SetFormError(TeamSwitcherView view, string? message)
    {
        if (view == TeamSwitcherView.Create)
        {
            _createError = message;
            _createForm?.Refresh();
            (_createErrorSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        else if (view == TeamSwitcherView.Join)
        {
            _joinError = message;
            _joinForm?.Refresh();
            (_joinErrorSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    // ---- Keyboard Handlers ----

    private void OnRootKeyDown(KeyEvent e)
    {
        int? digit = ShortcutDigit(e);
        if (digit is { } n)
        {
            var list = EffectiveWorkspaces;
            if (n >= 1 && n <= list.Count)
            {
                e.PreventDefault();
                e.StopPropagation();
                Choose(list[n - 1]);
            }
        }
    }

    private void OnTriggerKeyDown(KeyEvent e)
    {
        if (e.Modifiers == KeyModifiers.None
            && (e.PhysicalKey == PhysicalKey.ArrowDown || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
            && !_isOpen)
        {
            e.PreventDefault();
            Open(focusSearch: true);
        }
    }

    private void OnSearchKeyDown(KeyEvent e)
    {
        if (e.Modifiers is not (KeyModifiers.None or KeyModifiers.Shift))
        {
            return;
        }
        bool empty = _searchQuery.Length == 0;
        if (e.PhysicalKey == PhysicalKey.ArrowDown || string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveHighlight(1, animate: true);
        }
        else if (e.PhysicalKey == PhysicalKey.ArrowUp || string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveHighlight(-1, animate: true);
        }
        else if (e.PhysicalKey == PhysicalKey.PageDown || string.Equals(e.Key, "PageDown", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveHighlight(Math.Min(5, Math.Max(1, _navItems.Count - 1)), animate: true);
        }
        else if (e.PhysicalKey == PhysicalKey.PageUp || string.Equals(e.Key, "PageUp", StringComparison.Ordinal))
        {
            e.PreventDefault();
            MoveHighlight(-Math.Min(5, Math.Max(1, _navItems.Count - 1)), animate: true);
        }
        else if (empty && (e.PhysicalKey == PhysicalKey.Home || string.Equals(e.Key, "Home", StringComparison.Ordinal)))
        {
            e.PreventDefault();
            if (_navItems.Count > 0) MoveHighlightTo(0, animate: true);
            EnsureLoopIfNeeded();
        }
        else if (empty && (e.PhysicalKey == PhysicalKey.End || string.Equals(e.Key, "End", StringComparison.Ordinal)))
        {
            e.PreventDefault();
            if (_navItems.Count > 0) MoveHighlightTo(_navItems.Count - 1, animate: true);
            EnsureLoopIfNeeded();
        }
        else if (e.PhysicalKey == PhysicalKey.Enter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            e.PreventDefault();
            ActivateHighlighted();
        }
        else if (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            if (!empty) SetSearchQuery(string.Empty);
            else Close(returnFocus: true);
        }
        else if (e.PhysicalKey == PhysicalKey.Tab || string.Equals(e.Key, "Tab", StringComparison.Ordinal))
        {
            e.PreventDefault();
            Close(returnFocus: true);
        }
    }

    private void OnFormKeyDown(KeyEvent e)
    {
        if (e.PhysicalKey == PhysicalKey.Escape || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            e.StopPropagation();
            BackToList();
        }
        else if (e.PhysicalKey == PhysicalKey.Enter || string.Equals(e.Key, "Enter", StringComparison.Ordinal))
        {
            e.PreventDefault();
            e.StopPropagation();
            _ = SubmitFormAsync();
        }
    }

    internal static int? ShortcutDigit(KeyEvent e)
    {
        bool cmd = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        if (!cmd || (e.Modifiers & (KeyModifiers.Alt | KeyModifiers.Shift)) != 0)
        {
            return null;
        }
        if (e.Key is { Length: 1 } k && k[0] >= '1' && k[0] <= '9')
        {
            return k[0] - '0';
        }
        return e.PhysicalKey switch
        {
            PhysicalKey.Digit1 or PhysicalKey.Numpad1 => 1,
            PhysicalKey.Digit2 or PhysicalKey.Numpad2 => 2,
            PhysicalKey.Digit3 or PhysicalKey.Numpad3 => 3,
            PhysicalKey.Digit4 or PhysicalKey.Numpad4 => 4,
            PhysicalKey.Digit5 or PhysicalKey.Numpad5 => 5,
            PhysicalKey.Digit6 or PhysicalKey.Numpad6 => 6,
            PhysicalKey.Digit7 or PhysicalKey.Numpad7 => 7,
            PhysicalKey.Digit8 or PhysicalKey.Numpad8 => 8,
            PhysicalKey.Digit9 or PhysicalKey.Numpad9 => 9,
            _ => null,
        };
    }

    // ---- Filtering & Gliding Highlight Geometry ----

    private void ApplyFilter(bool resetHighlight, bool animateHighlight)
    {
        var matches = TeamSwitcherLogic.Filter(_effective, _searchQuery);
        var matchSet = new HashSet<int>(matches);
        _navItems.Clear();

        for (int i = 0; i < _rows.Count; i++)
        {
            bool vis = matchSet.Contains(i);
            _rows[i].IsVisible = vis;
            _rows[i].RowRef.Current?.SetStyleOverride("display", vis ? "flex" : "none");
            if (vis)
            {
                _navItems.Add(new NavItem(NavItemKind.Workspace, i));
            }
        }
        if (AllowCreate) _navItems.Add(new NavItem(NavItemKind.CreateAction, -1));
        if (AllowJoin) _navItems.Add(new NavItem(NavItemKind.JoinAction, -1));

        bool none = matches.Count == 0;
        _emptyRef.Current?.SetStyleOverride("display", none ? "flex" : "none");
        (_emptySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

        if (resetHighlight)
        {
            MoveHighlightTo(_navItems.Count > 0 ? 0 : -1, animate: animateHighlight);
        }
        else if (_highlightIndex >= _navItems.Count)
        {
            MoveHighlightTo(_navItems.Count > 0 ? 0 : -1, animate: false);
        }
    }

    private void OnRowPointerEnter(int rowIdx)
    {
        for (int i = 0; i < _navItems.Count; i++)
        {
            if (_navItems[i].Kind == NavItemKind.Workspace && _navItems[i].RowIndex == rowIdx)
            {
                if (_highlightIndex != i)
                {
                    MoveHighlightTo(i, animate: true);
                    EnsureLoopIfNeeded();
                }
                return;
            }
        }
    }

    private void OnActionPointerEnter(NavItemKind kind)
    {
        for (int i = 0; i < _navItems.Count; i++)
        {
            if (_navItems[i].Kind == kind)
            {
                if (_highlightIndex != i)
                {
                    MoveHighlightTo(i, animate: true);
                    EnsureLoopIfNeeded();
                }
                return;
            }
        }
    }

    private void MoveHighlightTo(int index, bool animate)
    {
        if (index < 0 || index >= _navItems.Count)
        {
            _highlightIndex = -1;
            _highlightEngine.Hide(animate, EffectiveMotionLevel);
            (_highlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            return;
        }
        _highlightIndex = index;
        var item = _navItems[index];
        float listH = ComputeListAreaHeight();
        double y;
        double h;
        if (item.Kind == NavItemKind.Workspace)
        {
            // Visible workspace rows are stacked tightly at RowHeight
            y = index * TeamSwitcherTokens.RowHeight;
            h = TeamSwitcherTokens.RowHeight;
            if (_directory)
            {
                double top = _directoryScroll.OffsetY;
                if (y < top) _directoryScroll.JumpTo(0, y);
                else if (y + h > top + listH) _directoryScroll.JumpTo(0, y + h - listH);
                y -= _directoryScroll.OffsetY;
            }
        }
        else if (item.Kind == NavItemKind.CreateAction)
        {
            y = listH + TeamSwitcherTokens.SeparatorHeight;
            h = TeamSwitcherTokens.ActionHeight;
        }
        else
        {
            y = listH + TeamSwitcherTokens.SeparatorHeight + (AllowCreate ? TeamSwitcherTokens.ActionHeight : 0f);
            h = TeamSwitcherTokens.ActionHeight;
        }
        _highlightEngine.MoveTo(y, h, animate, EffectiveMotionLevel);
        (_highlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private bool HighlightIsInDirectory => _directory && (uint)_highlightIndex < (uint)_navItems.Count &&
        _navItems[_highlightIndex].Kind == NavItemKind.Workspace;

    private void UpdateScrolledHighlight()
    {
        if (!HighlightIsInDirectory) return;
        double position = _highlightIndex * TeamSwitcherTokens.RowHeight - _directoryScroll.OffsetY;
        _highlightEngine.MoveTo(position, TeamSwitcherTokens.RowHeight, false, EffectiveMotionLevel);
        (_highlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private int FindNavIndexForWorkspace(string? id)
    {
        if (id is null) return -1;
        for (int i = 0; i < _navItems.Count; i++)
        {
            if (_navItems[i].Kind == NavItemKind.Workspace
                && string.Equals(_rows[_navItems[i].RowIndex].Workspace.Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }

    private float ComputeListAreaHeight()
    {
        int count = Math.Clamp(_effective.Count, TeamSwitcherTokens.MinListRows, TeamSwitcherTokens.VisibleRows);
        return count * TeamSwitcherTokens.RowHeight;
    }

    // ---- View Crossfade & Menu Presence (Imperative SetStyleOverride) ----

    private void StartViewTransition(TeamSwitcherView from, TeamSwitcherView to, int direction)
    {
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            _viewListPresence = to == TeamSwitcherView.List ? 1.0 : 0.0;
            _viewCreatePresence = to == TeamSwitcherView.Create ? 1.0 : 0.0;
            _viewJoinPresence = to == TeamSwitcherView.Join ? 1.0 : 0.0;
            _viewListSide = 0.0;
            _viewCreateSide = 0.0;
            _viewJoinSide = 0.0;
            _viewTransitioning = false;
            ApplyViewStyles();
            return;
        }

        double shift = motion == ArcMotionLevel.Full ? TeamSwitcherTokens.ViewShift : 0.0;
        SetViewSide(from, -direction * shift);
        SetViewSide(to, direction * shift);
        SetViewPresence(to, 0.0);
        _viewTransitioning = true;
        ApplyViewStyles();
    }

    private void SetViewSide(TeamSwitcherView v, double side)
    {
        if (v == TeamSwitcherView.List) _viewListSide = side;
        else if (v == TeamSwitcherView.Create) _viewCreateSide = side;
        else _viewJoinSide = side;
    }

    private void SetViewPresence(TeamSwitcherView v, double p)
    {
        if (v == TeamSwitcherView.List) _viewListPresence = p;
        else if (v == TeamSwitcherView.Create) _viewCreatePresence = p;
        else _viewJoinPresence = p;
    }

    private void ApplyMenuPresenceStyles()
    {
        var menuEl = _menuRef.Current;
        if (menuEl is null) return;
        if (_menuPresence <= 0.002 && _menuPresenceTarget <= 0.002)
        {
            menuEl.SetStyleOverride("display", "none");
            menuEl.SetStyleOverride("opacity", "0");
            menuEl.SetStyleOverride("pointer-events", "none");
            return;
        }
        menuEl.SetStyleOverride("display", "block");
        menuEl.SetStyleOverride("pointer-events", _isOpen ? "auto" : "none");
        double eased = _menuPresenceTarget > 0.5
            ? TeamSwitcherEasing.Enter(_menuPresence)
            : TeamSwitcherEasing.Exit(_menuPresence);
        menuEl.SetStyleOverride("opacity", FormattableString.Invariant($"{eased:0.###}"));
        if (EffectiveMotionLevel == ArcMotionLevel.Full)
        {
            double scale = TeamSwitcherTokens.PopupFromScale + (1.0 - TeamSwitcherTokens.PopupFromScale) * eased;
            menuEl.SetStyleOverride("transform", FormattableString.Invariant($"scale({scale:0.####})"));
        }
        else
        {
            menuEl.SetStyleOverride("transform", "none");
        }
    }

    private void ApplyViewStyles()
    {
        ApplySingleViewStyle(_listViewRef.Current, _view == TeamSwitcherView.List, _viewListPresence, _viewListSide, isBase: true);
        ApplySingleViewStyle(_createViewRef.Current, _view == TeamSwitcherView.Create, _viewCreatePresence, _viewCreateSide, isBase: false);
        ApplySingleViewStyle(_joinViewRef.Current, _view == TeamSwitcherView.Join, _viewJoinPresence, _viewJoinSide, isBase: false);
    }

    private static void ApplySingleViewStyle(Element? el, bool active, double presence, double side, bool isBase)
    {
        if (el is null) return;
        if (!isBase && !active && presence <= 0.002)
        {
            el.SetStyleOverride("display", "none");
            el.SetStyleOverride("opacity", "0");
            el.SetStyleOverride("pointer-events", "none");
            return;
        }
        el.SetStyleOverride("display", "flex");
        el.SetStyleOverride("pointer-events", active ? "auto" : "none");
        double eased = active ? TeamSwitcherEasing.Enter(presence) : TeamSwitcherEasing.Standard(presence);
        el.SetStyleOverride("opacity", FormattableString.Invariant($"{eased:0.###}"));
        double tx = (1.0 - eased) * side;
        el.SetStyleOverride("transform", Math.Abs(tx) > 0.02
            ? FormattableString.Invariant($"translateX({tx:0.##}px)")
            : "none");
    }

    private void SyncFaceAndChecks(bool animate)
    {
        var labels = EffectiveLabels;
        var current = CurrentWorkspace;
        var shown = _pending ?? current;
        var motion = EffectiveMotionLevel;

        string lineText;
        TeamSwitcherFaceLine lineKind;
        if (_pending is not null)
        {
            lineKind = TeamSwitcherFaceLine.Switching;
            lineText = labels.Switching;
        }
        else if (_error is not null)
        {
            lineKind = TeamSwitcherFaceLine.Error;
            lineText = _error;
        }
        else
        {
            lineKind = TeamSwitcherFaceLine.Plan;
            lineText = shown is null ? string.Empty : labels.PlanLine(shown.Plan, shown.Members);
        }

        _faceEngine.Show(shown, labels.NoWorkspace, lineKind, lineText, motion);
        _chevronEngine.SetState(_isOpen, _pending is not null, motion);

        if (_triggerRef.Current is { } trig)
        {
            trig.SetAttributeOverride("aria-label", DirectoryTrigger(shown));
            trig.SetAttributeOverride("aria-busy", _pending is not null ? "true" : "false");
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            bool isCur = current is not null && string.Equals(_rows[i].Workspace.Id, current.Id, StringComparison.Ordinal);
            _rows[i].CheckEngine.SetCurrent(isCur, animate, motion);
            if (_directory)
            {
                _rows[i].NameRef.Current?.SetStyleOverride("color",
                    ArcSpecialAiParts.CssColor(isCur ? Palette.Accent : Palette.Foreground));
                _rows[i].CheckRef.Current?.SetStyleOverride("display", isCur ? "block" : "none");
                _rows[i].KeycapRef.Current?.SetStyleOverride("display", isCur ? "none" : "flex");
            }
            _rows[i].RowRef.Current?.SetAttributeOverride("aria-selected", isCur ? "true" : "false");
            (_rows[i].CheckRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }

        (_faceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void FocusCurrentField()
    {
        var target = _view switch
        {
            TeamSwitcherView.Create => _nameInputRef.Current,
            TeamSwitcherView.Join => _inviteInputRef.Current,
            _ => _searchInputRef.Current,
        };
        target?.Focus();
    }

    private void Announce(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        _lastAnnouncement = text;
        _announcementHistory.Add(text);
        _announcerRef.Current?.SetAttributeOverride("aria-label", text);
    }

    // ---- Single UIClock Frame Loop (Auto-Stops When Settled!) ----

    private bool NeedsFrameLoop()
    {
        if (_simSwitchTarget is not null || _simFormTcs is not null || _errorRemaining > 0.0) return true;
        if (Math.Abs(_menuPresence - _menuPresenceTarget) > 0.002) return true;
        if (_viewTransitioning) return true;
        if (_faceEngine.IsAnimating || _chevronEngine.IsAnimating || _highlightEngine.IsAnimating) return true;
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].CheckEngine.IsAnimating) return true;
        }
        return false;
    }

    private void EnsureLoopIfNeeded()
    {
        if (!IsMounted) return;
        if (NeedsFrameLoop())
        {
            if (_frameTimer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopLoop();
        }
    }

    private void StopLoop()
    {
        if (_frameTimer is { } timer)
        {
            _frameTimer = null;
            timer.Dispose();
        }
        _hasClock = false;
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            _hasClock = false;
            return;
        }

        var now = clock.Now;
        double dt = _hasClock ? (now - _lastClock).TotalSeconds : 0.016;
        _lastClock = now;
        _hasClock = true;
        dt = Math.Clamp(dt, 0.0, 0.1);

        var motion = EffectiveMotionLevel;

        // 1. Deterministic simulated switch countdown
        if (_simSwitchTarget is { } target)
        {
            _simSwitchRemaining -= dt;
            if (_simSwitchRemaining <= 0.0)
            {
                var prev = CurrentWorkspace;
                var tcs = _simSwitchTcs;
                _simSwitchTarget = null;
                _simSwitchTcs = null;
                _simSwitchRemaining = 0.0;
                CommitSwitch(target, prev, simulated: true);
                tcs?.TrySetResult();
            }
        }

        // 2. Deterministic simulated create/join countdown
        if (_simFormTcs is { } formTcs)
        {
            _simFormRemaining -= dt;
            if (_simFormRemaining <= 0.0)
            {
                _simFormTcs = null;
                _simFormRemaining = 0.0;
                CompleteSimulatedForm(_simFormKind, _simFormText);
                formTcs.TrySetResult();
            }
        }

        // 3. Switch error auto-dismiss countdown (4 seconds)
        if (_errorRemaining > 0.0)
        {
            _errorRemaining -= dt;
            if (_errorRemaining <= 0.0)
            {
                _errorRemaining = 0.0;
                if (_error is not null && _pending is null)
                {
                    _error = null;
                    SyncFaceAndChecks(animate: true);
                }
            }
        }

        // 4. Menu presence animation
        if (Math.Abs(_menuPresence - _menuPresenceTarget) > 0.002)
        {
            double dur = motion == ArcMotionLevel.Reduced
                ? TeamSwitcherTokens.PopupReducedSeconds
                : (_menuPresenceTarget > 0.5 ? TeamSwitcherTokens.PopupEnterSeconds : TeamSwitcherTokens.PopupExitSeconds);
            double step = dur > 0.0 ? dt / dur : 1.0;
            _menuPresence = _menuPresence < _menuPresenceTarget
                ? Math.Min(_menuPresenceTarget, _menuPresence + step)
                : Math.Max(_menuPresenceTarget, _menuPresence - step);
            ApplyMenuPresenceStyles();
        }

        // 5. View crossfade transition
        if (_viewTransitioning)
        {
            double inDur = motion == ArcMotionLevel.Reduced ? TeamSwitcherTokens.ViewReducedSeconds : TeamSwitcherTokens.ViewInSeconds;
            double outDur = motion == ArcMotionLevel.Reduced ? TeamSwitcherTokens.ViewReducedSeconds : TeamSwitcherTokens.ViewOutSeconds;
            bool anyMoving = false;
            anyMoving |= StepView(TeamSwitcherView.List, ref _viewListPresence, dt, inDur, outDur);
            anyMoving |= StepView(TeamSwitcherView.Create, ref _viewCreatePresence, dt, inDur, outDur);
            anyMoving |= StepView(TeamSwitcherView.Join, ref _viewJoinPresence, dt, inDur, outDur);
            _viewTransitioning = anyMoving;
            ApplyViewStyles();
        }

        // 6. Retained DrawingSurface engines
        if (_faceEngine.Step(dt, motion))
        {
            (_faceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_chevronEngine.Step(dt, motion))
        {
            (_chevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        if (_highlightEngine.Step(dt))
        {
            (_highlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            if (_rows[i].CheckEngine.Step(dt))
            {
                (_rows[i].CheckRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
            }
        }

        if (NeedsFrameLoop())
        {
            _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private bool StepView(TeamSwitcherView v, ref double presence, double dt, double inDur, double outDur)
    {
        double target = _view == v ? 1.0 : 0.0;
        if (Math.Abs(presence - target) <= 0.002)
        {
            presence = target;
            return false;
        }
        double dur = target > 0.5 ? inDur : outDur;
        double step = dur > 0.0 ? dt / dur : 1.0;
        presence = presence < target ? Math.Min(target, presence + step) : Math.Max(target, presence - step);
        return Math.Abs(presence - target) > 0.002;
    }

    // ---- Retained Surface Paint Callbacks ----

    private void PaintFace(DrawingSurfacePaintContext ctx)
    {
        _faceEngine.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            Palette,
            _iconCache,
            EffectiveMotionLevel);
    }

    private void PaintChevron(DrawingSurfacePaintContext ctx)
    {
        _chevronEngine.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            Palette,
            _iconCache,
            EffectiveMotionLevel);
    }

    private void PaintHighlight(DrawingSurfacePaintContext ctx)
    {
        var drawing = ctx.DrawingContext;
        bool clip = HighlightIsInDirectory;
        if (clip)
        {
            drawing.Save();
            drawing.ClipRect(new Rect(0, 0, ctx.ContentBox.Width, ComputeListAreaHeight()));
        }
        _highlightEngine.Paint(
            ctx.DrawingContext,
            new Size(ctx.ContentBox.Width, ctx.ContentBox.Height),
            Palette);
        if (clip) drawing.Restore();
    }

    private void PaintEmpty(DrawingSurfacePaintContext ctx)
    {
        if (ctx.TextEngine is null || ctx.ContentBox.Width <= 1f) return;
        var tokens = Palette;
        var labels = EffectiveLabels;
        string trimmed = _searchQuery.Trim();
        string primary = trimmed.Length > 0 ? labels.NoMatches(trimmed) : labels.NoWorkspace;
        string? hint = trimmed.Length > 0 ? labels.NoMatchesHint : null;

        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;

        var primaryStyle = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = TeamSwitcherTile.UiFonts,
                FontSize = 13f,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "\u2026",
        };
        var pLayout = ctx.TextEngine.CreateLayout(primary, primaryStyle, w);

        if (hint is null)
        {
            pLayout.Paint(ctx.DrawingContext, new Point((w - pLayout.Width) * 0.5f, (h - pLayout.Height) * 0.5f), new AwAUI.Graphics.Paint(tokens.TextSecondary));
            return;
        }

        var hintStyle = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = TeamSwitcherTile.UiFonts,
                FontSize = 12f,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextMuted,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "\u2026",
        };
        var hLayout = ctx.TextEngine.CreateLayout(hint, hintStyle, w);
        float totalH = pLayout.Height + 3f + hLayout.Height;
        float topY = (h - totalH) * 0.5f;
        pLayout.Paint(ctx.DrawingContext, new Point((w - pLayout.Width) * 0.5f, topY), new AwAUI.Graphics.Paint(tokens.TextSecondary));
        hLayout.Paint(ctx.DrawingContext, new Point((w - hLayout.Width) * 0.5f, topY + pLayout.Height + 3f), new AwAUI.Graphics.Paint(tokens.TextMuted));
    }

    private void PaintCreateError(DrawingSurfacePaintContext ctx) => PaintFormError(ctx, _createError);
    private void PaintJoinError(DrawingSurfacePaintContext ctx) => PaintFormError(ctx, _joinError);

    private void PaintFormError(DrawingSurfacePaintContext ctx, string? error)
    {
        if (string.IsNullOrEmpty(error) || ctx.TextEngine is null || ctx.ContentBox.Width <= 1f) return;
        var tokens = Palette;
        const float glyphSize = 14f;
        const float gap = 6f;
        float gy = (ctx.ContentBox.Height - glyphSize) * 0.5f;
        _iconCache.Draw(ctx.DrawingContext, ArcIcons.CircleAlert, new Rect(0f, gy, glyphSize, glyphSize), tokens.Danger);

        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = TeamSwitcherTile.UiFonts,
                FontSize = 12f,
                FontWeight = FontWeight.Normal,
                Color = tokens.Danger,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "\u2026",
        };
        var layout = ctx.TextEngine.CreateLayout(error, para, MathF.Max(1f, ctx.ContentBox.Width - glyphSize - gap));
        float ty = (ctx.ContentBox.Height - layout.Height) * 0.5f;
        layout.Paint(ctx.DrawingContext, new Point(glyphSize + gap, ty), new AwAUI.Graphics.Paint(tokens.Danger));
    }

    private void InvalidateAllSurfaces()
    {
        (_faceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_chevronRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_highlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_emptySurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_createErrorSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_joinErrorSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        for (int i = 0; i < _rows.Count; i++)
        {
            (_rows[i].CheckRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void RebuildEffectiveList()
    {
        _effective.Clear();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var source = _workspaces ?? EffectiveSimulation?.Workspaces;
        if (source is not null)
        {
            for (int i = 0; i < source.Count; i++)
            {
                if (ids.Add(source[i].Id))
                {
                    _effective.Add(source[i]);
                }
            }
        }
        for (int i = 0; i < _added.Count; i++)
        {
            if (ids.Add(_added[i].Id))
            {
                _effective.Add(_added[i]);
            }
        }
    }
}
