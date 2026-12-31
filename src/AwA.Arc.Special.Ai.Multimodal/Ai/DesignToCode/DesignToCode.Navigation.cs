using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special.Ai;

public sealed partial class DesignToCode
{
    private readonly State<int> _tagVersion = new(0);

    private void RefreshTagButtons()
    {
        if (IsMounted) _tagVersion.Value = unchecked(_tagVersion.Peek() + 1);
    }

    // Only the focus targets change when a region appears. Scan and fade frames stay on the canvas.
    private sealed partial class RegionButtons : Component
    {
        public required DesignToCode Owner { get; init; }

        protected override Node Build()
        {
            _ = Owner._tagVersion.Value;
            var nodes = new NodeList();
            var layer = new Div { Class = "absolute inset-0 pointer-events-none", Children = nodes };
            var canvas = Owner._canvasEngine;
            if (Root?.TextEngine is not { } engine || canvas.ShotRect.Width <= 0) return layer;

            var stops = new List<Ref<Element>>(canvas.Views.Count);
            var tokens = ArcThemeManager.PeekTokens();
            foreach (var view in canvas.Views)
            {
                var region = view.Region;
                if (!view.IsRevealed || string.IsNullOrEmpty(region.Label)) continue;
                var rect = canvas.MeasureTag(region, engine, tokens);
                int index = stops.Count;
                var reference = new Ref<Element>();
                stops.Add(reference);
                var button = new UIButton
                {
                    Key = region.Id,
                    Ref = reference,
                    AriaLabel = Owner.EffectiveLabels.RegionTag(region.Label),
                    Class = "absolute cursor-pointer rounded-[6px] border-0 bg-transparent p-0 pointer-events-auto",
                    Style = FormattableString.Invariant($"left:{rect.X}px;top:{rect.Y}px;width:{rect.Width}px;height:{rect.Height}px;"),
                    OnPointerEnter = _ => { Owner._canvasHover = region.Id; Owner.UpdateHighlight(); },
                    OnPointerLeave = Owner.HandleCanvasPointerLeave,
                    OnFocus = _ => Owner.InvokeRegion(region.Id),
                    OnBlur = _ =>
                    {
                        if (Owner._focusRegion == region.Id)
                        {
                            Owner._focusRegion = null;
                            Owner.UpdateHighlight();
                        }
                    },
                    OnClick = _ => Owner.InvokeRegion(region.Id),
                    OnKeyDown = e =>
                    {
                        int target = AiTabStop.Move(e, index, stops.Count);
                        if (target >= 0) stops[target].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                    },
                };
                button.Attributes["type"] = "button";
                button.Attributes["data-slot"] = "arc-design-to-code-region";
                button.Attributes["data-region"] = region.Id;
                nodes.Add(button);
            }
            return layer;
        }
    }

    private Node ViewTab(DesignToCodeView view, string label)
    {
        bool code = view == DesignToCodeView.Code;
        var stop = code ? _codeTabRef : _previewTabRef;
        return stop.Render(code ? "code" : "preview", _view == view, active =>
        {
            var tokens = ArcThemeManager.PeekTokens();
            var button = new UIButton(label)
            {
                Class = "h-6 cursor-pointer rounded-full border-0 px-2 text-xs font-medium transition-colors",
                Style = active
                    ? $"background-color:{ArcSpecialAiParts.CssColor(tokens.Surface)};color:{ArcSpecialAiParts.CssColor(tokens.Foreground)};"
                    : $"background-color:transparent;color:{ArcSpecialAiParts.CssColor(tokens.TextMuted)};",
                OnClick = _ =>
                {
                    StopAutoPlay();
                    SetViewCore(view, animate: true);
                },
                OnKeyDown = e =>
                {
                    int target = AiTabStop.Move(e, code ? 0 : 1, 2);
                    if (target < 0) return;
                    StopAutoPlay();
                    SetViewCore(target == 0 ? DesignToCodeView.Code : DesignToCodeView.Preview, animate: true);
                    var chosen = target == 0 ? _codeTabRef : _previewTabRef;
                    chosen.Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                },
            };
            button.Attributes["type"] = "button";
            button.Attributes["role"] = "tab";
            button.Attributes["aria-selected"] = active ? "true" : "false";
            button.Attributes["data-state"] = active ? "active" : "inactive";
            button.Attributes["data-slot"] = code ? "arc-design-to-code-view-code" : "arc-design-to-code-view-preview";
            return button;
        });
    }

    private void HandleCodeKeyDown(KeyEvent e)
    {
        float distance = e.Key switch
        {
            "ArrowDown" => DesignToCodeToken.CodeLineHeight,
            "ArrowUp" => -DesignToCodeToken.CodeLineHeight,
            "Home" => -_codeEngine.ContentHeight,
            "End" => _codeEngine.ContentHeight,
            "PageUp" => -_codeEngine.ViewportHeight,
            "PageDown" => _codeEngine.ViewportHeight,
            _ => 0,
        };
        if (distance == 0 || !_codeEngine.ScrollBy(distance)) return;
        StopAutoPlay();
        InvalidateCodeSurface();
        e.PreventDefault();
        e.StopPropagation();
    }
}
