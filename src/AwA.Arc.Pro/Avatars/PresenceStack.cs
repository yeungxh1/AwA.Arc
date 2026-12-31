using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Pro;

/// <summary>Live presence activity of a collaborator in <see cref="PresenceStack"/>.</summary>
public enum PresenceActivity
{
    Editing,
    Viewing,
    Typing,
    Idle,
}

/// <summary>Online collaborator descriptor for <see cref="PresenceStack"/>.</summary>
public sealed record PresenceUser(
    string Id,
    string Name,
    string? ActivityDetail = null,
    PresenceActivity Activity = PresenceActivity.Viewing)
{
    /// <summary>Optional avatar image URI/path; initials stand in when null or empty.</summary>
    public string? AvatarSrc { get; init; }

    /// <summary>Optional explicit ring color; null assigns a deterministic FNV-1a series color.</summary>
    public Color? RingColor { get; init; }
}

/// <summary>
/// Arc Pro live presence stack rebuilt with 1:1 fidelity against official <c>TKCode.Arc.PresenceStack</c>
/// and extreme zero-rebuild performance:
/// <list type="bullet">
///   <item>Tight overlapping circular avatars (Small 32 px / Medium 40 px / Large 48 px) in deterministic 2 px identity rings that NEVER push neighbours on hover.</item>
///   <item>Inner-visual spring lift (-2 px + subtle 1.03x scale) and z-index elevation on hover/focus via retained <see cref="Element.SetStyleOverrides"/>.</item>
///   <item>Single gliding name + activity pill floating above the stack, spring-interpolating X position and width seamlessly across avatars while preserving the last text during smooth fade-out.</item>
///   <item>Newcomer scale-in spring + 720 ms expanding join pulse ring, horizontal reorder slide, and polite <c>aria-live</c> join/leave announcements.</item>
///   <item>Rolling <c>+N</c> overflow counter chip and expandable roster popover grouped/sorted by live activity with Typing/Editing/Viewing/Idle badges, retained <see cref="DrawingSurface"/> 3-dot typing waves, <c>(you)</c> marker, click-to-follow callback, outside-click and Escape dismissal.</item>
///   <item>Full keyboard navigation (ArrowLeft/Right/Up/Down, Home, End, Escape), Light/Dark theme tokens, Reduced/Off motion compliance, zero per-frame DOM rebuilds, and zero idle timers at rest.</item>
/// </list>
/// </summary>
public sealed partial class PresenceStack : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    // Discrete UI state ONLY — NEVER mutated during hover glide or 60 fps spring frames!
    private readonly State<bool> _rosterOpen = new(false);

    // Isolated channel so hovering across avatars NEVER rebuilds PresenceStack.
    private readonly PresencePillChannel _pillChannel = new();

    // Zero-allocation physics, pulse, and typing engine
    private readonly PresenceStackAnimator _anim = new();

    // Retained element refs for zero-DOM-rebuild imperative styling & canvas repainting
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stackRef = new();
    private readonly Ref<Element> _overflowRef = new();
    private readonly Ref<Element> _glidingLabelRef = new();
    private readonly Ref<Element> _pillShellRef = new();
    private readonly Ref<Element> _pillMeasureRef = new();
    private readonly List<Ref<Element>> _itemRefs = new(8);
    private readonly List<Ref<Element>> _visualRefs = new(8);
    private readonly List<Ref<Element>> _pulseSurfaceRefs = new(8);
    private readonly List<Ref<Element>> _typingSurfaceRefs = new(8);
    private readonly List<Ref<Element>> _rosterItemRefs = new(12);
    private readonly List<Ref<Element>> _rosterTypingSurfaceRefs = new(8);

    // Ordering, join/leave diffing, announcements & timer lifecycle
    private readonly List<PresenceUser> _orderedUsers = new(8);
    private readonly HashSet<string> _knownIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _knownNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _previousVisibleIndices = new(StringComparer.Ordinal);
    private readonly HashSet<string> _joinedScratch = new(StringComparer.Ordinal);
    private readonly List<string> _leftNamesScratch = new(4);
    private readonly List<string> _announcementHistory = new(8);
    private readonly List<string> _visibleIds = new(8);

    private IDisposable? _animTimer;
    private DemoViewport? _viewport;
    private Action? _onAnimFrameDelegate;
    private TimeSpan _lastAnimClock;
    private bool _hasLastAnimClock;
    private bool? _lastAppliedLabelVis;
    private double _lastAppliedPillWidth = double.NaN;
    private UIRoot? _subscribedRoot;
    private PresenceUser? _lastHoveredUser;
    private int _hoveredIndex = -1;
    private int _hoverMeasureSeq;
    private int _visibleCount;
    private int _overflowCount;
    private int _buildCount;
    private string _lastAnnouncement = "";
    private bool _primed;
    private bool _readyNotified;
    private bool _unmounted;

    // ────────────────────────── Public API (100% Backward Compatible + Official TKCode.Arc Parity) ──────────────────────────

    /// <summary>Online collaborators displayed in the stack and expandable roster.</summary>
    public IReadOnlyList<PresenceUser> Users { get; set; } = Array.Empty<PresenceUser>();

    /// <summary>Maximum visible avatar faces before collapsing remaining collaborators into the rolling <c>+N</c> chip (clamped 1..12, default 4).</summary>
    public int MaxVisible { get; set; } = PresenceStackTokens.DefaultMaxVisible;

    /// <summary>Avatar diameter preset: <see cref="ControlSize.Small"/> (32 px), <see cref="ControlSize.Medium"/> (40 px), or <see cref="ControlSize.Large"/> (48 px).</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>User ID representing the current user; appends <c>" (you)"</c> in the gliding pill, roster, and accessible labels.</summary>
    public string? SelfId { get; set; }

    /// <summary>Heading shown at the top of the expandable roster popover (default <c>"Here now"</c>).</summary>
    public string Heading { get; set; } = "Here now";

    /// <summary>Shows the count pill alongside the avatar stack (default true).</summary>
    public bool ShowCount { get; set; } = true;

    /// <summary>When true, displays the most recent collaborator (end of <see cref="Users"/>) first and on top (1:1 with <c>TKCode.Arc.PresenceStack.IsNewestFirst</c>; default false for backward compatibility).</summary>
    public bool IsNewestFirst { get; set; }

    /// <summary>Optional custom suffix after the rolling count (e.g. <c>"viewing"</c>); null uses the default Arc Pro phrasing.</summary>
    public string? CountLabel { get; set; }

    /// <summary>Accessible landmark label for the stack (default <c>"Viewing now"</c>).</summary>
    public string Label { get; set; } = "Viewing now";

    /// <summary>Word used for idle collaborators in badges, tooltips, and accessible descriptions (default <c>"Idle"</c>).</summary>
    public string IdleText { get; set; } = "Idle";

    /// <summary>Announces <c>"Name joined"</c> and <c>"Name left"</c> through a polite live region after initial mount (default true).</summary>
    public bool AnnouncesChanges { get; set; } = true;

    /// <summary>Groups and sorts roster collaborators by live activity (Typing → Editing → Viewing → Idle) when true (default true).</summary>
    public bool GroupRosterByActivity { get; set; } = true;

    /// <summary>Optional motion level override; null inherits <see cref="ArcThemeManager.MotionLevel"/>.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Invoked when a collaborator row inside the roster popover is clicked (e.g. click-to-follow/inspect).</summary>
    public Action<PresenceUser>? OnUserClick { get; set; }

    /// <summary>Invoked when the hovered/focused avatar changes (null when hover leaves).</summary>
    public Action<PresenceUser?>? OnHoverChange { get; set; }

    /// <summary>Invoked when the expandable roster popover opens or closes.</summary>
    public Action<bool>? OnRosterOpenChange { get; set; }

    /// <summary>Optional callback invoked once mounted with this component instance.</summary>
    public Action<PresenceStack>? OnReady { get; set; }

    /// <summary>Additional CSS classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched HTML/ARIA attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ────────────────────────── Imperative Control & Runtime Telemetry ──────────────────────────

    /// <summary>True while the expandable collaborator roster popover is open.</summary>
    public bool IsRosterOpen => _rosterOpen.Peek();

    /// <summary>Currently hovered or focused visible avatar index, or -1 when none.</summary>
    public int HoveredIndex => _hoveredIndex;

    /// <summary>Currently hovered or focused collaborator, or null when none.</summary>
    public PresenceUser? HoveredUser
        => _hoveredIndex >= 0 && _hoveredIndex < _visibleCount && _hoveredIndex < _orderedUsers.Count
            ? _orderedUsers[_hoveredIndex]
            : null;

    /// <summary>Last collaborator shown in the gliding pill (preserved during smooth fade-out).</summary>
    public PresenceUser? LastHoveredUser => _lastHoveredUser;

    /// <summary>Total deduplicated collaborator count.</summary>
    public int ViewerCount => _orderedUsers.Count;

    /// <summary>Number of visible overlapping avatar slots currently rendered.</summary>
    public int VisibleCount => _visibleCount;

    /// <summary>Number of collaborators folded into the rolling <c>+N</c> overflow chip.</summary>
    public int OverflowCount => _overflowCount;

    /// <summary>Ordered deduplicated collaborators as shown (first on top).</summary>
    public IReadOnlyList<PresenceUser> OrderedUsers => _orderedUsers;

    /// <summary>Most recent polite live-region announcement (empty until a post-mount join or leave).</summary>
    public string LastAnnouncement => _lastAnnouncement;

    /// <summary>Full history of polite live-region announcements.</summary>
    public IReadOnlyList<string> AnnouncementHistory => _announcementHistory;

    /// <summary>Total number of times <see cref="Build"/> has executed (0 delta during hover glide and 60 fps spring frames).</summary>
    public int BuildCount => _buildCount;

    /// <summary>True while any spring, fade, join pulse, or typing dot animation is stepping.</summary>
    public bool IsAnimating => _animTimer is not null || _anim.HasActiveMotion(EffectiveMotionLevel);

    /// <summary>True while a frame animation timer is currently scheduled (false at rest when nobody is typing).</summary>
    public bool HasActiveTimers => _animTimer is not null;

    /// <summary>True while the 3-dot typing indicator wave is actively running.</summary>
    public bool HasTypingAnimation => _anim.HasTypingUsers && EffectiveMotionLevel == ArcMotionLevel.Full;

    /// <summary>Current animated gliding name pill center X in stack coordinates.</summary>
    public double CurrentLabelX => _anim.LabelX;

    /// <summary>Target gliding name pill center X once settled.</summary>
    public double TargetLabelX => _anim.LabelTargetX;

    /// <summary>Current animated gliding name pill width (px).</summary>
    public double CurrentLabelWidth => _anim.LabelWidth;

    /// <summary>Target gliding name pill width (px).</summary>
    public double TargetLabelWidth => _anim.LabelTargetWidth;

    /// <summary>Current animated gliding name pill opacity (0..1).</summary>
    public double CurrentLabelOpacity => _anim.LabelOpacity;

    /// <summary>Current animated gliding name pill vertical rise offset (px).</summary>
    public double CurrentLabelLiftY => _anim.LabelLiftY;

    /// <summary>Current inner-visual spring lift Y (px) for visible avatar <paramref name="index"/>.</summary>
    public double GetAvatarLiftY(int index) => _anim.GetSlotLiftY(index);

    /// <summary>Current inner-visual spring hover scale for visible avatar <paramref name="index"/>.</summary>
    public double GetAvatarHoverScale(int index) => _anim.GetSlotHoverScale(index);

    /// <summary>Current entrance presence (0..1) for visible avatar <paramref name="index"/>.</summary>
    public double GetAvatarPresence(int index) => _anim.GetSlotPresence(index);

    /// <summary>Current join pulse ring progress (0..1) for <paramref name="userId"/>, or 0 when inactive.</summary>
    public double GetAvatarPulseProgress(string userId) => _anim.GetPulseProgress(userId);

    /// <summary>Opens the collaborator roster popover.</summary>
    public void OpenRoster() => SetRosterOpen(true);

    /// <summary>Closes the collaborator roster popover.</summary>
    public void CloseRoster() => SetRosterOpen(false);

    /// <summary>Toggles the collaborator roster popover.</summary>
    public void ToggleRoster() => SetRosterOpen(!_rosterOpen.Peek());

    protected override void OnMount()
    {
        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        StopAnimTimer();
        UnsubscribeRootInput();
        _anim.Reset();
        _itemRefs.Clear();
        _visualRefs.Clear();
        _pulseSurfaceRefs.Clear();
        _typingSurfaceRefs.Clear();
        _rosterItemRefs.Clear();
        _rosterTypingSurfaceRefs.Clear();
    }

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private void SetRosterOpen(bool open)
    {
        if (open && _orderedUsers.Count == 0)
        {
            open = false;
        }
        if (_rosterOpen.Peek() == open)
        {
            return;
        }
        _rosterOpen.Value = open;
        OnRosterOpenChange?.Invoke(open);
    }

    private static void EnsureRefCount(List<Ref<Element>> list, int count)
    {
        if (count < 0) count = 0;
        while (list.Count < count)
        {
            list.Add(new Ref<Element>());
        }
        if (list.Count > count)
        {
            list.RemoveRange(count, list.Count - count);
        }
    }

    // ────────────────────────── Build (Discrete Prop / Roster Changes Only — 0 Calls During Hover Glide) ──────────────────────────

    protected override Node Build()
    {
        _buildCount++;

        var tokens = ArcThemeManager.Tokens;
        var palette = PresenceStackTokens.ResolvePalette(tokens);
        var motion = MotionLevel ?? tokens.MotionLevel;
        bool fullMotion = motion == ArcMotionLevel.Full;

        // 1. Deduplicate and order collaborators
        PresenceStackMath.BuildOrderedUsers(Users, IsNewestFirst, _orderedUsers);
        int maxVis = PresenceStackMath.ClampMaxVisible(MaxVisible);
        int visibleCount = Math.Min(_orderedUsers.Count, maxVis);
        int overflow = Math.Max(0, _orderedUsers.Count - visibleCount);
        bool rosterOpen = _rosterOpen.Value && _orderedUsers.Count > 0;

        _visibleCount = visibleCount;
        _overflowCount = overflow;

        if (_hoveredIndex >= visibleCount)
        {
            _hoveredIndex = -1;
            _anim.HideLabel(motion);
        }

        // 2. Diff joins & leaves after initial mount (1:1 TKCode.Arc behavior)
        _joinedScratch.Clear();
        _leftNamesScratch.Clear();
        if (_primed)
        {
            for (int i = 0; i < _orderedUsers.Count; i++)
            {
                var u = _orderedUsers[i];
                if (!_knownIds.Contains(u.Id))
                {
                    _joinedScratch.Add(u.Id);
                }
            }
            foreach (var knownId in _knownIds)
            {
                bool stillHere = false;
                for (int i = 0; i < _orderedUsers.Count; i++)
                {
                    if (string.Equals(_orderedUsers[i].Id, knownId, StringComparison.Ordinal))
                    {
                        stillHere = true;
                        break;
                    }
                }
                if (!stillHere && _knownNames.TryGetValue(knownId, out var leftName))
                {
                    _leftNamesScratch.Add(leftName);
                }
            }

            if (AnnouncesChanges && (_joinedScratch.Count > 0 || _leftNamesScratch.Count > 0))
            {
                EmitJoinLeaveAnnouncement();
            }
        }

        double stepPx = PresenceStackTokens.StepPx(Size);
        _anim.SyncSlots(
            _orderedUsers,
            visibleCount,
            _hoveredIndex,
            stepPx,
            _primed ? _joinedScratch : null,
            _primed ? _previousVisibleIndices : null,
            animate: _primed && motion != ArcMotionLevel.Off,
            motion: motion);

        // Update known snapshots for next diff
        _knownIds.Clear();
        _knownNames.Clear();
        for (int i = 0; i < _orderedUsers.Count; i++)
        {
            var u = _orderedUsers[i];
            _knownIds.Add(u.Id);
            _knownNames[u.Id] = u.Name;
        }
        _previousVisibleIndices.Clear();
        _visibleIds.Clear();
        for (int i = 0; i < visibleCount; i++)
        {
            _previousVisibleIndices[_orderedUsers[i].Id] = i;
            _visibleIds.Add(_orderedUsers[i].Id);
        }
        _primed = true;

        // 3. Determine whether any rendered typing indicator needs the 60 fps wave
        bool anyTyping = false;
        for (int i = 0; i < visibleCount; i++)
        {
            if (_orderedUsers[i].Activity == PresenceActivity.Typing)
            {
                anyTyping = true;
                break;
            }
        }
        if (!anyTyping && rosterOpen)
        {
            for (int i = 0; i < _orderedUsers.Count; i++)
            {
                if (_orderedUsers[i].Activity == PresenceActivity.Typing)
                {
                    anyTyping = true;
                    break;
                }
            }
        }
        _anim.SetTypingActive(anyTyping, motion);

        // 4. Sync element ref pools
        EnsureRefCount(_itemRefs, visibleCount);
        EnsureRefCount(_visualRefs, visibleCount);
        EnsureRefCount(_pulseSurfaceRefs, visibleCount);
        _typingSurfaceRefs.Clear();
        _rosterItemRefs.Clear();
        _rosterTypingSurfaceRefs.Clear();

        // 5. Subscribe outside-click & Escape ONLY while roster is open; start/stop anim loop cleanly
        UseEffect(() =>
        {
            SyncRootSubscriptions(rosterOpen);
            return null;
        }, rosterOpen);

        UseEffect(() =>
        {
            ApplyAnimVisuals();
            if (_anim.HasActiveMotion(motion))
            {
                EnsureAnimLoop();
            }
            else
            {
                StopAnimTimer();
            }
            InvalidateAllSurfaces();
            return null;
        }, anyTyping, motion, tokens, visibleCount, rosterOpen);

        // 6. Build overlapping avatar faces + optional "+N" rolling chip
        double innerDiameter = PresenceStackTokens.AvatarDiameter(Size);
        double outerDiameter = innerDiameter + 2.0 * PresenceStackTokens.RingWidth;
        float pulseBoxSize = (float)(outerDiameter * 1.85);
        float pulseOffset = (float)((outerDiameter - pulseBoxSize) * 0.5);
        float avatarOuterRadius = (float)(outerDiameter * 0.5);

        var avatarNodes = new NodeList(visibleCount + 1);
        for (int i = 0; i < visibleCount; i++)
        {
            int idx = i;
            var user = _orderedUsers[i];
            bool isIdle = user.Activity == PresenceActivity.Idle;
            bool isTyping = user.Activity == PresenceActivity.Typing;
            bool isHovered = idx == _hoveredIndex;
            int seriesIdx = PresenceStackMath.SeriesIndexOf(user.Name);
            Color ringColor = palette.ResolveRingColor(user);
            string ringCss = PresenceStackTokens.ToCssRgba(ringColor);

            ElementNode statusBadge;
            if (isTyping)
            {
                var typingRef = new Ref<Element>();
                _typingSurfaceRefs.Add(typingRef);

                var typingSurface = new DrawingSurface(PaintAvatarTypingDots)
                {
                    Ref = typingRef,
                    Width = 16f,
                    Height = 10f,
                    Class = "pointer-events-none block",
                };
                typingSurface.Attributes["aria-hidden"] = "true";

                statusBadge = new Span
                {
                    Class = "pointer-events-none absolute -right-1 -bottom-0.5 inline-flex h-[15px] items-center justify-center rounded-pill border-2 border-surface bg-foreground px-1",
                    Children = [typingSurface],
                };
                statusBadge.Attributes["data-slot"] = "arc-presence-typing-badge";
            }
            else
            {
                string dotColorClass = user.Activity switch
                {
                    PresenceActivity.Idle => "bg-muted",
                    PresenceActivity.Editing => "bg-success",
                    _ => "bg-success",
                };
                statusBadge = new Span
                {
                    Class = ArcProParts.Cn(
                        "pointer-events-none absolute right-0 bottom-0 size-2.5 rounded-pill border-2 border-surface",
                        dotColorClass),
                };
                statusBadge.Attributes["data-slot"] = "arc-presence-status-dot";
            }

            // Expanding newcomer join pulse surface (0 draw calls when no pulse active)
            string capturedUserId = user.Id;
            Color capturedRing = ringColor;
            var pulseSurface = new DrawingSurface(ctx => PaintSlotPulse(ctx, capturedUserId, avatarOuterRadius, capturedRing))
            {
                Ref = _pulseSurfaceRefs[idx],
                Width = pulseBoxSize,
                Height = pulseBoxSize,
                Class = "pointer-events-none absolute",
                Style = FormattableString.Invariant($"left:{pulseOffset:0.##}px;top:{pulseOffset:0.##}px;"),
            };
            pulseSurface.Attributes["aria-hidden"] = "true";

            // Colored 2 px identity ring + outer surface separation ring
            var avatarFace = new Avatar
            {
                Name = user.Name,
                Src = user.AvatarSrc,
                Size = Size,
                Class = isIdle ? "opacity-[0.45]" : null,
            };

            var ringFrame = new Div
            {
                Class = "relative inline-flex rounded-pill ring-2 ring-surface",
                Style = FormattableString.Invariant($"border: {PresenceStackTokens.RingWidth:0.#}px solid {ringCss};"),
                Children = [avatarFace],
            };

            var visual = new Div
            {
                Ref = _visualRefs[idx],
                Class = "relative inline-flex rounded-pill",
                Children = [pulseSurface, ringFrame, statusBadge],
            };
            visual.Attributes["data-slot"] = "arc-presence-visual";

            int zIndex = isHovered ? 200 : 100 - idx;
            var btn = new UIButton
            {
                Key = user.Id,
                Ref = _itemRefs[idx],
                Class = ArcProParts.Cn(
                    "relative inline-flex rounded-pill border-0 bg-transparent p-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    idx > 0 ? "-ml-[10px]" : null),
                Style = FormattableString.Invariant($"z-index: {zIndex};"),
                OnPointerEnter = _ => OnAvatarEnter(idx),
                OnPointerLeave = _ => OnAvatarLeave(idx),
                OnFocusIn = _ => OnAvatarEnter(idx),
                OnFocusOut = _ => OnAvatarLeave(idx),
                OnClick = _ => ToggleRoster(),
                Children = [visual],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = PresenceStackMath.Describe(user, SelfId, IdleText);
            btn.Attributes["data-slot"] = "arc-presence-avatar";
            btn.Attributes["data-user-id"] = user.Id;
            btn.Attributes["data-series"] = seriesIdx.ToString(CultureInfo.InvariantCulture);
            btn.Attributes["data-activity"] = PresenceStackMath.ActivityToken(user.Activity);
            btn.Attributes["data-hovered"] = isHovered ? "true" : "false";
            avatarNodes.Add(btn);
        }

        if (overflow > 0)
        {
            string overflowSizeStyle = FormattableString.Invariant($"width:{outerDiameter:0.##}px;height:{outerDiameter:0.##}px;z-index:{100 - visibleCount};");
            var overflowBtn = new UIButton
            {
                Key = "__arc-presence-overflow",
                Ref = _overflowRef,
                Class = "-ml-[10px] relative inline-flex shrink-0 items-center justify-center rounded-pill border border-border bg-surface-muted p-0 text-[11px] font-semibold text-secondary ring-2 ring-surface arc-press-96 hover:bg-control-track-hover hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Style = overflowSizeStyle,
                OnClick = _ => ToggleRoster(),
                Children =
                [
                    new Span("+") { Class = "text-[11px] font-semibold leading-none" },
                    new ArcRollingDigits
                    {
                        Text = overflow.ToString(CultureInfo.InvariantCulture),
                        Class = "text-[11px] font-semibold tabular-nums leading-none",
                    },
                ],
            };
            overflowBtn.Attributes["type"] = "button";
            overflowBtn.Attributes["aria-expanded"] = rosterOpen ? "true" : "false";
            overflowBtn.Attributes["aria-haspopup"] = "dialog";
            overflowBtn.Attributes["aria-label"] = PresenceStackMath.FormatOverflowAriaLabel(overflow);
            overflowBtn.Attributes["data-slot"] = "arc-presence-overflow";
            avatarNodes.Add(overflowBtn);
        }

        var stack = new Div
        {
            Ref = _stackRef,
            Class = "relative inline-flex items-center",
            OnKeyDown = OnStackKeyDown,
            Children = avatarNodes,
        };
        stack.Attributes["data-slot"] = "arc-presence-stack";
        stack.Attributes["role"] = "group";

        // 7. Single gliding floating name + activity pill (0 PresenceStack rebuilds on hover glide!)
        double labelW = _anim.LabelWidth;
        bool labelVis = _anim.LabelInitialized && (_anim.LabelOpacity > 0.002 || _anim.LabelVisible);
        _lastAppliedLabelVis = labelVis;
        _lastAppliedPillWidth = labelW > 0.5 ? labelW : double.NaN;

        var pillMeasure = new Span
        {
            Ref = _pillMeasureRef,
            Class = "inline-flex shrink-0 items-center gap-1.5 whitespace-nowrap",
            Children = [new PresencePillContent { Channel = _pillChannel }],
        };

        var labelPillShell = new Div
        {
            Ref = _pillShellRef,
            Class = "inline-flex items-center justify-center overflow-hidden rounded-pill border border-border bg-foreground px-2.5 py-1 text-[11px] font-medium whitespace-nowrap text-background shadow-raised",
            Style = labelW > 0.5 ? FormattableString.Invariant($"width:{labelW:0.##}px;") : null,
            Children = [pillMeasure],
        };
        labelPillShell.Attributes["data-slot"] = "arc-presence-summary";

        var glidingLabel = new Div
        {
            Ref = _glidingLabelRef,
            Class = "pointer-events-none absolute -top-9 left-0 z-30",
            Style = labelVis ? "visibility:visible;" : "visibility:hidden;",
            Children = [labelPillShell],
        };
        glidingLabel.Attributes["aria-hidden"] = "true";
        glidingLabel.Attributes["data-slot"] = "arc-presence-gliding-label";

        var stackWrapper = new Div
        {
            Class = "relative inline-flex items-center",
            Children = [glidingLabel, stack],
        };

        var rowChildren = new NodeList(2) { stackWrapper };

        // 8. Optional rolling collaborator count pill (never shifts on avatar hover!)
        if (ShowCount)
        {
            rowChildren.Add(BuildCountPill());
        }

        var announcer = new Span(_lastAnnouncement)
        {
            Class = "sr-only",
        };
        announcer.Attributes["role"] = "status";
        announcer.Attributes["aria-live"] = "polite";
        announcer.Attributes["aria-atomic"] = "true";
        announcer.Attributes["data-slot"] = "arc-presence-announcer";

        var rootChildren = new NodeList(3)
        {
            new Div { Class = "inline-flex items-center", Children = rowChildren },
            announcer,
        };

        // 9. Expandable collaborator roster popover
        if (rosterOpen)
        {
            rootChildren.Add(BuildRosterPopover(palette));
        }

        var rootNode = new Div
        {
            Ref = _rootRef,
            OnKeyDown = OnRootKeyDown,
            Children = rootChildren,
        };
        rootNode.Attributes["role"] = "region";
        rootNode.Attributes["aria-label"] = PresenceStackMath.FormatStackAriaLabel(Label, _orderedUsers.Count, CountLabel);
        rootNode.Attributes["data-empty"] = _orderedUsers.Count == 0 ? "true" : "false";
        rootNode.Attributes["data-overflowing"] = overflow > 0 ? "true" : "false";
        rootNode.Attributes["data-roster-open"] = rosterOpen ? "true" : "false";

        return ArcProParts.Style(
            rootNode,
            "arc-presence-root",
            "relative inline-flex flex-col items-start pt-8",
            Class,
            Rest);
    }

    private Node BuildCountPill()
    {
        int total = _orderedUsers.Count;
        var parts = new NodeList(4)
        {
            new Span
            {
                Class = ArcProParts.Cn(
                    "size-1.5 rounded-pill shrink-0",
                    total > 0 ? "bg-success" : "bg-muted"),
            },
        };

        if (!string.IsNullOrWhiteSpace(CountLabel))
        {
            parts.Add(new ArcRollingDigits
            {
                Text = total.ToString(CultureInfo.InvariantCulture),
                Class = "whitespace-nowrap text-xs font-medium tabular-nums text-foreground",
            });
            parts.Add(new UIText(CountLabel!)
            {
                Class = "whitespace-nowrap text-xs text-secondary",
            });
        }
        else if (!string.IsNullOrEmpty(SelfId) && total > 1)
        {
            parts.Add(new UIText("You and") { Class = "whitespace-nowrap text-xs font-medium text-foreground" });
            parts.Add(new ArcRollingDigits
            {
                Text = (total - 1).ToString(CultureInfo.InvariantCulture),
                Class = "whitespace-nowrap text-xs font-medium tabular-nums text-foreground",
            });
            parts.Add(new UIText(total - 1 == 1 ? "other" : "others") { Class = "whitespace-nowrap text-xs font-medium text-foreground" });
        }
        else
        {
            parts.Add(new ArcRollingDigits
            {
                Text = total.ToString(CultureInfo.InvariantCulture),
                Class = "whitespace-nowrap text-xs font-medium tabular-nums text-foreground",
            });
            parts.Add(new UIText("here now") { Class = "whitespace-nowrap text-xs font-medium text-foreground" });
        }

        var countPill = new Div
        {
            Class = "ml-2 inline-flex shrink-0 items-center gap-1.5 whitespace-nowrap rounded-pill border border-border-subtle bg-surface-muted/70 px-2.5 py-1 text-xs text-secondary",
            Children = parts,
        };
        countPill.Attributes["data-slot"] = "arc-presence-count";
        return countPill;
    }

    private Node BuildRosterPopover(PresenceStackPalette palette)
    {
        var sorted = PresenceStackMath.SortRoster(_orderedUsers, GroupRosterByActivity);
        int activeCount = 0;
        for (int i = 0; i < sorted.Count; i++)
        {
            if (sorted[i].Activity != PresenceActivity.Idle)
            {
                activeCount++;
            }
        }
        int idleCount = sorted.Count - activeCount;
        bool showGroupHeaders = GroupRosterByActivity && activeCount > 0 && idleCount > 0;

        var headerRight = new NodeList(2);
        if (activeCount > 0 && idleCount > 0)
        {
            headerRight.Add(new Span(FormattableString.Invariant($"{activeCount} active"))
            {
                Class = "rounded-pill bg-success-subtle px-1.5 py-0.5 text-[10px] font-medium text-success",
            });
        }
        headerRight.Add(new ArcRollingDigits
        {
            Text = sorted.Count.ToString(CultureInfo.InvariantCulture),
            Class = "text-xs font-semibold tabular-nums text-muted",
        });

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle px-2.5 py-1.5 mb-1",
            Children =
            [
                new UIText(Heading) { Class = "text-xs font-semibold text-foreground" },
                new Div { Class = "inline-flex items-center gap-1.5", Children = headerRight },
            ],
        };

        var listNodes = new NodeList(sorted.Count + 2);
        bool emittedActiveHeader = false;
        bool emittedIdleHeader = false;

        for (int i = 0; i < sorted.Count; i++)
        {
            var u = sorted[i];
            bool isIdle = u.Activity == PresenceActivity.Idle;

            if (showGroupHeaders)
            {
                if (!isIdle && !emittedActiveHeader)
                {
                    emittedActiveHeader = true;
                    listNodes.Add(BuildRosterSectionHeader("Active", activeCount));
                }
                else if (isIdle && !emittedIdleHeader)
                {
                    emittedIdleHeader = true;
                    listNodes.Add(BuildRosterSectionHeader(IdleText, idleCount));
                }
            }

            int rowIndex = _rosterItemRefs.Count;
            var rowRef = new Ref<Element>();
            _rosterItemRefs.Add(rowRef);

            Color ringColor = palette.ResolveRingColor(u);
            string ringCss = PresenceStackTokens.ToCssRgba(ringColor);
            bool isSelf = !string.IsNullOrEmpty(SelfId) && string.Equals(u.Id, SelfId, StringComparison.Ordinal);

            var rowAvatar = new Div
            {
                Class = "relative inline-flex shrink-0 rounded-pill",
                Style = FormattableString.Invariant($"border: 1.5px solid {ringCss};"),
                Children =
                [
                    new Avatar
                    {
                        Name = u.Name,
                        Src = u.AvatarSrc,
                        Size = ControlSize.Small,
                        Class = isIdle ? "opacity-[0.45]" : null,
                    },
                ],
            };

            string displayName = PresenceStackMath.FormatDisplayName(u, SelfId);
            string detail = PresenceStackMath.FormatActivityDetail(u, IdleText);

            var statusBadge = BuildRosterStatusBadge(u.Activity);

            var capturedUser = u;
            var itemBtn = new UIButton
            {
                Key = "roster-" + u.Id,
                Ref = rowRef,
                Class = "flex w-full items-center justify-between gap-2.5 rounded-control border-0 bg-transparent px-2.5 py-1.5 text-left hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:bg-surface-muted focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnKeyDown = e => OnRosterItemKeyDown(rowIndex, e),
                OnClick = _ =>
                {
                    OnUserClick?.Invoke(capturedUser);
                    CloseRoster();
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2.5",
                        Children =
                        [
                            rowAvatar,
                            new Div
                            {
                                Class = "flex min-w-0 flex-col",
                                Children =
                                [
                                    new UIText(displayName)
                                    {
                                        Class = ArcProParts.Cn(
                                            "truncate text-xs font-medium",
                                            isIdle ? "text-secondary" : "text-foreground"),
                                    },
                                    new UIText(detail) { Class = "truncate text-[11px] text-muted" },
                                ],
                            },
                        ],
                    },
                    statusBadge,
                ],
            };
            itemBtn.Attributes["type"] = "button";
            itemBtn.Attributes["role"] = "menuitem";
            itemBtn.Attributes["aria-label"] = PresenceStackMath.Describe(u, SelfId, IdleText);
            itemBtn.Attributes["data-slot"] = "arc-presence-roster-item";
            itemBtn.Attributes["data-user-id"] = u.Id;
            itemBtn.Attributes["data-activity"] = PresenceStackMath.ActivityToken(u.Activity);
            if (isSelf)
            {
                itemBtn.Attributes["data-self"] = "true";
            }
            listNodes.Add(itemBtn);
        }

        var scrollList = new Div
        {
            Class = "flex flex-col gap-0.5 max-h-[320px] overflow-y-auto",
            Children = listNodes,
        };

        var popover = new Div
        {
            Key = "__arc-presence-roster",
            Class = "mt-2 w-[296px] min-w-[272px] rounded-panel border border-border bg-surface-raised p-1.5 shadow-floating z-40",
            Children = [header, scrollList],
        };
        popover.Attributes["role"] = "dialog";
        popover.Attributes["aria-label"] = Heading;
        popover.Attributes["data-slot"] = "arc-presence-roster";
        return popover;
    }

    private static Node BuildRosterSectionHeader(string label, int count)
    {
        var row = new Div
        {
            Class = "flex items-center justify-between px-2.5 pt-1.5 pb-0.5 text-[10px] font-semibold uppercase tracking-wider text-muted",
            Children =
            [
                new UIText(label),
                new UIText(count.ToString(CultureInfo.InvariantCulture)) { Class = "tabular-nums" },
            ],
        };
        row.Attributes["data-slot"] = "arc-presence-roster-group";
        return row;
    }

    private Node BuildRosterStatusBadge(PresenceActivity activity)
    {
        if (activity == PresenceActivity.Typing)
        {
            var surfRef = new Ref<Element>();
            _rosterTypingSurfaceRefs.Add(surfRef);
            var surface = new DrawingSurface(PaintRosterTypingDots)
            {
                Ref = surfRef,
                Width = 16f,
                Height = 10f,
                Class = "pointer-events-none block",
            };
            surface.Attributes["aria-hidden"] = "true";

            var badge = new Span
            {
                Class = "inline-flex shrink-0 items-center gap-1 rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-medium text-accent",
                Children =
                [
                    surface,
                    new UIText(PresenceStackMath.FormatActivityBadge(activity, IdleText)),
                ],
            };
            badge.Attributes["data-slot"] = "arc-presence-roster-badge";
            return badge;
        }

        string pillClass = activity switch
        {
            PresenceActivity.Editing => "bg-accent-subtle text-accent",
            PresenceActivity.Viewing => "bg-success-subtle text-success",
            _ => "bg-surface-muted text-muted",
        };
        string dotClass = activity switch
        {
            PresenceActivity.Editing => "bg-accent",
            PresenceActivity.Viewing => "bg-success",
            _ => "bg-muted",
        };

        var pill = new Span
        {
            Class = ArcProParts.Cn("inline-flex shrink-0 items-center gap-1 rounded-pill px-2 py-0.5 text-[10px] font-medium", pillClass),
            Children =
            [
                new Span { Class = ArcProParts.Cn("size-1.5 rounded-pill shrink-0", dotClass) },
                new UIText(PresenceStackMath.FormatActivityBadge(activity, IdleText)),
            ],
        };
        pill.Attributes["data-slot"] = "arc-presence-roster-badge";
        return pill;
    }

    // ────────────────────────── Hover & Focus Glide (ZERO PresenceStack DOM Rebuilds!) ──────────────────────────

    private void OnAvatarEnter(int index)
    {
        if (_unmounted || index < 0 || index >= _visibleCount || index >= _orderedUsers.Count)
        {
            return;
        }

        var user = _orderedUsers[index];
        var motion = EffectiveMotionLevel;
        bool wasHidden = !_anim.LabelInitialized || (!_anim.LabelVisible && _anim.LabelOpacity <= 0.01);

        _hoveredIndex = index;
        _lastHoveredUser = user;
        OnHoverChange?.Invoke(user);

        // Update ONLY the isolated leaf text pill (PresenceStack.BuildCount stays CONSTANT!)
        var palette = PresenceStackTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        _pillChannel.Update(user, SelfId, IdleText, palette);

        double targetX = MeasureAvatarCenterX(index);
        string displayName = PresenceStackMath.FormatDisplayName(user, SelfId);
        string detail = PresenceStackMath.FormatActivityDetail(user, IdleText);
        double estWidth = PresenceStackMath.EstimateLabelWidth(displayName, detail);

        _anim.SetHover(index, targetX, estWidth, motion);
        ApplyAvatarZIndices();
        ApplyAnimVisuals();
        EnsureAnimLoop();

        // Refine exact post-layout center X and pill width once PresencePillContent has laid out
        int seq = ++_hoverMeasureSeq;
        Root?.RequestAfterLayout(() =>
        {
            if (_unmounted || seq != _hoverMeasureSeq || _hoveredIndex != index)
            {
                return;
            }
            double realX = MeasureAvatarCenterX(index);
            double realW = MeasurePillNaturalWidth(estWidth);
            bool needsMotion = _anim.RetargetLabelGeometry(realX, realW, snapIfFresh: wasHidden, EffectiveMotionLevel);
            ApplyAnimVisuals();
            if (needsMotion)
            {
                EnsureAnimLoop();
            }
        });
    }

    private void OnAvatarLeave(int index)
    {
        if (_unmounted || _hoveredIndex != index)
        {
            return;
        }

        _hoveredIndex = -1;
        _hoverMeasureSeq++;
        OnHoverChange?.Invoke(null);

        // Do NOT clear _pillChannel — preserves last hovered user's text while fading out smoothly!
        _anim.SetHover(-1, _anim.LabelTargetX, _anim.LabelTargetWidth, EffectiveMotionLevel);
        ApplyAvatarZIndices();
        ApplyAnimVisuals();
        EnsureAnimLoop();
    }

    private double MeasureAvatarCenterX(int index)
    {
        if (index >= 0 && index < _itemRefs.Count
            && _itemRefs[index].Current is { IsAttached: true } btnEl
            && _stackRef.Current is { IsAttached: true } stackEl)
        {
            var btnRect = btnEl.GetBoundingClientRect();
            var stackRect = stackEl.GetBoundingClientRect();
            if (btnRect.IsFinite && stackRect.IsFinite && btnRect.Width > 0.5f)
            {
                return (btnRect.Left - stackRect.Left) + btnRect.Width * 0.5;
            }
        }
        return PresenceStackMath.AvatarCenterX(index, Size);
    }

    private double MeasurePillNaturalWidth(double fallback)
    {
        if (_pillMeasureRef.Current is { IsAttached: true } measureEl)
        {
            var rect = measureEl.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 0.5f)
            {
                // Add px-2.5 (10px * 2) + 2px border
                return Math.Ceiling(rect.Width) + 22.0;
            }
        }
        return fallback;
    }

    // ────────────────────────── Keyboard Navigation (1:1 TKCode.Arc) ──────────────────────────

    private void OnStackKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && _rosterOpen.Peek())
        {
            CloseRoster();
            ReturnFocusToTrigger();
            e.PreventDefault();
            e.StopPropagation();
            return;
        }

        var parts = CollectStackFocusables();
        if (parts.Count == 0)
        {
            return;
        }

        var focused = Root?.FocusManager.FocusedElement;
        int current = -1;
        for (int i = 0; i < parts.Count; i++)
        {
            if (ReferenceEquals(parts[i], focused) || IsInsideElement(focused, parts[i]))
            {
                current = i;
                break;
            }
        }
        if (current < 0)
        {
            return;
        }

        int? next = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => Math.Min(parts.Count - 1, current + 1),
            "ArrowLeft" or "ArrowUp" => Math.Max(0, current - 1),
            "Home" => 0,
            "End" => parts.Count - 1,
            _ => null,
        };

        if (next is { } targetIdx)
        {
            parts[targetIdx].Focus();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void OnRosterItemKeyDown(int rowIndex, KeyEvent e)
    {
        if (e.Key == "Escape")
        {
            CloseRoster();
            ReturnFocusToTrigger();
            e.PreventDefault();
            e.StopPropagation();
            return;
        }

        int count = _rosterItemRefs.Count;
        if (count == 0)
        {
            return;
        }

        int? next = e.Key switch
        {
            "ArrowDown" => (rowIndex + 1) % count,
            "ArrowUp" => (rowIndex - 1 + count) % count,
            "Home" => 0,
            "End" => count - 1,
            _ => null,
        };

        if (next is { } targetIdx && targetIdx >= 0 && targetIdx < count)
        {
            _rosterItemRefs[targetIdx].Current?.Focus();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void OnRootKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && _rosterOpen.Peek())
        {
            CloseRoster();
            ReturnFocusToTrigger();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private List<Element> CollectStackFocusables()
    {
        var list = new List<Element>(_itemRefs.Count + 1);
        for (int i = 0; i < _itemRefs.Count; i++)
        {
            if (_itemRefs[i].Current is { IsAttached: true } el)
            {
                list.Add(el);
            }
        }
        if (_overflowCount > 0 && _overflowRef.Current is { IsAttached: true } ovEl)
        {
            list.Add(ovEl);
        }
        return list;
    }

    private void ReturnFocusToTrigger()
    {
        if (_overflowCount > 0 && _overflowRef.Current is { IsAttached: true } ovEl)
        {
            ovEl.Focus();
            return;
        }
        if (_itemRefs.Count > 0 && _itemRefs[0].Current is { IsAttached: true } firstEl)
        {
            firstEl.Focus();
        }
    }

    // ────────────────────────── Outside-Click & Global Escape Dismissal ──────────────────────────

    private void SyncRootSubscriptions(bool watch)
    {
        var root = Root;
        if (!watch || root is null)
        {
            UnsubscribeRootInput();
            return;
        }
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        UnsubscribeRootInput();
        _subscribedRoot = root;
        _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        _subscribedRoot.Input.PreviewKeyDown += OnRootPreviewKeyDown;
    }

    private void UnsubscribeRootInput()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot.Input.PreviewKeyDown -= OnRootPreviewKeyDown;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (!_rosterOpen.Peek())
        {
            return;
        }
        if (IsInsideElement(e.Target, _rootRef.Current))
        {
            return;
        }
        CloseRoster();
    }

    private void OnRootPreviewKeyDown(KeyEvent e)
    {
        if (e.Key == "Escape" && _rosterOpen.Peek())
        {
            CloseRoster();
            ReturnFocusToTrigger();
        }
    }

    private static bool IsInsideElement(Element? target, Element? ancestor)
    {
        if (target is null || ancestor is null) return false;
        for (var cur = target; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor)) return true;
        }
        return false;
    }

    // ────────────────────────── Polite Live Region Announcements ──────────────────────────

    private void EmitJoinLeaveAnnouncement()
    {
        var parts = new List<string>(_joinedScratch.Count + _leftNamesScratch.Count);
        for (int i = 0; i < _orderedUsers.Count; i++)
        {
            var u = _orderedUsers[i];
            if (_joinedScratch.Contains(u.Id))
            {
                parts.Add(u.Name + " joined");
            }
        }
        for (int i = 0; i < _leftNamesScratch.Count; i++)
        {
            parts.Add(_leftNamesScratch[i] + " left");
        }
        if (parts.Count == 0)
        {
            return;
        }
        string message = string.Join(", ", parts);
        _lastAnnouncement = message;
        _announcementHistory.Add(message);
    }

    // ────────────────────────── Zero-DOM-Rebuild 60 fps Animation Loop ──────────────────────────

    private void EnsureAnimLoop()
    {
        var motion = EffectiveMotionLevel;
        if (_unmounted || _animTimer is not null || !_anim.HasActiveMotion(motion) || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastAnimClock = clock.Now;
        _hasLastAnimClock = true;
        _onAnimFrameDelegate ??= OnAnimFrame;
        _animTimer = clock.Schedule(s_frameInterval, _onAnimFrameDelegate);
    }

    private void StopAnimTimer()
    {
        _viewport?.Cancel();
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastAnimClock = false;
    }

    private void OnAnimFrame()
    {
        _animTimer = null;
        if (_unmounted || Root?.Clock is not { } clock)
        {
            return;
        }

        if (DemoViewport.Enabled && (_viewport ??= new(_rootRef, EnsureAnimLoop)).WaitIfHidden(Root))
            return;

        double dt = _hasLastAnimClock ? (clock.Now - _lastAnimClock).TotalSeconds : 0.016;
        _lastAnimClock = clock.Now;
        _hasLastAnimClock = true;
        if (dt <= 0.0005 || dt > 0.08)
        {
            dt = 0.016;
        }

        var motion = EffectiveMotionLevel;
        bool hadPulses = _anim.HasActivePulses;
        bool moving = _anim.Step(dt, motion, out bool visualsMoved);

        // Only update DOM visual overrides when avatar or label springs actually moved (0 work during idle typing!).
        if (visualsMoved)
        {
            ApplyAnimVisuals();
        }

        if (_anim.HasTypingUsers && motion == ArcMotionLevel.Full)
        {
            InvalidateTypingSurfaces();
        }
        if (hadPulses || _anim.HasActivePulses)
        {
            InvalidatePulseSurfaces();
        }

        if (moving)
        {
            _onAnimFrameDelegate ??= OnAnimFrame;
            _animTimer = clock.Schedule(s_frameInterval, _onAnimFrameDelegate);
        }
        else
        {
            _hasLastAnimClock = false;
        }
    }

    private void ApplyAvatarZIndices()
    {
        for (int i = 0; i < _itemRefs.Count; i++)
        {
            if (_itemRefs[i].Current is { } el)
            {
                bool hovered = i == _hoveredIndex;
                el.SetStyleOverride("z-index", (hovered ? 200 : 100 - i).ToString(CultureInfo.InvariantCulture));
                el.SetAttributeOverride("data-hovered", hovered ? "true" : "false");
            }
        }
    }

    private void ApplyAnimVisuals()
    {
        bool fullMotion = EffectiveMotionLevel == ArcMotionLevel.Full;

        // 1. Gliding floating name + activity pill (compositor VisualProps — zero CSS parsing/restyle!)
        if (_glidingLabelRef.Current is { } labelEl)
        {
            double labelW = _anim.LabelWidth;
            double leftX = _anim.LabelX - labelW * 0.5;
            double liftY = fullMotion ? _anim.LabelLiftY : 0.0;
            double op = Math.Clamp(_anim.LabelOpacity, 0.0, 1.0);
            bool vis = _anim.LabelInitialized && (op > 0.002 || _anim.LabelVisible);

            if (_lastAppliedLabelVis != vis)
            {
                _lastAppliedLabelVis = vis;
                labelEl.SetStyleOverride("visibility", vis ? "visible" : "hidden");
            }

            if (!vis)
            {
                labelEl.SetVisualOverride(new VisualProps { Opacity = 0f });
            }
            else
            {
                labelEl.SetVisualOverride(new VisualProps
                {
                    TranslateX = (float)Math.Round(leftX, 2),
                    TranslateY = (float)Math.Round(liftY, 2),
                    Opacity = (float)Math.Round(op, 3),
                });
            }
        }

        if (_pillShellRef.Current is { } pillEl && _anim.LabelWidth > 0.5)
        {
            double w = _anim.LabelWidth;
            if (double.IsNaN(_lastAppliedPillWidth) || Math.Abs(w - _lastAppliedPillWidth) > 0.05)
            {
                _lastAppliedPillWidth = w;
                pillEl.SetStyleOverride("width", FormattableString.Invariant($"{w:0.##}px"));
            }
        }

        // 2. Per-avatar inner-visual spring lift, hover scale, entrance scale, slide X & opacity
        for (int i = 0; i < _visualRefs.Count; i++)
        {
            if (_visualRefs[i].Current is { } visEl)
            {
                double liftY = fullMotion ? _anim.GetSlotLiftY(i) : 0.0;
                double slideX = fullMotion ? _anim.GetSlotSlideX(i) : 0.0;
                double scale = _anim.GetSlotEffectiveScale(i, fullMotion);
                double presenceOp = Math.Clamp(_anim.GetSlotPresence(i), 0.0, 1.0);

                if (Math.Abs(slideX) < 0.005 && Math.Abs(liftY) < 0.005 && Math.Abs(scale - 1.0) < 0.0005 && presenceOp >= 0.999)
                {
                    visEl.ClearVisualOverride();
                }
                else
                {
                    float rScale = (float)Math.Round(scale, 4);
                    visEl.SetVisualOverride(new VisualProps
                    {
                        TranslateX = (float)Math.Round(slideX, 2),
                        TranslateY = (float)Math.Round(liftY, 2),
                        ScaleX = rScale,
                        ScaleY = rScale,
                        Opacity = (float)Math.Round(presenceOp, 3),
                    });
                }
            }
        }
    }

    // ────────────────────────── Retained DrawingSurface Painters ──────────────────────────

    private void PaintAvatarTypingDots(DrawingSurfacePaintContext ctx)
    {
        var palette = PresenceStackTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        PresenceStackPainter.PaintTypingDots(
            ctx.DrawingContext,
            ctx.ContentBox,
            _anim.TypingPhaseSeconds,
            EffectiveMotionLevel == ArcMotionLevel.Full,
            palette.TypingDotFg);
    }

    private void PaintRosterTypingDots(DrawingSurfacePaintContext ctx)
    {
        var palette = PresenceStackTokens.ResolvePalette(ArcThemeManager.PeekTokens());
        PresenceStackPainter.PaintTypingDots(
            ctx.DrawingContext,
            ctx.ContentBox,
            _anim.TypingPhaseSeconds,
            EffectiveMotionLevel == ArcMotionLevel.Full,
            palette.Accent);
    }

    private void PaintSlotPulse(DrawingSurfacePaintContext ctx, string userId, float outerRadius, Color ringColor)
    {
        if (!_anim.TryGetPulse(userId, out double elapsed))
        {
            return;
        }
        PresenceStackPainter.PaintJoinPulse(ctx.DrawingContext, ctx.ContentBox, elapsed, outerRadius, ringColor);
    }

    private void InvalidateAllSurfaces()
    {
        InvalidateTypingSurfaces();
        InvalidatePulseSurfaces();
    }

    private void InvalidateTypingSurfaces()
    {
        for (int i = 0; i < _typingSurfaceRefs.Count; i++)
        {
            if (_typingSurfaceRefs[i].Current is DrawingSurfaceElement el)
            {
                el.InvalidatePaint();
            }
        }
        for (int i = 0; i < _rosterTypingSurfaceRefs.Count; i++)
        {
            if (_rosterTypingSurfaceRefs[i].Current is DrawingSurfaceElement el)
            {
                el.InvalidatePaint();
            }
        }
    }

    private void InvalidatePulseSurfaces()
    {
        for (int i = 0; i < _pulseSurfaceRefs.Count; i++)
        {
            if (_pulseSurfaceRefs[i].Current is DrawingSurfaceElement el)
            {
                el.InvalidatePaint();
            }
        }
    }
}

// ────────────────────────── Isolated Zero-Parent-Rebuild Leaf Components ──────────────────────────

internal sealed class PresencePillChannel
{
    public PresenceUser? User { get; private set; }
    public string? SelfId { get; private set; }
    public string IdleText { get; private set; } = "Idle";
    public Color DotColor { get; private set; }

    public event Action? Changed;

    public void Update(PresenceUser user, string? selfId, string idleText, in PresenceStackPalette palette)
    {
        User = user;
        SelfId = selfId;
        IdleText = idleText;
        DotColor = user.Activity switch
        {
            PresenceActivity.Typing => palette.Accent,
            PresenceActivity.Idle => palette.TextMuted,
            _ => palette.Success,
        };
        Changed?.Invoke();
    }
}

internal sealed partial class PresencePillContent : Component
{
    private readonly State<int> _rev = new(0);
    private PresencePillChannel? _bound;

    public PresencePillChannel? Channel { get; set; }

    protected override void OnMount()
    {
        Bind(Channel);
    }

    protected override void OnUnmount()
    {
        Unbind();
    }

    private void Bind(PresencePillChannel? channel)
    {
        if (ReferenceEquals(_bound, channel))
        {
            return;
        }
        Unbind();
        _bound = channel;
        if (_bound is not null)
        {
            _bound.Changed += OnChannelChanged;
        }
    }

    private void Unbind()
    {
        if (_bound is not null)
        {
            _bound.Changed -= OnChannelChanged;
            _bound = null;
        }
    }

    private void OnChannelChanged()
    {
        if (IsMounted)
        {
            _rev.Value = _rev.Peek() + 1;
        }
    }

    protected override Node Build()
    {
        Bind(Channel);
        _ = _rev.Value;
        var user = Channel?.User;
        if (user is null)
        {
            return new Fragment([]);
        }

        string name = PresenceStackMath.FormatDisplayName(user, Channel!.SelfId);
        string detail = PresenceStackMath.FormatActivityDetail(user, Channel.IdleText);
        string dotCss = PresenceStackTokens.ToCssRgba(Channel.DotColor);

        return new Span
        {
            Class = "inline-flex items-center gap-1.5 whitespace-nowrap",
            Children =
            [
                new Span
                {
                    Class = "size-1.5 rounded-pill shrink-0",
                    Style = "background-color: " + dotCss + ";",
                },
                new UIText(name),
                new Span("\u00b7 " + detail) { Class = "opacity-75" },
            ],
        };
    }
}
