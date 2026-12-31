using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.Tailwind;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcNumberField = AwA.Arc.NumberField;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class ToolDockDemoRegistration
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-docks-tabs",
            "ToolDock",
            new SpecialDemoItem(
                "ToolDock",
                "Floating canvas tool dock with a single filleted bar-and-tray surface, spring-gliding selection tint, rolling odometer badges, blurred glyph morphs, warm-window floating labels with keycaps, and drag/Alt+Arrow reordering.",
                static () => new ToolDockDemoShowcase()));
    }
}

/// <summary>
/// Multi-tab official ArcGallery showcase for <see cref="ToolDock"/> recreating all 4 official demos
/// (<c>Preview</c>, <c>Groups</c>, <c>Badges</c>, <c>Reorder</c>) plus a Vertical &amp; Motion showcase tab.
/// </summary>
public sealed partial class ToolDockDemoShowcase : Component
{
    private readonly State<int> _tabIndex = new(0);

    private static readonly (string Label, string Caption)[] Tabs =
    [
        ("Preview", "A moodboard with a tool dock at the bottom. Hover a tool for its floating label, press Shapes for its filleted tray, drag a tool sideways to reorder, click comments to resolve them, or press V, H, R, O, T, N, or C with the board focused."),
        ("Groups", "Two groups share a slot each: press Draw or Shape to open its filleted tray above the dock. Each group remembers the member you chose last and morphs its glyph cleanly."),
        ("Badges", "Counts roll on tabular odometer wheels when they change via the NumberField steppers, and the badge pops out cleanly when its count reaches 0."),
        ("Reorder", "Drag any slot sideways past a neighbour's centre, or focus a slot and press Alt with the left or right arrow key — displaced neighbours reflow smoothly."),
        ("Vertical & Motion", "Vertical orientation expands group trays and floating labels to the right; Reduced and Off motion levels stay snappy and accessible without springs or blur."),
    ];

    protected override Node Build()
    {
        int active = _tabIndex.Value;

        var tabButtons = new NodeList(Tabs.Length);
        for (int i = 0; i < Tabs.Length; i++)
        {
            int idx = i;
            bool selected = active == idx;
            var btn = new UIButton
            {
                Class = TailwindMerge.Cn(
                    "inline-flex items-center justify-center rounded-pill px-3.5 py-1.5 text-xs font-medium transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected
                        ? "bg-foreground text-background shadow-resting"
                        : "bg-surface text-secondary border border-border hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ => _tabIndex.Value = idx,
                Children = [new UIText(Tabs[i].Label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"tool-dock-demo-tab-{Tabs[i].Label.ToLowerInvariant().Replace(" & ", "-").Replace(' ', '-')}";
            tabButtons.Add(btn);
        }

        Node stage = active switch
        {
            1 => new ToolDockGroupsDemoView { Key = "td-tab-groups" },
            2 => new ToolDockBadgesDemoView { Key = "td-tab-badges" },
            3 => new ToolDockReorderDemoView { Key = "td-tab-reorder" },
            4 => new ToolDockOrientationMotionDemoView { Key = "td-tab-vertical" },
            _ => new ToolDockPreviewDemoView { Key = "td-tab-preview" },
        };

        return new Div
        {
            Class = active == 0
                ? "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 py-6"
                : "flex w-full flex-col items-center gap-5 rounded-[16px] border border-border bg-background/60 p-6",
            Style = "min-height: 460px;",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-1.5",
                    Children = tabButtons,
                },
                new Div
                {
                    Class = active == 0
                        ? "flex w-full items-center overflow-x-auto py-2"
                        : "flex w-full items-center justify-center py-2",
                    Children = [stage],
                },
                new UIText(Tabs[active].Caption)
                {
                    Class = "max-w-[580px] text-center text-xs text-muted",
                    Style = "line-height: 18px;",
                },
            ],
        };
    }
}

/// <summary>Shared Lucide SVG helpers for ToolDock gallery demos (exact paths from ArcGallery).</summary>
internal static class ToolDockDemoIcons
{
    public static SvgDocument Select => Lucide(
        "M4.037 4.688a.495.495 0 0 1 .651-.651l16 6.5a.5.5 0 0 1-.063.947l-6.124 1.58a2 2 0 0 0-1.438 1.435l-1.579 6.126a.5.5 0 0 1-.947.063z");

    public static SvgDocument Pan => Lucide(
        "M18 11V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2 M14 10V4a2 2 0 0 0-2-2a2 2 0 0 0-2 2v2 M10 10.5V6a2 2 0 0 0-2-2a2 2 0 0 0-2 2v8 M18 8a2 2 0 1 1 4 0v6a8 8 0 0 1-8 8h-2c-2.8 0-4.5-.86-5.99-2.34l-3.6-3.6a2 2 0 0 1 2.83-2.82L7 15");

    public static SvgDocument Diamond => Lucide(
        "M2.7 10.3a2.41 2.41 0 0 0 0 3.41l7.59 7.59a2.41 2.41 0 0 0 3.41 0l7.59-7.59a2.41 2.41 0 0 0 0-3.41l-7.59-7.59a2.41 2.41 0 0 0-3.41 0Z");

    public static SvgDocument Hexagon => Lucide(
        "M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z");

    public static SvgDocument Note => Lucide(
        "M21 9a2.4 2.4 0 0 0-.706-1.706l-3.588-3.588A2.4 2.4 0 0 0 15 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2z M15 3v5a1 1 0 0 0 1 1h5");

    private static SvgDocument Lucide(string pathData) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + pathData + "\"/></svg>");
}

/// <summary>Official <c>Preview.axaml</c> / <c>Preview.axaml.cs</c>: interactive 680×372 moodboard + bottom ToolDock.</summary>
internal sealed partial class ToolDockPreviewDemoView : Component
{
    private const float BoardWidth = 680f;
    private sealed record CommentPin(int Id, string Initials, string Text, string Left, float Y);

    // Keep the supplied artwork and comments proportional to the preview width.
    // User-placed notes and shapes keep their actual pointer coordinates.
    private static string BoardLeft(float x) => FormattableString.Invariant($"{x / BoardWidth * 100f:0.####}%");
    private sealed record PlacedElement(int Id, string Kind, float X, float Y, string? Text = null);

    private readonly Ref<Element> _boardRef = new();
    private readonly Ref<Element> _sheetRef = new();
    private readonly Ref<Element> _dockWrapRef = new();
    private readonly State<string> _tool = new("select");
    private readonly State<string> _status = new("Select is on. Pick a tool in the dock, or press its key.");
    private readonly State<bool> _modified = new(false);
    private readonly State<int> _revision = new(0);

    private readonly List<CommentPin> _comments = new();
    private readonly List<PlacedElement> _placed = new();
    private int _nextId = 1;
    private int _placedCount;
    private float _panX;
    private float _panY;
    private Point? _panOrigin;
    private long _panPointerId = -1;

    private readonly ToolDockItem _commentItem;
    private readonly IReadOnlyList<ToolDockItem> _dockItems;

    public ToolDockPreviewDemoView()
    {
        _commentItem = new ToolDockItem
        {
            Value = "comment",
            Label = "Comment",
            Shortcut = "C",
            Glyph = ArcIcons.MessageCircle,
            Badge = 2,
        };
        _dockItems =
        [
            new ToolDockItem { Value = "select", Label = "Select", Shortcut = "V", Glyph = ToolDockDemoIcons.Select },
            new ToolDockItem { Value = "pan", Label = "Pan", Shortcut = "H", Glyph = ToolDockDemoIcons.Pan },
            new ToolDockItem
            {
                Value = "shapes",
                Label = "Shapes",
                Glyph = ArcIcons.Square,
                Members =
                [
                    new ToolDockItem { Value = "rectangle", Label = "Rectangle", Shortcut = "R", Glyph = ArcIcons.Square },
                    new ToolDockItem { Value = "ellipse", Label = "Ellipse", Shortcut = "O", Glyph = ArcIcons.Circle },
                    new ToolDockItem { Value = "diamond", Label = "Diamond", Glyph = ToolDockDemoIcons.Diamond },
                    new ToolDockItem { Value = "hexagon", Label = "Hexagon", Glyph = ToolDockDemoIcons.Hexagon },
                ],
            },
            new ToolDockItem { Value = "text", Label = "Text", Shortcut = "T", Glyph = ArcIcons.Type },
            new ToolDockItem { Value = "note", Label = "Note", Shortcut = "N", Glyph = ToolDockDemoIcons.Note },
            _commentItem,
        ];
        SeedBoard();
    }

    private void SeedBoard()
    {
        _comments.Clear();
        _placed.Clear();
        _comments.Add(new CommentPin(_nextId++, "AK", "Crop it a little tighter?", BoardLeft(196f), 30f));
        _comments.Add(new CommentPin(_nextId++, "JL", "Love these colors", BoardLeft(470f), 34f));
        _commentItem.Badge = _comments.Count;
    }

    private void ResetBoard()
    {
        _panX = 0f;
        _panY = 0f;
        _panOrigin = null;
        _panPointerId = -1;
        SeedBoard();
        _modified.Value = false;
        _tool.Value = "select";
        _status.Value = "The board is back as it was.";
        _revision.Update(v => v + 1);
        ApplyPanTransform();
    }

    private void SetTool(string tool)
    {
        _tool.Value = tool;
        _status.Value = tool switch
        {
            "select" => "Select is on. Pick a tool in the dock, or press its key.",
            "pan" => "Drag the board to look around it.",
            "text" => "Click the board to add a text label.",
            "note" => "Click the board to stick a note on it.",
            "comment" => "Click the board to leave a comment, or click a comment to resolve it.",
            _ => $"Click the board to add {Article(tool)} {tool}.",
        };
    }

    private static string Article(string word) => word.Length > 0 && "aeiou".Contains(char.ToLowerInvariant(word[0])) ? "an" : "a";

    private void ResolveComment(int id)
    {
        for (int i = 0; i < _comments.Count; i++)
        {
            if (_comments[i].Id == id)
            {
                _comments.RemoveAt(i);
                break;
            }
        }
        _commentItem.Badge = _comments.Count;
        _modified.Value = true;
        _status.Value = "Resolved a comment.";
        _revision.Update(v => v + 1);
    }

    private void OnBoardKeyDown(KeyEvent e)
    {
        if (e.Modifiers != KeyModifiers.None) return;
        string? tool = e.Key.ToUpperInvariant() switch
        {
            "V" => "select",
            "H" => "pan",
            "R" => "rectangle",
            "O" => "ellipse",
            "T" => "text",
            "N" => "note",
            "C" => "comment",
            _ => null,
        };
        if (tool is not null)
        {
            e.PreventDefault();
            SetTool(tool);
        }
    }

    private void OnBoardPointerDown(PointerEvent e)
    {
        // Ignore clicks on the dock or any button (comments / reset)
        if (_dockWrapRef.Current is { } dockEl)
        {
            for (Element? cur = e.Target; cur is not null; cur = cur.Parent)
            {
                if (ReferenceEquals(cur, dockEl) || cur is ButtonElement)
                {
                    return;
                }
            }
        }

        _boardRef.Current?.Focus();
        if (_boardRef.Current is not { } board) return;
        Rect br = board.GetBoundingClientRect();
        float sx = e.Position.X - br.Left - _panX;
        float sy = e.Position.Y - br.Top - _panY;

        string tool = _tool.Peek();
        if (tool == "select") return;

        if (tool == "pan")
        {
            _panPointerId = e.PointerId;
            _panOrigin = new Point(e.Position.X - _panX, e.Position.Y - _panY);
            board.SetPointerCapture(e.PointerId);
            return;
        }

        string message;
        if (tool == "comment")
        {
            _comments.Add(new CommentPin(_nextId++, "ME", "New comment", FormattableString.Invariant($"{sx - 12f:0.##}px"), sy - 15f));
            _commentItem.Badge = _comments.Count;
            message = "Comment added. Click it to resolve it.";
        }
        else if (tool == "text")
        {
            string txt = _placedCount % 2 == 0 ? "Moodboard, first pass" : "Shortlist";
            _placed.Add(new PlacedElement(_nextId++, "text", sx, sy - 14f, txt));
            message = "Added a text label. Back to Select.";
        }
        else if (tool == "note")
        {
            _placed.Add(new PlacedElement(_nextId++, "note", sx - 60f, sy - 44f));
            message = "Stuck a note on the board. Back to Select.";
        }
        else
        {
            _placed.Add(new PlacedElement(_nextId++, tool, sx - 44f, sy - 30f));
            message = $"Added {Article(tool)} {tool}. Back to Select.";
        }

        _placedCount++;
        _modified.Value = true;
        _tool.Value = "select";
        _status.Value = message;
        _revision.Update(v => v + 1);
    }

    private void OnBoardPointerMove(PointerEvent e)
    {
        if (_panOrigin is not { } origin || _panPointerId != e.PointerId) return;
        _panX = e.Position.X - origin.X;
        _panY = e.Position.Y - origin.Y;
        ApplyPanTransform();
    }

    private void OnBoardPointerUp(PointerEvent e)
    {
        if (_panPointerId != e.PointerId) return;
        _boardRef.Current?.ReleasePointerCapture(e.PointerId);
        _panPointerId = -1;
        _panOrigin = null;
    }

    private void ApplyPanTransform()
    {
        _sheetRef.Current?.SetStyleOverride(
            "transform",
            FormattableString.Invariant($"translate({_panX:0.##}px, {_panY:0.##}px)"));
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        string tool = _tool.Value;
        string status = _status.Value;
        bool modified = _modified.Value;

        var sheetChildren = new NodeList(4 + _comments.Count + _placed.Count);
        sheetChildren.Add(BuildPhotoCard(isLake: true, 168f, 210f, "Still lake", 64f, 40f));
        sheetChildren.Add(BuildPhotoCard(isLake: false, 220f, 146f, "Harbour dusk", 372f, 58f));

        for (int i = 0; i < _placed.Count; i++)
        {
            sheetChildren.Add(BuildPlacedItem(_placed[i]));
        }
        for (int i = 0; i < _comments.Count; i++)
        {
            sheetChildren.Add(BuildCommentPin(_comments[i]));
        }

        var boardChildren = new NodeList(4);
        boardChildren.Add(new DrawingSurface(PaintDotGrid)
        {
            // The board already clips its grid, including at the rounded corners.
            ClipToBounds = false,
            Width = BoardWidth,
            Height = 372f,
            Class = "absolute inset-0 block pointer-events-none",
            Style = "width: 100%; height: 372px;",
        });
        boardChildren.Add(new Div
        {
            Ref = _sheetRef,
            Class = "absolute inset-0",
            Style = FormattableString.Invariant($"transform: translate({_panX:0.##}px, {_panY:0.##}px);"),
            Children = sheetChildren,
        });

        if (modified)
        {
            boardChildren.Add(new Div
            {
                Class = "absolute top-3.5 right-3.5 z-10",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => ResetBoard(),
                        Rest = new AttributeDictionary { ["aria-label"] = "Reset board" },
                        Children = [new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-3.5 pointer-events-none" }],
                    },
                ],
            });
        }

        boardChildren.Add(new Div
        {
            Ref = _dockWrapRef,
            Class = "absolute bottom-[18px] left-1/2 -translate-x-1/2 z-20",
            Children =
            [
                new ToolDock
                {
                    Label = "Canvas tools",
                    CanReorder = true,
                    Items = _dockItems,
                    SelectedValue = tool,
                    OnSelect = item =>
                    {
                        SetTool(item.Value);
                        _boardRef.Current?.Focus();
                    },
                },
            ],
        });

        string cursorClass = tool switch
        {
            "select" => "cursor-default",
            "pan" => "cursor-grab",
            _ => "cursor-crosshair",
        };

        var board = new Div
        {
            Ref = _boardRef,
            Class = TailwindMerge.Cn(
                "relative overflow-hidden rounded-[20px] border border-border bg-surface outline-none select-none",
                cursorClass),
            Style = "width: 100%; height: 372px;",
            OnPointerDown = OnBoardPointerDown,
            OnPointerMove = OnBoardPointerMove,
            OnPointerUp = OnBoardPointerUp,
            OnPointerCancel = OnBoardPointerUp,
            OnKeyDown = OnBoardKeyDown,
            Children = boardChildren,
        };
        board.Attributes["tabindex"] = "0";
        board.Attributes["data-slot"] = "tool-dock-preview-board";

        return new Div
        {
            Class = "mx-auto flex w-full min-w-[520px] max-w-[680px] shrink-0 flex-col items-center gap-3",
            Children =
            [
                board,
                new UIText(status)
                {
                    Class = "text-center text-sm text-secondary",
                },
            ],
        };
    }

    private Node BuildCommentPin(CommentPin pin)
    {
        int id = pin.Id;
        var wrap = new Div
        {
            Class = "absolute",
            Style = FormattableString.Invariant($"left: {pin.Left}; top: {pin.Y:0.##}px;"),
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Secondary,
                    Size = ControlSize.Small,
                    Class = "shadow-resting",
                    OnClick = _ => ResolveComment(id),
                    Rest = new AttributeDictionary
                    {
                        ["aria-label"] = $"{pin.Initials}: {pin.Text}. Resolve",
                        ["data-slot"] = "tool-dock-preview-comment",
                    },
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex size-[22px] items-center justify-center rounded-pill bg-accent-subtle text-[9px] font-semibold text-foreground",
                                    Children = [new UIText(pin.Initials)],
                                },
                                new UIText(pin.Text) { Class = "text-xs text-foreground whitespace-nowrap" },
                            ],
                        },
                    ],
                },
            ],
        };
        return wrap;
    }

    private static Node BuildPhotoCard(bool isLake, float w, float h, string caption, float x, float y)
    {
        return new Div
        {
            Class = "absolute flex flex-col pointer-events-none",
            Style = FormattableString.Invariant($"left: {BoardLeft(x)}; top: {y:0.##}px;"),
            Children =
            [
                new Div
                {
                    Class = "overflow-hidden rounded-[10px] border border-border-subtle shadow-resting",
                    Style = FormattableString.Invariant($"width: {w:0.##}px; height: {h:0.##}px;"),
                    Children =
                    [
                        new DrawingSurface(ctx => PaintLandscape(ctx, isLake))
                        {
                            // The parent photo frame owns the rounded clip.
                            ClipToBounds = false,
                            Width = w,
                            Height = h,
                            Class = "block",
                            Style = FormattableString.Invariant($"width: {w:0.##}px; height: {h:0.##}px;"),
                        },
                    ],
                },
                new UIText(caption)
                {
                    Class = "mt-1.5 text-xs text-secondary",
                },
            ],
        };
    }

    private static Node BuildPlacedItem(PlacedElement el)
    {
        if (el.Kind == "text")
        {
            return new UIText(el.Text ?? "Shortlist")
            {
                Class = "absolute text-xl font-medium text-foreground pointer-events-none whitespace-nowrap",
                Style = FormattableString.Invariant($"left: {el.X:0.##}px; top: {el.Y:0.##}px;"),
            };
        }
        if (el.Kind == "note")
        {
            return new Div
            {
                Class = "absolute rounded-[6px] bg-warning-subtle p-3 text-sm text-foreground shadow-resting pointer-events-none",
                Style = FormattableString.Invariant($"left: {el.X:0.##}px; top: {el.Y:0.##}px; width: 128px; height: 96px;"),
                Children = [new UIText("Pick the cover shot by Friday")],
            };
        }
        string shapeKind = el.Kind;
        return new DrawingSurface(ctx => PaintPlacedShape(ctx, shapeKind))
        {
            Width = 88f,
            Height = 60f,
            Class = "absolute block pointer-events-none",
            Style = FormattableString.Invariant($"left: {el.X:0.##}px; top: {el.Y:0.##}px; width: 88px; height: 60px;"),
        };
    }

    private static void PaintDotGrid(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        Color dot = new(tokens.Foreground.R, tokens.Foreground.G, tokens.Foreground.B, tokens.IsDark ? 20f / 255f : 23f / 255f);
        for (float y = 10f; y < r.Height; y += 22f)
        {
            for (float x = 10f; x < r.Width; x += 22f)
            {
                dc.FillEllipse(new Rect(x, y, 2f, 2f), dot);
            }
        }
    }

    private static void PaintPlacedShape(DrawingSurfacePaintContext ctx, string kind)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var dc = ctx.DrawingContext;
        var stroke = new Stroke(1.5f);
        switch (kind)
        {
            case "ellipse":
                dc.FillEllipse(new Rect(1f, 1f, 86f, 58f), tokens.AccentSubtle);
                dc.StrokePath(VectorPath.FromEllipse(new Rect(1f, 1f, 86f, 58f)), tokens.Accent, stroke);
                break;
            case "diamond":
            {
                var pb = new PathBuilder();
                pb.MoveTo(44f, 1f);
                pb.LineTo(87f, 30f);
                pb.LineTo(44f, 59f);
                pb.LineTo(1f, 30f);
                pb.Close();
                var p = pb.ToPath();
                dc.FillPath(p, tokens.AccentSubtle);
                dc.StrokePath(p, tokens.Accent, stroke);
                break;
            }
            case "hexagon":
            {
                var pb = new PathBuilder();
                pb.MoveTo(22f, 1f);
                pb.LineTo(66f, 1f);
                pb.LineTo(87f, 30f);
                pb.LineTo(66f, 59f);
                pb.LineTo(22f, 59f);
                pb.LineTo(1f, 30f);
                pb.Close();
                var p = pb.ToPath();
                dc.FillPath(p, tokens.AccentSubtle);
                dc.StrokePath(p, tokens.Accent, stroke);
                break;
            }
            default:
            {
                var rr = new RoundRect(new Rect(1f, 1f, 86f, 58f), 10f);
                dc.FillRoundRect(rr, tokens.AccentSubtle);
                dc.StrokeRoundRect(rr, tokens.Accent, stroke);
                break;
            }
        }
    }

    /// <summary>1:1 procedural port of <c>PhotosDemoArt.Scene(7)</c> ("Still lake") and <c>Scene(1)</c> ("Harbour dusk").</summary>
    private static void PaintLandscape(DrawingSurfacePaintContext ctx, bool isLake)
    {
        var dc = ctx.DrawingContext;
        float w = ctx.ContentBox.Width;
        float h = ctx.ContentBox.Height;
        if (w <= 0f || h <= 0f) return;

        int seed = isLake ? 7 : 1;
        Color skyTop = isLake ? Color.FromRgb(0xF2, 0xB7, 0xA6) : Color.FromRgb(0x2E, 0x3E, 0x6E);
        Color skyBot = isLake ? Color.FromRgb(0xF9, 0xDC, 0xC4) : Color.FromRgb(0xF0, 0x9A, 0x6B);
        Color sun = isLake ? Color.FromRgb(0xFF, 0xF1, 0xDD) : Color.FromRgb(0xFF, 0xD7, 0xA3);
        Color far = isLake ? Color.FromRgb(0xB9, 0x8C, 0x9A) : Color.FromRgb(0x5B, 0x5A, 0x86);
        Color mid = isLake ? Color.FromRgb(0x7F, 0x6A, 0x86) : Color.FromRgb(0x3F, 0x44, 0x70);
        Color near = isLake ? Color.FromRgb(0x4D, 0x4A, 0x6A) : Color.FromRgb(0x2A, 0x2F, 0x52);
        Color ground = isLake ? Color.FromRgb(0x3A, 0x3B, 0x5C) : Color.FromRgb(0x1E, 0x27, 0x46);
        float sunH = isLake ? 0.46f : 0.52f;

        float horizon = h * 0.62f;
        var skyBrush = new LinearGradientBrush(
            new Point(w * 0.5f, 0f),
            new Point(w * 0.5f, horizon + 2f),
            [new GradientStop(0f, skyTop), new GradientStop(1f, skyBot)]);
        dc.FillRect(new Rect(0f, 0f, w, horizon + 2f), new Paint(skyBrush));

        float sunR = MathF.Min(w, h) * 0.075f;
        var sunC = new Point(w * (0.28f + (float)Noise(seed, 7) * 0.44f), h * sunH);
        dc.FillCircle(sunC, sunR * 1.9f, new Color(sun.R, sun.G, sun.B, 0.28f));
        dc.FillCircle(sunC, sunR, sun);

        DrawRidge(dc, w, horizon, h * 0.26f, far, seed, 0, 9);
        DrawRidge(dc, w, horizon + h * 0.04f, h * 0.20f, mid, seed, 1, 7);

        Color deepGround = new(ground.R * 0.5f, ground.G * 0.5f, ground.B * 0.5f, 1f);
        var waterBrush = new LinearGradientBrush(
            new Point(w * 0.5f, horizon + h * 0.06f),
            new Point(w * 0.5f, h),
            [new GradientStop(0f, ground), new GradientStop(1f, deepGround)]);
        dc.FillRect(new Rect(0f, horizon + h * 0.06f, w, h), new Paint(waterBrush));

        Color glint = new(sun.R, sun.G, sun.B, 0.5f);
        for (int i = 0; i < 9; i++)
        {
            float y = horizon + h * (0.09f + i * 0.03f);
            float half = sunR * (0.9f - i * 0.07f);
            dc.FillRect(new Rect(sunC.X - half, y, half * 2f, h * 0.008f), glint);
        }
        DrawRidge(dc, w * 0.45f, horizon + h * 0.08f, h * 0.10f, near, seed, 2, 4);
    }

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    private static void DrawRidge(DrawingContext dc, float w, float baseY, float amp, Color color, int seed, int layer, int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(0f, baseY + amp);
        for (int i = 0; i <= peaks; i++)
        {
            float x = w * i / peaks;
            float y = baseY - amp * (0.25f + (float)Noise(seed * 7 + layer, i) * 0.75f) * (i % 2 == 0 ? 1f : 0.55f);
            pb.LineTo(x, y);
        }
        pb.LineTo(w, baseY + amp * 3f);
        pb.LineTo(0f, baseY + amp * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }
}

/// <summary>Official <c>Groups.axaml</c>: Drawing tools dock with Draw &amp; Shape expandable groups.</summary>
internal sealed partial class ToolDockGroupsDemoView : Component
{
    private static readonly IReadOnlyList<ToolDockItem> s_items =
    [
        new ToolDockItem { Value = "select", Label = "Select", Shortcut = "V", Glyph = ToolDockDemoIcons.Select },
        new ToolDockItem
        {
            Value = "draw",
            Label = "Draw",
            Members =
            [
                new ToolDockItem { Value = "pencil", Label = "Pencil", Shortcut = "P", Glyph = ArcIcons.Pencil },
                new ToolDockItem { Value = "pen", Label = "Pen", Glyph = ArcIcons.PenLine },
                new ToolDockItem { Value = "marker", Label = "Marker", Shortcut = "M", Glyph = ArcIcons.Highlighter },
            ],
        },
        new ToolDockItem
        {
            Value = "shape",
            Label = "Shape",
            Members =
            [
                new ToolDockItem { Value = "square", Label = "Square", Shortcut = "R", Glyph = ArcIcons.Square },
                new ToolDockItem { Value = "circle", Label = "Circle", Shortcut = "O", Glyph = ArcIcons.Circle },
                new ToolDockItem { Value = "star", Label = "Star", Glyph = ArcIcons.Star },
            ],
        },
        new ToolDockItem { Value = "eraser", Label = "Eraser", Shortcut = "E", Glyph = ArcIcons.Eraser },
    ];

    private readonly State<string> _selected = new("pencil");

    protected override Node Build()
    {
        string selected = _selected.Value;
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Style = "padding-top: 84px;",
            Children =
            [
                new ToolDock
                {
                    Label = "Drawing tools",
                    Items = s_items,
                    SelectedValue = selected,
                    OnSelect = item => _selected.Value = item.Value,
                },
                new UIText($"Tool: {selected}")
                {
                    Class = "text-sm text-secondary",
                },
            ],
        };
    }
}

/// <summary>Official <c>Badges.axaml</c>: Review dock wired to live NumberField steppers.</summary>
internal sealed partial class ToolDockBadgesDemoView : Component
{
    private readonly State<int> _comments = new(3);
    private readonly State<int> _mentions = new(1);
    private readonly State<string> _selected = new("comments");

    protected override Node Build()
    {
        int comments = _comments.Value;
        int mentions = _mentions.Value;

        IReadOnlyList<ToolDockItem> items =
        [
            new ToolDockItem { Value = "comments", Label = "Comments", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = comments },
            new ToolDockItem { Value = "mentions", Label = "Mentions", Glyph = ArcIcons.AtSign, Badge = mentions },
            new ToolDockItem { Value = "alerts", Label = "Alerts", Glyph = ArcIcons.Bell, Badge = 0 },
        ];

        return new Div
        {
            Class = "flex flex-col items-center gap-5",
            Style = "padding-top: 56px;",
            Children =
            [
                new ToolDock
                {
                    Label = "Review",
                    Items = items,
                    SelectedValue = _selected.Value,
                    OnSelect = item => _selected.Value = item.Value,
                },
                new Div
                {
                    Class = "flex items-center justify-center gap-4",
                    Children =
                    [
                        BuildStepper("Comments", comments, v => _comments.Value = v),
                        BuildStepper("Mentions", mentions, v => _mentions.Value = v),
                    ],
                },
            ],
        };
    }

    private static Node BuildStepper(string label, int value, Action<int> onChange) => new Div
    {
        Class = "flex flex-col gap-1.5",
        Style = "width: 140px;",
        Children =
        [
            new UIText(label) { Class = "text-xs text-secondary" },
            new ArcNumberField
            {
                Value = value,
                Min = 0,
                Max = 120,
                Step = 1,
                Size = ControlSize.Small,
                ValueChanged = v => onChange((int)Math.Round(v)),
            },
        ],
    };
}

/// <summary>Official <c>Reorder.axaml</c> / <c>Reorder.axaml.cs</c>: Formatting dock with drag &amp; Alt+Arrow reorder.</summary>
internal sealed partial class ToolDockReorderDemoView : Component
{
    private readonly List<ToolDockItem> _items =
    [
        new ToolDockItem { Value = "bold", Label = "Bold", Shortcut = "B", Glyph = ArcIcons.Bold },
        new ToolDockItem { Value = "italic", Label = "Italic", Shortcut = "I", Glyph = ArcIcons.Italic },
        new ToolDockItem { Value = "underline", Label = "Underline", Shortcut = "U", Glyph = ArcIcons.Underline },
        new ToolDockItem { Value = "strike", Label = "Strikethrough", Glyph = ArcIcons.Strikethrough },
        new ToolDockItem { Value = "code", Label = "Code", Glyph = ArcIcons.Code },
        new ToolDockItem { Value = "link", Label = "Link", Shortcut = "K", Glyph = ArcIcons.Link },
    ];

    private readonly State<string> _selected = new("bold");
    private readonly State<string> _orderText = new("Order: Bold, Italic, Underline, Strikethrough, Code, Link");

    private void OnReordered(int from, int to)
    {
        if ((uint)from < (uint)_items.Count && (uint)to < (uint)_items.Count && from != to)
        {
            (_items[from], _items[to]) = (_items[to], _items[from]);
        }
        var labels = new string[_items.Count];
        for (int i = 0; i < _items.Count; i++) labels[i] = _items[i].Label;
        _orderText.Value = "Order: " + string.Join(", ", labels);
    }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-4",
            Style = "padding-top: 56px;",
            Children =
            [
                new ToolDock
                {
                    Label = "Formatting",
                    CanReorder = true,
                    Items = _items,
                    SelectedValue = _selected.Value,
                    OnSelect = item => _selected.Value = item.Value,
                    OnReorder = OnReordered,
                },
                new UIText(_orderText.Value)
                {
                    Class = "text-sm text-secondary text-center",
                },
            ],
        };
    }
}

/// <summary>Vertical orientation + Reduced / Off motion comparison showcase.</summary>
internal sealed partial class ToolDockOrientationMotionDemoView : Component
{
    private static readonly IReadOnlyList<ToolDockItem> s_verticalItems =
    [
        new ToolDockItem { Value = "select", Label = "Select", Shortcut = "V", Glyph = ToolDockDemoIcons.Select },
        new ToolDockItem
        {
            Value = "shapes",
            Label = "Shapes",
            Members =
            [
                new ToolDockItem { Value = "rectangle", Label = "Rectangle", Shortcut = "R", Glyph = ArcIcons.Square },
                new ToolDockItem { Value = "ellipse", Label = "Ellipse", Shortcut = "O", Glyph = ArcIcons.Circle },
                new ToolDockItem { Value = "diamond", Label = "Diamond", Glyph = ToolDockDemoIcons.Diamond },
            ],
        },
        new ToolDockItem { Value = "text", Label = "Text", Shortcut = "T", Glyph = ArcIcons.Type },
        new ToolDockItem { Value = "comment", Label = "Comment", Shortcut = "C", Glyph = ArcIcons.MessageCircle, Badge = 4 },
    ];

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-12 py-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col items-center gap-3",
                    Style = "padding-right: 120px;",
                    Children =
                    [
                        new ToolDock
                        {
                            Label = "Vertical canvas tools",
                            Orientation = ToolDockOrientation.Vertical,
                            CanReorder = true,
                            Items = s_verticalItems,
                        },
                        new UIText("Vertical orientation") { Class = "text-xs text-secondary" },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col items-center gap-8",
                    Style = "padding-top: 48px;",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2",
                            Children =
                            [
                                new ToolDock
                                {
                                    Label = "Reduced motion tools",
                                    MotionLevel = ArcMotionLevel.Reduced,
                                },
                                new UIText("Reduced motion") { Class = "text-xs text-secondary" },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-center gap-2",
                            Children =
                            [
                                new ToolDock
                                {
                                    Label = "No motion tools",
                                    MotionLevel = ArcMotionLevel.Off,
                                },
                                new UIText("Motion off") { Class = "text-xs text-secondary" },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
