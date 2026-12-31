using AwA.Arc.Pro;
using AwAUI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class FormDesignerTests
{
    [Fact]
    public void Issue42_FormDesigner_PaletteAdd_GridMoveResize_UndoRedo_JsonRoundTrip_AndLivePreview()
    {
        using var host = new ArcTestHost(width: 1280f, height: 800f);
        FormSchema? latestSchema = null;

        var designer = new FormDesigner
        {
            Schema = FormSchema.CreateDefault("Purchase Order"),
            OnSchemaChanged = s => latestSchema = s,
        };

        host.Mount(designer);

        Assert.NotNull(host.FindBySlot("arc-form-designer"));
        Assert.NotNull(host.FindBySlot("arc-form-designer-palette"));
        Assert.NotNull(host.FindBySlot("arc-form-designer-canvas"));
        Assert.NotNull(host.FindBySlot("arc-form-designer-inspector"));
        Assert.Equal(3, designer.CurrentSchema.Fields.Count);

        // Add fields from palette (Click palette button + API)
        var selectPaletteBtn = host.FindBySlot("arc-form-palette-select");
        Assert.NotNull(selectPaletteBtn);
        host.Click(selectPaletteBtn!);
        Assert.Equal(4, designer.CurrentSchema.Fields.Count);

        FormFieldSchema addedSelect = designer.CurrentSchema.Fields[^1];
        Assert.Equal(FormDesignerFieldKind.Select, addedSelect.Kind);
        Assert.Equal(addedSelect.Id, designer.SelectedFieldId);

        FormFieldSchema addedLookup = designer.AddField(FormDesignerFieldKind.Lookup);
        host.Frame();
        Assert.Equal(5, designer.CurrentSchema.Fields.Count);

        // Grid-snapped move & resize (clamped to 12-column grid)
        Assert.True(designer.MoveField(addedLookup.Id, row: 2, column: 6));
        Assert.Equal(2, designer.CurrentSchema.Fields.Single(f => f.Id == addedLookup.Id).Row);
        Assert.Equal(6, designer.CurrentSchema.Fields.Single(f => f.Id == addedLookup.Id).Column);

        Assert.True(designer.ResizeField(addedLookup.Id, columnSpan: 4));
        Assert.Equal(4, designer.CurrentSchema.Fields.Single(f => f.Id == addedLookup.Id).ColumnSpan);

        // Clamp span when exceeding remaining columns (col 6 + 9 > 12 -> clamped to 6)
        Assert.True(designer.ResizeField(addedLookup.Id, columnSpan: 9));
        Assert.Equal(6, designer.CurrentSchema.Fields.Single(f => f.Id == addedLookup.Id).ColumnSpan);

        // Update field properties & validation
        Assert.True(designer.UpdateField(addedLookup.Id, f =>
        {
            f.Key = "vendorCode";
            f.Label = "Vendor Code";
            f.Validation.Required = true;
            f.Validation.Pattern = "^VND-[0-9]{3}$";
            f.Options = [new FormFieldOption("VND-001", "Contoso"), new FormFieldOption("VND-002", "Northwind")];
        }));
        host.Frame();

        // Undo / Redo via AOT JSON snapshots
        Assert.True(designer.CanUndo);
        Assert.True(designer.Undo());
        Assert.NotEqual("vendorCode", designer.CurrentSchema.Fields.Single(f => f.Id == addedLookup.Id).Key);
        Assert.True(designer.CanRedo);
        Assert.True(designer.Redo());
        Assert.Equal("vendorCode", designer.CurrentSchema.Fields.Single(f => f.Id == addedLookup.Id).Key);

        // JSON save / load round-trip
        string json = designer.SaveJson(indented: true);
        Assert.Contains("\"vendorCode\"", json, StringComparison.Ordinal);
        Assert.Contains("\"VND-001\"", json, StringComparison.Ordinal);

        Assert.True(designer.LoadJson(json));
        host.Frame();

        FormFieldSchema reloaded = designer.CurrentSchema.Fields.Single(f => f.Key == "vendorCode");
        Assert.Equal(2, reloaded.Row);
        Assert.Equal(6, reloaded.Column);
        Assert.Equal(6, reloaded.ColumnSpan);
        Assert.True(reloaded.Validation.Required);
        Assert.Equal("^VND-[0-9]{3}$", reloaded.Validation.Pattern);
        Assert.Equal(2, reloaded.Options.Count);
        Assert.NotNull(latestSchema);

        // Toggle into live preview -> renders FormSchemaRenderer
        designer.TogglePreview();
        host.Frame();
        Assert.True(designer.IsPreviewMode);
        Assert.NotNull(host.FindBySlot("arc-form-schema-renderer"));

        // Verify live bitmap renders cleanly with no diagnostics
        using var bmp = host.RenderBitmap();
        Assert.True(bmp.Width > 0 && bmp.Height > 0);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Issue42_FormSchemaRenderer_ValidatesSubmitsResets_AndBridgesToRecordEditor()
    {
        var schema = new FormSchema
        {
            Title = "Vendor Onboarding",
            Columns = 12,
            Fields =
            [
                new FormFieldSchema { Key = "hdr", Label = "Details", Kind = FormDesignerFieldKind.SectionHeader, Row = 0, Column = 0, ColumnSpan = 12 },
                new FormFieldSchema
                {
                    Key = "code",
                    Label = "Vendor Code",
                    Kind = FormDesignerFieldKind.Text,
                    Row = 1,
                    Column = 0,
                    ColumnSpan = 6,
                    Validation = new FormFieldValidation { Required = true, Pattern = "^V-[0-9]{3}$" },
                },
                new FormFieldSchema
                {
                    Key = "creditLimit",
                    Label = "Credit Limit",
                    Kind = FormDesignerFieldKind.Number,
                    Row = 1,
                    Column = 6,
                    ColumnSpan = 6,
                    DefaultValue = "1000",
                    Validation = new FormFieldValidation { Required = true, Min = 100, Max = 50000 },
                },
                new FormFieldSchema
                {
                    Key = "tier",
                    Label = "Tier",
                    Kind = FormDesignerFieldKind.Select,
                    Row = 2,
                    Column = 0,
                    ColumnSpan = 6,
                    DefaultValue = "standard",
                    Options = [new FormFieldOption("standard", "Standard"), new FormFieldOption("strategic", "Strategic")],
                },
                new FormFieldSchema
                {
                    Key = "approved",
                    Label = "Approved",
                    Kind = FormDesignerFieldKind.Switch,
                    Row = 2,
                    Column = 6,
                    ColumnSpan = 6,
                    Validation = new FormFieldValidation { Required = true },
                },
            ],
        };

        IReadOnlyDictionary<string, string?>? submitted = null;
        IReadOnlyDictionary<string, string>? failedErrors = null;

        using var host = new ArcTestHost(width: 900f, height: 640f);
        var renderer = new FormSchemaRenderer
        {
            Schema = schema,
            OnSubmit = v => submitted = v,
            OnValidationFailed = e => failedErrors = e,
        };
        host.Mount(renderer);

        // Initial submit fails (missing required code and approved switch)
        Assert.False(renderer.Submit());
        host.Frame();
        Assert.Null(submitted);
        Assert.NotNull(failedErrors);
        Assert.True(failedErrors!.ContainsKey("code"));
        Assert.True(failedErrors.ContainsKey("approved"));
        Assert.NotEmpty(host.FindAllBySlot("arc-form-renderer-error"));

        // Invalid pattern & out-of-range number still fail
        renderer.SetValue("code", "BAD");
        renderer.SetValue("creditLimit", "999999");
        renderer.SetValue("approved", "true");
        Assert.False(renderer.Submit());
        Assert.True(renderer.ValidationErrors.ContainsKey("code"));
        Assert.True(renderer.ValidationErrors.ContainsKey("creditLimit"));

        // Valid values pass & invoke OnSubmit
        renderer.SetValue("code", "V-108");
        renderer.SetValue("creditLimit", "12500");
        renderer.SetValue("tier", "strategic");
        Assert.True(renderer.Submit());
        host.Frame();
        Assert.NotNull(submitted);
        Assert.Equal("V-108", submitted!["code"]);
        Assert.Equal("12500", submitted["creditLimit"]);
        Assert.Equal("strategic", submitted["tier"]);
        Assert.Equal("true", submitted["approved"]);

        // Reset restores schema defaults
        renderer.Reset();
        Assert.Equal("1000", renderer.GetValue("creditLimit"));
        Assert.Equal("standard", renderer.GetValue("tier"));

        // RecordEditor bridge skips SectionHeader and maps all 4 interactive fields
        var recordFields = schema.ToRecordFieldDefinitions();
        Assert.Equal(4, recordFields.Count);
        Assert.Equal(RecordFieldType.Text, recordFields[0].Type);
        Assert.Equal(RecordFieldType.Number, recordFields[1].Type);
        Assert.Equal(RecordFieldType.Select, recordFields[2].Type);
        Assert.Equal(RecordFieldType.Boolean, recordFields[3].Type);
    }

    [Fact]
    public void ResizeHandle_HasHitAreaAndChangesSpanOnPointerDrag()
    {
        using var host = new ArcTestHost(1320, 820);
        var designer = new FormDesigner { Schema = FormSchema.CreateDefault() };
        host.Mount(designer);
        var field = designer.CurrentSchema.Fields[1];
        int span = field.ColumnSpan;
        designer.SelectField(field.Id);
        host.Frame();
        var handle = host.FindBySlot("arc-form-designer-resize-handle")!.GetBoundingClientRect();
        Assert.True(handle.Width > 0 && handle.Height > 0);
        var target = new Point(handle.Center.X - 75, handle.Center.Y);
        host.PointerDown(handle.Center);
        host.PointerMove(target);
        host.PointerUp(target);
        host.Frame();
        Assert.True(designer.CurrentSchema.Fields[1].ColumnSpan < span);
        Assert.True(designer.Undo());
        Assert.Equal(span, designer.CurrentSchema.Fields[1].ColumnSpan);
    }

    [Fact]
    public void Renderer_PreservesSparseGridCoordinatesAndSpan()
    {
        using var host = new ArcTestHost(1000, 600);
        host.Mount(new FormSchemaRenderer
        {
            Schema = new()
            {
                Columns = 12,
                Fields =
                [
                    new() { Key = "a", Label = "A", Column = 0, ColumnSpan = 2 },
                    new() { Key = "b", Label = "B", Column = 9, ColumnSpan = 2 },
                    new() { Key = "c", Label = "C", Row = 2, Column = 0, ColumnSpan = 4 },
                ],
            },
        });
        var boxes = host.FindAllBySlot("arc-form-renderer-field").Select(e => e.GetBoundingClientRect()).ToArray();
        Assert.Equal(3, boxes.Length);
        Assert.Equal(boxes[0].Top, boxes[1].Top);
        Assert.True(boxes[1].Left - boxes[0].Left > 4 * boxes[0].Width, string.Join(";", boxes));
        Assert.True(boxes[2].Top > boxes[0].Bottom);
        Assert.Equal(boxes[0].Left, boxes[2].Left);
        Assert.True(boxes[2].Width >= 2 * boxes[0].Width);
    }
}
