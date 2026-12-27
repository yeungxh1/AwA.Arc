using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Dock;

/// <summary>
/// Tracks an interactive dock drag operation: dragged pane or group, pointer coordinates,
/// hovered group target and bounds, computed <see cref="DockDropZone"/>, preview ghost rectangle,
/// commit to <see cref="DockWorkspace"/>, and cancellation (e.g. Escape).
/// </summary>
public sealed class DockDragSession
{
    public const float DefaultDragThreshold = 5f;
    public const float DefaultEdgeHitThickness = 28f;

    /// <summary>True while a drag session is active.</summary>
    public bool IsActive { get; private set; }

    /// <summary>True once pointer travel exceeds <see cref="DragThreshold"/>.</summary>
    public bool HasPassedThreshold { get; private set; }

    /// <summary>Minimum logical pixel movement before showing dock indicators and committing a drag.</summary>
    public float DragThreshold { get; set; } = DefaultDragThreshold;

    /// <summary>The pane being dragged (or active pane of the dragged group).</summary>
    public DockPane? DraggedPane { get; private set; }

    /// <summary>The group being dragged when <see cref="IsGroupDrag"/> is true.</summary>
    public DockGroup? DraggedGroup { get; private set; }

    /// <summary>Original group the drag started from.</summary>
    public DockGroup? SourceGroup { get; private set; }

    /// <summary>Original floating container if the drag started from a floating card.</summary>
    public DockFloat? SourceFloat { get; private set; }

    /// <summary>True when dragging an entire group instead of a single tab.</summary>
    public bool IsGroupDrag { get; private set; }

    /// <summary>Pointer position where the drag started (in layout-local coordinates).</summary>
    public Point StartPosition { get; private set; }

    /// <summary>Current pointer position (in layout-local coordinates).</summary>
    public Point CurrentPosition { get; private set; }

    /// <summary>Currently hovered target <see cref="DockGroup"/>, if any.</summary>
    public DockGroup? HoveredGroup { get; private set; }

    /// <summary>Bounds of <see cref="HoveredGroup"/> in layout-local coordinates.</summary>
    public Rect? HoveredGroupRect { get; private set; }

    /// <summary>Bounds of the overall dock workspace host in layout-local coordinates.</summary>
    public Rect WorkspaceRect { get; private set; }

    /// <summary>Computed drop zone based on pointer position or explicit compass hover.</summary>
    public DockDropZone ComputedDropZone { get; private set; } = DockDropZone.Center;

    /// <summary>Computed translucent preview ghost rectangle in layout-local coordinates.</summary>
    public Rect? PreviewRect { get; private set; }

    /// <summary>Optional target tab index when dropping into a group's tab strip.</summary>
    public int? TargetTabIndex { get; set; }

    /// <summary>Pointer ID captured for this drag session.</summary>
    public long PointerId { get; set; } = -1;

    /// <summary>Raised whenever session state changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Starts dragging a single <paramref name="pane"/> from <paramref name="sourceGroup"/>.</summary>
    public void StartPaneDrag(
        DockPane pane,
        DockGroup sourceGroup,
        Point startPosition,
        DockFloat? sourceFloat = null,
        long pointerId = -1)
    {
        ArgumentNullException.ThrowIfNull(pane);
        ArgumentNullException.ThrowIfNull(sourceGroup);

        IsActive = true;
        IsGroupDrag = false;
        HasPassedThreshold = false;
        DraggedPane = pane;
        DraggedGroup = null;
        SourceGroup = sourceGroup;
        SourceFloat = sourceFloat;
        StartPosition = startPosition;
        CurrentPosition = startPosition;
        HoveredGroup = sourceGroup;
        HoveredGroupRect = null;
        ComputedDropZone = DockDropZone.Center;
        PreviewRect = null;
        TargetTabIndex = null;
        PointerId = pointerId;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Starts dragging an entire <paramref name="group"/>.</summary>
    public void StartGroupDrag(
        DockGroup group,
        Point startPosition,
        DockFloat? sourceFloat = null,
        long pointerId = -1)
    {
        ArgumentNullException.ThrowIfNull(group);

        IsActive = true;
        IsGroupDrag = true;
        HasPassedThreshold = false;
        DraggedPane = group.ActivePane;
        DraggedGroup = group;
        SourceGroup = group;
        SourceFloat = sourceFloat;
        StartPosition = startPosition;
        CurrentPosition = startPosition;
        HoveredGroup = group;
        HoveredGroupRect = null;
        ComputedDropZone = DockDropZone.Center;
        PreviewRect = null;
        TargetTabIndex = null;
        PointerId = pointerId;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Updates pointer coordinates, hit-tests workspace edges and group bounds, and computes
    /// <see cref="ComputedDropZone"/> and <see cref="PreviewRect"/>.
    /// </summary>
    public void UpdatePointer(
        Point position,
        Rect workspaceRect,
        IReadOnlyList<(DockGroup Group, Rect Bounds)> groupBounds,
        DockDropZone? explicitZone = null)
    {
        if (!IsActive)
        {
            return;
        }

        CurrentPosition = position;
        WorkspaceRect = workspaceRect;

        if (!HasPassedThreshold)
        {
            float dx = position.X - StartPosition.X;
            float dy = position.Y - StartPosition.Y;
            if (MathF.Sqrt(dx * dx + dy * dy) >= DragThreshold)
            {
                HasPassedThreshold = true;
            }
            else
            {
                return;
            }
        }

        DockGroup? hitGroup = null;
        Rect? hitRect = null;
        for (int i = 0; i < groupBounds.Count; i++)
        {
            var (g, r) = groupBounds[i];
            if (r.Contains(position))
            {
                hitGroup = g;
                hitRect = r;
                break;
            }
        }

        HoveredGroup = hitGroup;
        HoveredGroupRect = hitRect;

        if (explicitZone.HasValue)
        {
            ComputedDropZone = explicitZone.Value;
        }
        else if (!workspaceRect.IsEmpty && !workspaceRect.Contains(position))
        {
            ComputedDropZone = DockDropZone.Float;
        }
        else if (TryHitWorkspaceEdge(position, workspaceRect, out var rootEdgeZone))
        {
            ComputedDropZone = rootEdgeZone;
        }
        else if (hitGroup is not null && hitRect is { } rect)
        {
            ComputedDropZone = ComputeGroupDropZone(position, rect);
        }
        else
        {
            ComputedDropZone = DockDropZone.Float;
        }

        PreviewRect = ComputePreviewRect(hitRect, workspaceRect, ComputedDropZone, position);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Explicitly selects a drop zone (for example when hovering or clicking a compass button).</summary>
    public void SetExplicitDropZone(DockGroup? targetGroup, Rect? targetRect, DockDropZone zone, Rect workspaceRect)
    {
        if (!IsActive)
        {
            return;
        }
        HasPassedThreshold = true;
        WorkspaceRect = workspaceRect;
        if (targetGroup is not null)
        {
            HoveredGroup = targetGroup;
            HoveredGroupRect = targetRect;
        }
        ComputedDropZone = zone;
        PreviewRect = ComputePreviewRect(HoveredGroupRect, workspaceRect, zone, CurrentPosition);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Commits the active drag into <paramref name="workspace"/> and ends the session.</summary>
    /// <param name="workspace">Target dock workspace.</param>
    /// <param name="nativeScreenOrigin">
    /// Optional screen-space origin of the dock stage when tearing off into a native OS window.
    /// When provided, floating drop coordinates are converted to screen coordinates without clamping to the main window.
    /// </param>
    public bool Commit(DockWorkspace workspace, Point? nativeScreenOrigin = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        if (!IsActive)
        {
            return false;
        }

        bool committed = false;
        if (HasPassedThreshold)
        {
            var zone = ComputedDropZone;
            var targetGroup = HoveredGroup;
            var pane = DraggedPane;
            var draggedGroup = DraggedGroup;
            var pos = CurrentPosition;
            int? tabIndex = TargetTabIndex;

            if (zone == DockDropZone.Float)
            {
                double x = nativeScreenOrigin is { } origin
                    ? origin.X + pos.X - 120
                    : Math.Max(16, pos.X - 120);
                double y = nativeScreenOrigin is { } originY
                    ? originY.Y + pos.Y - 20
                    : Math.Max(16, pos.Y - 20);
                if (IsGroupDrag && draggedGroup is not null)
                {
                    committed = workspace.FloatGroup(draggedGroup, x, y) is not null;
                }
                else if (pane is not null && pane.CanFloat)
                {
                    committed = workspace.FloatPane(pane, x, y) is not null;
                }
            }
            else if (IsGroupDrag && draggedGroup is not null)
            {
                committed = workspace.MoveGroup(draggedGroup, targetGroup, zone);
            }
            else if (pane is not null)
            {
                if (zone is DockDropZone.RootLeft or DockDropZone.RootRight or DockDropZone.RootTop or DockDropZone.RootBottom)
                {
                    committed = workspace.DockPaneToEdge(pane, zone);
                }
                else if (targetGroup is not null)
                {
                    committed = workspace.DockPane(pane, targetGroup, zone, tabIndex);
                }
            }
        }

        Reset();
        return committed;
    }

    /// <summary>Cancels the active drag session without modifying the workspace (e.g. on Escape).</summary>
    public void Cancel()
    {
        if (!IsActive)
        {
            return;
        }
        Reset();
    }

    private void Reset()
    {
        IsActive = false;
        HasPassedThreshold = false;
        IsGroupDrag = false;
        DraggedPane = null;
        DraggedGroup = null;
        SourceGroup = null;
        SourceFloat = null;
        HoveredGroup = null;
        HoveredGroupRect = null;
        PreviewRect = null;
        TargetTabIndex = null;
        PointerId = -1;
        ComputedDropZone = DockDropZone.Center;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Computes the drop preview rectangle for <paramref name="zone"/>.</summary>
    public static Rect? ComputePreviewRect(Rect? targetRect, Rect workspaceRect, DockDropZone zone, Point pointer = default)
    {
        switch (zone)
        {
            case DockDropZone.RootLeft when !workspaceRect.IsEmpty:
                return new Rect(workspaceRect.X, workspaceRect.Y, workspaceRect.Width * 0.25f, workspaceRect.Height);

            case DockDropZone.RootRight when !workspaceRect.IsEmpty:
                return new Rect(workspaceRect.X + workspaceRect.Width * 0.75f, workspaceRect.Y, workspaceRect.Width * 0.25f, workspaceRect.Height);

            case DockDropZone.RootTop when !workspaceRect.IsEmpty:
                return new Rect(workspaceRect.X, workspaceRect.Y, workspaceRect.Width, workspaceRect.Height * 0.25f);

            case DockDropZone.RootBottom when !workspaceRect.IsEmpty:
                return new Rect(workspaceRect.X, workspaceRect.Y + workspaceRect.Height * 0.75f, workspaceRect.Width, workspaceRect.Height * 0.25f);

            case DockDropZone.Center when targetRect is { IsEmpty: false } r:
                return r;

            case DockDropZone.Left when targetRect is { IsEmpty: false } r:
                return new Rect(r.X, r.Y, r.Width * 0.5f, r.Height);

            case DockDropZone.Right when targetRect is { IsEmpty: false } r:
                return new Rect(r.X + r.Width * 0.5f, r.Y, r.Width * 0.5f, r.Height);

            case DockDropZone.Top when targetRect is { IsEmpty: false } r:
                return new Rect(r.X, r.Y, r.Width, r.Height * 0.5f);

            case DockDropZone.Bottom when targetRect is { IsEmpty: false } r:
                return new Rect(r.X, r.Y + r.Height * 0.5f, r.Width, r.Height * 0.5f);

            case DockDropZone.Float:
                return new Rect(MathF.Max(0, pointer.X - 110f), MathF.Max(0, pointer.Y - 18f), 260f, 180f);

            default:
                return null;
        }
    }

    private static bool TryHitWorkspaceEdge(Point p, Rect ws, out DockDropZone zone)
    {
        zone = DockDropZone.Center;
        if (ws.IsEmpty || ws.Width < DefaultEdgeHitThickness * 3 || ws.Height < DefaultEdgeHitThickness * 3)
        {
            return false;
        }
        float leftDist = p.X - ws.Left;
        float rightDist = ws.Right - p.X;
        float topDist = p.Y - ws.Top;
        float bottomDist = ws.Bottom - p.Y;

        float min = MathF.Min(MathF.Min(leftDist, rightDist), MathF.Min(topDist, bottomDist));
        if (min > DefaultEdgeHitThickness)
        {
            return false;
        }
        if (min == leftDist) { zone = DockDropZone.RootLeft; return true; }
        if (min == rightDist) { zone = DockDropZone.RootRight; return true; }
        if (min == topDist) { zone = DockDropZone.RootTop; return true; }
        zone = DockDropZone.RootBottom;
        return true;
    }

    private static DockDropZone ComputeGroupDropZone(Point p, Rect rect)
    {
        if (rect.Width <= 1f || rect.Height <= 1f)
        {
            return DockDropZone.Center;
        }
        float rx = (p.X - rect.X) / rect.Width;
        float ry = (p.Y - rect.Y) / rect.Height;

        const float edgeRatio = 0.25f;
        if (rx < edgeRatio) return DockDropZone.Left;
        if (rx > 1f - edgeRatio) return DockDropZone.Right;
        if (ry < edgeRatio) return DockDropZone.Top;
        if (ry > 1f - edgeRatio) return DockDropZone.Bottom;
        return DockDropZone.Center;
    }
}
