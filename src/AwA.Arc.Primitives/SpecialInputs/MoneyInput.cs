using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc money input (1:1 port of official <c>TKCode.Arc/SpecialInputs/MoneyInput</c>):
/// formatted ISO 4217 currency amount field with caret-preserving live grouping, ghost decimal preview,
/// searchable keyboard-navigable currency picker popover with gliding highlight, animated currency symbol swap,
/// quick-add chips, min/max validation with range hint and imperative spring refusal kick, and arrow-key stepping (Shift ×10).
/// <para>
/// All animations (refusal kick, range flash, currency symbol swap, menu highlight glide) run imperatively via
/// <see cref="Element.SetStyleOverride"/> with <b>zero per-frame DOM rebuilds</b> and zero idle timers when settled or unmounted.
/// </para>
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Animation timers and controllers are disposed in Component.OnUnmount.")]
public sealed partial class MoneyInput : Component
{
    private static readonly IReadOnlyList<decimal> s_defaultQuickAdd = Array.AsReadOnly([10m, 50m, 100m]);

    private InputValue<decimal?> _valueProp;
    private ControllableState<decimal?> _value => field ??= new();
    private ControllableState<string> _currency => field ??= new(StringComparer.OrdinalIgnoreCase);
    private State<string?> _draft => field ??= new((string?)null);
    private State<bool> _currencyMenuOpen => field ??= new(false);
    private State<string> _currencySearch => field ??= new("");
    private State<bool> _touched => field ??= new(false);
    private State<bool> _focused => field ??= new(false);
    private State<string> _announcement => field ??= new("");
    private Dictionary<string, Ref<Element>> _menuOptionRefs => field ??= new(32, StringComparer.OrdinalIgnoreCase);
    private string _activeMenuCode = "";

    private Ref<Element> _frameRef => field ??= new();
    private Ref<Element> _inputRef => field ??= new();
    private Ref<Element> _rangeRef => field ??= new();
    private Ref<Element> _searchRef => field ??= new();
    private Ref<Element> _triggerRef => field ??= new();

    private MoneyInputSymbolController _symbolController => field ??= new();
    private MoneyInputHighlightDriver _highlightDriver => field ??= new();

    private IDisposable? _kickTimer;
    private TimeSpan _kickStartTime;
    private int _kickDirection;
    private Action? _kickTick;

    private IDisposable? _flashTimer;
    private bool _flashing;
    private int _imperativeFrames;
    private int _domBuilds;
    private int _mountedOptions;

    // Plain snapshot fields (updated on every Build, read by imperative helpers without State<T> writes)
    private decimal? _lastValue;
    private string _lastCurrencyCode = "USD";
    private MoneyInputCurrencyInfo _lastInfo = MoneyInputCurrencyInfo.Get("USD", MoneyCurrencies.DefaultCulture);
    private static readonly MoneyInputPalette s_defaultPalette = MoneyInputTokens.ResolvePalette(ArcThemeState.Default.ResolveTokens());
    private MoneyInputPalette _lastPalette = s_defaultPalette;
    private ArcMotionLevel _lastMotion = ArcMotionLevel.Full;
    private string _lastRangeText = string.Empty;
    private string? _lastShownError;
    private string _typeahead = string.Empty;
    private long _typeaheadAt;
    private bool _readyNotified;
    private int? _pendingCaret;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc API) ---------------------------

    /// <summary>Controlled amount in major units (e.g. 12.50m for $12.50).</summary>
    public decimal? Value
    {
        get => _valueProp.Value;
        set => _valueProp.Assign(value, IsMounted);
    }

    /// <summary>Initial amount when uncontrolled.</summary>
    public decimal? DefaultValue { get; set; }

    /// <summary>Callback invoked when the amount changes.</summary>
    public Action<decimal?>? ValueChanged { get; set; }

    /// <summary>Rich change callback mirroring <c>TKCode.Arc.MoneyInput.ValueChanged</c> (includes minor units, formatted string, and change source).</summary>
    public Action<MoneyInputValueChange>? OnValueChanged { get; set; }

    /// <summary>Controlled ISO 4217 currency code (default "USD").</summary>
    public string? Currency { get; set; }

    /// <summary>Initial currency code when uncontrolled.</summary>
    public string DefaultCurrency { get; set; } = "USD";

    /// <summary>Callback invoked when the currency changes.</summary>
    public Action<string>? CurrencyChanged { get; set; }

    /// <summary>Rich currency change callback mirroring <c>TKCode.Arc.MoneyInput.CurrencyChanged</c>.</summary>
    public Action<MoneyInputCurrencyChange>? OnCurrencyChanged { get; set; }

    /// <summary>Currency codes offered in the selector dropdown; a single code renders as static text.</summary>
    public IReadOnlyList<string>? Currencies { get; set; }

    /// <summary>Enables the search input inside the currency picker popover (default true).</summary>
    public bool SearchableCurrencyMenu { get; set; } = true;

    /// <summary>Minimum allowed amount (validated on blur).</summary>
    public decimal? Minimum { get; set; }

    /// <summary>Maximum allowed amount (exceeding triggers refusal kick &amp; range flash).</summary>
    public decimal? Maximum { get; set; }

    /// <summary>Quick-add chip amounts (default 10, 50, 100). Pass empty list to hide chips.</summary>
    public IReadOnlyList<decimal>? QuickAddAmounts { get; set; }

    /// <summary>Step amount for ArrowUp/ArrowDown keys (default 1; Shift multiplies by 10).</summary>
    public decimal Step { get; set; } = 1m;

    /// <summary>Formatting culture (en-US by default, never ambient current culture).</summary>
    public CultureInfo? Culture { get; set; }

    /// <summary>Range text when both limits are set; {0} is minimum, {1} is maximum.</summary>
    public string RangeFormat { get; set; } = "{0} to {1}";

    /// <summary>Range text when only maximum is set.</summary>
    public string MaximumOnlyFormat { get; set; } = "Up to {0}";

    /// <summary>Range text when only minimum is set.</summary>
    public string MinimumOnlyFormat { get; set; } = "At least {0}";

    /// <summary>Built-in error below minimum (after blur).</summary>
    public string MinimumErrorFormat { get; set; } = "The minimum is {0}";

    /// <summary>Built-in error above maximum (after blur).</summary>
    public string MaximumErrorFormat { get; set; } = "The maximum is {0}";

    /// <summary>Optional field label.</summary>
    public string? Label { get; set; }

    /// <summary>Optional helper description.</summary>
    public string? Description { get; set; }

    /// <summary>Explicit error message overriding built-in min/max validation.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Placeholder shown when empty.</summary>
    public string Placeholder { get; set; } = "0.00";

    /// <summary>Field size preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Prevents editing while keeping the field focusable and selectable.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Optional motion level override (defaults to <see cref="ArcThemeManager.MotionLevel"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Allows entering and stepping into negative values (default true).</summary>
    public bool AllowNegative { get; set; } = true;

    /// <summary>Visual presentation for negative amounts (minus, parentheses, red accent, or both).</summary>
    public MoneyNegativeStyle NegativeStyle { get; set; } = MoneyNegativeStyle.Minus;

    /// <summary>Rounding mode applied when settling, stepping, displaying, and converting minor units.</summary>
    public MidpointRounding RoundingMode { get; set; } = MidpointRounding.AwayFromZero;

    /// <summary>Optional display precision override; defaults to the active currency's ISO minor digits.</summary>
    public int? DisplayDigits { get; set; }

    /// <summary>Optional storage precision override; defaults to the active currency's ISO minor digits.</summary>
    public int? StorageDigits { get; set; }

    /// <summary>When true, displays the Chinese RMB uppercase spelling beneath the field.</summary>
    public bool ShowChineseUppercase { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    /// <summary>Optional callback invoked once the component instance is mounted and ready.</summary>
    public Action<MoneyInput>? OnReady { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Inspection & Imperative API ----------------------------------------------------------

    /// <summary>Current amount in integer minor units (e.g. 1250 cents for $12.50), or null when empty.</summary>
    public long? MinorUnits
    {
        get
        {
            if (!_lastValue.HasValue) return null;
            if (StorageDigits.HasValue)
            {
                int sd = Math.Max(0, StorageDigits.Value);
                return (long)Math.Round(_lastValue.Value * MoneyInputDraft.Pow10(sd), 0, RoundingMode);
            }
            return MoneyCurrencies.ToMinorUnits(_lastValue.Value, _lastCurrencyCode, RoundingMode);
        }
    }

    /// <summary>Current amount formatted as a full currency string using <see cref="NegativeStyle"/>, <see cref="DisplayDigits"/>, and <see cref="RoundingMode"/>.</summary>
    public string FormattedValue => _lastValue.HasValue
        ? _lastInfo.Format(_lastValue.Value, NegativeStyle, DisplayDigits, RoundingMode)
        : string.Empty;

    /// <summary>Current allowed range hint text (e.g. "$5.00 to $1,000.00"), empty without limits.</summary>
    public string RangeText => _lastRangeText;

    /// <summary>True while the currency picker popover is open.</summary>
    public bool IsCurrencyMenuOpen => _currencyMenuOpen.Peek();

    /// <summary>Canonical editing draft (e.g. "1234.5" or "-1234.5").</summary>
    public string Draft => _draft.Peek() ?? MoneyInputDraft.FromMajor(_lastValue, ResolveStorageDigits(_lastInfo), RoundingMode);

    /// <summary>Currently displayed validation or explicit error message.</summary>
    public string? ShownError => _lastShownError;

    /// <summary>True while the range hint is flashing after a refused edit.</summary>
    public bool IsLimitFlashing => _flashing;

    /// <summary>True while a refusal kick spring is actively running.</summary>
    public bool IsKicking => _kickTimer is not null;

    /// <summary>Current resolved OKLCH palette.</summary>
    public MoneyInputPalette Palette => _lastPalette;

    /// <summary>Performance &amp; subtree telemetry snapshot.</summary>
    public MoneyInputSubtreeStats SubtreeStats => new(
        MountedOptions: _mountedOptions,
        IsMenuOpen: _currencyMenuOpen.Peek(),
        ActiveAnimationTimers: (_kickTimer is not null ? 1 : 0)
            + (_flashTimer is not null ? 1 : 0)
            + _symbolController.ActiveTimers
            + _highlightDriver.ActiveTimers,
        ImperativeFrames: _imperativeFrames + _symbolController.ImperativeFrames + _highlightDriver.ImperativeFrames,
        DomBuilds: _domBuilds);

    /// <summary>Opens the currency picker menu (requires at least two currencies and not disabled).</summary>
    public void OpenCurrencyMenu()
    {
        if (Disabled) return;
        var codes = MoneyInputCurrencyMenuHelper.NormalizeCodes(Currencies ?? MoneyCurrencies.DefaultCodes);
        if (codes.Count <= 1) return;
        _currencySearch.Value = "";
        _activeMenuCode = _lastInfo.Code;
        _currencyMenuOpen.Value = true;
    }

    /// <summary>Closes the currency picker menu.</summary>
    public void CloseCurrencyMenu()
    {
        if (!_currencyMenuOpen.Peek()) return;
        _currencyMenuOpen.Value = false;
        _currencySearch.Value = "";
        _highlightDriver.Hide();
    }

    /// <summary>Parses and applies pasted money text (e.g. "$1,234.56", "($1,234.56)", "1.234,56 €", "12.345 KWD").</summary>
    public void PasteText(string text, bool replaceWhole = false)
    {
        if (Disabled || ReadOnly || string.IsNullOrEmpty(text)) return;
        var info = _lastInfo;
        int storageDigits = ResolveStorageDigits(info);
        string? pasted = MoneyInputDraft.ParsePaste(text, storageDigits, AllowNegative);
        if (pasted is null) return;

        string inserted = pasted.Replace('.', info.DecimalSeparator);
        string currentDisplay = MoneyInputDraft.Display(Draft, info.GroupSeparator, info.DecimalSeparator);
        string raw;
        int caret;
        if (replaceWhole || currentDisplay.Length == 0)
        {
            raw = inserted;
            caret = raw.Length;
        }
        else if (_inputRef.Current is InputElement inputEl)
        {
            int start = Math.Clamp(inputEl.SelectionStart, 0, currentDisplay.Length);
            int end = Math.Clamp(inputEl.SelectionEnd, 0, currentDisplay.Length);
            bool replaceAll = start == 0 && end == currentDisplay.Length;
            raw = replaceAll ? inserted : currentDisplay[..start] + inserted + currentDisplay[end..];
            caret = replaceAll ? raw.Length : start + inserted.Length;
        }
        else
        {
            raw = inserted;
            caret = raw.Length;
        }

        ApplyRawInput(raw, caret, info, MoneyInputChangeSource.Paste);
    }

    /// <summary>Steps the current amount by <paramref name="delta"/> major units with min/max clamping and refusal feedback.</summary>
    public void StepBy(decimal delta, MoneyInputChangeSource source = MoneyInputChangeSource.Key)
    {
        if (Disabled || ReadOnly) return;
        StepAmount(_lastValue, delta, _lastInfo, source);
    }

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopKickTimer();
        StopFlashTimer();
        _symbolController.Dispose();
        _highlightDriver.Dispose();
        _flashing = false;
        _readyNotified = false;
    }

    // ---- Render -------------------------------------------------------------------------------

    protected override bool CanAdoptProps(Component other) =>
        other is MoneyInput next && _valueProp.IsSpecified == next._valueProp.IsSpecified;

    protected override Node Build()
    {
        _domBuilds++;

        var themeState = ArcThemeManager.Current;
        var tokens = ArcDesignTokens.Compute(themeState);
        var palette = MoneyInputTokens.ResolvePalette(tokens);
        var motion = MotionLevel ?? themeState.MotionLevel;

        var current = _value.Sync(_valueProp.IsSpecified, Value, DefaultValue, ValueChanged);
        bool cleared = _valueProp.IsSpecified && !current.HasValue;
        UseEffect(() =>
        {
            if (cleared) _draft.Value = null;
            return null;
        }, cleared);

        string currencyCode = _currency.Sync(Currency is not null, Currency ?? "USD", DefaultCurrency, CurrencyChanged);
        var culture = Culture ?? MoneyCurrencies.DefaultCulture;
        var info = MoneyInputCurrencyInfo.Get(currencyCode, culture);
        var normalizedCurrencies = MoneyInputCurrencyMenuHelper.NormalizeCodes(Currencies ?? MoneyCurrencies.DefaultCodes);
        var quickAdd = QuickAddAmounts ?? s_defaultQuickAdd;

        _lastValue = current;
        _lastCurrencyCode = info.Code;
        _lastInfo = info;
        _lastPalette = palette;
        _lastMotion = motion;

        bool menuOpen = !Disabled && _currencyMenuOpen.Value && normalizedCurrencies.Count > 1;
        bool isFocused = _focused.Value;

        // Sync imperative currency symbol swapper (zero State<T> writes!)
        _symbolController.Sync(info.Symbol, motion, () => IsMounted, () => Root?.Clock);

        // Notify OnReady once mounted
        if (!_readyNotified && OnReady is { } onReady)
        {
            _readyNotified = true;
            onReady(this);
        }

        // Validation error (explicit ErrorMessage takes precedence; built-in range checked when touched & unfocused)
        int displayDigits = ResolveDisplayDigits(info);
        int storageDigits = ResolveStorageDigits(info);
        string? validationError = ErrorMessage;
        if (string.IsNullOrEmpty(validationError) && _touched.Value && !isFocused && current.HasValue)
        {
            if (Minimum.HasValue && current.Value < Minimum.Value)
            {
                validationError = string.Format(CultureInfo.InvariantCulture, MinimumErrorFormat, info.Format(Minimum.Value, NegativeStyle, displayDigits, RoundingMode));
            }
            else if (Maximum.HasValue && current.Value > Maximum.Value)
            {
                validationError = string.Format(CultureInfo.InvariantCulture, MaximumErrorFormat, info.Format(Maximum.Value, NegativeStyle, displayDigits, RoundingMode));
            }
        }
        _lastShownError = validationError;

        bool isNegativeValue = current.HasValue && current.Value < 0m;
        bool useParentheses = NegativeStyle is MoneyNegativeStyle.Parentheses or MoneyNegativeStyle.ParenthesesRed;
        bool useRedAccent = isNegativeValue && NegativeStyle is MoneyNegativeStyle.RedAccent or MoneyNegativeStyle.ParenthesesRed;

        string canonicalDraft = _draft.Value ?? MoneyInputDraft.FromMajor(current, isFocused ? storageDigits : displayDigits, RoundingMode);
        string displayValue = MoneyInputDraft.Display(canonicalDraft, info.GroupSeparator, info.DecimalSeparator);
        if (!isFocused && _draft.Value is null && isNegativeValue && useParentheses && displayValue.StartsWith('-'))
        {
            displayValue = "(" + displayValue[1..] + ")";
        }
        string ghostTail = isFocused ? MoneyInputDraft.GhostTail(canonicalDraft, Math.Max(displayDigits, storageDigits), info.DecimalSeparator) : string.Empty;
        decimal step = Step > 0m ? Step : 1m;

        // Restore pending caret position after live-grouped input without triggering DOM rebuild
        if (_pendingCaret is { } targetSigCount)
        {
            _pendingCaret = null;
            int caretPos = targetSigCount == int.MaxValue
                ? displayValue.Length
                : MoneyInputDraft.PositionAfter(displayValue, targetSigCount, info.DecimalSeparator);
            caretPos = Math.Clamp(caretPos, 0, displayValue.Length);
            if (_inputRef.Current is InputElement inputEl)
            {
                inputEl.SetSelectionRange(caretPos, caretPos);
            }
        }

        string inputFontClass = Size switch
        {
            ControlSize.Small => "text-base font-medium",
            ControlSize.Large => "text-[28px] font-medium tracking-[-0.03em]",
            _ => "text-[22px] font-medium tracking-[-0.02em]",
        };

        var input = new UIInput
        {
            Ref = _inputRef,
            Value = displayValue,
            Placeholder = displayDigits == 0 ? "0" : (Placeholder == "0.00" ? "0" + info.DecimalSeparator + new string('0', displayDigits) : Placeholder),
            InputMode = storageDigits == 0 ? "numeric" : "decimal",
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Class = ArcParts.Cn(
                "h-full w-full min-w-0 flex-1 border-0 bg-transparent tabular-nums placeholder:text-muted outline-none disabled:cursor-not-allowed",
                useRedAccent ? "text-danger" : "text-foreground",
                inputFontClass),
            OnInput = e =>
            {
                if (Disabled || ReadOnly) return;
                int caret = (_inputRef.Current as InputElement)?.SelectionStart ?? e.Value.Length;
                ApplyRawInput(e.Value, caret, info, MoneyInputChangeSource.Type);
            },
            OnFocus = _ =>
            {
                _focused.Value = true;
            },
            OnBlur = _ =>
            {
                _focused.Value = false;
                _touched.Value = true;
                SettleDraft(info);
            },
            OnKeyDown = e =>
            {
                if (Disabled || ReadOnly) return;
                HandleEditorKeyDown(e, current, step, info, displayValue);
            },
        };
        input.Attributes["data-slot"] = "arc-money-input-control";
        input.Attributes["aria-invalid"] = !string.IsNullOrEmpty(validationError) ? "true" : "false";

        // Amount stage (input + optional ghost tail when editing partial decimals)
        var stageChildren = new NodeList { input };
        if (ghostTail.Length > 0)
        {
            var ghostNode = new Span(ghostTail)
            {
                Class = "pointer-events-none shrink-0 tabular-nums select-none text-sm font-medium",
            };
            ghostNode.Attributes["data-slot"] = "arc-money-ghost";
            ghostNode.Attributes["aria-hidden"] = "true";
            ghostNode.Style = "color:" + Oklch.ToCssHex(palette.GhostDigitColor) + ";";
            stageChildren.Add(ghostNode);
        }

        var symbolNode = _symbolController.BuildSlot(info.Symbol, info.IsSuffix, Size);
        Node currencySlot = BuildCurrencySlot(info, normalizedCurrencies, menuOpen, current, culture, palette, motion);

        Node? framePrefix = info.IsSuffix ? null : symbolNode;
        Node frameSuffix = info.IsSuffix
            ? new Div
            {
                Class = "flex shrink-0 items-center gap-1.5",
                Children = [symbolNode, currencySlot],
            }
            : currencySlot;

        var frame = new FieldFrame
        {
            Ref = _frameRef,
            Size = Size,
            Invalid = !string.IsNullOrEmpty(validationError),
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Prefix = framePrefix,
            Suffix = frameSuffix,
            OnPointerDown = e =>
            {
                if (Disabled || e.DefaultPrevented) return;
                if (e.Target is not null && !string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                {
                    _inputRef.Current?.Focus();
                }
            },
            Children = stageChildren,
        };

        var rootChildren = new NodeList { frame };

        // Quick-add chips + range hint toolbar
        string rangeText = FormatRangeHint(Minimum, Maximum, info);
        _lastRangeText = rangeText;
        bool atMax = Maximum.HasValue && (current ?? 0m) >= Maximum.Value;

        if (quickAdd.Count > 0 || rangeText.Length > 0)
        {
            var toolbar = new Div { Class = "flex flex-wrap items-center justify-between gap-x-3 gap-y-2 pt-1" };
            toolbar.Attributes["data-slot"] = "arc-money-toolbar";

            if (quickAdd.Count > 0)
            {
                var chips = new Div { Class = "flex flex-wrap items-center gap-1.5" };
                for (int i = 0; i < quickAdd.Count; i++)
                {
                    decimal delta = quickAdd[i];
                    if (delta <= 0m) continue;
                    string wholeLabel = info.FormatWhole(delta);
                    var chipBtn = new UIButton
                    {
                        Key = "chip-" + delta.ToString(CultureInfo.InvariantCulture),
                        Disabled = Disabled || ReadOnly,
                        Class = ArcParts.Cn(
                            "inline-flex h-[30px] items-center rounded-pill border border-border bg-surface-muted px-3 text-xs font-medium tabular-nums text-secondary transition-colors " +
                            "hover:border-border-strong hover:text-foreground active:scale-[0.96] outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 cursor-pointer",
                            atMax ? "opacity-45" : null),
                        OnClick = _ => StepAmount(current, delta, info, MoneyInputChangeSource.Chip),
                        Children = [new UIText("+" + wholeLabel)],
                    };
                    chipBtn.Attributes["type"] = "button";
                    chipBtn.Attributes["data-slot"] = "arc-money-quick-add";
                    chipBtn.Attributes["data-amount"] = delta.ToString(CultureInfo.InvariantCulture);
                    chipBtn.Attributes["aria-label"] = "Add " + wholeLabel;
                    if (atMax)
                    {
                        chipBtn.Attributes["data-at-limit"] = "true";
                        chipBtn.Attributes["aria-disabled"] = "true";
                    }
                    chips.Children.Add(chipBtn);
                }
                toolbar.Children.Add(chips);
            }

            if (rangeText.Length > 0)
            {
                var rangeNode = new UIText(rangeText)
                {
                    Ref = _rangeRef,
                    Class = "text-xs tabular-nums text-muted transition-colors",
                };
                rangeNode.Attributes["data-slot"] = "arc-money-range";
                if (_flashing)
                {
                    rangeNode.Style = "color:" + Oklch.ToCssHex(palette.Danger) + ";";
                }
                toolbar.Children.Add(rangeNode);
            }

            rootChildren.Add(toolbar);
        }

        if (ShowChineseUppercase && current.HasValue)
        {
            var chineseWrap = new Div
            {
                Class = "px-1",
                Children =
                [
                    new ChineseCurrencyDisplay
                    {
                        Amount = current.Value,
                        RoundingMode = RoundingMode,
                        Label = "大写：",
                        Class = "text-secondary",
                    },
                ],
            };
            chineseWrap.Attributes["data-slot"] = "arc-money-chinese";
            rootChildren.Add(chineseWrap);
        }

        // Screen-reader polite live region (mirrors TKCode.Arc PART_LiveRegion)
        string announceText = _announcement.Value;
        if (announceText.Length > 0)
        {
            var liveNode = new Span(announceText) { Class = "sr-only" };
            liveNode.Attributes["data-slot"] = "arc-money-live";
            liveNode.Attributes["aria-live"] = "polite";
            liveNode.Attributes["role"] = "status";
            rootChildren.Add(liveNode);
        }

        var inner = ArcParts.Style(
            new Div { Children = rootChildren },
            "arc-money-input",
            "flex w-full flex-col gap-2",
            Class,
            Rest);
        inner.Attributes["data-currency"] = info.Code;
        inner.Attributes["data-digits"] = info.Digits.ToString(CultureInfo.InvariantCulture);
        inner.Attributes["data-display-digits"] = displayDigits.ToString(CultureInfo.InvariantCulture);
        inner.Attributes["data-storage-digits"] = storageDigits.ToString(CultureInfo.InvariantCulture);
        inner.Attributes["data-negative-style"] = NegativeStyle.ToString().ToLowerInvariant();
        if (isNegativeValue) inner.Attributes["data-negative"] = "true";
        inner.Attributes["data-theme"] = palette.IsDark ? "dark" : "light";
        if (current.HasValue)
        {
            long minorVal = StorageDigits.HasValue
                ? (long)Math.Round(current.Value * MoneyInputDraft.Pow10(storageDigits), 0, RoundingMode)
                : MoneyCurrencies.ToMinorUnits(current.Value, info.Code, RoundingMode);
            inner.Attributes["data-minor-units"] = minorVal.ToString(CultureInfo.InvariantCulture);
        }

        if (string.IsNullOrEmpty(Label) && string.IsNullOrEmpty(Description) && string.IsNullOrEmpty(validationError))
        {
            return inner;
        }

        return new Field
        {
            Label = Label,
            Description = string.IsNullOrEmpty(validationError) ? Description : null,
            ErrorMessage = validationError,
            Size = Size,
            Children = [inner],
        };
    }

    private Node BuildCurrencySlot(
        MoneyInputCurrencyInfo active,
        IReadOnlyList<string> currencies,
        bool menuOpen,
        decimal? currentValue,
        CultureInfo culture,
        MoneyInputPalette palette,
        ArcMotionLevel motion)
    {
        if (currencies.Count <= 1)
        {
            _mountedOptions = 0;
            var staticCode = new Span(active.Code)
            {
                Class = "px-[10px] text-xs font-semibold tracking-wide text-secondary select-none",
            };
            staticCode.Attributes["data-slot"] = "arc-money-currency-static";
            return staticCode;
        }

        var trigger = new UIButton
        {
            Ref = _triggerRef,
            Disabled = Disabled,
            Class = ArcParts.Cn(
                "inline-flex h-9 items-center gap-1 rounded-pill border border-transparent pl-3 pr-2 text-xs font-semibold tracking-wide text-secondary transition-colors " +
                "hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                menuOpen ? "bg-surface-muted text-foreground" : null),
            OnClick = e =>
            {
                e.StopPropagation();
                if (Disabled) return;
                if (menuOpen)
                {
                    CloseCurrencyMenu();
                }
                else
                {
                    OpenCurrencyMenu();
                }
            },
            OnKeyDown = e =>
            {
                if (Disabled) return;
                if (e.Key is "ArrowDown" or "ArrowUp")
                {
                    e.PreventDefault();
                    OpenCurrencyMenu();
                }
            },
            Children =
            [
                new UIText(active.Code),
                ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-4 text-muted arc-chevron pointer-events-none", menuOpen ? "rotate-180" : null)),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-money-currency-trigger";
        trigger.Attributes["aria-expanded"] = menuOpen ? "true" : "false";
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-label"] = $"Currency, {active.Name}";

        // Lazy on-demand menu subtree: when closed, 0 options and 0 search inputs are constructed/mounted!
        Node menuContent;
        if (menuOpen)
        {
            string query = _currencySearch.Value;
            var filtered = MoneyInputCurrencyMenuHelper.Filter(currencies, query, culture);
            _mountedOptions = filtered.Count;

            string activeCode = _activeMenuCode;
            if (string.IsNullOrEmpty(activeCode) || !ContainsCode(filtered, activeCode))
            {
                activeCode = ContainsCode(filtered, active.Code)
                    ? active.Code
                    : (filtered.Count > 0 ? filtered[0].Code : active.Code);
                _activeMenuCode = activeCode;
            }

            foreach (var kv in _menuOptionRefs)
            {
                kv.Value.Current?.SetAttributeOverride("data-active", null);
            }
            _menuOptionRefs.Clear();

            menuContent = MoneyInputCurrencyMenuHelper.BuildMenuContent(
                activeCurrency: active,
                filtered: filtered,
                activeCode: activeCode,
                searchQuery: query,
                searchable: SearchableCurrencyMenu,
                palette: palette,
                highlight: _highlightDriver,
                searchRef: _searchRef,
                onSearchInput: nextQuery =>
                {
                    _currencySearch.Value = nextQuery;
                    var nextFiltered = MoneyInputCurrencyMenuHelper.Filter(currencies, nextQuery, culture);
                    if (nextFiltered.Count > 0)
                    {
                        _activeMenuCode = nextFiltered[0].Code;
                        _highlightDriver.MoveToIndex(0, motion, () => IsMounted, () => Root?.Clock);
                    }
                    else
                    {
                        _highlightDriver.Hide();
                    }
                },
                onHoverOption: (code, idx) => SetActiveMenuCode(code, idx, motion),
                onSelectOption: code => SelectCurrency(code, active, currentValue, culture),
                onMenuKeyDown: e => HandleMenuKeyDown(e, filtered, active, currentValue, culture, motion),
                registerOptionRef: code =>
                {
                    var r = new Ref<Element>();
                    _menuOptionRefs[code] = r;
                    return r;
                });
        }
        else
        {
            _mountedOptions = 0;
            menuContent = new Fragment();
        }

        return new PopoverPrimitive.Root
        {
            Open = menuOpen,
            OnOpenChange = next =>
            {
                if (!next)
                {
                    CloseCurrencyMenu();
                }
                else
                {
                    OpenCurrencyMenu();
                }
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.End,
                            SideOffset = (float)MoneyInputTokens.MenuOffset,
                            Class = "z-50 animate-arc-menu-in rounded-[18px] border border-border bg-surface-raised shadow-floating outline-none",
                            Children = [menuContent],
                        },
                    ],
                },
            ],
        };
    }

    private void HandleMenuKeyDown(
        KeyEvent e,
        IReadOnlyList<MoneyInputCurrencyInfo> filtered,
        MoneyInputCurrencyInfo currentCurrency,
        decimal? currentValue,
        CultureInfo culture,
        ArcMotionLevel motion)
    {
        if (e.Key == "Escape")
        {
            e.PreventDefault();
            CloseCurrencyMenu();
            _triggerRef.Current?.Focus();
            return;
        }
        if (e.Key == "Tab")
        {
            CloseCurrencyMenu();
            return;
        }
        if (filtered.Count == 0) return;

        int at = IndexOfCode(filtered, _activeMenuCode);
        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                MoveMenuActive(filtered, Math.Clamp(at + 1, 0, filtered.Count - 1), motion);
                return;
            case "ArrowUp":
                e.PreventDefault();
                MoveMenuActive(filtered, Math.Clamp(at - 1, 0, filtered.Count - 1), motion);
                return;
            case "Home":
                e.PreventDefault();
                MoveMenuActive(filtered, 0, motion);
                return;
            case "End":
                e.PreventDefault();
                MoveMenuActive(filtered, filtered.Count - 1, motion);
                return;
            case "Enter":
            case " ":
                if (e.Key == " " && e.Target is InputElement)
                {
                    return; // allow typing space in search box
                }
                e.PreventDefault();
                int pick = at >= 0 ? at : 0;
                SelectCurrency(filtered[pick].Code, currentCurrency, currentValue, culture);
                return;
        }

        // Typeahead when focus is on the listbox rather than the search input
        if (e.Target is not InputElement &&
            e.Key.Length == 1 &&
            (char.IsAsciiLetterOrDigit(e.Key[0]) || e.Key[0] == '_') &&
            (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) == 0)
        {
            long now = Environment.TickCount64;
            string ch = e.Key.ToLowerInvariant();
            _typeahead = now - _typeaheadAt > 600 ? ch : _typeahead + ch;
            _typeaheadAt = now;
            string? match = MoneyInputCurrencyMenuHelper.FindTypeahead(filtered, _typeahead);
            if (match is not null)
            {
                e.PreventDefault();
                int matchIndex = IndexOfCode(filtered, match);
                if (matchIndex >= 0)
                {
                    MoveMenuActive(filtered, matchIndex, motion);
                }
            }
        }
    }

    private void SetActiveMenuCode(string nextCode, int index, ArcMotionLevel motion)
    {
        if (!string.Equals(_activeMenuCode, nextCode, StringComparison.OrdinalIgnoreCase))
        {
            if (_activeMenuCode.Length > 0 && _menuOptionRefs.TryGetValue(_activeMenuCode, out var oldRef))
            {
                oldRef.Current?.SetAttributeOverride("data-active", null);
            }
            _activeMenuCode = nextCode;
            if (_menuOptionRefs.TryGetValue(nextCode, out var newRef))
            {
                newRef.Current?.SetAttributeOverride("data-active", "true");
            }
        }
        _highlightDriver.MoveToIndex(index, motion, () => IsMounted, () => Root?.Clock);
    }

    private void MoveMenuActive(IReadOnlyList<MoneyInputCurrencyInfo> filtered, int index, ArcMotionLevel motion)
    {
        if (index < 0 || index >= filtered.Count) return;
        SetActiveMenuCode(filtered[index].Code, index, motion);
    }

    private void SelectCurrency(string nextCode, MoneyInputCurrencyInfo previous, decimal? currentValue, CultureInfo culture)
    {
        CloseCurrencyMenu();
        if (ReadOnly || string.Equals(nextCode, previous.Code, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var nextInfo = MoneyInputCurrencyInfo.Get(nextCode, culture);
        string currentDraft = _draft.Peek() ?? MoneyInputDraft.FromMajor(currentValue, previous.Digits);
        string converted = MoneyInputDraft.Convert(currentDraft, nextInfo.Digits);
        string nextDraft = _focused.Peek() ? converted : MoneyInputDraft.Settle(converted, nextInfo.Digits);
        decimal? nextMinor = MoneyInputDraft.ToMinor(nextDraft, nextInfo.Digits);
        decimal? nextMajor = nextMinor is { } m ? m / nextInfo.MinorFactor : null;

        _currency.Set(nextInfo.Code);
        _draft.Value = nextDraft.Length == 0 ? null : nextDraft;

        OnCurrencyChanged?.Invoke(new MoneyInputCurrencyChange(previous.Code, nextInfo.Code, MoneyInputCurrencyChangeSource.Menu));

        if (nextMajor != currentValue)
        {
            EmitValue(currentValue, nextMajor, nextMinor, nextInfo, MoneyInputChangeSource.Currency);
        }

        Announce(nextMinor is null ? nextInfo.Name : $"{nextInfo.Name}, {nextInfo.FormatMinor(nextMinor)}");
    }

    // ---- Editing Model (Caret-Preserving Live Grouping, Stepping, Refusal) --------------------

    private void HandleEditorKeyDown(
        KeyEvent e,
        decimal? current,
        decimal step,
        MoneyInputCurrencyInfo info,
        string displayValue)
    {
        bool shift = e.Modifiers.HasFlag(KeyModifiers.Shift);
        switch (e.Key)
        {
            case "ArrowUp":
                e.PreventDefault();
                StepAmount(current, step * (shift ? 10m : 1m), info, MoneyInputChangeSource.Key);
                return;
            case "ArrowDown":
                e.PreventDefault();
                StepAmount(current, -step * (shift ? 10m : 1m), info, MoneyInputChangeSource.Key);
                return;
            case "PageUp":
                e.PreventDefault();
                StepAmount(current, step * 10m, info, MoneyInputChangeSource.Key);
                return;
            case "PageDown":
                e.PreventDefault();
                StepAmount(current, -step * 10m, info, MoneyInputChangeSource.Key);
                return;
            case "Enter":
                SettleDraft(info);
                _pendingCaret = int.MaxValue;
                return;
        }

        // Backspace / Delete on a group separator deletes the neighbouring digit cleanly (1:1 TKCode.Arc)
        if (_inputRef.Current is InputElement inputEl &&
            inputEl.SelectionStart == inputEl.SelectionEnd &&
            (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) == 0)
        {
            int start = inputEl.SelectionStart;
            if (e.Key == "Backspace" && start > 1 && start <= displayValue.Length && displayValue[start - 1] == info.GroupSeparator)
            {
                e.PreventDefault();
                string nextRaw = displayValue[..(start - 2)] + displayValue[(start - 1)..];
                ApplyRawInput(nextRaw, start - 2, info, MoneyInputChangeSource.Type);
                return;
            }
            if (e.Key == "Delete" && start + 1 < displayValue.Length && displayValue[start] == info.GroupSeparator)
            {
                e.PreventDefault();
                string nextRaw = displayValue[..(start + 1)] + displayValue[(start + 2)..];
                ApplyRawInput(nextRaw, start, info, MoneyInputChangeSource.Type);
                return;
            }
        }
    }

    private void ApplyRawInput(string raw, int caret, MoneyInputCurrencyInfo info, MoneyInputChangeSource origin)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            decimal? prev = _lastValue;
            _draft.Value = "";
            _pendingCaret = 0;
            if (prev is not null)
            {
                EmitValue(prev, null, null, info, origin);
            }
            return;
        }

        int storageDigits = ResolveStorageDigits(info);
        var sanitized = MoneyInputDraft.Sanitize(raw, caret, info.GroupSeparator, info.DecimalSeparator, storageDigits, AllowNegative);
        if (sanitized is not { } accepted)
        {
            // Refused keystroke (too many integer or fraction digits): keep previous draft and restore caret
            _pendingCaret = MoneyInputDraft.RefusedCaret(raw, caret, info.DecimalSeparator);
            return;
        }

        if (accepted.Draft == "-")
        {
            _pendingCaret = accepted.Before;
            _draft.Value = "-";
            return;
        }

        decimal? nextMinor = MoneyInputDraft.ToMinor(accepted.Draft, storageDigits);
        decimal factor = MoneyInputDraft.Pow10(storageDigits);
        decimal? nextMajor = nextMinor is { } m ? m / factor : null;

        if (!AllowNegative && nextMajor.HasValue && nextMajor.Value < 0m)
        {
            _pendingCaret = Math.Max(0, accepted.Before - 1);
            Refuse(-1, 0m, info);
            return;
        }

        if (Maximum.HasValue && nextMajor.HasValue && nextMajor.Value > Maximum.Value)
        {
            _pendingCaret = Math.Max(0, accepted.Before - 1);
            Refuse(+1, Maximum.Value, info);
            return;
        }

        decimal? oldVal = _lastValue;
        _pendingCaret = accepted.Before;
        _draft.Value = accepted.Draft;
        if (nextMajor != oldVal)
        {
            EmitValue(oldVal, nextMajor, nextMinor, info, origin);
        }
    }

    private void SettleDraft(MoneyInputCurrencyInfo info)
    {
        string? raw = _draft.Peek();
        if (raw is null) return;
        if (string.IsNullOrWhiteSpace(raw) || raw == "-")
        {
            _draft.Value = null;
            if (_lastValue is not null)
            {
                EmitValue(_lastValue, null, null, info, MoneyInputChangeSource.Type);
            }
            return;
        }

        int storageDigits = ResolveStorageDigits(info);
        decimal factor = MoneyInputDraft.Pow10(storageDigits);
        string settled = MoneyInputDraft.Settle(raw, storageDigits, RoundingMode);
        decimal? nextMinor = MoneyInputDraft.ToMinor(settled, storageDigits);
        decimal? nextMajor = nextMinor is { } m ? m / factor : null;
        if (!AllowNegative && nextMajor.HasValue && nextMajor.Value < 0m)
        {
            nextMajor = 0m;
            nextMinor = 0m;
            Refuse(-1, 0m, info);
        }
        if (Maximum.HasValue && nextMajor.HasValue && nextMajor.Value > Maximum.Value)
        {
            nextMajor = Maximum.Value;
            nextMinor = Math.Round(Maximum.Value * factor, 0, RoundingMode);
            Refuse(+1, Maximum.Value, info);
        }

        decimal? oldVal = _lastValue;
        _draft.Value = null;
        if (nextMajor != oldVal)
        {
            EmitValue(oldVal, nextMajor, nextMinor, info, MoneyInputChangeSource.Type);
        }
    }

    private void StepAmount(decimal? current, decimal delta, MoneyInputCurrencyInfo info, MoneyInputChangeSource origin)
    {
        int storageDigits = ResolveStorageDigits(info);
        decimal factor = MoneyInputDraft.Pow10(storageDigits);
        decimal baseVal = current ?? 0m;
        decimal? floor = Minimum.HasValue
            ? (AllowNegative ? Minimum.Value : Math.Max(0m, Minimum.Value))
            : (AllowNegative ? null : 0m);
        decimal next = Math.Round(baseVal + delta, storageDigits, RoundingMode);

        if (Maximum.HasValue && next > Maximum.Value)
        {
            if (baseVal >= Maximum.Value)
            {
                Refuse(+1, Maximum.Value, info);
                return;
            }
            next = Maximum.Value;
            Refuse(+1, Maximum.Value, info);
        }

        if (floor.HasValue && next < floor.Value)
        {
            if (current.HasValue && baseVal <= floor.Value && delta < 0m)
            {
                Refuse(-1, floor.Value, info);
                return;
            }
            next = floor.Value;
        }

        decimal nextMinor = Math.Round(next * factor, 0, RoundingMode);
        _draft.Value = null;
        _pendingCaret = int.MaxValue;
        EmitValue(current, next, nextMinor, info, origin);
        Announce(info.Format(next, NegativeStyle, ResolveDisplayDigits(info), RoundingMode));
    }

    private int ResolveDisplayDigits(MoneyInputCurrencyInfo info)
        => Math.Max(0, DisplayDigits ?? info.Digits);

    private int ResolveStorageDigits(MoneyInputCurrencyInfo info)
        => Math.Max(0, StorageDigits ?? info.Digits);

    private void EmitValue(
        decimal? oldValue,
        decimal? newValue,
        decimal? newMinor,
        MoneyInputCurrencyInfo info,
        MoneyInputChangeSource origin)
    {
        _lastValue = newValue;
        _value.Set(newValue);

        if (OnValueChanged is { } handler)
        {
            int storageDigits = ResolveStorageDigits(info);
            decimal? minorForDisplay = newMinor is { } rawMinor && storageDigits != info.Digits
                ? Math.Round((rawMinor / MoneyInputDraft.Pow10(storageDigits)) * info.MinorFactor, 0, RoundingMode)
                : newMinor;
            long? minorUnits = newMinor is { } n && n <= long.MaxValue && n >= long.MinValue ? (long)n : null;
            string formatted = newValue.HasValue
                ? info.Format(newValue.Value, NegativeStyle, ResolveDisplayDigits(info), RoundingMode)
                : (minorForDisplay.HasValue ? info.FormatMinor(minorForDisplay) : string.Empty);
            handler(new MoneyInputValueChange(
                OldValue: oldValue,
                NewValue: newValue,
                Currency: info.Code,
                MinorUnits: minorUnits,
                Formatted: formatted,
                ChangeSource: origin));
        }
    }

    private void Announce(string message)
    {
        if (!string.IsNullOrEmpty(message))
        {
            _announcement.Value = message;
        }
    }

    // ---- Imperative Refusal Kick & Range Flash (ZERO per-frame State<T> DOM rebuilds!) --------

    private void Refuse(int toward, decimal limitMajor, MoneyInputCurrencyInfo info)
    {
        BeginFlash();
        BeginKick(toward);
        Announce($"{(toward > 0 ? "Maximum" : "Minimum")} is {info.Format(limitMajor)}");
    }

    private void BeginKick(int toward)
    {
        if (_lastMotion != ArcMotionLevel.Full || Root?.Clock is not { } clock)
        {
            return;
        }

        StopKickTimer();
        _kickDirection = toward >= 0 ? 1 : -1;
        _kickStartTime = clock.Now;
        _kickTick ??= TickKick;
        _kickTimer = clock.ScheduleFrame(_kickTick);
    }

    private void TickKick()
    {
        _kickTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            ClearKickOverride();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _kickStartTime).TotalSeconds);
        var (disp, vel) = SpringSolver.Evaluate(
            MoneyInputTokens.KickSpring,
            x0: 0.0,
            v0: _kickDirection * MoneyInputTokens.KickVelocity,
            t: elapsed);

        _imperativeFrames++;

        if ((elapsed > 0.05 && Math.Abs(disp) < 0.08 && Math.Abs(vel) < 0.8) || elapsed > 1.5)
        {
            ClearKickOverride();
            return;
        }

        _frameRef.Current?.SetVisualOverride(new VisualProps { TranslateX = (float)disp });
        _kickTimer = clock.ScheduleFrame(_kickTick!);
    }

    private void ClearKickOverride()
    {
        _frameRef.Current?.ClearVisualOverride();
    }

    private void StopKickTimer()
    {
        _kickTimer?.Dispose();
        _kickTimer = null;
        ClearKickOverride();
    }

    private void BeginFlash()
    {
        _flashing = true;
        _rangeRef.Current?.SetStyleOverride("color", Oklch.ToCssHex(_lastPalette.Danger));

        StopFlashTimer();
        if (Root?.Clock is { } clock)
        {
            _flashTimer = clock.Schedule(TimeSpan.FromMilliseconds(MoneyInputTokens.FlashDurationMs), () =>
            {
                _flashTimer = null;
                _flashing = false;
                if (IsMounted)
                {
                    _rangeRef.Current?.SetStyleOverride("color", null);
                }
            });
        }
        else
        {
            _flashing = false;
            _rangeRef.Current?.SetStyleOverride("color", null);
        }
    }

    private void StopFlashTimer()
    {
        _flashTimer?.Dispose();
        _flashTimer = null;
    }

    // ---- Formatting & Compatibility Helpers ---------------------------------------------------

    private string FormatRangeHint(decimal? min, decimal? max, MoneyInputCurrencyInfo info)
    {
        if (min.HasValue && max.HasValue)
        {
            return string.Format(CultureInfo.InvariantCulture, RangeFormat, info.Format(min.Value), info.Format(max.Value));
        }
        if (max.HasValue)
        {
            return string.Format(CultureInfo.InvariantCulture, MaximumOnlyFormat, info.Format(max.Value));
        }
        if (min.HasValue)
        {
            return string.Format(CultureInfo.InvariantCulture, MinimumOnlyFormat, info.Format(min.Value));
        }
        return string.Empty;
    }

    private static bool ContainsCode(IReadOnlyList<MoneyInputCurrencyInfo> list, string code)
        => IndexOfCode(list, code) >= 0;

    private static int IndexOfCode(IReadOnlyList<MoneyInputCurrencyInfo> list, string code)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Code, code, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Legacy money parser preserved for 100% backward compatibility (supports negatives and parentheses).</summary>
    internal static bool TryParseMoney(string raw, int digits, out decimal result, MidpointRounding rounding = MidpointRounding.AwayFromZero)
    {
        string trimmed = raw.Trim();
        bool isNegative = (trimmed.StartsWith('(') && trimmed.EndsWith(')')) || trimmed.StartsWith('-') || trimmed.StartsWith('\u2212');
        var sb = new StringBuilder(trimmed.Length);
        int dotCount = 0;
        int commaCount = 0;
        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (char.IsDigit(c))
            {
                sb.Append(c);
            }
            else if (c == '.')
            {
                dotCount++;
                sb.Append(c);
            }
            else if (c == ',')
            {
                commaCount++;
                sb.Append(c);
            }
        }

        string cleaned = sb.ToString();
        if (cleaned.Length == 0)
        {
            result = 0m;
            return false;
        }

        // Normalize European "1.234,56" vs US "1,234.56"
        if (commaCount == 1 && dotCount == 0 && cleaned.Length - cleaned.IndexOf(',') - 1 <= digits)
        {
            cleaned = cleaned.Replace(',', '.');
        }
        else if (commaCount >= 1 && dotCount >= 1 && cleaned.LastIndexOf(',') > cleaned.LastIndexOf('.'))
        {
            cleaned = cleaned.Replace(".", "").Replace(',', '.');
        }
        else
        {
            cleaned = cleaned.Replace(",", "");
        }

        if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
        {
            decimal rounded = Math.Round(isNegative ? -parsed : parsed, digits, rounding);
            result = rounded == 0m ? 0m : rounded;
            return true;
        }
        result = 0m;
        return false;
    }
}
