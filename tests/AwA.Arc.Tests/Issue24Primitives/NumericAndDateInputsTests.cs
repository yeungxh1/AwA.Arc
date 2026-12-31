using AwA.Arc;
using AwAUI;
using AwAUI.Platform;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class NumericAndDateInputsTests
{
    [Fact]
    public void MoneyInput_PreservesNegatives_Styles_Rounding_And_SeparateDisplayStorageDigits()
    {
        var usd = MoneyCurrencies.Resolve("USD", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
        Assert.Equal("-$1,234.50", usd.Format(-1234.50m, MoneyNegativeStyle.Minus));
        Assert.Equal("($1,234.50)", usd.Format(-1234.50m, MoneyNegativeStyle.Parentheses));
        Assert.Equal("-$1,234.50", usd.Format(-1234.50m, MoneyNegativeStyle.RedAccent));
        Assert.Equal("($1,234.50)", usd.Format(-1234.50m, MoneyNegativeStyle.ParenthesesRed));
        Assert.Equal("$0.00", usd.Format(-0.001m, MoneyNegativeStyle.Parentheses, displayDigits: 2));

        // MidpointRounding: ToEven vs AwayFromZero
        Assert.Equal("$1.00", usd.Format(1.005m, MoneyNegativeStyle.Minus, displayDigits: 2, rounding: MidpointRounding.ToEven));
        Assert.Equal("$1.01", usd.Format(1.005m, MoneyNegativeStyle.Minus, displayDigits: 2, rounding: MidpointRounding.AwayFromZero));

        // Draft signed parsing & paste
        Assert.Equal("-1234.56", MoneyInputDraft.ParsePaste("($1,234.56)", 2));
        Assert.Equal("-1234.56", MoneyInputDraft.ParsePaste("-$1,234.56", 2));
        Assert.Equal("-1234.5", MoneyInputDraft.FromMajor(-1234.5m, 1));
        Assert.Equal("0.00", MoneyInputDraft.FromMajor(-0.001m, 2));
        Assert.Equal(-123450m, MoneyInputDraft.ToMinor("-1234.50", 2));

        using var host = new ArcTestHost(width: 640f, height: 360f);
        MoneyInput? control = null;
        decimal? value = -12.3456m;

        host.Mount(new MoneyInput
        {
            DefaultValue = -12.3456m,
            DefaultCurrency = "CNY",
            StorageDigits = 4,
            DisplayDigits = 2,
            NegativeStyle = MoneyNegativeStyle.ParenthesesRed,
            RoundingMode = MidpointRounding.AwayFromZero,
            ShowChineseUppercase = true,
            ValueChanged = v => value = v,
            OnReady = m => control = m,
        });

        Assert.NotNull(control);
        Assert.Equal("(¥12.35)", control!.FormattedValue);
        Assert.Equal(-123456L, control.MinorUnits);
        Assert.Equal("true", host.FindBySlot("arc-money-input")!.GetAttribute("data-negative"));
        Assert.NotNull(host.FindBySlot("arc-money-chinese"));
        Assert.Equal("(12.35)", host.FindBySlot("arc-money-input-control")!.GetAttribute("value"));

        // Paste accounting parentheses value preserves 4-digit storage precision
        control.PasteText("($98.7654)", replaceWhole: true);
        host.Frame();
        Assert.Equal(-98.7654m, value);
        Assert.Equal(-987654L, control.MinorUnits);
    }

    [Theory]
    [InlineData("0", "零元整")]
    [InlineData("-0.001", "零元整")]
    [InlineData("10", "壹拾元整")]
    [InlineData("100", "壹佰元整")]
    [InlineData("100.5", "壹佰元伍角整")]
    [InlineData("100.05", "壹佰元零伍分")]
    [InlineData("1001.05", "壹仟零壹元零伍分")]
    [InlineData("1234.56", "壹仟贰佰叁拾肆元伍角陆分")]
    [InlineData("10000", "壹万元整")]
    [InlineData("10001", "壹万零壹元整")]
    [InlineData("100000000", "壹亿元整")]
    [InlineData("100000001", "壹亿零壹元整")]
    [InlineData("100010000", "壹亿零壹万元整")]
    [InlineData("1000000000000", "壹万亿元整")]
    [InlineData("1000100000000", "壹万零壹亿元整")]
    [InlineData("0.5", "伍角整")]
    [InlineData("0.05", "伍分")]
    [InlineData("0.56", "伍角陆分")]
    [InlineData("-123.45", "负壹佰贰拾叁元肆角伍分")]
    public void ChineseCurrencyFormatter_ConvertsStandardFinancialAmounts(string amountText, string expected)
    {
        decimal amount = decimal.Parse(amountText, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(expected, ChineseCurrencyFormatter.Format(amount));
    }

    [Fact]
    public void CalculatedFieldsEngine_OrdersByDependencies_And_DetectsCycles()
    {
        var engine = new CalculatedFieldsEngine()
            .AddRule(CalculatedFieldRule.Decimal("grandTotal", ["subtotal", "tax"], d => RecordValueConvert.ReadDecimal(d, "subtotal") + RecordValueConvert.ReadDecimal(d, "tax"), precision: 2))
            .AddRule(CalculatedFieldRule.Decimal("tax", ["subtotal", "taxRate"], d => RecordValueConvert.ReadDecimal(d, "subtotal") * RecordValueConvert.ReadDecimal(d, "taxRate"), precision: 2))
            .AddRule(CalculatedFieldRule.Decimal("subtotal", ["qty", "price"], d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "price"), precision: 2));

        Assert.True(engine.TryValidateOrder(out var err, out var cycle));
        Assert.Null(err);
        Assert.Empty(cycle);
        Assert.Equal(["subtotal", "tax", "grandTotal"], engine.GetEvaluationOrder());

        var row = new DictionaryRecordData(new Dictionary<string, object?>
        {
            ["qty"] = 3m,
            ["price"] = 19.99m,
            ["taxRate"] = 0.10m,
        });

        var changed = engine.Recalculate(row);
        Assert.Equal(["subtotal", "tax", "grandTotal"], changed);
        Assert.Equal(59.97m, row.GetValue("subtotal"));
        Assert.Equal(6.00m, row.GetValue("tax"));
        Assert.Equal(65.97m, row.GetValue("grandTotal"));

        // Incremental recalc when taxRate changes skips subtotal
        row.SetValue("taxRate", 0.20m);
        var inc = engine.Recalculate(row, changedField: "taxRate");
        Assert.Equal(["tax", "grandTotal"], inc);
        Assert.Equal(11.99m, row.GetValue("tax"));
        Assert.Equal(71.96m, row.GetValue("grandTotal"));

        // Cycle detection
        var cyclic = new CalculatedFieldsEngine()
            .AddRule(CalculatedFieldRule.Decimal("a", ["b"], d => RecordValueConvert.ReadDecimal(d, "b")))
            .AddRule(CalculatedFieldRule.Decimal("b", ["c"], d => RecordValueConvert.ReadDecimal(d, "c")))
            .AddRule(CalculatedFieldRule.Decimal("c", ["a"], d => RecordValueConvert.ReadDecimal(d, "a")));

        Assert.False(cyclic.TryValidateOrder(out var cycleErr, out var cyclePath));
        Assert.Contains("a -> b", cycleErr, StringComparison.Ordinal);
        Assert.NotEmpty(cyclePath);
        Assert.Throws<InvalidOperationException>(() => cyclic.Recalculate(row));
    }

    [Fact]
    public void NumberField_And_ScrubInput_SupportUnit_RatioMode_Presets_ZeroNegativePolicy_And_Precision()
    {
        using var host = new ArcTestHost(width: 640f, height: 420f);
        double numVal = 0.25;
        double scrubVal = 10;

        host.Mount(new AwAUI.UI.Div
        {
            Children =
            [
                new NumberField
                {
                    DefaultValue = 0.25,
                    Step = 0.05,
                    Precision = 4,
                    Mode = NumberFieldMode.Ratio,
                    Presets = [0.1, 0.25, 0.5, 1.0],
                    AllowZero = false,
                    AllowNegative = false,
                    ValueChanged = v => numVal = v,
                },
                new ScrubInput
                {
                    Label = "Margin",
                    DefaultValue = 10,
                    Step = 10,
                    Unit = "px",
                    AllowZero = false,
                    AllowNegative = true,
                    Presets = [-10, 10, 20],
                    ValueChanged = v => scrubVal = v,
                },
            ],
        });

        Assert.Equal("%", host.FindBySlot("arc-number-unit")!.TextContent);
        Assert.Equal("25.00", host.FindBySlot("arc-number-input")!.GetAttribute("value"));
        var presets = host.FindAllBySlot("arc-number-preset");
        Assert.Equal(4, presets.Count);
        host.Click(presets[2]); // 50% -> 0.5
        Assert.Equal(0.5, numVal, 6);

        // ScrubInput AllowZero=false skips 0 when stepping down from 10 by -10 -> -10
        var scrubInput = host.FindBySlot("arc-scrub-input-control")!;
        host.KeyDown(scrubInput, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(-10.0, scrubVal, 6);
    }

    [Fact]
    public void DateRangePicker_EnforcesMaxRangeDays_DisabledDates_And_ClosedPeriods()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        DateRange? applied = null;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var closedStart = monthStart.AddDays(6);
        var closedDay = monthStart.AddDays(7);
        var disabledDay = monthStart.AddDays(3);

        host.Mount(new DateRangePicker
        {
            MaxRangeDays = 5,
            DisabledDates = new HashSet<DateOnly> { disabledDay },
            IsDateDisabled = d => d == monthStart.AddDays(4),
            ClosedPeriods = [new ClosedDatePeriod(closedStart, closedDay, "Closed Jan")],
            SelectedRangeChanged = r => applied = r,
        });

        host.Click(host.FindBySlot("arc-date-range-picker-trigger")!);

        var closedCell = host.FindAllBySlot("arc-date-range-day")
            .First(e => e.GetAttribute("data-date") == closedDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("true", closedCell.GetAttribute("data-closed-period"));

        var disabledCell = host.FindAllBySlot("arc-date-range-day")
            .First(e => e.GetAttribute("data-date") == disabledDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("true", disabledCell.GetAttribute("data-disabled-date"));

        // Pick day 10 -> day 16 (7 days apart) is marked exceeds-max-range when MaxRangeDays=5
        var startDay = monthStart.AddDays(10);
        var tooFarDay = monthStart.AddDays(16);
        var startCell = host.FindAllBySlot("arc-date-range-day")
            .First(e => e.GetAttribute("data-date") == startDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        host.Click(startCell);

        var farCell = host.FindAllBySlot("arc-date-range-day")
            .First(e => e.GetAttribute("data-date") == tooFarDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("true", farCell.GetAttribute("data-exceeds-max-range"));

        // Preset "Last 30 days" is clamped to MaxRangeDays = 5
        var presets = host.FindAllBySlot("arc-date-range-preset");
        host.Click(presets[3]);
        host.Click(host.FindBySlot("arc-date-range-apply")!);
        Assert.NotNull(applied);
        Assert.True(applied!.Value.Days <= 5);
    }

    [Fact]
    public void DatePeriodPicker_ComputesFiscalPeriods_SwitchesGranularity_And_BlocksClosedPeriods()
    {
        // April fiscal year start (month 4)
        var fy2026 = DatePeriodMath.ResolveFiscalYear(2026, fiscalYearStartMonth: 4);
        Assert.Equal(new DateOnly(2026, 4, 1), fy2026.Start);
        Assert.Equal(new DateOnly(2027, 3, 31), fy2026.End);
        Assert.Equal("FY2026", fy2026.Label);

        var q4 = DatePeriodMath.ResolveQuarter(2026, 4, fiscalYearStartMonth: 4);
        Assert.Equal(new DateOnly(2027, 1, 1), q4.Start);
        Assert.Equal(new DateOnly(2027, 3, 31), q4.End);
        Assert.Equal(2026, DatePeriodMath.GetFiscalYearForDate(new DateOnly(2027, 2, 15), fiscalYearStartMonth: 4));
        Assert.Equal(4, DatePeriodMath.GetFiscalQuarterForDate(new DateOnly(2027, 2, 15), fiscalYearStartMonth: 4));

        using var host = new ArcTestHost(width: 720f, height: 520f);
        DatePeriod? picked = null;
        var currentYear = DateOnly.FromDateTime(DateTime.Today).Year;

        host.Mount(new DatePeriodPicker
        {
            FiscalYearStartMonth = 4,
            DefaultGranularity = DatePeriodGranularity.Quarter,
            ClosedPeriods = [new ClosedDatePeriod(new DateOnly(currentYear, 4, 1), new DateOnly(currentYear, 6, 30), "Closed Q1")],
            SelectedPeriodChanged = p => picked = p,
        });

        host.Click(host.FindBySlot("arc-date-period-picker-trigger")!);
        var cells = host.FindAllBySlot("arc-date-period-cell");
        Assert.Equal(4, cells.Count);
        Assert.Equal("true", cells[0].GetAttribute("data-closed-period"));

        // Selecting open Q2 works
        host.Click(cells[1]);
        Assert.NotNull(picked);
        Assert.Equal(DatePeriodGranularity.Quarter, picked!.Value.Granularity);
        Assert.Equal(2, picked.Value.Index);

        // Switch to Fiscal Year granularity
        host.Click(host.FindBySlot("arc-date-period-picker-trigger")!);
        var fyTab = host.FindAllBySlot("arc-date-period-granularity").First(e => e.GetAttribute("data-granularity") == "fiscalyear");
        host.Click(fyTab);
        Assert.Equal(9, host.FindAllBySlot("arc-date-period-cell").Count);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    public void RangePreset_ClampsBothEndpoints(int offset)
    {
        using var host = new ArcTestHost();
        var limit = DateOnly.FromDateTime(DateTime.Today).AddDays(offset);
        DateRange? applied = null;
        host.Mount(new DateRangePicker
        {
            MinDate = offset > 0 ? limit : null,
            MaxDate = offset < 0 ? limit : null,
            SelectedRangeChanged = r => applied = r,
        });
        host.Click(host.FindBySlot("arc-date-range-picker-trigger")!);
        host.Click(host.FindBySlot("arc-date-range-preset")!);
        host.Click(host.FindBySlot("arc-date-range-apply")!);
        Assert.Equal(new DateRange(limit, limit), applied);
    }

    [Fact]
    public void PeriodPicker_RejectsOutOfYearPresetAndKeyboardSelection()
    {
        using var host = new ArcTestHost();
        DatePeriod? selected = null;
        host.Mount(new DatePeriodPicker { MaxYear = DateTime.Today.Year - 1, SelectedPeriodChanged = p => selected = p });
        host.Click(host.FindBySlot("arc-date-period-picker-trigger")!);
        host.Click(host.FindBySlot("arc-date-period-preset")!);
        Assert.Null(selected);
        host.KeyDown(host.FindBySlot("arc-date-period-grid")!, "Enter");
        Assert.Null(selected);
    }

    [Theory]
    [InlineData("arc-phone-input-control")]
    [InlineData("arc-money-input-control")]
    [InlineData("arc-number-input")]
    public void FieldLabel_PrefersEditorOverAuxiliaryButton(string slot)
    {
        using var host = new ArcTestHost();
        host.Mount(slot switch
        {
            "arc-phone-input-control" => new PhoneInput { Label = "Phone" },
            "arc-money-input-control" => new MoneyInput { Label = "Amount" },
            _ => new Field { Label = "Quantity", Children = [new NumberField { DefaultValue = 5 }] },
        });
        host.Click(host.FindBySlot("arc-field-label")!);
        Assert.Equal(slot, host.Focused?.GetAttribute("data-slot"));
    }
}
