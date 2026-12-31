using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class ModelCard
{
    private readonly Ref<Element> _overviewCompare = new();
    private readonly State<float> _overviewWidth = new(599f);
    private readonly State<string?> _inspected = new(null);
    // The absolute probe spans the padding box, excluding the one-pixel border.
    private bool LargeTargets => _overviewWidth.Value < 553f;
    private bool WrapPrices => _overviewWidth.Value < 332f;
    private const string Caption = "text-[13px] leading-[19px] text-secondary";
    private const string ValueText = "text-[13px] leading-[19px] font-medium text-foreground";
    private const string SpecText = "text-[20px] leading-6 font-medium tracking-[-0.025em] text-foreground";

    private Node BuildOverview()
    {
        bool narrow = _overviewWidth.Value < 504f;
        ModelCardModel model = ShownModel;
        var rivals = ShownRivals;
        var labels = EffectiveLabels;
        Node panel = ActivePanel switch
        {
            ModelCardPanelKind.Loading => BuildLoadingPanel(),
            ModelCardPanelKind.Error => BuildErrorPanel(),
            ModelCardPanelKind.Compare when CurrentRival is { } rival => Comparison(model, rival, rivals, labels, narrow),
            _ => Statistics(model, rivals, labels, narrow),
        };
        var root = new Div
        {
            Ref = _rootRef,
            Children =
            [
                new DrawingSurface
                {
                    Class = "pointer-events-none absolute top-0 left-0 h-px w-full",
                    OnContentBoxChanged = (box, _) =>
                    {
                        if (box.Width > 0f) _overviewWidth.Value = box.Width;
                    },
                },
                OverviewHeader(model, labels, rivals.Count > 0, narrow),
                BuildHairline(),
                panel,
                BuildHairline(),
                new Div { Class = LargeTargets ? "flex w-full flex-col pt-4" : "flex w-full flex-col pt-5", Children = [BuildFooter()] },
                BuildStatusAnnouncer(),
            ],
        };
        root.Attributes["data-layout"] = "overview";
        return ArcSpecialAiParts.Style(root, "arc-model-card",
            "relative flex w-full max-w-[640px] min-w-0 flex-col rounded-[24px] border border-border bg-surface text-foreground "
                + (LargeTargets ? "p-3" : "p-6"), Class, Rest);
    }

    private Node OverviewHeader(ModelCardModel model, ModelCardLabels labels, bool canCompare, bool narrow)
    {
        var icons = new Div
        {
            Class = "flex flex-wrap items-center justify-end " +
                (narrow ? _overviewWidth.Value < 286 ? "gap-2" : "gap-3" : "mt-1.5 gap-3 self-start"),
        };
        void Modality(ModelCardModalities bit, SvgDocument icon, string name)
        {
            bool available = (model.Modalities & bit) != 0;
            var glyph = new AwAUI.UI.Svg(icon)
            {
                Class = "size-4 shrink-0 text-secondary" + (available ? "" : " opacity-30"),
                Role = Role.Image,
                AriaLabel = name + ", " + (available ? labels.Supported : labels.NotSupported),
            };
            glyph.Attributes["title"] = glyph.AriaLabel;
            icons.Children.Add(glyph);
        }
        Modality(ModelCardModalities.Text, ArcIcons.Type, labels.Text);
        Modality(ModelCardModalities.Image, ArcIcons.Image, labels.Image);
        Modality(ModelCardModalities.Pdf, ArcIcons.FileText, labels.Pdf);
        Modality(ModelCardModalities.Audio, ArcIcons.Volume2, labels.Audio);
        Modality(ModelCardModalities.Video, ArcIcons.Camera, labels.Video);
        Modality(ModelCardModalities.Tools, ArcIcons.Wrench, labels.Tools);
        Modality(ModelCardModalities.Reasoning, ArcIcons.Brain, labels.Reasoning);
        var emblem = new ModelCardEmblem { Model = model, Small = narrow, Motion = EffectiveMotionLevel };
        var titles = new Div
        {
            Key = model.Id,
            Class = "flex min-w-0 flex-col gap-1 " + (narrow ? "w-full" : "flex-1") + SwapAnimation,
            Children =
            [
                new UIText(HasExplicitModel ? model.Name : labels.NoModel)
                {
                    Class = "font-medium tracking-[-0.04em] text-foreground text-[28px] leading-[31px]",
                },
                new UIText
                {
                    Class = Caption,
                    Style = "font-size:13.5px",
                    Children =
                    [
                        new Span(model.Provider) { Class = "text-foreground" },
                        new Span(string.IsNullOrEmpty(model.Summary) ? "" : "\u00a0\u00a0" + model.Summary),
                    ],
                },
            ],
        };
        var header = new Div
        {
            Class = narrow ? "flex w-full min-w-0 flex-col gap-3"
                : "flex w-full min-w-0 items-start gap-6 " + (LargeTargets ? "pb-3" : "pb-4"),
            Style = narrow ? "min-height:176px;padding-bottom:11px" : null,
        };
        Div? compare = null;
        if (canCompare)
        {
            var toggle = new Switch
            {
                Ref = _overviewCompare,
                Checked = _view == ModelCardView.Compare,
                Disabled = IsLoading || !string.IsNullOrEmpty(ErrorText),
                CheckedChanged = value => SwitchView(value ? ModelCardView.Compare : ModelCardView.Details),
                Rest = new AttributeDictionary { ["aria-label"] = labels.Compare },
            };
            compare = new Div
            {
                Class = "flex min-w-[110px] shrink-0 items-center gap-3 " + (LargeTargets ? "h-11" : "h-[38px]"),
                Children =
                [
                    toggle,
                    new UIText(labels.Compare)
                    {
                        Class = "cursor-pointer text-[13px] text-foreground",
                        OnClick = _ =>
                        {
                            if (!IsLoading && string.IsNullOrEmpty(ErrorText))
                                SwitchView(_view == ModelCardView.Details ? ModelCardView.Compare : ModelCardView.Details);
                        },
                    },
                ],
            };
        }
        if (narrow)
        {
            header.Children.Add(new Div
            {
                Class = "flex w-full items-start justify-between gap-2",
                Children =
                [
                    emblem,
                    new Div
                    {
                        Class = "flex min-h-20 min-w-0 flex-1 flex-col items-end justify-between",
                        Children = [compare, icons],
                    },
                ],
            });
            header.Children.Add(titles);
        }
        else
        {
            titles.Children.Add(icons);
            header.Children.Add(new Div
            {
                Class = "flex min-w-0 flex-1 items-center gap-6",
                Children = [emblem, titles],
            });
            if (compare is not null) header.Children.Add(compare);
        }
        return header;
    }

    private string SwapAnimation => EffectiveMotionLevel == ArcMotionLevel.Full ? " arc-model-card-enter" : "";

    private AnimatedCounter Counter(ModelCardNumberValue number, string style) => new()
    {
        Value = number.Value,
        Prefix = number.Prefix,
        Suffix = number.Suffix,
        Decimals = number.Decimals,
        Format = "N" + number.Decimals.ToString(CultureInfo.InvariantCulture),
        Class = style,
        IsInstant = EffectiveMotionLevel != ArcMotionLevel.Full,
    };

    private Node Statistics(ModelCardModel model, IReadOnlyList<ModelCardModel> rivals, ModelCardLabels labels, bool narrow)
    {
        string specStyle = narrow ? "text-[18px] font-medium text-foreground tracking-[-0.025em] leading-[22px]" : SpecText;
        Node Metric(string name, long? value = null, string? text = null) => new Div
        {
            Class = narrow ? "flex min-w-0 flex-col" : "flex min-w-0 flex-col gap-1",
            Children =
            [
                new UIText(name) { Class = Caption },
                value is { } n ? Counter(ModelCardFormat.Tokens(n), specStyle)
                    : new UIText(text ?? labels.NotListed) { Class = specStyle },
            ],
        };
        var limits = new Div
        {
            Class = "grid w-full grid-cols-3 py-5 " + (_overviewWidth.Value < 296 ? "gap-1 " : "gap-4 ") + (narrow ? "min-h-[85px]" : "min-h-[90px]"),
            Children =
            [
                Metric(labels.ContextWindow, model.ContextWindow),
                Metric(labels.MaxOutput, model.MaxOutput),
                Metric(labels.KnowledgeCutoff, text: ModelCardFormat.Month(model.KnowledgeCutoff, labels.NotListed)),
            ],
        };

        var total = ModelCardFormat.MonthlyCost(model, _monthlyTokens, _inputShare);
        var cost = new Div
        {
            Class = "flex shrink-0 items-baseline gap-1",
            Children =
            [
                total is { } price ? Counter(WholePrice(price), "text-[32px] font-medium leading-9 tracking-[-0.04em]")
                    : new UIText(labels.NotListed) { Class = ValueText },
                new UIText(labels.PerMonth) { Class = Caption },
            ],
        };
        var volume = new Div
        {
            Class = narrow ? "flex w-full min-w-0 flex-col gap-1.5" : "col-span-2 flex min-w-0 flex-col gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-1",
                    Children =
                    [
                        new UIText(labels.MonthlyVolume) { Class = ValueText },
                        new UIText(ModelCardFormat.TokensText(_monthlyTokens) + " tokens") { Class = Caption },
                    ],
                },
                new Slider
                {
                    Min = 0, Max = ModelCardFormat.VolumeStops.Length - 1, Step = 1,
                    Value = ModelCardFormat.SnapIndex(_monthlyTokens),
                    ValueChanged = value => SetVolumeStop((int)Math.Round(value)),
                    Rest = new AttributeDictionary
                    {
                        ["aria-label"] = labels.MonthlyVolume,
                        ["aria-valuetext"] = ModelCardFormat.TokensText(_monthlyTokens),
                    },
                },
            ],
        };
        var prices = new Div
        {
            Class = narrow ? "grid w-full grid-cols-3 items-start gap-4" : "flex flex-wrap items-center gap-x-5 gap-y-1",
        };
        void AddPrice(string name, double? price)
        {
            if (price is not { } n) return;
            prices.Children.Add(new Div
            {
                Class = narrow ? "flex min-w-0 flex-col gap-0.5" : "flex items-center gap-1.5",
                Children =
                [
                    new UIText(name) { Class = narrow ? "text-[13px] font-medium leading-[18px] text-secondary" : Caption },
                    Counter(ModelCardFormat.Price(n, _currency), ValueText),
                ],
            });
        }
        AddPrice(narrow ? labels.InputPrice : labels.Input, model.Pricing?.Input);
        AddPrice(narrow ? labels.OutputPrice : labels.Output, model.Pricing?.Output);
        AddPrice(narrow ? labels.CachedPrice : labels.CachedInput, model.Pricing?.CachedInput);
        if (!narrow) prices.Children.Add(new UIText(labels.PricesHeading) { Class = "ml-auto " + Caption });
        var billing = new Div
        {
            Class = "flex w-full flex-col gap-4 py-5",
            Style = !narrow ? "min-height:127px" : WrapPrices ? "min-height:216px" : "min-height:198px",
            Children =
            [
                new Div
                {
                    Class = narrow ? "flex w-full flex-col gap-3" : "grid w-full grid-cols-3 items-center gap-4",
                    Children = [cost, volume],
                },
                prices,
            ],
        };

        var data = new Div { Key = "details", Class = "flex w-full flex-col" + SwapAnimation, Children = [limits, BuildHairline(), billing] };
        if (OfferedBenchmarks.Count > 0)
        {
            data.Children.Add(BuildHairline());
            data.Children.Add(BenchmarkPlots(model, rivals, labels, narrow));
        }
        return data;
    }

    private ModelCardNumberValue WholePrice(double cost) =>
        new(Math.Round(cost, MidpointRounding.AwayFromZero), 0, ModelCardFormat.CurrencyPrefix(_currency), null);

    private void CompareTo(ModelCardModel rival)
    {
        if (!string.Equals(_compareWith, rival.Id, StringComparison.Ordinal))
        {
            _compareWith = rival.Id;
            if (_view == ModelCardView.Compare)
            {
                RefreshAll(animate: true);
                AnnounceViewOrBenchmark(isView: true);
            }
            OnCompareWithChanged?.Invoke(rival.Id);
        }
        SwitchView(ModelCardView.Compare);
        _inspected.Value = null;
    }

    private static Node Mark(ModelCardModel model) => ArcSpecialAiParts.Glyph(model.Mark ?? ArcIcons.Sparkles,
        "size-4 shrink-0 pointer-events-none text-foreground");

    private Node BenchmarkPlots(ModelCardModel model, IReadOnlyList<ModelCardModel> rivals, ModelCardLabels labels, bool narrow)
    {
        string? inspected = _inspected.Value;
        var current = model;
        foreach (var rival in rivals)
            if (rival.Id == inspected) current = rival;
        var plots = new Div { Class = "flex w-full min-w-0 flex-col pt-5 " + (LargeTargets ? "pb-3" : "pb-4") };
        plots.Children.Add(new Div
        {
            Class = "mb-2 flex flex-wrap items-center gap-2",
            Children =
            [
                new UIText(labels.BenchmarksHeading) { Class = ValueText },
                new UIText(_isSample ? labels.SampleScores : _note ?? "") { Class = Caption },
                new UIText(current.Name) { Class = "ml-auto " + ValueText },
            ],
        });
        // Use the same scale across rows. Reserve a full hit area between neighbouring scores.
        float trackWidth = Math.Max(1, _overviewWidth.Value - (narrow ? 196 : LargeTargets ? 232 : 256));
        // Retain the same rivals on every row, in their configured order.
        int capacity = Math.Max(2, (int)(trackWidth / 28) + 1);
        var benchmarks = OfferedBenchmarks;
        var rows = new List<List<(string Id, double Score)>>(benchmarks.Count);
        double range = 0;
        foreach (var spec in benchmarks)
        {
            var scores = new List<(string Id, double Score)> { (model.Id, model.ScoreOf(spec.Id)!.Value) };
            foreach (var rival in rivals)
                if (scores.Count < capacity && rival.ScoreOf(spec.Id) is { } score) scores.Add((rival.Id, score));
            scores.Sort(static (x, y) => x.Score.CompareTo(y.Score));
            range = Math.Max(range, scores[^1].Score - scores[0].Score);
            rows.Add(scores);
        }

        var firstMarks = new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
        for (int row = 0; row < rows.Count; row++)
        {
            var benchmark = benchmarks[row];
            var rail = new Div
            {
                Class = "relative mx-3.5 flex min-w-0 flex-1 items-center " + (narrow ? "h-11" : "h-10"),
                Children = [new Div { Class = "h-px w-full bg-border" }],
            };
            var scores = rows[row];
            var positions = new Dictionary<string, double>(StringComparer.Ordinal);
            double gap = Math.Min(28 / trackWidth, 1d / Math.Max(1, scores.Count - 1));
            double end = 1;
            for (int i = scores.Count - 1; i >= 0; i--)
            {
                double ideal = range <= 0 ? 1 : 1 - (scores[^1].Score - scores[i].Score) / range;
                positions[scores[i].Id] = Math.Max(i * gap, Math.Min(ideal, end));
                end = positions[scores[i].Id] - gap;
            }

            // Tab visits each rival once. Horizontal movement follows the score order
            // on the active rail, which can differ from the configured model order.
            var railMarks = new Dictionary<string, Ref<Element>>(StringComparer.Ordinal);
            var order = scores.FindAll(score => score.Id != model.Id);
            void Point(ModelCardModel entry, bool primary)
            {
                if (!positions.TryGetValue(entry.Id, out double pos) || entry.ScoreOf(benchmark.Id) is not { } score) return;
                bool active = current.Id == entry.Id;
                var handle = new Ref<Element>();
                bool first = !primary && firstMarks.TryAdd(entry.Id, handle);
                if (!primary) railMarks[entry.Id] = handle;
                string description = $"{entry.Name}, {benchmark.Name} {score:0.0}";
                if (first)
                {
                    var values = new List<string>();
                    foreach (var metric in benchmarks)
                        if (entry.ScoreOf(metric.Id) is { } result)
                            values.Add($"{metric.ShortName ?? metric.Name} {result:0.0}");
                    description = $"{entry.Name}. {string.Join(", ", values)}";
                }
                var point = new UIButton
                {
                    Key = entry.Id,
                    Ref = handle,
                    TabIndex = first ? 0 : -1,
                    Class = (narrow ? "top-2 " : "top-1.5 ") + "absolute -ml-3.5 flex size-7 items-center justify-center rounded-full border bg-surface outline-none focus-visible:ring-2 focus-visible:ring-focus-ring "
                        + (active ? "z-10 border-border" : "border-transparent opacity-50 hover:opacity-100")
                        + (primary ? "" : " cursor-pointer"),
                    Style = FormattableString.Invariant($"left:{pos * 100:0.##}%;"),
                    AriaLabel = (primary ? "" : labels.CompareWith + " ") + description,
                    OnPointerEnter = _ => _inspected.Value = entry.Id,
                    OnPointerLeave = _ => _inspected.Value = null,
                    OnFocus = _ => _inspected.Value = entry.Id,
                    OnBlur = _ => _inspected.Value = null,
                    OnKeyDown = e =>
                    {
                        if (e.Key == "Escape") _inspected.Value = null;
                        else if (!primary && e.Key is "ArrowRight" or "ArrowLeft")
                        {
                            int index = order.FindIndex(item => item.Id == entry.Id);
                            int step = e.Key == "ArrowRight" ? 1 : -1;
                            var next = order[(index + step + order.Count) % order.Count];
                            railMarks[next.Id].Current?.Focus(new FocusOptions { Origin = FocusOrigin.Keyboard });
                        }
                        else return;
                        e.PreventDefault();
                        e.StopPropagation();
                    },
                    OnClick = _ =>
                    {
                        if (primary) return;
                        CompareTo(entry);
                        Root?.RequestAfterLayout(() => _overviewCompare.Current?.Focus());
                    },
                    Children = [Mark(entry)],
                };
                point.Attributes["data-slot"] = "arc-model-card-score";
                point.Attributes["title"] = point.AriaLabel;
                rail.Children.Add(point);
            }
            foreach (var rival in rivals) Point(rival, false);
            Point(model, true);
            var currentScore = current.ScoreOf(benchmark.Id);
            plots.Children.Add(new Div
            {
                Key = benchmark.Id,
                Class = "flex w-full items-center " + (narrow ? "gap-2" : "gap-4"),
                Children =
                [
                    new UIText(benchmark.ShortName ?? benchmark.Name)
                    {
                        Class = (narrow ? "w-[92px] whitespace-nowrap tracking-[-0.025em]" : "w-[104px]") + " text-[13px] leading-5 shrink-0 text-secondary",
                    },
                    rail,
                    new Div
                    {
                        Class = narrow ? "flex w-9 shrink-0 justify-end" : "flex w-11 shrink-0 justify-end",
                        Children = [currentScore is { } value
                            ? Counter(new ModelCardNumberValue(value, 1, null, null), ValueText)
                            : new UIText("—")],
                    },
                ],
            });
        }
        return plots;
    }

    private Node Comparison(ModelCardModel first, ModelCardModel second, IReadOnlyList<ModelCardModel> choices,
        ModelCardLabels labels, bool narrow)
    {
        var list = new List<ArcMenuItem>(choices.Count);
        foreach (var option in choices)
            list.Add(new ArcMenuItem(option.Id, option.Name, Icon: option.Mark, OnClick: () => CompareTo(option)));
        var picker = new DropdownMenu
        {
            Items = list,
            Trigger = new UIButton
            {
                Class = "inline-flex max-w-full items-center justify-center rounded-[13px] border border-border bg-surface font-medium cursor-pointer hover:bg-surface-muted "
                    + (narrow ? "h-11 gap-0.5 px-0.5 text-xs" : "h-8 gap-2 px-2.5 text-[13px]"),
                AriaLabel = labels.CompareWith + " " + second.Name,
                Children =
                [
                    narrow && (_overviewWidth.Value < 298 || second.Name.Length > 8 && WrapPrices) ? new Fragment() : Mark(second),
                    new UIText(second.Name) { Class = "min-w-0 truncate" },
                    ArcSpecialAiParts.Glyph(ArcIcons.ChevronDown, "size-3 shrink-0 text-secondary"),
                ],
            },
        };
        string row = "grid w-full items-center border-b border-border-subtle " + (narrow ? "gap-1" : "grid-cols-3 gap-4");
        string? columns = narrow ? "grid-template-columns:36.5% 1fr 1.18fr" : null;
        var table = new Div
        {
            Key = "compare",
            Class = "flex w-full min-w-0 flex-col " + (LargeTargets ? "pb-3" : "pb-4") + SwapAnimation,
            AriaLabel = labels.Comparing(first.Name, second.Name),
            Children =
            [
                new Div
                {
                    Class = row + (narrow ? " min-h-[50px]" : " min-h-[53px]"),
                    Style = columns,
                    Children =
                    [
                        new UIText(_isSample ? labels.SampleScores : "") { Class = Caption },
                        new Div
                        {
                            Class = "flex min-w-0 items-center " + (WrapPrices ? "gap-1" : "gap-2"),
                            Children =
                            [
                                narrow && (_overviewWidth.Value < 298 || first.Name.Length > 8 && WrapPrices) ? new Fragment() : Mark(first),
                                new UIText(first.Name) { Class = "min-w-0 truncate " + ValueText },
                            ],
                        },
                        new Div { Class = "flex min-w-0", Children = [picker] },
                    ],
                },
            ],
        };
        table.Attributes["data-slot"] = "arc-model-card-comparison";
        void Row(string name, double? left, double? right, string? a, string? b, ModelCardCompareKind kind)
        {
            var result = ModelCardFormat.Compare(left, right, kind);
            Node Cell(string? value, int column)
            {
                bool better = result.Winner == column;
                var cell = new Div
                {
                    Class = "flex min-w-0 flex-wrap items-baseline gap-x-2",
                    Children = [new UIText(value ?? "—") { Class = better ? ValueText : Caption }],
                };
                if (better && !narrow)
                    cell.Children.Add(new UIText(result.Margin) { Class = Caption, AriaLabel = labels.Better + " " + result.Margin });
                return cell;
            }
            table.Children.Add(new Div
            {
                Class = row + (!narrow ? " min-h-[37px] py-1" : WrapPrices ? " min-h-12 py-1" : " min-h-[46px] py-1"),
                Style = columns,
                Children = [new UIText(name) { Class = Caption }, Cell(a, 1), Cell(b, 2)],
            });
        }
        void Count(string label, long? a, long? b) => Row(label, a, b,
            a.HasValue ? ModelCardFormat.TokensText(a.Value) : null, b.HasValue ? ModelCardFormat.TokensText(b.Value) : null,
            ModelCardCompareKind.Count);
        string? Money(double? amount, bool whole) => amount is not { } n ? null :
            whole ? WholePrice(n).Text : ModelCardFormat.Price(n, _currency).Text;
        void Price(string label, double? a, double? b, bool whole = false)
            => Row(label, a, b, Money(a, whole), Money(b, whole), ModelCardCompareKind.Price);
        Count(labels.ContextWindow, first.ContextWindow, second.ContextWindow);
        Count(labels.MaxOutput, first.MaxOutput, second.MaxOutput);
        Row(labels.KnowledgeCutoff, ModelCardFormat.MonthNumber(first.KnowledgeCutoff), ModelCardFormat.MonthNumber(second.KnowledgeCutoff),
            ModelCardFormat.Month(first.KnowledgeCutoff, "—"), ModelCardFormat.Month(second.KnowledgeCutoff, "—"), ModelCardCompareKind.Month);
        Price(labels.InputPrice, first.Pricing?.Input, second.Pricing?.Input);
        Price(labels.OutputPrice, first.Pricing?.Output, second.Pricing?.Output);
        Price(labels.CostAt(ModelCardFormat.TokensText(_monthlyTokens)),
            ModelCardFormat.MonthlyCost(first, _monthlyTokens, _inputShare),
            ModelCardFormat.MonthlyCost(second, _monthlyTokens, _inputShare), true);
        foreach (var benchmark in OfferedBenchmarks)
        {
            double? a = first.ScoreOf(benchmark.Id), b = second.ScoreOf(benchmark.Id);
            Row(benchmark.ShortName ?? benchmark.Name, a, b,
                a?.ToString("0.0", CultureInfo.InvariantCulture), b?.ToString("0.0", CultureInfo.InvariantCulture),
                ModelCardCompareKind.Score);
        }
        return table;
    }
}
