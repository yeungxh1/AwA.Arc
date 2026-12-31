using System;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Workflow;

/// <summary>
/// Interactive card element representing a single <see cref="WorkflowNode"/> inside a <see cref="WorkflowCanvas"/>,
/// featuring a header icon, kind/category tag, title, subtitle, live state badge, optional custom body content,
/// and anchored input/output port handles.
/// </summary>
public sealed partial class WorkflowNodeCard : Component
{
    public WorkflowNode? Node { get; set; }
    /// <summary>
    /// Monotonic <see cref="WorkflowGraph.Version"/> revision passed by <see cref="WorkflowCanvas"/> so in-place
    /// mutations to <see cref="Node"/> (position, size, title, state, ports) trigger a card rebuild on commit, undo,
    /// layout, or programmatic <see cref="WorkflowGraph.NotifyChanged"/> while keeping active drags at zero rebuilds.
    /// </summary>
    public int GraphVersion { get; set; }
    public bool IsSelected { get; set; }
    public bool IsCanvasLocked { get; set; }
    public bool ShowPortLabels { get; set; }
    public string? HighlightedPortId { get; set; }
    public bool HighlightedPortValid { get; set; }
    public Func<WorkflowNode, Node?>? ContentRenderer { get; set; }
    public Action<WorkflowNode, PointerEvent>? OnNodePointerDown { get; set; }
    public Action<WorkflowNode, PointerEvent>? OnNodeClick { get; set; }
    public Action<WorkflowNode, WorkflowPort, PointerEvent>? OnPortPointerDown { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var node = Node;
        if (node is null)
        {
            return new Div { Class = "hidden" };
        }

        bool selected = IsSelected || node.IsSelected;
        bool locked = IsCanvasLocked || node.IsLocked;
        var state = node.State;

        string stateCardClass = state switch
        {
            WorkflowNodeState.Running => "border-accent bg-surface-raised shadow-raised",
            WorkflowNodeState.Succeeded => "border-success/60 bg-surface",
            WorkflowNodeState.Failed => "border-danger bg-surface",
            WorkflowNodeState.Warning => "border-warning/75 bg-surface",
            WorkflowNodeState.Skipped => "border-border-subtle bg-surface-muted/60 opacity-65",
            _ => "border-border bg-surface",
        };

        string selectionClass = selected
            ? "ring-2 ring-accent border-accent shadow-floating"
            : "shadow-resting hover:border-border-strong";

        string cursorClass = locked ? "cursor-default" : "cursor-grab active:cursor-grabbing";

        var bodyChildren = new NodeList(3);

        // Header row: icon + title/category + state badge
        var headerLeft = new Div { Class = "flex items-center gap-2 min-w-0 flex-1" };

        var iconDoc = node.Icon ?? DefaultIconForKind(node.Kind);
        headerLeft.Children.Add(new Div
        {
            Class = WorkflowParts.Cn(
                "flex size-7 shrink-0 items-center justify-center rounded-control border",
                state switch
                {
                    WorkflowNodeState.Running => "border-accent/40 bg-accent-subtle text-accent",
                    WorkflowNodeState.Succeeded => "border-success/35 bg-success-subtle text-success",
                    WorkflowNodeState.Failed => "border-danger/35 bg-danger-subtle text-danger",
                    WorkflowNodeState.Warning => "border-warning/35 bg-warning-subtle text-warning",
                    _ => "border-border-subtle bg-surface-muted text-secondary",
                }),
            Children = [WorkflowParts.Glyph(iconDoc, "size-3.5 shrink-0 pointer-events-none")],
        });

        var titleCol = new Div { Class = "flex flex-col min-w-0 flex-1" };
        string? tag = !string.IsNullOrEmpty(node.Category) ? node.Category : node.Kind;
        if (!string.IsNullOrEmpty(tag))
        {
            titleCol.Children.Add(new UIText(tag)
            {
                Class = "text-[10px] font-medium uppercase tracking-wider text-muted truncate leading-tight",
            });
        }
        titleCol.Children.Add(new UIText(string.IsNullOrEmpty(node.Title) ? node.Id : node.Title)
        {
            Class = "text-xs font-semibold text-foreground truncate leading-snug",
        });
        headerLeft.Children.Add(titleCol);

        var headerRight = new Div { Class = "flex items-center gap-1 shrink-0" };
        if (node.IsLocked)
        {
            var lockWrap = new Div
            {
                Class = "flex size-5 items-center justify-center rounded-pill text-muted",
                Children = [WorkflowParts.Glyph(ArcIcons.Lock, "size-3 pointer-events-none")],
            };
            lockWrap.Attributes["title"] = "Locked";
            headerRight.Children.Add(lockWrap);
        }

        var stateBadge = BuildStateBadge(state);
        if (stateBadge is not null)
        {
            headerRight.Children.Add(stateBadge);
        }

        bodyChildren.Add(new Div
        {
            Class = "flex items-center justify-between gap-2 min-w-0",
            Children = [headerLeft, headerRight],
        });

        if (!string.IsNullOrEmpty(node.Subtitle))
        {
            bodyChildren.Add(new UIText(node.Subtitle)
            {
                Class = "text-[11px] text-secondary truncate leading-tight mt-1",
            });
        }

        if (ContentRenderer is not null)
        {
            var custom = ContentRenderer(node);
            if (custom is not null)
            {
                bodyChildren.Add(new Div { Class = "mt-1.5 min-w-0", Children = [custom] });
            }
        }

        var cardChildren = new NodeList(1 + node.Ports.Count);
        cardChildren.Add(new Div
        {
            Class = "flex flex-col justify-center w-full h-full px-3 py-2 overflow-hidden",
            Children = bodyChildren,
        });

        // Port handles positioned along the node card's perimeter
        for (int i = 0; i < node.Ports.Count; i++)
        {
            var port = node.Ports[i];
            cardChildren.Add(BuildPortHandle(node, port, locked));
        }

        double w = Math.Max(1.0, node.Width);
        double h = Math.Max(1.0, node.Height);

        var card = new Div
        {
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left: {0:0.##}px; top: {1:0.##}px; width: {2:0.##}px; height: {3:0.##}px;",
                node.X,
                node.Y,
                w,
                h),
            Role = Role.Group,
            AriaLabel = string.IsNullOrEmpty(node.Title) ? node.Id : node.Title,
            OnPointerDown = e =>
            {
                e.StopPropagation();
                OnNodePointerDown?.Invoke(node, e);
            },
            OnClick = e =>
            {
                e.StopPropagation();
                OnNodeClick?.Invoke(node, e);
            },
            Children = cardChildren,
        };

        card.Attributes["data-node-id"] = node.Id;
        card.Attributes["data-state"] = state.ToString().ToLowerInvariant();
        if (selected) card.Attributes["data-selected"] = "true";
        if (node.IsLocked) card.Attributes["data-locked"] = "true";

        return WorkflowParts.Style(
            card,
            "arc-workflow-node",
            WorkflowParts.Cn("arc-wf-node pointer-events-auto absolute rounded-panel border select-none", stateCardClass, selectionClass, cursorClass),
            Class,
            Rest);
    }

    private Node BuildPortHandle(WorkflowNode node, WorkflowPort port, bool locked)
    {
        double t = node.GetPortNormalizedOffset(port);
        double pct = t * 100.0;
        const double halfHandle = 6.0;

        string posStyle = port.Side switch
        {
            WorkflowPortSide.Left => string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: calc({1:0.###}% - {2:0.##}px);", -halfHandle, pct, halfHandle),
            WorkflowPortSide.Right => string.Format(CultureInfo.InvariantCulture, "right: {0:0.##}px; top: calc({1:0.###}% - {2:0.##}px);", -halfHandle, pct, halfHandle),
            WorkflowPortSide.Top => string.Format(CultureInfo.InvariantCulture, "top: {0:0.##}px; left: calc({1:0.###}% - {2:0.##}px);", -halfHandle, pct, halfHandle),
            WorkflowPortSide.Bottom => string.Format(CultureInfo.InvariantCulture, "bottom: {0:0.##}px; left: calc({1:0.###}% - {2:0.##}px);", -halfHandle, pct, halfHandle),
            _ => string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: calc(50% - {1:0.##}px);", -halfHandle, halfHandle),
        };

        bool isHighlighted = !string.IsNullOrEmpty(HighlightedPortId)
            && string.Equals(HighlightedPortId, port.Id, StringComparison.Ordinal);

        string colorClass = isHighlighted
            ? (HighlightedPortValid
                ? "border-success bg-success ring-2 ring-success/40 scale-125"
                : "border-danger bg-danger ring-2 ring-danger/40")
            : (port.Direction == WorkflowPortDirection.Output
                ? "border-accent bg-surface hover:bg-accent"
                : "border-border-strong bg-surface hover:border-accent hover:bg-accent-subtle");

        var handleChildren = new NodeList(1);
        if (ShowPortLabels && !string.IsNullOrEmpty(port.Label))
        {
            string labelPos = port.Side switch
            {
                WorkflowPortSide.Left => "right-full mr-1.5 top-1/2 -translate-y-1/2",
                WorkflowPortSide.Right => "left-full ml-1.5 top-1/2 -translate-y-1/2",
                WorkflowPortSide.Top => "bottom-full mb-1 left-1/2 -translate-x-1/2",
                _ => "top-full mt-1 left-1/2 -translate-x-1/2",
            };
            handleChildren.Add(new UIText(port.Label)
            {
                Class = WorkflowParts.Cn(
                    "pointer-events-none absolute whitespace-nowrap rounded-control bg-surface-raised/90 px-1.5 py-0.5 text-[10px] font-medium text-secondary border border-border-subtle shadow-resting",
                    labelPos),
            });
        }

        var handle = new Div
        {
            Style = posStyle,
            Class = WorkflowParts.Cn(
                "arc-wf-port pointer-events-auto absolute z-10 size-3 rounded-pill border-2",
                locked ? "cursor-default" : "cursor-crosshair",
                colorClass),
            AriaLabel = string.IsNullOrEmpty(port.Label) ? $"{port.Direction} port {port.Id}" : port.Label,
            OnPointerDown = e =>
            {
                e.StopPropagation();
                OnPortPointerDown?.Invoke(node, port, e);
            },
            Children = handleChildren,
        };
        handle.Attributes["data-slot"] = "arc-workflow-port";
        handle.Attributes["data-port-id"] = port.Id;
        handle.Attributes["data-port-dir"] = port.Direction == WorkflowPortDirection.Input ? "input" : "output";
        handle.Attributes["data-port-side"] = port.Side.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(port.Label))
        {
            handle.Attributes["title"] = string.IsNullOrEmpty(port.DataType)
                ? port.Label
                : $"{port.Label} ({port.DataType})";
        }
        return handle;
    }

    private static Node? BuildStateBadge(WorkflowNodeState state)
    {
        if (state == WorkflowNodeState.Idle) return null;

        var (doc, badgeClass, iconClass, label) = state switch
        {
            WorkflowNodeState.Running => (ArcIcons.LoaderCircle, "bg-accent-subtle text-accent border-accent/35", "size-3 pointer-events-none", "Running"),
            WorkflowNodeState.Succeeded => (ArcIcons.CircleCheck, "bg-success-subtle text-success border-success/35", "size-3 pointer-events-none", "Succeeded"),
            WorkflowNodeState.Failed => (ArcIcons.CircleX, "bg-danger-subtle text-danger border-danger/35", "size-3 pointer-events-none", "Failed"),
            WorkflowNodeState.Warning => (ArcIcons.TriangleAlert, "bg-warning-subtle text-warning border-warning/35", "size-3 pointer-events-none", "Warning"),
            WorkflowNodeState.Skipped => (ArcIcons.Ban, "bg-surface-muted text-muted border-border-subtle", "size-3 pointer-events-none", "Skipped"),
            _ => (ArcIcons.CircleDot, "bg-surface-muted text-muted border-border-subtle", "size-3 pointer-events-none", "Idle"),
        };

        Node glyph = state == WorkflowNodeState.Running
            ? new WorkflowRunningSpinner { Icon = doc, Class = iconClass }
            : WorkflowParts.Glyph(doc, iconClass);

        var badge = new Div
        {
            Class = WorkflowParts.Cn("inline-flex items-center gap-1 rounded-pill border px-1.5 py-0.5 text-[10px] font-medium", badgeClass),
            Children = [glyph],
        };
        badge.Attributes["data-slot"] = "arc-workflow-state";
        badge.Attributes["title"] = label;
        badge.Attributes["aria-label"] = label;
        return badge;
    }

    private static SvgDocument DefaultIconForKind(string? kind)
    {
        if (string.IsNullOrEmpty(kind)) return ArcIcons.Box;
        if (kind.Contains("trigger", StringComparison.OrdinalIgnoreCase)
            || kind.Contains("event", StringComparison.OrdinalIgnoreCase))
        {
            return ArcIcons.Zap;
        }
        if (kind.Contains("branch", StringComparison.OrdinalIgnoreCase)
            || kind.Contains("condition", StringComparison.OrdinalIgnoreCase)
            || kind.Contains("switch", StringComparison.OrdinalIgnoreCase))
        {
            return ArcIcons.GitBranch;
        }
        if (kind.Contains("code", StringComparison.OrdinalIgnoreCase)
            || kind.Contains("script", StringComparison.OrdinalIgnoreCase))
        {
            return ArcIcons.Code;
        }
        if (kind.Contains("ai", StringComparison.OrdinalIgnoreCase)
            || kind.Contains("llm", StringComparison.OrdinalIgnoreCase)
            || kind.Contains("agent", StringComparison.OrdinalIgnoreCase))
        {
            return ArcIcons.Sparkles;
        }
        return ArcIcons.Box;
    }
}

/// <summary>
/// Compositor-driven spinner icon matching <c>arc-workflow-spin</c> (1.1s linear 360° rotation)
/// via <see cref="Element.SetVisualOverride(in VisualProps)"/> so idle running nodes never repaint.
/// </summary>
internal sealed partial class WorkflowRunningSpinner : Component
{
    private const double PeriodSeconds = 1.1;
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(1000.0 / 60.0);

    private readonly Ref<Element> _svgRef = new();
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _startTime;
    private bool _hasStart;

    public SvgDocument? Icon { get; set; }
    public string? Class { get; set; }

    protected override void OnMount()
    {
        StartLoop();
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    private void StartLoop()
    {
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            ApplyRotation(0f);
            return;
        }
        if (_timer is not null || Root?.Clock is not { } clock) return;
        if (!_hasStart)
        {
            _startTime = clock.Now;
            _hasStart = true;
        }
        ApplyRotation(CurrentAngle(clock.Now));

        void ScheduleNext() => _timer = clock.Schedule(FrameStep, OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
            {
                ApplyRotation(0f);
                return;
            }
            if (DemoViewport.Enabled && (_viewport ??= new(_svgRef, StartLoop)).WaitIfHidden(Root))
                return;
            ApplyRotation(CurrentAngle(clock.Now));
            ScheduleNext();
        }

        ScheduleNext();
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }

    private float CurrentAngle(TimeSpan now)
    {
        double elapsed = Math.Max(0.0, (now - _startTime).TotalSeconds);
        float frac = (float)((elapsed % PeriodSeconds) / PeriodSeconds);
        return (frac * 360f) * (MathF.PI / 180f);
    }

    private void ApplyRotation(float angleRad)
    {
        if (_svgRef.Current is { IsAttached: true } el)
        {
            var visual = new VisualProps { RotationRad = angleRad };
            el.SetVisualOverride(in visual);
        }
    }

    protected override Node Build()
    {
        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
            {
                if (!_hasStart)
                {
                    _startTime = clock.Now;
                    _hasStart = true;
                }
                ApplyRotation(CurrentAngle(clock.Now));
                StartLoop();
            }
            else
            {
                StopLoop();
                ApplyRotation(0f);
            }
            return null;
        });

        var svg = new AwAUI.UI.Svg(Icon ?? ArcIcons.LoaderCircle)
        {
            Ref = _svgRef,
            Class = Class ?? "size-3 pointer-events-none",
        };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }
}
