using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Workflow;

/// <summary>
/// Context passed to <see cref="WorkflowCanvas.EdgeRenderer"/> and <see cref="WorkflowCanvas.EdgeLabelRenderer"/>
/// with resolved port coordinates, precomputed path geometry, visual style, and pass flags.
/// </summary>
public sealed class WorkflowEdgeRenderContext
{
    /// <summary>The workflow edge being rendered.</summary>
    public required WorkflowEdge Edge { get; init; }

    /// <summary>Source node of <see cref="Edge"/>.</summary>
    public required WorkflowNode SourceNode { get; init; }

    /// <summary>Target node of <see cref="Edge"/>.</summary>
    public required WorkflowNode TargetNode { get; init; }

    /// <summary>Source port anchor in canvas coordinates.</summary>
    public required Point Start { get; init; }

    /// <summary>Target port anchor in canvas coordinates.</summary>
    public required Point End { get; init; }

    /// <summary>Path midpoint in canvas coordinates (ideal for labels, cardinality badges, or action pills).</summary>
    public required Point Midpoint { get; init; }

    /// <summary>Side of the source node the edge leaves from.</summary>
    public required WorkflowPortSide StartSide { get; init; }

    /// <summary>Side of the target node the edge enters.</summary>
    public required WorkflowPortSide EndSide { get; init; }

    /// <summary>Unit tangent vector entering the target port.</summary>
    public required (float Dx, float Dy) EndTangent { get; init; }

    /// <summary>Effective routing style for this edge.</summary>
    public required WorkflowEdgeStyle EdgeStyle { get; init; }

    /// <summary>Effective runtime execution state for this edge.</summary>
    public required WorkflowNodeState EffectiveState { get; init; }

    /// <summary>Resolved theme-aware stroke color for this edge.</summary>
    public required Color Color { get; init; }

    /// <summary>Resolved stroke width scaled to the current canvas zoom.</summary>
    public required float StrokeWidth { get; init; }

    /// <summary>Current clamped zoom scale factor.</summary>
    public required float Scale { get; init; }

    /// <summary>True when <see cref="Edge"/> is currently selected.</summary>
    public bool IsSelected { get; init; }

    /// <summary>True when <see cref="Edge"/> is currently running or animated.</summary>
    public bool IsRunning { get; init; }

    /// <summary>True when <see cref="Edge"/> is skipped.</summary>
    public bool IsSkipped { get; init; }

    /// <summary>Precomputed path for this edge in canvas coordinates.</summary>
    public required VectorPath Path { get; init; }

    /// <summary>Drawing context for custom vector rendering (non-null during <see cref="WorkflowCanvas.EdgeRenderer"/>).</summary>
    public DrawingContext? DrawingContext { get; init; }

    /// <summary>Reusable path builder for constructing custom paths or endpoint markers (non-null during <see cref="WorkflowCanvas.EdgeRenderer"/>).</summary>
    public PathBuilder? PathBuilder { get; init; }

    /// <summary>True during the background wire pass (rendered behind node cards).</summary>
    public bool IsWirePass { get; init; }

    /// <summary>True during the foreground marker/arrowhead pass (rendered above node cards).</summary>
    public bool IsMarkerPass { get; init; }
}
