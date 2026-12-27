using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first mobile PIN / OTP input with 44x44+ digit cells, multi-digit paste distribution,
/// automatic focus advance, Backspace/Arrow navigation, optional masking, and completion <see cref="Haptics"/>.
/// </summary>
public sealed partial class PinInput : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);
    private readonly List<Ref<Element>> _cellRefs = new();

    public int Length { get; set; } = 6;
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public Action<string>? OnComplete { get; set; }
    public bool Masked { get; set; }
    public bool Disabled { get; set; }
    public bool Invalid { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int length = Math.Clamp(Length, 1, 12);
        EnsureRefs(length);

        string current = Sanitize(_value.Sync(Value, DefaultValue, ValueChanged), length);
        bool disabled = Disabled;
        bool invalid = Invalid;

        var cells = new NodeList();
        for (int i = 0; i < length; i++)
        {
            int idx = i;
            string cellChar = i < current.Length ? current[i].ToString() : "";
            bool filled = cellChar.Length > 0;

            var input = new UIInput
            {
                Key = "pin-" + i.ToString(CultureInfo.InvariantCulture),
                Ref = _cellRefs[i],
                Value = cellChar,
                InputType = Masked ? "password" : "text",
                Disabled = disabled,
                Class = MobileParts.Cn(
                    "min-h-[48px] min-w-[44px] w-[44px] flex-1 max-w-[56px] rounded-[14px] border bg-surface text-center text-[20px] font-semibold tabular-nums text-foreground outline-none transition-colors focus-visible:border-accent focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-45 disabled:pointer-events-none",
                    invalid
                        ? "border-danger text-danger"
                        : filled
                            ? "border-accent bg-accent-subtle/20"
                            : "border-border-strong"),
                OnInput = e => HandleCellInput(idx, e.Value, current, length),
                OnKeyDown = e => HandleCellKeyDown(idx, e, current, length),
            };
            input.Attributes["data-slot"] = "arc-mobile-pin-cell";
            input.Attributes["data-filled"] = filled ? "true" : "false";
            input.Attributes["inputmode"] = "numeric";
            input.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.PinInput.DigitOf", "Digit {0} of {1}", i + 1, length);
            if (invalid) input.Attributes["aria-invalid"] = "true";
            MobileParts.TouchTarget(input);
            cells.Add(input);
        }

        var root = new Div { Children = cells };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.PinInput.Label", "PIN code");
        root.Attributes["data-length"] = length.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-complete"] = current.Length == length ? "true" : "false";
        if (invalid) root.Attributes["data-invalid"] = "true";
        if (disabled) root.Attributes["data-disabled"] = "true";

        return MobileParts.Style(
            root,
            "arc-mobile-pin-input",
            "flex w-full items-center justify-center gap-2",
            Class,
            Rest);
    }

    private void HandleCellInput(int index, string rawInput, string current, int length)
    {
        if (Disabled) return;

        string digits = ExtractDigits(rawInput);
        if (digits.Length == 0)
        {
            if (index < current.Length)
            {
                string next = current.Remove(index, 1);
                Commit(next, length);
            }
            return;
        }

        char[] buffer = new char[length];
        int existingLen = Math.Min(current.Length, length);
        for (int i = 0; i < existingLen; i++)
        {
            buffer[i] = current[i];
        }

        if (digits.Length > 1)
        {
            // Paste or multi-character input distributes from index (or 0 if full code pasted)
            int start = digits.Length >= length ? 0 : index;
            for (int d = 0; d < digits.Length && start + d < length; d++)
            {
                buffer[start + d] = digits[d];
            }
            string pasted = Compact(buffer);
            Commit(pasted, length);
            int focusIdx = Math.Min(length - 1, start + digits.Length);
            _cellRefs[focusIdx].Current?.Focus();
            return;
        }

        int writeIdx = Math.Min(index, existingLen);
        buffer[writeIdx] = digits[0];
        string updated = Compact(buffer);
        Commit(updated, length);

        if (writeIdx + 1 < length)
        {
            _cellRefs[writeIdx + 1].Current?.Focus();
        }
    }

    private void HandleCellKeyDown(int index, KeyEvent e, string current, int length)
    {
        if (Disabled) return;

        switch (e.Key)
        {
            case "Backspace":
                if (index < current.Length)
                {
                    e.PreventDefault();
                    string next = current.Remove(index, 1);
                    Commit(next, length);
                    if (index > 0)
                    {
                        _cellRefs[index - 1].Current?.Focus();
                    }
                }
                else if (index > 0)
                {
                    e.PreventDefault();
                    if (index - 1 < current.Length)
                    {
                        string next = current.Remove(index - 1, 1);
                        Commit(next, length);
                    }
                    _cellRefs[index - 1].Current?.Focus();
                }
                break;

            case "ArrowLeft":
                if (index > 0)
                {
                    e.PreventDefault();
                    _cellRefs[index - 1].Current?.Focus();
                }
                break;

            case "ArrowRight":
                if (index + 1 < length)
                {
                    e.PreventDefault();
                    _cellRefs[index + 1].Current?.Focus();
                }
                break;
        }
    }

    private void Commit(string next, int length)
    {
        string sanitized = Sanitize(next, length);
        string prev = Sanitize(_value.Value, length);
        if (string.Equals(sanitized, prev, StringComparison.Ordinal))
        {
            return;
        }

        _value.Set(sanitized);
        if (sanitized.Length == length)
        {
            Haptics.Trigger(Invalid ? HapticKind.Error : HapticKind.Success);
            OnComplete?.Invoke(sanitized);
        }
        else
        {
            Haptics.Trigger(HapticKind.Selection);
        }
    }

    private void EnsureRefs(int length)
    {
        while (_cellRefs.Count < length)
        {
            _cellRefs.Add(new Ref<Element>());
        }
    }

    private static string ExtractDigits(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsAsciiDigit(text[i]))
            {
                sb.Append(text[i]);
            }
        }
        return sb.ToString();
    }

    private static string Sanitize(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return "";
        string digits = ExtractDigits(text);
        return digits.Length > maxLength ? digits.Substring(0, maxLength) : digits;
    }

    private static string Compact(char[] buffer)
    {
        var sb = new StringBuilder(buffer.Length);
        for (int i = 0; i < buffer.Length; i++)
        {
            if (buffer[i] != '\0')
            {
                sb.Append(buffer[i]);
            }
        }
        return sb.ToString();
    }
}
