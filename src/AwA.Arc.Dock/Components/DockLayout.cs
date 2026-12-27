using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Dock;

/// <summary>
/// Top-level IDE-style docking layout component: orchestrates the four auto-hide edge strips,
/// recursive split/group/document workspace tree, maximized pane/group view, floating windows/cards,
/// expanded auto-hide flyout drawer, drag-and-drop indicator overlay, MRU <see cref="DockPaneSwitcher"/>,
/// and workspace keyboard shortcuts (<c>Ctrl+Tab</c>, <c>Ctrl+Shift+Tab</c>, <c>Escape</c>).
/// </summary>
public sealed partial class DockLayout : Component
{
    private readonly State<int> _workspaceRevision = new(0);
    private readonly State<bool> _dragOverlayActive = new(false);
    private readonly State<int> _dragZoneRevision = new(0);
    private readonly State<bool> _switcherOpen = new(false);
    private readonly State<int> _switcherIndex = new(0);

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _ghostRef = new();
    private readonly Dictionary<string, Ref<Element>> _groupRefs = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IDockFloatingWindowHandle> _nativeFloatHandles = new(StringComparer.Ordinal);
    private IDockFloatingWindowHost? _activeNativeHost;
    private AwAUIDockFloatingWindowHost? _defaultNativeHost;
    private readonly DockDragSession _dragSession = new();

    private DockWorkspace? _subscribedWorkspace;
    private DockWorkspace? _defaultWorkspace;
    private Element? _dragCaptureElement;
    private Rect _cachedWsRect;
    private List<(DockGroup Group, Rect Bounds)>? _cachedGroupBounds;

    /// <summary>Dock workspace model rendered and mutated by this layout.</summary>
    public DockWorkspace? Workspace { get; set; }

    /// <summary>Presentation mode for floating containers.</summary>
    public DockFloatingMode FloatingMode { get; set; } = DockFloatingMode.Overlay;

    /// <summary>
    /// Optional platform host used to lift <see cref="DockFloatingMode.Window"/> (and <see cref="DockFloatingMode.Auto"/>)
    /// panes into native OS windows. When <c>null</c> and a multi-window AwAUI <see cref="WindowManager"/> is active,
    /// <see cref="DockLayout"/> automatically creates an <see cref="AwAUIDockFloatingWindowHost"/>.
    /// Falls back to built-in in-viewport overlay cards when native windows are unavailable.
    /// </summary>
    public IDockFloatingWindowHost? FloatingWindowHost { get; set; }

    /// <summary>Locks all drag, resize, float, auto-hide, and close interactions.</summary>
    public bool IsLocked { get; set; }

    /// <summary>Shows the 5-way compass and edge drop indicators during drag operations (default true).</summary>
    public bool ShowDockIndicators { get; set; } = true;

    /// <summary>Fallback node rendered inside an empty <see cref="DockDocumentArea"/>.</summary>
    public Node? EmptyDocumentContent { get; set; }

    /// <summary>Callback invoked whenever the active pane changes.</summary>
    public Action<DockPane?>? OnActivePaneChanged { get; set; }

    /// <summary>Callback invoked whenever the workspace layout changes.</summary>
    public Action<DockLayoutChangedEventArgs>? OnLayoutChanged { get; set; }

    /// <summary>Active drag session exposed for host inspection and testing.</summary>
    public DockDragSession DragSession => _dragSession;

    /// <summary>Additional Tailwind classes merged onto the dock layout root.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Serializes the current workspace layout to AOT-safe JSON.</summary>
    public string SaveLayout() => DockLayoutSerializer.Serialize(ResolveWorkspace());

    /// <summary>Loads a serialized layout JSON string into the current workspace.</summary>
    public bool LoadLayout(
        string json,
        Func<string, DockPane?>? paneFactory = null,
        IReadOnlyDictionary<string, DockPane>? existingPanes = null)
        => DockLayoutLoader.TryLoad(ResolveWorkspace(), json, out _, paneFactory, existingPanes);

    /// <summary>Opens the MRU quick pane switcher overlay.</summary>
    public void OpenPaneSwitcher(int initialIndex = 1)
    {
        var panes = ResolveWorkspace().GetMruPanes();
        if (panes.Count == 0)
        {
            return;
        }
        int idx = panes.Count > 1 ? ((initialIndex % panes.Count) + panes.Count) % panes.Count : 0;
        _switcherIndex.Value = idx;
        _switcherOpen.Value = true;
    }

    /// <summary>Closes the pane switcher overlay without activating a new pane.</summary>
    public void ClosePaneSwitcher()
    {
        if (_switcherOpen.Peek())
        {
            _switcherOpen.Value = false;
        }
    }

    protected override void OnUnmount()
    {
        UnsubscribeWorkspace();
        ReleaseDragCapture();
        CloseAllNativeFloats();
        _defaultNativeHost?.Dispose();
        _defaultNativeHost = null;
        _dragSession.Cancel();
        _groupRefs.Clear();
    }

    protected override Node Build()
    {
        var workspace = ResolveWorkspace();
        EnsureWorkspaceSubscription(workspace);

        int wsRev = _workspaceRevision.Value + workspace.Version;
        bool dragOverlayActive = _dragOverlayActive.Value;
        bool switcherOpen = _switcherOpen.Value;
        int switcherIndex = _switcherIndex.Value;

        // 1. Main center stage (either maximized group/pane or full split tree)
        Node stageContent = BuildMainStageContent(workspace, wsRev);

        var stageChildren = new NodeList(4) { stageContent };

        // 2. Expanded auto-hide flyout drawer
        if (workspace.ExpandedFlyout is { } flyoutEntry)
        {
            stageChildren.Add(new DockAutoHideFlyout
            {
                Key = "flyout-" + flyoutEntry.Pane.Id,
                Entry = flyoutEntry,
                IsLocked = IsLocked,
                Revision = wsRev,
                OnPinBack = p => workspace.PinPane(p),
                OnClose = p => workspace.ClosePane(p),
                OnDismiss = () => workspace.CollapseFlyout(),
            });
        }

        // 3. Floating windows / cards (ordered by ZOrder; native OS host when available for Window/Auto mode)
        var nativeHost = ResolveNativeFloatingHost();
        var sortedFloats = (FloatingMode != DockFloatingMode.Disabled && workspace.Floats.Count > 0)
            ? workspace.Floats.OrderBy(f => f.ZOrder).ToList()
            : null;

        UseEffect(() =>
        {
            SyncNativeFloatingWindows(workspace, nativeHost, sortedFloats, wsRev);
            return null;
        }, wsRev, FloatingMode, nativeHost, workspace.Floats.Count);

        if (sortedFloats is not null)
        {
            var floatNodes = new NodeList(sortedFloats.Count);
            for (int i = 0; i < sortedFloats.Count; i++)
            {
                var fl = sortedFloats[i];
                var effectiveMode = ResolveEffectiveFloatingMode(fl, nativeHost);
                if (effectiveMode == DockFloatingMode.Window && nativeHost is not null)
                {
                    continue;
                }
                floatNodes.Add(new DockFloatingWindow
                {
                    Key = fl.Id,
                    Float = fl,
                    Workspace = workspace,
                    Mode = effectiveMode,
                    IsLocked = IsLocked,
                    Revision = wsRev,
                    ResolveGroupRef = GetGroupRef,
                    OnBringToFront = f => workspace.BringFloatToFront(f),
                    OnRedock = f => workspace.RedockFloat(f.Id),
                    OnTabDragStart = BeginTabDrag,
                });
            }

            if (floatNodes.Count > 0)
            {
                var floatLayer = new Div
                {
                    Class = "pointer-events-none absolute inset-0 z-20 overflow-hidden",
                    Children = floatNodes,
                };
                floatLayer.Attributes["data-slot"] = "arc-dock-floats-layer";
                floatLayer.Attributes["data-floating-host"] = "overlay";
                stageChildren.Add(floatLayer);
            }
        }

        // 4. Drag indicator overlay (compass + edge targets + translucent drop preview)
        if (ShowDockIndicators && dragOverlayActive && _dragSession.IsActive && _dragSession.HasPassedThreshold)
        {
            stageChildren.Add(new DockIndicatorLayer
            {
                Key = "dock-indicators",
                Session = _dragSession,
                ZoneRevision = _dragZoneRevision,
                GhostRef = _ghostRef,
                OnZoneHover = zone => HandleIndicatorZoneHover(zone),
                OnZoneSelect = zone => HandleIndicatorZoneSelect(zone, workspace),
            });
        }

        var stage = new Div
        {
            Ref = _stageRef,
            Class = "relative flex min-h-0 min-w-0 flex-1 flex-col overflow-hidden p-1",
            Children = stageChildren,
        };
        stage.Attributes["data-slot"] = "arc-dock-stage";

        // 5. Middle row with Left and Right auto-hide strips
        var middleRowChildren = new NodeList(3);
        if (workspace.LeftAutoHide.Count > 0)
        {
            middleRowChildren.Add(new DockAutoHideStrip
            {
                Key = "strip-left",
                Edge = DockEdge.Left,
                Entries = workspace.LeftAutoHide,
                ExpandedPaneId = workspace.ExpandedFlyout?.Pane.Id,
                Revision = wsRev,
                OnSelectEntry = entry => workspace.ToggleFlyout(entry.Pane.Id),
            });
        }

        middleRowChildren.Add(stage);

        if (workspace.RightAutoHide.Count > 0)
        {
            middleRowChildren.Add(new DockAutoHideStrip
            {
                Key = "strip-right",
                Edge = DockEdge.Right,
                Entries = workspace.RightAutoHide,
                ExpandedPaneId = workspace.ExpandedFlyout?.Pane.Id,
                Revision = wsRev,
                OnSelectEntry = entry => workspace.ToggleFlyout(entry.Pane.Id),
            });
        }

        var middleRow = new Div
        {
            Class = "flex min-h-0 min-w-0 flex-1 flex-row items-stretch overflow-hidden",
            Children = middleRowChildren,
        };

        // 6. Outer column with Top and Bottom auto-hide strips + Pane Switcher overlay
        var rootChildren = new NodeList(4);
        if (workspace.TopAutoHide.Count > 0)
        {
            rootChildren.Add(new DockAutoHideStrip
            {
                Key = "strip-top",
                Edge = DockEdge.Top,
                Entries = workspace.TopAutoHide,
                ExpandedPaneId = workspace.ExpandedFlyout?.Pane.Id,
                Revision = wsRev,
                OnSelectEntry = entry => workspace.ToggleFlyout(entry.Pane.Id),
            });
        }

        rootChildren.Add(middleRow);

        if (workspace.BottomAutoHide.Count > 0)
        {
            rootChildren.Add(new DockAutoHideStrip
            {
                Key = "strip-bottom",
                Edge = DockEdge.Bottom,
                Entries = workspace.BottomAutoHide,
                ExpandedPaneId = workspace.ExpandedFlyout?.Pane.Id,
                Revision = wsRev,
                OnSelectEntry = entry => workspace.ToggleFlyout(entry.Pane.Id),
            });
        }

        if (switcherOpen)
        {
            var mru = workspace.GetMruPanes();
            rootChildren.Add(new DockPaneSwitcher
            {
                Key = "pane-switcher",
                IsOpen = true,
                Panes = mru,
                SelectedIndex = switcherIndex,
                OnHighlightIndex = idx => _switcherIndex.Value = idx,
                OnSelectPane = pane =>
                {
                    _switcherOpen.Value = false;
                    workspace.ActivatePane(pane);
                },
                OnCancel = () => _switcherOpen.Value = false,
            });
        }

        var root = new Div
        {
            TabIndex = 0,
            OnKeyDown = e => HandleRootKeyDown(e, workspace),
            OnKeyUp = e => HandleRootKeyUp(e, workspace),
            OnPointerMove = e => HandleDragPointerMove(e, workspace),
            OnPointerUp = e => HandleDragPointerUp(e, workspace),
            OnPointerCancel = _ => CancelActiveDrag(),
            Children = rootChildren,
        };
        root.Attributes["data-locked"] = IsLocked ? "true" : "false";
        root.Attributes["data-maximized"] = workspace.IsMaximized ? "true" : "false";
        root.Attributes["data-dragging"] = dragOverlayActive ? "true" : "false";
        root.Attributes["data-floating-host"] = (FloatingMode is DockFloatingMode.Window or DockFloatingMode.Auto && nativeHost is not null) ? "native" : "overlay";

        return ArcDockParts.Style(
            root,
            "arc-dock-layout",
            "relative flex h-full w-full min-h-0 min-w-0 flex-col overflow-hidden rounded-surface border border-border bg-background text-foreground outline-none",
            Class,
            Rest);
    }

    private Node BuildMainStageContent(DockWorkspace workspace, int wsRev)
    {
        if (workspace.IsMaximized)
        {
            DockGroup? maxGroup = workspace.MaximizedGroupId is not null
                ? workspace.FindGroup(workspace.MaximizedGroupId)
                : workspace.MaximizedPaneId is not null
                    ? workspace.FindGroupContaining(workspace.MaximizedPaneId)
                    : null;

            if (maxGroup is not null)
            {
                return new DockGroupView
                {
                    Key = "max-" + maxGroup.Id,
                    Group = maxGroup,
                    Workspace = workspace,
                    FloatingMode = FloatingMode,
                    IsMaximized = true,
                    IsLocked = IsLocked,
                    Revision = wsRev,
                    GroupRef = GetGroupRef(maxGroup.Id),
                    OnTabDragStart = BeginTabDrag,
                    OnGroupDragStart = BeginGroupDrag,
                };
            }
        }

        if (workspace.Root is null)
        {
            return new Div
            {
                Class = "flex h-full w-full items-center justify-center rounded-panel border border-dashed border-border bg-surface-muted/30 p-6 text-xs text-muted",
                Children = [new UIText("No dock panes open")],
            };
        }

        return RenderRootNode(workspace.Root, workspace, wsRev);
    }

    private Node RenderRootNode(DockNode node, DockWorkspace workspace, int wsRev)
    {
        switch (node)
        {
            case DockSplit split:
                return new DockSplitView
                {
                    Key = split.Id,
                    Split = split,
                    Workspace = workspace,
                    FloatingMode = FloatingMode,
                    IsLocked = IsLocked,
                    Revision = wsRev,
                    EmptyDocumentContent = EmptyDocumentContent,
                    ResolveGroupRef = GetGroupRef,
                    OnTabDragStart = BeginTabDrag,
                    OnGroupDragStart = BeginGroupDrag,
                };

            case DockGroup group:
                return new DockGroupView
                {
                    Key = group.Id,
                    Group = group,
                    Workspace = workspace,
                    FloatingMode = FloatingMode,
                    IsLocked = IsLocked,
                    Revision = wsRev,
                    GroupRef = GetGroupRef(group.Id),
                    OnTabDragStart = BeginTabDrag,
                    OnGroupDragStart = BeginGroupDrag,
                };

            case DockDocumentArea docArea:
                if (docArea.LayoutMode == DockDocumentLayoutMode.Mdi)
                {
                    return new DockMdiArea
                    {
                        Key = docArea.Id,
                        DocumentArea = docArea,
                        Workspace = workspace,
                        IsLocked = IsLocked,
                        Revision = wsRev,
                        EmptyDocumentContent = EmptyDocumentContent,
                    };
                }
                if (docArea.Root is not null)
                {
                    return RenderRootNode(docArea.Root, workspace, wsRev);
                }
                return EmptyDocumentContent ?? new Div
                {
                    Class = "flex h-full w-full items-center justify-center rounded-panel border border-dashed border-border bg-surface-muted/30 p-6 text-xs text-muted",
                    Children = [new UIText("No open documents")],
                };

            default:
                return new Div { Class = "flex-1" };
        }
    }

    #region Drag Handling

    private void BeginTabDrag(DockPane pane, DockGroup sourceGroup, PointerEvent e)
    {
        if (IsLocked || !pane.CanMove)
        {
            return;
        }
        var localPos = ToStageLocal(e.Position);
        _cachedWsRect = Rect.Empty;
        _cachedGroupBounds = null;
        _dragSession.StartPaneDrag(pane, sourceGroup, localPos, sourceGroup.Float, e.PointerId);
        CaptureDragPointer(e);
    }

    private void BeginGroupDrag(DockGroup sourceGroup, PointerEvent e)
    {
        if (IsLocked || sourceGroup.Panes.Count == 0)
        {
            return;
        }
        var localPos = ToStageLocal(e.Position);
        _cachedWsRect = Rect.Empty;
        _cachedGroupBounds = null;
        _dragSession.StartGroupDrag(sourceGroup, localPos, sourceGroup.Float, e.PointerId);
        CaptureDragPointer(e);
    }

    private void HandleDragPointerMove(PointerEvent e, DockWorkspace workspace)
    {
        if (!_dragSession.IsActive || (_dragSession.PointerId >= 0 && e.PointerId != _dragSession.PointerId))
        {
            return;
        }

        if (_cachedGroupBounds is null)
        {
            _cachedWsRect = GetStageLocalBounds();
            _cachedGroupBounds = CollectGroupBounds(workspace);
        }

        bool wasPassed = _dragSession.HasPassedThreshold;
        var prevGroup = _dragSession.HoveredGroup;
        var prevZone = _dragSession.ComputedDropZone;
        var prevPreview = _dragSession.PreviewRect;

        var localPos = ToStageLocal(e.Position);
        _dragSession.UpdatePointer(localPos, _cachedWsRect, _cachedGroupBounds);

        if (!_dragSession.HasPassedThreshold)
        {
            return;
        }

        if (!wasPassed)
        {
            _dragOverlayActive.Value = true;
            _dragZoneRevision.Value = _dragZoneRevision.Peek() + 1;
            return;
        }

        // Fast path: move the drag ghost pill imperatively on the GPU compositor with zero VDOM rebuild or layout.
        if (_ghostRef.Current is { IsAttached: true } ghost)
        {
            ghost.SetStyleOverride(
                "transform",
                FormattableString.Invariant($"translate({localPos.X + 12f:0.#}px, {localPos.Y + 12f:0.#}px)"));
        }

        // Only rebuild DockIndicatorLayer (never DockLayout!) when the drop zone, hovered group, or preview rect changes.
        if (!ReferenceEquals(prevGroup, _dragSession.HoveredGroup)
            || prevZone != _dragSession.ComputedDropZone
            || prevPreview != _dragSession.PreviewRect)
        {
            _dragZoneRevision.Value = _dragZoneRevision.Peek() + 1;
        }
    }

    private void HandleDragPointerUp(PointerEvent e, DockWorkspace workspace)
    {
        if (!_dragSession.IsActive || (_dragSession.PointerId >= 0 && e.PointerId != _dragSession.PointerId))
        {
            return;
        }
        ReleaseDragCapture();
        _cachedWsRect = Rect.Empty;
        _cachedGroupBounds = null;
        _dragSession.Commit(workspace, ResolveNativeDropScreenOrigin());
        if (_dragOverlayActive.Peek())
        {
            _dragOverlayActive.Value = false;
        }
    }

    private void HandleIndicatorZoneHover(DockDropZone zone)
    {
        if (!_dragSession.IsActive)
        {
            return;
        }
        var prevZone = _dragSession.ComputedDropZone;
        var prevPreview = _dragSession.PreviewRect;
        _dragSession.SetExplicitDropZone(
            _dragSession.HoveredGroup,
            _dragSession.HoveredGroupRect,
            zone,
            _cachedWsRect.IsEmpty ? GetStageLocalBounds() : _cachedWsRect);
        if (prevZone != _dragSession.ComputedDropZone || prevPreview != _dragSession.PreviewRect)
        {
            _dragZoneRevision.Value = _dragZoneRevision.Peek() + 1;
        }
    }

    private void HandleIndicatorZoneSelect(DockDropZone zone, DockWorkspace workspace)
    {
        if (!_dragSession.IsActive)
        {
            return;
        }
        _dragSession.SetExplicitDropZone(
            _dragSession.HoveredGroup,
            _dragSession.HoveredGroupRect,
            zone,
            _cachedWsRect.IsEmpty ? GetStageLocalBounds() : _cachedWsRect);
        ReleaseDragCapture();
        _cachedWsRect = Rect.Empty;
        _cachedGroupBounds = null;
        _dragSession.Commit(workspace, ResolveNativeDropScreenOrigin());
        if (_dragOverlayActive.Peek())
        {
            _dragOverlayActive.Value = false;
        }
    }

    private IDockFloatingWindowHost? ResolveNativeFloatingHost()
    {
        if (FloatingMode is DockFloatingMode.Disabled or DockFloatingMode.Overlay)
        {
            return null;
        }
        if (FloatingWindowHost is not null)
        {
            return FloatingWindowHost.SupportsNativeWindows ? FloatingWindowHost : null;
        }
        var wm = WindowManager ?? Application.Current?.WindowManager;
        if (wm is { SupportsMultipleWindows: true })
        {
            _defaultNativeHost ??= new AwAUIDockFloatingWindowHost(
                () => WindowManager ?? Application.Current?.WindowManager,
                () => HostWindow);
            return _defaultNativeHost.SupportsNativeWindows ? _defaultNativeHost : null;
        }
        return null;
    }

    private DockFloatingMode ResolveEffectiveFloatingMode(DockFloat fl, IDockFloatingWindowHost? nativeHost)
    {
        if (FloatingMode == DockFloatingMode.Disabled) return DockFloatingMode.Disabled;
        if (FloatingMode == DockFloatingMode.Overlay) return DockFloatingMode.Overlay;
        if (FloatingMode == DockFloatingMode.Window) return DockFloatingMode.Window;

        // DockFloatingMode.Auto: respect explicit per-float overrides; otherwise lift to native window when supported.
        return fl.Mode switch
        {
            DockFloatingMode.Overlay => DockFloatingMode.Overlay,
            DockFloatingMode.Window => DockFloatingMode.Window,
            DockFloatingMode.Disabled => DockFloatingMode.Disabled,
            _ => nativeHost is not null ? DockFloatingMode.Window : DockFloatingMode.Overlay,
        };
    }

    private Point? ResolveNativeDropScreenOrigin()
    {
        if (ResolveNativeFloatingHost() is null)
        {
            return null;
        }
        var winPos = HostWindow?.Position ?? default;
        var stageRect = _stageRef.Current is { IsAttached: true } s ? s.BoundingRect : Rect.Empty;
        float sx = stageRect.IsFinite ? stageRect.X : 0f;
        float sy = stageRect.IsFinite ? stageRect.Y : 0f;
        return new Point(winPos.X + sx, winPos.Y + sy);
    }

    private void CancelActiveDrag()
    {
        if (!_dragSession.IsActive)
        {
            return;
        }
        ReleaseDragCapture();
        _cachedWsRect = Rect.Empty;
        _cachedGroupBounds = null;
        _dragSession.Cancel();
        if (_dragOverlayActive.Peek())
        {
            _dragOverlayActive.Value = false;
        }
    }

    private void CaptureDragPointer(PointerEvent e)
    {
        ReleaseDragCapture();
        if (_stageRef.Current is { IsAttached: true } stage)
        {
            stage.SetPointerCapture(e.PointerId);
            _dragCaptureElement = stage;
        }
    }

    private void ReleaseDragCapture()
    {
        if (_dragCaptureElement is { } el && _dragSession.PointerId >= 0)
        {
            el.ReleasePointerCapture(_dragSession.PointerId);
        }
        _dragCaptureElement = null;
    }

    private Point ToStageLocal(Point clientPoint)
    {
        if (_stageRef.Current is { IsAttached: true } stage)
        {
            var r = stage.BoundingRect;
            if (r.IsFinite)
            {
                return new Point(clientPoint.X - r.X, clientPoint.Y - r.Y);
            }
        }
        return clientPoint;
    }

    private Rect GetStageLocalBounds()
    {
        if (_stageRef.Current is { IsAttached: true } stage)
        {
            var r = stage.BoundingRect;
            if (r.IsFinite && r.Width > 0 && r.Height > 0)
            {
                return new Rect(0, 0, r.Width, r.Height);
            }
        }
        return Rect.Empty;
    }

    private List<(DockGroup Group, Rect Bounds)> CollectGroupBounds(DockWorkspace workspace)
    {
        var list = new List<(DockGroup, Rect)>();
        Rect stageRect = _stageRef.Current is { IsAttached: true } s ? s.BoundingRect : Rect.Empty;
        float ox = stageRect.IsFinite ? stageRect.X : 0f;
        float oy = stageRect.IsFinite ? stageRect.Y : 0f;

        foreach (var group in workspace.AllGroups())
        {
            if (group.Float is not null) continue;
            if (_groupRefs.TryGetValue(group.Id, out var r) && r.Current is { IsAttached: true } el)
            {
                var br = el.BoundingRect;
                if (br.IsFinite && !br.IsEmpty)
                {
                    list.Add((group, new Rect(br.X - ox, br.Y - oy, br.Width, br.Height)));
                }
            }
        }
        return list;
    }

    private Ref<Element> GetGroupRef(string groupId)
    {
        if (!_groupRefs.TryGetValue(groupId, out var r))
        {
            r = new Ref<Element>();
            _groupRefs[groupId] = r;
        }
        return r;
    }

    #endregion

    #region Keyboard Shortcuts

    private void HandleRootKeyDown(KeyEvent e, DockWorkspace workspace)
    {
        if (e.Key == "Escape")
        {
            if (_dragSession.IsActive)
            {
                e.PreventDefault();
                CancelActiveDrag();
                return;
            }
            if (_switcherOpen.Peek())
            {
                e.PreventDefault();
                _switcherOpen.Value = false;
                return;
            }
            if (workspace.ExpandedFlyout is not null)
            {
                e.PreventDefault();
                workspace.CollapseFlyout();
                return;
            }
            if (workspace.IsMaximized)
            {
                e.PreventDefault();
                workspace.RestoreMaximized();
                return;
            }
        }

        if (e.Key == "Tab" && (e.Modifiers & KeyModifiers.Control) != 0)
        {
            var panes = workspace.GetMruPanes();
            if (panes.Count == 0)
            {
                return;
            }
            e.PreventDefault();
            int delta = (e.Modifiers & KeyModifiers.Shift) != 0 ? -1 : 1;
            if (!_switcherOpen.Peek())
            {
                int initial = panes.Count > 1 ? (delta > 0 ? 1 : panes.Count - 1) : 0;
                _switcherIndex.Value = initial;
                _switcherOpen.Value = true;
            }
            else
            {
                int next = ((_switcherIndex.Peek() + delta) % panes.Count + panes.Count) % panes.Count;
                _switcherIndex.Value = next;
            }
        }
        else if (_switcherOpen.Peek() && e.Key == "Enter")
        {
            e.PreventDefault();
            CommitSwitcher(workspace);
        }
    }

    private void HandleRootKeyUp(KeyEvent e, DockWorkspace workspace)
    {
        if (_switcherOpen.Peek() && e.Key is "Control" or "ControlLeft" or "ControlRight")
        {
            CommitSwitcher(workspace);
        }
    }

    private void CommitSwitcher(DockWorkspace workspace)
    {
        if (!_switcherOpen.Peek())
        {
            return;
        }
        var panes = workspace.GetMruPanes();
        int idx = _switcherIndex.Peek();
        _switcherOpen.Value = false;
        if (idx >= 0 && idx < panes.Count)
        {
            workspace.ActivatePane(panes[idx]);
        }
    }

    #endregion

    #region Workspace Subscription

    private DockWorkspace ResolveWorkspace()
    {
        if (Workspace is { } ws)
        {
            return ws;
        }
        return _defaultWorkspace ??= new DockWorkspace();
    }

    private void EnsureWorkspaceSubscription(DockWorkspace workspace)
    {
        if (ReferenceEquals(_subscribedWorkspace, workspace))
        {
            return;
        }
        UnsubscribeWorkspace();
        _subscribedWorkspace = workspace;
        workspace.Changed += OnWorkspaceChanged;
        workspace.ActivePaneChanged += OnWorkspaceActivePaneChanged;
    }

    private void UnsubscribeWorkspace()
    {
        if (_subscribedWorkspace is { } prev)
        {
            prev.Changed -= OnWorkspaceChanged;
            prev.ActivePaneChanged -= OnWorkspaceActivePaneChanged;
            _subscribedWorkspace = null;
        }
    }

    private void OnWorkspaceChanged(object? sender, DockLayoutChangedEventArgs e)
    {
        if (IsMounted)
        {
            _workspaceRevision.Value = _workspaceRevision.Peek() + 1;
        }
        OnLayoutChanged?.Invoke(e);
    }

    private void SyncNativeFloatingWindows(
        DockWorkspace workspace,
        IDockFloatingWindowHost? nativeHost,
        List<DockFloat>? sortedFloats,
        int wsRev)
    {
        if (!ReferenceEquals(_activeNativeHost, nativeHost))
        {
            CloseAllNativeFloats();
            _activeNativeHost = nativeHost;
        }

        if (nativeHost is null || sortedFloats is null || FloatingMode == DockFloatingMode.Disabled)
        {
            CloseAllNativeFloats();
            return;
        }

        var wantedIds = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < sortedFloats.Count; i++)
        {
            var fl = sortedFloats[i];
            var effectiveMode = ResolveEffectiveFloatingMode(fl, nativeHost);
            if (effectiveMode != DockFloatingMode.Window)
            {
                continue;
            }
            wantedIds.Add(fl.Id);
            var handle = nativeHost.OpenOrUpdate(
                fl,
                workspace,
                () => fl.Root is { } fr
                    ? RenderRootNode(fr, workspace, wsRev)
                    : new Div { Class = "flex-1" },
                () => workspace.RedockFloat(fl.Id),
                () =>
                {
                    if (fl.Root is not null)
                    {
                        foreach (var pane in fl.Root.AllPanes().ToList())
                        {
                            workspace.ClosePane(pane);
                        }
                    }
                });
            handle.UpdateBounds(fl.X, fl.Y, fl.Width, fl.Height);
            handle.UpdateTitle(fl.Title);
            _nativeFloatHandles[fl.Id] = handle;
        }

        if (_nativeFloatHandles.Count > wantedIds.Count)
        {
            var stale = _nativeFloatHandles.Keys.Where(id => !wantedIds.Contains(id)).ToList();
            for (int i = 0; i < stale.Count; i++)
            {
                string id = stale[i];
                if (_nativeFloatHandles.TryGetValue(id, out var h))
                {
                    _nativeFloatHandles.Remove(id);
                    nativeHost.Close(id);
                    h.Dispose();
                }
            }
        }
    }

    private void CloseAllNativeFloats()
    {
        if (_nativeFloatHandles.Count == 0)
        {
            return;
        }
        var host = _activeNativeHost;
        var entries = _nativeFloatHandles.ToList();
        _nativeFloatHandles.Clear();
        for (int i = 0; i < entries.Count; i++)
        {
            host?.Close(entries[i].Key);
            entries[i].Value.Dispose();
        }
    }

    private void OnWorkspaceActivePaneChanged(object? sender, DockPaneEventArgs e)
    {
        OnActivePaneChanged?.Invoke(e.Pane);
    }

    #endregion
}
