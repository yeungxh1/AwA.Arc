using System;
using System.Globalization;
using System.Text;
using AwAUI;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Reporting;

/// <summary>
/// Multi-page report preview component featuring zoom, fit-width/fit-page, page jump navigation,
/// pre-printed background form overlay toggle (套打 calibration preview), export menu (PDF/HTML/CSV/XLSX),
/// collapsible print settings panel, loading/empty/error states, ARIA semantics, and keyboard shortcuts.
/// </summary>
public sealed partial class ReportViewer : Component
{
    private readonly State<int> _currentPage = new(0);
    private readonly State<double> _zoom = new(0.85);
    private readonly State<bool> _showBackground = new(true);
    private readonly State<bool> _exportMenuOpen = new(false);
    private readonly State<bool> _printSettingsOpen = new(false);
    private readonly State<string> _statusNote = new(string.Empty);
    private readonly State<int> _renderVersion = new(0);
    private readonly State<string> _pageInputText = new("1");

    private ReportDefinition? _cachedReportDef;
    private PrintTemplateDefinition? _cachedTemplate;
    private ReportDataSource? _cachedDataSource;
    private ReportCustomElementRegistry? _cachedRegistry;
    private ReportPageSettings? _overridePageSettings;
    private double? _overrideOffsetX;
    private double? _overrideOffsetY;
    private RenderedReport? _cachedRendered;

    public ReportDefinition? Report { get; set; }
    public PrintTemplateDefinition? Template { get; set; }
    public ReportDataSource? DataSource { get; set; }
    public RenderedReport? RenderedReport { get; set; }
    /// <summary>Optional custom element renderer registry forwarded to <see cref="ReportEngine.Render"/>.</summary>
    public ReportCustomElementRegistry? CustomElementRegistry { get; set; }
    public bool Loading { get; set; }
    public string? ErrorMessage { get; set; }
    public bool ShowToolbar { get; set; } = true;
    public bool ShowPrintSettings { get; set; }
    public bool ShowCalibrationCrosshairs { get; set; }
    public double InitialZoom { get; set; } = 0.85;
    public double ViewportWidthPx { get; set; } = 960.0;
    public double ViewportHeightPx { get; set; } = 680.0;
    public Action<ReportExportFormat, byte[]>? OnExport { get; set; }
    public Action<ReportExportFormat, string>? OnExportText { get; set; }
    public Action<RenderedReport>? OnPrint { get; set; }
    public Action<int>? OnPageChanged { get; set; }
    public string? AccessibleLabel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public int CurrentPageIndex => _currentPage.Peek();
    public int CurrentPageNumber => _currentPage.Peek() + 1;
    public int TotalPages => ResolveRendered()?.TotalPages ?? 0;
    public double CurrentZoom => _zoom.Peek();
    public bool IsBackgroundVisible => _showBackground.Peek();
    public bool IsExportMenuOpen => _exportMenuOpen.Peek();
    public bool IsPrintSettingsOpen => _printSettingsOpen.Peek();
    public string StatusNote => _statusNote.Peek();

    protected override void OnMount()
    {
        if (Math.Abs(_zoom.Peek() - 0.85) < 0.001 && Math.Abs(InitialZoom - 0.85) > 0.001)
        {
            _zoom.Value = Math.Clamp(InitialZoom, 0.25, 3.0);
        }
        if (ShowPrintSettings && !_printSettingsOpen.Peek())
        {
            _printSettingsOpen.Value = true;
        }
    }

    // ------------------------------------------------------------------ Public Commands

    public void Refresh()
    {
        _cachedRendered = null;
        _renderVersion.Value = _renderVersion.Peek() + 1;
    }

    public void GoToPage(int oneBasedPage)
    {
        RenderedReport? doc = ResolveRendered();
        if (doc is null || doc.TotalPages == 0) return;
        int idx = Math.Clamp(oneBasedPage - 1, 0, doc.TotalPages - 1);
        _currentPage.Value = idx;
        _pageInputText.Value = (idx + 1).ToString(CultureInfo.InvariantCulture);
        OnPageChanged?.Invoke(idx + 1);
    }

    public void NextPage() => GoToPage(CurrentPageNumber + 1);

    public void PreviousPage() => GoToPage(CurrentPageNumber - 1);

    public void SetZoom(double zoom) => _zoom.Value = Math.Clamp(zoom, 0.25, 3.0);

    public void FitWidth(double containerWidthPx = 0.0)
    {
        RenderedReport? doc = ResolveRendered();
        if (doc is null) return;
        double available = Math.Max(200.0, (containerWidthPx > 0 ? containerWidthPx : ViewportWidthPx) - 48.0);
        (double wMm, _) = doc.PageSettings.GetDimensionsMm();
        SetZoom(available / ReportUnits.MmToPx(wMm));
    }

    public void FitPage(double containerWidthPx = 0.0, double containerHeightPx = 0.0)
    {
        RenderedReport? doc = ResolveRendered();
        if (doc is null) return;
        double availW = Math.Max(200.0, (containerWidthPx > 0 ? containerWidthPx : ViewportWidthPx) - 48.0);
        double availH = Math.Max(200.0, (containerHeightPx > 0 ? containerHeightPx : ViewportHeightPx) - 110.0);
        (double wMm, double hMm) = doc.PageSettings.GetDimensionsMm();
        double zx = availW / ReportUnits.MmToPx(wMm);
        double zy = availH / ReportUnits.MmToPx(hMm);
        SetZoom(Math.Min(zx, zy));
    }

    public void ToggleBackgroundForm() => _showBackground.Value = !_showBackground.Peek();

    public void ToggleExportMenu() => _exportMenuOpen.Value = !_exportMenuOpen.Peek();

    public void TogglePrintSettings() => _printSettingsOpen.Value = !_printSettingsOpen.Peek();

    public void ApplyPageSettings(ReportPageSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _overridePageSettings = settings.Clone();
        _cachedRendered = null;
        _currentPage.Value = 0;
        _pageInputText.Value = "1";
        _renderVersion.Value = _renderVersion.Peek() + 1;
    }

    public void ApplyCalibrationOffsets(double offsetXMm, double offsetYMm)
    {
        _overrideOffsetX = offsetXMm;
        _overrideOffsetY = offsetYMm;
        _cachedRendered = null;
        _renderVersion.Value = _renderVersion.Peek() + 1;
    }

    public byte[]? ExportPdf()
    {
        RenderedReport? doc = ResolveRendered();
        if (doc is null) return null;
        byte[] pdf = ReportPdfExporter.Export(doc, new ReportPdfExportOptions
        {
            IncludeBackgroundForm = _showBackground.Peek() && doc.BackgroundForm is not null && doc.CalibrationPreview,
            IncludeCalibrationCrosshairs = ShowCalibrationCrosshairs || doc.CalibrationPreview,
        });
        _exportMenuOpen.Value = false;
        _statusNote.Value = $"Exported PDF ({pdf.Length:N0} bytes)";
        OnExport?.Invoke(ReportExportFormat.Pdf, pdf);
        return pdf;
    }

    public string? ExportHtml()
    {
        RenderedReport? doc = ResolveRendered();
        if (doc is null) return null;
        string html = ReportHtmlExporter.Export(doc, new ReportHtmlExportOptions
        {
            IncludeBackgroundForm = _showBackground.Peek() && doc.BackgroundForm is not null,
            IncludeCalibrationCrosshairs = ShowCalibrationCrosshairs || doc.CalibrationPreview,
        });
        _exportMenuOpen.Value = false;
        _statusNote.Value = $"Exported HTML ({html.Length:N0} chars)";
        OnExportText?.Invoke(ReportExportFormat.Html, html);
        OnExport?.Invoke(ReportExportFormat.Html, Encoding.UTF8.GetBytes(html));
        return html;
    }

    public string? ExportCsv()
    {
        ReportDefinition? def = GetActiveDefinition();
        ReportDataSource ds = DataSource ?? ReportDataSource.Empty();
        string csv;
        if (def is not null)
        {
            csv = ReportCsvExporter.Export(def, ds);
        }
        else if (ResolveRendered() is { } doc)
        {
            csv = ReportCsvExporter.Export(doc);
        }
        else
        {
            return null;
        }
        _exportMenuOpen.Value = false;
        _statusNote.Value = $"Exported CSV ({csv.Length:N0} chars)";
        OnExportText?.Invoke(ReportExportFormat.Csv, csv);
        OnExport?.Invoke(ReportExportFormat.Csv, Encoding.UTF8.GetBytes(csv));
        return csv;
    }

    public byte[]? ExportXlsx()
    {
        ReportDefinition? def = GetActiveDefinition();
        ReportDataSource ds = DataSource ?? ReportDataSource.Empty();
        byte[] xlsx;
        if (def is not null)
        {
            xlsx = ReportXlsxExporter.Export(def, ds);
        }
        else if (ResolveRendered() is { } doc)
        {
            xlsx = ReportXlsxExporter.Export(doc);
        }
        else
        {
            return null;
        }
        _exportMenuOpen.Value = false;
        _statusNote.Value = $"Exported XLSX ({xlsx.Length:N0} bytes)";
        OnExport?.Invoke(ReportExportFormat.Xlsx, xlsx);
        return xlsx;
    }

    // ------------------------------------------------------------------ Rendering Resolution

    private ReportDefinition? GetActiveDefinition()
    {
        if (Template is not null)
        {
            ReportDefinition d = Template.ToReportDefinition();
            if (_overridePageSettings is not null) d.PageSettings = _overridePageSettings.Clone();
            return d;
        }
        if (Report is not null)
        {
            ReportDefinition d = Report.Clone();
            if (_overridePageSettings is not null) d.PageSettings = _overridePageSettings.Clone();
            return d;
        }
        return null;
    }

    private RenderedReport? ResolveRendered()
    {
        if (RenderedReport is not null) return RenderedReport;
        if (Report is null && Template is null) return null;

        if (_cachedRendered is not null
            && ReferenceEquals(_cachedReportDef, Report)
            && ReferenceEquals(_cachedTemplate, Template)
            && ReferenceEquals(_cachedDataSource, DataSource)
            && ReferenceEquals(_cachedRegistry, CustomElementRegistry))
        {
            return _cachedRendered;
        }

        ReportDataSource ds = DataSource ?? ReportDataSource.Empty();
        var options = new ReportRenderOptions
        {
            CustomElementRegistry = CustomElementRegistry,
        };
        RenderedReport rendered;
        if (Template is not null)
        {
            PrintTemplateDefinition tpl = Template.Clone();
            if (_overridePageSettings is not null) tpl.PageSettings = _overridePageSettings.Clone();
            if (_overrideOffsetX.HasValue) tpl.OffsetXMm = _overrideOffsetX.Value;
            if (_overrideOffsetY.HasValue) tpl.OffsetYMm = _overrideOffsetY.Value;
            rendered = ReportEngine.Render(tpl, ds, calibrationPreview: true, options: options);
        }
        else
        {
            ReportDefinition def = Report!.Clone();
            if (_overridePageSettings is not null) def.PageSettings = _overridePageSettings.Clone();
            rendered = ReportEngine.Render(def, ds, options: options);
        }

        _cachedReportDef = Report;
        _cachedTemplate = Template;
        _cachedDataSource = DataSource;
        _cachedRegistry = CustomElementRegistry;
        _cachedRendered = rendered;
        return rendered;
    }

    // ------------------------------------------------------------------ Build UI

    protected override Node Build()
    {
        _ = ArcThemeManager.Tokens;
        _ = _renderVersion.Value;
        int pageIdx = _currentPage.Value;
        double zoom = _zoom.Value;
        bool showBg = _showBackground.Value;
        bool exportOpen = _exportMenuOpen.Value;
        bool printOpen = _printSettingsOpen.Value;
        string status = _statusNote.Value;
        string pageInput = _pageInputText.Value;

        RenderedReport? doc = (!Loading && string.IsNullOrWhiteSpace(ErrorMessage)) ? ResolveRendered() : null;
        int totalPages = doc?.TotalPages ?? 0;
        if (totalPages > 0)
        {
            pageIdx = Math.Clamp(pageIdx, 0, totalPages - 1);
        }

        var layout = new NodeList(4);

        if (ShowToolbar)
        {
            layout.Add(BuildToolbar(doc, pageIdx, totalPages, zoom, showBg, exportOpen, printOpen, pageInput));
        }

        var bodyKids = new NodeList(2);
        bodyKids.Add(BuildStage(doc, pageIdx, zoom, showBg));

        if (printOpen)
        {
            ReportPageSettings activeSettings = _overridePageSettings ?? doc?.PageSettings ?? Template?.PageSettings ?? Report?.PageSettings ?? new ReportPageSettings();
            bodyKids.Add(BuildPrintSettingsPanel(activeSettings, doc));
        }

        layout.Add(new Div
        {
            Class = "relative flex min-h-0 flex-1 overflow-hidden",
            Children = bodyKids,
        });

        if (!string.IsNullOrEmpty(status))
        {
            var statusBar = new Div
            {
                Class = "flex h-6 shrink-0 items-center justify-between border-t border-border-subtle bg-surface-muted/60 px-3 text-[11px] text-secondary",
                Children = [new UIText(status)],
            };
            statusBar.Attributes["role"] = "status";
            statusBar.Attributes["data-slot"] = "arc-report-status";
            layout.Add(statusBar);
        }

        var root = new Div
        {
            Class = ReportUiParts.Cn("flex h-full min-h-[420px] w-full flex-col overflow-hidden rounded-panel border border-border bg-background text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring", Class),
            OnKeyDown = HandleKeyDown,
            Children = layout,
        };
        root.Attributes["data-slot"] = "arc-report-viewer";
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AccessibleLabel ?? "Report viewer";
        root.Attributes["tabindex"] = "0";
        if (Rest is { Count: > 0 })
        {
            root.MergeAttributes(Rest);
        }
        return root;
    }

    private Node BuildToolbar(
        RenderedReport? doc,
        int pageIdx,
        int totalPages,
        double zoom,
        bool showBg,
        bool exportOpen,
        bool printOpen,
        string pageInput)
    {
        bool hasDoc = doc is not null && totalPages > 0;
        bool hasBgOption = Template is not null || doc?.BackgroundForm is not null;

        var pageInputEl = new UIInput
        {
            Value = hasDoc ? pageInput : "0",
            Disabled = !hasDoc,
            Class = "h-7 w-12 rounded-control border border-border bg-surface px-1.5 text-center text-xs tabular-nums text-foreground outline-none focus:border-accent",
            OnInput = e =>
            {
                _pageInputText.Value = e.Value;
                if (int.TryParse(e.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int num) && num >= 1)
                {
                    GoToPage(num);
                }
            },
        };
        pageInputEl.Attributes["aria-label"] = "Current page";
        pageInputEl.Attributes["data-slot"] = "arc-report-page-input";

        var pageNav = new Div
        {
            Class = "flex items-center gap-1",
            Children =
            [
                ToolbarBtn("Prev", "Previous page", !hasDoc || pageIdx <= 0, PreviousPage, "arc-report-prev-page"),
                pageInputEl,
                new UIText($"/ {totalPages}") { Class = "px-1 text-xs tabular-nums text-muted" },
                ToolbarBtn("Next", "Next page", !hasDoc || pageIdx >= totalPages - 1, NextPage, "arc-report-next-page"),
            ],
        };

        var zoomControls = new Div
        {
            Class = "flex items-center gap-1",
            Children =
            [
                ToolbarBtn("-", "Zoom out", false, () => SetZoom(zoom - 0.15), "arc-report-zoom-out"),
                new UIText($"{Math.Round(zoom * 100):0}%") { Class = "w-11 text-center text-xs tabular-nums text-secondary" },
                ToolbarBtn("+", "Zoom in", false, () => SetZoom(zoom + 0.15), "arc-report-zoom-in"),
                ToolbarBtn("Fit W", "Fit width", !hasDoc, () => FitWidth(), "arc-report-fit-width"),
                ToolbarBtn("Fit P", "Fit page", !hasDoc, () => FitPage(), "arc-report-fit-page"),
            ],
        };

        var actions = new NodeList(5);
        if (hasBgOption)
        {
            actions.Add(ToggleToolbarBtn("Overlay", "Toggle pre-printed form overlay", showBg, ToggleBackgroundForm, "arc-report-overlay-toggle"));
        }
        actions.Add(ToggleToolbarBtn("Page Setup", "Toggle print settings panel", printOpen, TogglePrintSettings, "arc-report-settings-toggle"));

        var exportBtn = ToggleToolbarBtn("Export", "Open export menu", exportOpen, ToggleExportMenu, "arc-report-export-toggle");
        exportBtn.Attributes["aria-haspopup"] = "menu";
        exportBtn.Attributes["aria-expanded"] = exportOpen ? "true" : "false";

        var exportWrapperChildren = new NodeList(2) { exportBtn };
        if (exportOpen)
        {
            var menu = new Div
            {
                Class = "absolute right-0 top-8 z-40 flex w-36 flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-floating",
                Children =
                [
                    MenuBtn("PDF (.pdf)", () => ExportPdf(), "arc-report-export-pdf"),
                    MenuBtn("HTML (.html)", () => ExportHtml(), "arc-report-export-html"),
                    MenuBtn("CSV (.csv)", () => ExportCsv(), "arc-report-export-csv"),
                    MenuBtn("Excel (.xlsx)", () => ExportXlsx(), "arc-report-export-xlsx"),
                ],
            };
            menu.Attributes["role"] = "menu";
            menu.Attributes["data-slot"] = "arc-report-export-menu";
            exportWrapperChildren.Add(menu);
        }
        actions.Add(new Div { Class = "relative", Children = exportWrapperChildren });

        if (OnPrint is not null)
        {
            var printBtn = new UIButton("Print")
            {
                Disabled = !hasDoc,
                Class = "h-7 rounded-control border-0 bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:opacity-90 disabled:opacity-40 cursor-pointer",
                OnClick = _ => { if (doc is not null) OnPrint.Invoke(doc); },
            };
            printBtn.Attributes["type"] = "button";
            printBtn.Attributes["data-slot"] = "arc-report-print";
            actions.Add(printBtn);
        }

        var bar = new Div
        {
            Class = "flex h-11 shrink-0 flex-wrap items-center justify-between gap-2 border-b border-border bg-surface px-3",
            Children = [pageNav, zoomControls, new Div { Class = "flex items-center gap-1.5", Children = actions }],
        };
        bar.Attributes["data-slot"] = "arc-report-toolbar";
        bar.Attributes["role"] = "toolbar";
        bar.Attributes["aria-label"] = "Report controls";
        return bar;
    }

    private Node BuildStage(RenderedReport? doc, int pageIdx, double zoom, bool showBg)
    {
        if (Loading)
        {
            var loading = new Div
            {
                Class = "flex flex-1 flex-col items-center justify-center gap-2 bg-surface-muted/40 p-8 text-sm text-secondary",
                Children = [new UIText("Rendering report...") { Class = "font-medium" }],
            };
            loading.Attributes["role"] = "status";
            loading.Attributes["data-slot"] = "arc-report-loading";
            return loading;
        }

        if (!string.IsNullOrWhiteSpace(ErrorMessage))
        {
            var err = new Div
            {
                Class = "flex flex-1 flex-col items-center justify-center gap-2 bg-danger-subtle/30 p-8 text-center",
                Children =
                [
                    new UIText("Failed to render report") { Class = "text-sm font-semibold text-danger" },
                    new UIText(ErrorMessage!) { Class = "max-w-md text-xs text-secondary" },
                ],
            };
            err.Attributes["role"] = "alert";
            err.Attributes["data-slot"] = "arc-report-error";
            return err;
        }

        if (doc is null || doc.TotalPages == 0)
        {
            var empty = new Div
            {
                Class = "flex flex-1 flex-col items-center justify-center gap-1.5 bg-surface-muted/30 p-8 text-center",
                Children =
                [
                    new UIText("No report pages to display") { Class = "text-sm font-semibold text-foreground" },
                    new UIText("Provide a ReportDefinition or PrintTemplateDefinition and click Refresh.") { Class = "text-xs text-muted" },
                ],
            };
            empty.Attributes["data-slot"] = "arc-report-empty";
            return empty;
        }

        RenderedPage page = doc.Pages[Math.Clamp(pageIdx, 0, doc.TotalPages - 1)];
        var canvas = new ReportPageCanvas
        {
            Page = page,
            Zoom = zoom,
            ShowBackgroundForm = showBg,
            ShowCalibrationCrosshairs = ShowCalibrationCrosshairs || doc.CalibrationPreview,
            BackgroundForm = doc.BackgroundForm,
        };

        return new Div
        {
            Class = "flex flex-1 items-start justify-center overflow-auto bg-surface-muted/60 p-5",
            Children = [canvas],
        };
    }

    private Node BuildPrintSettingsPanel(ReportPageSettings settings, RenderedReport? doc)
    {
        Node PaperBtn(ReportPaperSize size, string label)
            => ToggleToolbarBtn(label, $"Set paper size {label}", settings.PaperSize == size, () =>
            {
                ReportPageSettings next = settings.Clone();
                next.PaperSize = size;
                ApplyPageSettings(next);
            }, $"arc-report-paper-{label.ToLowerInvariant()}");

        var orientRow = new Div
        {
            Class = "flex gap-1",
            Children =
            [
                ToggleToolbarBtn("Portrait", "Portrait orientation", settings.Orientation == ReportOrientation.Portrait, () =>
                {
                    ReportPageSettings next = settings.Clone();
                    next.Orientation = ReportOrientation.Portrait;
                    ApplyPageSettings(next);
                }, "arc-report-orient-portrait"),
                ToggleToolbarBtn("Landscape", "Landscape orientation", settings.Orientation == ReportOrientation.Landscape, () =>
                {
                    ReportPageSettings next = settings.Clone();
                    next.Orientation = ReportOrientation.Landscape;
                    ApplyPageSettings(next);
                }, "arc-report-orient-landscape"),
            ],
        };

        var kids = new NodeList(8)
        {
            new UIText("Print Settings") { Class = "text-xs font-semibold text-foreground" },
            new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new UIText("Paper Size") { Class = "text-[11px] text-muted" },
                    new Div
                    {
                        Class = "flex flex-wrap gap-1",
                        Children =
                        [
                            PaperBtn(ReportPaperSize.A4, "A4"),
                            PaperBtn(ReportPaperSize.A3, "A3"),
                            PaperBtn(ReportPaperSize.A5, "A5"),
                            PaperBtn(ReportPaperSize.Letter, "Letter"),
                            PaperBtn(ReportPaperSize.Legal, "Legal"),
                        ],
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-1",
                Children = [new UIText("Orientation") { Class = "text-[11px] text-muted" }, orientRow],
            },
            new Div
            {
                Class = "flex flex-col gap-1 text-[11px] text-secondary tabular-nums",
                Children =
                [
                    new UIText($"Margins: T {settings.Margins.TopMm:0.#} · R {settings.Margins.RightMm:0.#} · B {settings.Margins.BottomMm:0.#} · L {settings.Margins.LeftMm:0.#} mm"),
                ],
            },
        };

        if (Template is not null || doc?.CalibrationPreview == true)
        {
            double ox = _overrideOffsetX ?? Template?.OffsetXMm ?? doc?.OffsetXMm ?? 0.0;
            double oy = _overrideOffsetY ?? Template?.OffsetYMm ?? doc?.OffsetYMm ?? 0.0;
            kids.Add(new Div
            {
                Class = "flex flex-col gap-1.5 border-t border-border-subtle pt-2",
                Children =
                [
                    new UIText("Calibration Offset (mm)") { Class = "text-[11px] font-semibold text-foreground" },
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs tabular-nums",
                        Children =
                        [
                            new UIText($"Offset X: {ox:0.##}"),
                            new Div
                            {
                                Class = "flex gap-1",
                                Children =
                                [
                                    ToolbarBtn("-0.5", "Shift left 0.5mm", false, () => ApplyCalibrationOffsets(ox - 0.5, oy), "arc-report-cal-xm"),
                                    ToolbarBtn("+0.5", "Shift right 0.5mm", false, () => ApplyCalibrationOffsets(ox + 0.5, oy), "arc-report-cal-xp"),
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs tabular-nums",
                        Children =
                        [
                            new UIText($"Offset Y: {oy:0.##}"),
                            new Div
                            {
                                Class = "flex gap-1",
                                Children =
                                [
                                    ToolbarBtn("-0.5", "Shift up 0.5mm", false, () => ApplyCalibrationOffsets(ox, oy - 0.5), "arc-report-cal-ym"),
                                    ToolbarBtn("+0.5", "Shift down 0.5mm", false, () => ApplyCalibrationOffsets(ox, oy + 0.5), "arc-report-cal-yp"),
                                ],
                            },
                        ],
                    },
                ],
            });
        }

        var panel = new Div
        {
            Class = "flex w-60 shrink-0 flex-col gap-3 overflow-auto border-l border-border bg-surface p-3",
            Children = kids,
        };
        panel.Attributes["data-slot"] = "arc-report-print-settings";
        panel.Attributes["aria-label"] = "Print settings";
        return panel;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            if (_exportMenuOpen.Peek()) _exportMenuOpen.Value = false;
            else if (_printSettingsOpen.Peek()) _printSettingsOpen.Value = false;
            return;
        }
        if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal) || string.Equals(e.Key, "PageDown", StringComparison.Ordinal))
        {
            NextPage();
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal) || string.Equals(e.Key, "PageUp", StringComparison.Ordinal))
        {
            PreviousPage();
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            GoToPage(1);
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            GoToPage(TotalPages);
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "+", StringComparison.Ordinal) || string.Equals(e.Key, "=", StringComparison.Ordinal))
        {
            SetZoom(_zoom.Peek() + 0.15);
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "-", StringComparison.Ordinal))
        {
            SetZoom(_zoom.Peek() - 0.15);
            e.PreventDefault();
        }
    }

    private static UIButton ToolbarBtn(string label, string ariaLabel, bool disabled, Action onClick, string slot)
    {
        var btn = new UIButton(label)
        {
            Disabled = disabled,
            Class = "h-7 rounded-control border border-border-subtle bg-surface px-2 text-xs font-medium text-foreground hover:bg-surface-muted disabled:opacity-40 cursor-pointer",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static UIButton ToggleToolbarBtn(string label, string ariaLabel, bool active, Action onClick, string slot)
    {
        var btn = new UIButton(label)
        {
            Class = ReportUiParts.Cn(
                "h-7 rounded-control border px-2 text-xs font-medium cursor-pointer",
                active ? "border-accent bg-accent-subtle text-accent" : "border-border-subtle bg-surface text-secondary hover:text-foreground"),
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = ariaLabel;
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static UIButton MenuBtn(string label, Action onClick, string slot)
    {
        var btn = new UIButton(label)
        {
            Class = "flex h-7 w-full items-center rounded-control border-0 bg-transparent px-2 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["role"] = "menuitem";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
