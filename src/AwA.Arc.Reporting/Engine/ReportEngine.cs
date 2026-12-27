using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AwA.Arc.Reporting;

/// <summary>Runtime options controlling <see cref="ReportEngine.Render"/>.</summary>
public sealed class ReportRenderOptions
{
    public CultureInfo Culture { get; init; } = CultureInfo.InvariantCulture;
    public DateTimeOffset? PrintDate { get; init; }
    public int MaxPages { get; init; } = 500;
    public int MaxSubreportDepth { get; init; } = 8;

    /// <summary>
    /// Optional registry resolving <see cref="ReportElementKind.Custom"/> renderers.
    /// Falls back to <see cref="ReportCustomElementRegistry.Shared"/> when not registered here.
    /// </summary>
    public ReportCustomElementRegistry? CustomElementRegistry { get; init; }
}

/// <summary>
/// Runtime band layout and pagination engine supporting exact mm/pt positioning, nested multi-level grouping,
/// repeating PageHeader/PageFooter/GroupHeader/Table headers, KeepTogether, manual page breaks, nested Subreports,
/// dynamic CrossTab pivot matrices, two-pass <c>TotalPages</c> / <c>Page</c>-scoped aggregate substitution,
/// and 套打 print template calibration offsets/scaling.
/// </summary>
public static class ReportEngine
{
    private const double EpsilonMm = 0.05;

    /// <summary>Renders a <see cref="ReportDefinition"/> against a <see cref="ReportDataSource"/> into immutable pages.</summary>
    public static RenderedReport Render(
        ReportDefinition definition,
        ReportDataSource dataSource,
        ReportRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(dataSource);

        return RenderCore(
            definition,
            dataSource,
            offsetXMm: 0.0,
            offsetYMm: 0.0,
            scaleX: 1.0,
            scaleY: 1.0,
            backgroundForm: null,
            calibrationCrosshairs: false,
            calibrationPreview: false,
            options ?? new ReportRenderOptions());
    }

    /// <summary>
    /// Renders a pre-printed form overlay <see cref="PrintTemplateDefinition"/> (套打) with X/Y calibration offsets,
    /// scale compensation, optional background form metadata, and calibration crosshairs.
    /// </summary>
    public static RenderedReport Render(
        PrintTemplateDefinition template,
        ReportDataSource dataSource,
        bool calibrationPreview = false,
        ReportRenderOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(dataSource);

        ReportDefinition report = template.ToReportDefinition();
        byte[]? bgBytes = TryDecodeBase64(template.BackgroundImageBase64);
        RenderedBackgroundForm? bgForm = !string.IsNullOrWhiteSpace(template.BackgroundImageBase64)
            ? new RenderedBackgroundForm(
                template.BackgroundImageBase64,
                bgBytes,
                template.BackgroundImageMimeType,
                Math.Clamp(template.BackgroundImageOpacity, 0.05, 1.0),
                template.ShowBackgroundOnPreview,
                template.ShowBackgroundOnPrint)
            : null;

        double sx = template.ScaleX > 0.01 ? template.ScaleX : 1.0;
        double sy = template.ScaleY > 0.01 ? template.ScaleY : 1.0;

        return RenderCore(
            report,
            dataSource,
            template.OffsetXMm,
            template.OffsetYMm,
            sx,
            sy,
            bgForm,
            calibrationCrosshairs: calibrationPreview && template.ShowCalibrationCrosshairs,
            calibrationPreview,
            options ?? new ReportRenderOptions());
    }

    private static RenderedReport RenderCore(
        ReportDefinition definition,
        ReportDataSource dataSource,
        double offsetXMm,
        double offsetYMm,
        double scaleX,
        double scaleY,
        RenderedBackgroundForm? backgroundForm,
        bool calibrationCrosshairs,
        bool calibrationPreview,
        ReportRenderOptions options)
    {
        var state = new LayoutState(definition, dataSource, options, backgroundForm, calibrationCrosshairs);
        state.StartFirstPage();

        // Merge definition default parameters with runtime data source parameters (runtime wins).
        foreach (KeyValuePair<string, string> kv in definition.Parameters)
        {
            if (!state.Parameters.ContainsKey(kv.Key))
            {
                state.Parameters[kv.Key] = kv.Value;
            }
        }

        // ReportHeader (once at start)
        foreach (ReportBand band in definition.Bands.Where(static b => b.Visible && b.Kind == ReportBandKind.ReportHeader))
        {
            state.RenderBand(band, currentRow: null, groupRows: dataSource.Rows, defaultScope: "Report", allowTableSingleExpand: true);
        }

        // Nested Groups + Detail
        var groupHeaders = definition.Bands
            .Where(static b => b.Visible && b.Kind == ReportBandKind.GroupHeader)
            .OrderBy(static b => b.GroupLevel)
            .ToList();
        var groupFooters = definition.Bands
            .Where(static b => b.Visible && b.Kind == ReportBandKind.GroupFooter)
            .ToList();
        var detailBands = definition.Bands
            .Where(static b => b.Visible && b.Kind == ReportBandKind.Detail)
            .ToList();
        var subreportBands = definition.Bands
            .Where(static b => b.Visible && b.Kind == ReportBandKind.Subreport)
            .ToList();
        var crossTabBands = definition.Bands
            .Where(static b => b.Visible && b.Kind == ReportBandKind.CrossTab)
            .ToList();

        if (groupHeaders.Count > 0)
        {
            state.RenderGroupLevel(groupHeaders, groupFooters, detailBands, subreportBands, levelIndex: 0, rows: dataSource.Rows);
        }
        else
        {
            state.RenderDetailAndSubreports(detailBands, subreportBands, dataSource.Rows, dataSource.Rows, isGrouped: false);
        }

        // Report-level CrossTab bands
        foreach (ReportBand ctBand in crossTabBands)
        {
            state.RenderCrossTabBand(ctBand, dataSource, dataSource.Rows);
        }

        // ReportFooter (once at end)
        foreach (ReportBand band in definition.Bands.Where(static b => b.Visible && b.Kind == ReportBandKind.ReportFooter))
        {
            state.RenderBand(band, currentRow: null, groupRows: dataSource.Rows, defaultScope: "Report", allowTableSingleExpand: true);
        }

        // Finalize last page footer
        state.FinalizeCurrentPageFooter();

        // Pass 2: resolve deferred TotalPages and Page-scoped aggregate expressions!
        int totalPages = state.Pages.Count;
        foreach (DeferredTextBinding binding in state.DeferredTexts)
        {
            var pageBuilder = binding.Page;
            var ctx = new ReportExpressionContext
            {
                CurrentRow = binding.CurrentRow,
                GroupRows = binding.GroupRows,
                ReportRows = dataSource.Rows,
                PageRows = pageBuilder.RowsOnPage,
                Parameters = state.Parameters,
                PageNumber = pageBuilder.PageNumber,
                TotalPages = totalPages,
                RowNumber = binding.RowNumber,
                GroupRowNumber = binding.GroupRowNumber,
                PrintDate = state.PrintDate,
                DefaultAggregateScope = binding.DefaultScope,
                Culture = options.Culture,
            };
            binding.Target.Text = binding.IsTemplate
                ? ReportExpressionEvaluator.EvaluateTemplate(binding.Expression, ctx, state.Warnings)
                : ReportExpressionEvaluator.EvaluateFormatted(binding.Expression, ctx, binding.Format, state.Warnings);
        }

        // Apply optional calibration offset & scale transform (套打) and freeze immutable pages.
        bool hasTransform = Math.Abs(offsetXMm) > 1e-6
                            || Math.Abs(offsetYMm) > 1e-6
                            || Math.Abs(scaleX - 1.0) > 1e-6
                            || Math.Abs(scaleY - 1.0) > 1e-6;

        var finalPages = new List<RenderedPage>(state.Pages.Count);
        foreach (PageBuilder pb in state.Pages)
        {
            var prims = new List<RenderedPrimitive>(pb.Primitives.Count);
            if (hasTransform)
            {
                foreach (RenderedPrimitive p in pb.Primitives)
                {
                    prims.Add(p.ApplyTransform(offsetXMm, offsetYMm, scaleX, scaleY));
                }
            }
            else
            {
                prims.AddRange(pb.Primitives);
            }
            finalPages.Add(new RenderedPage(
                pb.PageNumber,
                state.PageWidthMm,
                state.PageHeightMm,
                state.PageSettings.Margins,
                prims,
                pb.RowsOnPage.ToList(),
                calibrationCrosshairs,
                backgroundForm));
        }

        return new RenderedReport(
            definition.Title,
            definition.Author,
            state.PrintDate,
            state.PageSettings.Clone(),
            finalPages,
            state.Warnings,
            offsetXMm,
            offsetYMm,
            scaleX,
            scaleY,
            backgroundForm,
            calibrationPreview);
    }

    private static byte[]? TryDecodeBase64(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64)) return null;
        string raw = base64;
        int comma = base64.IndexOf(',');
        if (base64.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && comma >= 0)
        {
            raw = base64[(comma + 1)..];
        }
        try
        {
            return Convert.FromBase64String(raw);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    // ------------------------------------------------------------------ Layout State

    private sealed class PageBuilder
    {
        public int PageNumber { get; }
        public List<RenderedPrimitive> Primitives { get; } = new();
        public List<IReportRow> RowsOnPage { get; } = new();
        public bool FooterRendered { get; set; }

        public PageBuilder(int pageNumber) => PageNumber = pageNumber;
    }

    private sealed record ActiveGroupHeader(ReportBand Band, IReportRow? SampleRow, IReadOnlyList<IReportRow> GroupRows);

    private sealed record DeferredTextBinding(
        PageBuilder Page,
        RenderedText Target,
        string Expression,
        string? Format,
        bool IsTemplate,
        IReportRow? CurrentRow,
        IReadOnlyList<IReportRow> GroupRows,
        int RowNumber,
        int GroupRowNumber,
        string DefaultScope);

    private sealed class LayoutState
    {
        private readonly ReportDefinition _definition;
        private readonly ReportDataSource _dataSource;
        private readonly ReportRenderOptions _options;
        private readonly List<ReportBand> _pageHeaders;
        private readonly List<ReportBand> _pageFooters;
        private readonly List<ActiveGroupHeader> _repeatingHeaders = new();
        private readonly double _pageHeaderHeightMm;
        private readonly double _pageFooterHeightMm;
        private int _globalRowNumber;
        private int _subreportDepth;
        private bool _inHeaderRepeat;

        public ReportPageSettings PageSettings { get; }
        public double PageWidthMm { get; }
        public double PageHeightMm { get; }
        public double ContentLeftMm { get; }
        public double ContentTopMm { get; }
        public double ContentBottomMm { get; }
        public double ContentWidthMm { get; }
        public double BodyMaxHeightMm { get; }
        public double CursorYMm { get; set; }
        public PageBuilder CurrentPage { get; private set; } = null!;
        public List<PageBuilder> Pages { get; } = new();
        public List<DeferredTextBinding> DeferredTexts { get; } = new();
        public List<string> Warnings { get; } = new();
        public Dictionary<string, object?> Parameters { get; }
        public DateTimeOffset PrintDate { get; }

        public LayoutState(
            ReportDefinition definition,
            ReportDataSource dataSource,
            ReportRenderOptions options,
            RenderedBackgroundForm? backgroundForm,
            bool calibrationCrosshairs)
        {
            _definition = definition;
            _dataSource = dataSource;
            _options = options;
            _ = backgroundForm;
            _ = calibrationCrosshairs;

            PageSettings = definition.PageSettings.Clone();
            (PageWidthMm, PageHeightMm) = PageSettings.GetDimensionsMm();
            ContentLeftMm = Math.Max(0.0, PageSettings.Margins.LeftMm);
            ContentWidthMm = PageSettings.GetContentWidthMm();

            _pageHeaders = definition.Bands.Where(static b => b.Visible && b.Kind == ReportBandKind.PageHeader).ToList();
            _pageFooters = definition.Bands.Where(static b => b.Visible && b.Kind == ReportBandKind.PageFooter).ToList();

            _pageHeaderHeightMm = Math.Max(PageSettings.PageHeaderHeightMm, _pageHeaders.Sum(static b => Math.Max(0.0, b.HeightMm)));
            _pageFooterHeightMm = Math.Max(PageSettings.PageFooterHeightMm, _pageFooters.Sum(static b => Math.Max(0.0, b.HeightMm)));

            ContentTopMm = Math.Max(0.0, PageSettings.Margins.TopMm) + _pageHeaderHeightMm;
            ContentBottomMm = Math.Max(ContentTopMm + 1.0, PageHeightMm - Math.Max(0.0, PageSettings.Margins.BottomMm) - _pageFooterHeightMm);
            BodyMaxHeightMm = ContentBottomMm - ContentTopMm;

            Parameters = new Dictionary<string, object?>(dataSource.Parameters, StringComparer.OrdinalIgnoreCase);
            PrintDate = options.PrintDate ?? DateTimeOffset.Now;
        }

        public void StartFirstPage()
        {
            CurrentPage = new PageBuilder(1);
            Pages.Add(CurrentPage);
            CursorYMm = ContentTopMm;
            EmitPageHeaderBands();
        }

        public void StartNewPage(bool emitRepeatingGroupHeaders = true)
        {
            if (Pages.Count >= _options.MaxPages)
            {
                Warnings.Add($"Reached maximum page limit ({_options.MaxPages}). Remaining content may be truncated.");
                return;
            }

            FinalizeCurrentPageFooter();
            CurrentPage = new PageBuilder(Pages.Count + 1);
            Pages.Add(CurrentPage);
            CursorYMm = ContentTopMm;
            EmitPageHeaderBands();

            if (emitRepeatingGroupHeaders && !_inHeaderRepeat && _repeatingHeaders.Count > 0)
            {
                _inHeaderRepeat = true;
                try
                {
                    foreach (ActiveGroupHeader active in _repeatingHeaders)
                    {
                        if (CursorYMm + Math.Max(0.0, active.Band.HeightMm) > ContentBottomMm + EpsilonMm)
                        {
                            break;
                        }
                        RenderBandAt(active.Band, ContentLeftMm, CursorYMm, active.SampleRow, active.GroupRows, "Group", 0, 0, allowPageBreaks: false);
                        CursorYMm += Math.Max(0.0, active.Band.HeightMm);
                    }
                }
                finally
                {
                    _inHeaderRepeat = false;
                }
            }
        }

        public void FinalizeCurrentPageFooter()
        {
            if (CurrentPage.FooterRendered) return;
            CurrentPage.FooterRendered = true;
            double footerStartY = PageHeightMm - Math.Max(0.0, PageSettings.Margins.BottomMm) - _pageFooterHeightMm;
            double y = footerStartY;
            foreach (ReportBand band in _pageFooters)
            {
                RenderBandAt(band, ContentLeftMm, y, currentRow: null, groupRows: _dataSource.Rows, defaultScope: "Page", rowNumber: 0, groupRowNumber: 0, allowPageBreaks: false);
                y += Math.Max(0.0, band.HeightMm);
            }
        }

        private void EmitPageHeaderBands()
        {
            double y = Math.Max(0.0, PageSettings.Margins.TopMm);
            foreach (ReportBand band in _pageHeaders)
            {
                RenderBandAt(band, ContentLeftMm, y, currentRow: null, groupRows: _dataSource.Rows, defaultScope: "Page", rowNumber: 0, groupRowNumber: 0, allowPageBreaks: false);
                y += Math.Max(0.0, band.HeightMm);
            }
        }

        public void RenderGroupLevel(
            List<ReportBand> groupHeaders,
            List<ReportBand> groupFooters,
            List<ReportBand> detailBands,
            List<ReportBand> subreportBands,
            int levelIndex,
            IReadOnlyList<IReportRow> rows)
        {
            ReportBand header = groupHeaders[levelIndex];
            ReportBand? footer = FindMatchingFooter(groupFooters, header);
            List<KeyValuePair<string, List<IReportRow>>> groups = GroupRows(rows, header.GroupExpression, header.SortAscending);

            foreach (KeyValuePair<string, List<IReportRow>> group in groups)
            {
                IReadOnlyList<IReportRow> groupRows = group.Value;
                IReportRow? sampleRow = groupRows.Count > 0 ? groupRows[0] : null;

                if (header.PageBreakBefore && CursorYMm > ContentTopMm + EpsilonMm)
                {
                    StartNewPage(emitRepeatingGroupHeaders: true);
                }

                // Render group header
                RenderBand(header, sampleRow, groupRows, "Group", allowTableSingleExpand: true);

                var active = header.RepeatOnEveryPage ? new ActiveGroupHeader(header, sampleRow, groupRows) : null;
                if (active is not null) _repeatingHeaders.Add(active);

                if (levelIndex + 1 < groupHeaders.Count)
                {
                    RenderGroupLevel(groupHeaders, groupFooters, detailBands, subreportBands, levelIndex + 1, groupRows);
                }
                else
                {
                    RenderDetailAndSubreports(detailBands, subreportBands, groupRows, groupRows, isGrouped: true);
                }

                if (active is not null) _repeatingHeaders.Remove(active);

                if (footer is not null)
                {
                    RenderBand(footer, sampleRow, groupRows, "Group", allowTableSingleExpand: true);
                }

                if (header.PageBreakAfter)
                {
                    StartNewPage(emitRepeatingGroupHeaders: true);
                }
            }
        }

        public void RenderDetailAndSubreports(
            List<ReportBand> detailBands,
            List<ReportBand> subreportBands,
            IReadOnlyList<IReportRow> scopeRows,
            IReadOnlyList<IReportRow> groupRows,
            bool isGrouped)
        {
            // Handle table-only detail band without repeating the whole table per row.
            bool singleTableOnlyDetail = detailBands.Count == 1
                                         && detailBands[0].Elements.Count > 0
                                         && detailBands[0].Elements.All(static e => e.Kind == ReportElementKind.Table && string.IsNullOrWhiteSpace(e.TableDataKey));

            if (singleTableOnlyDetail)
            {
                ReportBand tb = detailBands[0];
                RenderBand(tb, scopeRows.FirstOrDefault(), groupRows, isGrouped ? "Group" : "Report", allowTableSingleExpand: true);
                foreach (ReportBand subBand in subreportBands)
                {
                    RenderSubreportBand(subBand, null, _dataSource, groupRows);
                }
                return;
            }

            if (scopeRows.Count == 0 && subreportBands.Count > 0)
            {
                foreach (ReportBand subBand in subreportBands)
                {
                    RenderSubreportBand(subBand, null, _dataSource, groupRows);
                }
                return;
            }

            for (int r = 0; r < scopeRows.Count; r++)
            {
                IReportRow row = scopeRows[r];
                _globalRowNumber++;
                int groupRowNumber = r + 1;

                foreach (ReportBand detail in detailBands)
                {
                    if (detail.PageBreakBefore && CursorYMm > ContentTopMm + EpsilonMm)
                    {
                        StartNewPage(emitRepeatingGroupHeaders: true);
                    }

                    double height = Math.Max(0.0, detail.HeightMm);
                    bool hasDynamicTable = detail.Elements.Any(static e => e.Kind == ReportElementKind.Table && e.Visible);

                    if (!hasDynamicTable && height > 0 && CursorYMm + height > ContentBottomMm + EpsilonMm && CursorYMm > ContentTopMm + EpsilonMm)
                    {
                        StartNewPage(emitRepeatingGroupHeaders: true);
                    }
                    else if (detail.KeepTogether && height <= BodyMaxHeightMm && CursorYMm + height > ContentBottomMm + EpsilonMm && CursorYMm > ContentTopMm + EpsilonMm)
                    {
                        StartNewPage(emitRepeatingGroupHeaders: true);
                    }

                    CurrentPage.RowsOnPage.Add(row);
                    double consumed = RenderBandAt(detail, ContentLeftMm, CursorYMm, row, groupRows, isGrouped ? "Group" : "Report", _globalRowNumber, groupRowNumber, allowPageBreaks: true);
                    CursorYMm += Math.Max(height, consumed);

                    if (detail.PageBreakAfter)
                    {
                        StartNewPage(emitRepeatingGroupHeaders: true);
                    }
                }

                foreach (ReportBand subBand in subreportBands)
                {
                    RenderSubreportBand(subBand, row, _dataSource, groupRows);
                }
            }
        }

        public void RenderBand(
            ReportBand band,
            IReportRow? currentRow,
            IReadOnlyList<IReportRow> groupRows,
            string defaultScope,
            bool allowTableSingleExpand)
        {
            if (band.PageBreakBefore && CursorYMm > ContentTopMm + EpsilonMm)
            {
                StartNewPage(emitRepeatingGroupHeaders: band.Kind != ReportBandKind.ReportFooter);
            }

            double height = Math.Max(0.0, band.HeightMm);
            if ((band.KeepTogether || !band.Elements.Any(static e => e.Kind == ReportElementKind.Table))
                && height <= BodyMaxHeightMm
                && CursorYMm + height > ContentBottomMm + EpsilonMm
                && CursorYMm > ContentTopMm + EpsilonMm)
            {
                StartNewPage(emitRepeatingGroupHeaders: band.Kind is not ReportBandKind.ReportHeader and not ReportBandKind.ReportFooter);
            }

            _ = allowTableSingleExpand;
            double consumed = RenderBandAt(band, ContentLeftMm, CursorYMm, currentRow, groupRows, defaultScope, _globalRowNumber, 0, allowPageBreaks: true);
            CursorYMm += Math.Max(height, consumed);

            if (band.PageBreakAfter)
            {
                StartNewPage(emitRepeatingGroupHeaders: band.Kind is not ReportBandKind.ReportFooter);
            }
        }

        private double RenderBandAt(
            ReportBand band,
            double originXMm,
            double originYMm,
            IReportRow? currentRow,
            IReadOnlyList<IReportRow> groupRows,
            string defaultScope,
            int rowNumber,
            int groupRowNumber,
            bool allowPageBreaks)
        {
            double bandW = ContentWidthMm;
            double bandH = Math.Max(0.0, band.HeightMm);
            if ((!string.IsNullOrWhiteSpace(band.BackgroundColor) || (!string.IsNullOrWhiteSpace(band.BorderColor) && band.BorderWidthMm > 0)) && bandH > 0)
            {
                CurrentPage.Primitives.Add(new RenderedRect(
                    band.Kind,
                    band.Id,
                    originXMm,
                    originYMm,
                    bandW,
                    bandH,
                    band.BackgroundColor,
                    band.BorderColor,
                    band.BorderWidthMm));
            }

            double maxConsumed = bandH;
            var ctx = new ReportExpressionContext
            {
                CurrentRow = currentRow,
                GroupRows = groupRows,
                ReportRows = _dataSource.Rows,
                PageRows = CurrentPage.RowsOnPage,
                Parameters = Parameters,
                PageNumber = CurrentPage.PageNumber,
                TotalPages = 1,
                RowNumber = rowNumber,
                GroupRowNumber = groupRowNumber,
                PrintDate = PrintDate,
                DefaultAggregateScope = defaultScope,
                Culture = _options.Culture,
            };

            foreach (ReportElement el in band.Elements)
            {
                if (!el.Visible) continue;
                if (!string.IsNullOrWhiteSpace(el.VisibleExpression))
                {
                    object? visVal = ReportExpressionEvaluator.Evaluate(el.VisibleExpression, ctx, Warnings);
                    if (!ReportExpressionEvaluator.ToBoolean(visVal)) continue;
                }

                double ex = originXMm + el.XMm;
                double ey = originYMm + el.YMm;

                switch (el.Kind)
                {
                    case ReportElementKind.Text:
                    {
                        string raw = el.Text ?? string.Empty;
                        bool deferred = ReportExpressionEvaluator.TemplateRequiresSecondPass(raw);
                        string text = deferred ? raw : ReportExpressionEvaluator.EvaluateTemplate(raw, ctx, Warnings);
                        var prim = new RenderedText(
                            band.Kind, el.Id, ex, ey, el.WidthMm, el.HeightMm, text,
                            el.FontFamily, el.FontSizePt, el.Bold, el.Italic, el.Underline,
                            el.ForegroundColor, el.BackgroundColor, el.BorderColor, el.BorderWidthMm,
                            el.Align, el.VerticalAlign, el.PaddingMm, el.WordWrap);
                        CurrentPage.Primitives.Add(prim);
                        if (deferred)
                        {
                            DeferredTexts.Add(new DeferredTextBinding(CurrentPage, prim, raw, null, true, currentRow, groupRows, rowNumber, groupRowNumber, defaultScope));
                        }
                        break;
                    }
                    case ReportElementKind.Field:
                    {
                        string expr = el.Expression ?? el.Text ?? string.Empty;
                        bool deferred = ReportExpressionEvaluator.RequiresSecondPass(expr);
                        string text = deferred ? string.Empty : ReportExpressionEvaluator.EvaluateFormatted(expr, ctx, el.Format, Warnings);
                        var prim = new RenderedText(
                            band.Kind, el.Id, ex, ey, el.WidthMm, el.HeightMm, text,
                            el.FontFamily, el.FontSizePt, el.Bold, el.Italic, el.Underline,
                            el.ForegroundColor, el.BackgroundColor, el.BorderColor, el.BorderWidthMm,
                            el.Align, el.VerticalAlign, el.PaddingMm, el.WordWrap);
                        CurrentPage.Primitives.Add(prim);
                        if (deferred)
                        {
                            DeferredTexts.Add(new DeferredTextBinding(CurrentPage, prim, expr, el.Format, false, currentRow, groupRows, rowNumber, groupRowNumber, defaultScope));
                        }
                        break;
                    }
                    case ReportElementKind.Line:
                    {
                        (double x1, double y1, double x2, double y2) = el.LineOrientation switch
                        {
                            ReportLineOrientation.Vertical => (ex, ey, ex, ey + el.HeightMm),
                            ReportLineOrientation.DiagonalDown => (ex, ey, ex + el.WidthMm, ey + el.HeightMm),
                            ReportLineOrientation.DiagonalUp => (ex, ey + el.HeightMm, ex + el.WidthMm, ey),
                            _ => (ex, ey + el.HeightMm * 0.5, ex + el.WidthMm, ey + el.HeightMm * 0.5),
                        };
                        CurrentPage.Primitives.Add(new RenderedLine(
                            band.Kind, el.Id, x1, y1, x2, y2, el.ForegroundColor, Math.Max(0.1, el.StrokeWidthMm), el.Dashed));
                        break;
                    }
                    case ReportElementKind.Rect:
                    {
                        CurrentPage.Primitives.Add(new RenderedRect(
                            band.Kind, el.Id, ex, ey, el.WidthMm, el.HeightMm,
                            el.BackgroundColor, el.BorderColor ?? el.ForegroundColor,
                            el.BorderWidthMm > 0 ? el.BorderWidthMm : 0.25, el.CornerRadiusMm));
                        break;
                    }
                    case ReportElementKind.CheckBox:
                    {
                        bool isChecked = !string.IsNullOrWhiteSpace(el.Expression)
                            ? ReportExpressionEvaluator.ToBoolean(ReportExpressionEvaluator.Evaluate(el.Expression, ctx, Warnings))
                            : el.Checked;
                        CurrentPage.Primitives.Add(new RenderedCheckBox(
                            band.Kind, el.Id, ex, ey, el.WidthMm, el.HeightMm,
                            isChecked, el.Text, el.FontSizePt, el.ForegroundColor,
                            el.BorderColor ?? el.ForegroundColor, el.BorderWidthMm > 0 ? el.BorderWidthMm : 0.3));
                        break;
                    }
                    case ReportElementKind.Barcode:
                    {
                        string payload = !string.IsNullOrWhiteSpace(el.Expression)
                            ? ReportExpressionEvaluator.EvaluateFormatted(el.Expression, ctx, el.Format, Warnings)
                            : (el.Text ?? string.Empty);
                        ReportBarcodeHelper.EncodedBarcode encoded = ReportBarcodeHelper.Encode(el.BarcodeType, payload);
                        if (!encoded.Success && !string.IsNullOrEmpty(encoded.Error))
                        {
                            Warnings.Add($"Barcode '{el.Name}': {encoded.Error}");
                        }
                        CurrentPage.Primitives.Add(new RenderedBarcode(
                            band.Kind, el.Id, ex, ey, el.WidthMm, el.HeightMm,
                            el.BarcodeType, payload, encoded.DisplayText, el.BarcodeShowText,
                            encoded.Modules, encoded.Width, encoded.Height,
                            el.ForegroundColor, el.BackgroundColor ?? "#FFFFFF"));
                        break;
                    }
                    case ReportElementKind.Image:
                    {
                        string? base64 = el.ImageBase64;
                        if (string.IsNullOrWhiteSpace(base64) && !string.IsNullOrWhiteSpace(el.Expression))
                        {
                            base64 = ReportExpressionEvaluator.EvaluateFormatted(el.Expression, ctx, null, Warnings);
                        }
                        byte[]? bytes = TryDecodeBase64(base64);
                        string mime = string.IsNullOrWhiteSpace(el.ImageMimeType) ? "image/png" : el.ImageMimeType;
                        CurrentPage.Primitives.Add(new RenderedImage(
                            band.Kind, el.Id, ex, ey, el.WidthMm, el.HeightMm,
                            bytes, base64, mime, el.Text ?? el.ImageDataUri, el.PreserveAspectRatio));
                        break;
                    }
                    case ReportElementKind.Table:
                    {
                        double endY = RenderTableElement(band.Kind, el, ex, ey, currentRow, groupRows, defaultScope, allowPageBreaks);
                        maxConsumed = Math.Max(maxConsumed, endY - originYMm);
                        break;
                    }
                    case ReportElementKind.Chart:
                    {
                        RenderChartElement(band.Kind, el, ex, ey, currentRow, groupRows, defaultScope);
                        break;
                    }
                    case ReportElementKind.Custom:
                    {
                        RenderCustomElement(band.Kind, el, ex, ey, ctx);
                        break;
                    }
                }
            }

            return maxConsumed;
        }

        private static readonly string[] s_chartPalette =
        [
            "#2563EB", "#0EA5E9", "#10B981", "#F59E0B",
            "#EF4444", "#8B5CF6", "#EC4899", "#14B8A6",
        ];

        private void RenderChartElement(
            ReportBandKind bandKind,
            ReportElement el,
            double xMm,
            double yMm,
            IReportRow? currentRow,
            IReadOnlyList<IReportRow> groupRows,
            string defaultScope)
        {
            double w = Math.Max(12.0, el.WidthMm);
            double h = Math.Max(12.0, el.HeightMm);
            string bg = el.BackgroundColor ?? "#FFFFFF";
            string border = el.BorderColor ?? "#CBD5E1";
            double borderW = el.BorderWidthMm > 0 ? el.BorderWidthMm : 0.25;

            CurrentPage.Primitives.Add(new RenderedRect(
                bandKind, el.Id, xMm, yMm, w, h, bg, border, borderW, el.CornerRadiusMm));

            double innerPad = Math.Max(2.0, el.PaddingMm);
            double plotTop = yMm + innerPad;

            if (!string.IsNullOrWhiteSpace(el.ChartTitle))
            {
                double titleH = 5.5;
                CurrentPage.Primitives.Add(new RenderedText(
                    bandKind, el.Id, xMm + innerPad, plotTop, w - innerPad * 2.0, titleH,
                    el.ChartTitle, el.FontFamily, Math.Max(7.5, el.FontSizePt), bold: true,
                    foregroundColor: el.ForegroundColor, align: ReportHorizontalAlign.Left,
                    verticalAlign: ReportVerticalAlign.Middle, paddingMm: 0.4, wordWrap: false));
                plotTop += titleH + 1.0;
            }

            IReadOnlyList<IReportRow> rows = !string.IsNullOrWhiteSpace(el.ChartDataKey)
                ? _dataSource.ResolveSubDataset(el.ChartDataKey, currentRow).Rows
                : (groupRows.Count > 0 ? groupRows : _dataSource.Rows);

            string labelExpr = !string.IsNullOrWhiteSpace(el.ChartLabelExpression) ? el.ChartLabelExpression : "[Name]";
            string valueExpr = !string.IsNullOrWhiteSpace(el.ChartValueExpression) ? el.ChartValueExpression : "[Amount]";

            var points = new List<(string Label, double Value)>(rows.Count);
            for (int i = 0; i < rows.Count; i++)
            {
                var rowCtx = new ReportExpressionContext
                {
                    CurrentRow = rows[i],
                    GroupRows = rows,
                    ReportRows = _dataSource.Rows,
                    PageRows = CurrentPage.RowsOnPage,
                    Parameters = Parameters,
                    PageNumber = CurrentPage.PageNumber,
                    TotalPages = 1,
                    RowNumber = i + 1,
                    GroupRowNumber = i + 1,
                    PrintDate = PrintDate,
                    DefaultAggregateScope = defaultScope,
                    Culture = _options.Culture,
                };
                string lbl = ReportExpressionEvaluator.EvaluateFormatted(labelExpr, rowCtx, null, Warnings);
                object? rawVal = ReportExpressionEvaluator.Evaluate(valueExpr, rowCtx, Warnings);
                double num = ToChartDouble(rawVal);
                if (double.IsFinite(num))
                {
                    points.Add((string.IsNullOrWhiteSpace(lbl) ? $"#{i + 1}" : lbl, num));
                }
            }

            double plotLeft = xMm + innerPad + 1.5;
            double plotRight = xMm + w - innerPad - 1.5;
            double plotBottom = yMm + h - innerPad;
            double plotW = Math.Max(6.0, plotRight - plotLeft);
            double plotH = Math.Max(6.0, plotBottom - plotTop);

            if (points.Count == 0)
            {
                CurrentPage.Primitives.Add(new RenderedText(
                    bandKind, el.Id, plotLeft, plotTop, plotW, plotH,
                    "No chart data", el.FontFamily, 8.0, foregroundColor: "#64748B",
                    align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle));
                return;
            }

            string primaryColor = !string.IsNullOrWhiteSpace(el.ChartSeriesColor) ? el.ChartSeriesColor : s_chartPalette[0];

            switch (el.ChartKind)
            {
                case ReportChartKind.Line:
                {
                    double labelBandH = 4.5;
                    double valueHeadH = 3.5;
                    double chartTop = plotTop + valueHeadH;
                    double chartBottom = Math.Max(chartTop + 4.0, plotBottom - labelBandH);
                    double chartH = chartBottom - chartTop;

                    double minVal = points.Min(static p => p.Value);
                    double maxVal = points.Max(static p => p.Value);
                    double minBound = Math.Min(0.0, minVal);
                    double range = Math.Max(1e-6, maxVal - minBound);

                    // Axes
                    CurrentPage.Primitives.Add(new RenderedLine(bandKind, el.Id, plotLeft, chartBottom, plotRight, chartBottom, "#94A3B8", 0.25));
                    CurrentPage.Primitives.Add(new RenderedLine(bandKind, el.Id, plotLeft, chartTop, plotLeft, chartBottom, "#94A3B8", 0.25));

                    double stepX = points.Count > 1 ? plotW / (points.Count - 1) : 0.0;
                    double prevX = 0.0;
                    double prevY = 0.0;
                    double slotW = Math.Max(6.0, plotW / points.Count);

                    for (int i = 0; i < points.Count; i++)
                    {
                        double px = points.Count > 1 ? plotLeft + i * stepX : plotLeft + plotW * 0.5;
                        double ratio = (points[i].Value - minBound) / range;
                        double py = chartBottom - ratio * chartH;

                        if (i > 0)
                        {
                            CurrentPage.Primitives.Add(new RenderedLine(bandKind, el.Id, prevX, prevY, px, py, primaryColor, 0.55));
                        }
                        CurrentPage.Primitives.Add(new RenderedRect(bandKind, el.Id, px - 0.9, py - 0.9, 1.8, 1.8, primaryColor, "#FFFFFF", 0.2));

                        double lblX = Math.Clamp(px - slotW * 0.5, plotLeft, Math.Max(plotLeft, plotRight - slotW));
                        CurrentPage.Primitives.Add(new RenderedText(
                            bandKind, el.Id, lblX, Math.Max(plotTop, py - 4.0), slotW, 3.5,
                            points[i].Value.ToString(el.Format ?? "0.##", _options.Culture),
                            el.FontFamily, 6.5, foregroundColor: "#334155",
                            align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle,
                            paddingMm: 0.1, wordWrap: false));
                        CurrentPage.Primitives.Add(new RenderedText(
                            bandKind, el.Id, lblX, chartBottom + 0.4, slotW, labelBandH - 0.4,
                            points[i].Label, el.FontFamily, 6.5, foregroundColor: "#475569",
                            align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle,
                            paddingMm: 0.1, wordWrap: false));

                        prevX = px;
                        prevY = py;
                    }
                    break;
                }
                case ReportChartKind.Pie:
                {
                    double total = points.Sum(static p => Math.Max(0.0, p.Value));
                    if (total <= 0.0) total = 1.0;

                    double barH = Math.Min(8.0, Math.Max(4.5, plotH * 0.28));
                    double curX = plotLeft;
                    for (int i = 0; i < points.Count; i++)
                    {
                        double share = Math.Max(0.0, points[i].Value) / total;
                        double segW = i == points.Count - 1 ? Math.Max(0.5, (plotLeft + plotW) - curX) : Math.Max(0.5, plotW * share);
                        string color = i == 0 && !string.IsNullOrWhiteSpace(el.ChartSeriesColor)
                            ? el.ChartSeriesColor
                            : s_chartPalette[i % s_chartPalette.Length];
                        CurrentPage.Primitives.Add(new RenderedRect(bandKind, el.Id, curX, plotTop, segW, barH, color, "#FFFFFF", 0.2));
                        curX += segW;
                    }

                    double legendTop = plotTop + barH + 2.0;
                    double rowH = 4.2;
                    int maxRows = Math.Max(1, (int)Math.Floor((plotBottom - legendTop) / rowH));
                    int count = Math.Min(points.Count, maxRows);
                    for (int i = 0; i < count; i++)
                    {
                        double ry = legendTop + i * rowH;
                        double pct = (Math.Max(0.0, points[i].Value) / total) * 100.0;
                        string color = i == 0 && !string.IsNullOrWhiteSpace(el.ChartSeriesColor)
                            ? el.ChartSeriesColor
                            : s_chartPalette[i % s_chartPalette.Length];
                        CurrentPage.Primitives.Add(new RenderedRect(bandKind, el.Id, plotLeft, ry + 0.8, 2.6, 2.6, color, null, 0.0, 0.4));
                        string line = $"{points[i].Label}: {points[i].Value.ToString(el.Format ?? "0.##", _options.Culture)} ({pct.ToString("0.0", _options.Culture)}%)";
                        CurrentPage.Primitives.Add(new RenderedText(
                            bandKind, el.Id, plotLeft + 3.6, ry, Math.Max(4.0, plotW - 3.6), rowH,
                            line, el.FontFamily, 7.0, foregroundColor: el.ForegroundColor,
                            align: ReportHorizontalAlign.Left, verticalAlign: ReportVerticalAlign.Middle,
                            paddingMm: 0.2, wordWrap: false));
                    }
                    break;
                }
                default: // ReportChartKind.Bar
                {
                    double labelBandH = 4.5;
                    double valueHeadH = 3.8;
                    double chartTop = plotTop + valueHeadH;
                    double chartBottom = Math.Max(chartTop + 4.0, plotBottom - labelBandH);
                    double chartH = chartBottom - chartTop;

                    double maxVal = Math.Max(1e-6, points.Max(static p => Math.Max(0.0, p.Value)));

                    // Axes
                    CurrentPage.Primitives.Add(new RenderedLine(bandKind, el.Id, plotLeft, chartBottom, plotRight, chartBottom, "#94A3B8", 0.25));
                    CurrentPage.Primitives.Add(new RenderedLine(bandKind, el.Id, plotLeft, chartTop, plotLeft, chartBottom, "#94A3B8", 0.25));

                    double slotW = plotW / points.Count;
                    double barW = Math.Max(1.5, Math.Min(18.0, slotW * 0.62));
                    for (int i = 0; i < points.Count; i++)
                    {
                        double ratio = Math.Clamp(Math.Max(0.0, points[i].Value) / maxVal, 0.0, 1.0);
                        double bh = Math.Max(0.6, ratio * chartH);
                        double bx = plotLeft + i * slotW + (slotW - barW) * 0.5;
                        double by = chartBottom - bh;
                        string barColor = !string.IsNullOrWhiteSpace(el.ChartSeriesColor)
                            ? el.ChartSeriesColor
                            : s_chartPalette[i % s_chartPalette.Length];

                        CurrentPage.Primitives.Add(new RenderedRect(bandKind, el.Id, bx, by, barW, bh, barColor, null, 0.0, 0.4));
                        CurrentPage.Primitives.Add(new RenderedText(
                            bandKind, el.Id, plotLeft + i * slotW, Math.Max(plotTop, by - 3.8), slotW, 3.6,
                            points[i].Value.ToString(el.Format ?? "0.##", _options.Culture),
                            el.FontFamily, 6.5, foregroundColor: "#334155",
                            align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle,
                            paddingMm: 0.1, wordWrap: false));
                        CurrentPage.Primitives.Add(new RenderedText(
                            bandKind, el.Id, plotLeft + i * slotW, chartBottom + 0.4, slotW, labelBandH - 0.4,
                            points[i].Label, el.FontFamily, 6.5, foregroundColor: "#475569",
                            align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle,
                            paddingMm: 0.1, wordWrap: false));
                    }
                    break;
                }
            }
        }

        private void RenderCustomElement(
            ReportBandKind bandKind,
            ReportElement el,
            double xMm,
            double yMm,
            ReportExpressionContext exprCtx)
        {
            string? key = el.CustomTypeKey;
            IReportCustomElementRenderer? renderer = _options.CustomElementRegistry?.TryResolve(key)
                                                     ?? ReportCustomElementRegistry.Shared.TryResolve(key);
            if (renderer is not null)
            {
                var customCtx = new ReportCustomElementRenderContext(
                    el, bandKind, xMm, yMm, el.WidthMm, el.HeightMm,
                    exprCtx, _dataSource, CurrentPage.Primitives, Warnings);
                renderer.Render(customCtx);
                return;
            }

            string displayKey = string.IsNullOrWhiteSpace(key) ? el.Name : key;
            Warnings.Add($"Custom report element '{el.Name}' references unregistered type key '{displayKey}'.");
            CurrentPage.Primitives.Add(new RenderedRect(
                bandKind, el.Id, xMm, yMm, el.WidthMm, el.HeightMm,
                el.BackgroundColor ?? "#F8FAFC", el.BorderColor ?? "#94A3B8",
                el.BorderWidthMm > 0 ? el.BorderWidthMm : 0.3, el.CornerRadiusMm));
            CurrentPage.Primitives.Add(new RenderedText(
                bandKind, el.Id, xMm, yMm, el.WidthMm, el.HeightMm,
                $"[Custom: {displayKey}]", el.FontFamily, Math.Max(7.0, el.FontSizePt - 1.0),
                italic: true, foregroundColor: "#64748B",
                align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle));
        }

        private static double ToChartDouble(object? value) => value switch
        {
            null => double.NaN,
            double d => d,
            float f => f,
            decimal dec => (double)dec,
            int i => i,
            long l => l,
            short s => s,
            byte b => b,
            string str when double.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out double p) => p,
            IConvertible c => TryConvertDouble(c),
            _ => double.NaN,
        };

        private static double TryConvertDouble(IConvertible c)
        {
            try { return c.ToDouble(CultureInfo.InvariantCulture); }
            catch { return double.NaN; }
        }

        private double RenderTableElement(
            ReportBandKind bandKind,
            ReportElement table,
            double startXMm,
            double startYMm,
            IReportRow? currentRow,
            IReadOnlyList<IReportRow> groupRows,
            string defaultScope,
            bool allowPageBreaks)
        {
            if (table.TableColumns.Count == 0) return startYMm;

            IReadOnlyList<IReportRow> rows = !string.IsNullOrWhiteSpace(table.TableDataKey)
                ? _dataSource.ResolveSubDataset(table.TableDataKey, currentRow).Rows
                : groupRows;

            double headerH = Math.Max(4.0, table.TableHeaderHeightMm);
            double rowH = Math.Max(4.0, table.TableRowHeightMm);
            double borderW = table.BorderWidthMm > 0 ? table.BorderWidthMm : 0.2;
            string borderCol = table.BorderColor ?? "#CBD5E1";

            double y = startYMm;
            if (allowPageBreaks && y + headerH > ContentBottomMm + EpsilonMm && y > ContentTopMm + EpsilonMm)
            {
                StartNewPage(emitRepeatingGroupHeaders: true);
                y = CursorYMm;
            }

            void EmitHeaderRow(double rowY)
            {
                double x = startXMm;
                for (int c = 0; c < table.TableColumns.Count; c++)
                {
                    ReportTableColumn col = table.TableColumns[c];
                    CurrentPage.Primitives.Add(new RenderedText(
                        bandKind, table.Id, x, rowY, col.WidthMm, headerH, col.Header,
                        table.FontFamily, Math.Max(6.5, table.FontSizePt), bold: true,
                        foregroundColor: table.ForegroundColor,
                        backgroundColor: table.TableHeaderBackgroundColor,
                        borderColor: borderCol,
                        borderWidthMm: borderW,
                        align: col.Align,
                        verticalAlign: ReportVerticalAlign.Middle,
                        paddingMm: 1.2));
                    x += col.WidthMm;
                }
            }

            EmitHeaderRow(y);
            y += headerH;

            for (int r = 0; r < rows.Count; r++)
            {
                if (allowPageBreaks && y + rowH > ContentBottomMm + EpsilonMm && y > ContentTopMm + EpsilonMm)
                {
                    StartNewPage(emitRepeatingGroupHeaders: true);
                    y = CursorYMm;
                    if (table.RepeatHeaderOnNewPage)
                    {
                        EmitHeaderRow(y);
                        y += headerH;
                    }
                }

                IReportRow row = rows[r];
                CurrentPage.RowsOnPage.Add(row);
                var rowCtx = new ReportExpressionContext
                {
                    CurrentRow = row,
                    GroupRows = rows,
                    ReportRows = _dataSource.Rows,
                    PageRows = CurrentPage.RowsOnPage,
                    Parameters = Parameters,
                    PageNumber = CurrentPage.PageNumber,
                    TotalPages = 1,
                    RowNumber = r + 1,
                    GroupRowNumber = r + 1,
                    PrintDate = PrintDate,
                    DefaultAggregateScope = defaultScope,
                    Culture = _options.Culture,
                };

                string? rowBg = (r % 2 == 1) ? table.TableZebraBackgroundColor : null;
                double x = startXMm;
                for (int c = 0; c < table.TableColumns.Count; c++)
                {
                    ReportTableColumn col = table.TableColumns[c];
                    string text = ReportExpressionEvaluator.EvaluateFormatted(col.Expression, rowCtx, col.Format, Warnings);
                    CurrentPage.Primitives.Add(new RenderedText(
                        bandKind, table.Id, x, y, col.WidthMm, rowH, text,
                        table.FontFamily, Math.Max(6.5, table.FontSizePt - 0.5), bold: false,
                        foregroundColor: table.ForegroundColor,
                        backgroundColor: rowBg,
                        borderColor: borderCol,
                        borderWidthMm: borderW,
                        align: col.Align,
                        verticalAlign: ReportVerticalAlign.Middle,
                        paddingMm: 1.2));
                    x += col.WidthMm;
                }
                y += rowH;
            }

            if (table.TableShowFooter && table.TableColumns.Any(static c => !string.IsNullOrWhiteSpace(c.FooterExpression)))
            {
                if (allowPageBreaks && y + headerH > ContentBottomMm + EpsilonMm && y > ContentTopMm + EpsilonMm)
                {
                    StartNewPage(emitRepeatingGroupHeaders: true);
                    y = CursorYMm;
                }

                var footCtx = new ReportExpressionContext
                {
                    GroupRows = rows,
                    ReportRows = rows,
                    PageRows = CurrentPage.RowsOnPage,
                    Parameters = Parameters,
                    PageNumber = CurrentPage.PageNumber,
                    TotalPages = 1,
                    PrintDate = PrintDate,
                    DefaultAggregateScope = "Group",
                    Culture = _options.Culture,
                };

                double x = startXMm;
                for (int c = 0; c < table.TableColumns.Count; c++)
                {
                    ReportTableColumn col = table.TableColumns[c];
                    string text = !string.IsNullOrWhiteSpace(col.FooterExpression)
                        ? ReportExpressionEvaluator.EvaluateFormatted(col.FooterExpression, footCtx, col.Format, Warnings)
                        : (c == 0 ? "Total" : string.Empty);
                    CurrentPage.Primitives.Add(new RenderedText(
                        bandKind, table.Id, x, y, col.WidthMm, headerH, text,
                        table.FontFamily, Math.Max(6.5, table.FontSizePt - 0.5), bold: true,
                        foregroundColor: table.ForegroundColor,
                        backgroundColor: table.TableHeaderBackgroundColor,
                        borderColor: borderCol,
                        borderWidthMm: borderW,
                        align: col.Align,
                        verticalAlign: ReportVerticalAlign.Middle,
                        paddingMm: 1.2));
                    x += col.WidthMm;
                }
                y += headerH;
            }

            return y;
        }

        private void RenderSubreportBand(ReportBand subBand, IReportRow? parentRow, ReportDataSource parentDs, IReadOnlyList<IReportRow> groupRows)
        {
            if (subBand.SubreportDefinition is null) return;
            if (_subreportDepth >= _options.MaxSubreportDepth)
            {
                Warnings.Add($"Subreport '{subBand.Name}' exceeded maximum nesting depth ({_options.MaxSubreportDepth}).");
                return;
            }

            ReportDataSource childDs = parentDs.ResolveSubDataset(subBand.SubreportDataKey, parentRow);
            if (subBand.PageBreakBefore && CursorYMm > ContentTopMm + EpsilonMm)
            {
                StartNewPage(emitRepeatingGroupHeaders: true);
            }

            _subreportDepth++;
            try
            {
                ReportDefinition child = subBand.SubreportDefinition;
                foreach (ReportBand b in child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.ReportHeader))
                {
                    RenderBand(b, parentRow, childDs.Rows, "Group", allowTableSingleExpand: true);
                }

                var childGroups = child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.GroupHeader).OrderBy(static x => x.GroupLevel).ToList();
                var childFooters = child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.GroupFooter).ToList();
                var childDetails = child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.Detail).ToList();
                var childSubs = child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.Subreport).ToList();
                var childCrossTabs = child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.CrossTab).ToList();

                if (childGroups.Count > 0)
                {
                    RenderGroupLevel(childGroups, childFooters, childDetails, childSubs, 0, childDs.Rows);
                }
                else
                {
                    RenderDetailAndSubreports(childDetails, childSubs, childDs.Rows, childDs.Rows, isGrouped: true);
                }

                foreach (ReportBand ct in childCrossTabs)
                {
                    RenderCrossTabBand(ct, childDs, childDs.Rows);
                }

                foreach (ReportBand b in child.Bands.Where(static x => x.Visible && x.Kind == ReportBandKind.ReportFooter))
                {
                    RenderBand(b, parentRow, childDs.Rows, "Group", allowTableSingleExpand: true);
                }
            }
            finally
            {
                _subreportDepth--;
                _ = groupRows;
            }

            if (subBand.PageBreakAfter)
            {
                StartNewPage(emitRepeatingGroupHeaders: true);
            }
        }

        public void RenderCrossTabBand(ReportBand band, ReportDataSource ds, IReadOnlyList<IReportRow> fallbackRows)
        {
            CrossTabDefinition? ct = band.CrossTab;
            if (ct is null) return;

            IReadOnlyList<IReportRow> rows = !string.IsNullOrWhiteSpace(ct.DataKey)
                ? ds.ResolveSubDataset(ct.DataKey, null).Rows
                : fallbackRows;

            if (band.PageBreakBefore && CursorYMm > ContentTopMm + EpsilonMm)
            {
                StartNewPage(emitRepeatingGroupHeaders: true);
            }

            var rowKeys = new List<string>();
            var rowKeySet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var colKeys = new List<string>();
            var colKeySet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var cells = new Dictionary<(string Row, string Col), List<decimal>>();

            foreach (IReportRow row in rows)
            {
                string rk = row.TryGetValue(ct.RowField, out object? rv) ? (rv?.ToString() ?? string.Empty) : string.Empty;
                string ck = row.TryGetValue(ct.ColumnField, out object? cv) ? (cv?.ToString() ?? string.Empty) : string.Empty;
                if (rowKeySet.Add(rk)) rowKeys.Add(rk);
                if (colKeySet.Add(ck)) colKeys.Add(ck);

                var key = (rk, ck);
                if (!cells.TryGetValue(key, out List<decimal>? bucket))
                {
                    bucket = new List<decimal>();
                    cells[key] = bucket;
                }

                if (ct.Aggregate == CrossTabAggregate.Count)
                {
                    bucket.Add(1m);
                }
                else if (row.TryGetValue(ct.ValueField, out object? mv) && ReportExpressionEvaluator.TryToDecimal(mv, out decimal d))
                {
                    bucket.Add(d);
                }
            }

            double rowHdrW = Math.Max(14.0, ct.RowHeaderWidthMm);
            double colW = Math.Max(12.0, ct.ColumnWidthMm);
            double rowH = Math.Max(5.0, ct.RowHeightMm);
            double totalAvailableW = ContentWidthMm;
            int totalDataCols = colKeys.Count + (ct.ShowRowTotals ? 1 : 0);
            if (totalDataCols > 0 && rowHdrW + totalDataCols * colW > totalAvailableW)
            {
                colW = Math.Max(10.0, (totalAvailableW - rowHdrW) / totalDataCols);
            }

            void EmitHeader(double y)
            {
                double x = ContentLeftMm;
                CurrentPage.Primitives.Add(new RenderedText(
                    ReportBandKind.CrossTab, band.Id, x, y, rowHdrW, rowH, ct.CornerLabel,
                    fontSizePt: ct.FontSizePt, bold: true,
                    backgroundColor: ct.HeaderBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.25));
                x += rowHdrW;

                foreach (string ck in colKeys)
                {
                    CurrentPage.Primitives.Add(new RenderedText(
                        ReportBandKind.CrossTab, band.Id, x, y, colW, rowH, ck,
                        fontSizePt: ct.FontSizePt, bold: true,
                        backgroundColor: ct.HeaderBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.25,
                        align: ReportHorizontalAlign.Right));
                    x += colW;
                }

                if (ct.ShowRowTotals)
                {
                    CurrentPage.Primitives.Add(new RenderedText(
                        ReportBandKind.CrossTab, band.Id, x, y, colW, rowH, ct.TotalLabel,
                        fontSizePt: ct.FontSizePt, bold: true,
                        backgroundColor: ct.TotalBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.25,
                        align: ReportHorizontalAlign.Right));
                }
            }

            if (CursorYMm + rowH * 2 > ContentBottomMm + EpsilonMm && CursorYMm > ContentTopMm + EpsilonMm)
            {
                StartNewPage(emitRepeatingGroupHeaders: true);
            }

            EmitHeader(CursorYMm);
            CursorYMm += rowH;

            var colTotals = new List<decimal>[colKeys.Count];
            for (int c = 0; c < colKeys.Count; c++) colTotals[c] = new List<decimal>();
            var grandValues = new List<decimal>();

            foreach (string rk in rowKeys)
            {
                if (CursorYMm + rowH > ContentBottomMm + EpsilonMm && CursorYMm > ContentTopMm + EpsilonMm)
                {
                    StartNewPage(emitRepeatingGroupHeaders: true);
                    EmitHeader(CursorYMm);
                    CursorYMm += rowH;
                }

                double x = ContentLeftMm;
                CurrentPage.Primitives.Add(new RenderedText(
                    ReportBandKind.CrossTab, band.Id, x, CursorYMm, rowHdrW, rowH, rk,
                    fontSizePt: ct.FontSizePt, bold: true,
                    backgroundColor: "#FFFFFF", borderColor: ct.BorderColor, borderWidthMm: 0.2));
                x += rowHdrW;

                var rowValues = new List<decimal>();
                for (int c = 0; c < colKeys.Count; c++)
                {
                    List<decimal>? bucket = cells.TryGetValue((rk, colKeys[c]), out List<decimal>? b) ? b : null;
                    decimal? agg = ComputeAggregate(bucket, ct.Aggregate);
                    if (bucket is not null)
                    {
                        rowValues.AddRange(bucket);
                        colTotals[c].AddRange(bucket);
                        grandValues.AddRange(bucket);
                    }
                    string text = agg.HasValue ? FormatMeasure(agg.Value, ct.Format) : string.Empty;
                    CurrentPage.Primitives.Add(new RenderedText(
                        ReportBandKind.CrossTab, band.Id, x, CursorYMm, colW, rowH, text,
                        fontSizePt: ct.FontSizePt, borderColor: ct.BorderColor, borderWidthMm: 0.2,
                        align: ReportHorizontalAlign.Right));
                    x += colW;
                }

                if (ct.ShowRowTotals)
                {
                    decimal? rowAgg = ComputeAggregate(rowValues, ct.Aggregate);
                    string text = rowAgg.HasValue ? FormatMeasure(rowAgg.Value, ct.Format) : string.Empty;
                    CurrentPage.Primitives.Add(new RenderedText(
                        ReportBandKind.CrossTab, band.Id, x, CursorYMm, colW, rowH, text,
                        fontSizePt: ct.FontSizePt, bold: true,
                        backgroundColor: ct.TotalBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.2,
                        align: ReportHorizontalAlign.Right));
                }

                CursorYMm += rowH;
            }

            if (ct.ShowColumnTotals)
            {
                if (CursorYMm + rowH > ContentBottomMm + EpsilonMm && CursorYMm > ContentTopMm + EpsilonMm)
                {
                    StartNewPage(emitRepeatingGroupHeaders: true);
                }

                double x = ContentLeftMm;
                CurrentPage.Primitives.Add(new RenderedText(
                    ReportBandKind.CrossTab, band.Id, x, CursorYMm, rowHdrW, rowH, ct.TotalLabel,
                    fontSizePt: ct.FontSizePt, bold: true,
                    backgroundColor: ct.TotalBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.25));
                x += rowHdrW;

                for (int c = 0; c < colKeys.Count; c++)
                {
                    decimal? agg = ComputeAggregate(colTotals[c], ct.Aggregate);
                    string text = agg.HasValue ? FormatMeasure(agg.Value, ct.Format) : string.Empty;
                    CurrentPage.Primitives.Add(new RenderedText(
                        ReportBandKind.CrossTab, band.Id, x, CursorYMm, colW, rowH, text,
                        fontSizePt: ct.FontSizePt, bold: true,
                        backgroundColor: ct.TotalBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.25,
                        align: ReportHorizontalAlign.Right));
                    x += colW;
                }

                if (ct.ShowRowTotals && ct.ShowGrandTotal)
                {
                    decimal? grand = ComputeAggregate(grandValues, ct.Aggregate);
                    string text = grand.HasValue ? FormatMeasure(grand.Value, ct.Format) : string.Empty;
                    CurrentPage.Primitives.Add(new RenderedText(
                        ReportBandKind.CrossTab, band.Id, x, CursorYMm, colW, rowH, text,
                        fontSizePt: ct.FontSizePt, bold: true,
                        backgroundColor: ct.HeaderBackgroundColor, borderColor: ct.BorderColor, borderWidthMm: 0.25,
                        align: ReportHorizontalAlign.Right));
                }

                CursorYMm += rowH;
            }

            if (band.PageBreakAfter)
            {
                StartNewPage(emitRepeatingGroupHeaders: true);
            }
        }

        private string FormatMeasure(decimal value, string? format)
            => !string.IsNullOrWhiteSpace(format)
                ? value.ToString(format, _options.Culture)
                : value.ToString("0.##", _options.Culture);

        private static decimal? ComputeAggregate(List<decimal>? values, CrossTabAggregate kind)
        {
            if (values is null || values.Count == 0) return kind == CrossTabAggregate.Count ? 0m : null;
            return kind switch
            {
                CrossTabAggregate.Count => values.Count,
                CrossTabAggregate.Sum => values.Sum(),
                CrossTabAggregate.Avg => values.Average(),
                CrossTabAggregate.Min => values.Min(),
                CrossTabAggregate.Max => values.Max(),
                _ => null,
            };
        }

        private static ReportBand? FindMatchingFooter(List<ReportBand> footers, ReportBand header)
        {
            foreach (ReportBand f in footers)
            {
                if (f.GroupLevel == header.GroupLevel) return f;
            }
            if (!string.IsNullOrWhiteSpace(header.GroupExpression))
            {
                foreach (ReportBand f in footers)
                {
                    if (string.Equals(f.GroupExpression, header.GroupExpression, StringComparison.OrdinalIgnoreCase))
                    {
                        return f;
                    }
                }
            }
            return null;
        }

        private List<KeyValuePair<string, List<IReportRow>>> GroupRows(
            IReadOnlyList<IReportRow> rows,
            string? groupExpression,
            bool? sortAscending)
        {
            var map = new Dictionary<string, List<IReportRow>>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            for (int i = 0; i < rows.Count; i++)
            {
                var ctx = new ReportExpressionContext
                {
                    CurrentRow = rows[i],
                    GroupRows = rows,
                    ReportRows = _dataSource.Rows,
                    Parameters = Parameters,
                    RowNumber = i + 1,
                    PrintDate = PrintDate,
                    Culture = _options.Culture,
                };
                string key = string.IsNullOrWhiteSpace(groupExpression)
                    ? string.Empty
                    : ReportExpressionEvaluator.EvaluateFormatted(groupExpression, ctx, null, Warnings);
                if (!map.TryGetValue(key, out List<IReportRow>? list))
                {
                    list = new List<IReportRow>();
                    map[key] = list;
                    order.Add(key);
                }
                list.Add(rows[i]);
            }

            if (sortAscending.HasValue)
            {
                order.Sort(StringComparer.OrdinalIgnoreCase);
                if (!sortAscending.Value) order.Reverse();
            }

            var result = new List<KeyValuePair<string, List<IReportRow>>>(order.Count);
            foreach (string key in order)
            {
                result.Add(new KeyValuePair<string, List<IReportRow>>(key, map[key]));
            }
            return result;
        }
    }
}
