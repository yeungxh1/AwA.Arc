using System;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc copy button: copies <see cref="Text"/> to the clipboard with in-place P15 <see cref="ArcStrokeDraw"/> check,
/// P2 Pop icon swap, P4 <see cref="TextMorph"/> label morph, and reserved max-label width so layout never shifts.
/// </summary>
public sealed partial class CopyButton : Component
{
    private State<bool> _copied => field ??= new(false);
    private IDisposable? _timer;

    public string Text { get; set; } = "";
    public string? Label { get; set; }
    public string? CopiedLabel { get; set; }
    /// <summary>
    /// Explicitly controls icon-only rendering. When <c>null</c> (default), renders icon-only if both
    /// <see cref="Label"/> and <see cref="CopiedLabel"/> are null or empty; when <c>true</c>, omits the
    /// text label even if <see cref="Label"/>/<see cref="CopiedLabel"/> are provided (using them for <c>aria-label</c>);
    /// when <c>false</c>, renders a visible label using localized defaults (<c>arc.Common.Copy</c> / <c>arc.Common.Copied</c>).
    /// </summary>
    public bool? IconOnly { get; set; }
    public int ResetDelayMs { get; set; } = 1900;
    public ButtonVariant Variant { get; set; } = ButtonVariant.Secondary;
    public ControlSize Size { get; set; } = ControlSize.Small;
    public bool Disabled { get; set; }
    public Action<string>? OnCopy { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        bool copied = _copied.Value;
        bool iconOnly = IconOnly ?? (string.IsNullOrEmpty(Label) && string.IsNullOrEmpty(CopiedLabel));
        string defaultCopy = ArcLocalization.Text(this, "arc.Common.Copy", "Copy");
        string defaultCopied = ArcLocalization.Text(this, "arc.Common.Copied", "Copied");

        float checkSize = Size switch
        {
            ControlSize.Large => 18f,
            _ => 15f,
        };

        string iconBoxClass = Size switch
        {
            ControlSize.Large => "size-5 shrink-0",
            _ => "size-4 shrink-0",
        };

        Node glyphNode = copied
            ? new ArcStrokeDraw
            {
                Key = "copied-check",
                PathData = "M20 6 9 17l-5-5",
                Size = checkSize,
                StrokeWidth = 2.0f,
                StrokeColor = Variant == ButtonVariant.Primary ? tokens.Background : tokens.Success,
                Spring = ArcSpring.Snappy,
            }
            : ArcParts.Glyph(ArcIcons.Copy, iconBoxClass + " pointer-events-none");

        var iconSwap = new ArcBlurSwap
        {
            ContentKey = copied ? "copied" : "idle",
            Mode = ArcSwapMode.Pop,
            Class = iconBoxClass,
            Content = glyphNode,
        };

        var children = new NodeList { iconSwap };

        if (!iconOnly)
        {
            string idleText = !string.IsNullOrEmpty(Label) ? Label : defaultCopy;
            string copiedText = !string.IsNullOrEmpty(CopiedLabel) ? CopiedLabel : defaultCopied;
            string visibleLabel = copied ? copiedText : idleText;

            // Reserve widest state via stacked CSS grid sizers so Copy <-> Copied never shifts neighboring layout
            var idleSizer = new Span(idleText)
            {
                Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
            };
            idleSizer.Attributes["aria-hidden"] = "true";

            var copiedSizer = new Span(copiedText)
            {
                Class = "col-start-1 row-start-1 invisible select-none pointer-events-none whitespace-nowrap",
            };
            copiedSizer.Attributes["aria-hidden"] = "true";

            var liveLabel = new Span
            {
                Class = "col-start-1 row-start-1 inline-flex items-center justify-start whitespace-nowrap",
                Children =
                [
                    new TextMorph
                    {
                        Text = visibleLabel,
                        Matching = TextMorphMatching.PrefixSuffix,
                    },
                ],
            };

            var labelCell = new Span
            {
                Class = "inline-grid items-center text-left",
                Children = [idleSizer, copiedSizer, liveLabel],
            };
            labelCell.Attributes["data-slot"] = "arc-copy-label";
            children.Add(labelCell);
        }

        string? sizeSquareClass = iconOnly ? Size switch
        {
            ControlSize.Small => "w-[var(--arc-control-sm)] px-0",
            ControlSize.Large => "w-[var(--arc-control-lg)] px-0",
            _ => "w-[var(--arc-control-md)] px-0",
        } : null;

        string? outlineHoverClass = Variant == ButtonVariant.Secondary
            ? "hover:border-border-strong"
            : null;

        var attrs = new AttributeDictionary(Rest);
        attrs["data-copied"] = copied ? "true" : "false";
        attrs["data-press-spring"] = "css";
        attrs["aria-label"] ??= copied
            ? (!string.IsNullOrEmpty(CopiedLabel) ? CopiedLabel : defaultCopied)
            : (!string.IsNullOrEmpty(Label) ? Label : defaultCopy);

        return new Button
        {
            Variant = Variant,
            Size = Size,
            Disabled = Disabled,
            Ref = Ref,
            Class = ArcParts.Cn(sizeSquareClass, outlineHoverClass, Class),
            OnClick = HandleClick,
            Children = children,
            Rest = attrs,
        };
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void HandleClick(PointerEvent e)
    {
        if (Disabled || e.DefaultPrevented)
        {
            return;
        }

        string value = Text ?? "";
        if (Root?.Input.Clipboard is { } clipboard)
        {
            _ = clipboard.SetTextAsync(value);
        }

        OnCopy?.Invoke(value);
        _copied.Value = true;

        _timer?.Dispose();
        _timer = null;

        if (Root?.Clock is { } clock)
        {
            int delay = Math.Max(100, ResetDelayMs);
            _timer = clock.Schedule(TimeSpan.FromMilliseconds(delay), () =>
            {
                _timer = null;
                if (IsMounted) _copied.Value = false;
            });
        }
    }
}
