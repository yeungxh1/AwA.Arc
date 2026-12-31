using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Pro;

/// <summary>
/// Visual WYSIWYG drag-and-drop Form Designer built on a 12-column grid-snapping canvas.
/// Features a field palette (Text, Number, Date, Select, Checkbox, Switch, TextArea, Lookup, SectionHeader),
/// pointer drag-move and horizontal column-span resize with snap-to-grid, property &amp; validation inspector,
/// Undo/Redo stack via NativeAOT JSON snapshots, JSON save/load drawer, and instant live preview via
/// <see cref="FormSchemaRenderer"/>.
/// </summary>
public sealed partial class FormDesigner : Component
{
    private const int MaxHistoryEntries = 100;
    private const double CanvasWidthPx = 720.0;
    private const double RowHeightPx = 72.0;

    private readonly State<int> _revision = new(0);
    private readonly State<string?> _selectedFieldId = new((string?)null);
    private readonly State<bool> _previewMode = new(false);
    private readonly State<bool> _snapToGrid = new(true);
    private readonly State<bool> _jsonDrawerOpen = new(false);
    private readonly State<string> _jsonText = new(string.Empty);
    private readonly State<string> _statusMessage = new(string.Empty);

    private readonly List<string> _undoStack = new();
    private readonly List<string> _redoStack = new();

    private FormSchema? _workingSchema;
    private FormSchema? _boundSchemaProp;

    private enum DragMode { None, Move, Resize }
    private DragMode _dragMode;
    private string? _dragFieldId;
    private Point _dragStartPointer;
    private int _dragOrigRow;
    private int _dragOrigCol;
    private int _dragOrigSpan;
    private bool _dragSnapshotPushed;

    /// <summary>Initial or bound <see cref="FormSchema"/>.</summary>
    public FormSchema? Schema { get; set; }

    /// <summary>Callback raised whenever the form schema changes.</summary>
    public Action<FormSchema>? OnSchemaChanged { get; set; }

    /// <summary>Callback raised when JSON is saved via <see cref="SaveJson"/>.</summary>
    public Action<string>? OnJsonSaved { get; set; }

    /// <summary>Optional callback invoked when the user submits the form in Live Preview mode.</summary>
    public Action<IReadOnlyDictionary<string, string?>>? OnPreviewSubmit { get; set; }

    public string? AccessibleLabel { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public FormSchema CurrentSchema => EnsureWorkingState();
    public string? SelectedFieldId => _selectedFieldId.Peek();
    public bool IsPreviewMode => _previewMode.Peek();
    public bool IsSnapToGrid => _snapToGrid.Peek();
    public bool CanUndo => _undoStack.Count > 0;
    public bool CanRedo => _redoStack.Count > 0;
    public string StatusMessage => _statusMessage.Peek();

    protected override void OnMount()
    {
        EnsureWorkingState();
    }

    // ------------------------------------------------------------------ Working State & History

    private FormSchema EnsureWorkingState()
    {
        if (Schema is not null && !ReferenceEquals(_boundSchemaProp, Schema))
        {
            _boundSchemaProp = Schema;
            _workingSchema = Schema.Clone();
            _undoStack.Clear();
            _redoStack.Clear();
        }
        _workingSchema ??= FormSchema.CreateDefault();
        return _workingSchema;
    }

    private string CaptureSnapshot() => EnsureWorkingState().ToJson(indented: false);

    private void RestoreSnapshot(string json)
    {
        FormSchema? restored = FormSchema.FromJson(json);
        if (restored is not null)
        {
            _workingSchema = restored;
            OnSchemaChanged?.Invoke(restored.Clone());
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
        if (_workingSchema is not null)
        {
            OnSchemaChanged?.Invoke(_workingSchema.Clone());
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

    public void SelectField(string? fieldId) => _selectedFieldId.Value = fieldId;

    /// <summary>Adds a new field of <paramref name="kind"/> placed at the next available row.</summary>
    public FormFieldSchema AddField(FormDesignerFieldKind kind)
    {
        FormSchema schema = EnsureWorkingState();
        PushUndo();
        int nextRow = schema.Fields.Count == 0 ? 0 : schema.Fields.Max(static f => f.Row) + 1;
        int cols = Math.Clamp(schema.Columns, 1, 24);
        int span = kind is FormDesignerFieldKind.SectionHeader or FormDesignerFieldKind.TextArea
            ? cols
            : Math.Max(1, cols / 2);

        string baseKey = kind.ToString().ToLowerInvariant();
        int idx = schema.Fields.Count + 1;
        string key = $"{baseKey}_{idx}";

        var field = new FormFieldSchema
        {
            Key = key,
            Label = kind switch
            {
                FormDesignerFieldKind.SectionHeader => $"Section {idx}",
                FormDesignerFieldKind.TextArea => "Notes",
                FormDesignerFieldKind.Checkbox => "Accept Terms",
                FormDesignerFieldKind.Switch => "Active",
                _ => $"{kind} Field {idx}",
            },
            Kind = kind,
            Row = nextRow,
            Column = 0,
            ColumnSpan = span,
            Placeholder = kind is FormDesignerFieldKind.Text or FormDesignerFieldKind.TextArea ? "Enter value..." : null,
            Options = kind is FormDesignerFieldKind.Select or FormDesignerFieldKind.Lookup
                ? [new FormFieldOption("opt1", "Option 1"), new FormFieldOption("opt2", "Option 2")]
                : new List<FormFieldOption>(),
        };

        schema.Fields.Add(field);
        _selectedFieldId.Value = field.Id;
        NotifyChanged($"Added {kind} field '{field.Label}'");
        return field;
    }

    /// <summary>Moves a field to the specified grid <paramref name="row"/> and <paramref name="column"/>.</summary>
    public bool MoveField(string fieldId, int row, int column)
    {
        FormSchema schema = EnsureWorkingState();
        FormFieldSchema? f = FindField(schema, fieldId);
        if (f is null) return false;
        int cols = Math.Clamp(schema.Columns, 1, 24);
        int clampedRow = Math.Max(0, row);
        int clampedCol = Math.Clamp(column, 0, Math.Max(0, cols - f.ColumnSpan));
        PushUndo();
        f.Row = clampedRow;
        f.Column = clampedCol;
        NotifyChanged($"Moved '{f.Label}' to row {clampedRow + 1}, col {clampedCol + 1}");
        return true;
    }

    /// <summary>Resizes a field's horizontal <see cref="FormFieldSchema.ColumnSpan"/>.</summary>
    public bool ResizeField(string fieldId, int columnSpan)
    {
        FormSchema schema = EnsureWorkingState();
        FormFieldSchema? f = FindField(schema, fieldId);
        if (f is null) return false;
        int cols = Math.Clamp(schema.Columns, 1, 24);
        int maxSpan = Math.Max(1, cols - f.Column);
        int clampedSpan = Math.Clamp(columnSpan, 1, maxSpan);
        PushUndo();
        f.ColumnSpan = clampedSpan;
        NotifyChanged($"Resized '{f.Label}' span to {clampedSpan}/{cols}");
        return true;
    }

    /// <summary>Deletes the currently selected field.</summary>
    public bool DeleteSelected()
    {
        FormSchema schema = EnsureWorkingState();
        string? selId = _selectedFieldId.Peek();
        if (string.IsNullOrEmpty(selId)) return false;
        int idx = schema.Fields.FindIndex(f => string.Equals(f.Id, selId, StringComparison.Ordinal));
        if (idx < 0) return false;
        PushUndo();
        string label = schema.Fields[idx].Label;
        schema.Fields.RemoveAt(idx);
        _selectedFieldId.Value = schema.Fields.FirstOrDefault()?.Id;
        NotifyChanged($"Deleted '{label}'");
        return true;
    }

    /// <summary>Updates a field's properties cleanly inside an Undo checkpoint.</summary>
    public bool UpdateField(string fieldId, Action<FormFieldSchema> mutate)
    {
        ArgumentNullException.ThrowIfNull(mutate);
        FormSchema schema = EnsureWorkingState();
        FormFieldSchema? f = FindField(schema, fieldId);
        if (f is null) return false;
        PushUndo();
        mutate(f);
        NotifyChanged($"Updated '{f.Label}'");
        return true;
    }

    public void TogglePreview() => _previewMode.Value = !_previewMode.Peek();

    public void ToggleSnapToGrid() => _snapToGrid.Value = !_snapToGrid.Peek();

    public string SaveJson(bool indented = true)
    {
        string json = EnsureWorkingState().ToJson(indented);
        _jsonText.Value = json;
        _statusMessage.Value = $"Saved Form JSON ({json.Length:N0} chars)";
        OnJsonSaved?.Invoke(json);
        return json;
    }

    public bool LoadJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            FormSchema? loaded = FormSchema.FromJson(json);
            if (loaded is null) return false;
            PushUndo();
            _workingSchema = loaded;
            _selectedFieldId.Value = loaded.Fields.FirstOrDefault()?.Id;
            NotifyChanged("Loaded Form JSON");
            return true;
        }
        catch (Exception ex)
        {
            _statusMessage.Value = $"Invalid JSON: {ex.Message}";
            return false;
        }
    }

    private static FormFieldSchema? FindField(FormSchema schema, string? id)
        => string.IsNullOrEmpty(id) ? null : schema.Fields.FirstOrDefault(f => string.Equals(f.Id, id, StringComparison.Ordinal));

    // ------------------------------------------------------------------ Build UI

    protected override Node Build()
    {
        _ = ArcThemeManager.Tokens;
        _ = _revision.Value;
        bool preview = _previewMode.Value;
        bool snap = _snapToGrid.Value;
        string? selId = _selectedFieldId.Value;
        bool jsonOpen = _jsonDrawerOpen.Value;
        string jsonVal = _jsonText.Value;
        string status = _statusMessage.Value;

        FormSchema schema = EnsureWorkingState();

        var rootKids = new NodeList(4);
        rootKids.Add(BuildToolbar(schema, preview, snap));

        if (preview)
        {
            var renderer = new FormSchemaRenderer
            {
                Schema = schema.Clone(),
                OnSubmit = vals =>
                {
                    _statusMessage.Value = $"Preview submitted ({vals.Count} fields)";
                    OnPreviewSubmit?.Invoke(vals);
                },
                OnValidationFailed = errs =>
                {
                    _statusMessage.Value = $"Preview validation failed ({errs.Count} errors)";
                },
                Class = "border-0 rounded-none",
            };
            rootKids.Add(new Div
            {
                Class = "flex flex-1 items-start justify-center overflow-auto bg-surface-muted/50 p-6",
                Children = [new Div { Class = "w-full max-w-3xl", Children = [renderer] }],
            });
        }
        else
        {
            rootKids.Add(new Div
            {
                Class = "flex min-h-0 flex-1 overflow-hidden",
                Children =
                [
                    BuildPaletteSidebar(schema, selId),
                    BuildDesignCanvas(schema, selId),
                    BuildInspector(schema, selId),
                ],
            });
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
                    new UIText($"Fields: {schema.Fields.Count} · Undo: {_undoStack.Count} · Redo: {_redoStack.Count}") { Class = "tabular-nums text-muted" },
                ],
            };
            bar.Attributes["role"] = "status";
            bar.Attributes["data-slot"] = "arc-form-designer-status";
            rootKids.Add(bar);
        }

        var root = new Div
        {
            OnKeyDown = HandleKeyDown,
            Children = rootKids,
        };
        root.Attributes["role"] = "application";
        root.Attributes["aria-label"] = AccessibleLabel ?? "Form designer";
        root.Attributes["tabindex"] = "0";
        return ArcProParts.Style(
            root,
            "arc-form-designer",
            "relative flex h-full min-h-[520px] w-full flex-col overflow-hidden rounded-panel border border-border bg-background text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            Class,
            Rest);
    }

    private Node BuildToolbar(FormSchema schema, bool preview, bool snap)
    {
        var left = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                new UIText($"Form Designer — {schema.Title}") { Class = "pr-2 text-xs font-semibold text-foreground" },
                SmallBtn("Undo", "Undo last edit", _undoStack.Count == 0, () => Undo(), "arc-form-designer-undo"),
                SmallBtn("Redo", "Redo edit", _redoStack.Count == 0, () => Redo(), "arc-form-designer-redo"),
                ToggleBtn("Snap Grid", "Toggle snap to grid", snap, ToggleSnapToGrid, "arc-form-designer-snap"),
            ],
        };

        var previewBtn = new UIButton(preview ? "Back to Design" : "Live Preview")
        {
            Class = "h-7 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:opacity-90 cursor-pointer",
            OnClick = _ => TogglePreview(),
        };
        previewBtn.Attributes["type"] = "button";
        previewBtn.Attributes["data-slot"] = "arc-form-designer-preview-toggle";

        var right = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                SmallBtn("Save JSON", "Save schema JSON", false, () => { SaveJson(true); _jsonDrawerOpen.Value = true; }, "arc-form-designer-save-json"),
                SmallBtn("Load JSON", "Open JSON drawer", false, () => _jsonDrawerOpen.Value = !_jsonDrawerOpen.Peek(), "arc-form-designer-load-json"),
                previewBtn,
            ],
        };

        var bar = new Div
        {
            Class = "flex h-11 shrink-0 flex-wrap items-center justify-between gap-2 border-b border-border bg-surface px-3",
            Children = [left, right],
        };
        bar.Attributes["role"] = "toolbar";
        bar.Attributes["data-slot"] = "arc-form-designer-toolbar";
        return bar;
    }

    private Node BuildPaletteSidebar(FormSchema schema, string? selId)
    {
        var kinds = new[]
        {
            FormDesignerFieldKind.Text,
            FormDesignerFieldKind.Number,
            FormDesignerFieldKind.Date,
            FormDesignerFieldKind.Select,
            FormDesignerFieldKind.Checkbox,
            FormDesignerFieldKind.Switch,
            FormDesignerFieldKind.TextArea,
            FormDesignerFieldKind.Lookup,
            FormDesignerFieldKind.SectionHeader,
        };

        var paletteBtns = new NodeList(kinds.Length);
        foreach (FormDesignerFieldKind kind in kinds)
        {
            FormDesignerFieldKind captured = kind;
            var btn = new UIButton(kind == FormDesignerFieldKind.SectionHeader ? "Section" : kind.ToString())
            {
                Class = "h-7 rounded-control border border-border-subtle bg-surface px-2 text-left text-[11px] font-medium text-foreground hover:border-accent hover:bg-accent-subtle/40 cursor-pointer",
                OnClick = _ => AddField(captured),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = $"arc-form-palette-{kind.ToString().ToLowerInvariant()}";
            paletteBtns.Add(btn);
        }

        var ordered = schema.Fields.OrderBy(static f => f.Row).ThenBy(static f => f.Column).ToList();
        var outlineKids = new NodeList(ordered.Count);
        foreach (FormFieldSchema f in ordered)
        {
            string fid = f.Id;
            bool sel = string.Equals(selId, fid, StringComparison.Ordinal);
            var item = new UIButton($"{f.Label} ({f.Kind})")
            {
                Class = ArcProParts.Cn(
                    "h-6 w-full truncate rounded-control border-0 px-2 text-left text-[11px] cursor-pointer",
                    sel ? "bg-accent-subtle font-medium text-accent" : "bg-transparent text-secondary hover:bg-surface-muted"),
                OnClick = _ => SelectField(fid),
            };
            item.Attributes["type"] = "button";
            outlineKids.Add(item);
        }

        var sidebar = new Div
        {
            Class = "flex w-56 shrink-0 flex-col gap-3 overflow-auto border-r border-border bg-surface p-3",
            Children =
            [
                new UIText("Field Palette") { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted" },
                new Div { Class = "grid grid-cols-2 gap-1", Children = paletteBtns },
                new UIText("Field Outline") { Class = "border-t border-border-subtle pt-2 text-[11px] font-semibold uppercase tracking-wide text-muted" },
                new Div { Class = "flex flex-col gap-0.5", Children = outlineKids },
            ],
        };
        sidebar.Attributes["data-slot"] = "arc-form-designer-palette";
        return sidebar;
    }

    private Node BuildDesignCanvas(FormSchema schema, string? selId)
    {
        int cols = Math.Clamp(schema.Columns, 1, 24);
        int rows = Math.Max(4, (schema.Fields.Count == 0 ? 0 : schema.Fields.Max(static f => f.Row)) + 2);
        double colW = CanvasWidthPx / cols;
        double canvasH = rows * RowHeightPx;

        var bgGrid = new DrawingSurface(ctx =>
        {
            DrawingContext dc = ctx.DrawingContext;
            Rect r = ctx.ContentBox;
            dc.FillRect(r, Color.White);
            var lineColor = new Color(0.58f, 0.64f, 0.72f, 0.25f);
            var lines = new List<LineSegment>(cols + rows);
            for (int c = 1; c < cols; c++)
            {
                float x = r.Left + (float)(c * colW);
                lines.Add(new LineSegment(new Point(x, r.Top), new Point(x, r.Bottom)));
            }
            for (int rw = 1; rw < rows; rw++)
            {
                float y = r.Top + (float)(rw * RowHeightPx);
                lines.Add(new LineSegment(new Point(r.Left, y), new Point(r.Right, y)));
            }
            if (lines.Count > 0)
            {
                dc.DrawLines(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(lines), lineColor, new Stroke(0.75f));
            }
        })
        {
            Key = "__arc-form-designer-grid",
            Width = (float)CanvasWidthPx,
            Height = (float)canvasH,
            PaintVersion = cols * 100 + rows,
            AlwaysRepaint = false,
            Class = "block pointer-events-none",
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0:0}px;height:{1:0}px;", CanvasWidthPx, canvasH),
        };

        var sheetKids = new NodeList(schema.Fields.Count + 1) { bgGrid };
        foreach (FormFieldSchema f in schema.Fields)
        {
            sheetKids.Add(BuildCanvasFieldCard(f, cols, colW, string.Equals(selId, f.Id, StringComparison.Ordinal)));
        }

        var sheet = new Div
        {
            Class = "relative shrink-0 rounded-panel border border-border bg-white shadow-sm",
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0:0}px;height:{1:0}px;", CanvasWidthPx, canvasH),
            OnPointerMove = e => HandleCanvasPointerMove(e, cols, colW),
            OnPointerUp = _ => EndDrag(),
            Children = sheetKids,
        };
        sheet.Attributes["data-slot"] = "arc-form-designer-canvas";

        return new Div
        {
            Class = "flex flex-1 items-start justify-center overflow-auto bg-surface-muted/60 p-6",
            Children = [sheet],
        };
    }

    private Node BuildCanvasFieldCard(FormFieldSchema f, int cols, double colW, bool isSelected)
    {
        string fid = f.Id;
        int col = Math.Clamp(f.Column, 0, Math.Max(0, cols - 1));
        int span = Math.Clamp(f.ColumnSpan, 1, cols - col);
        double left = col * colW + 4.0;
        double top = Math.Max(0, f.Row) * RowHeightPx + 4.0;
        double width = Math.Max(40.0, span * colW - 8.0);
        double height = RowHeightPx - 8.0;

        string reqBadge = f.Validation.Required ? " *" : string.Empty;
        var cardKids = new NodeList(3)
        {
            new Div
            {
                Class = "pointer-events-none flex items-center justify-between gap-1",
                Children =
                [
                    new UIText($"{f.Label}{reqBadge}") { Class = "truncate text-xs font-semibold text-foreground" },
                    new UIText($"{f.Kind} · {span}/{cols}") { Class = "shrink-0 text-[10px] tabular-nums text-muted" },
                ],
            },
            new Div
            {
                Class = "pointer-events-none mt-1 flex h-6 items-center rounded-control border border-dashed border-border-subtle bg-surface-muted/40 px-2 text-[10px] text-muted",
                Children = [new UIText(f.Kind == FormDesignerFieldKind.SectionHeader ? "Section Divider" : (f.Placeholder ?? f.Key))],
            },
        };

        if (isSelected)
        {
            var handle = new Div
            {
                Class = "absolute right-0 top-2 w-2 cursor-ew-resize rounded-r bg-accent",
                Style = FormattableString.Invariant($"height: {height - 16}px;"),
                OnPointerDown = e =>
                {
                    e.StopPropagation();
                    BeginDrag(DragMode.Resize, fid, e.Position, f);
                },
            };
            handle.Attributes["data-slot"] = "arc-form-designer-resize-handle";
            cardKids.Add(handle);
        }

        var card = new Div
        {
            Class = ArcProParts.Cn(
                "absolute flex cursor-move flex-col justify-center rounded-control border px-2.5 py-1.5",
                isSelected ? "border-accent bg-accent-subtle/35 ring-1 ring-accent" : "border-border bg-surface hover:border-border-strong"),
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left:{0:0.#}px;top:{1:0.#}px;width:{2:0.#}px;height:{3:0.#}px;",
                left, top, width, height),
            OnPointerDown = e =>
            {
                e.StopPropagation();
                SelectField(fid);
                BeginDrag(DragMode.Move, fid, e.Position, f);
            },
            Children = cardKids,
        };
        card.Attributes["data-slot"] = "arc-form-designer-field";
        card.Attributes["data-field-id"] = fid;
        return card;
    }

    private void BeginDrag(DragMode mode, string fieldId, Point startPointer, FormFieldSchema f)
    {
        _dragMode = mode;
        _dragFieldId = fieldId;
        _dragStartPointer = startPointer;
        _dragOrigRow = f.Row;
        _dragOrigCol = f.Column;
        _dragOrigSpan = f.ColumnSpan;
        _dragSnapshotPushed = false;
    }

    private void HandleCanvasPointerMove(PointerEvent e, int cols, double colW)
    {
        if (_dragMode == DragMode.None || _dragFieldId is null || colW <= 0.0) return;
        FormSchema schema = EnsureWorkingState();
        FormFieldSchema? f = FindField(schema, _dragFieldId);
        if (f is null) { EndDrag(); return; }

        double dx = e.Position.X - _dragStartPointer.X;
        double dy = e.Position.Y - _dragStartPointer.Y;
        int dCols = (int)Math.Round(dx / colW);
        int dRows = (int)Math.Round(dy / RowHeightPx);

        if (!_dragSnapshotPushed && (dCols != 0 || dRows != 0))
        {
            PushUndo();
            _dragSnapshotPushed = true;
        }

        if (_dragMode == DragMode.Move)
        {
            int newRow = Math.Max(0, _dragOrigRow + dRows);
            int newCol = Math.Clamp(_dragOrigCol + dCols, 0, Math.Max(0, cols - f.ColumnSpan));
            if (f.Row != newRow || f.Column != newCol)
            {
                f.Row = newRow;
                f.Column = newCol;
                NotifyChanged();
            }
        }
        else if (_dragMode == DragMode.Resize)
        {
            int newSpan = Math.Clamp(_dragOrigSpan + dCols, 1, Math.Max(1, cols - f.Column));
            if (f.ColumnSpan != newSpan)
            {
                f.ColumnSpan = newSpan;
                NotifyChanged();
            }
        }
    }

    private void EndDrag()
    {
        _dragMode = DragMode.None;
        _dragFieldId = null;
        _dragSnapshotPushed = false;
    }

    private Node BuildInspector(FormSchema schema, string? selId)
    {
        var sections = new NodeList(4);

        // Form-level metadata
        sections.Add(new Div
        {
            Class = "flex flex-col gap-1.5 border-b border-border-subtle pb-2.5",
            Children =
            [
                new UIText("Form Settings") { Class = "text-xs font-semibold text-foreground" },
                LabeledInput("Form Title", schema.Title, v => { PushUndo(); schema.Title = v; NotifyChanged(); }),
            ],
        });

        FormFieldSchema? f = FindField(schema, selId);
        if (f is not null)
        {
            int cols = Math.Clamp(schema.Columns, 1, 24);
            var kids = new NodeList(12)
            {
                new Div
                {
                    Class = "flex items-center justify-between border-b border-border-subtle pb-1.5",
                    Children =
                    [
                        new UIText($"{f.Kind} Field") { Class = "text-xs font-semibold text-foreground" },
                        SmallBtn("Delete", "Delete selected field", false, () => DeleteSelected(), "arc-form-designer-delete"),
                    ],
                },
                LabeledInput("Label", f.Label, v => { PushUndo(); f.Label = v; NotifyChanged(); }),
                LabeledInput("Field Key", f.Key, v => { PushUndo(); f.Key = v; NotifyChanged(); }),
                new Div
                {
                    Class = "grid grid-cols-3 gap-1.5",
                    Children =
                    [
                        IntField("Row", f.Row, v => MoveField(f.Id, v, f.Column)),
                        IntField("Col", f.Column, v => MoveField(f.Id, f.Row, v)),
                        IntField("Span", f.ColumnSpan, v => ResizeField(f.Id, v)),
                    ],
                },
                new Div
                {
                    Class = "flex items-center justify-between text-[11px]",
                    Children =
                    [
                        new UIText($"Width: {f.ColumnSpan}/{cols} cols"),
                        new Div
                        {
                            Class = "flex gap-1",
                            Children =
                            [
                                SmallBtn("-", "Decrease span", f.ColumnSpan <= 1, () => ResizeField(f.Id, f.ColumnSpan - 1), "arc-form-span-minus"),
                                SmallBtn("+", "Increase span", f.Column + f.ColumnSpan >= cols, () => ResizeField(f.Id, f.ColumnSpan + 1), "arc-form-span-plus"),
                            ],
                        },
                    ],
                },
            };

            if (f.Kind != FormDesignerFieldKind.SectionHeader)
            {
                kids.Add(LabeledInput("Placeholder", f.Placeholder ?? string.Empty, v => { PushUndo(); f.Placeholder = v; NotifyChanged(); }));
                kids.Add(LabeledInput("Default Value", f.DefaultValue ?? string.Empty, v => { PushUndo(); f.DefaultValue = string.IsNullOrEmpty(v) ? null : v; NotifyChanged(); }));
                kids.Add(new Checkbox
                {
                    Checked = f.Validation.Required,
                    Label = "Required",
                    CheckedChanged = v => { PushUndo(); f.Validation.Required = v; NotifyChanged(); },
                });
                kids.Add(new Checkbox
                {
                    Checked = f.ReadOnly,
                    Label = "Read-only",
                    CheckedChanged = v => { PushUndo(); f.ReadOnly = v; NotifyChanged(); },
                });
                kids.Add(LabeledInput("Regex Pattern", f.Validation.Pattern ?? string.Empty, v => { PushUndo(); f.Validation.Pattern = string.IsNullOrWhiteSpace(v) ? null : v; NotifyChanged(); }));

                if (f.Kind is FormDesignerFieldKind.Select or FormDesignerFieldKind.Lookup)
                {
                    string encoded = string.Join(", ", f.Options.Select(static o => string.Equals(o.Value, o.Label, StringComparison.Ordinal) ? o.Value : $"{o.Value}:{o.Label}"));
                    kids.Add(LabeledInput("Options (val:label)", encoded, v =>
                    {
                        PushUndo();
                        f.Options = v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                            .Select(static token =>
                            {
                                int sep = token.IndexOf(':');
                                return sep > 0
                                    ? new FormFieldOption(token[..sep].Trim(), token[(sep + 1)..].Trim())
                                    : new FormFieldOption(token, token);
                            })
                            .ToList();
                        NotifyChanged();
                    }));
                }
            }

            sections.Add(new Div { Class = "flex flex-col gap-2", Children = kids });
        }
        else
        {
            sections.Add(new UIText("Select a field on the canvas to edit its properties and validation rules.") { Class = "text-xs text-muted" });
        }

        var panel = new Div
        {
            Class = "flex w-64 shrink-0 flex-col gap-3 overflow-auto border-l border-border bg-surface p-3",
            Children = sections,
        };
        panel.Attributes["data-slot"] = "arc-form-designer-inspector";
        panel.Attributes["aria-label"] = "Field property inspector";
        return panel;
    }

    private Node BuildJsonDrawer(string jsonVal)
    {
        var area = new UITextArea
        {
            Value = jsonVal,
            Class = "h-36 w-full rounded-control border border-border bg-background p-2 font-mono text-[11px] text-foreground outline-none focus:border-accent",
            OnInput = e => _jsonText.Value = e.Value,
        };
        area.Attributes["aria-label"] = "Form schema JSON";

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
                        new UIText("Form Schema JSON") { Class = "text-xs font-semibold text-foreground" },
                        new Div
                        {
                            Class = "flex gap-1.5",
                            Children =
                            [
                                SmallBtn("Generate", "Serialize form schema to JSON", false, () => SaveJson(true), "arc-form-json-gen"),
                                SmallBtn("Apply", "Load JSON into designer", false, () => { if (LoadJson(_jsonText.Peek())) _jsonDrawerOpen.Value = false; }, "arc-form-json-apply"),
                                SmallBtn("Close", "Close JSON drawer", false, () => _jsonDrawerOpen.Value = false, "arc-form-json-close"),
                            ],
                        },
                    ],
                },
                area,
            ],
        };
        drawer.Attributes["data-slot"] = "arc-form-designer-json-drawer";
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

        string? selId = _selectedFieldId.Peek();
        if (!string.IsNullOrEmpty(selId))
        {
            FormFieldSchema? f = FindField(EnsureWorkingState(), selId);
            if (f is null) return;
            if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal)) { MoveField(selId, f.Row, f.Column - 1); e.PreventDefault(); }
            else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal)) { MoveField(selId, f.Row, f.Column + 1); e.PreventDefault(); }
            else if (string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)) { MoveField(selId, f.Row - 1, f.Column); e.PreventDefault(); }
            else if (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal)) { MoveField(selId, f.Row + 1, f.Column); e.PreventDefault(); }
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

    private static Node IntField(string label, int value, Action<int> onChanged)
    {
        var input = new UIInput
        {
            Value = value.ToString(CultureInfo.InvariantCulture),
            Class = "h-7 w-full rounded-control border border-border bg-background px-2 text-xs tabular-nums text-foreground outline-none focus:border-accent",
            OnInput = e =>
            {
                if (int.TryParse(e.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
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
            Class = ArcProParts.Cn(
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
