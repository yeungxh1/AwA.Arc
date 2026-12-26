# Timeline

> Vertical chronological feed with tone-colored milestones, rail lines and timestamps.

## Identity

- Kind: `component`
- Section / category: `Components` / `Activity`
- Class: `AwA.Arc.Timeline`
- Install package: `AwAUI.Arc`
- Implementation package: `AwAUI.Arc.Extras`
- Gallery: https://awaui.com/arc/core/timeline
- Canonical markdown: https://awaui.com/arc/components/timeline.md
- Generated from AwA.Arc `0.3.10`
- React Arc design counterpart: https://uiarc.dev/components/timeline (visual/behavioral reference only; APIs differ)

## Agent selection contract

### Use this when
- Use when you need vertical chronological feed with tone-colored milestones, rail lines and timestamps.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new Timeline
{
    Label = "Deployment & review activity",
    Events = events,
    ShowDayHeaders = true,
    ShowCategoryFilter = true,
    DefaultExpandedIds = ["ev-live"],
};
````

Equivalent `.awaui` markup when authoring in an AwAUI markup file:

````xml
<Timeline Events="@_events"
          ShowDayHeaders="true"
          ShowCategoryFilter="true" />
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `en-US` | `set` | `configuration` | Culture used for day headings and clock time formatting. |
| `Density` | `TimelineDensity` | `Default` | `set` | `configuration` | Spacing density: Default (28px markers) or Compact (22px markers). |
| `EmptyText` | `string` | `"No activity yet."` | `set` | `configuration` | Empty state message when no events match the current filter. |
| `HeadingLevel` | `int` | `3` | `set` | `configuration` | Heading level of day labels (2..6; default 3). |
| `IsNarrow` | `bool` | `false` | `set` | `configuration` | Tightens horizontal padding and gaps for narrow (<420px) containers. |
| `Label` | `string` | `"Activity"` | `set` | `configuration` | Accessible region name (aria-label). |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | `set` | `configuration` | Per-instance motion override: Full, Reduced, or Off. |
| `Now` | `DateTimeOffset` | `UtcNow` | `set` | `configuration` | Reference clock for relative time labels ('Now', '9m', '2h') and day headings ('Today', 'Yesterday'). |
| `SelectedCategory` | `string?` | `null` | `set` | `configuration` | Controlled active category filter (null shows all). |
| `ShowCategoryFilter` | `bool` | `false` | `set` | `configuration` | Displays interactive category filter pills when events define Category values. |
| `ShowDayHeaders` | `bool?` | `Auto` | `set` | `configuration` | Shows calendar day dividers with update counts (defaults to true for Events, false for legacy Items). |
| `TimeZone` | `TimeZoneInfo` | `UTC` | `set` | `configuration` | Time zone for calendar day grouping and clock times. |
| `TimestampFormat` | `TimelineTimestampFormat` | `Relative` | `set` | `configuration` | Time display mode: Relative (Arc default), Absolute, or Both. |
| `DefaultExpandedIds` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Initial expanded event IDs applied on first render. |
| `Events` | `IReadOnlyList<TimelineEvent>?` | `null` | `set` | `data` | Rich TKCode.Arc events sorted newest-first with day grouping, actors, icons/avatars, live pulse, rail styles, categories, and collapsible details. |
| `ExpandedIds` | `IReadOnlyList<string>?` | `null` | `set` | `data` | Controlled list of expanded event IDs. |
| `Items` | `IReadOnlyList<TimelineItem>` | `Empty` | `set` | `data` | 100% backward-compatible legacy entries with Title, Description, Timestamp, Tone, and optional Icon. |
| `OnCategoryChanged` | `Action<string>?` | `null` | `set` | `callback` | Raised when the selected category filter changes. |
| `OnExpandedChanged` | `Action<TimelineExpandedChangedEventArgs>?` | `null` | `set` | `callback` | Raised when an expandable row opens or closes. |
| `OnReady` | `Action<Timeline>?` | `null` | `set` | `callback` | Callback invoked once when the component mounts, exposing the instance for imperative control/tests. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind classes merged onto the timeline root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Additional HTML/ARIA attributes merged onto the timeline root. |
| `ActiveCategory` | `string?` | `not extracted` | `get` | `read-only` | Read-only active category state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | `get` | `read-only` | Read-only build count state exposed by the component. |
| `HasActiveAnimationTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active animation timer state exposed by the component. |
| `HasActivePulseTimer` | `bool` | `not extracted` | `get` | `read-only` | Read-only has active pulse timer state exposed by the component. |
| `SubtreeStats` | `TimelineSubtreeStats` | `not extracted` | `get` | `read-only` | Read-only subtree stats state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

### `TimelineDensity` (enum)

Layout density for Timeline rows and gutters.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | Quiet neutral node on the surface (default). |
| `Compact` | `` | `1` | Tighter vertical rhythm (22px marker, 6px trigger vertical padding, 8px day gap). |

### `TimelineEvent` (class)

One update in a Timeline (1:1 with TKCode.Arc `TimelineEvent`): who did what and when, with optional context (Meta), collapsible Detail payload, avatar or Lucide icon, semantic tone, rail style, category, and optional live pulsing marker.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identity (expansion state and keying follow it). |
| `At` | `DateTimeOffset` | `` | When the event occurred. Events in Events are sorted newest-first. |
| `Actor` | `string?` | `` | Who performed the action, rendered first in foreground medium weight. |
| `Title` | `string` | `` | What happened, completing the actor: "merged Checkout redesign into main". |
| `Meta` | `string?` | `` | Short context under the title, such as a pull request, commit SHA, or build number. |
| `Detail` | `object?` | `` | Collapsible detail revealed in place when the row is expanded: plain text or any AwAUI Node. Rows without a detail are non-interactive and mount zero detail subtrees. |
| `Avatar` | `string?` | `` | Portrait image URL for a person event. |
| `Icon` | `SvgDocument?` | `` | Lucide SvgDocument icon for a system event (used when there is no avatar). |
| `Tone` | `TimelineTone` | `` | Semantic tone of the event marker. Always state the outcome in Title too. |
| `Category` | `string?` | `` | Optional category tag used by the category filter bar (e.g. "Deploy", "Security", "Review"). |
| `MarkerKind` | `TimelineMarkerKind` | `` | Explicit marker style override; Auto chooses Avatar &gt; Icon &gt; Pulse &gt; Dot. |
| `RailStyle` | `TimelineRailStyle` | `` | Connector rail style drawn below this row (ignored on the last row of a day/feed). |
| `IsLive` | `bool` | `` | When true, renders a pulsing active/live beacon via a retained DrawingSurface. |
| `Timestamp` | `string?` | `` | Optional pre-formatted timestamp string override (used by legacy TimelineItem adaptation). |
| `HasDetail` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TimelineExpandedChangedEventArgs` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Item` | `TimelineEvent` | `` | Structured data supplied by the consuming application. |
| `IsExpanded` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `TimelineItem` (record)

Legacy single event entry in a Timeline. Preserved 100% unchanged for backward compatibility.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | What happened, completing the actor: "merged Checkout redesign into main". |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Timestamp` | `string?` | `` | Optional pre-formatted timestamp string override (used by legacy TimelineItem adaptation). |
| `Tone` | `TimelineTone` | `` | Semantic tone of the event marker. Always state the outcome in Title too. |
| `Icon` | `SvgDocument?` | `` | Lucide SvgDocument icon for a system event (used when there is no avatar). |

### `TimelineMarkerKind` (enum)

Visual marker style rendered in the left timeline gutter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Auto` | `` | `0` | Automatically selects Avatar &gt; Icon &gt; Pulsing Live &gt; Dot. |
| `Dot` | `` | `1` | Crisp filled dot centered on the rail with a surface halo. |
| `Ring` | `` | `2` | Crisp hollow ring centered on the rail. |
| `Icon` | `` | `3` | Lucide SvgDocument icon for a system event (used when there is no avatar). |
| `Pulse` | `` | `4` | Active pulsing live beacon rendered on a retained DrawingSurface with zero DOM rebuilds. |

### `TimelineRailStyle` (enum)

Vertical connector rail style between consecutive timeline rows.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Solid` | `` | `0` | Crisp 1px solid vertical connector (TKCode.Arc default). |
| `Dashed` | `` | `1` | Crisp 1px dashed vertical connector for tentative or branch milestones. |
| `Pending` | `` | `2` | Subtle dotted translucent connector for upcoming / pending steps. |

### `TimelineSubtreeStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `MountedRows` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedDayHeaders` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedDetails` | `int` | `` | Numeric value supplied by the consuming application. |
| `CollapsedDetails` | `int` | `` | Numeric value supplied by the consuming application. |
| `LiveMarkers` | `int` | `` | Numeric value supplied by the consuming application. |
| `MountedRails` | `int` | `` | Numeric value supplied by the consuming application. |
| `TotalFilteredEvents` | `int` | `` | Numeric value supplied by the consuming application. |
| `TotalEvents` | `int` | `` | Numeric value supplied by the consuming application. |

### `TimelineTimestampFormat` (enum)

How event timestamps are displayed in the right-hand time column.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Relative` | `` | `0` | Arc default: relative ("Now", "9m", "2h") within 12 hours today, otherwise clock time ("9:41 AM"). |
| `Absolute` | `` | `1` | Always show absolute clock time (or full weekday/date for older events). |
| `Both` | `` | `2` | Show compact relative label alongside the clock time. |

### `TimelineTone` (enum)

Semantic color tone for a TimelineItem or TimelineEvent.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | Quiet neutral node on the surface (default). |
| `Neutral` | `` | `0` | Official TKCode.Arc alias for Default. |
| `Accent` | `` | `1` | Accent / brand highlight tone. |
| `Success` | `` | `2` | Positive / completed outcome tone. Always state the outcome in the title too. |
| `Warning` | `` | `3` | Caution / degraded outcome tone. |
| `Danger` | `` | `4` | Error / failure outcome tone. Always state the outcome in the title too. |

## Implementation notes

Chronological vertical activity feed (1:1 with TKCode.Arc `Timeline`) supporting semantic tone-colored milestone markers (dots, rings, Lucide icons, portraits, pulsing live beacons), crisp retained DrawingSurface connector rails (solid, dashed, pending), relative &amp; absolute timestamps, calendar day dividers with update counts, lazy collapsible detail payloads, category filtering, Default/Compact density, Light/Dark OKLCH theming, and ArcMotionLevel compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Chronological vertical activity feed (1:1 with TKCode.Arc `Timeline`) supporting semantic tone-colored milestone markers (dots, rings, Lucide icons, portraits, pulsing live beacons), crisp retained DrawingSurface connector rails (solid, dashed, pending), relative &amp; absolute timestamps, calendar day dividers with update counts, lazy collapsible detail payloads, category filtering, Default/Compact density, Light/Dark OKLCH theming, and ArcMotionLevel compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- This item has .awaui markup examples; use them only inside AwAUI markup files and use the C# object-initializer form elsewhere.

## Examples

### Activity stream with live pulse & collapsible details

1:1 Arc activity timeline with day dividers, relative/absolute timestamps, filterable categories, lazy collapsible detail payloads, keyboard roving focus, and a zero-rebuild pulsing live beacon.

````csharp
new Timeline
{
    Label = "Deployment & review activity",
    Events = events,
    ShowDayHeaders = true,
    ShowCategoryFilter = true,
    DefaultExpandedIds = ["ev-live"],
};
````

`.awaui` form:

````xml
<Timeline Events="@_events"
          ShowDayHeaders="true"
          ShowCategoryFilter="true" />
````

### Rail styles & milestone marker variants

Mix Solid, Dashed, and Pending retained DrawingSurface rails with Pulsing Live, Lucide Icon, Hollow Ring, and Dot markers.

````csharp
new Timeline
{
    ShowDayHeaders = false,
    Events =
    [
        new("rv-1", now, "Production deploy streaming", "Pipeline") { IsLive = true, Tone = TimelineTone.Accent, RailStyle = TimelineRailStyle.Solid },
        new("rv-2", now.AddMinutes(-18), "Integration suite passed", "CI") { Icon = ArcIcons.CircleCheck, Tone = TimelineTone.Success, RailStyle = TimelineRailStyle.Dashed },
        new("rv-3", now.AddMinutes(-45), "Manual QA sign-off", "Design") { MarkerKind = TimelineMarkerKind.Ring, Tone = TimelineTone.Warning, RailStyle = TimelineRailStyle.Pending },
        new("rv-4", now.AddHours(-2), "Scheduled post-release audit", "Ops") { MarkerKind = TimelineMarkerKind.Dot },
    ],
};
````

### Compact density & legacy TimelineItem compatibility

Switch to TimelineDensity.Compact for dense audit logs, or pass legacy TimelineItem records directly via Items with zero migration effort.

````csharp
new Timeline
{
    Density = TimelineDensity.Compact,
    Items =
    [
        new("Build queued", "Queued on runner-eu-02", "10:02", TimelineTone.Default),
        new("Compilation succeeded", "Release net10.0 + net11.0", "10:03", TimelineTone.Accent),
        new("Retry passed", "All checks green", "10:06", TimelineTone.Success),
    ],
};
````

## Related

- [Comment thread](https://awaui.com/arc/components/comment-thread.md): Nested discussion feed with avatars, timestamps and inline reply composer.
- [Notification center](https://awaui.com/arc/components/activity-notification-center.md): Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

## Source and validation

- `src/AwA.Arc.Extras/Activity/Timeline.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
