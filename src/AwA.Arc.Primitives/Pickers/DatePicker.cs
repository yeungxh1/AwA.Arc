using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Arc date field trigger paired with a <see cref="PopoverPrimitive"/> hosting an interactive <see cref="Calendar"/>.</summary>
public sealed partial class DatePicker : Component
{
    private ControllableState<DateOnly?> _selected => field ??= new();
    private State<bool> _open => field ??= new(false);
    private DateOnly? _selectedDate;
    private bool _selectedDateExplicit;

    /// <summary>Controlled selected date. Leave unset for uncontrolled mode; assign <c>null</c> explicitly to stay controlled with no selection.</summary>
    public DateOnly? SelectedDate
    {
        get => _selectedDate;
        set
        {
            _selectedDateExplicit = true;
            _selectedDate = value;
        }
    }

    /// <summary>Initial selected date when uncontrolled.</summary>
    public DateOnly? DefaultDate { get; set; }

    /// <summary>Callback invoked when the user chooses a date.</summary>
    public Action<DateOnly>? SelectedDateChanged { get; set; }

    /// <summary>Optional callback supplying holiday or schedule metadata forwarded to the popover <see cref="Calendar"/>. Leave <c>null</c> for standard rendering.</summary>
    public Func<DateOnly, CalendarHolidayInfo?>? HolidayProvider { get; set; }

    /// <summary>Placeholder text displayed when no date is selected (default <c>"Pick a date"</c>).</summary>
    public string Placeholder { get; set; } = "Pick a date";

    /// <summary>Date format string used to display the selected date (default <c>"yyyy-MM-dd"</c>).</summary>
    public string Format { get; set; } = "yyyy-MM-dd";

    /// <summary>Trigger field height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>When true, disables interaction and prevents opening the calendar popover.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger button.</summary>
    public string? Class { get; set; }

    protected override bool PropsEqual(Component other)
    {
        if (other is not DatePicker o) return false;
        return _selectedDateExplicit == o._selectedDateExplicit
            && _selectedDate == o._selectedDate
            && DefaultDate == o.DefaultDate
            && Equals(SelectedDateChanged, o.SelectedDateChanged)
            && Equals(HolidayProvider, o.HolidayProvider)
            && string.Equals(Placeholder, o.Placeholder, StringComparison.Ordinal)
            && string.Equals(Format, o.Format, StringComparison.Ordinal)
            && Size == o.Size
            && Disabled == o.Disabled
            && string.Equals(Class, o.Class, StringComparison.Ordinal);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (DatePicker)other;
        _selectedDateExplicit = o._selectedDateExplicit;
        _selectedDate = o._selectedDate;
        DefaultDate = o.DefaultDate;
        SelectedDateChanged = o.SelectedDateChanged;
        HolidayProvider = o.HolidayProvider;
        Placeholder = o.Placeholder;
        Format = o.Format;
        Size = o.Size;
        Disabled = o.Disabled;
        Class = o.Class;
    }

    protected override Node Build()
    {
        bool isControlled = _selectedDateExplicit || _selectedDate.HasValue;
        var selected = _selected.Sync(
            isControlled,
            _selectedDate,
            DefaultDate,
            next =>
            {
                if (next.HasValue)
                {
                    SelectedDateChanged?.Invoke(next.Value);
                }
            });

        bool isOpen = !Disabled && _open.Value;
        UseEffect(() =>
        {
            if (Disabled && _open.Peek())
            {
                _open.Value = false;
            }
            return null;
        }, Disabled);
        string displayText = selected.HasValue
            ? selected.Value.ToString(Format, CultureInfo.InvariantCulture)
            : Placeholder;

        var triggerAttrs = new AttributeDictionary
        {
            ["type"] = "button",
            ["data-slot"] = "arc-date-picker-trigger",
        };
        if (Disabled)
        {
            triggerAttrs["disabled"] = true;
        }

        string triggerClass = ArcParts.Cn(
            "inline-flex w-full min-w-0 items-center justify-between gap-2.5 rounded-control border border-border bg-surface text-left text-foreground shadow-resting transition-colors hover:border-border-strong outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50 disabled:pointer-events-none cursor-pointer",
            ArcParts.SizeInputHeightClass(Size),
            Class);

        var contentAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-popover-content",
        };

        return new PopoverPrimitive.Root
        {
            Open = isOpen,
            OnOpenChange = next =>
            {
                if (!Disabled)
                {
                    _open.Value = next;
                }
            },
            Children =
            [
                new PopoverPrimitive.Trigger
                {
                    Class = triggerClass,
                    Attributes = triggerAttrs,
                    Children =
                    [
                        new Div
                        {
                            Class = "flex min-w-0 items-center gap-2",
                            Children =
                            [
                                ArcParts.Glyph(ArcIcons.Calendar, "size-4 shrink-0 text-secondary pointer-events-none"),
                                new UIText(displayText)
                                {
                                    Class = ArcParts.Cn(
                                        "truncate tabular-nums",
                                        selected.HasValue ? "text-foreground" : "text-muted"),
                                },
                            ],
                        },
                        ArcParts.Glyph(ArcIcons.ChevronDown, "size-4 shrink-0 text-muted pointer-events-none"),
                    ],
                },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 6,
                            Class = "z-50 animate-arc-popup-in outline-none",
                            Attributes = contentAttrs,
                            Children =
                            [
                                new Calendar
                                {
                                    SelectedDate = selected,
                                    DisplayMonth = selected,
                                    HolidayProvider = HolidayProvider,
                                    SelectedDateChanged = picked =>
                                    {
                                        _selected.Set(picked);
                                        _open.Value = false;
                                    },
                                    Class = "shadow-floating",
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}
