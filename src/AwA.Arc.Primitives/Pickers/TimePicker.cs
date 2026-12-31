using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Clock display format for <see cref="TimePicker"/>.</summary>
public enum TimePickerClockFormat
{
    /// <summary>Uses the active culture's short time pattern.</summary>
    Auto,

    /// <summary>12-hour clock with AM/PM designators (e.g. "9:15 AM").</summary>
    TwelveHour,

    /// <summary>24-hour clock (e.g. "09:15").</summary>
    TwentyFourHour,
}

/// <summary>Smallest time unit editable in <see cref="TimePicker"/>.</summary>
public enum TimePickerPrecision
{
    Minute,
    Second,
}

/// <summary>Popup presentation style for <see cref="TimePicker"/>.</summary>
public enum TimePickerDropDownLayout
{
    /// <summary>Scrolling step list for Minute precision; multi-column selector for Second precision.</summary>
    Auto,

    /// <summary>Single scrolling list of times spaced by <see cref="TimePicker.MinuteStep"/>.</summary>
    List,

    /// <summary>Side-by-side columns for Hour, Minute, (Second), and (AM/PM).</summary>
    Columns,
}

/// <summary>
/// Arc time picker: formatted time trigger paired with a floating step-list or multi-column time selector popover.
/// Always emits 24-hour <see cref="TimeOnly"/> values while displaying 12-hour or 24-hour clock formatting.
/// </summary>
public sealed partial class TimePicker : Component
{
    private const string PopupClass =
        "z-50 min-w-[max(11rem,var(--aw-popper-anchor-width,0px))] overflow-hidden rounded-[20px] border border-border bg-surface-raised p-1.5 text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private ControllableState<TimeOnly?> _selected => field ??= new();
    private State<bool> _open => field ??= new(false);
    private ArcListHighlight _listHighlight => field ??= new();
    private Dictionary<string, ArcListHighlight> _columnHighlights => field ??= new(StringComparer.Ordinal);
    private int _buildCount;
    private TimeOnly? _selectedTime;
    private bool _selectedTimeExplicit;

    internal int BuildCount => _buildCount;

    /// <summary>Controlled selected time. Leave unset for uncontrolled mode; assign <c>null</c> explicitly to stay controlled with no selection.</summary>
    public TimeOnly? SelectedTime
    {
        get => _selectedTime;
        set
        {
            _selectedTimeExplicit = true;
            _selectedTime = value;
        }
    }

    /// <summary>Initial selected time when uncontrolled (defaults to <c>null</c> so empty inputs display <see cref="Placeholder"/>).</summary>
    public TimeOnly? DefaultTime { get; set; }

    /// <summary>Callback invoked when the selected time changes.</summary>
    public Action<TimeOnly>? SelectedTimeChanged { get; set; }

    /// <summary>Minutes between options in list mode or minute column (default 15).</summary>
    public int MinuteStep { get; set; } = 15;

    /// <summary>Seconds between options in the second column when <see cref="Precision"/> is Second (default 1).</summary>
    public int SecondStep { get; set; } = 1;

    /// <summary>Smallest editable precision (Minute or Second).</summary>
    public TimePickerPrecision Precision { get; set; } = TimePickerPrecision.Minute;

    /// <summary>Dropdown layout mode (Auto, List, or Columns).</summary>
    public TimePickerDropDownLayout DropDownLayout { get; set; } = TimePickerDropDownLayout.Auto;

    /// <summary>12-hour or 24-hour clock display format.</summary>
    public TimePickerClockFormat ClockFormat { get; set; } = TimePickerClockFormat.TwelveHour;

    /// <summary>Placeholder displayed when no time is chosen.</summary>
    public string Placeholder { get; set; } = "Select a time";

    /// <summary>Trigger height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the trigger button.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override bool PropsEqual(Component other)
    {
        if (other is not TimePicker o) return false;
        return _selectedTimeExplicit == o._selectedTimeExplicit
            && _selectedTime == o._selectedTime
            && DefaultTime == o.DefaultTime
            && Equals(SelectedTimeChanged, o.SelectedTimeChanged)
            && MinuteStep == o.MinuteStep
            && SecondStep == o.SecondStep
            && Precision == o.Precision
            && DropDownLayout == o.DropDownLayout
            && ClockFormat == o.ClockFormat
            && string.Equals(Placeholder, o.Placeholder, StringComparison.Ordinal)
            && Size == o.Size
            && Disabled == o.Disabled
            && string.Equals(Class, o.Class, StringComparison.Ordinal)
            && Equals(Rest, o.Rest);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (TimePicker)other;
        _selectedTimeExplicit = o._selectedTimeExplicit;
        _selectedTime = o._selectedTime;
        DefaultTime = o.DefaultTime;
        SelectedTimeChanged = o.SelectedTimeChanged;
        MinuteStep = o.MinuteStep;
        SecondStep = o.SecondStep;
        Precision = o.Precision;
        DropDownLayout = o.DropDownLayout;
        ClockFormat = o.ClockFormat;
        Placeholder = o.Placeholder;
        Size = o.Size;
        Disabled = o.Disabled;
        Class = o.Class;
        Rest = o.Rest;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool isControlled = _selectedTimeExplicit || _selectedTime.HasValue;
        var selected = _selected.Sync(
            isControlled,
            _selectedTime,
            DefaultTime,
            next =>
            {
                if (next.HasValue)
                {
                    SelectedTimeChanged?.Invoke(next.Value);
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
        bool is24Hour = Resolve24Hour(ClockFormat);
        bool includeSeconds = Precision == TimePickerPrecision.Second;
        bool useColumns = DropDownLayout == TimePickerDropDownLayout.Columns ||
                          (DropDownLayout == TimePickerDropDownLayout.Auto && includeSeconds);

        string displayText = selected.HasValue
            ? FormatTime(selected.Value, is24Hour, includeSeconds)
            : Placeholder;

        var triggerAttrs = new AttributeDictionary(Rest);
        triggerAttrs["type"] = "button";
        triggerAttrs["data-slot"] = "arc-time-picker-trigger";
        triggerAttrs["data-state"] = isOpen ? "open" : "closed";
        if (Disabled) triggerAttrs["disabled"] = true;

        string triggerClass = ArcParts.Cn(
            "inline-flex w-full min-w-[168px] items-center justify-between gap-2.5 rounded-control border border-border bg-surface text-left text-foreground shadow-resting transition-colors " +
            "hover:border-border-strong outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-50 disabled:pointer-events-none cursor-pointer",
            ArcParts.SizeInputHeightClass(Size),
            Class);

        var contentAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-time-picker-content",
        };

        Node? body = isOpen
            ? (useColumns
                ? BuildColumnsView(selected ?? new TimeOnly(9, 0), is24Hour, includeSeconds)
                : BuildListView(selected, is24Hour))
            : null;

        return new PopoverPrimitive.Root
        {
            Open = isOpen,
            OnOpenChange = next =>
            {
                if (!Disabled)
                {
                    _open.Value = next;
                    if (!next)
                    {
                        _listHighlight.Reset();
                        foreach (var hl in _columnHighlights.Values) hl.Reset();
                    }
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
                                ArcParts.Glyph(ArcIcons.Clock, "size-4 shrink-0 text-secondary pointer-events-none"),
                                new UIText(displayText)
                                {
                                    Class = ArcParts.Cn(
                                        "truncate tabular-nums",
                                        selected.HasValue ? "text-foreground" : "text-muted"),
                                },
                            ],
                        },
                        ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-4 shrink-0 text-muted arc-chevron pointer-events-none", isOpen ? "rotate-180 text-foreground" : null)),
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
                            Class = PopupClass,
                            Attributes = contentAttrs,
                            Children = body is not null ? [body] : [],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildListView(TimeOnly? selected, bool is24Hour)
    {
        int step = Math.Clamp(MinuteStep, 1, 720);
        var list = new Div
        {
            Ref = _listHighlight.ContainerRef,
            Role = Role.ListBox,
            Class = "relative isolate flex max-h-[250px] flex-col gap-0.5 overflow-y-auto overscroll-contain",
            OnPointerLeave = _ => _listHighlight.Hide(),
        };
        list.Attributes["data-slot"] = "arc-time-picker-list";
        list.Children.Add(_listHighlight.BuildGlider("rounded-[12px]"));

        for (int totalMinutes = 0; totalMinutes < 24 * 60; totalMinutes += step)
        {
            var option = new TimeOnly(totalMinutes / 60, totalMinutes % 60);
            bool isSelected = selected.HasValue && selected.Value.Hour == option.Hour && selected.Value.Minute == option.Minute;
            string label = FormatTime(option, is24Hour, includeSeconds: false);

            var captured = option;
            var itemRef = new Ref<Element>();
            var item = new UIButton
            {
                Key = totalMinutes.ToString(CultureInfo.InvariantCulture),
                Ref = itemRef,
                Role = Role.Option,
                Class = ArcParts.Cn(
                    "relative z-10 flex w-full min-h-[34px] items-center justify-between gap-2 rounded-[12px] px-3 py-1.5 text-left text-sm tabular-nums transition-colors outline-none select-none cursor-pointer",
                    isSelected
                        ? "bg-accent-subtle font-medium text-accent"
                        : "text-foreground"),
                OnPointerEnter = _ => _listHighlight.MoveTo(itemRef.Current, isScrollable: true),
                OnFocusIn = _ => _listHighlight.MoveTo(itemRef.Current, isScrollable: true),
                OnClick = _ =>
                {
                    _selected.Set(captured);
                    _open.Value = false;
                },
                Children = isSelected
                    ? [new UIText(label), ArcParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent pointer-events-none")]
                    : [new UIText(label)],
            };
            item.Attributes["type"] = "button";
            item.Attributes["data-slot"] = "arc-time-picker-option";
            item.Attributes["aria-selected"] = isSelected ? "true" : "false";
            list.Children.Add(item);
        }

        return list;
    }

    private Node BuildColumnsView(TimeOnly current, bool is24Hour, bool includeSeconds)
    {
        int minuteStep = Math.Clamp(MinuteStep, 1, 30);
        int secondStep = Math.Clamp(SecondStep, 1, 30);
        bool isPm = current.Hour >= 12;

        var columns = new NodeList();

        // Hours column
        var hourItems = new List<(string Label, int Value, bool Selected)>();
        if (is24Hour)
        {
            for (int h = 0; h < 24; h++)
            {
                hourItems.Add((h.ToString("00", CultureInfo.InvariantCulture), h, current.Hour == h));
            }
        }
        else
        {
            int cur12 = current.Hour % 12;
            if (cur12 == 0) cur12 = 12;
            for (int h = 1; h <= 12; h++)
            {
                hourItems.Add((h.ToString("00", CultureInfo.InvariantCulture), h, cur12 == h));
            }
        }
        columns.Add(BuildColumn("Hr", "hour", hourItems, val =>
        {
            int nextHour = is24Hour ? val : (val % 12) + (isPm ? 12 : 0);
            _selected.Set(new TimeOnly(nextHour, current.Minute, includeSeconds ? current.Second : 0));
        }));

        // Minutes column
        var minItems = new List<(string Label, int Value, bool Selected)>();
        for (int m = 0; m < 60; m += minuteStep)
        {
            minItems.Add((m.ToString("00", CultureInfo.InvariantCulture), m, current.Minute == m));
        }
        columns.Add(BuildColumn("Min", "minute", minItems, val =>
        {
            _selected.Set(new TimeOnly(current.Hour, val, includeSeconds ? current.Second : 0));
        }));

        // Seconds column
        if (includeSeconds)
        {
            var secItems = new List<(string Label, int Value, bool Selected)>();
            for (int s = 0; s < 60; s += secondStep)
            {
                secItems.Add((s.ToString("00", CultureInfo.InvariantCulture), s, current.Second == s));
            }
            columns.Add(BuildColumn("Sec", "second", secItems, val =>
            {
                _selected.Set(new TimeOnly(current.Hour, current.Minute, val));
            }));
        }

        // AM/PM column
        if (!is24Hour)
        {
            var periodItems = new List<(string Label, int Value, bool Selected)>
            {
                ("AM", 0, !isPm),
                ("PM", 1, isPm),
            };
            columns.Add(BuildColumn("", "period", periodItems, val =>
            {
                int baseHour = current.Hour % 12;
                int nextHour = val == 1 ? baseHour + 12 : baseHour;
                _selected.Set(new TimeOnly(nextHour, current.Minute, includeSeconds ? current.Second : 0));
            }));
        }

        var doneBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center justify-center rounded-control bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
            OnClick = _ => _open.Value = false,
            Children = [new UIText("Done")],
        };
        doneBtn.Attributes["type"] = "button";
        doneBtn.Attributes["data-slot"] = "arc-time-picker-done";

        return new Div
        {
            Class = "flex flex-col gap-2 p-1",
            Children =
            [
                new Div { Class = "flex flex-row gap-1", Children = columns },
                new Div { Class = "flex justify-end border-t border-border-subtle pt-1.5", Children = [doneBtn] },
            ],
        };
    }

    private ArcListHighlight GetColumnHighlight(string partName)
    {
        if (!_columnHighlights.TryGetValue(partName, out var hl))
        {
            hl = new ArcListHighlight();
            _columnHighlights[partName] = hl;
        }
        return hl;
    }

    private Node BuildColumn(
        string heading,
        string partName,
        List<(string Label, int Value, bool Selected)> items,
        Action<int> onPick)
    {
        var hl = GetColumnHighlight(partName);
        var list = new Div
        {
            Ref = hl.ContainerRef,
            Class = "relative isolate flex max-h-[216px] w-[52px] flex-col gap-0.5 overflow-y-auto overscroll-contain",
            OnPointerLeave = _ => hl.Hide(),
        };
        list.Attributes["data-slot"] = "arc-time-picker-column-" + partName;
        list.Children.Add(hl.BuildGlider("rounded-[10px]"));

        for (int i = 0; i < items.Count; i++)
        {
            var (label, val, selected) = items[i];
            int captured = val;
            var cellRef = new Ref<Element>();
            var btn = new UIButton
            {
                Key = partName + "-" + val.ToString(CultureInfo.InvariantCulture),
                Ref = cellRef,
                Class = ArcParts.Cn(
                    "relative z-10 flex h-8 w-full shrink-0 items-center justify-center rounded-[10px] text-xs tabular-nums transition-colors outline-none cursor-pointer",
                    selected
                        ? "bg-accent text-accent-foreground font-semibold"
                        : "text-foreground"),
                OnPointerEnter = _ => hl.MoveTo(cellRef.Current, isScrollable: true),
                OnFocusIn = _ => hl.MoveTo(cellRef.Current, isScrollable: true),
                OnClick = _ => onPick(captured),
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-time-picker-cell";
            if (selected) btn.Attributes["data-selected"] = "true";
            list.Children.Add(btn);
        }

        var col = new Div { Class = "flex flex-col items-center gap-1" };
        if (heading.Length > 0)
        {
            col.Children.Add(new UIText(heading) { Class = "text-[11px] font-medium text-muted select-none" });
        }
        else
        {
            col.Children.Add(new Div { Class = "h-4" });
        }
        col.Children.Add(list);
        return col;
    }

    internal static bool Resolve24Hour(TimePickerClockFormat format) => format switch
    {
        TimePickerClockFormat.TwelveHour => false,
        TimePickerClockFormat.TwentyFourHour => true,
        _ => CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('H', StringComparison.Ordinal),
    };

    internal static string FormatTime(TimeOnly time, bool is24Hour, bool includeSeconds)
    {
        string pattern = (is24Hour, includeSeconds) switch
        {
            (true, true) => "HH:mm:ss",
            (true, false) => "HH:mm",
            (false, true) => "h:mm:ss tt",
            (false, false) => "h:mm tt",
        };
        return time.ToString(pattern, CultureInfo.InvariantCulture);
    }
}
