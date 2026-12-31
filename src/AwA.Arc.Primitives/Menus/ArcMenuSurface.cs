using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Shared Arc floating menu surface with arbitrary recursive submenu support used by <see cref="DropdownMenu"/>, <see cref="ContextMenu"/>, and <see cref="UserMenu"/>.</summary>
internal sealed partial class ArcMenuSurface : Component
{
    private const string SurfaceClass =
        "z-50 flex min-w-[13rem] flex-col gap-0.5 rounded-panel border border-border bg-surface-raised p-[5px] " +
        "text-sm text-foreground shadow-floating outline-none origin-(--aw-popper-transform-origin) " +
        "data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out";

    private const float SubmenuSideOffset = 4f;
    private const float SubmenuAlignOffset = -5f;

    private State<int[]>? _openPath;
    private List<MenuLevelState>? _levels;
    private PendingFocusTarget? _pendingFocus;
    private int _focusRequestVersion;
    private int _buildCount;
    private bool _opened;

    internal int BuildCount => _buildCount;

    public IReadOnlyList<ArcMenuItem>? Items { get; set; }
    public Node? Header { get; set; }
    public Side Side { get; set; } = Side.Bottom;
    public PopperAlign Align { get; set; } = PopperAlign.Start;
    public float SideOffset { get; set; } = 6f;
    public float CollisionPadding { get; set; } = 8f;
    public int ZOrder { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        var context = Use<PopoverPrimitive.Context>();
        var shared = context.Shared;
        bool open = context.Open;

        UseEffect(() =>
        {
            if (!open)
            {
                ResetAllState();
            }
            return null;
        }, open);

        int focusVersion = _focusRequestVersion;
        UseEffect(() =>
        {
            if (open && _pendingFocus is { } target)
            {
                _pendingFocus = null;
                ApplyPendingFocus(target);
            }
            return null;
        }, open, focusVersion);

        // Content that has never been shown would be built only for the gate to throw it away, for every closed menu on screen.
        if (!open && !_opened) return new PresenceGate();
        _opened = true;

        var openPathState = _openPath ??= new(Array.Empty<int>());
        int[] openPath = open ? openPathState.Value : Array.Empty<int>();
        var openLevels = ResolveOpenLevels(Items, openPath);

        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;
        var level0 = GetLevel(0);

        var rootMenuChildren = new NodeList();
        if (Header is not null)
        {
            rootMenuChildren.Add(Header);
        }

        if (Items is not null)
        {
            rootMenuChildren.Add(BuildMenuItemsBox(0, Items, level0, shared, openPath, open, fullMotion));
        }

        var rootAttrs = ArcParts.AttributesFor("arc-menu-content", SurfaceClass, Class, Rest);
        rootAttrs["data-state"] = open ? "open" : "closed";
        rootAttrs["data-level"] = "0";
        if (!open) rootAttrs["aria-hidden"] = "true";

        var rootPopper = new PopperContent
        {
            Id = shared.ContentId,
            Ref = level0.ContentRef,
            Role = Role.Menu,
            TabIndex = open ? -1 : null,
            Side = Side,
            SideOffset = SideOffset,
            Align = Align,
            AvoidCollisions = true,
            CollisionPadding = CollisionPadding,
            OnPlaced = layout => level0.PlacedSide = layout.PlacedSide,
            Attributes = rootAttrs,
            Children = rootMenuChildren,
        };

        var surfaces = new NodeList(1 + openLevels.Count);
        surfaces.Add(new Div
        {
            Key = "__arc-menu-level-0",
            OnKeyDown = e => HandleLevelKeyDown(e, 0, Items, level0, shared),
            Children = [rootPopper],
        });

        for (int i = 0; i < openLevels.Count; i++)
        {
            var level = openLevels[i];
            var parentLevel = GetLevel(level.Depth - 1);
            var levelState = GetLevel(level.Depth);
            Side preferredSide = level.Depth == 1
                ? Side.Right
                : (parentLevel.PlacedSide == Side.Left ? Side.Left : Side.Right);

            var subAttrs = ArcParts.AttributesFor("arc-menu-content", SurfaceClass, null, null);
            subAttrs["data-state"] = open ? "open" : "closed";
            subAttrs["data-submenu"] = "true";
            subAttrs["data-level"] = level.Depth.ToString(CultureInfo.InvariantCulture);
            if (!open) subAttrs["aria-hidden"] = "true";
            if (!string.IsNullOrEmpty(level.ParentItem.Label))
            {
                subAttrs["aria-label"] = level.ParentItem.Label;
            }

            int capturedDepth = level.Depth;
            int capturedParentIndex = level.ParentIndex;
            var capturedItems = level.Items;

            var subPopper = new PopperContent
            {
                Id = levelState.ContentId,
                Ref = levelState.ContentRef,
                Role = Role.Menu,
                TabIndex = open ? -1 : null,
                Side = preferredSide,
                SideOffset = SubmenuSideOffset,
                Align = PopperAlign.Start,
                AlignOffset = SubmenuAlignOffset,
                AvoidCollisions = true,
                CollisionPadding = CollisionPadding,
                OnPlaced = layout => levelState.PlacedSide = layout.PlacedSide,
                Attributes = subAttrs,
                Children = [BuildMenuItemsBox(capturedDepth, capturedItems, levelState, shared, openPath, open, fullMotion)],
            };

            surfaces.Add(new Div
            {
                Key = BuildSubmenuKey(openPath, capturedDepth),
                OnKeyDown = e => HandleLevelKeyDown(e, capturedDepth, capturedItems, levelState, shared),
                Children =
                [
                    new Popper
                    {
                        Children =
                        [
                            new PopperAnchor
                            {
                                VirtualRect = () => ResolveAnchorRect(parentLevel, capturedParentIndex),
                            },
                            subPopper,
                        ],
                    },
                ],
            });
        }

        var layerRoot = new Div
        {
            Key = "__arc-menu-layer-root",
            Children = surfaces,
        };

        var layer = new DismissableLayer
        {
            Active = open,
            DisableOutsidePointerEvents = context.Modal,
            OnEscapeKeyDown = e =>
            {
                var path = PeekOpenPath();
                if (path.Length > 0)
                {
                    e.PreventDefault();
                    CloseSubmenuAt(path.Length);
                }
            },
            OnInteractOutside = e =>
            {
                if (!context.Modal && shared.TriggerElement?.IsInclusiveAncestorOf(e.Target) == true)
                    e.PreventDefault();
            },
            OnDismiss = open ? _ => CloseAll(shared) : null,
            Children = [layerRoot],
        };

        var focusScope = new FocusScope
        {
            Active = open,
            Loop = open,
            Trapped = context.Modal && open,
            Children = [layer],
        };

        return new PresenceGate
        {
            Present = open,
            Children = [new Portal { ZOrder = ZOrder, Children = [focusScope] }],
        };
    }

    private Div BuildMenuItemsBox(
        int depth,
        IReadOnlyList<ArcMenuItem> items,
        MenuLevelState levelState,
        OpenableShared shared,
        int[] openPath,
        bool open,
        bool fullMotion)
    {
        levelState.EnsureItemRefs(items.Count);

        var itemsBox = new Div
        {
            Ref = levelState.Highlight.ContainerRef,
            Class = "relative isolate flex flex-col gap-0.5",
            OnPointerLeave = _ => levelState.Highlight.Hide(),
            OnFocusOut = e =>
            {
                if (levelState.Highlight.ContainerRef.Current?.IsInclusiveAncestorOf(e.RelatedTarget) != true)
                {
                    levelState.Highlight.Hide();
                }
            },
        };
        itemsBox.Children.Add(levelState.Highlight.BuildGlider("rounded-[20px]"));

        int itemIdx = 0;
        for (int i = 0; i < items.Count; i++)
        {
            int staggerDelay = items[i].IsSeparator ? 0 : Math.Min(itemIdx++, 4) * 35;
            itemsBox.Children.Add(BuildMenuItem(depth, i, items[i], levelState, shared, openPath, fullMotion && open, staggerDelay));
        }

        return itemsBox;
    }

    private Node BuildMenuItem(
        int depth,
        int index,
        ArcMenuItem item,
        MenuLevelState levelState,
        OpenableShared shared,
        int[] openPath,
        bool stagger,
        int staggerDelayMs)
    {
        if (item.IsSeparator)
        {
            var sep = new Div
            {
                Role = Role.Separator,
                Class = "relative z-10 my-1 h-px bg-border-subtle",
            };
            sep.Attributes["data-slot"] = "arc-menu-separator";
            return sep;
        }

        bool hasChildren = item.HasChildren;
        bool isSubmenuOpen = hasChildren && depth < openPath.Length && openPath[depth] == index;

        var rowChildren = new NodeList();
        if (item.Icon is not null)
        {
            rowChildren.Add(ArcParts.Glyph(
                item.Icon,
                item.Danger
                    ? "size-4 shrink-0 text-danger pointer-events-none"
                    : "size-4 shrink-0 text-secondary pointer-events-none"));
        }

        rowChildren.Add(new UIText
        {
            Class = "flex-1 truncate text-left",
            Children = [item.Label],
        });

        if (!string.IsNullOrEmpty(item.Shortcut))
        {
            rowChildren.Add(new Span
            {
                Class = item.Danger
                    ? "ml-4 text-xs tracking-wide text-danger/70"
                    : "ml-4 text-xs tracking-wide text-muted",
                Children = [item.Shortcut],
            });
        }

        if (hasChildren)
        {
            var chevron = ArcParts.Glyph(
                ArcIcons.ChevronRight,
                item.Danger
                    ? "ml-2 size-3.5 shrink-0 text-danger/70 pointer-events-none"
                    : "ml-2 size-3.5 shrink-0 text-muted pointer-events-none");
            chevron.Attributes["data-slot"] = "arc-menu-chevron";
            rowChildren.Add(chevron);
        }

        string baseClass = item.Danger
            ? "relative z-10 flex w-full min-h-[36px] items-center justify-start gap-2.5 rounded-[20px] px-[11px] py-1.5 text-left text-sm font-medium text-danger " +
              "transition-colors outline-none select-none cursor-pointer " +
              "disabled:pointer-events-none disabled:opacity-45"
            : "relative z-10 flex w-full min-h-[36px] items-center justify-start gap-2.5 rounded-[20px] px-[11px] py-1.5 text-left text-sm font-medium text-foreground " +
              "transition-colors outline-none select-none cursor-pointer " +
              "disabled:pointer-events-none disabled:opacity-45";

        string? activeSubmenuClass = isSubmenuOpen
            ? (item.Danger ? "bg-danger/10" : "bg-surface-muted")
            : null;

        var itemRef = levelState.ItemRefs[index];
        var button = new UIButton
        {
            Key = item.Id,
            Ref = itemRef,
            Role = Role.MenuItem,
            Disabled = !item.IsEnabled,
            Class = ArcParts.Cn(baseClass, activeSubmenuClass, stagger ? "animate-arc-menu-item-in" : null),
            Style = stagger && staggerDelayMs > 0
                ? FormattableString.Invariant($"animation-delay: {staggerDelayMs}ms;")
                : null,
            Children = rowChildren,
            OnPointerEnter = _ =>
            {
                if (!item.IsEnabled) return;
                levelState.ActiveIndex = index;
                levelState.Highlight.MoveTo(itemRef.Current, danger: item.Danger);
                if (hasChildren)
                {
                    OpenSubmenu(depth, index, focusFirstChild: false);
                }
                else
                {
                    CloseSubmenusBelow(depth);
                }
            },
            OnFocusIn = _ =>
            {
                if (!item.IsEnabled) return;
                levelState.ActiveIndex = index;
                levelState.Highlight.MoveTo(itemRef.Current, danger: item.Danger);
            },
            OnClick = e =>
            {
                if (!item.IsEnabled || e.DefaultPrevented) return;
                if (hasChildren)
                {
                    OpenSubmenu(depth, index, focusFirstChild: false);
                    return;
                }
                CloseAll(shared);
                item.OnClick?.Invoke();
            },
        };
        button.Attributes["type"] = "button";
        button.Attributes["data-slot"] = "arc-menu-item";
        if (item.Danger) button.Attributes["data-danger"] = "true";
        if (hasChildren)
        {
            button.Attributes["aria-haspopup"] = "menu";
            button.Attributes["aria-expanded"] = isSubmenuOpen ? "true" : "false";
            button.Attributes["data-state"] = isSubmenuOpen ? "open" : "closed";
            button.Attributes["data-submenu-trigger"] = "true";
            if (isSubmenuOpen)
            {
                button.Attributes["aria-controls"] = GetLevel(depth + 1).ContentId;
            }
        }
        return button;
    }

    private void HandleLevelKeyDown(
        KeyEvent e,
        int depth,
        IReadOnlyList<ArcMenuItem>? levelItems,
        MenuLevelState levelState,
        OpenableShared shared)
    {
        if (levelItems is null || levelItems.Count == 0)
        {
            if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal) && depth > 0)
            {
                e.PreventDefault();
                e.StopPropagation();
                CloseSubmenuAt(depth);
            }
            return;
        }

        int currentIndex = FindFocusedItemIndex(levelState, levelItems.Count, e.Target);

        switch (e.Key)
        {
            case "ArrowDown":
            {
                e.PreventDefault();
                e.StopPropagation();
                int next = StepEnabled(levelItems, currentIndex, +1);
                if (next >= 0)
                {
                    CloseSubmenusBelow(depth);
                    FocusItem(levelState, levelItems, next);
                }
                break;
            }
            case "ArrowUp":
            {
                e.PreventDefault();
                e.StopPropagation();
                int prev = StepEnabled(levelItems, currentIndex, -1);
                if (prev >= 0)
                {
                    CloseSubmenusBelow(depth);
                    FocusItem(levelState, levelItems, prev);
                }
                break;
            }
            case "Home":
            {
                e.PreventDefault();
                e.StopPropagation();
                int first = FindFirstEnabled(levelItems);
                if (first >= 0)
                {
                    CloseSubmenusBelow(depth);
                    FocusItem(levelState, levelItems, first);
                }
                break;
            }
            case "End":
            {
                e.PreventDefault();
                e.StopPropagation();
                int last = FindLastEnabled(levelItems);
                if (last >= 0)
                {
                    CloseSubmenusBelow(depth);
                    FocusItem(levelState, levelItems, last);
                }
                break;
            }
            case "ArrowRight":
            {
                if ((uint)currentIndex < (uint)levelItems.Count)
                {
                    var item = levelItems[currentIndex];
                    if (item.IsEnabled && item.HasChildren)
                    {
                        e.PreventDefault();
                        e.StopPropagation();
                        OpenSubmenu(depth, currentIndex, focusFirstChild: true);
                    }
                }
                break;
            }
            case "ArrowLeft":
            {
                if (depth > 0)
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    CloseSubmenuAt(depth);
                }
                break;
            }
            case "Enter":
            case " ":
            {
                if ((uint)currentIndex < (uint)levelItems.Count)
                {
                    var item = levelItems[currentIndex];
                    e.PreventDefault();
                    e.StopPropagation();
                    if (!item.IsEnabled) return;
                    if (item.HasChildren)
                    {
                        OpenSubmenu(depth, currentIndex, focusFirstChild: true);
                    }
                    else
                    {
                        CloseAll(shared);
                        item.OnClick?.Invoke();
                    }
                }
                break;
            }
        }
    }

    private void OpenSubmenu(int depth, int index, bool focusFirstChild)
    {
        var state = _openPath ??= new(Array.Empty<int>());
        var current = state.Peek();

        bool alreadySame = current.Length == depth + 1 && current[depth] == index;
        if (alreadySame)
        {
            if (focusFirstChild)
            {
                if (!TryFocusFirstChildImmediate(depth + 1))
                {
                    QueuePendingFocus(new PendingFocusTarget(depth + 1, -1, FocusFirstEnabled: true));
                }
            }
            return;
        }

        int[] next = new int[depth + 1];
        int copyLen = Math.Min(depth, current.Length);
        if (copyLen > 0)
        {
            Array.Copy(current, 0, next, 0, copyLen);
        }
        next[depth] = index;

        ResetLevelsFrom(depth + 1);

        if (focusFirstChild)
        {
            _pendingFocus = new PendingFocusTarget(depth + 1, -1, FocusFirstEnabled: true);
            _focusRequestVersion++;
        }
        else
        {
            _pendingFocus = null;
        }

        state.Value = next;
    }

    private void CloseSubmenusBelow(int depth)
    {
        if (_openPath is null) return;
        var current = _openPath.Peek();
        if (current.Length <= depth) return;

        ResetLevelsFrom(depth + 1);
        _pendingFocus = null;
        _openPath.Value = depth == 0 ? Array.Empty<int>() : current[..depth];
    }

    private void CloseSubmenuAt(int depth)
    {
        if (depth <= 0 || _openPath is null) return;
        var current = _openPath.Peek();
        if (current.Length < depth) return;

        int parentDepth = depth - 1;
        int parentIndex = current[parentDepth];

        // Move focus off the closing submenu before unmounting it so FocusScope stays anchored on the parent item.
        var parentLevel = GetLevel(parentDepth);
        var parentItems = GetItemsAtDepth(parentDepth);
        if (parentItems is not null &&
            (uint)parentIndex < (uint)parentItems.Count &&
            (uint)parentIndex < (uint)parentLevel.ItemRefs.Count &&
            parentLevel.ItemRefs[parentIndex].Current is { IsAttached: true } parentEl)
        {
            parentLevel.ActiveIndex = parentIndex;
            parentEl.Focus();
            parentLevel.Highlight.MoveTo(parentEl, danger: parentItems[parentIndex].Danger, allowGlide: false);
        }

        ResetLevelsFrom(depth);
        _pendingFocus = new PendingFocusTarget(parentDepth, parentIndex, FocusFirstEnabled: false);
        _focusRequestVersion++;
        _openPath.Value = parentDepth == 0 ? Array.Empty<int>() : current[..parentDepth];
    }

    private void CloseAll(OpenableShared shared)
    {
        ResetAllState();
        shared.SetOpen(false);
    }

    private void ResetAllState()
    {
        _pendingFocus = null;
        ResetLevelsFrom(0);
        if (_openPath is not null && _openPath.Peek().Length > 0)
        {
            _openPath.Value = Array.Empty<int>();
        }
    }

    private void ResetLevelsFrom(int startDepth)
    {
        if (_levels is null) return;
        for (int i = startDepth; i < _levels.Count; i++)
        {
            _levels[i].Highlight.Reset();
            _levels[i].ActiveIndex = -1;
            _levels[i].PlacedSide = Side.Right;
        }
    }

    private void QueuePendingFocus(PendingFocusTarget target)
    {
        _pendingFocus = target;
        _focusRequestVersion++;
        Invalidate();
    }

    private bool TryFocusFirstChildImmediate(int childDepth)
    {
        var childItems = GetItemsAtDepth(childDepth);
        if (childItems is null) return false;

        var childLevel = GetLevel(childDepth);
        int firstEnabled = FindFirstEnabled(childItems);
        if (firstEnabled >= 0 &&
            (uint)firstEnabled < (uint)childLevel.ItemRefs.Count &&
            childLevel.ItemRefs[firstEnabled].Current is { IsAttached: true } el)
        {
            childLevel.ActiveIndex = firstEnabled;
            el.Focus();
            childLevel.Highlight.MoveTo(el, danger: childItems[firstEnabled].Danger, allowGlide: false);
            return true;
        }

        if (childLevel.ContentRef.Current is { IsAttached: true } contentEl)
        {
            childLevel.ActiveIndex = -1;
            contentEl.Focus();
            return true;
        }

        return false;
    }

    private void ApplyPendingFocus(PendingFocusTarget target)
    {
        var levelItems = GetItemsAtDepth(target.Depth);
        if (levelItems is null) return;

        var levelState = GetLevel(target.Depth);
        int itemIndex = target.FocusFirstEnabled
            ? FindFirstEnabled(levelItems)
            : target.ItemIndex;

        if ((uint)itemIndex < (uint)levelItems.Count &&
            (uint)itemIndex < (uint)levelState.ItemRefs.Count &&
            levelState.ItemRefs[itemIndex].Current is { IsAttached: true } itemEl)
        {
            levelState.ActiveIndex = itemIndex;
            itemEl.Focus();
            var capturedItem = levelItems[itemIndex];
            Root?.RequestAfterLayout(() =>
            {
                if (IsMounted && itemEl.IsAttached)
                {
                    levelState.Highlight.MoveTo(itemEl, danger: capturedItem.Danger, allowGlide: false);
                }
            });
            return;
        }

        if (levelState.ContentRef.Current is { IsAttached: true } contentEl)
        {
            levelState.ActiveIndex = -1;
            contentEl.Focus();
        }
    }

    private void FocusItem(MenuLevelState levelState, IReadOnlyList<ArcMenuItem> levelItems, int index)
    {
        if ((uint)index >= (uint)levelItems.Count || (uint)index >= (uint)levelState.ItemRefs.Count) return;
        if (levelState.ItemRefs[index].Current is not { IsAttached: true } itemEl) return;

        levelState.ActiveIndex = index;
        itemEl.Focus();
        levelState.Highlight.MoveTo(itemEl, danger: levelItems[index].Danger);
    }

    private IReadOnlyList<ArcMenuItem>? GetItemsAtDepth(int depth)
    {
        var current = Items;
        if (depth == 0) return current;

        var path = PeekOpenPath();
        if (current is null || path.Length < depth) return null;

        for (int d = 0; d < depth; d++)
        {
            int idx = path[d];
            if ((uint)idx >= (uint)current.Count) return null;
            var parent = current[idx];
            if (!parent.IsEnabled || !parent.HasChildren) return null;
            current = parent.Children!;
        }
        return current;
    }

    private int[] PeekOpenPath() => _openPath?.Peek() ?? Array.Empty<int>();

    private MenuLevelState GetLevel(int depth)
    {
        var levels = _levels ??= new(2);
        while (levels.Count <= depth)
        {
            levels.Add(new MenuLevelState());
        }
        return levels[depth];
    }

    private static List<OpenMenuLevel> ResolveOpenLevels(IReadOnlyList<ArcMenuItem>? rootItems, int[] openPath)
    {
        var result = new List<OpenMenuLevel>(openPath.Length);
        if (rootItems is null || openPath.Length == 0) return result;

        var current = rootItems;
        for (int d = 0; d < openPath.Length; d++)
        {
            int idx = openPath[d];
            if ((uint)idx >= (uint)current.Count) break;
            var parent = current[idx];
            if (!parent.IsEnabled || !parent.HasChildren) break;
            var children = parent.Children!;
            result.Add(new OpenMenuLevel(d + 1, children, idx, parent));
            current = children;
        }
        return result;
    }

    private static Rect ResolveAnchorRect(MenuLevelState parentLevel, int parentIndex)
    {
        if ((uint)parentIndex < (uint)parentLevel.ItemRefs.Count &&
            parentLevel.ItemRefs[parentIndex].Current is { IsAttached: true } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 0f && rect.Height > 0f)
            {
                return rect;
            }
        }
        return Rect.Empty;
    }

    private static string BuildSubmenuKey(int[] openPath, int depth)
    {
        var sb = new StringBuilder(24);
        sb.Append("__arc-menu-sub-");
        sb.Append(depth.ToString(CultureInfo.InvariantCulture));
        for (int i = 0; i < depth && i < openPath.Length; i++)
        {
            sb.Append('-');
            sb.Append(openPath[i].ToString(CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    private static int FindFocusedItemIndex(MenuLevelState levelState, int count, Element? target)
    {
        int limit = Math.Min(count, levelState.ItemRefs.Count);
        for (int i = 0; i < limit; i++)
        {
            var el = levelState.ItemRefs[i].Current;
            if (el is null) continue;
            if (el.IsFocused || (target is not null && el.IsInclusiveAncestorOf(target)))
            {
                return i;
            }
        }
        return -1;
    }

    private static int FindFirstEnabled(IReadOnlyList<ArcMenuItem> items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            if (!items[i].IsSeparator && items[i].IsEnabled) return i;
        }
        return -1;
    }

    private static int FindLastEnabled(IReadOnlyList<ArcMenuItem> items)
    {
        for (int i = items.Count - 1; i >= 0; i--)
        {
            if (!items[i].IsSeparator && items[i].IsEnabled) return i;
        }
        return -1;
    }

    private static int StepEnabled(IReadOnlyList<ArcMenuItem> items, int currentIndex, int delta)
    {
        int count = items.Count;
        if (count == 0) return -1;
        if (currentIndex < 0)
        {
            return delta > 0 ? FindFirstEnabled(items) : FindLastEnabled(items);
        }

        for (int step = 1; step <= count; step++)
        {
            int candidate = (currentIndex + delta * step) % count;
            if (candidate < 0) candidate += count;
            if (!items[candidate].IsSeparator && items[candidate].IsEnabled)
            {
                return candidate;
            }
        }
        return -1;
    }

    private sealed class MenuLevelState
    {
        public readonly ArcListHighlight Highlight = new();
        public readonly List<Ref<Element>> ItemRefs = new();
        public readonly Ref<Element> ContentRef = new();
        public readonly string ContentId = ArcParts.NextId("arc-menu");
        public Side PlacedSide = Side.Right;
        public int ActiveIndex = -1;

        public void EnsureItemRefs(int count)
        {
            while (ItemRefs.Count < count)
            {
                ItemRefs.Add(new Ref<Element>());
            }
        }
    }

    private readonly record struct OpenMenuLevel(
        int Depth,
        IReadOnlyList<ArcMenuItem> Items,
        int ParentIndex,
        ArcMenuItem ParentItem);

    private readonly record struct PendingFocusTarget(
        int Depth,
        int ItemIndex,
        bool FocusFirstEnabled);
}
