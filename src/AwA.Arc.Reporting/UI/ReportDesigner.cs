using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Reporting;

/// <summary>
/// Visual band-and-element report designer supporting band outline, toolbox (Text/Field/Image/Line/Rect/
/// CheckBox/Barcode/Table/Subreport/CrossTab), drag-move and corner resize with snap-to-grid,
/// property inspector, 套打 X/Y offset &amp; scale calibration controls, undo/redo via AOT JSON snapshots,
/// JSON save/load drawer, and instant preview toggle.
/// </summary>
public sealed partial class ReportDesigner : Component
{
    private const int MaxHistoryEntries = 100;

    private readonly State<int> _revision = new(0);
    private readonly State<string?> _selectedBandId = new((string?)null);
    private readonly State<string?> _selectedElementId = new((string?)null);
    private readonly State<bool> _previewMode = new(false);
    private readonly State<bool> _snapToGrid = new(true);
    private readonly State<bool> _showGrid = new(true);
    private readonly State<bool> _showBgOverlay = new(true);
    private readonly State<double> _zoom = new(0.85);
    private readonly State<bool> _jsonDrawerOpen = new(false);
    private readonly State<string> _jsonText = new(string.Empty);
    private readonly State<string> _statusMessage = new(string.Empty);

    private readonly List<string> _undoStack = new();
    private readonly List<string> _redoStack = new();

    private ReportDefinition? _workingReport;
    private PrintTemplateDefinition? _workingTemplate;
    private ReportDefinition? _boundReportProp;
    private PrintTemplateDefinition? _boundTemplateProp;

    // Active drag-move / resize interaction state
    private enum DragMode { None, Move, Resize }
    private DragMode _dragMode;
    private string? _dragBandId;
    private string? _dragElementId;
    private Point _dragStartPointer;
    private double _dragOrigX;
    private double _dragOrigY;
    private double _dragOrigW;
    private double _dragOrigH;
    private bool _dragSnapshotPushed;

    public ReportDefinition? Report { get; set; }
    public PrintTemplateDefinition? Template { get; set; }
    public ReportDataSource? DataSource { get; set; }
    /// <summary>Optional custom element renderer registry forwarded to preview rendering.</summary>
    public ReportCustomElementRegistry? CustomElementRegistry { get; set; }
    public double GridSizeMm { get; set; } = 2.0;
    public bool SnapToGrid { get; set; } = true;
    public Action<ReportDefinition>? OnReportChanged { get; set; }
    public Action<PrintTemplateDefinition>? OnTemplateChanged { get; set; }
    public Action<string>? OnJsonSaved { get; set; }
    public string? AccessibleLabel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public ReportDefinition CurrentReport => EnsureWorkingState();
    public PrintTemplateDefinition? CurrentTemplate => _workingTemplate;
    public bool IsPreviewMode => _previewMode.Peek();
    public string? SelectedBandId => _selectedBandId.Peek();
    public string? SelectedElementId => _selectedElementId.Peek();
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;
    public bool IsSnapToGrid => _snapToGrid.Peek();
    public string StatusMessage => _statusMessage.Peek();

    protected override void OnMount()
    {
        EnsureWorkingState();
        _snapToGrid.Value = SnapToGrid;
    }

    // ------------------------------------------------------------------ Working state & History

    private ReportDefinition EnsureWorkingState()
    {
        if (Template is not null && !ReferenceEquals(_boundTemplateProp, Template))
        {
            _boundTemplateProp = Template;
            _boundReportProp = null;
            _workingTemplate = Template.Clone();
            _workingReport = _workingTemplate.Report;
            _undoStack.Clear();
            _redoStack.Clear();
        }
        else if (Report is not null && Template is null && !ReferenceEquals(_boundReportProp, Report))
        {
            _boundReportProp = Report;
            _boundTemplateProp = null;
            _workingTemplate = null;
            _workingReport = Report.Clone();
            _undoStack.Clear();
            _redoStack.Clear();
        }

        if (_workingReport is null)
        {
            _workingReport = ReportDefinition.CreateDefault("Sales Report");
        }
        return _workingReport;
    }

    private string CaptureSnapshot()
    {
        EnsureWorkingState();
        if (_workingTemplate is not null)
        {
            _workingTemplate.Report = _workingReport!;
            return _workingTemplate.ToJson(indented: false);
        }
        return _workingReport!.ToJson(indented: false);
    }

    private void RestoreSnapshot(string json)
    {
        if (_workingTemplate is not null)
        {
            PrintTemplateDefinition? tpl = PrintTemplateDefinition.FromJson(json);
            if (tpl is not null)
            {
                _workingTemplate = tpl;
                _workingReport = tpl.Report;
                OnTemplateChanged?.Invoke(tpl.Clone());
                OnReportChanged?.Invoke(tpl.Report.Clone());
            }
        }
        else
        {
            ReportDefinition? def = ReportDefinition.FromJson(json);
            if (def is not null)
            {
                _workingReport = def;
                OnReportChanged?.Invoke(def.Clone());
            }
        }
    }

    private void PushUndo()
    {
        _undoStack.Add(CaptureSnapshot());
        if (_undoStack.Count > MaxHistoryEntries) _undoStack.RemoveAt(0);
        _redoStack.Clear();
    }

    private void NotifyChanged(string? status = null)
    {
        if (_workingTemplate is not null && _workingReport is not null)
        {
            _workingTemplate.Report = _workingReport;
            OnTemplateChanged?.Invoke(_workingTemplate.Clone());
        }
        if (_workingReport is not null)
        {
            OnReportChanged?.Invoke(_workingReport.Clone());
        }
        if (status is not null) _statusMessage.Value = status;
        _revision.Value = _revision.Peek() + 1;
    }

    // ------------------------------------------------------------------ Public Editing API

    public bool Undo()
    {
        if (_undoStack.Count == 0) return false;
        _redoStack.Add(CaptureSnapshot());
        string prev = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        RestoreSnapshot(prev);
        _statusMessage.Value = "Undid last change";
        _revision.Value = _revision.Peek() + 1;
        return true;
    }

    public bool Redo()
    {
        if (_redoStack.Count == 0) return false;
        _undoStack.Add(CaptureSnapshot());
        string next = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        RestoreSnapshot(next);
        _statusMessage.Value = "Redid change";
        _revision.Value = _revision.Peek() + 1;
        return true;
    }

    public void SelectBand(string? bandId)
    {
        _selectedBandId.Value = bandId;
        _selectedElementId.Value = null;
    }

    public void SelectElement(string bandId, string elementId)
    {
        _selectedBandId.Value = bandId;
        _selectedElementId.Value = elementId;
    }

    public ReportElement AddElement(ReportElementKind kind, string? bandId = null)
    {
        ReportDefinition def = EnsureWorkingState();
        ReportBand? band = FindBand(def, bandId ?? _selectedBandId.Peek())
                           ?? def.Bands.FirstOrDefault(static b => b.Kind == ReportBandKind.Detail)
                           ?? def.Bands.FirstOrDefault();
        if (band is null)
        {
            band = new ReportBand { Name = "Detail", Kind = ReportBandKind.Detail, HeightMm = 18.0 };
            def.Bands.Add(band);
        }

        PushUndo();
        double offset = (band.Elements.Count % 6) * 4.0;
        var el = CreateDefaultElement(kind, Snap(2.0 + offset), Snap(2.0));
        band.Elements.Add(el);
        if (band.HeightMm < el.YMm + el.HeightMm + 2.0)
        {
            band.HeightMm = el.YMm + el.HeightMm + 2.0;
        }
        _selectedBandId.Value = band.Id;
        _selectedElementId.Value = el.Id;
        NotifyChanged($"Added {kind}");
        return el;
    }

    public ReportBand AddBand(ReportBandKind kind)
    {
        ReportDefinition def = EnsureWorkingState();
        PushUndo();
        int existingGroupLevels = def.Bands.Count(static b => b.Kind == ReportBandKind.GroupHeader);
        var band = new ReportBand
        {
            Name = kind.ToString(),
            Kind = kind,
            HeightMm = kind switch
            {
                ReportBandKind.CrossTab => 28.0,
                ReportBandKind.Subreport => 22.0,
                ReportBandKind.GroupHeader => 10.0,
                ReportBandKind.GroupFooter => 9.0,
                _ => 12.0,
            },
            GroupLevel = kind is ReportBandKind.GroupHeader or ReportBandKind.GroupFooter ? existingGroupLevels : 0,
            GroupExpression = kind == ReportBandKind.GroupHeader ? "[Category]" : null,
            RepeatOnEveryPage = kind == ReportBandKind.GroupHeader,
            SubreportDefinition = kind == ReportBandKind.Subreport ? ReportDefinition.CreateDefault("Subreport") : null,
            CrossTab = kind == ReportBandKind.CrossTab
                ? new CrossTabDefinition { RowField = "Category", ColumnField = "Region", ValueField = "Amount", Aggregate = CrossTabAggregate.Sum }
                : null,
        };
        def.Bands.Add(band);
        _selectedBandId.Value = band.Id;
        _selectedElementId.Value = null;
        NotifyChanged($"Added {kind} band");
        return band;
    }

    public bool MoveElement(string bandId, string elementId, double xMm, double yMm)
    {
        ReportDefinition def = EnsureWorkingState();
        (ReportBand? band, ReportElement? el) = FindElement(def, bandId, elementId);
        if (band is null || el is null) return false;
        PushUndo();
        el.XMm = Math.Max(0.0, Snap(xMm));
        el.YMm = Math.Max(0.0, Snap(yMm));
        NotifyChanged($"Moved {el.Name} to ({el.XMm:0.#}, {el.YMm:0.#}) mm");
        return true;
    }

    public bool ResizeElement(string bandId, string elementId, double widthMm, double heightMm)
    {
        ReportDefinition def = EnsureWorkingState();
        (ReportBand? band, ReportElement? el) = FindElement(def, bandId, elementId);
        if (band is null || el is null) return false;
        PushUndo();
        el.WidthMm = Math.Max(2.0, Snap(widthMm));
        el.HeightMm = Math.Max(2.0, Snap(heightMm));
        NotifyChanged($"Resized {el.Name} to {el.WidthMm:0.#} x {el.HeightMm:0.#} mm");
        return true;
    }

    public bool DeleteSelected()
    {
        ReportDefinition def = EnsureWorkingState();
        string? bId = _selectedBandId.Peek();
        string? eId = _selectedElementId.Peek();
        if (bId is null) return false;

        ReportBand? band = FindBand(def, bId);
        if (band is null) return false;

        if (eId is not null)
        {
            int idx = band.Elements.FindIndex(e => string.Equals(e.Id, eId, StringComparison.Ordinal));
            if (idx < 0) return false;
            PushUndo();
            string removed = band.Elements[idx].Name;
            band.Elements.RemoveAt(idx);
            _selectedElementId.Value = null;
            NotifyChanged($"Deleted {removed}");
            return true;
        }

        if (def.Bands.Count <= 1) return false;
        PushUndo();
        def.Bands.Remove(band);
        _selectedBandId.Value = def.Bands.FirstOrDefault()?.Id;
        NotifyChanged($"Removed band {band.Name}");
        return true;
    }

    public void UpdateCalibration(double offsetXMm, double offsetYMm, double scaleX = 1.0, double scaleY = 1.0)
    {
        EnsureWorkingState();
        PushUndo();
        _workingTemplate ??= new PrintTemplateDefinition
        {
            Name = _workingReport!.Name,
            PageSettings = _workingReport.PageSettings.Clone(),
            Report = _workingReport,
        };
        _workingTemplate.OffsetXMm = offsetXMm;
        _workingTemplate.OffsetYMm = offsetYMm;
        _workingTemplate.ScaleX = Math.Clamp(scaleX, 0.5, 1.5);
        _workingTemplate.ScaleY = Math.Clamp(scaleY, 0.5, 1.5);
        NotifyChanged($"Calibration: X={offsetXMm:0.##}mm Y={offsetYMm:0.##}mm");
    }

    public void TogglePreview() => _previewMode.Value = !_previewMode.Peek();

    public void ToggleSnapToGrid() => _snapToGrid.Value = !_snapToGrid.Peek();

    public string SaveJson(bool indented = true)
    {
        EnsureWorkingState();
        string json;
        if (_workingTemplate is not null)
        {
            _workingTemplate.Report = _workingReport!;
            json = _workingTemplate.ToJson(indented);
        }
        else
        {
            json = _workingReport!.ToJson(indented);
        }
        _jsonText.Value = json;
        _statusMessage.Value = $"Saved JSON ({json.Length:N0} chars)";
        OnJsonSaved?.Invoke(json);
        return json;
    }

    public bool LoadJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            if (json.Contains("\"offsetXMm\"", StringComparison.OrdinalIgnoreCase)
                || json.Contains("\"backgroundImageBase64\"", StringComparison.OrdinalIgnoreCase))
            {
                PrintTemplateDefinition? tpl = PrintTemplateDefinition.FromJson(json);
                if (tpl is null) return false;
                PushUndo();
                _workingTemplate = tpl;
                _workingReport = tpl.Report;
                _selectedBandId.Value = tpl.Report.Bands.FirstOrDefault()?.Id;
                _selectedElementId.Value = null;
                NotifyChanged("Loaded print template JSON");
                return true;
            }
            else
            {
                ReportDefinition? def = ReportDefinition.FromJson(json);
                if (def is null) return false;
                PushUndo();
                _workingReport = def;
                if (_workingTemplate is not null) _workingTemplate.Report = def;
                _selectedBandId.Value = def.Bands.FirstOrDefault()?.Id;
                _selectedElementId.Value = null;
                NotifyChanged("Loaded report JSON");
                return true;
            }
        }
        catch (Exception ex)
        {
            _statusMessage.Value = $"Invalid JSON: {ex.Message}";
            return false;
        }
    }

    private double Snap(double mm)
    {
        double grid = GridSizeMm > 0.1 ? GridSizeMm : 2.0;
        if (!_snapToGrid.Peek()) return Math.Round(mm, 2);
        return Math.Round(Math.Round(mm / grid) * grid, 2);
    }

    private static ReportBand? FindBand(ReportDefinition def, string? id)
        => string.IsNullOrEmpty(id) ? null : def.Bands.FirstOrDefault(b => string.Equals(b.Id, id, StringComparison.Ordinal));

    private static (ReportBand? Band, ReportElement? Element) FindElement(ReportDefinition def, string? bandId, string? elementId)
    {
        if (string.IsNullOrEmpty(elementId)) return (null, null);
        ReportBand? band = FindBand(def, bandId);
        if (band is not null)
        {
            ReportElement? el = band.Elements.FirstOrDefault(e => string.Equals(e.Id, elementId, StringComparison.Ordinal));
            if (el is not null) return (band, el);
        }
        foreach (ReportBand b in def.Bands)
        {
            ReportElement? el = b.Elements.FirstOrDefault(e => string.Equals(e.Id, elementId, StringComparison.Ordinal));
            if (el is not null) return (b, el);
        }
        return (null, null);
    }

    private static ReportElement CreateDefaultElement(ReportElementKind kind, double x, double y) => kind switch
    {
        ReportElementKind.Field => new ReportElement { Kind = kind, Name = "Field", XMm = x, YMm = y, WidthMm = 38, HeightMm = 7, Expression = "[Name]" },
        ReportElementKind.Image => new ReportElement { Kind = kind, Name = "Image", XMm = x, YMm = y, WidthMm = 26, HeightMm = 18, Text = "Logo" },
        ReportElementKind.Line => new ReportElement { Kind = kind, Name = "Line", XMm = x, YMm = y, WidthMm = 50, HeightMm = 2, StrokeWidthMm = 0.4 },
        ReportElementKind.Rect => new ReportElement { Kind = kind, Name = "Rect", XMm = x, YMm = y, WidthMm = 40, HeightMm = 14, BackgroundColor = "#F8FAFC", BorderColor = "#94A3B8", BorderWidthMm = 0.3 },
        ReportElementKind.CheckBox => new ReportElement { Kind = kind, Name = "CheckBox", XMm = x, YMm = y, WidthMm = 32, HeightMm = 6, Text = "Approved", Checked = true },
        ReportElementKind.Barcode => new ReportElement { Kind = kind, Name = "Barcode", XMm = x, YMm = y, WidthMm = 24, HeightMm = 24, BarcodeType = ReportBarcodeType.QrCode, Text = "AWA-REPORT" },
        ReportElementKind.Table => new ReportElement
        {
            Kind = kind,
            Name = "Table",
            XMm = x,
            YMm = y,
            WidthMm = 140,
            HeightMm = 22,
            RepeatHeaderOnNewPage = true,
            TableColumns =
            [
                new ReportTableColumn { Header = "Item", Expression = "[Name]", WidthMm = 60 },
                new ReportTableColumn { Header = "Qty", Expression = "[Qty]", WidthMm = 30, Align = ReportHorizontalAlign.Right },
                new ReportTableColumn { Header = "Amount", Expression = "[Amount]", WidthMm = 50, Align = ReportHorizontalAlign.Right, Format = "N2" },
            ],
        },
        ReportElementKind.Chart => new ReportElement
        {
            Kind = kind,
            Name = "Chart",
            XMm = x,
            YMm = y,
            WidthMm = 90,
            HeightMm = 48,
            ChartKind = ReportChartKind.Bar,
            ChartTitle = "Summary Chart",
            ChartLabelExpression = "[Name]",
            ChartValueExpression = "[Amount]",
            ChartSeriesColor = "#2563EB",
        },
        ReportElementKind.Custom => new ReportElement
        {
            Kind = kind,
            Name = "Custom",
            XMm = x,
            YMm = y,
            WidthMm = 48,
            HeightMm = 20,
            CustomTypeKey = "approval-stamp",
            Text = "APPROVED",
        },
        _ => new ReportElement { Kind = ReportElementKind.Text, Name = "Text", XMm = x, YMm = y, WidthMm = 42, HeightMm = 7, Text = "Label text" },
    };

    // ------------------------------------------------------------------ Build UI

    protected override Node Build()
    {
        _ = ArcThemeManager.Tokens;
        _ = _revision.Value;
        bool preview = _previewMode.Value;
        bool snap = _snapToGrid.Value;
        bool showGrid = _showGrid.Value;
        bool showBg = _showBgOverlay.Value;
        double zoom = _zoom.Value;
        string? selBandId = _selectedBandId.Value;
        string? selElId = _selectedElementId.Value;
        bool jsonOpen = _jsonDrawerOpen.Value;
        string jsonVal = _jsonText.Value;
        string status = _statusMessage.Value;

        ReportDefinition def = EnsureWorkingState();

        var rootKids = new NodeList(4);
        rootKids.Add(BuildTopToolbar(preview, snap, showGrid, showBg, zoom));

        if (preview)
        {
            var viewer = new ReportViewer
            {
                Report = _workingTemplate is null ? def : null,
                Template = _workingTemplate,
                DataSource = DataSource,
                CustomElementRegistry = CustomElementRegistry,
                ShowCalibrationCrosshairs = _workingTemplate is not null,
                Class = "flex-1 border-0 rounded-none",
            };
            rootKids.Add(viewer);
        }
        else
        {
            var workspace = new Div
            {
                Class = "flex min-h-0 flex-1 overflow-hidden",
                Children =
                [
                    BuildLeftSidebar(def, selBandId, selElId),
                    BuildDesignCanvas(def, selBandId, selElId, zoom, showGrid, showBg),
                    BuildInspector(def, selBandId, selElId),
                ],
            };
            rootKids.Add(workspace);
        }

        if (jsonOpen)
        {
            rootKids.Add(BuildJsonDrawer(jsonVal));
        }

        if (!string.IsNullOrEmpty(status))
        {
            var bar = new Div
            {
                Class = "flex h-6 shrink-0 items-center justify-between border-t border-border-subtle bg-surface-muted/60 px-3 text-[11px] text-secondary",
                Children =
                [
                    new UIText(status),
                    new UIText($"Bands: {def.Bands.Count} · Undo: {_undoStack.Count} · Redo: {_redoStack.Count}") { Class = "tabular-nums text-muted" },
                ],
            };
            bar.Attributes["role"] = "status";
            bar.Attributes["data-slot"] = "arc-designer-status";
            rootKids.Add(bar);
        }

        var root = new Div
        {
            Class = ReportUiParts.Cn("relative flex h-full min-h-[520px] w-full flex-col overflow-hidden rounded-panel border border-border bg-background text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring", Class),
            OnKeyDown = HandleKeyDown,
            Children = rootKids,
        };
        root.Attributes["data-slot"] = "arc-report-designer";
        root.Attributes["role"] = "application";
        root.Attributes["aria-label"] = AccessibleLabel ?? "Report designer";
        root.Attributes["tabindex"] = "0";
        if (Rest is { Count: > 0 })
        {
            root.MergeAttributes(Rest);
        }
        return root;
    }

    private Node BuildTopToolbar(bool preview, bool snap, bool showGrid, bool showBg, double zoom)
    {
        var left = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                new UIText(_workingTemplate is not null ? "Print Template Designer" : "Report Designer") { Class = "pr-2 text-xs font-semibold text-foreground" },
                SmallBtn("Undo", "Undo last edit", _undoStack.Count == 0, () => Undo(), "arc-designer-undo"),
                SmallBtn("Redo", "Redo edit", _redoStack.Count == 0, () => Redo(), "arc-designer-redo"),
                ToggleBtn("Snap", "Toggle snap to grid", snap, ToggleSnapToGrid, "arc-designer-snap"),
                ToggleBtn("Grid", "Toggle alignment grid", showGrid, () => _showGrid.Value = !_showGrid.Peek(), "arc-designer-grid"),
                ToggleBtn("Overlay", "Toggle form background overlay", showBg, () => _showBgOverlay.Value = !_showBgOverlay.Peek(), "arc-designer-overlay"),
            ],
        };

        var previewBtn = new UIButton(preview ? "Back to Design" : "Preview")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ => TogglePreview(),
        };
        previewBtn.Attributes["type"] = "button";
        previewBtn.Attributes["data-slot"] = "arc-designer-preview-toggle";

        var right = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                SmallBtn("-", "Zoom out", false, () => _zoom.Value = Math.Clamp(zoom - 0.15, 0.3, 2.5), "arc-designer-zoom-out"),
                new UIText($"{Math.Round(zoom * 100):0}%") { Class = "w-10 text-center text-xs tabular-nums text-secondary" },
                SmallBtn("+", "Zoom in", false, () => _zoom.Value = Math.Clamp(zoom + 0.15, 0.3, 2.5), "arc-designer-zoom-in"),
                SmallBtn("Save JSON", "Save definition JSON", false, () => { SaveJson(true); _jsonDrawerOpen.Value = true; }, "arc-designer-save-json"),
                SmallBtn("Load JSON", "Open JSON loader", false, () => _jsonDrawerOpen.Value = !_jsonDrawerOpen.Peek(), "arc-designer-load-json"),
                previewBtn,
            ],
        };

        var bar = new Div
        {
            Class = "flex h-11 shrink-0 flex-wrap items-center justify-between gap-2 border-b border-border bg-surface px-3",
            Children = [left, right],
        };
        bar.Attributes["role"] = "toolbar";
        bar.Attributes["data-slot"] = "arc-designer-toolbar";
        return bar;
    }

    private Node BuildLeftSidebar(ReportDefinition def, string? selBandId, string? selElId)
    {
        var toolKinds = new[]
        {
            ReportElementKind.Text, ReportElementKind.Field, ReportElementKind.Image, ReportElementKind.Line,
            ReportElementKind.Rect, ReportElementKind.CheckBox, ReportElementKind.Barcode, ReportElementKind.Table,
            ReportElementKind.Chart, ReportElementKind.Custom,
        };
        var toolButtons = new NodeList(toolKinds.Length);
        foreach (ReportElementKind kind in toolKinds)
        {
            ReportElementKind captured = kind;
            var btn = new UIButton(kind.ToString())
            {
                Class = "h-7 rounded-control border border-border-subtle bg-surface px-2 text-left text-[11px] font-medium text-foreground hover:border-accent hover:bg-accent-subtle/40 cursor-pointer",
                OnClick = _ => AddElement(captured),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"arc-designer-tool-{kind.ToString().ToLowerInvariant()}";
            toolButtons.Add(btn);
        }

        var bandAddBtns = new NodeList(4)
        {
            AddBandBtn("Subreport", ReportBandKind.Subreport),
            AddBandBtn("CrossTab", ReportBandKind.CrossTab),
            AddBandBtn("Group Hdr", ReportBandKind.GroupHeader),
            AddBandBtn("Group Ftr", ReportBandKind.GroupFooter),
        };

        var outlineItems = new NodeList(def.Bands.Count);
        foreach (ReportBand band in def.Bands)
        {
            string bId = band.Id;
            bool isBandSel = string.Equals(selBandId, bId, StringComparison.Ordinal) && selElId is null;
            var elKids = new NodeList(band.Elements.Count);
            foreach (ReportElement el in band.Elements)
            {
                string eId = el.Id;
                bool isElSel = string.Equals(selElId, eId, StringComparison.Ordinal);
                var elBtn = new UIButton($"  • {el.Name} ({el.Kind})")
                {
                    Class = ReportUiParts.Cn(
                        "h-6 w-full truncate rounded-control border-0 px-2 text-left text-[11px] cursor-pointer",
                        isElSel ? "bg-accent-subtle text-accent font-medium" : "bg-transparent text-secondary hover:bg-surface-muted"),
                    OnClick = _ => SelectElement(bId, eId),
                };
                elBtn.Attributes["type"] = "button";
                elKids.Add(elBtn);
            }

            var bBtn = new UIButton($"{band.Name}  ({band.HeightMm:0.#}mm)")
            {
                Class = ReportUiParts.Cn(
                    "h-7 w-full truncate rounded-control border-0 px-2 text-left text-[11px] font-semibold cursor-pointer",
                    isBandSel ? "bg-accent-subtle text-accent" : "bg-surface-muted/70 text-foreground hover:bg-surface-muted"),
                OnClick = _ => SelectBand(bId),
            };
            bBtn.Attributes["type"] = "button";

            var groupKids = new NodeList(2) { bBtn };
            if (elKids.Count > 0) groupKids.Add(new Div { Class = "flex flex-col gap-0.5 pl-1 pt-0.5", Children = elKids });
            outlineItems.Add(new Div { Class = "flex flex-col", Children = groupKids });
        }

        var sidebar = new Div
        {
            Class = "flex w-56 shrink-0 flex-col gap-3 overflow-auto border-r border-border bg-surface p-3",
            Children =
            [
                new UIText("Toolbox") { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted" },
                new Div { Class = "grid grid-cols-2 gap-1", Children = toolButtons },
                new UIText("Add Band") { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted" },
                new Div { Class = "grid grid-cols-2 gap-1", Children = bandAddBtns },
                new UIText("Band Outline") { Class = "border-t border-border-subtle pt-2 text-[11px] font-semibold uppercase tracking-wide text-muted" },
                new Div { Class = "flex flex-col gap-1", Children = outlineItems },
            ],
        };
        sidebar.Attributes["data-slot"] = "arc-designer-sidebar";
        return sidebar;
    }

    private UIButton AddBandBtn(string label, ReportBandKind kind)
    {
        var btn = new UIButton(label)
        {
            Class = "h-6 rounded-control border border-dashed border-border bg-surface px-1.5 text-[10px] font-medium text-secondary hover:border-accent hover:text-accent cursor-pointer",
            OnClick = _ => AddBand(kind),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"arc-designer-add-{kind.ToString().ToLowerInvariant()}";
        return btn;
    }

    private Node BuildDesignCanvas(ReportDefinition def, string? selBandId, string? selElId, double zoom, bool showGrid, bool showBg)
    {
        double pxPerMm = ReportUnits.Px96PerMm * zoom;
        (double pageWMm, _) = def.PageSettings.GetDimensionsMm();
        double contentWMm = def.PageSettings.GetContentWidthMm();
        double leftMarginMm = Math.Max(0.0, def.PageSettings.Margins.LeftMm);
        double totalBandsH = def.Bands.Sum(static b => Math.Max(8.0, b.HeightMm)) + def.PageSettings.Margins.TopMm + def.PageSettings.Margins.BottomMm + 20.0;

        float pageWPx = (float)(pageWMm * pxPerMm);
        float pageHPx = (float)(Math.Max(220.0, totalBandsH) * pxPerMm);

        var bandNodes = new NodeList(def.Bands.Count);
        double curY = Math.Max(0.0, def.PageSettings.Margins.TopMm);

        foreach (ReportBand band in def.Bands)
        {
            string bId = band.Id;
            double bh = Math.Max(8.0, band.HeightMm);
            bool isBandSel = string.Equals(selBandId, bId, StringComparison.Ordinal) && selElId is null;
            float leftPx = (float)(leftMarginMm * pxPerMm);
            float topPx = (float)(curY * pxPerMm);
            float widthPx = (float)(contentWMm * pxPerMm);
            float heightPx = (float)(bh * pxPerMm);

            var elNodes = new NodeList(band.Elements.Count + 1)
            {
                new Div
                {
                    Class = "pointer-events-none absolute left-1 top-0.5 text-[9px] font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText($"{band.Name} ({band.HeightMm:0.#}mm)")],
                },
            };

            foreach (ReportElement el in band.Elements)
            {
                elNodes.Add(BuildCanvasElement(band, el, string.Equals(selElId, el.Id, StringComparison.Ordinal), pxPerMm));
            }

            var bandBox = new Div
            {
                Class = ReportUiParts.Cn(
                    "absolute border border-dashed",
                    isBandSel ? "border-accent bg-accent-subtle/15" : "border-border bg-transparent"),
                Style = string.Format(
                    CultureInfo.InvariantCulture,
                    "left:{0:0.##}px;top:{1:0.##}px;width:{2:0.##}px;height:{3:0.##}px;",
                    leftPx, topPx, widthPx, heightPx),
                OnPointerDown = _ => SelectBand(bId),
                Children = elNodes,
            };
            bandBox.Attributes["data-slot"] = "arc-designer-band";
            bandBox.Attributes["data-band-id"] = bId;
            bandNodes.Add(bandBox);

            curY += bh;
        }

        // Background grid & 套打 overlay guides
        var bgSurface = new DrawingSurface(ctx =>
        {
            DrawingContext dc = ctx.DrawingContext;
            Rect r = ctx.ContentBox;
            dc.FillRect(r, Color.White);
            if (showBg && _workingTemplate is not null && !string.IsNullOrWhiteSpace(_workingTemplate.BackgroundImageBase64))
            {
                dc.FillRect(r, new Color(0.95f, 0.90f, 0.72f, 0.22f));
            }
            if (showGrid)
            {
                double step = Math.Max(2.0, GridSizeMm > 0 ? GridSizeMm : 2.0);
                double drawStep = step * pxPerMm < 6.0 ? step * 5.0 : step;
                var gridColor = new Color(0.58f, 0.64f, 0.72f, 0.24f);
                var lines = new List<LineSegment>(64);
                for (double xm = drawStep; xm < pageWMm; xm += drawStep)
                {
                    float x = r.Left + (float)(xm * pxPerMm);
                    lines.Add(new LineSegment(new Point(x, r.Top), new Point(x, r.Bottom)));
                }
                for (double ym = drawStep; ym < Math.Max(220.0, totalBandsH); ym += drawStep)
                {
                    float y = r.Top + (float)(ym * pxPerMm);
                    lines.Add(new LineSegment(new Point(r.Left, y), new Point(r.Right, y)));
                }
                if (lines.Count > 0)
                {
                    dc.DrawLines(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(lines), gridColor, new Stroke(0.6f));
                }
            }
        })
        {
            Key = "__arc-designer-grid",
            Width = pageWPx,
            Height = pageHPx,
            PaintVersion = (showGrid ? 1 : 0) + (showBg ? 2 : 0) + (int)Math.Round(zoom * 100),
            AlwaysRepaint = false,
            Class = "block pointer-events-none",
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0:0.##}px;height:{1:0.##}px;", pageWPx, pageHPx),
        };

        var sheetChildren = new NodeList(bandNodes.Count + 1) { bgSurface };
        foreach (Node bn in bandNodes) sheetChildren.Add(bn);

        var sheet = new Div
        {
            Class = "arc-rpt-paper relative shrink-0 border border-border bg-white",
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0:0.##}px;height:{1:0.##}px;", pageWPx, pageHPx),
            OnPointerMove = e => HandleCanvasPointerMove(e, pxPerMm),
            OnPointerUp = _ => EndDrag(),
            Children = sheetChildren,
        };
        sheet.Attributes["data-slot"] = "arc-designer-canvas";

        return new Div
        {
            Class = "flex flex-1 items-start justify-center overflow-auto bg-surface-muted/60 p-6",
            Children = [sheet],
        };
    }

    private Node BuildCanvasElement(ReportBand band, ReportElement el, bool isSelected, double pxPerMm)
    {
        string bId = band.Id;
        string eId = el.Id;
        float left = (float)(el.XMm * pxPerMm);
        float top = (float)(el.YMm * pxPerMm);
        float width = Math.Max(8f, (float)(el.WidthMm * pxPerMm));
        float height = Math.Max(6f, (float)(el.HeightMm * pxPerMm));

        string previewText = el.Kind switch
        {
            ReportElementKind.Field => el.Expression ?? "[Field]",
            ReportElementKind.Barcode => $"{el.BarcodeType}: {el.Text ?? el.Expression}",
            ReportElementKind.CheckBox => $"[{(el.Checked ? "x" : " ")}] {el.Text}",
            ReportElementKind.Table => $"Table ({el.TableColumns.Count} cols)",
            ReportElementKind.Chart => $"{el.ChartKind} Chart: {el.ChartTitle ?? el.Name}",
            ReportElementKind.Custom => $"Custom: {el.CustomTypeKey ?? el.Name}",
            ReportElementKind.Image => el.Text ?? "Image",
            ReportElementKind.Line => string.Empty,
            ReportElementKind.Rect => el.Name,
            _ => el.Text ?? el.Name,
        };

        var kids = new NodeList(2)
        {
            new UIText(previewText) { Class = "pointer-events-none truncate px-1 text-[10px] text-foreground" },
        };

        if (isSelected)
        {
            var handle = new Div
            {
                Class = "absolute -bottom-1 -right-1 h-2.5 w-2.5 cursor-nwse-resize rounded-sm bg-accent",
                OnPointerDown = e =>
                {
                    e.StopPropagation();
                    BeginDrag(DragMode.Resize, bId, eId, e.Position, el);
                },
            };
            handle.Attributes["data-slot"] = "arc-designer-resize-handle";
            kids.Add(handle);
        }

        var box = new Div
        {
            Class = ReportUiParts.Cn(
                "absolute flex cursor-move items-center overflow-visible rounded-[2px] border",
                isSelected ? "border-accent bg-accent-subtle/40 ring-1 ring-accent" : "border-border-strong/70 bg-surface/85"),
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left:{0:0.##}px;top:{1:0.##}px;width:{2:0.##}px;height:{3:0.##}px;",
                left, top, width, height),
            OnPointerDown = e =>
            {
                e.StopPropagation();
                SelectElement(bId, eId);
                BeginDrag(DragMode.Move, bId, eId, e.Position, el);
            },
            Children = kids,
        };
        box.Attributes["data-slot"] = "arc-designer-element";
        box.Attributes["data-element-id"] = eId;
        return box;
    }

    private void BeginDrag(DragMode mode, string bandId, string elementId, Point startPointer, ReportElement el)
    {
        _dragMode = mode;
        _dragBandId = bandId;
        _dragElementId = elementId;
        _dragStartPointer = startPointer;
        _dragOrigX = el.XMm;
        _dragOrigY = el.YMm;
        _dragOrigW = el.WidthMm;
        _dragOrigH = el.HeightMm;
        _dragSnapshotPushed = false;
    }

    private void HandleCanvasPointerMove(PointerEvent e, double pxPerMm)
    {
        if (_dragMode == DragMode.None || _dragBandId is null || _dragElementId is null || pxPerMm <= 0.0) return;
        ReportDefinition def = EnsureWorkingState();
        (_, ReportElement? el) = FindElement(def, _dragBandId, _dragElementId);
        if (el is null) { EndDrag(); return; }

        double dxMm = (e.Position.X - _dragStartPointer.X) / pxPerMm;
        double dyMm = (e.Position.Y - _dragStartPointer.Y) / pxPerMm;
        if (!_dragSnapshotPushed && (Math.Abs(dxMm) > 0.2 || Math.Abs(dyMm) > 0.2))
        {
            PushUndo();
            _dragSnapshotPushed = true;
        }

        if (_dragMode == DragMode.Move)
        {
            el.XMm = Math.Max(0.0, Snap(_dragOrigX + dxMm));
            el.YMm = Math.Max(0.0, Snap(_dragOrigY + dyMm));
        }
        else if (_dragMode == DragMode.Resize)
        {
            el.WidthMm = Math.Max(4.0, Snap(_dragOrigW + dxMm));
            el.HeightMm = Math.Max(3.0, Snap(_dragOrigH + dyMm));
        }
        NotifyChanged();
    }

    private void EndDrag()
    {
        _dragMode = DragMode.None;
        _dragBandId = null;
        _dragElementId = null;
        _dragSnapshotPushed = false;
    }

    private Node BuildInspector(ReportDefinition def, string? selBandId, string? selElId)
    {
        var sections = new NodeList(4);
        (ReportBand? band, ReportElement? el) = FindElement(def, selBandId, selElId);
        band ??= FindBand(def, selBandId);

        if (el is not null && band is not null)
        {
            sections.Add(BuildElementInspector(band, el));
        }
        else if (band is not null)
        {
            sections.Add(BuildBandInspector(band));
        }
        else
        {
            sections.Add(new UIText("Select a band or element on the canvas to inspect its properties.") { Class = "text-xs text-muted" });
        }

        // Always provide 套打 Print Calibration section
        sections.Add(BuildCalibrationInspector());

        var panel = new Div
        {
            Class = "flex w-64 shrink-0 flex-col gap-3 overflow-auto border-l border-border bg-surface p-3",
            Children = sections,
        };
        panel.Attributes["data-slot"] = "arc-designer-inspector";
        panel.Attributes["aria-label"] = "Property inspector";
        return panel;
    }

    private Node BuildElementInspector(ReportBand band, ReportElement el)
    {
        var kids = new NodeList(10)
        {
            new Div
            {
                Class = "flex items-center justify-between border-b border-border-subtle pb-1.5",
                Children =
                [
                    new UIText($"{el.Kind} Properties") { Class = "text-xs font-semibold text-foreground" },
                    SmallBtn("Delete", "Delete selected element", false, () => DeleteSelected(), "arc-designer-delete"),
                ],
            },
            LabeledInput("Name", el.Name, v => { PushUndo(); el.Name = v; NotifyChanged(); }),
            new Div
            {
                Class = "grid grid-cols-2 gap-1.5",
                Children =
                [
                    NumField("X (mm)", el.XMm, v => { PushUndo(); el.XMm = Math.Max(0, v); NotifyChanged(); }),
                    NumField("Y (mm)", el.YMm, v => { PushUndo(); el.YMm = Math.Max(0, v); NotifyChanged(); }),
                    NumField("Width (mm)", el.WidthMm, v => { PushUndo(); el.WidthMm = Math.Max(2, v); NotifyChanged(); }),
                    NumField("Height (mm)", el.HeightMm, v => { PushUndo(); el.HeightMm = Math.Max(2, v); NotifyChanged(); }),
                ],
            },
        };

        if (el.Kind is ReportElementKind.Text or ReportElementKind.CheckBox or ReportElementKind.Image or ReportElementKind.Barcode)
        {
            kids.Add(LabeledInput("Text", el.Text ?? string.Empty, v => { PushUndo(); el.Text = v; NotifyChanged(); }));
        }
        if (el.Kind is ReportElementKind.Field or ReportElementKind.CheckBox or ReportElementKind.Barcode or ReportElementKind.Image)
        {
            kids.Add(LabeledInput("Expression", el.Expression ?? string.Empty, v => { PushUndo(); el.Expression = v; NotifyChanged(); }));
        }
        if (el.Kind is ReportElementKind.Field or ReportElementKind.Text)
        {
            kids.Add(NumField("Font (pt)", el.FontSizePt, v => { PushUndo(); el.FontSizePt = Math.Clamp(v, 5, 72); NotifyChanged(); }));
            kids.Add(new Checkbox
            {
                Checked = el.Bold,
                Label = "Bold",
                CheckedChanged = v => { PushUndo(); el.Bold = v; NotifyChanged(); },
            });
        }
        if (el.Kind == ReportElementKind.Barcode)
        {
            kids.Add(new Div
            {
                Class = "flex flex-wrap gap-1",
                Children =
                [
                    BarcodeTypeBtn(el, ReportBarcodeType.QrCode, "QR"),
                    BarcodeTypeBtn(el, ReportBarcodeType.Code128, "C128"),
                    BarcodeTypeBtn(el, ReportBarcodeType.Ean13, "EAN13"),
                    BarcodeTypeBtn(el, ReportBarcodeType.DataMatrix, "DM"),
                ],
            });
        }
        if (el.Kind == ReportElementKind.Table)
        {
            kids.Add(new Checkbox
            {
                Checked = el.RepeatHeaderOnNewPage,
                Label = "Repeat header on new page",
                CheckedChanged = v => { PushUndo(); el.RepeatHeaderOnNewPage = v; NotifyChanged(); },
            });
        }
        if (el.Kind == ReportElementKind.Chart)
        {
            kids.Add(new Div
            {
                Class = "flex flex-wrap gap-1",
                Children =
                [
                    ChartKindBtn(el, ReportChartKind.Bar, "Bar"),
                    ChartKindBtn(el, ReportChartKind.Line, "Line"),
                    ChartKindBtn(el, ReportChartKind.Pie, "Pie"),
                ],
            });
            kids.Add(LabeledInput("Chart Title", el.ChartTitle ?? string.Empty, v => { PushUndo(); el.ChartTitle = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Data Key", el.ChartDataKey ?? string.Empty, v => { PushUndo(); el.ChartDataKey = string.IsNullOrWhiteSpace(v) ? null : v; NotifyChanged(); }));
            kids.Add(LabeledInput("Label Expr", el.ChartLabelExpression ?? string.Empty, v => { PushUndo(); el.ChartLabelExpression = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Value Expr", el.ChartValueExpression ?? string.Empty, v => { PushUndo(); el.ChartValueExpression = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Series Color", el.ChartSeriesColor ?? "#2563EB", v => { PushUndo(); el.ChartSeriesColor = v; NotifyChanged(); }));
        }
        if (el.Kind == ReportElementKind.Custom)
        {
            kids.Add(LabeledInput("Custom Type Key", el.CustomTypeKey ?? string.Empty, v => { PushUndo(); el.CustomTypeKey = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Text", el.Text ?? string.Empty, v => { PushUndo(); el.Text = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Expression", el.Expression ?? string.Empty, v => { PushUndo(); el.Expression = v; NotifyChanged(); }));
        }
        _ = band;
        return new Div { Class = "flex flex-col gap-2", Children = kids };
    }

    private UIButton ChartKindBtn(ReportElement el, ReportChartKind kind, string label)
        => ToggleBtn(label, $"Set chart kind {kind}", el.ChartKind == kind, () =>
        {
            PushUndo();
            el.ChartKind = kind;
            NotifyChanged();
        }, $"arc-designer-chart-{label.ToLowerInvariant()}");

    private UIButton BarcodeTypeBtn(ReportElement el, ReportBarcodeType type, string label)
        => ToggleBtn(label, $"Set barcode type {type}", el.BarcodeType == type, () =>
        {
            PushUndo();
            el.BarcodeType = type;
            NotifyChanged();
        }, $"arc-designer-bc-{label.ToLowerInvariant()}");

    private Node BuildBandInspector(ReportBand band)
    {
        var kids = new NodeList(8)
        {
            new Div
            {
                Class = "flex items-center justify-between border-b border-border-subtle pb-1.5",
                Children =
                [
                    new UIText($"{band.Kind} Band") { Class = "text-xs font-semibold text-foreground" },
                    SmallBtn("Delete", "Delete selected band", false, () => DeleteSelected(), "arc-designer-delete-band"),
                ],
            },
            LabeledInput("Name", band.Name, v => { PushUndo(); band.Name = v; NotifyChanged(); }),
            NumField("Height (mm)", band.HeightMm, v => { PushUndo(); band.HeightMm = Math.Max(4, v); NotifyChanged(); }),
            new Checkbox { Checked = band.KeepTogether, Label = "Keep together", CheckedChanged = v => { PushUndo(); band.KeepTogether = v; NotifyChanged(); } },
            new Checkbox { Checked = band.PageBreakBefore, Label = "Page break before", CheckedChanged = v => { PushUndo(); band.PageBreakBefore = v; NotifyChanged(); } },
        };

        if (band.Kind == ReportBandKind.GroupHeader)
        {
            kids.Add(LabeledInput("Group Expr", band.GroupExpression ?? string.Empty, v => { PushUndo(); band.GroupExpression = v; NotifyChanged(); }));
            kids.Add(new Checkbox { Checked = band.RepeatOnEveryPage, Label = "Repeat on every page", CheckedChanged = v => { PushUndo(); band.RepeatOnEveryPage = v; NotifyChanged(); } });
        }
        if (band.Kind == ReportBandKind.Subreport)
        {
            kids.Add(LabeledInput("Subreport Data Key", band.SubreportDataKey ?? string.Empty, v => { PushUndo(); band.SubreportDataKey = v; NotifyChanged(); }));
        }
        if (band.Kind == ReportBandKind.CrossTab && band.CrossTab is { } ct)
        {
            kids.Add(LabeledInput("Row Field", ct.RowField, v => { PushUndo(); ct.RowField = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Column Field", ct.ColumnField, v => { PushUndo(); ct.ColumnField = v; NotifyChanged(); }));
            kids.Add(LabeledInput("Value Field", ct.ValueField, v => { PushUndo(); ct.ValueField = v; NotifyChanged(); }));
        }
        return new Div { Class = "flex flex-col gap-2", Children = kids };
    }

    private Node BuildCalibrationInspector()
    {
        double ox = _workingTemplate?.OffsetXMm ?? 0.0;
        double oy = _workingTemplate?.OffsetYMm ?? 0.0;
        double sx = _workingTemplate?.ScaleX ?? 1.0;
        double sy = _workingTemplate?.ScaleY ?? 1.0;

        var box = new Div
        {
            Class = "flex flex-col gap-2 border-t border-border-subtle pt-2.5",
            Children =
            [
                new UIText("Print Calibration (套打)") { Class = "text-xs font-semibold text-foreground" },
                new Div
                {
                    Class = "flex items-center justify-between text-[11px] tabular-nums",
                    Children =
                    [
                        new UIText($"Offset X: {ox:0.##} mm"),
                        new Div
                        {
                            Class = "flex gap-1",
                            Children =
                            [
                                SmallBtn("-", "Offset X -0.5mm", false, () => UpdateCalibration(ox - 0.5, oy, sx, sy), "arc-designer-ox-minus"),
                                SmallBtn("+", "Offset X +0.5mm", false, () => UpdateCalibration(ox + 0.5, oy, sx, sy), "arc-designer-ox-plus"),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between text-[11px] tabular-nums",
                    Children =
                    [
                        new UIText($"Offset Y: {oy:0.##} mm"),
                        new Div
                        {
                            Class = "flex gap-1",
                            Children =
                            [
                                SmallBtn("-", "Offset Y -0.5mm", false, () => UpdateCalibration(ox, oy - 0.5, sx, sy), "arc-designer-oy-minus"),
                                SmallBtn("+", "Offset Y +0.5mm", false, () => UpdateCalibration(ox, oy + 0.5, sx, sy), "arc-designer-oy-plus"),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-2 gap-1.5",
                    Children =
                    [
                        NumField("Scale X", sx, v => UpdateCalibration(ox, oy, v, sy)),
                        NumField("Scale Y", sy, v => UpdateCalibration(ox, oy, sx, v)),
                    ],
                },
                SmallBtn("Reset Offsets", "Reset calibration offsets to zero", false, () => UpdateCalibration(0, 0, 1.0, 1.0), "arc-designer-cal-reset"),
            ],
        };
        box.Attributes["data-slot"] = "arc-designer-calibration";
        return box;
    }

    private Node BuildJsonDrawer(string jsonVal)
    {
        var area = new UITextArea
        {
            Value = jsonVal,
            Class = "h-36 w-full rounded-control border border-border bg-background p-2 font-mono text-[11px] text-foreground outline-none focus:border-accent",
            OnInput = e => _jsonText.Value = e.Value,
        };
        area.Attributes["aria-label"] = "Report JSON payload";

        var drawer = new Div
        {
            Class = "flex shrink-0 flex-col gap-2 border-t border-border bg-surface-raised p-3",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new UIText("JSON Definition") { Class = "text-xs font-semibold text-foreground" },
                        new Div
                        {
                            Class = "flex gap-1.5",
                            Children =
                            [
                                SmallBtn("Generate", "Serialize current definition to JSON", false, () => SaveJson(true), "arc-designer-json-gen"),
                                SmallBtn("Apply", "Load JSON into designer", false, () => { if (LoadJson(_jsonText.Peek())) _jsonDrawerOpen.Value = false; }, "arc-designer-json-apply"),
                                SmallBtn("Close", "Close JSON drawer", false, () => _jsonDrawerOpen.Value = false, "arc-designer-json-close"),
                            ],
                        },
                    ],
                },
                area,
            ],
        };
        drawer.Attributes["data-slot"] = "arc-designer-json-drawer";
        return drawer;
    }

    private void HandleKeyDown(KeyEvent e)
    {
        bool mod = ArcPlatformShortcuts.HasPrimaryModifier(e);
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        if (mod && string.Equals(e.Key, "z", StringComparison.OrdinalIgnoreCase))
        {
            if (shift) Redo(); else Undo();
            e.PreventDefault();
            return;
        }
        if (mod && string.Equals(e.Key, "y", StringComparison.OrdinalIgnoreCase))
        {
            Redo();
            e.PreventDefault();
            return;
        }
        if (string.Equals(e.Key, "Delete", StringComparison.Ordinal) || string.Equals(e.Key, "Backspace", StringComparison.Ordinal))
        {
            DeleteSelected();
            e.PreventDefault();
            return;
        }

        string? bId = _selectedBandId.Peek();
        string? eId = _selectedElementId.Peek();
        if (bId is not null && eId is not null)
        {
            double step = shift ? 0.5 : (GridSizeMm > 0 ? GridSizeMm : 2.0);
            (_, ReportElement? el) = FindElement(EnsureWorkingState(), bId, eId);
            if (el is null) return;
            if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal)) { MoveElement(bId, eId, el.XMm - step, el.YMm); e.PreventDefault(); }
            else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal)) { MoveElement(bId, eId, el.XMm + step, el.YMm); e.PreventDefault(); }
            else if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)) { MoveElement(bId, eId, el.XMm, el.YMm - step); e.PreventDefault(); }
            else if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal)) { MoveElement(bId, eId, el.XMm, el.YMm + step); e.PreventDefault(); }
        }
    }

    private static Node LabeledInput(string label, string value, Action<string> onChanged)
    {
        var input = new UIInput
        {
            Value = value,
            Class = "h-7 w-full rounded-control border border-border bg-background px-2 text-xs text-foreground outline-none focus:border-accent",
            OnInput = e => onChanged(e.Value),
        };
        input.Attributes["aria-label"] = label;
        return new Div
        {
            Class = "flex flex-col gap-0.5",
            Children = [new UIText(label) { Class = "text-[10px] text-muted" }, input],
        };
    }

    private static Node NumField(string label, double value, Action<double> onChanged)
    {
        var input = new UIInput
        {
            Value = value.ToString("0.##", CultureInfo.InvariantCulture),
            Class = "h-7 w-full rounded-control border border-border bg-background px-2 text-xs tabular-nums text-foreground outline-none focus:border-accent",
            OnInput = e =>
            {
                if (double.TryParse(e.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && double.IsFinite(parsed))
                {
                    onChanged(parsed);
                }
            },
        };
        input.Attributes["aria-label"] = label;
        return new Div
        {
            Class = "flex flex-col gap-0.5",
            Children = [new UIText(label) { Class = "text-[10px] text-muted" }, input],
        };
    }

    private static UIButton SmallBtn(string label, string ariaLabel, bool disabled, Action onClick, string slot)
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

    private static UIButton ToggleBtn(string label, string ariaLabel, bool active, Action onClick, string slot)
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
}
