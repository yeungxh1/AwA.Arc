using System.IO.Compression;
using System.Text;
using AwA.Arc.Spreadsheet;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet.Tests;

public sealed class DataValidationTests
{
    [Fact]
    public void ListValidation_InlineAndRangeReferences_EnforcesAndSupportsCrossSheetRename()
    {
        var wb = new SpreadsheetWorkbook("Main");
        SpreadsheetSheet main = wb.ActiveSheet;
        SpreadsheetSheet lists = wb.AddSheet("Lists", switchTo: false);

        wb.SetCellInput(lists, new SpreadsheetAddress(0, 0), "North");
        wb.SetCellInput(lists, new SpreadsheetAddress(1, 0), "South");
        wb.SetCellInput(lists, new SpreadsheetAddress(2, 0), "West");

        // Inline list on A1:A3
        wb.AddDataValidation(
            main,
            new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(2, 0)),
            SpreadsheetDataValidation.List(["Open", "In Progress", "Done"]));

        // Same-sheet range list on B1 referencing E1:E2
        wb.SetCellInput(main, new SpreadsheetAddress(0, 4), "Yes");
        wb.SetCellInput(main, new SpreadsheetAddress(1, 4), "No");
        wb.AddDataValidation(
            main,
            new SpreadsheetAddress(0, 1),
            SpreadsheetDataValidation.ListFromRange("=E1:E2"));

        // Cross-sheet range list on C1:C3 referencing Lists!A1:A3
        wb.AddDataValidation(
            main,
            new SpreadsheetRange(new SpreadsheetAddress(0, 2), new SpreadsheetAddress(2, 2)),
            SpreadsheetDataValidation.ListFromRange("Lists!A1:A3"));

        // Inline list checks (case-insensitive)
        Assert.True(wb.SetCellInput(main, new SpreadsheetAddress(0, 0), "Open"));
        Assert.True(wb.SetCellInput(main, new SpreadsheetAddress(1, 0), "done"));
        Assert.False(wb.SetCellInput(main, new SpreadsheetAddress(0, 0), "Closed"));
        Assert.Equal("Open", main.GetRawInput(0, 0));

        // Same-sheet range check
        Assert.True(wb.SetCellInput(main, new SpreadsheetAddress(0, 1), "Yes"));
        Assert.False(wb.SetCellInput(main, new SpreadsheetAddress(0, 1), "Maybe"));
        Assert.Equal("Yes", main.GetRawInput(0, 1));

        // Cross-sheet range check across multiple rows (range does NOT shift for list)
        Assert.True(wb.SetCellInput(main, new SpreadsheetAddress(0, 2), "North"));
        Assert.True(wb.SetCellInput(main, new SpreadsheetAddress(2, 2), "West"));
        Assert.False(wb.SetCellInput(main, new SpreadsheetAddress(2, 2), "East"));
        Assert.Equal("West", main.GetRawInput(2, 2));

        // Rename referenced sheet -> rule formula updates and continues enforcing
        Assert.True(wb.RenameSheet(lists, "Regions 2026", out _));
        Assert.True(wb.SetCellInput(main, new SpreadsheetAddress(1, 2), "South"));
        Assert.False(wb.SetCellInput(main, new SpreadsheetAddress(1, 2), "InvalidRegion"));
        Assert.Equal("='Regions 2026'!A1:A3", main.GetDataValidations(1, 2)[0].Rule.Formula1);
    }

    [Theory]
    [InlineData(SpreadsheetDataValidationOperator.Between, 10L, 20L, "10", true)]
    [InlineData(SpreadsheetDataValidationOperator.Between, 10L, 20L, "20", true)]
    [InlineData(SpreadsheetDataValidationOperator.Between, 10L, 20L, "9", false)]
    [InlineData(SpreadsheetDataValidationOperator.Between, 10L, 20L, "15.5", false)]
    [InlineData(SpreadsheetDataValidationOperator.NotBetween, 10L, 20L, "9", true)]
    [InlineData(SpreadsheetDataValidationOperator.NotBetween, 10L, 20L, "15", false)]
    [InlineData(SpreadsheetDataValidationOperator.Equal, 42L, null, "42", true)]
    [InlineData(SpreadsheetDataValidationOperator.Equal, 42L, null, "41", false)]
    [InlineData(SpreadsheetDataValidationOperator.NotEqual, 0L, null, "1", true)]
    [InlineData(SpreadsheetDataValidationOperator.NotEqual, 0L, null, "0", false)]
    [InlineData(SpreadsheetDataValidationOperator.GreaterThan, 5L, null, "6", true)]
    [InlineData(SpreadsheetDataValidationOperator.GreaterThan, 5L, null, "5", false)]
    [InlineData(SpreadsheetDataValidationOperator.LessThan, 5L, null, "4", true)]
    [InlineData(SpreadsheetDataValidationOperator.LessThan, 5L, null, "5", false)]
    [InlineData(SpreadsheetDataValidationOperator.GreaterThanOrEqual, 5L, null, "5", true)]
    [InlineData(SpreadsheetDataValidationOperator.LessThanOrEqual, 5L, null, "5", true)]
    public void WholeNumberValidation_AllOperatorsAndNonIntegers(
        SpreadsheetDataValidationOperator op,
        long v1,
        long? v2,
        string candidate,
        bool expected)
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        var a1 = new SpreadsheetAddress(0, 0);
        wb.AddDataValidation(sh, a1, SpreadsheetDataValidation.WholeNumber(op, v1, v2));

        Assert.Equal(expected, wb.SetCellInput(sh, a1, candidate));
        Assert.Equal(expected ? candidate : string.Empty, sh.GetRawInput(0, 0));
    }

    [Fact]
    public void WholeNumberValidation_EvaluatesFormulaCandidatesAndRejectsTextBoolDate()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput("A1", "5");
        var b1 = new SpreadsheetAddress(0, 1);
        wb.AddDataValidation(sh, b1, SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 20));

        Assert.True(wb.SetCellInput(sh, b1, "=A1*2")); // 10 -> valid integer
        Assert.Equal(10.0, sh.GetValue(b1).Number, 9);

        Assert.False(wb.SetCellInput(sh, b1, "=A1/2")); // 2.5 -> rejected, original formula preserved!
        Assert.Equal("=A1*2", sh.GetRawInput(0, 1));
        Assert.Equal(10.0, sh.GetValue(b1).Number, 9);

        Assert.False(wb.SetCellInput(sh, b1, "abc"));
        Assert.False(wb.SetCellInput(sh, b1, "TRUE"));
        Assert.False(wb.SetCellInput(sh, b1, "2026-06-01"));
        Assert.Equal("=A1*2", sh.GetRawInput(0, 1));
    }

    [Fact]
    public void DecimalValidation_BoundsAndFormulaBounds()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput("A1", "0.5");
        wb.SetCellInput("A2", "9.5");
        var b1 = new SpreadsheetAddress(0, 1);
        wb.AddDataValidation(sh, b1, SpreadsheetDataValidation.Decimal(SpreadsheetDataValidationOperator.Between, "=A1", "=A2"));

        Assert.True(wb.SetCellInput(sh, b1, "3.75"));
        Assert.Equal(3.75, sh.GetValue(b1).Number, 9);

        Assert.False(wb.SetCellInput(sh, b1, "10.0"));
        Assert.False(wb.SetCellInput(sh, b1, "not-a-number"));
        Assert.Equal("3.75", sh.GetRawInput(0, 1));
    }

    [Fact]
    public void DateValidation_LiteralAndFormulaBounds()
    {
        var wb = new SpreadsheetWorkbook
        {
            TodayProvider = static () => new DateTime(2026, 6, 15),
        };
        SpreadsheetSheet sh = wb.ActiveSheet;
        var a1 = new SpreadsheetAddress(0, 0);
        wb.AddDataValidation(
            sh,
            a1,
            SpreadsheetDataValidation.Date(
                SpreadsheetDataValidationOperator.Between,
                new DateTime(2026, 1, 1),
                new DateTime(2026, 12, 31)));

        Assert.True(wb.SetCellInput(sh, a1, "2026-06-15"));
        Assert.True(wb.SetCellInput(sh, a1, "=TODAY()"));
        Assert.False(wb.SetCellInput(sh, a1, "2025-12-31"));
        Assert.False(wb.SetCellInput(sh, a1, "42")); // plain number rejected as non-date
        Assert.False(wb.SetCellInput(sh, a1, "not-a-date"));
        Assert.Equal("=TODAY()", sh.GetRawInput(0, 0));

        // Formula date bound (=TODAY())
        var b1 = new SpreadsheetAddress(0, 1);
        wb.AddDataValidation(
            sh,
            b1,
            SpreadsheetDataValidation.Date(SpreadsheetDataValidationOperator.GreaterThanOrEqual, "=TODAY()"));
        Assert.True(wb.SetCellInput(sh, b1, "2026-06-15"));
        Assert.True(wb.SetCellInput(sh, b1, "2026-07-01"));
        Assert.False(wb.SetCellInput(sh, b1, "2026-06-14"));
    }

    [Fact]
    public void TextLengthValidation_EnforcesCharacterCount()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        var a1 = new SpreadsheetAddress(0, 0);
        wb.AddDataValidation(sh, a1, SpreadsheetDataValidation.TextLength(SpreadsheetDataValidationOperator.Between, 3, 6));

        Assert.True(wb.SetCellInput(sh, a1, "SKU1"));
        Assert.True(wb.SetCellInput(sh, a1, "=CONCAT(\"AB\",\"CD\")")); // length 4
        Assert.False(wb.SetCellInput(sh, a1, "AB")); // too short
        Assert.False(wb.SetCellInput(sh, a1, "ABCDEFG")); // too long
        Assert.Equal("=CONCAT(\"AB\",\"CD\")", sh.GetRawInput(0, 0));
    }

    [Fact]
    public void CustomFormulaValidation_EvaluatesCandidateValueRelativeShiftAndUniqueness()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;

        // Multi-cell range B2:B4 where each row's B must exceed A on the same row and stay <= $D$1
        wb.SetCellInput("D1", "100");
        wb.SetCellInput("A2", "10");
        wb.SetCellInput("A3", "50");
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(3, 1)),
            SpreadsheetDataValidation.CustomFormula("=AND(B2>A2, B2<=$D$1)"));

        Assert.True(wb.SetCellInput("B2", "20"));
        Assert.False(wb.SetCellInput("B2", "5")); // 5 <= A2(10)
        Assert.Equal("20", sh.GetRawInput(1, 1));

        // Row 3 shifts relative references to =AND(B3>A3, B3<=$D$1)
        Assert.False(wb.SetCellInput("B3", "40")); // 40 <= A3(50)
        Assert.False(wb.SetCellInput("B3", "150")); // 150 > $D$1(100)
        Assert.True(wb.SetCellInput("B3", "=A3+25")); // evaluates to 75 -> valid!
        Assert.Equal(75.0, sh.GetValue(2, 1).Number, 9);

        // Formula candidate that violates custom formula is rejected, preserving previous formula
        Assert.False(wb.SetCellInput("B3", "=A3+60")); // 110 > 100
        Assert.Equal("=A3+25", sh.GetRawInput(2, 1));

        // Uniqueness rule using COUNTIF against candidate override
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(0, 5), new SpreadsheetAddress(4, 5)),
            SpreadsheetDataValidation.CustomFormula("=COUNTIF($F$1:$F$5, F1)=1"));
        Assert.True(wb.SetCellInput("F1", "ID-01"));
        Assert.True(wb.SetCellInput("F2", "ID-02"));
        Assert.False(wb.SetCellInput("F3", "ID-01")); // duplicate rejected!
        Assert.Equal(string.Empty, sh.GetRawInput(2, 5));
    }

    [Fact]
    public void AllowBlank_ControlsEmptyInputAndClearRange()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        var a1 = new SpreadsheetAddress(0, 0);
        var b1 = new SpreadsheetAddress(0, 1);

        wb.SetCellInput(sh, a1, "10");
        wb.SetCellInput(sh, b1, "20");

        // A1 allows blank
        wb.AddDataValidation(sh, a1, SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 100, allowBlank: true));
        // B1 disallows blank
        wb.AddDataValidation(sh, b1, SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 100, allowBlank: false));

        Assert.True(wb.SetCellInput(sh, a1, string.Empty));
        Assert.Equal(string.Empty, sh.GetRawInput(0, 0));

        Assert.False(wb.SetCellInput(sh, b1, string.Empty));
        Assert.Equal("20", sh.GetRawInput(0, 1));
        Assert.True(wb.LastValidationResult.IsBlocked);

        // ClearRange also respects AllowBlank=false
        Assert.Equal(0, wb.ClearRange(sh, new SpreadsheetRange(b1, b1)));
        Assert.Equal("20", sh.GetRawInput(0, 1));
    }

    [Fact]
    public void OverlappingRules_DeterministicEvaluationPromptOrderAndErrorStyles()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        var range1 = new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(2, 2));
        var range2 = new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(3, 3));
        var overlap = new SpreadsheetAddress(1, 1); // B2

        // Rule 1: Warning, no input prompt
        var r1 = wb.AddDataValidation(
            sh,
            range1,
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.LessThanOrEqual, 50) with
            {
                ErrorStyle = SpreadsheetDataValidationErrorStyle.Warning,
                ErrorTitle = "Soft Cap",
                ErrorMessage = "Prefer values <= 50.",
            });

        // Rule 2: Stop with input prompt
        var r2 = wb.AddDataValidation(
            sh,
            range2,
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 100) with
            {
                ShowInputMessage = true,
                InputTitle = "Rule 2 Prompt",
                InputMessage = "Enter 1..100",
                ErrorStyle = SpreadsheetDataValidationErrorStyle.Stop,
                ErrorTitle = "Hard Range",
                ErrorMessage = "Must be between 1 and 100.",
            });

        // Rule 3: Second Stop rule with later order & second prompt
        var r3 = wb.AddDataValidation(
            sh,
            overlap,
            SpreadsheetDataValidation.CustomFormula("=MOD(B2,2)=0") with
            {
                ShowInputMessage = true,
                InputTitle = "Rule 3 Prompt",
                InputMessage = "Must be even",
                ErrorStyle = SpreadsheetDataValidationErrorStyle.Stop,
                ErrorTitle = "Parity",
                ErrorMessage = "Must be an even number.",
            });

        // Deterministic rule listing order
        IReadOnlyList<SpreadsheetDataValidationEntry> rules = wb.GetDataValidations(sh, overlap);
        Assert.Equal(3, rules.Count);
        Assert.Equal(r1.Id, rules[0].Id);
        Assert.Equal(r2.Id, rules[1].Id);
        Assert.Equal(r3.Id, rules[2].Id);

        // Prompt picks first rule in deterministic order with ShowInputMessage=true (Rule 2)
        SpreadsheetDataValidationPrompt? prompt = wb.GetDataValidationPrompt(sh, overlap);
        Assert.True(prompt.HasValue);
        Assert.Equal(r2.Id, prompt.Value.RuleId);
        Assert.Equal("Rule 2 Prompt", prompt.Value.Title);

        // Value 60: violates Rule 1 (Warning only), passes Rule 2 & Rule 3 -> allowed, but surfaces Warning
        SpreadsheetDataValidationResult? eventResult = null;
        wb.ValidationFailed += res => eventResult = res;
        Assert.True(wb.TrySetCellInput(sh, overlap, "60", out SpreadsheetDataValidationResult warnRes));
        Assert.False(warnRes.IsValid);
        Assert.False(warnRes.IsBlocked);
        Assert.Equal(r1.Id, warnRes.PrimaryViolation!.RuleId);
        Assert.Equal(SpreadsheetDataValidationErrorStyle.Warning, warnRes.PrimaryViolation.Severity);
        Assert.NotNull(eventResult);
        Assert.Equal("60", sh.GetRawInput(1, 1));

        // Value 101: violates Rule 1 (Warning), Rule 2 (Stop), Rule 3 (Stop) -> blocked, primary is first Stop (Rule 2!)
        int versionBefore = wb.Version;
        int undoBefore = wb.History.UndoCount;
        Assert.False(wb.TrySetCellInput(sh, overlap, "101", out SpreadsheetDataValidationResult stopRes));
        Assert.True(stopRes.IsBlocked);
        Assert.Equal(3, stopRes.Violations.Count);
        Assert.Equal(r2.Id, stopRes.PrimaryViolation!.RuleId);
        Assert.Equal("Hard Range", stopRes.PrimaryViolation.Title);
        Assert.Equal("Must be between 1 and 100.", stopRes.PrimaryViolation.Message);
        Assert.Equal("60", sh.GetRawInput(1, 1));
        Assert.Equal(versionBefore, wb.Version);
        Assert.Equal(undoBefore, wb.History.UndoCount);

        // Value 15: passes Rule 1 & Rule 2, violates Rule 3 (Stop) -> blocked by Rule 3
        Assert.False(wb.TrySetCellInput(sh, overlap, "15", out SpreadsheetDataValidationResult parityRes));
        Assert.True(parityRes.IsBlocked);
        Assert.Equal(r3.Id, parityRes.PrimaryViolation!.RuleId);
        Assert.Equal("60", sh.GetRawInput(1, 1));
    }

    [Fact]
    public void BulkWrites_PasteAndFill_RejectAtomicallyPreservingOriginalValuesAndFormulas()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;

        // Column B (B1:B4) must be whole numbers 1..50
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(3, 1)),
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 50));

        wb.SetCellInput("B1", "10");
        wb.SetCellInput("B2", "=B1+5"); // 15
        wb.SetCellInput("A1", "20");
        wb.SetCellInput("A2", "999"); // invalid for column B!

        // 1. Copy A1:A2 -> Paste onto B1:B2 must reject atomically (B1 stays 10, B2 stays =B1+5)
        SpreadsheetClipboardPayload copyPayload = wb.CopyRange(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(1, 0)));
        Assert.Null(wb.PastePayload(sh, new SpreadsheetAddress(0, 1), copyPayload));
        Assert.True(wb.LastValidationResult.IsBlocked);
        Assert.Equal("10", sh.GetRawInput(0, 1));
        Assert.Equal("=B1+5", sh.GetRawInput(1, 1));
        Assert.Equal(15.0, sh.GetValue(1, 1).Number, 9);

        // 2. Cut A1:A2 -> Paste onto B1:B2 must reject atomically AND preserve source cells A1:A2
        SpreadsheetClipboardPayload cutPayload = wb.CopyRange(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(1, 0)), isCut: true);
        Assert.Null(wb.PastePayload(sh, new SpreadsheetAddress(0, 1), cutPayload));
        Assert.Equal("20", sh.GetRawInput(0, 0));
        Assert.Equal("999", sh.GetRawInput(1, 0));
        Assert.Equal("10", sh.GetRawInput(0, 1));

        // 3. PasteDelimitedText with one invalid cell rejects entire paste
        Assert.Null(wb.PasteDelimitedText(sh, new SpreadsheetAddress(0, 1), "12\n75"));
        Assert.True(wb.LastValidationResult.IsBlocked);
        Assert.Equal("10", sh.GetRawInput(0, 1));
        Assert.Equal("=B1+5", sh.GetRawInput(1, 1));

        // 4. FillRange linear series that overflows rule (10, 35 -> 60!) rejects atomically
        wb.SetCellInput("B1", "10");
        wb.SetCellInput("B2", "35");
        wb.SetCellInput("B3", "=B1*2"); // 20
        int filled = wb.FillRange(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(1, 1)),
            new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(3, 1)));
        Assert.Equal(0, filled);
        Assert.True(wb.LastValidationResult.IsBlocked);
        Assert.Equal("=B1*2", sh.GetRawInput(2, 1)); // original formula preserved!
        Assert.Equal(string.Empty, sh.GetRawInput(3, 1));

        // 5. Valid FillDown succeeds
        wb.SetCellInput("B1", "12");
        Assert.Equal(2, wb.FillDown(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(2, 1))));
        Assert.Equal("12", sh.GetRawInput(1, 1));
        Assert.Equal("12", sh.GetRawInput(2, 1));
    }

    [Fact]
    public void BulkPaste_BatchInterdependentCustomFormula_ValidatesTogether()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.AddDataValidation(
            sh,
            new SpreadsheetAddress(0, 1),
            SpreadsheetDataValidation.CustomFormula("=B1>A1"));

        // Valid batch: A1=10, B1=25 -> B1>A1 is TRUE
        Assert.NotNull(wb.PasteDelimitedText(sh, new SpreadsheetAddress(0, 0), "10\t25"));
        Assert.Equal(10.0, sh.GetValue(0, 0).Number, 9);
        Assert.Equal(25.0, sh.GetValue(0, 1).Number, 9);

        // Invalid batch: A1=30, B1=20 -> B1>A1 is FALSE -> rejected atomically
        Assert.Null(wb.PasteDelimitedText(sh, new SpreadsheetAddress(0, 0), "30\t20"));
        Assert.Equal(10.0, sh.GetValue(0, 0).Number, 9);
        Assert.Equal(25.0, sh.GetValue(0, 1).Number, 9);
    }

    [Fact]
    public void AddRemoveClearRulesAndValidEdits_ParticipateInUndoRedo()
    {
        var wb = new SpreadsheetWorkbook();
        SpreadsheetSheet sh = wb.ActiveSheet;
        var a1 = new SpreadsheetAddress(0, 0);

        var entry = wb.AddDataValidation(
            sh,
            a1,
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 10));
        Assert.Single(wb.GetDataValidations(sh));
        Assert.False(wb.SetCellInput(sh, a1, "99"));
        Assert.True(wb.SetCellInput(sh, a1, "7"));

        // Undo valid edit
        Assert.True(wb.Undo());
        Assert.Equal(string.Empty, sh.GetRawInput(0, 0));
        Assert.Single(wb.GetDataValidations(sh));

        // Undo AddDataValidation -> rule removed, 99 now allowed if tested via ValidateCellInput
        Assert.True(wb.Undo());
        Assert.Empty(wb.GetDataValidations(sh));
        Assert.True(wb.ValidateCellInput(sh, a1, "99").IsValid);

        // Redo AddDataValidation -> rule restored with same Id & Order
        Assert.True(wb.Redo());
        Assert.Single(wb.GetDataValidations(sh));
        Assert.Equal(entry.Id, wb.GetDataValidations(sh)[0].Id);
        Assert.Equal(entry.Order, wb.GetDataValidations(sh)[0].Order);
        Assert.False(wb.ValidateCellInput(sh, a1, "99").IsValid);

        // Redo valid edit
        Assert.True(wb.Redo());
        Assert.Equal("7", sh.GetRawInput(0, 0));

        // Remove rule -> Undo restores -> Redo removes
        Assert.True(wb.RemoveDataValidation(sh, entry.Id));
        Assert.Empty(wb.GetDataValidations(sh));
        Assert.True(wb.Undo());
        Assert.Single(wb.GetDataValidations(sh));
        Assert.Equal(entry.Id, wb.GetDataValidations(sh)[0].Id);
        Assert.True(wb.Redo());
        Assert.Empty(wb.GetDataValidations(sh));

        // ClearDataValidations Undo/Redo
        wb.AddDataValidation(sh, a1, SpreadsheetDataValidation.List(["A", "B"]));
        wb.AddDataValidation(sh, new SpreadsheetAddress(0, 1), SpreadsheetDataValidation.TextLength(SpreadsheetDataValidationOperator.LessThanOrEqual, 5));
        Assert.Equal(2, wb.ClearDataValidations(sh));
        Assert.Empty(wb.GetDataValidations(sh));
        Assert.True(wb.Undo());
        Assert.Equal(2, wb.GetDataValidations(sh).Count);
        Assert.True(wb.Redo());
        Assert.Empty(wb.GetDataValidations(sh));
    }

    [Fact]
    public void JsonSnapshot_RoundTripsAllSixValidationTypesAndPreservesOrder()
    {
        var wb = CreateAllSixTypesWorkbook();
        string json = wb.ToJson();
        Assert.NotEmpty(json);

        SpreadsheetWorkbook? restored = SpreadsheetWorkbook.FromJson(json);
        Assert.NotNull(restored);
        SpreadsheetSheet sh = restored!.Sheets[0];
        Assert.Equal(7, sh.DataValidations.Count);

        // Verify ordering preserved
        for (int i = 1; i < sh.DataValidations.Count; i++)
        {
            Assert.True(sh.DataValidations[i - 1].Order < sh.DataValidations[i].Order);
        }

        // Verify every rule enforces identically after JSON restore
        AssertAllSixTypesEnforce(restored);
    }

    [Fact]
    public void Xlsx_RoundTripsAllSixValidationTypesPromptsErrorStylesAndShowDropDown()
    {
        var wb = CreateAllSixTypesWorkbook();
        SpreadsheetXlsxExportResult exported = SpreadsheetXlsx.ToBytesWithDiagnostics(wb);
        Assert.NotEmpty(exported.Bytes);
        Assert.Empty(exported.Diagnostics);

        // Verify worksheet XML contains <dataValidations> after <mergeCells>
        using (var ms = new MemoryStream(exported.Bytes))
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
        {
            ZipArchiveEntry? sheet1 = zip.GetEntry("xl/worksheets/sheet1.xml");
            Assert.NotNull(sheet1);
            using var reader = new StreamReader(sheet1!.Open(), Encoding.UTF8);
            string xml = reader.ReadToEnd();
            Assert.Contains("<dataValidations ", xml, StringComparison.Ordinal);
            Assert.Contains("<dataValidation ", xml, StringComparison.Ordinal);
            int mergeIdx = xml.IndexOf("<mergeCells", StringComparison.Ordinal);
            int dvIdx = xml.IndexOf("<dataValidations", StringComparison.Ordinal);
            Assert.True(mergeIdx >= 0 && dvIdx > mergeIdx, "dataValidations must follow mergeCells in worksheet XML.");
            // Hidden dropdown rule writes showDropDown="1" per ECMA-376
            Assert.Contains("showDropDown=\"1\"", xml, StringComparison.Ordinal);
        }

        SpreadsheetXlsxImportResult imported = SpreadsheetXlsx.FromBytesWithDiagnostics(exported.Bytes);
        Assert.Empty(imported.Diagnostics);
        Assert.Empty(imported.Workbook.LastImportDiagnostics);
        Assert.Equal(7, imported.Workbook.Sheets[0].DataValidations.Count);

        // Verify ShowDropDown round-tripped accurately for both true and false
        SpreadsheetDataValidation inlineListRule = imported.Workbook.Sheets[0].GetDataValidations(1, 0)[0].Rule;
        Assert.True(inlineListRule.ShowDropDown);
        Assert.Equal(["Draft", "Approved", "Rejected"], inlineListRule.ListOptions);

        SpreadsheetDataValidation rangeListRule = imported.Workbook.Sheets[0].GetDataValidations(1, 1)[0].Rule;
        Assert.False(rangeListRule.ShowDropDown); // hidden dropdown preserved!
        Assert.Equal("=Options!A1:A3", rangeListRule.Formula1);

        // Verify prompt & error metadata round-tripped
        SpreadsheetDataValidation wholeRule = imported.Workbook.Sheets[0].GetDataValidations(1, 2)[0].Rule;
        Assert.False(wholeRule.AllowBlank);
        Assert.True(wholeRule.ShowInputMessage);
        Assert.Equal("Qty", wholeRule.InputTitle);
        Assert.Equal("1 to 50", wholeRule.InputMessage);
        Assert.Equal("Bad Qty", wholeRule.ErrorTitle);
        Assert.Equal("Enter 1..50", wholeRule.ErrorMessage);
        Assert.Equal(SpreadsheetDataValidationErrorStyle.Stop, wholeRule.ErrorStyle);

        AssertAllSixTypesEnforce(imported.Workbook);
    }

    [Fact]
    public void Xlsx_EmitsExplicitDiagnosticsForUnsupportedRulesAndLongInlineList()
    {
        // 1. Export warning when inline list exceeds 255 characters
        var wb = new SpreadsheetWorkbook();
        string[] manyOptions = Enumerable.Range(1, 35).Select(i => $"OptionValue_{i:D2}").ToArray();
        wb.AddDataValidation(wb.ActiveSheet, new SpreadsheetAddress(0, 0), SpreadsheetDataValidation.List(manyOptions));
        SpreadsheetXlsxExportResult exp = SpreadsheetXlsx.ToBytesWithDiagnostics(wb);
        Assert.Contains(exp.Diagnostics, d => d.Code == "XLSX_DV_INLINE_LIST_LENGTH" && d.Severity == SpreadsheetXlsxDiagnosticSeverity.Warning);

        // Round-trip still restores all 35 options losslessly
        SpreadsheetXlsxImportResult impLong = SpreadsheetXlsx.FromBytesWithDiagnostics(exp.Bytes);
        Assert.Equal(35, impLong.Workbook.ActiveSheet.GetDataValidations(0, 0)[0].Rule.ListOptions!.Count);

        // 2. Inject unsupported / malformed OOXML dataValidation elements into sheet1.xml
        byte[] baseXlsx = SpreadsheetXlsx.ToBytes(new SpreadsheetWorkbook("DiagSheet"));
        byte[] mutatedXlsx = PatchWorksheetXml(baseXlsx, "xl/worksheets/sheet1.xml", xml =>
            xml.Replace(
                "</worksheet>",
                "<dataValidations count=\"5\">" +
                "<dataValidation type=\"time\" operator=\"between\" sqref=\"A1\"><formula1>0.25</formula1><formula2>0.75</formula2></dataValidation>" +
                "<dataValidation type=\"whole\" operator=\"bogusOp\" sqref=\"A2\"><formula1>1</formula1></dataValidation>" +
                "<dataValidation type=\"decimal\" operator=\"between\" sqref=\"A3\"><formula1>1</formula1></dataValidation>" +
                "<dataValidation type=\"whole\" operator=\"equal\" errorStyle=\"weird\" sqref=\"B1 INVALID_REF\"><formula1>5</formula1></dataValidation>" +
                "<dataValidation type=\"list\" allowBlank=\"1\" sqref=\"C1 C3\"><formula1>\"One,Two\"</formula1></dataValidation>" +
                "</dataValidations>" +
                "<extLst><ext uri=\"{CCE6A557-97BC-4b89-ADB6-D9C93CAAB3DF}\"><x14:dataValidations xmlns:x14=\"http://schemas.microsoft.com/office/spreadsheetml/2009/9/main\" count=\"1\"/></ext></extLst>" +
                "</worksheet>",
                StringComparison.Ordinal));

        SpreadsheetXlsxImportResult imp = SpreadsheetXlsx.FromBytesWithDiagnostics(mutatedXlsx);
        Assert.Equal(imp.Diagnostics.Count, imp.Workbook.LastImportDiagnostics.Count);
        Assert.Contains(imp.Diagnostics, d => d.Code == "XLSX_DV_UNSUPPORTED_TYPE");
        Assert.Contains(imp.Diagnostics, d => d.Code == "XLSX_DV_UNSUPPORTED_OPERATOR");
        Assert.Contains(imp.Diagnostics, d => d.Code == "XLSX_DV_MISSING_FORMULA");
        Assert.Contains(imp.Diagnostics, d => d.Code == "XLSX_DV_UNSUPPORTED_ERROR_STYLE");
        Assert.Contains(imp.Diagnostics, d => d.Code == "XLSX_DV_INVALID_SQREF");
        Assert.Contains(imp.Diagnostics, d => d.Code == "XLSX_DV_EXTENSION_UNSUPPORTED");

        // Supported rules in the same file still loaded (B1, C1, C3)!
        SpreadsheetSheet sh = imp.Workbook.ActiveSheet;
        Assert.Single(sh.GetDataValidations(0, 1)); // B1 == 5
        Assert.True(imp.Workbook.SetCellInput("B1", "5"));
        Assert.False(imp.Workbook.SetCellInput("B1", "6"));
        Assert.Single(sh.GetDataValidations(0, 2)); // C1 in One,Two
        Assert.Single(sh.GetDataValidations(2, 2)); // C3 in One,Two
        Assert.True(imp.Workbook.SetCellInput("C3", "Two"));
        Assert.False(imp.Workbook.SetCellInput("C3", "Three"));
    }

    private static SpreadsheetWorkbook CreateAllSixTypesWorkbook()
    {
        var wb = new SpreadsheetWorkbook("Validation");
        SpreadsheetSheet sh = wb.ActiveSheet;
        SpreadsheetSheet options = wb.AddSheet("Options", switchTo: false);
        wb.SetCellInput(options, new SpreadsheetAddress(0, 0), "Alpha");
        wb.SetCellInput(options, new SpreadsheetAddress(1, 0), "Beta");
        wb.SetCellInput(options, new SpreadsheetAddress(2, 0), "Gamma");

        // Include a merge so XML ordering (mergeCells -> dataValidations) is also verified
        wb.MergeCells(sh, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(0, 1)));
        wb.SetCellInput("A1", "Validation Suite");

        // 1. Inline List (A2:A5)
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 0), new SpreadsheetAddress(4, 0)),
            SpreadsheetDataValidation.List(["Draft", "Approved", "Rejected"], allowBlank: true, showDropDown: true));

        // 2. Range List with hidden dropdown (B2:B5)
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 1), new SpreadsheetAddress(4, 1)),
            SpreadsheetDataValidation.ListFromRange("=Options!A1:A3", allowBlank: false, showDropDown: false));

        // 3. WholeNumber (C2:C5) with prompt & custom Stop error
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 2), new SpreadsheetAddress(4, 2)),
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 50, allowBlank: false) with
            {
                ShowInputMessage = true,
                InputTitle = "Qty",
                InputMessage = "1 to 50",
                ShowErrorAlert = true,
                ErrorStyle = SpreadsheetDataValidationErrorStyle.Stop,
                ErrorTitle = "Bad Qty",
                ErrorMessage = "Enter 1..50",
            });

        // 4. Decimal (D2:D5) with Warning style
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 3), new SpreadsheetAddress(4, 3)),
            SpreadsheetDataValidation.Decimal(SpreadsheetDataValidationOperator.GreaterThanOrEqual, 0.5) with
            {
                ErrorStyle = SpreadsheetDataValidationErrorStyle.Warning,
                ErrorTitle = "Low Price",
                ErrorMessage = "Price below 0.5",
            });

        // 5. Date (E2:E5)
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 4), new SpreadsheetAddress(4, 4)),
            SpreadsheetDataValidation.Date(
                SpreadsheetDataValidationOperator.Between,
                new DateTime(2026, 1, 1),
                new DateTime(2026, 12, 31)));

        // 6. TextLength (F2:F5) with Info style
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 5), new SpreadsheetAddress(4, 5)),
            SpreadsheetDataValidation.TextLength(SpreadsheetDataValidationOperator.LessThanOrEqual, 8) with
            {
                ErrorStyle = SpreadsheetDataValidationErrorStyle.Info,
                ErrorTitle = "Code Hint",
                ErrorMessage = "Codes are typically <= 8 chars",
            });

        // 7. CustomFormula (G2:G5)
        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(1, 6), new SpreadsheetAddress(4, 6)),
            SpreadsheetDataValidation.CustomFormula("=G2>C2"));

        return wb;
    }

    private static void AssertAllSixTypesEnforce(SpreadsheetWorkbook wb)
    {
        SpreadsheetSheet sh = wb.Sheets[0];

        // 1. Inline List
        Assert.True(wb.SetCellInput(sh, new SpreadsheetAddress(1, 0), "Approved"));
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 0), "Unknown"));

        // 2. Range List
        Assert.True(wb.SetCellInput(sh, new SpreadsheetAddress(1, 1), "Beta"));
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 1), "Delta"));

        // 3. WholeNumber
        Assert.True(wb.SetCellInput(sh, new SpreadsheetAddress(1, 2), "25"));
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 2), "25.5"));
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 2), string.Empty));

        // 4. Decimal (Warning allows commit but reports violation)
        Assert.True(wb.TrySetCellInput(sh, new SpreadsheetAddress(1, 3), "0.1", out SpreadsheetDataValidationResult decRes));
        Assert.False(decRes.IsValid);
        Assert.False(decRes.IsBlocked);
        Assert.Equal(SpreadsheetDataValidationErrorStyle.Warning, decRes.PrimaryViolation!.Severity);

        // 5. Date
        Assert.True(wb.SetCellInput(sh, new SpreadsheetAddress(1, 4), "2026-08-20"));
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 4), "2027-01-01"));

        // 6. TextLength (Info allows commit but reports violation)
        Assert.True(wb.TrySetCellInput(sh, new SpreadsheetAddress(1, 5), "ABCDEFGHIJ", out SpreadsheetDataValidationResult lenRes));
        Assert.False(lenRes.IsValid);
        Assert.False(lenRes.IsBlocked);
        Assert.Equal(SpreadsheetDataValidationErrorStyle.Info, lenRes.PrimaryViolation!.Severity);

        // 7. CustomFormula (=G2>C2 where C2=25)
        Assert.True(wb.SetCellInput(sh, new SpreadsheetAddress(1, 6), "30"));
        Assert.False(wb.SetCellInput(sh, new SpreadsheetAddress(1, 6), "10"));
    }

    private static byte[] PatchWorksheetXml(byte[] xlsxBytes, string entryPath, Func<string, string> transform)
    {
        using var output = new MemoryStream();
        using (var srcZip = new ZipArchive(new MemoryStream(xlsxBytes), ZipArchiveMode.Read))
        using (var dstZip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (ZipArchiveEntry entry in srcZip.Entries)
            {
                ZipArchiveEntry copy = dstZip.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                using Stream inStream = entry.Open();
                using Stream outStream = copy.Open();
                if (string.Equals(entry.FullName.Replace('\\', '/'), entryPath, StringComparison.OrdinalIgnoreCase))
                {
                    using var sr = new StreamReader(inStream, Encoding.UTF8);
                    string patched = transform(sr.ReadToEnd());
                    byte[] bytes = Encoding.UTF8.GetBytes(patched);
                    outStream.Write(bytes);
                }
                else
                {
                    inStream.CopyTo(outStream);
                }
            }
        }
        return output.ToArray();
    }
}

[Collection("SpreadsheetTheme")]
public sealed class DataValidationUiTests
{
    [Fact]
    public void SpreadsheetUi_ShowsPrompt_OpensListDropdown_AndBlocksInvalidEditPasteFill()
    {
        using var host = new SpreadsheetTestHost(1280, 720);
        var wb = new SpreadsheetWorkbook("ValidationUI");
        SpreadsheetSheet sh = wb.ActiveSheet;
        wb.SetCellInput("A1", "Draft");
        wb.SetCellInput("B1", "10");
        wb.SetCellInput("B2", "999");

        wb.AddDataValidation(
            sh,
            new SpreadsheetAddress(0, 0),
            SpreadsheetDataValidation.List(["Draft", "Approved", "Done"]) with
            {
                ShowInputMessage = true,
                InputTitle = "Status Rule",
                InputMessage = "Pick from dropdown.",
                ErrorTitle = "Bad Status",
                ErrorMessage = "Status must be Draft, Approved, or Done.",
            });

        wb.AddDataValidation(
            sh,
            new SpreadsheetRange(new SpreadsheetAddress(0, 1), new SpreadsheetAddress(0, 1)),
            SpreadsheetDataValidation.WholeNumber(SpreadsheetDataValidationOperator.Between, 1, 50) with
            {
                ErrorTitle = "Range Error",
                ErrorMessage = "Must be 1..50.",
            });

        SpreadsheetDataValidationResult? lastCallback = null;
        var ctrl = new Spreadsheet
        {
            Workbook = wb,
            ViewportWidth = 1000,
            Height = 480f,
            OnValidationFailed = res => lastCallback = res,
        };
        host.Mount(ctrl);

        // Active cell A1 has input prompt & list trigger
        Element? prompt = host.FindBySlot("arc-spreadsheet-validation-prompt");
        Assert.NotNull(prompt);
        Assert.Contains("Status Rule", prompt!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Pick from dropdown.", prompt.TextContent, StringComparison.Ordinal);

        // Open list dropdown and pick "Approved"
        Element? trigger = host.FindBySlot("arc-spreadsheet-list-trigger");
        Assert.NotNull(trigger);
        host.Click(trigger!);
        Element? dropdown = host.FindBySlot("arc-spreadsheet-list-dropdown");
        Assert.NotNull(dropdown);
        List<Element> options = host.FindAllBySlot("arc-spreadsheet-list-option");
        Assert.Equal(3, options.Count);
        host.Click(options[1]); // "Approved"
        Assert.Equal("Approved", sh.GetRawInput(0, 0));
        Assert.Null(host.FindBySlot("arc-spreadsheet-list-dropdown"));

        // Interactive edit of A1 to invalid value -> Stop rejects, preserves "Approved", shows alert!
        Element cellA1 = Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "A1"));
        host.Click(cellA1);
        host.Click(cellA1);
        var editor = Assert.IsType<InputElement>(host.FindBySlot("arc-spreadsheet-inline-editor"));
        host.PressKey(PhysicalKey.KeyA, "a", ArcPlatformShortcuts.PrimaryModifier());
        host.Root.Input.DispatchTextInput("InvalidStatus");
        host.Frame();
        host.PressKey(PhysicalKey.Enter, "Enter");

        Assert.Equal("Approved", sh.GetRawInput(0, 0));
        Assert.NotNull(lastCallback);
        Assert.True(lastCallback!.IsBlocked);
        Element? alert = host.FindBySlot("arc-spreadsheet-validation-alert");
        Assert.NotNull(alert);
        Assert.Equal("stop", alert!.GetAttribute("data-severity"));
        Assert.Contains("Bad Status", alert.TextContent, StringComparison.Ordinal);
        Assert.Contains("Status must be Draft, Approved, or Done.", alert.TextContent, StringComparison.Ordinal);

        // Dismiss alert
        Element dismiss = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Dismiss validation alert"));
        host.Click(dismiss);
        Assert.Null(host.FindBySlot("arc-spreadsheet-validation-alert"));

        // Move to B1 (no prompt) -> prompt hides
        Element cellB1 = Assert.Single(host.FindAll(e => e.GetAttribute("data-address") == "B1"));
        host.Click(cellB1);
        Assert.Null(host.FindBySlot("arc-spreadsheet-validation-prompt"));

        // Paste B2 (999) into B1 -> blocked, B1 stays 10, alert appears!
        ctrl.Selection.SelectCell(sh, 1, 1);
        ctrl.Copy();
        ctrl.Selection.SelectCell(sh, 0, 1);
        ctrl.Paste();
        host.Frame();
        Assert.Equal("10", sh.GetRawInput(0, 1));
        Element? pasteAlert = host.FindBySlot("arc-spreadsheet-validation-alert");
        Assert.NotNull(pasteAlert);
        Assert.Contains("Range Error", pasteAlert!.TextContent, StringComparison.Ordinal);
    }
}
