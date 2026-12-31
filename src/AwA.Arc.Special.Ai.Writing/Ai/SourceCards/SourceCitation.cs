using System;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// An inline <c>[n]</c> citation pill for AI answer text (1:1 port of official <c>TKCode.Arc.SourceCitation</c>),
/// styled like the number chip on each card of a <see cref="SourceCards"/>.
/// <para>
/// Inside a <see cref="SourceCards"/> answer (<see cref="SourceCards.Content"/> or simulated answer), it automatically
/// connects via component context, names its source for screen readers (<c>"Source 2: Request: text() method, webref.dev"</c>),
/// turns accent while its card is highlighted, highlights its card on hover (when <see cref="HoverHighlight"/> is true),
/// and pressing it highlights the card for 2.6s (opening the stack when the card is inside it). Its transparent hit area
/// reaches 4px horizontally and 6px vertically past the 16px chip without pushing surrounding text apart.
/// Outside a <see cref="SourceCards"/>, it behaves as a plain interactive citation button.
/// </para>
/// </summary>
public sealed partial class SourceCitation : Component
{
    private readonly Ref<Element> _buttonRef = new();
    private readonly Ref<Element> _chipRef = new();
    private readonly Ref<Element> _textRef = new();

    private SourceCards? _owner;
    private bool _highlighted;
    private bool _hovered;
    private SourceCardsLabels EffectiveLabels =>
        SourceCardsLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private string _accessibleName = SourceCardsLabels.Default.CitationName(1, null, null);
    private int _number = 1;
    private int _buildCount;

    /// <summary>The 1-based number of the source it cites.</summary>
    public int Number
    {
        get => _number;
        set
        {
            if (_number == value) return;
            _number = value;
            if (_owner is null)
            {
                SetAccessibleName(EffectiveLabels.CitationName(value, null, null));
            }
            else
            {
                _owner.SyncCitation(this);
            }
            if (IsMounted)
            {
                Invalidate();
            }
        }
    }

    /// <summary>The number as the chip shows it.</summary>
    public string NumberText => SourceCardsFormat.Number(_number);

    /// <summary>Optional click callback invoked before the owning <see cref="SourceCards"/> highlights the card.</summary>
    public Action<int>? OnClick { get; set; }

    /// <summary>When <c>true</c> (default), hovering the citation highlights its linked card while the pointer rests on it.</summary>
    public bool HoverHighlight { get; set; } = true;

    /// <summary>Optional extra CSS classes on the outer button.</summary>
    public string? Class { get; set; }

    /// <summary>Unmatched HTML/ARIA attributes forwarded to the citation button.</summary>
    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Optional callback invoked after mount with this component instance.</summary>
    public Action<SourceCitation>? OnReady { get; set; }

    /// <summary>The owning <see cref="SourceCards"/> when placed inside its answer, or <c>null</c> standalone.</summary>
    internal SourceCards? Owner => _owner;

    /// <summary>Whether its card is highlighted now.</summary>
    internal bool IsHighlighted => _highlighted;

    /// <summary>Accessible name synced by <see cref="Owner"/> or default fallback.</summary>
    internal string AccessibleName => _accessibleName;

    /// <summary>Total number of <see cref="Build"/> invocations (for 0-rebuild verification).</summary>
    internal int BuildCount => _buildCount;

    protected override void OnMount()
    {
        base.OnMount();
        if (TryUse<SourceCards>(out var owner))
        {
            _owner = owner;
            _owner.RegisterCitation(this);
        }
        else
        {
            _owner = null;
            SetAccessibleName(EffectiveLabels.CitationName(_number, null, null));
        }
        SyncVisualImperative();
        OnReady?.Invoke(this);
    }

    protected override void OnUnmount()
    {
        if (_hovered && HoverHighlight && _owner is not null)
        {
            _owner.OnCitationHoverEnded(this);
        }
        _hovered = false;
        _owner?.UnregisterCitation(this);
        _owner = null;
        _highlighted = false;
        base.OnUnmount();
    }

    protected override Node Build()
    {
        _buildCount++;
        _ = SourceCardsLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        if (_owner is null && TryUse<SourceCards>(out var owner))
        {
            _owner = owner;
        }

        string initialName = _owner is not null
            ? _owner.ComputeCitationName(_number)
            : EffectiveLabels.CitationName(_number, null, null);
        _accessibleName = initialName;

        var label = new UIText(NumberText)
        {
            Ref = _textRef,
            Class = IsWebhookExample
                ? "text-xs font-medium leading-none tabular-nums select-none pointer-events-none"
                : "text-[11px] font-medium leading-none tabular-nums select-none pointer-events-none",
            Style = BuildTextStyle(),
        };

        var chip = new Span
        {
            Ref = _chipRef,
            Class = IsWebhookExample
                ? "inline-flex h-[17px] min-w-[17px] items-center justify-center rounded-[8px] px-1 pointer-events-none"
                : "mx-[2px] inline-flex h-[16px] min-w-[16px] items-center justify-center rounded-[5px] px-[4px] pointer-events-none",
            Style = BuildChipStyle(),
            Children = [label],
        };
        chip.Attributes["data-slot"] = "arc-source-citation-chip";

        var btn = new UIButton
        {
            Ref = _buttonRef,
            AriaLabel = _accessibleName,
            OnClick = e =>
            {
                e.StopPropagation();
                HandleActivate();
            },
            OnPointerEnter = _ => HandlePointerEnter(),
            OnPointerLeave = _ => HandlePointerLeave(),
            OnKeyDown = e =>
            {
                if (e.Key == "Enter" || e.Key == " ")
                {
                    e.PreventDefault();
                    e.StopPropagation();
                    HandleActivate();
                }
            },
            Style = "padding:6px 4px;margin:-6px -4px;",
            Children = [chip],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-number"] = NumberText;
        btn.Attributes["data-highlighted"] = _highlighted ? "true" : "false";

        return ArcSpecialAiParts.Style(
            btn,
            "arc-source-citation",
            "inline-flex cursor-pointer items-center justify-center align-baseline border-0 bg-transparent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[8px]",
            Class,
            Rest);
    }

    /// <summary>Updates highlighted visual state imperatively (0 DOM rebuilds).</summary>
    internal void SetHighlighted(bool highlighted)
    {
        if (_highlighted == highlighted) return;
        _highlighted = highlighted;
        SyncVisualImperative();
    }

    /// <summary>Updates accessible name imperatively (0 DOM rebuilds).</summary>
    internal void SetAccessibleName(string name)
    {
        if (string.Equals(_accessibleName, name, StringComparison.Ordinal)) return;
        _accessibleName = name;
        _buttonRef.Current?.SetAttributeOverride("aria-label", name);
    }

    /// <summary>Refreshes imperative token colors when theme switches (0 DOM rebuilds).</summary>
    internal void RefreshThemeImperative() => SyncVisualImperative();

    private void HandleActivate()
    {
        OnClick?.Invoke(_number);
        _owner?.OnCitationClicked(this);
    }

    private void HandlePointerEnter()
    {
        if (_hovered) return;
        _hovered = true;
        SyncVisualImperative();
        if (HoverHighlight)
        {
            _owner?.OnCitationHoverStarted(this);
        }
    }

    private void HandlePointerLeave()
    {
        if (!_hovered) return;
        _hovered = false;
        SyncVisualImperative();
        if (HoverHighlight)
        {
            _owner?.OnCitationHoverEnded(this);
        }
    }

    private void SyncVisualImperative()
    {
        if (_buttonRef.Current is { } btn)
        {
            btn.SetAttributeOverride("data-highlighted", _highlighted ? "true" : "false");
            btn.SetAttributeOverride("aria-label", _accessibleName);
        }
        var (bg, fg) = ChipColors();
        _chipRef.Current?.SetStyleOverride("background-color", ArcSpecialAiParts.CssColor(bg));
        _textRef.Current?.SetStyleOverride("color", ArcSpecialAiParts.CssColor(fg));
    }

    private bool IsWebhookExample => _owner?.IsWebhookExample == true;

    private (Color Background, Color Foreground) ChipColors()
    {
        var tokens = _owner?.CardTokens ?? ArcThemeManager.PeekTokens();
        if (_highlighted)
        {
            return IsWebhookExample && !tokens.IsHighContrast
                ? (ArcSpecialAiParts.WithAlpha(tokens.Accent, .12f), tokens.Accent)
                : (tokens.Accent, tokens.AccentForeground);
        }
        return _hovered ? (tokens.Border, tokens.Foreground) : (tokens.SurfaceMuted, tokens.TextSecondary);
    }

    private string BuildChipStyle()
        => "background-color:" + ArcSpecialAiParts.CssColor(ChipColors().Background) + ";";

    private string BuildTextStyle()
        => "color:" + ArcSpecialAiParts.CssColor(ChipColors().Foreground) + ";";
}
