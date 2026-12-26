# A2UI surface

> Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Identity

- Kind: `component`
- Section / category: `Components` / `Applications`
- Class: `AwA.Arc.A2UI.A2UISurfaceView`
- Install package: `AwAUI.Arc.A2UI`
- Gallery: https://awaui.com/arc/studio/a2ui-surface
- Canonical markdown: https://awaui.com/arc/components/a2ui-surface.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.A2UI
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.A2UI.ArcA2UIControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
var renderer = new A2UIRenderer(new A2UIRendererOptions
{
    Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
});
renderer.ProcessJsonl(stream);
new A2UISurfaceView { Renderer = renderer, SurfaceId = "dash" };
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Registry` | `A2UIComponentRegistry?` | `null` | `set` | `configuration` | Component registry; null uses Default. |
| `Renderer` | `A2UIRenderer?` | `null` | `set` | `configuration` | Protocol state machine processing createSurface, updateDataModel and updateComponents. |
| `ShowErrorPlaceholders` | `bool` | `false` | `set` | `configuration` | Renders diagnostic error strips for unknown or invalid components. |
| `Surface` | `A2UISurface?` | `null` | `set` | `configuration` | The surface to show directly; takes precedence over SurfaceId. |
| `SurfaceId` | `string?` | `null` | `set` | `configuration` | Target surface identifier to mount. |
| `PendingContent` | `Node?` | `null` | `set` | `slot` | Shown while the surface or its root component has not arrived; null shows a skeleton. |
| `ErrorTemplate` | `Func<A2UIFallbackInfo, Node>?` | `null` | `set` | `callback` | Builds a placeholder for an unknown or cyclic node. |
| `PendingTemplate` | `Func<A2UIFallbackInfo, Node>?` | `null` | `set` | `callback` | Builds a placeholder for a pending child node. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ShownSurface` | `A2UISurface?` | `not extracted` | `get` | `read-only` | Read-only shown surface state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `A2UIAccessibility` (record)

Resolved `@accessibility` attributes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string?` | `` | Display label shown in the UI. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `Live` | `string` | `` | Text data supplied by the consuming application. |
| `Hidden` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `A2UICatalog` (class)

A component and function catalog: the contract between agent and renderer. Load one from its JSON Schema document with FromJson(string); the basic catalog is Basic.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The catalog id (`catalogId`), usually URI-shaped. |
| `ProtocolVersion` | `string` | `` | The protocol version the catalog is written for (`1.0`). |
| `Instructions` | `string?` | `` | Text data supplied by the consuming application. |
| `Title` | `string?` | `` | Display title shown in the UI. |
| `Document` | `JsonObject` | `` | The catalog's JSON Schema document. Do not change it. |
| `Components` | `IReadOnlyDictionary<string, A2UIComponentDefinition>` | `` | Collection data supplied by the consuming application. |
| `Functions` | `IReadOnlyDictionary<string, A2UIFunctionDefinition>` | `` | Collection data supplied by the consuming application. |

### `A2UIComponentDefinition` (class)

A component type a catalog defines.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Catalog` | `A2UICatalog` | `` | The catalog that defines the component. |
| `Name` | `string` | `` | The component type name (`Text`, `Button`, ...). |
| `Schema` | `JsonObject` | `` | The component's JSON Schema in the catalog document. |
| `Properties` | `IReadOnlyDictionary<string, A2UIPropertyShape>` | `` | The component's properties and how each is read. |
| `Required` | `IReadOnlyCollection<string>` | `` | The properties the schema requires. |
| `AllowedParents` | `IReadOnlyList<string>?` | `` | Component types this one may be placed in (null: any). `Surface` means the surface root. |
| `AllowedChildren` | `IReadOnlyList<string>?` | `` | Component types this one may contain (null: any). |
| `IsCheckable` | `bool` | `` | True when the component accepts `@checks`. |
| `Description` | `string?` | `` | The schema's description, if any. |

### `A2UIComponentModel` (class)

One component as the agent last wrote it, with its envelope keys separated from its properties.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The component id. |
| `Type` | `string` | `` | The component type (`Text`, `Button`, ...). |
| `Catalog` | `A2UICatalog?` | `` | The catalog the component resolved to (null in lenient mode when it could not be resolved). |
| `Definition` | `A2UIComponentDefinition?` | `` | The type's definition in Catalog, or null when the type is unknown. |
| `Properties` | `JsonObject` | `` | The component's properties: everything except `id`, `component` and the `@` envelope keys. |
| `Accessibility` | `JsonObject?` | `` | The `@accessibility` object, if any. |
| `Metadata` | `JsonObject?` | `` | The `@metadata` object, if any. |
| `Checks` | `JsonArray?` | `` | The `@checks` rules, if any. |
| `Raw` | `JsonObject` | `` | The component object as received. |

### `A2UIComponentRegistry` (class)

Creates component views by catalog id and component type.

### `A2UIDataModel` (class)

The JSON document behind one surface. Paths are JSON Pointers (A2UIJsonPointer). Writes create missing objects and lists on the way, pad lists with nulls, and refuse to write through a string, number or boolean. A subscriber of a path is told when the value at that path changes: a write to the path itself, to a parent (the value under it is replaced) or to a child (the value contains it). Rewriting an equal value notifies nobody.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Version` | `int` | `` | Numeric value supplied by the consuming application. |
| `SubscriptionCount` | `int` | `` | Numeric value supplied by the consuming application. |

### `A2UIFallbackInfo` (record)

Describes a fallback node rendered when a component is pending, unknown, or cyclic.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `ComponentId` | `string` | `` | Text data supplied by the consuming application. |
| `ComponentType` | `string` | `` | Text data supplied by the consuming application. |
| `CatalogId` | `string?` | `` | Text data supplied by the consuming application. |
| `State` | `A2UINodeState` | `` | Structured data supplied by the consuming application. |

### `A2UIFunctionDefinition` (class)

A function a catalog defines.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Catalog` | `A2UICatalog` | `` | The catalog that defines the component. |
| `Name` | `string` | `` | The component type name (`Text`, `Button`, ...). |
| `Schema` | `JsonObject` | `` | The component's JSON Schema in the catalog document. |
| `ReturnType` | `string` | `` | The declared return type (`string`, `number`, `boolean`, `array`, `object`, `validationResult`, `any`, `void`). |
| `AllowedCallers` | `A2UIAllowedCallers` | `` | Who may call the function. |
| `RequiresUserActivation` | `bool` | `` | True when the function may only run inside a user gesture (for example `openUrl`). |
| `Args` | `IReadOnlyDictionary<string, A2UIPropertyShape>` | `` | The arguments and how each is read. |
| `Implementation` | `A2UIFunction?` | `` | The renderer-side implementation, or null when the function runs on the agent. |
| `Description` | `string?` | `` | The schema's description, if any. |

### `A2UINode` (class)

One component instance in the resolved tree. A component used inside a list template has one node per list item, each with its own DataPath. Property values are already resolved (bindings read, calls run); children are reached through GetChild and GetChildren.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Surface` | `A2UISurface` | `` | The surface the node belongs to. |
| `Parent` | `A2UINode?` | `` | The parent node, or null for the root. |
| `InstanceId` | `string` | `` | A key unique among the node's siblings and stable across updates (use it to reuse views). |
| `ComponentId` | `string` | `` | The id of the component the node shows. |
| `Type` | `string` | `` | Text data supplied by the consuming application. |
| `State` | `A2UINodeState` | `` | The node state. |
| `DataPath` | `string` | `` | The data scope: `/`, or the list item path inside a template. |
| `Index` | `int?` | `` | The index of the list item inside a template, or null. |
| `Component` | `A2UIComponentModel?` | `` | The component, or null while pending. |
| `Definition` | `A2UIComponentDefinition?` | `` | Structured data supplied by the consuming application. |
| `Props` | `JsonObject` | `` | The resolved property values (child and action properties keep their written form). |
| `Validation` | `IReadOnlyList<A2UIValidationResult>` | `` | The results of the component's `@checks`. |
| `IsValid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Accessibility` | `A2UIAccessibility` | `` | The resolved `@accessibility` attributes. |
| `IsDisposed` | `bool` | `` | True after the node left the tree. |

### `A2UINodeState` (enum)

The state of a node.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Resolved` | `` | `0` | The component exists and its type is known. |
| `Pending` | `` | `1` | The component is referenced but has not arrived yet. |
| `UnknownType` | `` | `2` | The component's type is not in its catalog. |
| `Cyclic` | `` | `3` |  |

### `A2UISurface` (class)

One surface: a component tree, its data model and its node tree. Created by `createSurface`, changed by `updateComponents` and `updateDataModel`, removed by `deleteSurface`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Renderer` | `A2UIRenderer` | `` | The renderer that owns the surface. |
| `Id` | `string` | `` | The surface id. |
| `ProtocolVersion` | `string` | `` | Text data supplied by the consuming application. |
| `DefaultCatalog` | `A2UICatalog?` | `` | The surface's default catalog (null when `createSurface` named none). |
| `AvailableCatalogs` | `IReadOnlyList<A2UICatalog>` | `` | The catalogs components and calls on this surface may use. |
| `SendDataModel` | `bool` | `` | True when the agent asked for the data model with every outbound message. |
| `Metadata` | `JsonObject?` | `` | The `metadata` of `createSurface`, if any. |
| `DataModel` | `A2UIDataModel` | `` | The surface's data. |
| `Components` | `IReadOnlyDictionary<string, A2UIComponentModel>` | `` | Collection data supplied by the consuming application. |
| `Root` | `A2UINode?` | `` | Structured data supplied by the consuming application. |
| `IsDeleted` | `bool` | `` | True after `deleteSurface`. |

### `A2UIValidationResult` (record)

The result of one `@checks` rule.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Valid` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Message` | `string?` | `` | Text data supplied by the consuming application. |
| `Severity` | `string` | `` | Text data supplied by the consuming application. |
| `Code` | `string?` | `` | Text data supplied by the consuming application. |
| `IsBlocking` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Shows one A2UI surface using AwA.Arc controls. Give it a Renderer and a SurfaceId (it waits for the surface to be created and clears when deleted), or a Surface directly.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Performance

- Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.
- Give it a Renderer and a SurfaceId (it waits for the surface to be created and clears when deleted), or a Surface directly.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Agent-Driven A2UI v1.0 Surface & Live JSONL

Switch between Dashboard, Approval Form, and Product Catalog A2UI v1.0 JSONL scenarios, edit the JSONL payload live, push streaming data updates and inspect outbound action envelopes.

````csharp
var renderer = new A2UIRenderer(new A2UIRendererOptions
{
    Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
});
renderer.ProcessJsonl(stream);
new A2UISurfaceView { Renderer = renderer, SurfaceId = "dash" };
````

## Related

- [Dock layout](https://awaui.com/arc/components/dock-layout.md): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](https://awaui.com/arc/components/ribbon.md): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](https://awaui.com/arc/components/workflow-canvas.md): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](https://awaui.com/arc/components/rich-text-editor.md): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](https://awaui.com/arc/components/spreadsheet-grid.md): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

## Source and validation

- `src/AwA.Arc.A2UI/Rendering/A2UISurfaceView.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
