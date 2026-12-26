// Ported from Arc's free site-header block (MIT, Copyright (c) 2026 Elia Kuratli).
using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Presentation variant of <see cref="SiteHeader"/>.</summary>
public enum SiteHeaderVariant
{
    /// <summary>Left brand, nav items with spring-height mega panels and gliding hover/active indicators, right actions.</summary>
    Mega,
    /// <summary>Left brand, flat navigation links with gliding hover pill and active underline, right actions.</summary>
    Simple,
    /// <summary>Three-column grid with centered pill navigation container and morphing active pill.</summary>
    Centered,
}

/// <summary>Origin of a navigation activation inside <see cref="SiteHeader"/>.</summary>
public enum SiteHeaderNavigationKind
{
    Item,
    PanelLink,
    Feature,
    Brand,
    PrimaryAction,
    SecondaryAction,
}

/// <summary>Navigation event payload emitted by <see cref="SiteHeader"/>.</summary>
public sealed record SiteHeaderNavigateEventArgs(
    string Label,
    string? Href,
    string? Section,
    SiteHeaderNavigationKind Kind);

/// <summary>A destination link inside a <see cref="SiteHeader"/> mega panel or mobile sheet.</summary>
public sealed record SiteHeaderLink(
    string Label,
    string Description,
    SvgDocument? Icon = null,
    string? Href = null);

/// <summary>Featured highlight card inside a <see cref="SiteHeader"/> mega panel.</summary>
public sealed record SiteHeaderFeature(
    string Title,
    string Description,
    string? Href = null,
    bool ShowFacadeArtwork = true);

/// <summary>A top-level navigation item of <see cref="SiteHeader"/>.</summary>
public sealed record SiteHeaderItem(
    string Value,
    string Label,
    string? Href = null,
    IReadOnlyList<SiteHeaderLink>? Links = null,
    SiteHeaderFeature? Feature = null);

/// <summary>Legacy mega-menu destination descriptor kept for backwards compatibility.</summary>
public sealed record HeaderMegaItem(string Title, string Description, SvgDocument Icon, string? Badge = null);

/// <summary>
/// Marketing site header ported from Arc's site-header block: <see cref="SiteHeaderVariant.Mega"/>,
/// <see cref="SiteHeaderVariant.Simple"/> and <see cref="SiteHeaderVariant.Centered"/> layouts, a background that turns solid
/// with scroll hysteresis, a gliding hover pill, a morphing current indicator, a mega panel that floats over the page while its
/// sections cross-fade in the direction you moved, and a menu sheet for narrow containers.
/// </summary>
/// <remarks>
/// Opening, switching, closing, hovering and scrolling never rebuild the component, and everything that moves is a compositor slot.
/// Even the panel height is one: its surface is two clipped halves that slide apart. Only the width of the centered indicator runs
/// layout, when the current item changes.
/// </remarks>
public sealed partial class SiteHeader : Component
{
    private const int HoverIntentMs = 70;
    private const int LeaveGraceMs = 180;
    private const double Travel = 36.0;
    private const double PanelDrop = 6.0;
    private const double PanelShrink = 0.015;
    private const double ExitDrop = 2.0 / 3.0; // 4px and 0.99, as a fraction of the 6px and 0.985 entrance
    private const float HoverCap = 12f;
    private const float UnderlineBase = 100f;
    private const double BarHeight = 65.0;
    private const float SurfaceCut = 64f;      // where the two halves of the panel surface meet
    private const float ShadowReach = 160f;

    /// <summary>One top-level item: its trigger, its chevron, and its panel section when it has links.</summary>
    private sealed class NavEntry
    {
        public readonly Ref<Element> Button = new();
        public readonly Ref<Element> Chevron = new();
        public readonly Ref<Element> LabelQuiet = new();
        public readonly Ref<Element> LabelStrong = new();
        public SiteTween Turn;
        public SiteTween Tint; // 0 secondary text, 1 foreground text

        public readonly Ref<Element> Face = new();
        public readonly Ref<Element> FeatureImage = new();
        public readonly Ref<Element> FeatureArrow = new();
        public SiteSpringChannel X = new(0, 0.1, 1.0);
        public SiteSpringChannel Y = new(0, 0.05, 0.5);
        public SiteTween Alpha;
        public SiteTween Zoom;
        public SiteTween Nudge;
        public bool FaceShown;
    }

    private struct SheetRow
    {
        public SiteTween Enter;
    }

    private readonly State<bool> _panelsBuilt = new(false);
    private readonly State<bool> _sheetBuilt = new(false);
    private readonly State<string?> _expandedSheetGroup = new((string?)null);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _solidRef = new();
    private readonly Ref<Element> _navRef = new();
    private readonly Ref<Element> _hoverRef = new();
    private readonly Ref<Element> _hoverLeftRef = new();
    private readonly Ref<Element> _hoverMidRef = new();
    private readonly Ref<Element> _hoverRightRef = new();
    private readonly Ref<Element> _indicatorRef = new();
    private readonly Ref<Element> _panelRef = new();
    private readonly Ref<Element> _surfaceTopRef = new();
    private readonly Ref<Element> _surfaceBottomRef = new();
    private readonly Ref<Element> _facesRef = new();
    private readonly Ref<Element> _menuButtonRef = new();
    private readonly Ref<Element> _menuIconRef = new();
    private readonly Ref<Element> _closeIconRef = new();
    private readonly Ref<Element> _scrimRef = new();
    private readonly Ref<Element> _sheetRef = new();
    private readonly Ref<Element> _sheetEdgeRef = new();
    private readonly List<NavEntry> _entries = new(8);
    private readonly List<Ref<Element>> _sheetRowRefs = new(8);
    private SheetRow[] _sheetRows = [];

    private string? _current = "product";
    private int _openIndex = -1;
    private bool _menuOpen;
    private bool _scrolled;
    private bool _autoCompact;
    private bool _built;
    private SiteHeaderVariant _builtVariant;

    private SiteTween _solid;

    private int _hoverIndex = -1;
    private bool _hoverPlaced;
    private SiteSpringChannel _hoverX = new(0, 0.1, 1.0);
    private SiteSpringChannel _hoverW = new(0, 0.1, 1.0);
    private SiteTween _hoverAlpha;

    private int _indicatorIndex = -1;
    private SiteSpringChannel _indicatorX = new(0, 0.1, 1.0);
    private SiteSpringChannel _indicatorW = new(0, 0.1, 1.0);

    private bool _panelShown;
    private bool _panelHeightKnown;
    private double _surfaceSize;
    private SiteSpringChannel _panelHeight = new(0, 0.25, 2.0);
    private SiteTween _panelAlpha;
    private SiteSpringChannel _panelEnter = new(0, 0.004, 0.04);
    private SiteTween _panelExit;

    private SiteSpringChannel _menuMorph = new(0, 0.004, 0.04);
    private SiteSpringChannel _sheetReveal = new(0, 0.001, 0.01);
    private SiteTween _scrimAlpha;
    private double _sheetHeight;

    private readonly SiteFrameLoop _loop;
    private readonly Action<UIRoot> _onLayout;
    private readonly Action<ScrollEvent> _onScrolled;
    private readonly Action _openPending;
    private readonly Action _closePending;
    private readonly Action<PointerEvent> _onOutsidePointer;
    private readonly Action<KeyEvent> _onEscape;
    private UIRoot? _attachedRoot;
    private UIRoot? _layerRoot;
    private ScrollController? _attachedScroller;
    private IDisposable? _openTimer;
    private IDisposable? _closeTimer;
    private int _pendingIndex = -1;
    private bool _readyFired;
    private bool _currentInitialized;

    public SiteHeader()
    {
        _loop = new SiteFrameLoop(Step);
        _onLayout = OnLayout;
        _onScrolled = _ => ReadScroller();
        _openPending = () => { _openTimer = null; OpenPanelAt(_pendingIndex); };
        _closePending = () => { _closeTimer = null; ClosePanel(); };
        _onOutsidePointer = OnOutsidePointer;
        _onEscape = OnEscape;
    }

    internal int BuildCount { get; private set; }
    internal bool IsAnimationLoopActive => _loop.IsActive;

    public SiteHeaderVariant Variant { get; set; } = SiteHeaderVariant.Mega;
    public string BrandName { get; set; } = "Arc";
    public string? BrandHref { get; set; }
    public IReadOnlyList<SiteHeaderItem>? Items { get; set; }
    public string? InitialCurrent { get; set; }
    public string PrimaryActionLabel { get; set; } = "Get Arc";
    public string? PrimaryActionHref { get; set; }
    public bool IsPrimaryActionVisible { get; set; } = true;
    public string SecondaryActionLabel { get; set; } = "Sign in";
    public string? SecondaryActionHref { get; set; }
    public bool IsSecondaryActionVisible { get; set; } = true;

    /// <summary>
    /// Sticks to the top of the nearest scroll container and turns solid once that container scrolls past
    /// <see cref="ScrollThreshold"/>.
    /// </summary>
    public bool IsSticky { get; set; } = true;

    /// <summary>The scroll container to follow when it is not an ancestor of the header.</summary>
    public ScrollController? Scroller { get; set; }

    public double ScrollThreshold { get; set; } = 8.0;

    /// <summary>Always uses the narrow layout, whatever the width.</summary>
    public bool CompactLayout { get; set; }

    /// <summary>Width below which the navigation folds into the menu sheet by itself (Arc uses 760). 0 turns this off.</summary>
    public double CollapseBelow { get; set; } = 760.0;

    public bool ShowShadowWhenSolid { get; set; } = true;
    public ArcMotionLevel? MotionLevel { get; set; }
    public Action<SiteHeaderNavigateEventArgs>? OnNavigate { get; set; }
    public Action<string?>? OnCurrentChange { get; set; }
    public Action<SiteHeader>? OnReady { get; set; }

    /// <summary>Legacy alias for <see cref="PrimaryActionLabel"/>.</summary>
    public string? PrimaryCta { get; set; }

    private string EffectivePrimaryActionLabel => PrimaryCta ?? PrimaryActionLabel;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public string? Current => _current;
    public string? OpenItemValue => _openIndex >= 0 && _openIndex < EffectiveItems().Count ? EffectiveItems()[_openIndex].Value : null;
    public bool IsMenuOpen => _menuOpen;
    public bool IsScrolled => _scrolled;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;
    private bool Animates => EffectiveMotionLevel == ArcMotionLevel.Full;
    private bool Fades => EffectiveMotionLevel != ArcMotionLevel.Off;
    private bool IsCompact => CompactLayout || _autoCompact;

    private IReadOnlyList<SiteHeaderItem> EffectiveItems() =>
        Items is { Count: > 0 } custom ? custom : DefaultItems;

    // ---------------------------------------------------------------- Public commands

    /// <summary>Updates scroll offset with official hysteresis (<c>y &gt; threshold</c> solid, <c>y &lt;= threshold/2</c> clear).</summary>
    public void UpdateScrollOffset(double scrollY)
    {
        bool next = _scrolled ? scrollY > ScrollThreshold * 0.5 : scrollY > ScrollThreshold;
        if (next == _scrolled) return;
        _scrolled = next;
        SyncSolid();
    }

    public void SetCurrent(string? value)
    {
        if (string.Equals(_current, value, StringComparison.Ordinal)) return;
        _current = value;
        OnCurrentChange?.Invoke(value);
        ApplyItemStates();
        SyncIndicator();
        if (_sheetBuilt.Peek()) Invalidate();
    }

    public void OpenPanel(string value) => OpenPanelAt(FindItemIndex(EffectiveItems(), value));

    public void ClosePanel()
    {
        CancelTimers();
        if (_openIndex < 0) return;
        _openIndex = -1;
        ApplyItemStates();
        SyncLayerHandlers();
        SyncSolid();
        if (!_panelShown) return;

        double drop = _panelEnter.Value;
        _panelEnter.Jump(drop);
        _panelExit.Jump(drop);
        if (Animates) _panelExit.To(ExitDrop, SiteMotion.Exit, SiteEase.Standard);
        _panelAlpha.To(0, Animates ? SiteMotion.Exit : SiteMotion.Instant, SiteEase.Standard, Fades);
        _panelRef.Current?.SetStyleOverride("pointer-events", "none");
        if (!_panelAlpha.IsMoving) HidePanel();
        ApplyPanel();
        Run();
    }

    public void ToggleMenu()
    {
        if (_menuOpen) { CloseMenu(); return; }
        if (!IsCompact) return;
        ClosePanel();
        _menuOpen = true;
        bool animate = Animates;
        var items = EffectiveItems();
        if (!_sheetBuilt.Peek())
        {
            _sheetReveal.Jump(animate ? 0 : 1);
            _scrimAlpha.Jump(0);
            if (_sheetRows.Length < items.Count + 1) _sheetRows = new SheetRow[items.Count + 1];
            for (int i = 0; i < _sheetRows.Length; i++)
            {
                _sheetRows[i].Enter.Jump(animate ? 0 : 1);
                _sheetRows[i].Enter.To(1, SiteMotion.Standard, SiteEase.Enter, animate, 0.04 + i * 0.035);
            }
            _sheetBuilt.Value = true;
        }
        _sheetReveal.SpringTo(1, SiteMotion.Grow, animate);
        _scrimAlpha.To(1, SiteMotion.Standard, SiteEase.Standard, Fades);
        _menuMorph.SpringTo(1, SiteMotion.Snappy, animate);
        ApplyMenuButton();
        ApplySheet();
        SyncLayerHandlers();
        SyncSolid();
        Run();
    }

    public void CloseMenu()
    {
        if (!_menuOpen) return;
        _menuOpen = false;
        bool animate = Animates;
        _sheetReveal.SpringTo(0, SiteMotion.Shrink, animate);
        _scrimAlpha.To(0, SiteMotion.Standard, SiteEase.Standard, animate);
        _menuMorph.SpringTo(0, SiteMotion.Snappy, animate);
        if (!animate) RemoveSheet();
        ApplyMenuButton();
        ApplySheet();
        SyncLayerHandlers();
        SyncSolid();
        Run();
    }

    // ---------------------------------------------------------------- Lifecycle

    protected override void OnMount()
    {
        base.OnMount();
        _attachedRoot = Root;
        if (_attachedRoot is not null) _attachedRoot.LayoutCompleted += _onLayout;
        if (!_readyFired && OnReady is not null)
        {
            _readyFired = true;
            OnReady(this);
        }
    }

    protected override void OnUnmount()
    {
        _loop.Stop();
        CancelTimers();
        AttachScroller(null);
        DetachLayerHandlers();
        if (_attachedRoot is not null) _attachedRoot.LayoutCompleted -= _onLayout;
        _attachedRoot = null;
        base.OnUnmount();
    }

    private void CancelTimers()
    {
        _openTimer?.Dispose();
        _openTimer = null;
        _closeTimer?.Dispose();
        _closeTimer = null;
        _pendingIndex = -1;
    }

    private static int FindItemIndex(IReadOnlyList<SiteHeaderItem> items, string? value)
    {
        if (string.IsNullOrEmpty(value)) return -1;
        for (int i = 0; i < items.Count; i++)
            if (string.Equals(items[i].Value, value, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    private bool HasPanel(SiteHeaderItem item) =>
        Variant == SiteHeaderVariant.Mega && item.Links is { Count: > 0 };

    // ---------------------------------------------------------------- Panel

    private void OpenPanelAt(int index)
    {
        var items = EffectiveItems();
        if (IsCompact || (uint)index >= (uint)items.Count || !HasPanel(items[index])) return;
        CancelTimers();
        if (index == _openIndex) return;

        while (_entries.Count < items.Count) _entries.Add(new NavEntry());
        int previous = _openIndex;
        int direction = previous < 0 ? 0 : Math.Sign(index - previous);
        bool animate = Animates;
        bool fresh = !_panelShown;
        double drop = previous < 0 && !fresh ? _panelExit.Value : _panelEnter.Value;
        _openIndex = index;
        _panelShown = true;
        _panelsBuilt.Value = true;

        if (fresh)
        {
            _panelAlpha.Jump(0);
            _panelHeightKnown = false;
            drop = animate ? 1 : 0;
        }
        if (previous < 0)
        {
            _panelEnter.Jump(drop);
            _panelEnter.SpringTo(0, SiteMotion.Grow, animate);
            _panelAlpha.To(1, SiteMotion.Fast, SiteEase.Enter, animate);
        }

        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (i == index)
            {
                if (fresh)
                {
                    // The first section arrives with the panel itself
                    entry.X.Jump(0);
                    entry.Y.Jump(0);
                    entry.Alpha.Jump(1);
                }
                else
                {
                    if (!entry.FaceShown)
                    {
                        entry.X.Jump(direction * Travel);
                        entry.Y.Jump(direction == 0 ? -PanelDrop : 0);
                        entry.Alpha.Jump(0);
                    }
                    // A section that was still leaving turns around from where it is, so quick back and forth never blinks
                    entry.X.SpringTo(0, SiteMotion.Slide, animate);
                    entry.Y.SpringTo(0, SiteMotion.Slide, animate);
                    entry.Alpha.To(1, SiteMotion.Fast, SiteEase.Enter, Fades, entry.Alpha.Value > 0 ? 0 : 0.02);
                }
                entry.FaceShown = true;
            }
            else if (entry.FaceShown)
            {
                if (animate) entry.X.SpringTo(-direction * Travel * 0.6, SiteMotion.Slide);
                entry.Alpha.To(0, SiteMotion.Instant, SiteEase.Standard, Fades);
                if (!entry.Alpha.IsMoving) entry.FaceShown = false;
            }
            ApplyFace(entry, i == index);
        }

        _panelRef.Current?.SetStyleOverride("visibility", "visible");
        _panelRef.Current?.SetStyleOverride("pointer-events", "auto");
        SyncPanelHeight();
        ApplyPanel();
        ApplyItemStates();
        SyncLayerHandlers();
        SyncSolid();
        Run();
    }

    /// <summary>Takes the panel off the page once its exit has finished.</summary>
    private void HidePanel()
    {
        _panelShown = false;
        _panelHeightKnown = false;
        _panelAlpha.Jump(0);
        _panelRef.Current?.SetStyleOverride("visibility", "hidden");
        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            entry.FaceShown = false;
            entry.Alpha.Jump(0);
            ApplyFace(entry, false);
        }
    }

    /// <summary>Follows the measured height of the open section: at once when the panel appears, by spring afterwards.</summary>
    private void SyncPanelHeight()
    {
        if (_openIndex < 0 || _openIndex >= _entries.Count) return;
        if (_entries[_openIndex].Face.Current is not { IsAttached: true } face) return;
        double height = face.BoundingRect.Height;
        if (height <= 1) return;
        height += 2; // the panel border
        if (_panelHeightKnown && Math.Abs(height - _panelHeight.Target) < 0.25) return;
        bool animate = _panelHeightKnown && Animates;
        _panelHeightKnown = true;
        _panelHeight.SpringTo(height, height >= _panelHeight.Value ? SiteMotion.Grow : SiteMotion.Shrink, animate);
        SizeSurface();
        ApplyPanelHeight();
        Run();
    }

    // ---------------------------------------------------------------- Pointer and keyboard

    private void OnItemEnter(int index, PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse) return;
        _hoverIndex = index;
        SyncHover();
        ApplyItemStates();
        if (Variant != SiteHeaderVariant.Mega || IsCompact) return;

        CancelTimers();
        var clock = Root?.Clock;
        if (HasPanel(EffectiveItems()[index]))
        {
            if (_openIndex >= 0) { OpenPanelAt(index); return; }
            _pendingIndex = index;
            _openTimer = clock?.Schedule(TimeSpan.FromMilliseconds(HoverIntentMs), _openPending);
        }
        else if (_openIndex >= 0)
        {
            _closeTimer = clock?.Schedule(TimeSpan.FromMilliseconds(LeaveGraceMs), _closePending);
        }
    }

    private void OnNavLeave()
    {
        _hoverIndex = -1;
        _hoverAlpha.To(0, SiteMotion.Instant, SiteEase.Standard, Fades);
        if (!_hoverAlpha.IsMoving) _hoverPlaced = false;
        ApplyHover();
        ApplyItemStates();
        Run();
    }

    private void OnRegionLeave(PointerEvent e)
    {
        if (e.PointerType != PointerType.Mouse) return;
        CancelTimers();
        if (_openIndex >= 0) _closeTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(LeaveGraceMs), _closePending);
    }

    private void KeepPanelOpen()
    {
        _closeTimer?.Dispose();
        _closeTimer = null;
    }

    private void OnItemClick(int index)
    {
        var item = EffectiveItems()[index];
        if (!HasPanel(item)) { InvokeNavigate(item.Label, item.Href, item.Value, SiteHeaderNavigationKind.Item); return; }
        CancelTimers();
        if (_openIndex == index) ClosePanel();
        else OpenPanelAt(index);
    }

    private void OnNavKeyDown(KeyEvent e)
    {
        int count = Math.Min(EffectiveItems().Count, _entries.Count);
        int focused = -1;
        for (int i = 0; i < count; i++)
            if (_entries[i].Button.Current is { IsFocused: true }) { focused = i; break; }
        if (focused < 0) return;

        if (e.Key is "ArrowLeft" or "ArrowRight")
        {
            int next = (focused + (e.Key == "ArrowRight" ? 1 : -1) + count) % count;
            _entries[next].Button.Current?.Focus();
            if (_openIndex >= 0)
            {
                if (HasPanel(EffectiveItems()[next])) OpenPanelAt(next);
                else ClosePanel();
            }
            e.PreventDefault();
        }
        else if (e.Key == "ArrowDown" && HasPanel(EffectiveItems()[focused]))
        {
            OpenPanelAt(focused);
            Root?.RequestAfterLayout(() => FocusPanelLink(0));
            e.PreventDefault();
        }
    }

    private void OnPanelKeyDown(KeyEvent e)
    {
        if (e.Key is not ("ArrowDown" or "ArrowUp" or "Home" or "End")) return;
        var links = OpenPanelLinks();
        if (links.Count == 0) return;
        e.PreventDefault();
        int index = links.FindIndex(static l => l.IsFocused);
        int next = e.Key switch
        {
            "Home" => 0,
            "End" => links.Count - 1,
            "ArrowDown" => Math.Min(index + 1, links.Count - 1),
            _ => index - 1,
        };
        if (next >= 0) links[next].Focus();
        else ClosePanelAndRestoreFocus();
    }

    private void FocusPanelLink(int index)
    {
        var links = OpenPanelLinks();
        if (index < links.Count) links[index].Focus();
    }

    private List<Element> OpenPanelLinks()
    {
        var found = new List<Element>(8);
        if (_openIndex >= 0 && _openIndex < _entries.Count && _entries[_openIndex].Face.Current is { } face) Collect(face, found);
        return found;

        static void Collect(Element parent, List<Element> into)
        {
            foreach (var child in parent.Children)
            {
                if (child is not Element el) continue;
                if (el.GetAttribute("data-panel-link") is not null) into.Add(el);
                else Collect(el, into);
            }
        }
    }

    private void ClosePanelAndRestoreFocus()
    {
        int was = _openIndex;
        ClosePanel();
        if (was >= 0 && was < _entries.Count) _entries[was].Button.Current?.Focus();
    }

    /// <summary>Outside presses and Escape are watched only while a layer is open.</summary>
    private void SyncLayerHandlers()
    {
        if (_openIndex < 0 && !_menuOpen) { DetachLayerHandlers(); return; }
        if (_layerRoot is not null || Root is not { } root) return;
        _layerRoot = root;
        root.Input.PreviewPointerDown += _onOutsidePointer;
        root.Input.PreviewKeyDown += _onEscape;
    }

    private void DetachLayerHandlers()
    {
        if (_layerRoot is not { } root) return;
        root.Input.PreviewPointerDown -= _onOutsidePointer;
        root.Input.PreviewKeyDown -= _onEscape;
        _layerRoot = null;
    }

    private void OnOutsidePointer(PointerEvent e)
    {
        if (_rootRef.Current is { } root && root.IsInclusiveAncestorOf(e.Target)) return;
        ClosePanel();
        CloseMenu();
    }

    private void OnEscape(KeyEvent e)
    {
        if (e.Key != "Escape") return;
        if (_openIndex >= 0)
        {
            ClosePanelAndRestoreFocus();
            e.PreventDefault();
        }
        else if (_menuOpen)
        {
            CloseMenu();
            _menuButtonRef.Current?.Focus();
            e.PreventDefault();
        }
    }

    private void InvokeNavigate(string label, string? href, string? section, SiteHeaderNavigationKind kind)
    {
        if (!string.IsNullOrEmpty(section)) SetCurrent(section);
        ClosePanel();
        CloseMenu();
        OnNavigate?.Invoke(new SiteHeaderNavigateEventArgs(label, href, section, kind));
    }

    private void SetFeatureHover(NavEntry entry, bool hovered)
    {
        entry.Zoom.To(hovered ? 1 : 0, SiteMotion.Considered, SiteEase.Standard, Animates);
        entry.Nudge.To(hovered ? 1 : 0, SiteMotion.Fast, SiteEase.Standard, Animates);
        ApplyFeature(entry);
        Run();
    }

    // ---------------------------------------------------------------- Layout and scrolling

    private void OnLayout(UIRoot root)
    {
        if (!IsMounted || _rootRef.Current is not { IsAttached: true } el) return;
        AttachScroller(Scroller ?? (IsSticky ? el.GetScrollContainer() : null));

        float width = el.BoundingRect.Width;
        bool compact = CollapseBelow > 0 && width > 1f && width < CollapseBelow;
        if (compact != _autoCompact)
        {
            _autoCompact = compact;
            if (!CompactLayout)
            {
                if (compact) { _openIndex = -1; CancelTimers(); HidePanel(); }
                else { _menuOpen = false; RemoveSheet(); _menuMorph.Jump(0); }
                SyncLayerHandlers();
                SyncSolid();
                InvalidateFromLayout();
                return;
            }
        }

        if (IsCompact)
        {
            SyncSheetHeight(root);
            return;
        }
        SyncIndicator();
        SyncHover();
        SyncPanelHeight();
    }

    private void AttachScroller(ScrollController? scroller)
    {
        if (ReferenceEquals(scroller, _attachedScroller)) return;
        if (_attachedScroller is not null) _attachedScroller.Scrolled -= _onScrolled;
        _attachedScroller = scroller;
        if (scroller is null) return;
        scroller.Scrolled += _onScrolled;
        if (scroller.OffsetY > 0) ReadScroller();
    }

    private void ReadScroller()
    {
        if (_attachedScroller is { } scroller) UpdateScrollOffset(scroller.OffsetY);
    }

    private bool TryGetItemBounds(int index, out double x, out double w)
    {
        x = 0;
        w = 0;
        if ((uint)index >= (uint)_entries.Count) return false;
        if (_navRef.Current is not { IsAttached: true } nav || _entries[index].Button.Current is not { IsAttached: true } item) return false;
        var bounds = item.BoundingRect;
        if (bounds.Width <= 1f) return false;
        x = bounds.Left - nav.BoundingRect.Left;
        w = bounds.Width;
        return true;
    }

    /// <summary>Places the current indicator under its item: glides when the item changed, follows at once when only layout did.</summary>
    private void SyncIndicator()
    {
        var items = EffectiveItems();
        int index = FindItemIndex(items, _current);
        if (index < 0 || IsCompact)
        {
            _indicatorIndex = -1;
            ApplyIndicator();
            return;
        }
        if (!TryGetItemBounds(index, out double x, out double w)) return;
        if (Variant != SiteHeaderVariant.Centered)
        {
            x += 12;
            w = Math.Max(4, w - (HasPanel(items[index]) ? 42 : 24)); // padding, plus the chevron and its gap
        }
        else
        {
            x -= 1; // the capsule border: absolute children start at the padding box
        }
        bool changed = index != _indicatorIndex;
        if (!changed && Math.Abs(x - _indicatorX.Target) < 0.1 && Math.Abs(w - _indicatorW.Target) < 0.1) return;
        bool animate = _indicatorIndex >= 0 && Animates && (changed || _indicatorX.IsMoving);
        _indicatorIndex = index;
        _indicatorX.SpringTo(x, SiteMotion.Morph, animate);
        _indicatorW.SpringTo(w, SiteMotion.Morph, animate);
        ApplyIndicator();
        Run();
    }

    private void SyncHover()
    {
        if (_hoverIndex < 0 || Variant == SiteHeaderVariant.Centered || IsCompact) return;
        if (!TryGetItemBounds(_hoverIndex, out double x, out double w)) return;
        if (_hoverPlaced && _hoverAlpha.Target == 1 && Math.Abs(x - _hoverX.Target) < 0.1 && Math.Abs(w - _hoverW.Target) < 0.1) return;
        bool animate = _hoverPlaced && Animates;
        _hoverPlaced = true;
        _hoverX.SpringTo(x, SiteMotion.Glide, animate);
        _hoverW.SpringTo(w, SiteMotion.Glide, animate);
        _hoverAlpha.To(1, SiteMotion.Instant, SiteEase.Standard, Fades);
        ApplyHover();
        Run();
    }

    private void SyncSolid()
    {
        _solid.To(_scrolled || _openIndex >= 0 || _menuOpen ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, Animates);
        ApplySolid();
        Run();
    }

    private void SyncSheetHeight(UIRoot root)
    {
        if (!_sheetBuilt.Peek() || _sheetRef.Current is not { IsAttached: true } sheet) return;
        // Keep the actions in view: the sheet scrolls inside what is left of the scroll container under the bar
        double room = (_attachedScroller?.ViewportSize.Height is > 0f and var h ? h : root.RootElement.BoundingRect.Height) - BarHeight;
        if (room > 120)
            sheet.SetStyleOverride("max-height", string.Create(CultureInfo.InvariantCulture, $"{room:0.#}px"));
        double height = sheet.BoundingRect.Height;
        if (Math.Abs(height - _sheetHeight) < 0.1) return;
        _sheetHeight = height;
        ApplySheet();
    }

    private void RemoveSheet()
    {
        _sheetReveal.Jump(0);
        _scrimAlpha.Jump(0);
        _sheetHeight = 0;
        _sheetBuilt.Value = false;
        _expandedSheetGroup.Value = null;
    }

    // ---------------------------------------------------------------- Frames

    private void Run()
    {
        if (IsMounted && HasMotion()) _loop.Start(Root?.Clock);
    }

    private bool HasMotion()
    {
        if (_solid.IsMoving || _hoverX.IsMoving || _hoverW.IsMoving || _hoverAlpha.IsMoving
            || _indicatorX.IsMoving || _indicatorW.IsMoving
            || _panelHeight.IsMoving || _panelAlpha.IsMoving || _panelEnter.IsMoving || _panelExit.IsMoving
            || _menuMorph.IsMoving || _sheetReveal.IsMoving || _scrimAlpha.IsMoving) return true;
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (e.Turn.IsMoving || e.Tint.IsMoving || e.X.IsMoving || e.Y.IsMoving || e.Alpha.IsMoving || e.Zoom.IsMoving || e.Nudge.IsMoving) return true;
        }
        if (_sheetBuilt.Peek())
            for (int i = 0; i < _sheetRows.Length; i++)
                if (_sheetRows[i].Enter.IsMoving) return true;
        return false;
    }

    private bool Step(double dt)
    {
        if (!IsMounted) return false;
        if (_solid.Step(dt)) ApplySolid();

        if (_hoverX.Step(dt) | _hoverW.Step(dt) | _hoverAlpha.Step(dt)) ApplyHover();
        if (_hoverIndex < 0 && _hoverAlpha.Value <= 0) _hoverPlaced = false;
        if (_indicatorX.Step(dt) | _indicatorW.Step(dt)) ApplyIndicator();

        if (_panelHeight.Step(dt))
        {
            if (!_panelHeight.IsMoving) SizeSurface();
            ApplyPanelHeight();
        }
        if (_panelAlpha.Step(dt) | _panelEnter.Step(dt) | _panelExit.Step(dt)) ApplyPanel();
        if (_panelShown && _openIndex < 0 && !_panelAlpha.IsMoving) HidePanel();

        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (entry.Turn.Step(dt)) ApplyChevron(entry);
            if (entry.Tint.Step(dt)) ApplyTint(entry);
            if (entry.X.Step(dt) | entry.Y.Step(dt) | entry.Alpha.Step(dt))
            {
                if (i != _openIndex && _openIndex >= 0 && !entry.Alpha.IsMoving && entry.Alpha.Value <= 0) entry.FaceShown = false;
                ApplyFace(entry, i == _openIndex);
            }
            if (entry.Zoom.Step(dt) | entry.Nudge.Step(dt)) ApplyFeature(entry);
        }

        if (_menuMorph.Step(dt)) ApplyMenuIcon();
        if (_sheetBuilt.Peek())
        {
            bool sheet = _sheetReveal.Step(dt) | _scrimAlpha.Step(dt);
            for (int i = 0; i < _sheetRows.Length; i++) sheet |= _sheetRows[i].Enter.Step(dt);
            if (sheet) ApplySheet();
            if (!_menuOpen && !_sheetReveal.IsMoving && !_scrimAlpha.IsMoving) RemoveSheet();
        }
        return HasMotion();
    }

    // ---------------------------------------------------------------- Presentation

    private void ApplyAll(bool animate = true)
    {
        ApplySolid();
        ApplyItemStates(animate);
        for (int i = 0; i < _entries.Count; i++)
        {
            ApplyChevron(_entries[i]);
            ApplyTint(_entries[i]);
            ApplyFeature(_entries[i]);
            ApplyFace(_entries[i], i == _openIndex);
        }
        ApplyHover();
        ApplyIndicator();
        if (_panelRef.Current is { } panel)
        {
            panel.SetStyleOverride("visibility", _panelShown ? "visible" : "hidden");
            panel.SetStyleOverride("pointer-events", _openIndex >= 0 ? "auto" : "none");
        }
        if (_panelHeightKnown)
        {
            SizeSurface();
            ApplyPanelHeight();
        }
        ApplyPanel();
        ApplyMenuButton();
        ApplyMenuIcon();
        ApplySheet();
    }

    private void ApplySolid() =>
        _solidRef.Current?.SetVisualOverride(new VisualProps { Opacity = (float)_solid.Value });

    private void ApplyItemStates(bool animate = true)
    {
        var items = EffectiveItems();
        int current = FindItemIndex(items, _current);
        for (int i = 0; i < _entries.Count && i < items.Count; i++)
        {
            var entry = _entries[i];
            bool open = i == _openIndex;
            if (entry.Button.Current is { } button)
            {
                if (HasPanel(items[i])) button.SetAttributeOverride("aria-expanded", open ? "true" : "false");
                button.SetAttributeOverride("aria-current", i == current ? "page" : null);
            }
            if (entry.Turn.Target != (open ? 1 : 0))
            {
                entry.Turn.To(open ? 1 : 0, SiteMotion.Standard, SiteEase.Standard, animate && Animates);
                ApplyChevron(entry);
            }
            entry.Tint.To(open || i == current || i == _hoverIndex ? 1 : 0, SiteMotion.Fast, SiteEase.Standard, animate && Fades);
            ApplyTint(entry);
        }
        Run();
    }

    private static void ApplyChevron(NavEntry entry) =>
        entry.Chevron.Current?.SetVisualOverride(new VisualProps { RotationRad = (float)(entry.Turn.Value * Math.PI) });

    private static void ApplyTint(NavEntry entry)
    {
        float tint = (float)entry.Tint.Value;
        entry.LabelQuiet.Current?.SetVisualOverride(new VisualProps { Opacity = 1f - tint });
        entry.LabelStrong.Current?.SetVisualOverride(new VisualProps { Opacity = tint });
    }

    private static void ApplyFeature(NavEntry entry)
    {
        float zoom = 1f + 0.03f * (float)entry.Zoom.Value;
        entry.FeatureImage.Current?.SetVisualOverride(new VisualProps { ScaleX = zoom, ScaleY = zoom });
        entry.FeatureArrow.Current?.SetVisualOverride(new VisualProps { TranslateX = 2f * (float)entry.Nudge.Value });
    }

    private static void ApplyFace(NavEntry entry, bool open)
    {
        if (entry.Face.Current is not { } face) return;
        face.SetStyleOverride("visibility", entry.FaceShown ? "inherit" : "hidden");
        face.SetStyleOverride("pointer-events", open ? "inherit" : "none");
        face.SetVisualOverride(new VisualProps
        {
            TranslateX = (float)entry.X.Value,
            TranslateY = (float)entry.Y.Value,
            Opacity = (float)entry.Alpha.Value,
        });
    }

    private void ApplyPanel()
    {
        double drop = _openIndex >= 0 ? _panelEnter.Value : _panelExit.Value;
        float scale = (float)(1.0 - PanelShrink * drop);
        _panelRef.Current?.SetVisualOverride(new VisualProps
        {
            TranslateY = (float)(-PanelDrop * drop),
            ScaleX = scale,
            ScaleY = scale,
            OriginY = 0f,
            Opacity = (float)_panelAlpha.Value,
        });
    }

    /// <summary>
    /// Sizes the panel box and the two halves of its surface. This is the only layout a height change needs: one frame when it starts
    /// and one when it has settled.
    /// </summary>
    private void SizeSurface()
    {
        double surface = _panelHeight.IsMoving ? Math.Max(_panelHeight.Value, _panelHeight.Target) : _panelHeight.Target;
        string height = string.Create(CultureInfo.InvariantCulture, $"{surface:0.##}px");
        _surfaceSize = surface;
        _panelRef.Current?.SetStyleOverride("height", string.Create(CultureInfo.InvariantCulture, $"{_panelHeight.Target:0.##}px"));
        _surfaceTopRef.Current?.SetStyleOverride("height", height);
        _surfaceBottomRef.Current?.SetStyleOverride("height", height);
    }

    /// <summary>
    /// Shows the surface at its current height. While it changes, the upper half keeps the top corners in place and the lower half,
    /// a copy of the same surface, slides with the bottom edge; the sections are clipped to the space between.
    /// </summary>
    private void ApplyPanelHeight()
    {
        if (_panelRef.Current is not { } panel || _facesRef.Current is not { } faces) return;
        float width = panel.BoundingRect.Width;
        float height = (float)_panelHeight.Value;
        bool split = _panelHeight.IsMoving;
        if (split)
        {
            float shift = height - (float)_surfaceSize;
            var reach = new Rect(-ShadowReach, -ShadowReach, width + ShadowReach * 2f, ShadowReach + SurfaceCut);
            _surfaceTopRef.Current?.SetVisualOverride(new VisualProps { ClipRect = reach });
            _surfaceBottomRef.Current?.SetVisualOverride(new VisualProps
            {
                TranslateY = shift,
                ClipRect = new Rect(-ShadowReach, SurfaceCut - shift, width + ShadowReach * 2f, height - SurfaceCut + ShadowReach),
            });
        }
        else
        {
            _surfaceTopRef.Current?.SetVisualOverride(VisualProps.Identity);
            _surfaceBottomRef.Current?.SetVisualOverride(new VisualProps { Opacity = 0f });
        }
        // While the edge moves it also hides the few pixels a square clip would leave outside the round corners
        if (width > 2f)
            faces.SetVisualOverride(new VisualProps { ClipRect = new Rect(0f, 0f, width - 2f, Math.Max(0f, height - (split ? 6f : 2f))) });
    }

    /// <summary>The hover pill is two rounded caps and a stretched middle, so its corners stay round while it changes width.</summary>
    private void ApplyHover()
    {
        if (_hoverRef.Current is not { } pill) return;
        pill.SetVisualOverride(new VisualProps { TranslateX = (float)_hoverX.Value, Opacity = (float)_hoverAlpha.Value });
        float width = (float)Math.Max(HoverCap * 2, _hoverW.Value);
        _hoverMidRef.Current?.SetVisualOverride(new VisualProps { ScaleX = (width - HoverCap * 2 + 2f) / UnderlineBase, OriginX = 0f });
        _hoverRightRef.Current?.SetVisualOverride(new VisualProps { TranslateX = width - HoverCap * 2 });
    }

    private void ApplyIndicator()
    {
        if (_indicatorRef.Current is not { } indicator) return;
        bool shown = _indicatorIndex >= 0;
        if (_builtVariant == SiteHeaderVariant.Centered)
        {
            indicator.SetStyleOverride("width", string.Create(CultureInfo.InvariantCulture, $"{_indicatorW.Value:0.##}px"));
            indicator.SetVisualOverride(new VisualProps { TranslateX = (float)_indicatorX.Value, Opacity = shown ? 1f : 0f });
        }
        else
        {
            indicator.SetVisualOverride(new VisualProps
            {
                TranslateX = (float)_indicatorX.Value,
                ScaleX = (float)Math.Max(0.01, _indicatorW.Value / UnderlineBase),
                OriginX = 0f,
                Opacity = shown ? 1f : 0f,
            });
        }
    }

    private void ApplyMenuButton()
    {
        if (_menuButtonRef.Current is not { } button) return;
        button.SetAttributeOverride("aria-expanded", _menuOpen ? "true" : "false");
        button.SetAttributeOverride("aria-label", _menuOpen ? "Close menu" : "Open menu");
        ApplyMenuIcon();
    }

    private void ApplyMenuIcon()
    {
        float m = (float)_menuMorph.Value;
        _menuIconRef.Current?.SetVisualOverride(MenuPose(1f - m, 45f * m));
        _closeIconRef.Current?.SetVisualOverride(MenuPose(m, -45f * (1f - m)));

        static VisualProps MenuPose(float shown, float degrees) => new()
        {
            Opacity = Math.Clamp(shown * 1.6f - 0.6f, 0f, 1f),
            ScaleX = 0.8f + 0.2f * shown,
            ScaleY = 0.8f + 0.2f * shown,
            RotationRad = degrees * MathF.PI / 180f,
        };
    }

    private void ApplySheet()
    {
        if (_sheetRef.Current is not { } sheet) return;
        _scrimRef.Current?.SetVisualOverride(new VisualProps { Opacity = (float)_scrimAlpha.Value });
        double reveal = Math.Clamp(_sheetReveal.Value, 0, 1);
        bool resting = reveal >= 1 || !Animates;
        float height = (float)(_sheetHeight * reveal);
        sheet.SetVisualOverride(resting
            ? new VisualProps { Opacity = Animates ? 1f : (float)_scrimAlpha.Value }
            : new VisualProps { ClipRect = new Rect(0, 0, sheet.BoundingRect.Width, height), Opacity = _sheetHeight > 0 ? 1f : 0f });
        // The bottom hairline travels with the revealed edge until the sheet's own border takes over
        _sheetEdgeRef.Current?.SetVisualOverride(new VisualProps { TranslateY = height, Opacity = resting || height <= 0f ? 0f : 1f });
        for (int i = 0; i < _sheetRowRefs.Count && i < _sheetRows.Length; i++)
        {
            float a = (float)_sheetRows[i].Enter.Value;
            _sheetRowRefs[i].Current?.SetVisualOverride(new VisualProps { TranslateY = -6f * (1f - a), Opacity = a });
        }
    }

    // ---------------------------------------------------------------- Build

    protected override Node Build()
    {
        BuildCount++;
        if (!_currentInitialized)
        {
            _currentInitialized = true;
            if (InitialCurrent is not null) _current = InitialCurrent;
        }
        var items = EffectiveItems();
        while (_entries.Count < items.Count) _entries.Add(new NavEntry());
        bool compact = IsCompact;
        bool centered = Variant == SiteHeaderVariant.Centered && !compact;
        bool panels = _panelsBuilt.Value && Variant == SiteHeaderVariant.Mega && !compact;
        bool sheet = _sheetBuilt.Value && compact;

        bool firstBuild = !_built;
        if (_built && _builtVariant != Variant)
        {
            // Another layout is another navigation: its layers start closed and its indicator appears in place
            CancelTimers();
            _openIndex = -1;
            _panelShown = false;
            _hoverIndex = -1;
            _hoverPlaced = false;
            _hoverAlpha.Jump(0);
            _indicatorIndex = -1;
        }
        _built = true;
        _builtVariant = Variant;

        UseEffect(() =>
        {
            SyncLayerHandlers();
            SyncSolid();
            ApplyAll(animate: !firstBuild);
            return null;
        }, BuildCount);

        var actions = new NodeList();
        if (!compact && IsSecondaryActionVisible) actions.Add(BuildAction(false, "h-9"));
        if (IsPrimaryActionVisible) actions.Add(BuildAction(true, "h-9"));
        if (compact) actions.Add(BuildMenuButton());

        var region = new NodeList();
        if (centered)
        {
            region.Add(new Div
            {
                Key = "bar",
                Class = "grid h-16 w-full grid-cols-[1fr_auto_1fr] items-center gap-2",
                Children =
                [
                    new Div { Class = "flex min-w-0 items-center justify-start", Children = [BuildBrand()] },
                    BuildNav(items, true),
                    new Div { Class = "flex items-center justify-end gap-2", Children = actions },
                ],
            });
        }
        else
        {
            var bar = new NodeList { BuildBrand() };
            if (!compact) bar.Add(BuildNav(items, false));
            bar.Add(new Div { Key = "actions", Class = "ml-auto flex items-center gap-2", Children = actions });
            region.Add(new Div { Key = "bar", Class = "flex h-16 w-full items-center gap-2", Children = bar });
        }
        if (panels) region.Add(BuildPanel(items));

        var children = new NodeList
        {
            // The solid background is its own layer, so turning solid is a fade on the compositor
            new Div
            {
                Key = "solid",
                Ref = _solidRef,
                Class = BlockParts.Cn(
                    "pointer-events-none absolute inset-0 border-b border-border bg-background",
                    ShowShadowWhenSolid ? "shadow-resting" : null),
            },
            new Div
            {
                Key = "region",
                Class = compact ? "relative mx-auto w-full max-w-[1200px] px-4" : "relative mx-auto w-full max-w-[1200px] px-6",
                OnPointerEnter = _ => KeepPanelOpen(),
                OnPointerLeave = OnRegionLeave,
                Children = region,
            },
        };
        if (sheet) AddSheet(children, items);

        var root = new Div
        {
            Ref = _rootRef,
            Class = BlockParts.Cn(IsSticky ? "sticky top-0" : "relative", "z-20 w-full border-b border-transparent", Class),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-block-site-header";
        root.Attributes["role"] = "banner";
        if (Rest is not null)
        {
            foreach (var kv in Rest) root.Attributes[kv.Key] = kv.Value?.ToString() ?? "";
        }
        return root;
    }

    private Node BuildBrand()
    {
        var brand = new UIButton
        {
            Key = "brand",
            Class = "border-0 bg-transparent inline-flex items-center gap-2 rounded-[12px] py-2 pr-2 text-base font-medium text-foreground cursor-pointer shrink-0",
            OnClick = _ => InvokeNavigate(BrandName, BrandHref, null, SiteHeaderNavigationKind.Brand),
            Children =
            [
                BlockParts.Glyph(SiteArtwork.ArcMarkSvg, "size-[22px] text-foreground shrink-0"),
                new UIText(BrandName) { Class = "tracking-tight font-medium text-foreground" },
            ],
        };
        brand.Attributes["type"] = "button";
        return brand;
    }

    private Node BuildAction(bool primary, string size)
    {
        string label = primary ? EffectivePrimaryActionLabel : SecondaryActionLabel;
        var action = new UIButton
        {
            Key = primary ? "primary" : "secondary",
            Class = BlockParts.Cn(
                "inline-flex items-center justify-center px-3.5 rounded-control text-sm font-medium whitespace-nowrap cursor-pointer transition duration-[160ms] active:scale-[0.97]",
                primary
                    ? "border-0 bg-foreground text-background hover:opacity-90"
                    : "border border-transparent bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground",
                size),
            OnClick = _ =>
            {
                if (primary) InvokeNavigate(EffectivePrimaryActionLabel, PrimaryActionHref, null, SiteHeaderNavigationKind.PrimaryAction);
                else InvokeNavigate(SecondaryActionLabel, SecondaryActionHref, null, SiteHeaderNavigationKind.SecondaryAction);
            },
            Children = [new UIText(label)],
        };
        action.Attributes["type"] = "button";
        return action;
    }

    private Node BuildMenuButton()
    {
        var button = new UIButton
        {
            Key = "menu",
            Ref = _menuButtonRef,
            Class = "relative border-0 bg-transparent inline-flex items-center justify-center size-10 rounded-[12px] text-foreground hover:bg-surface-muted cursor-pointer transition-colors duration-[160ms]",
            OnClick = _ => ToggleMenu(),
            Children =
            [
                new Div { Ref = _menuIconRef, Class = "absolute inset-0 flex items-center justify-center pointer-events-none", Children = [BlockParts.Glyph(ArcIcons.Menu, "size-5")] },
                new Div { Ref = _closeIconRef, Class = "absolute inset-0 flex items-center justify-center pointer-events-none", Children = [BlockParts.Glyph(ArcIcons.X, "size-5")] },
            ],
        };
        button.Attributes["type"] = "button";
        return button;
    }

    private Node BuildNav(IReadOnlyList<SiteHeaderItem> items, bool centered)
    {
        var children = new NodeList();
        if (!centered)
        {
            children.Add(new Div
            {
                Key = "hover",
                Ref = _hoverRef,
                Class = "pointer-events-none absolute left-0 top-0 h-9 w-6",
                Children =
                [
                    new Div { Ref = _hoverLeftRef, Class = "absolute left-0 top-0 h-9 w-6 rounded-[12px] bg-surface-muted" },
                    new Div { Ref = _hoverMidRef, Class = "absolute left-[11px] top-0 h-9 w-[100px] bg-surface-muted" },
                    new Div { Ref = _hoverRightRef, Class = "absolute left-0 top-0 h-9 w-6 rounded-[12px] bg-surface-muted" },
                ],
            });
        }
        children.Add(new Div
        {
            Key = centered ? "indicator-pill" : "indicator-line",
            Ref = _indicatorRef,
            Class = centered
                ? "pointer-events-none absolute left-0 top-[3px] h-8 rounded-pill border border-border bg-surface shadow-resting"
                : "pointer-events-none absolute left-0 bottom-1 h-[2px] w-[100px] rounded-[2px] bg-accent",
        });

        for (int i = 0; i < items.Count; i++)
        {
            int index = i;
            var item = items[i];
            var entry = _entries[i];
            var strong = new Div { Ref = entry.LabelStrong, Class = "absolute inset-0", Children = [new UIText(item.Label) { Class = "text-foreground" }] };
            strong.Attributes["aria-hidden"] = "true";
            var content = new NodeList
            {
                // Both text colors are on their own layer, so highlighting an item is a fade instead of a repaint
                new Div
                {
                    Class = "relative",
                    Children = [new Div { Ref = entry.LabelQuiet, Children = [new UIText(item.Label) { Class = "text-secondary" }] }, strong],
                },
            };
            if (HasPanel(item))
                content.Add(new Div { Ref = entry.Chevron, Class = "size-3.5 shrink-0", Children = [BlockParts.Glyph(ArcIcons.ChevronDown, "size-3.5 text-muted")] });

            var button = new UIButton
            {
                Key = item.Value,
                Ref = entry.Button,
                Class = BlockParts.Cn(
                    "relative border-0 bg-transparent inline-flex items-center gap-1 text-sm font-medium whitespace-nowrap cursor-pointer select-none",
                    centered ? "h-8 px-3.5 rounded-pill" : "h-9 px-3 rounded-[12px]"),
                OnPointerEnter = e => OnItemEnter(index, e),
                OnClick = _ => OnItemClick(index),
                Children = content,
            };
            button.Attributes["type"] = "button";
            button.Attributes["aria-label"] = item.Label;
            children.Add(button);
        }

        var nav = new Div
        {
            Key = "nav",
            Ref = _navRef,
            Class = centered
                ? "relative inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted p-[3px]"
                : "relative ml-4 inline-flex items-center gap-0.5",
            OnPointerLeave = _ => OnNavLeave(),
            OnKeyDown = OnNavKeyDown,
            Children = children,
        };
        nav.Attributes["role"] = "navigation";
        return nav;
    }

    /// <summary>
    /// Every section stays mounted in its own layer of one floating panel. Switching is a cross-fade between two live layers, and
    /// the page under the panel never moves.
    /// </summary>
    private const string SurfaceClass = "pointer-events-none absolute inset-x-0 top-0 rounded-panel border border-border bg-surface-raised shadow-floating";

    private Node BuildPanel(IReadOnlyList<SiteHeaderItem> items)
    {
        var faces = new NodeList();
        for (int i = 0; i < items.Count; i++)
            if (HasPanel(items[i])) faces.Add(BuildFace(items[i], _entries[i]));

        var panel = new Div
        {
            Key = "panel",
            Ref = _panelRef,
            Class = "invisible absolute left-6 right-6 top-[60px]",
            OnKeyDown = OnPanelKeyDown,
            Children =
            [
                new Div { Ref = _surfaceTopRef, Class = SurfaceClass },
                new Div { Ref = _surfaceBottomRef, Class = SurfaceClass },
                new Div { Ref = _facesRef, Class = "absolute inset-px", Children = faces },
            ],
        };
        panel.Attributes["role"] = "region";
        return panel;
    }

    private Node BuildFace(SiteHeaderItem item, NavEntry entry)
    {
        var links = new NodeList(item.Links!.Count);
        foreach (var link in item.Links)
        {
            var text = new NodeList { new UIText(link.Label) { Class = "text-sm font-medium text-foreground" } };
            if (!string.IsNullOrEmpty(link.Description))
                text.Add(new UIText(link.Description) { Class = "text-sm text-muted whitespace-normal" });
            var row = new UIButton
            {
                Key = link.Label,
                Class = "w-full border-0 bg-transparent text-left items-start justify-start rounded-[16px] p-3 flex flex-row gap-3 hover:bg-surface-muted focus-visible:bg-surface-muted cursor-pointer transition-colors duration-[160ms]",
                OnClick = _ => InvokeNavigate(link.Label, link.Href, item.Value, SiteHeaderNavigationKind.PanelLink),
                Children =
                [
                    new Div { Class = "mt-0.5 shrink-0 text-secondary", Children = [BlockParts.Glyph(link.Icon ?? ArcIcons.Sparkles, "size-4")] },
                    new Div { Class = "flex min-w-0 flex-col gap-0.5", Children = text },
                ],
            };
            row.Attributes["type"] = "button";
            row.Attributes["data-panel-link"] = "";
            links.Add(row);
        }

        var grid = new NodeList { new Div { Class = "grid min-w-0 grid-cols-2 gap-0.5", Children = links } };
        if (item.Feature is { } feature) grid.Add(BuildFeature(item, feature, entry));

        return new Div
        {
            Key = item.Value,
            Ref = entry.Face,
            Class = "invisible absolute inset-x-0 top-0 p-3",
            Children =
            [
                new Div
                {
                    Class = item.Feature is null ? "grid gap-2" : "grid grid-cols-[minmax(0,1fr)_minmax(200px,260px)] gap-2",
                    Children = grid,
                },
            ],
        };
    }

    private Node BuildFeature(SiteHeaderItem item, SiteHeaderFeature feature, NavEntry entry)
    {
        var children = new NodeList();
        if (feature.ShowFacadeArtwork)
        {
            children.Add(new Div
            {
                Class = "mb-1 aspect-[16/10] w-full overflow-hidden rounded-[12px] bg-border",
                Children =
                [
                    new DrawingSurface(static ctx => SiteArtwork.PaintFacade(ctx.DrawingContext, ctx.ContentBox))
                    {
                        Ref = entry.FeatureImage,
                        Class = "block h-full w-full",
                    },
                ],
            });
        }
        children.Add(new Div
        {
            Class = "flex w-full items-center gap-1.5 px-1",
            Children =
            [
                new UIText(feature.Title) { Class = "text-sm font-medium text-foreground" },
                new Div { Ref = entry.FeatureArrow, Class = "size-3.5 shrink-0", Children = [BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5 text-muted")] },
            ],
        });
        if (!string.IsNullOrEmpty(feature.Description))
            children.Add(new UIText(feature.Description) { Class = "w-full px-1 text-left text-sm text-muted whitespace-normal" });

        var card = new UIButton
        {
            Class = "flex w-full flex-col items-start justify-start gap-1.5 self-start rounded-[18px] border-0 bg-surface-muted px-2 pt-2 pb-3 text-left cursor-pointer",
            OnPointerEnter = _ => SetFeatureHover(entry, true),
            OnPointerLeave = _ => SetFeatureHover(entry, false),
            OnClick = _ => InvokeNavigate(feature.Title, feature.Href, item.Value, SiteHeaderNavigationKind.Feature),
            Children = children,
        };
        card.Attributes["type"] = "button";
        card.Attributes["data-panel-link"] = "";
        return card;
    }

    /// <summary>The menu sheet hangs under the bar over the page, with a scrim that closes it.</summary>
    private void AddSheet(NodeList children, IReadOnlyList<SiteHeaderItem> items)
    {
        string? expanded = _expandedSheetGroup.Value;
        while (_sheetRowRefs.Count < items.Count + 1) _sheetRowRefs.Add(new Ref<Element>());

        var rows = new NodeList(items.Count + 1);
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            bool group = HasPanel(item);
            bool isExpanded = group && string.Equals(expanded, item.Value, StringComparison.OrdinalIgnoreCase);
            bool isCurrent = string.Equals(_current, item.Value, StringComparison.OrdinalIgnoreCase);

            var content = new NodeList { new UIText(item.Label) };
            if (group)
                content.Add(BlockParts.Glyph(ArcIcons.ChevronDown, BlockParts.Cn("size-[18px] text-muted transition-transform duration-[240ms]", isExpanded ? "rotate-180" : "rotate-0")));
            else if (isCurrent)
                content.Add(new Div { Class = "size-1.5 rounded-full bg-accent" });

            var row = new UIButton
            {
                Class = "w-full border-0 bg-transparent min-h-[52px] px-1 flex items-center justify-between gap-3 text-base font-medium text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    if (group) _expandedSheetGroup.Value = isExpanded ? null : item.Value;
                    else InvokeNavigate(item.Label, item.Href, item.Value, SiteHeaderNavigationKind.Item);
                },
                Children = content,
            };
            row.Attributes["type"] = "button";
            if (group) row.Attributes["aria-expanded"] = isExpanded ? "true" : "false";
            if (isCurrent) row.Attributes["aria-current"] = "page";

            var cell = new NodeList { row };
            if (group)
            {
                var links = new NodeList(item.Links!.Count);
                foreach (var link in item.Links)
                {
                    var entry = new UIButton
                    {
                        Key = link.Label,
                        Class = "w-full border-0 bg-transparent min-h-[44px] px-2 rounded-[12px] flex items-center justify-start gap-3 text-sm text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors duration-[160ms]",
                        OnClick = _ => InvokeNavigate(link.Label, link.Href, item.Value, SiteHeaderNavigationKind.PanelLink),
                        Children = [BlockParts.Glyph(link.Icon ?? ArcIcons.Sparkles, "size-4 shrink-0"), new UIText(link.Label)],
                    };
                    entry.Attributes["type"] = "button";
                    links.Add(entry);
                }
                cell.Add(new ArcSpringDisclosure
                {
                    Key = "group",
                    IsOpen = isExpanded,
                    Children = [new Div { Class = "flex flex-col pb-3", Children = links }],
                });
            }
            rows.Add(new Div { Key = item.Value, Ref = _sheetRowRefs[i], Class = "flex flex-col border-b border-border-subtle", Children = cell });
        }

        var actions = new NodeList();
        if (IsSecondaryActionVisible) actions.Add(BuildAction(false, "h-11 flex-1 border-border"));
        if (IsPrimaryActionVisible) actions.Add(BuildAction(true, "h-11 flex-1"));
        if (actions.Count > 0)
            rows.Add(new Div { Key = "__actions", Ref = _sheetRowRefs[items.Count], Class = "mt-5 flex flex-row gap-2", Children = actions });

        children.Add(new Div
        {
            Key = "scrim",
            Ref = _scrimRef,
            Class = "absolute inset-x-0 top-full h-screen bg-black/16",
            OnClick = _ => CloseMenu(),
            OnWheel = static e => e.PreventDefault(),
        });
        var sheet = new Div
        {
            Key = "sheet",
            Ref = _sheetRef,
            Class = "absolute inset-x-0 top-full flex flex-col overflow-y-auto overscroll-contain border-b border-border bg-background px-4 pt-2 pb-5",
            Children = rows,
        };
        sheet.Attributes["role"] = "navigation";
        children.Add(sheet);
        children.Add(new Div { Key = "sheet-edge", Ref = _sheetEdgeRef, Class = "pointer-events-none absolute inset-x-0 top-full h-px bg-border" });
    }

    /// <summary>Arc's official default items: Product (with 16:10 facade feature card), Resources, Pricing, Customers.</summary>
    public static IReadOnlyList<SiteHeaderItem> DefaultItems { get; } = CreateExampleItems();

    public static IReadOnlyList<SiteHeaderItem> CreateExampleItems(bool includeFacade = true) =>
    [
        new(
            "product",
            "Product",
            Links:
            [
                new("Components", "140 interactive components", SiteArtwork.BoxesSvg),
                new("Blocks", "Complete sections, ready to ship", SiteArtwork.PanelsTopLeftSvg),
                new("Templates", "Starter sites with every page", ArcIcons.LayoutTemplate),
                new("Themes", "Tune color, radius, and motion", ArcIcons.Palette),
            ],
            Feature: new("What's new in 2.4", "Site headers, footers, and hero sections.", ShowFacadeArtwork: includeFacade)),
        new(
            "resources",
            "Resources",
            Links:
            [
                new("Documentation", "Install, theme, and compose", ArcIcons.BookOpen),
                new("Guides", "Patterns for real product work", SiteArtwork.RouteSvg),
                new("Changelog", "Every release, week by week", SiteArtwork.HistorySvg),
                new("Community", "Questions, answers, and showcases", SiteArtwork.MessagesSquareSvg),
            ]),
        new("pricing", "Pricing"),
        new("customers", "Customers"),
    ];
}
