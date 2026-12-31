using System;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Where the search behind a <see cref="SourceCards"/> stands.</summary>
public enum SourceCardsStatus
{
    /// <summary>The model is searching: a spinner, a shimmering "Searching", a rolling count and reserved slots.</summary>
    Searching,

    /// <summary>The search has finished: "7 sources" and the time, or "No sources found" when nothing came back.</summary>
    Done,

    /// <summary>Backward-compatible alias for <see cref="Done"/>.</summary>
    Ready = Done,

    /// <summary>The search failed: what arrived stays, the reserved slots go, and "Search failed" shows with Retry.</summary>
    Error,
}

/// <summary>Which story a <see cref="SourceCardsSimulation"/> tells.</summary>
public enum SourceCardsScenario
{
    /// <summary>Searches, streams a cited answer and tours two citations, looping until someone interacts.</summary>
    Live,

    /// <summary>Fails after two sources and offers Retry.</summary>
    Error,

    /// <summary>Finds nothing and offers Search again.</summary>
    Empty,
}

/// <summary>What one cell of the <see cref="SourceCards"/> grid shows.</summary>
internal enum SourceCardsCellKind
{
    /// <summary>The card of an arrived source.</summary>
    Card,

    /// <summary>A reserved slot for a source still on its way.</summary>
    Skeleton,

    /// <summary>The stack of the sources past <see cref="SourceCards.Max"/>.</summary>
    Stack,
}

/// <summary>One cell of the grid: its kind and, for a card or a slot, the 0-based source index.</summary>
internal readonly record struct SourceCardsCell(SourceCardsCellKind Kind, int Index);

/// <summary>Where the hover/focus preview card aligns relative to its anchor card.</summary>
public enum SourceCardsPreviewPlacement
{
    TopEdgeAlignedLeft,
    TopEdgeAlignedRight,
    BottomEdgeAlignedLeft,
    BottomEdgeAlignedRight,
}

/// <summary>
/// One cited web or documentation source rendered by <see cref="SourceCards"/>.
/// Sources are numbered by their place in <see cref="SourceCards.Sources"/>, so the first is cited as [1].
/// </summary>
public sealed record SourceCardsSource(
    string Title,
    string Url,
    string? Site = null,
    string? Snippet = null,
    string? Published = null)
{
    /// <summary>Creates an empty source (set <see cref="Title"/> and <see cref="Url"/>).</summary>
    public SourceCardsSource() : this(string.Empty, string.Empty)
    {
    }

    /// <summary>A stable key; <see cref="Url"/> when not set.</summary>
    public string? Id { get; init; }

    /// <summary>
    /// The site's mark as a 24 × 24 stroked glyph (Lucide style), drawn at 14px on the card and 16px in the preview.
    /// Without it the card draws a lettered disc.
    /// </summary>
    public SvgDocument? Icon { get; init; }

    /// <summary>Optional compact hostname on the card. Does not change preview or link targets.</summary>
    public string? DisplayDomain { get; init; }

    /// <summary>Optional relevance score (0..1) shown as a quiet badge in the preview when provided.</summary>
    public double? Relevance { get; init; }

    /// <summary>The stable key cards are matched by.</summary>
    internal string Key => string.IsNullOrEmpty(Id) ? Url : Id;
}

/// <summary>Data of <see cref="SourceCards.SourceInvoked"/>: the source a card stands for and its 1-based citation number.</summary>
public sealed class SourceCardsSourceEventArgs : EventArgs
{
    public SourceCardsSourceEventArgs(SourceCardsSource item, int number)
    {
        Item = item;
        Number = number;
    }

    /// <summary>The source of the card.</summary>
    public SourceCardsSource Item { get; }

    /// <summary>The source's 1-based citation number.</summary>
    public int Number { get; }

    /// <summary>Set to <c>true</c> to indicate the source press was handled by the caller.</summary>
    public bool Handled { get; set; }
}

/// <summary>Data of <see cref="SourceCards.ExpandedChanged"/>: whether the stack is now open.</summary>
public sealed class SourceCardsExpandedEventArgs : EventArgs
{
    public SourceCardsExpandedEventArgs(bool isExpanded) => IsExpanded = isExpanded;

    /// <summary>Whether every card is now shown.</summary>
    public bool IsExpanded { get; }
}

/// <summary>Data of <see cref="SourceCards.HighlightChanged"/>: the 1-based source number highlighted, or null.</summary>
public sealed class SourceCardsHighlightEventArgs : EventArgs
{
    public SourceCardsHighlightEventArgs(int? number) => Number = number;

    /// <summary>The 1-based source number now highlighted, or null when the highlight ended.</summary>
    public int? Number { get; }
}
