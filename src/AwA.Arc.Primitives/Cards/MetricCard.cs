using System;
using System.Globalization;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// KPI metric card with a container-responsive tabular figure, subordinate prefix/suffix typography,
/// automatic scale-down overflow protection, colored trend delta pill, optional icon, and footer slot.
/// </summary>
public sealed partial class MetricCard : Component
{
    internal const float MinValueScale = 0.60f;
    private const float SizeEpsilon = 0.5f;
    private const float ScaleEpsilon = 0.002f;

    private Ref<Element> _valueRowRef => field ??= new();
    private Ref<Element> _figureViewportRef => field ??= new();
    private Ref<Element> _figureScalerRef => field ??= new();
    private Ref<Element> _tooltipAnchorRef => field ??= new();
    private State<string?> _truncatedForText => field ??= new(null);

    private UIRoot? _layoutRoot;
    private Element? _appliedScalerElement;
    private string _currentFigureText = string.Empty;
    private string? _fittedFigureText;
    private float _appliedScale = 1f;
    private bool _appliedTruncated;
    private float _appliedClampedWidth;
    private float _appliedViewportWidth;
    private float _measuredNaturalWidth;
    private float _measuredNaturalHeight;

    internal float AppliedScale => _appliedScale;
    internal bool IsTruncated => _appliedTruncated;

    /// <summary>Metric title displayed at the top.</summary>
    public string? Label { get; set; }

    /// <summary>Optional leading unit or currency symbol rendered in subordinate typography before <see cref="Value"/>.</summary>
    public string? Prefix { get; set; }

    /// <summary>Primary formatted metric figure.</summary>
    public string? Value { get; set; }

    /// <summary>Optional trailing unit or denominator rendered in subordinate typography after <see cref="Value"/> (for example <c>"/100"</c> or <c>"%"</c>).</summary>
    public string? Suffix { get; set; }

    /// <summary>Optional trend delta text (for example <c>"+12.4%"</c>).</summary>
    public string? Delta { get; set; }

    /// <summary>
    /// Trend direction for <see cref="Delta"/>: <c>true</c> renders a positive success pill with <see cref="ArcIcons.TrendingUp"/>,
    /// <c>false</c> renders a negative danger pill with <see cref="ArcIcons.TrendingDown"/>, and <c>null</c> renders a neutral pill.
    /// </summary>
    public bool? DeltaPositive { get; set; }

    /// <summary>Optional explanatory subtext beneath the figure.</summary>
    public string? Subtext { get; set; }

    /// <summary>Optional leading or corner icon displayed in a soft rounded badge.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Optional footer node separated by a subtle top divider.</summary>
    public Node? Footer { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root card.</summary>
    public string? Class { get; set; }

    protected override void OnMount()
    {
        _layoutRoot = Root;
        if (_layoutRoot is not null)
        {
            _layoutRoot.LayoutCompleted += FitValue;
        }
    }

    protected override void OnUnmount()
    {
        if (_layoutRoot is not null)
        {
            _layoutRoot.LayoutCompleted -= FitValue;
            _layoutRoot = null;
        }

        _appliedScalerElement = null;
        _fittedFigureText = null;
        _appliedScale = 1f;
        _appliedTruncated = false;
        _appliedClampedWidth = 0f;
        _appliedViewportWidth = 0f;
        _measuredNaturalWidth = 0f;
        _measuredNaturalHeight = 0f;
    }

    protected override Node Build()
    {
        var headerChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            headerChildren.Add(new UIText(Label)
            {
                Class = "min-w-0 truncate text-xs @[170px]:text-sm! font-medium text-secondary",
            });
        }
        if (Icon is not null)
        {
            headerChildren.Add(new Div
            {
                Class = "ml-auto flex size-7 @[170px]:size-9! shrink-0 items-center justify-center rounded-control bg-surface-muted text-secondary",
                Children = [ArcParts.Glyph(Icon, "size-3.5 @[170px]:size-4! pointer-events-none")],
            });
        }

        string fullFigureText = (Prefix ?? string.Empty) + (Value ?? string.Empty) + (Suffix ?? string.Empty);
        _currentFigureText = fullFigureText;
        bool hasFigure = fullFigureText.Length > 0;
        bool showTooltip = hasFigure && string.Equals(_truncatedForText.Value, fullFigureText, StringComparison.Ordinal);

        var valueRowChildren = new NodeList();
        if (hasFigure)
        {
            var figureParts = new NodeList();
            if (!string.IsNullOrEmpty(Prefix))
            {
                var prefixSpan = new Span(Prefix)
                {
                    Class = "text-[0.68em] font-semibold leading-none tracking-normal text-secondary tabular-nums",
                };
                prefixSpan.Attributes["data-slot"] = "arc-metric-prefix";
                figureParts.Add(prefixSpan);
            }
            if (!string.IsNullOrEmpty(Value))
            {
                var numberSpan = new Span(Value)
                {
                    Class = "text-foreground",
                };
                numberSpan.Attributes["data-slot"] = "arc-metric-number";
                figureParts.Add(numberSpan);
            }
            if (!string.IsNullOrEmpty(Suffix))
            {
                string spacingClass = char.IsWhiteSpace(Suffix[0]) ? string.Empty : "ml-[0.06em]";
                var suffixSpan = new Span(Suffix)
                {
                    Class = ArcParts.Cn("text-[0.58em] font-medium leading-none tracking-normal text-muted tabular-nums", spacingClass),
                };
                suffixSpan.Attributes["data-slot"] = "arc-metric-suffix";
                figureParts.Add(suffixSpan);
            }

            var figureScaler = new UIText
            {
                Ref = _figureScalerRef,
                // Keep container-query font sizes resilient when later package/app stylesheets re-emit plain .text-xl (AwAUI/AwA.Arc#14).
                Class = "block shrink-0 w-max whitespace-nowrap text-xl @[170px]:text-2xl! @[230px]:text-3xl! font-bold leading-none tracking-tight text-foreground tabular-nums",
                Style = "transform-origin: 0px 50%; transition-property: none; animation-name: none;",
                Children = figureParts,
            };
            figureScaler.Attributes["data-slot"] = "arc-metric-value";

            Node viewportChild;
            if (showTooltip)
            {
                var anchor = new Div
                {
                    Ref = _tooltipAnchorRef,
                    Class = "flex min-w-0 max-w-full overflow-clip",
                    Style = _appliedViewportWidth > 0f
                        ? FormattableString.Invariant($"width: {_appliedViewportWidth:0.##}px;")
                        : null,
                    Children = [figureScaler],
                };
                viewportChild = new Tooltip
                {
                    Content = fullFigureText,
                    Children = [anchor],
                };
            }
            else
            {
                viewportChild = figureScaler;
            }

            var viewport = new Div
            {
                Ref = _figureViewportRef,
                Class = showTooltip ? "flex min-w-0 w-full max-w-full overflow-clip" : "flex min-w-0 max-w-full overflow-clip",
                Children = [viewportChild],
            };
            viewport.Attributes["data-slot"] = "arc-metric-value-viewport";
            if (showTooltip)
            {
                viewport.Attributes["data-truncated"] = "true";
            }
            valueRowChildren.Add(viewport);
        }

        if (!string.IsNullOrEmpty(Delta))
        {
            var deltaChildren = new NodeList();
            if (DeltaPositive == true)
            {
                deltaChildren.Add(ArcParts.Glyph(ArcIcons.TrendingUp, "size-3.5 shrink-0 pointer-events-none"));
            }
            else if (DeltaPositive == false)
            {
                deltaChildren.Add(ArcParts.Glyph(ArcIcons.TrendingDown, "size-3.5 shrink-0 pointer-events-none"));
            }
            deltaChildren.Add(new UIText(Delta) { Class = "min-w-0 truncate tabular-nums" });

            string pillClass = DeltaPositive switch
            {
                true => "bg-success-subtle text-success",
                false => "bg-danger-subtle text-danger",
                null => "bg-surface-muted text-secondary",
            };

            var pill = new Div
            {
                Class = ArcParts.Cn("inline-flex max-w-full min-w-0 items-center gap-1 rounded-pill px-2 py-0.5 @[170px]:px-2.5! text-xs font-semibold", pillClass),
                Children = deltaChildren,
            };
            pill.Attributes["data-slot"] = "arc-metric-delta";
            valueRowChildren.Add(pill);
        }

        var bodyChildren = new NodeList();
        if (headerChildren.Count > 0)
        {
            bodyChildren.Add(new Div { Class = "flex min-w-0 items-center justify-between gap-2 @[170px]:gap-3!", Children = headerChildren });
        }
        if (valueRowChildren.Count > 0)
        {
            bodyChildren.Add(new Div
            {
                Ref = _valueRowRef,
                Class = "flex min-w-0 flex-wrap items-baseline gap-x-2 gap-y-1.5 @[170px]:gap-x-2.5!",
                Children = valueRowChildren,
            });
        }
        if (!string.IsNullOrEmpty(Subtext))
        {
            bodyChildren.Add(new UIText(Subtext) { Class = "min-w-0 text-xs leading-relaxed text-muted" });
        }
        if (Footer is not null)
        {
            bodyChildren.Add(new Div
            {
                Class = "mt-1 min-w-0 border-t border-border-subtle pt-2.5 @[170px]:pt-3! text-xs text-secondary",
                Children = [Footer],
            });
        }

        // AwA.Arc.Primitives registers before dependent packages and host apps; suffix container-query
        // overrides with `!` so late plain utilities (.p-3, .gap-1.5, etc.) cannot win by document order (AwAUI/AwA.Arc#14).
        var body = new Div
        {
            Class = "flex min-w-0 flex-col gap-1.5 p-3 @[170px]:gap-2! @[170px]:p-4! @[230px]:gap-3! @[230px]:p-5!",
            Children = bodyChildren,
        };
        body.Attributes["data-slot"] = "arc-metric-body";

        var root = new Div
        {
            Class = ArcParts.Cn(
                "@container min-w-0 overflow-clip rounded-panel border border-border bg-surface shadow-resting",
                Class),
            Children = [body],
        };
        root.Attributes["data-slot"] = "arc-metric-card";
        return root;
    }

    private void FitValue(UIRoot _)
    {
        var scaler = _figureScalerRef.Current;
        var valueRow = _valueRowRef.Current;
        if (scaler is null || valueRow is null || !scaler.IsRendered)
        {
            return;
        }

        bool elementChanged = !ReferenceEquals(_appliedScalerElement, scaler);
        bool textChanged = !string.Equals(_fittedFigureText, _currentFigureText, StringComparison.Ordinal);
        if (textChanged)
        {
            bool wasTruncated = _appliedTruncated;
            _fittedFigureText = _currentFigureText;
            _measuredNaturalWidth = 0f;
            _measuredNaturalHeight = 0f;
            _appliedTruncated = false;
            _appliedClampedWidth = 0f;
            _appliedScale = 1f;
            if (!elementChanged)
            {
                ClearFitOverrides(scaler);
            }
            SetTruncatedState(false);
            if (wasTruncated && !elementChanged)
            {
                return;
            }
        }

        if (elementChanged)
        {
            _appliedScalerElement = scaler;
            if (!_appliedTruncated)
            {
                _appliedScale = 1f;
                _appliedClampedWidth = 0f;
            }
        }

        var rowRect = valueRow.BoundingRect;
        var scalerRect = scaler.BoundingRect;
        if (!rowRect.IsFinite || !scalerRect.IsFinite || rowRect.Width <= 0f || scalerRect.Width <= 0f)
        {
            return;
        }

        float availWidth = rowRect.Width;
        _appliedViewportWidth = availWidth;

        if (_appliedTruncated)
        {
            bool heightChanged = _measuredNaturalHeight > 0f && MathF.Abs(scalerRect.Height - _measuredNaturalHeight) > SizeEpsilon;
            bool canUnclamp = _measuredNaturalWidth <= 0f || availWidth >= _measuredNaturalWidth * MinValueScale - SizeEpsilon;

            if (heightChanged || canUnclamp)
            {
                ClearFitOverrides(scaler);
                _appliedTruncated = false;
                _appliedClampedWidth = 0f;
                _appliedScale = 1f;
                _measuredNaturalWidth = 0f;
                _measuredNaturalHeight = 0f;
                SetTruncatedState(false);
                return;
            }

            float targetWidth = availWidth / MinValueScale;
            if (elementChanged || MathF.Abs(targetWidth - _appliedClampedWidth) > SizeEpsilon)
            {
                ApplyClampedOverrides(scaler, targetWidth);
                _appliedClampedWidth = targetWidth;
                _appliedScale = MinValueScale;
            }

            _tooltipAnchorRef.Current?.SetStyleOverride("width", FormattableString.Invariant($"{availWidth:0.##}px"));
            SetTruncatedState(true);
            return;
        }

        float naturalWidth = scalerRect.Width;
        float naturalHeight = scalerRect.Height;

        if (naturalWidth <= availWidth + SizeEpsilon)
        {
            if (elementChanged || _appliedScale < 1f)
            {
                ClearFitOverrides(scaler);
                _appliedScale = 1f;
            }
            SetTruncatedState(false);
            return;
        }

        float rawScale = availWidth / naturalWidth;
        if (rawScale >= MinValueScale)
        {
            float clampedScale = Math.Clamp(rawScale, MinValueScale, 1f);
            if (elementChanged || MathF.Abs(clampedScale - _appliedScale) > ScaleEpsilon)
            {
                scaler.SetStyleOverride("width", null);
                scaler.SetStyleOverride("overflow", null);
                scaler.SetStyleOverride("text-overflow", null);
                scaler.SetStyleOverride("transform", FormattableString.Invariant($"scale({clampedScale:0.####})"));
                _appliedScale = clampedScale;
            }
            SetTruncatedState(false);
            return;
        }

        _measuredNaturalWidth = naturalWidth;
        _measuredNaturalHeight = naturalHeight;
        float clampedWidth = availWidth / MinValueScale;
        ApplyClampedOverrides(scaler, clampedWidth);
        _appliedTruncated = true;
        _appliedScale = MinValueScale;
        _appliedClampedWidth = clampedWidth;
        SetTruncatedState(true);
    }

    private void SetTruncatedState(bool truncated)
    {
        string? desired = truncated && _currentFigureText.Length > 0 ? _currentFigureText : null;
        if (!string.Equals(_truncatedForText.Peek(), desired, StringComparison.Ordinal))
        {
            _truncatedForText.Value = desired;
        }
    }

    private static void ApplyClampedOverrides(Element scaler, float widthPx)
    {
        scaler.SetStyleOverride("width", FormattableString.Invariant($"{widthPx:0.##}px"));
        scaler.SetStyleOverride("overflow", "hidden");
        scaler.SetStyleOverride("text-overflow", "ellipsis");
        scaler.SetStyleOverride("transform", FormattableString.Invariant($"scale({MinValueScale:0.####})"));
    }

    private static void ClearFitOverrides(Element scaler)
    {
        scaler.SetStyleOverride("width", null);
        scaler.SetStyleOverride("overflow", null);
        scaler.SetStyleOverride("text-overflow", null);
        scaler.SetStyleOverride("transform", null);
    }
}
