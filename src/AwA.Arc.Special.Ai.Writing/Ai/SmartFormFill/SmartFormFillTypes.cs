using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Semantic kind of a field inside <see cref="SmartFormFill"/>.</summary>
public enum SmartFormFillFieldKind
{
    /// <summary>Plain text (a name, a job title, an address).</summary>
    Text,

    /// <summary>An email address.</summary>
    Email,

    /// <summary>A phone number.</summary>
    Phone,

    /// <summary>A web address.</summary>
    Url,

    /// <summary>A company name, with its logo (or a monogram) at the start of the input.</summary>
    Company,
}

/// <summary>How much of a form row a <see cref="SmartFormFillField"/> takes.</summary>
public enum SmartFormFillSpan
{
    /// <summary>Half the row; two half fields share a row. Under 440 px every field takes the full row.</summary>
    Half,

    /// <summary>The full row.</summary>
    Full,
}

/// <summary>Execution phase of <see cref="SmartFormFill"/> (1:1 with official <c>TKCode.Arc.SmartFormFillPhase</c>).</summary>
public enum SmartFormFillPhase
{
    /// <summary>Waiting for text; the form can be typed in.</summary>
    Idle,

    /// <summary>The pasted text is being read; Stop or Escape cancels and nothing changes.</summary>
    Reading,

    /// <summary>The read values are flowing into the fields one by one.</summary>
    Filling,

    /// <summary>A read has filled the form; low-confidence fields may ask for review and Undo can restore the old values.</summary>
    Filled,

    /// <summary>The form is being saved.</summary>
    Saving,

    /// <summary>The form was saved.</summary>
    Saved,

    /// <summary>A read or a save failed; the status says which.</summary>
    Failed,
}

/// <summary>Visual/review state of an individual field inside <see cref="SmartFormFill"/>.</summary>
public enum SmartFormFillFieldState
{
    /// <summary>Typed or empty: no confidence badge.</summary>
    Manual,

    /// <summary>Filled with a confident value: a success dot and the percentage.</summary>
    Filled,

    /// <summary>Filled with a guess below <see cref="SmartFormFill.ReviewThreshold"/>: warning dot, "Review", warning ring, note, and check button.</summary>
    Review,

    /// <summary>A guess the user confirmed: a success dot and "Checked".</summary>
    Checked,

    /// <summary>A filled value the user edited: a muted dot and "Edited".</summary>
    Edited,
}

/// <summary>Responsive container layout of <see cref="SmartFormFill"/> matching official container query breakpoints.</summary>
public enum SmartFormFillLayout
{
    /// <summary>Content width &gt;= 720 px: paste well left (5*), form grid right (7*).</summary>
    SideBySide,

    /// <summary>440 px &lt;= content width &lt; 720 px: paste well stacked on top of 2-column form grid.</summary>
    Stacked,

    /// <summary>Content width &lt; 440 px: paste well stacked on top of 1-column form grid, footer stacked.</summary>
    SingleColumn,
}

/// <summary>Steps of the <see cref="SmartFormFill"/> autoplay loop.</summary>
internal enum SmartFormFillAutoplayStep
{
    Paste,
    PreviewReview,
    Review,
    Undo,
    Clear,
}

/// <summary>Field schema entry for <see cref="SmartFormFill"/>.</summary>
public sealed record SmartFormFillField(
    string Id,
    string Label,
    SmartFormFillFieldKind Kind = SmartFormFillFieldKind.Text,
    string? Placeholder = null,
    bool FullSpan = false)
{
    /// <summary>Span of this field in the 2-column form grid.</summary>
    public SmartFormFillSpan Span => FullSpan ? SmartFormFillSpan.Full : SmartFormFillSpan.Half;

    /// <summary>
    /// The default contact form shown when <see cref="SmartFormFill.Fields"/> is null or empty:
    /// name, job title, company, email, phone, and address.
    /// </summary>
    public static SmartFormFillField[] ContactFields() =>
    [
        new("name", "Full name", SmartFormFillFieldKind.Text, "Ada Lovelace"),
        new("title", "Job title", SmartFormFillFieldKind.Text, "Head of partnerships"),
        new("company", "Company", SmartFormFillFieldKind.Company, "Company name", FullSpan: true),
        new("email", "Email", SmartFormFillFieldKind.Email, "name@company.com"),
        new("phone", "Phone", SmartFormFillFieldKind.Phone, "+1 (555) 000-0000"),
        new("address", "Address", SmartFormFillFieldKind.Text, "Street, city, region, postcode", FullSpan: true),
    ];

    /// <summary>Invoice/billing extraction field set for demos and business forms.</summary>
    public static SmartFormFillField[] InvoiceFields() =>
    [
        new("vendor", "Vendor", SmartFormFillFieldKind.Company, "Vendor name", FullSpan: true),
        new("invoice", "Invoice #", SmartFormFillFieldKind.Text, "INV-0000"),
        new("amount", "Amount due", SmartFormFillFieldKind.Text, "$0.00"),
        new("email", "Billing email", SmartFormFillFieldKind.Email, "billing@vendor.com"),
        new("phone", "Support phone", SmartFormFillFieldKind.Phone, "+1 (555) 000-0000"),
        new("address", "Remit address", SmartFormFillFieldKind.Text, "Street, city, region, postcode", FullSpan: true),
    ];
}

/// <summary>
/// Extracted field value with confidence score, optional review note, and optional source substring
/// that highlights in the pasted text view.
/// </summary>
public sealed record SmartFormFillValue(
    string Value,
    double Confidence,
    string? Note = null,
    string? Source = null)
{
    /// <summary>Clamped confidence in [0, 1].</summary>
    public double ClampedConfidence => Math.Clamp(double.IsNaN(Confidence) ? 0.0 : Confidence, 0.0, 1.0);
}

/// <summary>
/// Result of one extraction pass: a <see cref="SmartFormFillValue"/> per field id.
/// Fields omitted from the result keep their existing values.
/// </summary>
public sealed class SmartFormFillResult : Dictionary<string, SmartFormFillValue>
{
    public SmartFormFillResult()
        : base(StringComparer.Ordinal)
    {
    }

    public SmartFormFillResult(IReadOnlyDictionary<string, SmartFormFillValue> source)
        : base(source.Count, StringComparer.Ordinal)
    {
        foreach (var kv in source)
        {
            this[kv.Key] = kv.Value;
        }
    }
}

/// <summary>Preset unstructured text snippet users can load into <see cref="SmartFormFill"/>.</summary>
public sealed record SmartFormFillSample(
    string Id,
    string Label,
    string Text,
    IReadOnlyDictionary<string, SmartFormFillValue>? Extracted = null)
{
    /// <summary>Convenience constructor matching official <c>TKCode.Arc.SmartFormFillSample(label, text)</c>.</summary>
    public SmartFormFillSample(string label, string text, SmartFormFillResult? result = null)
        : this(SlugOf(label), label, text, result)
    {
    }

    /// <summary>Known extraction result for simulated reads (null falls back to <see cref="SmartFormFillReader.Parse"/>).</summary>
    public IReadOnlyDictionary<string, SmartFormFillValue>? Result => Extracted;

    private static string SlugOf(string label)
    {
        if (string.IsNullOrWhiteSpace(label)) return "sample";
        var sb = new StringBuilder(label.Length);
        bool dash = false;
        for (int i = 0; i < label.Length; i++)
        {
            char c = label[i];
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
                dash = false;
            }
            else if (!dash && sb.Length > 0)
            {
                sb.Append('-');
                dash = true;
            }
        }
        return sb.Length > 0 ? sb.ToString().TrimEnd('-') : "sample";
    }
}
