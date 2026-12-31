using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Blocks;

/// <summary>Account owner participating in <see cref="CrmContacts"/> filters, menus, and avatars.</summary>
public sealed record CrmOwner(string Name, string? Avatar = null);

/// <summary>Pipeline deal attached to a <see cref="CrmContact"/> where <see cref="Stage"/> indexes <see cref="CrmContacts.Stages"/>.</summary>
public sealed record CrmDeal(string Id, string Name, decimal Amount, int Stage, string? CloseDate = null);

/// <summary>Timeline interaction or note recorded on a <see cref="CrmContact"/> (ordered newest first).</summary>
public sealed record CrmActivity(
    string Id,
    string Kind,
    string Title,
    string At,
    string? Body = null,
    string? Author = null,
    string? Date = null,
    string? Via = null);

/// <summary>Individual person record managed inside <see cref="CrmContacts"/>.</summary>
public sealed record CrmContact(
    string Id,
    string Name,
    string Role,
    string Company,
    string Email,
    string Phone,
    string Location,
    string Owner,
    string Tag,
    string LastContact,
    IReadOnlyList<CrmDeal> Deals,
    IReadOnlyList<CrmActivity> Activity,
    string? Avatar = null,
    string? LastContactAt = null,
    bool Starred = false,
    string? Brand = null,
    string? Domain = null,
    string? Source = null);

/// <summary>Follow-up task linked to a <see cref="CrmContact"/> shown in the Tasks page and sidebar Follow ups widget.</summary>
public sealed record CrmTask(string Id, string Title, string ContactId, string Due, bool Done = false);

internal sealed record CrmColumnDef(
    string Id,
    string Label,
    string? SortKey,
    int DefaultWidth,
    int MinWidth,
    int MaxWidth,
    bool AlwaysVisible = false);

internal sealed record CrmCompanySummary(
    string Name,
    string? Brand,
    string? Domain,
    IReadOnlyList<CrmContact> Members,
    decimal PipelineTotal,
    decimal WonTotal,
    int DealCount,
    IReadOnlyList<string> Owners);

internal sealed record CrmDealRow(
    CrmContact Contact,
    CrmDeal Deal,
    int DealIndex);

internal static class CrmFormatting
{
    public const int ColdThresholdDays = 14;

    private static readonly string[] s_months =
    [
        "Jan", "Feb", "Mar", "Apr", "May", "Jun",
        "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
    ];

    public static bool TryParseIsoDay(string? iso, out DateOnly date)
    {
        if (!string.IsNullOrWhiteSpace(iso) &&
            DateOnly.TryParseExact(iso.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return true;
        }
        date = default;
        return false;
    }

    public static int DaysSince(string? isoDate, string todayIso)
    {
        if (!TryParseIsoDay(isoDate, out var d) || !TryParseIsoDay(todayIso, out var today))
        {
            return -1;
        }
        return today.DayNumber - d.DayNumber;
    }

    public static bool IsGoingCold(CrmContact contact, string todayIso)
    {
        int days = DaysSince(contact.LastContactAt, todayIso);
        return days >= ColdThresholdDays;
    }

    public static bool IsTaskOverdue(CrmTask task, string todayIso)
    {
        if (task.Done) return false;
        if (!TryParseIsoDay(task.Due, out var due) || !TryParseIsoDay(todayIso, out var today))
        {
            return false;
        }
        return due.DayNumber < today.DayNumber;
    }

    public static bool IsTaskDueToday(CrmTask task, string todayIso)
    {
        if (task.Done) return false;
        if (!TryParseIsoDay(task.Due, out var due) || !TryParseIsoDay(todayIso, out var today))
        {
            return false;
        }
        return due.DayNumber == today.DayNumber;
    }

    public static string FormatRelativeDay(string? isoDate, string todayIso, string fallback)
    {
        if (!TryParseIsoDay(isoDate, out var d) || !TryParseIsoDay(todayIso, out var today))
        {
            return string.IsNullOrEmpty(fallback) ? "—" : fallback;
        }

        int diff = today.DayNumber - d.DayNumber;
        if (diff == 0) return "Today";
        if (diff == 1) return "Yesterday";
        if (diff > 1 && diff < 7) return diff.ToString(CultureInfo.InvariantCulture) + "d ago";
        if (diff >= 7 && diff < 30)
        {
            int weeks = diff / 7;
            return weeks == 1 ? "1w ago" : weeks.ToString(CultureInfo.InvariantCulture) + "w ago";
        }
        if (diff < 0)
        {
            int ahead = -diff;
            if (ahead == 1) return "Tomorrow";
            if (ahead < 7) return "In " + ahead.ToString(CultureInfo.InvariantCulture) + "d";
        }

        string mon = s_months[d.Month - 1];
        return d.Year == today.Year
            ? mon + " " + d.Day.ToString(CultureInfo.InvariantCulture)
            : mon + " " + d.Day.ToString(CultureInfo.InvariantCulture) + ", " + d.Year.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatTimelineGroupHeading(string? isoDate, string todayIso)
    {
        if (!TryParseIsoDay(isoDate, out var d) || !TryParseIsoDay(todayIso, out var today))
        {
            return "Earlier";
        }
        int diff = today.DayNumber - d.DayNumber;
        if (diff == 0) return "Today";
        if (diff == 1) return "Yesterday";
        string mon = s_months[d.Month - 1];
        return d.Year == today.Year
            ? mon + " " + d.Day.ToString(CultureInfo.InvariantCulture)
            : mon + " " + d.Day.ToString(CultureInfo.InvariantCulture) + ", " + d.Year.ToString(CultureInfo.InvariantCulture);
    }

    public static string FormatDueLabel(string? dueIso, string todayIso)
    {
        if (!TryParseIsoDay(dueIso, out var d) || !TryParseIsoDay(todayIso, out var today))
        {
            return dueIso ?? "";
        }
        int diff = d.DayNumber - today.DayNumber;
        if (diff == 0) return "Today";
        if (diff == 1) return "Tomorrow";
        if (diff == -1) return "1d overdue";
        if (diff < -1) return (-diff).ToString(CultureInfo.InvariantCulture) + "d overdue";
        return s_months[d.Month - 1] + " " + d.Day.ToString(CultureInfo.InvariantCulture);
    }

    public static string CurrencySymbol(string? currency)
    {
        if (string.IsNullOrWhiteSpace(currency)) return "$";
        return currency.Trim().ToUpperInvariant() switch
        {
            "USD" => "$",
            "EUR" => "€",
            "GBP" => "£",
            "JPY" => "¥",
            "CNY" => "¥",
            "CAD" => "CA$",
            "AUD" => "A$",
            "CHF" => "CHF ",
            _ => currency.Trim().ToUpperInvariant() + " ",
        };
    }

    public static CultureInfo ResolveCulture(string? locale)
    {
        // Avoid a failed culture lookup for every amount on invariant runtimes.
        if (string.IsNullOrWhiteSpace(locale) || string.Equals(locale, "en-US", StringComparison.OrdinalIgnoreCase))
            return ArcCulture.EnUs;
        var culture = ArcCulture.Get(locale);
        return culture == CultureInfo.InvariantCulture ? ArcCulture.EnUs : culture;
    }

    public static string FormatMoney(decimal amount, string? currency, string? locale)
    {
        var culture = ResolveCulture(locale);
        string sym = CurrencySymbol(currency);
        string sign = amount < 0m ? "-" : "";
        return sign + sym + Math.Abs(amount).ToString("N0", culture);
    }

    public static decimal ContactPipelineTotal(CrmContact contact)
    {
        decimal sum = 0m;
        var deals = contact.Deals;
        for (int i = 0; i < deals.Count; i++)
        {
            sum += deals[i].Amount;
        }
        return sum;
    }

    public static decimal ContactWonTotal(CrmContact contact, int wonStageIndex)
    {
        decimal sum = 0m;
        var deals = contact.Deals;
        for (int i = 0; i < deals.Count; i++)
        {
            if (deals[i].Stage >= wonStageIndex)
            {
                sum += deals[i].Amount;
            }
        }
        return sum;
    }

    public static string DisplayCompany(string? company)
        => string.IsNullOrWhiteSpace(company) ? "Not added" : company.Trim();

    public static string BuildCsv(IReadOnlyList<CrmContact> contacts)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Name,Role,Company,Email,Phone,Location,Owner,Status,Last Contact,Pipeline");
        for (int i = 0; i < contacts.Count; i++)
        {
            var c = contacts[i];
            AppendCsvCell(sb, c.Name);
            sb.Append(',');
            AppendCsvCell(sb, c.Role);
            sb.Append(',');
            AppendCsvCell(sb, DisplayCompany(c.Company));
            sb.Append(',');
            AppendCsvCell(sb, c.Email);
            sb.Append(',');
            AppendCsvCell(sb, c.Phone);
            sb.Append(',');
            AppendCsvCell(sb, c.Location);
            sb.Append(',');
            AppendCsvCell(sb, c.Owner);
            sb.Append(',');
            AppendCsvCell(sb, c.Tag);
            sb.Append(',');
            AppendCsvCell(sb, c.LastContactAt ?? c.LastContact);
            sb.Append(',');
            sb.Append(ContactPipelineTotal(c).ToString("0.##", CultureInfo.InvariantCulture));
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static void AppendCsvCell(StringBuilder sb, string? value)
    {
        string v = value ?? "";
        bool needsQuote = v.IndexOfAny([',', '"', '\n', '\r']) >= 0;
        if (!needsQuote)
        {
            sb.Append(v);
            return;
        }
        sb.Append('"');
        sb.Append(v.Replace("\"", "\"\"", StringComparison.Ordinal));
        sb.Append('"');
    }
}
