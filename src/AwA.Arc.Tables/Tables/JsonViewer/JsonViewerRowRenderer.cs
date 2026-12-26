using System;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Renders a single realized <see cref="JsonViewerRowModel"/> row with fixed <c>RowSlotHeight</c>,
/// crisp 1px vertical indent guide hairlines (with active-branch highlight), flush-left rotating chevron toggle,
/// OKLCH syntax-colored keys/primitives, collapsed summary previews, search mark highlights,
/// and hover Copy-Value / Copy-Path actions with Copy → Check confirmation.
/// Mirrors <c>TKCode.Arc/Tables/JsonViewer/JsonViewerRow.cs</c>.
/// </summary>
internal static class JsonViewerRowRenderer
{
    public static Div BuildRow(
        JsonViewerRowModel row,
        int visibleIndex,
        bool isActive,
        bool isHovered,
        bool isMatch,
        bool isCurrentMatch,
        string? searchNeedle,
        bool showGuides,
        string? activeBranchId,
        bool isCopyable,
        bool valueCopied,
        bool pathCopied,
        int pageSize,
        JsonViewerPalette palette,
        ArcMotionLevel motionLevel,
        Action<string, bool> onSetExpanded,
        Action<string> onRowSelect,
        Action<string, JsonViewerCopyKind> onCopy,
        Action<JsonViewerNode> onShowMore,
        Action<KeyEvent, int> onRowKeyDown,
        bool isExiting = false,
        Ref<Element>? rowRef = null,
        Ref<Element>? actionsRef = null,
        Action<string, Ref<Element>>? onRegisterGuideRef = null)
    {
        string rowId = row.Id;
        int depth = row.Depth;
        double indentPx = 6.0 + depth * palette.IndentWidth;

        // Vertical indent guide hairlines (depth 0..depth-1)
        int guideCount = showGuides ? Math.Min(depth, row.AncestorBranchIds.Length) : 0;
        var rowChildren = new NodeList(guideCount + 3);

        for (int level = 0; level < guideCount; level++)
        {
            bool isActiveGuide = activeBranchId is not null
                && string.Equals(row.AncestorBranchIds[level], activeBranchId, StringComparison.Ordinal);
            double guideX = Math.Round(6.0 + level * palette.IndentWidth + 9.0);
            Ref<Element>? guideRef = null;
            if (!isExiting && onRegisterGuideRef is not null)
            {
                guideRef = new Ref<Element>();
                onRegisterGuideRef(row.AncestorBranchIds[level], guideRef);
            }
            var guide = new Div
            {
                Ref = guideRef,
                Class = "pointer-events-none absolute top-0 bottom-0",
                Style = string.Format(
                    CultureInfo.InvariantCulture,
                    "left: {0:0}px; width: 1px; background-color: {1};",
                    guideX,
                    isActiveGuide ? palette.GuideActiveColorCss : palette.GuideColorCss),
            };
            guide.Attributes["data-slot"] = "arc-json-viewer-guide";
            guide.Attributes["data-guide-active"] = isActiveGuide ? "true" : "false";
            guide.Attributes["aria-hidden"] = "true";
            rowChildren.Add(guide);
        }

        // Main row content (either "Show N more" pagination button, branch toggle button, or primitive leaf)
        if (row.Node is not { } node)
        {
            // "Show N more" row
            int step = pageSize > 0 ? Math.Min(pageSize, row.Hidden) : row.Hidden;
            var owner = row.Owner;
            var moreBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex items-center justify-start gap-2 rounded-control px-2 py-0.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    "hover:bg-surface-muted"),
                Style = string.Format(CultureInfo.InvariantCulture, "margin-left: {0:0}px;", indentPx + 14.0),
                OnClick = e =>
                {
                    e.StopPropagation();
                    if (owner is not null)
                    {
                        onShowMore(owner);
                    }
                },
                Children =
                [
                    new UIText(string.Create(CultureInfo.InvariantCulture, $"Show {step} more"))
                    {
                        Class = "font-sans font-medium text-foreground",
                        Style = string.Format(CultureInfo.InvariantCulture, "font-size: {0:0}px;", palette.TreeFontSize),
                    },
                    new UIText(string.Create(CultureInfo.InvariantCulture, $"{row.Hidden} hidden"))
                    {
                        Class = "font-sans text-muted",
                        Style = string.Format(CultureInfo.InvariantCulture, "font-size: {0:0}px;", palette.SmallFontSize),
                    },
                ],
            };
            moreBtn.Attributes["type"] = "button";
            moreBtn.Attributes["tabindex"] = "-1";
            moreBtn.Attributes["data-slot"] = "arc-json-viewer-more";
            rowChildren.Add(moreBtn);
        }
        else if (node.IsBranch)
        {
            bool isObject = node.Type == JsonViewerValueType.Object;
            int count = node.Count;
            bool expanded = row.IsOpen;
            string openToken = isObject ? "{" : "[";

            var headerChildren = new NodeList(6);
            string chevronStyle = motionLevel == ArcMotionLevel.Full
                ? FormattableString.Invariant($"transform: rotate({(expanded ? 90 : 0)}deg); transition: transform 467ms var(--ease-arc-snappy);")
                : FormattableString.Invariant($"transform: rotate({(expanded ? 90 : 0)}deg);");
            var chevronSvg = ArcParts.Glyph(ArcIcons.ChevronRight, "size-3.5 text-muted shrink-0 pointer-events-none");
            chevronSvg.Style = chevronStyle;
            headerChildren.Add(chevronSvg);

            AppendKeyOrIndex(headerChildren, node, isMatch, isCurrentMatch, searchNeedle, palette);

            if (expanded && count > 0)
            {
                headerChildren.Add(new UIText(openToken)
                {
                    Style = "color: " + palette.PunctuationColorCss + ";",
                });
                headerChildren.Add(new UIText(JsonViewerPaths.CountLabel(node.Type, count))
                {
                    Class = "font-sans text-muted ml-1.5 shrink-0",
                    Style = string.Format(CultureInfo.InvariantCulture, "font-size: {0:0}px;", palette.SmallFontSize),
                });
            }
            else
            {
                var summaryNode = new UIText(JsonViewerPaths.CollapsedSummary(node.Type, count))
                {
                    Class = "text-muted shrink-0",
                };
                summaryNode.Attributes["data-slot"] = "arc-json-viewer-preview";
                headerChildren.Add(summaryNode);
            }

            bool nextState = !expanded;
            var toggleBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex min-w-0 items-center justify-start gap-1 rounded px-1 py-0.5 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors"),
                Style = string.Format(CultureInfo.InvariantCulture, "margin-left: {0:0}px;", indentPx),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onRowSelect(rowId);
                    onSetExpanded(rowId, nextState);
                },
                Children = headerChildren,
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["tabindex"] = "-1";
            toggleBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";
            toggleBtn.Attributes["data-slot"] = "arc-json-viewer-toggle";
            rowChildren.Add(toggleBtn);
        }
        else
        {
            // Primitive leaf row
            var leafChildren = new NodeList(5);
            AppendKeyOrIndex(leafChildren, node, isMatch, isCurrentMatch, searchNeedle, palette);
            leafChildren.Add(BuildPrimitiveValueNode(node, isMatch, isCurrentMatch, searchNeedle, palette));

            rowChildren.Add(new Div
            {
                Class = "inline-flex min-w-0 flex-1 items-baseline gap-0.5 overflow-hidden",
                Style = string.Format(CultureInfo.InvariantCulture, "padding-left: {0:0}px;", indentPx + 18.0),
                Children = leafChildren,
            });
        }

        // Hover / active copy actions (Copy value + Copy path)
        if (isCopyable && row.Node is not null)
        {
            bool showActions = isHovered || isActive || valueCopied || pathCopied;
            var copyValBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-6 items-center justify-center rounded-md cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    valueCopied
                        ? "bg-success-subtle text-success"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onCopy(rowId, JsonViewerCopyKind.Value);
                },
                Children =
                [
                    ArcParts.Glyph(valueCopied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5 pointer-events-none"),
                ],
            };
            copyValBtn.Attributes["type"] = "button";
            copyValBtn.Attributes["tabindex"] = "-1";
            copyValBtn.Attributes["title"] = valueCopied ? "Copied value" : "Copy value";
            copyValBtn.Attributes["aria-label"] = valueCopied ? "Copied value" : "Copy value";
            copyValBtn.Attributes["data-slot"] = "arc-json-viewer-copy-value";
            copyValBtn.Attributes["data-copied"] = valueCopied ? "true" : "false";

            var copyPathBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-6 items-center justify-center rounded-md cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                    pathCopied
                        ? "bg-success-subtle text-success"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    onCopy(rowId, JsonViewerCopyKind.Path);
                },
                Children =
                [
                    ArcParts.Glyph(pathCopied ? ArcIcons.Check : ArcIcons.Link2, "size-3.5 pointer-events-none"),
                ],
            };
            copyPathBtn.Attributes["type"] = "button";
            copyPathBtn.Attributes["tabindex"] = "-1";
            copyPathBtn.Attributes["title"] = pathCopied ? "Copied path" : "Copy path";
            copyPathBtn.Attributes["aria-label"] = pathCopied ? "Copied path" : "Copy path";
            copyPathBtn.Attributes["data-slot"] = "arc-json-viewer-copy-path";
            copyPathBtn.Attributes["data-copied"] = pathCopied ? "true" : "false";

            var actionsHost = new Div
            {
                Ref = actionsRef,
                Class = ArcParts.Cn(
                    "ml-auto flex shrink-0 items-center gap-0.5 pr-1.5",
                    motionLevel == ArcMotionLevel.Off ? null : "transition-opacity duration-150",
                    showActions ? "opacity-100" : "opacity-0 pointer-events-none"),
                Children = [copyValBtn, copyPathBtn],
            };
            actionsHost.Attributes["data-slot"] = "arc-json-viewer-row-actions";
            rowChildren.Add(actionsHost);
        }

        string? rowBgCss = isActive
            ? palette.ActiveRowFillCss
            : isHovered
                ? palette.RowHoverFillCss
                : null;

        string rowStyle = string.Format(
            CultureInfo.InvariantCulture,
            "height: {0:0}px; min-height: {0:0}px; font-size: {1:0}px;{2}",
            palette.RowSlotHeight,
            palette.TreeFontSize,
            rowBgCss is not null ? " background-color: " + rowBgCss + ";" : "");

        var rowDiv = new Div
        {
            Key = rowId,
            Ref = rowRef,
            TabIndex = (!isExiting && isActive) ? 0 : -1,
            Class = ArcParts.Cn(
                "relative flex w-full items-center rounded-lg pr-1 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring select-none",
                motionLevel == ArcMotionLevel.Off ? null : "transition-colors",
                isExiting ? "pointer-events-none" : null),
            Style = rowStyle,
            OnClick = isExiting ? null : _ => onRowSelect(rowId),
            OnKeyDown = isExiting ? null : e => onRowKeyDown(e, visibleIndex),
            Children = rowChildren,
        };

        rowDiv.Attributes["role"] = isExiting ? "presentation" : "treeitem";
        if (isExiting)
        {
            rowDiv.Attributes["aria-hidden"] = "true";
            rowDiv.Attributes["data-slot"] = "arc-json-viewer-row-exiting";
            return rowDiv;
        }
        rowDiv.Attributes["aria-level"] = (depth + 1).ToString(CultureInfo.InvariantCulture);
        rowDiv.Attributes["aria-posinset"] = row.Position.ToString(CultureInfo.InvariantCulture);
        rowDiv.Attributes["aria-setsize"] = row.SetSize.ToString(CultureInfo.InvariantCulture);
        rowDiv.Attributes["aria-selected"] = isActive ? "true" : "false";
        if (row.Node is { IsBranch: true })
        {
            rowDiv.Attributes["aria-expanded"] = row.IsOpen ? "true" : "false";
        }
        rowDiv.Attributes["data-slot"] = "arc-json-viewer-row";
        rowDiv.Attributes["data-path"] = rowId;
        rowDiv.Attributes["data-depth"] = depth.ToString(CultureInfo.InvariantCulture);
        rowDiv.Attributes["data-active"] = isActive ? "true" : "false";
        if (row.Node is { } n)
        {
            rowDiv.Attributes["data-type"] = JsonViewerPaths.TypeName(n.Type);
            if (n.IsBranch)
            {
                rowDiv.Attributes["data-open"] = row.IsOpen ? "true" : "false";
            }
        }
        else
        {
            rowDiv.Attributes["data-type"] = "more";
        }
        if (isMatch)
        {
            rowDiv.Attributes["data-match"] = "true";
        }
        if (isCurrentMatch)
        {
            rowDiv.Attributes["data-current-match"] = "true";
        }

        return rowDiv;
    }

    private static void AppendKeyOrIndex(
        NodeList target,
        JsonViewerNode node,
        bool isMatch,
        bool isCurrentMatch,
        string? searchNeedle,
        JsonViewerPalette palette)
    {
        if (node.Key is not null)
        {
            string quotedKey = "\"" + node.Key + "\"";
            if (isMatch && !string.IsNullOrEmpty(searchNeedle) && node.Key.Contains(searchNeedle, StringComparison.OrdinalIgnoreCase))
            {
                target.Add(BuildHighlightedSpan(quotedKey, searchNeedle, isCurrentMatch, palette, "font-medium shrink-0", palette.KeyColorCss));
            }
            else
            {
                target.Add(new UIText(quotedKey)
                {
                    Class = "font-medium shrink-0",
                    Style = "color: " + palette.KeyColorCss + ";",
                });
            }

            target.Add(new UIText(":")
            {
                Class = "mr-1 shrink-0",
                Style = "color: " + palette.PunctuationColorCss + ";",
            });
        }
        else if (node.Index >= 0)
        {
            target.Add(new UIText(string.Create(CultureInfo.InvariantCulture, $"[{node.Index}]"))
            {
                Class = "tabular-nums shrink-0",
                Style = "color: " + palette.IndexColorCss + ";",
            });
            target.Add(new UIText(":")
            {
                Class = "mr-1 shrink-0",
                Style = "color: " + palette.PunctuationColorCss + ";",
            });
        }
    }

    private static Node BuildPrimitiveValueNode(
        JsonViewerNode node,
        bool isMatch,
        bool isCurrentMatch,
        string? searchNeedle,
        JsonViewerPalette palette)
    {
        string raw = node.PrimitiveText;
        string display = node.Type == JsonViewerValueType.String ? "\"" + raw + "\"" : raw;
        string colorCss = node.Type switch
        {
            JsonViewerValueType.String => palette.StringColorCss,
            JsonViewerValueType.Number => palette.NumberColorCss,
            JsonViewerValueType.Boolean => palette.BooleanColorCss,
            _ => palette.NullColorCss,
        };

        string extraClass = node.Type switch
        {
            JsonViewerValueType.String => "truncate",
            JsonViewerValueType.Number => "tabular-nums truncate",
            JsonViewerValueType.Boolean => "font-medium truncate",
            JsonViewerValueType.Null => "italic truncate",
            _ => "truncate",
        };

        if (isMatch && !string.IsNullOrEmpty(searchNeedle) && raw.Contains(searchNeedle, StringComparison.OrdinalIgnoreCase))
        {
            return BuildHighlightedSpan(display, searchNeedle, isCurrentMatch, palette, extraClass, colorCss);
        }

        var textNode = new UIText(display)
        {
            Class = extraClass,
            Style = "color: " + colorCss + ";",
        };
        textNode.Attributes["data-slot"] = "arc-json-viewer-value";
        textNode.Attributes["data-value-type"] = JsonViewerPaths.TypeName(node.Type);
        return textNode;
    }

    private static Span BuildHighlightedSpan(
        string text,
        string needle,
        bool isCurrentMatch,
        JsonViewerPalette palette,
        string extraClass,
        string colorCss)
    {
        var parts = new NodeList(5);
        int cursor = 0;
        string markBg = isCurrentMatch ? palette.MarkCurrentFillCss : palette.MarkFillCss;

        while (cursor < text.Length)
        {
            int idx = text.IndexOf(needle, cursor, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
            {
                parts.Add(new TextNode(text.Substring(cursor)));
                break;
            }
            if (idx > cursor)
            {
                parts.Add(new TextNode(text.Substring(cursor, idx - cursor)));
            }
            var mark = new Span
            {
                Style = string.Concat("background-color: ", markBg, "; border-radius: 3px; padding: 0 1px;"),
                Children = { new TextNode(text.Substring(idx, needle.Length)) },
            };
            mark.Attributes["data-slot"] = "arc-json-viewer-mark";
            parts.Add(mark);
            cursor = idx + needle.Length;
        }

        var container = new Span
        {
            Class = extraClass,
            Style = "color: " + colorCss + ";",
            Children = parts,
        };
        container.Attributes["data-slot"] = "arc-json-viewer-value";
        return container;
    }
}
