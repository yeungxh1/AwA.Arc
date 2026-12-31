using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Simulation preset for <see cref="SmartFormFill"/> when no external extractor is wired:
/// supplies the samples behind Try sample (each with known extracted values and source substrings),
/// optional custom fields, and the model name shown beside the paste well.
/// Ported 1:1 from official <c>TKCode.Arc.SmartFormFillSimulation</c>.
/// </summary>
public sealed class SmartFormFillSimulation
{
    internal bool ContactExample { get; private init; }

    /// <summary>The texts behind Try sample / sample pills, cycled in order.</summary>
    public IReadOnlyList<SmartFormFillSample>? Samples { get; set; }

    /// <summary>The model named beside the paste area when <see cref="SmartFormFill.ModelName"/> is unset.</summary>
    public string? ModelName { get; set; }

    /// <summary>Short plain-text example to display in the empty editor.</summary>
    public string? Example { get; set; }

    /// <summary>Optional field schema override for this simulation preset.</summary>
    public IReadOnlyList<SmartFormFillField>? Fields { get; set; }

    /// <summary>Optional card title for this preset.</summary>
    public string? Title { get; set; }

    /// <summary>Optional card description for this preset.</summary>
    public string? Description { get; set; }

    /// <summary>Optional primary action label for this preset.</summary>
    public string? SubmitLabel { get; set; }

    private static readonly SmartFormFillField[] s_defaultFields = SmartFormFillField.ContactFields();
    private static readonly SmartFormFillField[] s_invoiceFields = SmartFormFillField.InvoiceFields();
    private static readonly SmartFormFillSample[] s_defaultSamples =
    [
        new("sig", "Email signature",
            "Thanks again for the walkthrough on Tuesday. Redlines coming by Friday.\n\nMaya Okafor\nHead of Partnerships, Stripe\nm +1 (415) 555-0142 · o +1 (415) 555-0100\nmaya.okafor@stripe.com\n354 Oyster Pt Blvd, S. San Francisco 94080",
            new SmartFormFillResult
            {
                ["name"] = new("Maya Okafor", .99),
                ["title"] = new("Head of Partnerships", .97),
                ["company"] = new("Stripe", .98),
                ["email"] = new("maya.okafor@stripe.com", .99),
                ["phone"] = new("+1 (415) 555-0142", .72, "Two numbers found, picked the mobile one"),
                ["address"] = new("354 Oyster Point Blvd, South San Francisco, CA 94080", .68,
                    "Expanded abbreviations and added the state", "354 Oyster Pt Blvd, S. San Francisco 94080"),
            }),
        new("note", "Forwarded note",
            "fwd from Jonas: met Priya Raman at Config last week,\nshe runs design eng at linear. priya@linear.app\ncell is 628 555 0199, wants a follow up call\noffice near 1 Letterman Dr SF? not 100% sure",
            new SmartFormFillResult
            {
                ["name"] = new("Priya Raman", .96),
                ["title"] = new("Design Engineering Lead", .66, "Paraphrased from “runs design eng”", "runs design eng"),
                ["company"] = new("Linear", .94, Source: "linear"),
                ["email"] = new("priya@linear.app", .99),
                ["phone"] = new("+1 (628) 555-0199", .90, Source: "628 555 0199"),
                ["address"] = new("1 Letterman Drive, San Francisco, CA 94129", .48,
                    "The note itself says it is not sure", "1 Letterman Dr SF"),
            }),
    ];
    private static readonly SmartFormFillSample[] s_invoiceSamples =
    [
        new(
            "inv-q4",
            "Cloud invoice email",
            "Invoice INV-2026-4819 from Meridian Compute Inc.\nTotal due: $4,280.00 (Net 30)\nBilling desk: billing@meridiancompute.io | +1 (206) 555-0142\nRemit to: 1201 Third Ave, Suite 1400, Seattle, WA",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["vendor"] = new("Meridian Compute Inc.", 0.98, Note: null, Source: "Meridian Compute Inc."),
                ["invoice"] = new("INV-2026-4819", 0.99, Note: null, Source: "INV-2026-4819"),
                ["amount"] = new("$4,280.00", 0.96, Note: null, Source: "$4,280.00"),
                ["email"] = new("billing@meridiancompute.io", 0.99, Note: null, Source: "billing@meridiancompute.io"),
                ["phone"] = new("+1 (206) 555-0142", 0.92, Note: null, Source: "+1 (206) 555-0142"),
                ["address"] = new("1201 Third Ave, Suite 1400, Seattle, WA", 0.74, Note: "Verify ZIP code before wire transfer.", Source: "1201 Third Ave, Suite 1400, Seattle, WA"),
            }),
        new(
            "inv-design",
            "Studio retainer",
            "From: Atelier Nord Studio (ar@ateliernord.co)\nRef #AN-902 · Q2 Design Systems Retainer · $8,500\nCall +44 20 7946 0821 · 44 Clerkenwell Rd, London",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["vendor"] = new("Atelier Nord Studio", 0.97, Note: null, Source: "Atelier Nord Studio"),
                ["invoice"] = new("AN-902", 0.95, Note: null, Source: "AN-902"),
                ["amount"] = new("$8,500", 0.73, Note: "Currency symbol inferred; confirm GBP vs USD.", Source: "$8,500"),
                ["email"] = new("ar@ateliernord.co", 0.99, Note: null, Source: "ar@ateliernord.co"),
                ["phone"] = new("+44 20 7946 0821", 0.91, Note: null, Source: "+44 20 7946 0821"),
                ["address"] = new("44 Clerkenwell Rd, London", 0.71, Note: "Missing UK postcode.", Source: "44 Clerkenwell Rd, London"),
            }),
    ];

    /// <summary>
    /// The two contact examples shown in the gallery, with source ranges and review notes.
    /// </summary>
    public static SmartFormFillSimulation CreateDefault() => new()
    {
        ContactExample = true,
        ModelName = "Claude Haiku 5.5",
        Example = "Maya Okafor\nHead of Partnerships, Stripe\nmaya.okafor@stripe.com",
        Title = "New contact",
        Description = "Paste contact details or try a sample.",
        SubmitLabel = "Save contact",
        Fields = s_defaultFields,
        Samples = s_defaultSamples,
    };

    /// <summary>Built-in invoice/vendor billing extraction simulation.</summary>
    public static SmartFormFillSimulation CreateInvoice() => new()
    {
        ModelName = "Claude Sonnet 4",
        Title = "New invoice",
        Description = "Paste a vendor invoice email or remittance block to populate billing fields.",
        SubmitLabel = "Approve invoice",
        Fields = s_invoiceFields,
        Samples = s_invoiceSamples,
    };

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is not SmartFormFillSimulation other) return false;
        if (ContactExample != other.ContactExample
            || !string.Equals(ModelName, other.ModelName, StringComparison.Ordinal)
            || !string.Equals(Example, other.Example, StringComparison.Ordinal)
            || !string.Equals(Title, other.Title, StringComparison.Ordinal)
            || !string.Equals(Description, other.Description, StringComparison.Ordinal)
            || !string.Equals(SubmitLabel, other.SubmitLabel, StringComparison.Ordinal))
        {
            return false;
        }
        if (!ListEquals(Fields, other.Fields)) return false;
        if (!SamplesEquals(Samples, other.Samples)) return false;
        return true;
    }

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(ContactExample);
        h.Add(ModelName, StringComparer.Ordinal);
        h.Add(Example, StringComparer.Ordinal);
        h.Add(Title, StringComparer.Ordinal);
        h.Add(Description, StringComparer.Ordinal);
        h.Add(SubmitLabel, StringComparer.Ordinal);
        h.Add(Fields?.Count ?? 0);
        h.Add(Samples?.Count ?? 0);
        return h.ToHashCode();
    }

    private static bool ListEquals<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(a[i], b[i])) return false;
        }
        return true;
    }

    private static bool SamplesEquals(IReadOnlyList<SmartFormFillSample>? a, IReadOnlyList<SmartFormFillSample>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            var sa = a[i];
            var sb = b[i];
            if (ReferenceEquals(sa, sb)) continue;
            if (sa is null || sb is null) return false;
            if (!string.Equals(sa.Id, sb.Id, StringComparison.Ordinal)
                || !string.Equals(sa.Label, sb.Label, StringComparison.Ordinal)
                || !string.Equals(sa.Text, sb.Text, StringComparison.Ordinal))
            {
                return false;
            }
            if (!ReferenceEquals(sa.Extracted, sb.Extracted))
            {
                if (sa.Extracted is null || sb.Extracted is null || sa.Extracted.Count != sb.Extracted.Count) return false;
                foreach (var kv in sa.Extracted)
                {
                    if (!sb.Extracted.TryGetValue(kv.Key, out var ov) || !Equals(kv.Value, ov)) return false;
                }
            }
        }
        return true;
    }

    /// <summary>Original sample set retained for callers that do not specify a simulation.</summary>
    public static SmartFormFillSample[] DefaultContactSamples() => CreateContactSamples();

    private static SmartFormFillSample[] CreateContactSamples() =>
    [
        new(
            "sig",
            "Email signature",
            "Jordan Alvarez — Staff Product Engineer at Northwind Labs\njordan.alvarez@northwind.io | +1 (415) 555-0194\n548 Market St, San Francisco, CA",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["name"] = new("Jordan Alvarez", 0.99, Note: null, Source: "Jordan Alvarez"),
                ["title"] = new("Staff Product Engineer", 0.96, Note: null, Source: "Staff Product Engineer"),
                ["company"] = new("Northwind Labs", 0.98, Note: null, Source: "Northwind Labs"),
                ["email"] = new("jordan.alvarez@northwind.io", 0.99, Note: null, Source: "jordan.alvarez@northwind.io"),
                ["phone"] = new("+1 (415) 555-0194", 0.94, Note: null, Source: "+1 (415) 555-0194"),
                ["address"] = new("548 Market St, San Francisco, CA", 0.72, Note: "Verify suite or postal code", Source: "548 Market St, San Francisco, CA"),
            }),
        new(
            "note",
            "CRM handoff note",
            "Intro from Hana Sato, VP of Operations @ Kestrel Cloud. Best email: hana@kestrel.cloud, direct line 212-555-0138, NYC office (350 Hudson St).",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["name"] = new("Hana Sato", 0.98, Note: null, Source: "Hana Sato"),
                ["title"] = new("VP of Operations", 0.95, Note: null, Source: "VP of Operations"),
                ["company"] = new("Kestrel Cloud", 0.97, Note: null, Source: "Kestrel Cloud"),
                ["email"] = new("hana@kestrel.cloud", 0.99, Note: null, Source: "hana@kestrel.cloud"),
                ["phone"] = new("+1 (212) 555-0138", 0.88, Note: null, Source: "212-555-0138"),
                ["address"] = new("350 Hudson St, New York, NY", 0.68, Note: "Inferred state from NYC", Source: "350 Hudson St"),
            }),
        new(
            "fwd",
            "Forwarded intro",
            "Met Tomas Lindholm (Head of Infrastructure, Fjord Systems) after the keynote.\nReach him on tomas.lindholm@fjordsystems.io or +46 8 555 0190.\nHQ: Vasagatan 16, Stockholm",
            new Dictionary<string, SmartFormFillValue>(StringComparer.Ordinal)
            {
                ["name"] = new("Tomas Lindholm", 0.98, Note: null, Source: "Tomas Lindholm"),
                ["title"] = new("Head of Infrastructure", 0.94, Note: null, Source: "Head of Infrastructure"),
                ["company"] = new("Fjord Systems", 0.97, Note: null, Source: "Fjord Systems"),
                ["email"] = new("tomas.lindholm@fjordsystems.io", 0.99, Note: null, Source: "tomas.lindholm@fjordsystems.io"),
                ["phone"] = new("+46 8 555 0190", 0.91, Note: null, Source: "+46 8 555 0190"),
                ["address"] = new("Vasagatan 16, Stockholm", 0.74, Note: "Verify country and postal code", Source: "Vasagatan 16, Stockholm"),
            }),
    ];
}
