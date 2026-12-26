# Graphics 3D

> GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

## Identity

- Kind: `component`
- Section / category: `Components` / `Media & 3D`
- Class: `AwA.Arc.Graphics3D.ModelViewer`
- Install package: `AwAUI.Arc.Graphics3D`
- Gallery: https://awaui.com/arc/studio/graphics-3d
- Canonical markdown: https://awaui.com/arc/components/graphics-3d.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Graphics3D
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Graphics3D.ArcGraphics3DControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new ModelViewer
{
    GltfBytes = dafeiyuGlbBytes,
    DefaultPreset = ModelViewerEnvironmentPreset.None,
    ToneMapping = ToneMapping.None,
    DefaultAnimation = "Idle",
    Width = 700f,
    Height = 480f,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Asset` | `GltfAsset?` | `null` | `set` | `configuration` | Controls the asset setting. |
| `AutoRotate` | `bool` | `false` | `set` | `configuration` | Continuously orbits the model while the pointer is not dragging. |
| `AutoRotateSpeed` | `float` | `12` | `set` | `configuration` | Controls the auto rotate speed setting. |
| `CameraControlsEnabled` | `bool` | `true` | `set` | `configuration` | Controls the camera controls enabled behavior or state. |
| `DefaultAnimation` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's default animation content. |
| `DefaultPreset` | `ModelViewerEnvironmentPreset` | `Studio` | `set` | `configuration` | Environment lighting preset: Studio, Outdoor, Sunset, Neutral, Night or None. |
| `EnvironmentIntensity` | `float` | `1` | `set` | `configuration` | Controls the environment intensity setting. |
| `Exposure` | `float` | `1` | `set` | `configuration` | Controls the exposure setting. |
| `ForceSoftwareRenderer` | `bool` | `false` | `set` | `configuration` | Controls the force software renderer behavior or state. |
| `GltfBytes` | `ReadOnlyMemory<byte>` | `ReadOnlyMemory`1` | `set` | `configuration` | Controls the gltf bytes setting. |
| `Height` | `float` | `400` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `Model` | `Object3D?` | `null` | `set` | `configuration` | Procedural or loaded 3D object hierarchy to frame and render. |
| `ShadowIntensity` | `float` | `0.35` | `set` | `configuration` | Darkness of the soft ground shadow catcher under the model (0..1). |
| `ShowControls` | `bool` | `true` | `set` | `configuration` | Controls whether the controls is visible. |
| `ShowEnvironmentPresets` | `bool` | `true` | `set` | `configuration` | Controls whether the environment presets is visible. |
| `Source` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's source content. |
| `StageColor` | `ColorF?` | `null` | `set` | `configuration` | Controls the stage color setting. |
| `ToneMapping` | `ToneMapping` | `Neutral` | `set` | `configuration` | Tone mapping curve (Neutral, AcesFilmic, None, etc.) applied to the rendered image. |
| `Width` | `float` | `640` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `OnAutoRotateChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after auto rotate changes; inspect the delegate signature for the updated value or event payload. |
| `OnLoadFailed` | `Action<Exception>?` | `null` | `set` | `callback` | Invoked when the load failed event occurs; inspect the delegate signature for its event payload. |
| `OnModelLoaded` | `Action?` | `null` | `set` | `callback` | Invoked when the model loaded event occurs; inspect the delegate signature for its event payload. |
| `OnPick` | `Action<RayHit?>?` | `null` | `set` | `callback` | Invoked when clicking a mesh via BVH-accelerated Raycaster. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Animations` | `IReadOnlyList<AnimationClip>` | `not extracted` | `get` | `read-only` | Read-only animations state exposed by the component. |
| `Camera` | `PerspectiveCamera` | `not extracted` | `get` | `read-only` | Read-only camera state exposed by the component. |
| `CameraControls` | `OrbitControls` | `not extracted` | `get` | `read-only` | Read-only camera controls state exposed by the component. |
| `ErrorMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only error message state exposed by the component. |
| `LastStats` | `SoftwareRenderStats` | `not extracted` | `get` | `read-only` | Read-only last stats state exposed by the component. |
| `Orbit` | `OrbitControls` | `not extracted` | `get` | `read-only` | Read-only orbit state exposed by the component. |
| `PlayingAnimationIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only playing animation index state exposed by the component. |
| `Presentation` | `Viewport3DPresentation` | `not extracted` | `get` | `read-only` | Read-only presentation state exposed by the component. |
| `Scene` | `Scene` | `not extracted` | `get` | `read-only` | Read-only scene state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Composition part APIs

These public component classes are part of this item's composition pattern. They are documented inside this page rather than as separate selectable catalog items; use them in the structure shown by the examples.

### `Viewport3D`

Full type: `AwA.Arc.Graphics3D.Viewport3D`

Interactive 3D scene viewport control for AwAUI backed by GpuViewport. Automatically prefers zero-copy GPU OpenGL rendering (MacSurfacePresenter on macOS Metal), falls back to off-screen GPU OpenGL readback, and gracefully degrades to SoftwareRenderer3D in headless or driver-less environments.

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Background` | `ColorF?` | `null` | `set` | `configuration` | Controls the background setting. |
| `Camera` | `Camera?` | `null` | `set` | `configuration` | Controls the camera setting. |
| `ClearAlpha` | `float` | `1` | `set` | `configuration` | Controls the clear alpha setting. |
| `Exposure` | `float` | `1` | `set` | `configuration` | Controls the exposure setting. |
| `ForceSoftwareRenderer` | `bool` | `false` | `set` | `configuration` | When true, forces the pure-managed SoftwareRenderer3D even if OpenGL is available. |
| `Height` | `float` | `360` | `set` | `configuration` | Height of the component or drawing surface, in device-independent units. |
| `MaxRenderScale` | `float` | `2` | `set` | `configuration` | Maximum pixel scale factor for GPU render targets (default 2.0). |
| `Orbit` | `OrbitControls?` | `null` | `set` | `configuration` | Controls the orbit setting. |
| `RenderMode` | `Viewport3DRenderMode` | `Viewport3DRenderMode.OnDemand` | `set` | `configuration` | Selects the render mode mode or option. |
| `RenderScale` | `float` | `0.75` | `set` | `configuration` | Resolution multiplier for software CPU fallback (default 0.75; GPU presenters use native DPI). |
| `RenderVersion` | `int` | `0` | `set` | `configuration` | Controls the render version setting. |
| `Samples` | `int` | `4` | `set` | `configuration` | Controls the samples setting. |
| `Scene` | `Scene?` | `null` | `set` | `configuration` | Controls the scene setting. |
| `Shadows` | `bool` | `true` | `set` | `configuration` | Controls the shadows behavior or state. |
| `ToneMapping` | `ToneMapping` | `ToneMapping.Neutral` | `set` | `configuration` | Selects the tone mapping mode or option. |
| `Width` | `float` | `560` | `set` | `configuration` | Width of the component or drawing surface, in device-independent units. |
| `Wireframe` | `bool` | `false` | `set` | `configuration` | Controls the wireframe behavior or state. |
| `OnFrameRendering` | `Action<Viewport3DFrameEventArgs>?` | `null` | `set` | `callback` | Invoked when the frame rendering event occurs; inspect the delegate signature for its event payload. |
| `OnPick` | `Action<RayHit?>?` | `null` | `set` | `callback` | Invoked when the pick event occurs; inspect the delegate signature for its event payload. |
| `OnRendered` | `Action<SoftwareRenderStats>?` | `null` | `set` | `callback` | Invoked when the rendered event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `LastGpuStats` | `RenderStatistics` | `not extracted` | `get` | `read-only` | Read-only last gpu stats state exposed by the component. |
| `LastStats` | `SoftwareRenderStats` | `not extracted` | `get` | `read-only` | Read-only last stats state exposed by the component. |
| `PostProcessing` | `PostProcessing` | `not extracted` | `get` | `read-only` | Read-only post processing state exposed by the component. |
| `Presentation` | `Viewport3DPresentation` | `not extracted` | `get` | `read-only` | Read-only presentation state exposed by the component. |
| `RendererError` | `string?` | `not extracted` | `get` | `read-only` | Read-only renderer error state exposed by the component. |

#### `AmbientOcclusionSettings` (class)

Darkening of creases and contact areas, computed from the depth of the picture (screen-space ambient occlusion).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Enabled` | `bool` | `` | False skips the pass. |
| `Radius` | `float` | `` | How far the glow spreads, 0..1. |
| `Intensity` | `float` | `` | How dark the corners get, 0..1. |
| `Bias` | `float` | `` | Depth tolerance in world units; larger values remove self-shading on flat surfaces. |
| `Samples` | `int` | `` | Samples per pixel (8 to 32). |

#### `BlendMode` (enum)

Color blending presets (premultiplied alpha is not assumed).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Opaque` | `` | `0` | No blending; the fragment replaces the target. |
| `Alpha` | `` | `1` | src.rgb * src.a + dst.rgb * (1 - src.a). |
| `PremultipliedAlpha` | `` | `2` | src.rgb + dst.rgb * (1 - src.a). |
| `Additive` | `` | `3` | src.rgb * src.a + dst.rgb. |
| `Multiply` | `` | `4` | src.rgb * dst.rgb. |
| `Subtractive` | `` | `5` | dst.rgb * (1 - src.rgb). |

#### `BloomSettings` (class)

Glow around bright parts of the picture.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Enabled` | `bool` | `` | False skips the pass. |
| `Strength` | `float` | `` | How much glow is added (0 = none). |
| `Radius` | `float` | `` | How far the glow spreads, 0..1. |
| `Threshold` | `float` | `` | Scene brightness above which a pixel glows (1 = just above white). |
| `Knee` | `float` | `` | Softness of the threshold: pixels within this range below it glow a little. |
| `Levels` | `int` | `` | Number of blur levels (3 to 8); more spreads the glow wider. |

#### `Camera` (class)

A viewpoint. Cameras look down their local -Z axis with +Y up. ProjectionMatrix is the canonical projection: right-handed, clip depth 0 (near) to 1 (far); the renderer adapts it to the device.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Near` | `float` | `` | Distance of the near plane. |
| `Far` | `float` | `` | Distance of the far plane. |
| `Zoom` | `float` | `` | Magnification; 2 shows half as much. |
| `IsOrthographic` | `bool` | `` | True for orthographic cameras. |
| `ProjectionMatrix` | `Matrix4x4` | `` | View space to clip space (clip depth 0..1). |
| `ViewMatrix` | `Matrix4x4` | `` | Structured data supplied by the consuming application. |
| `ViewProjectionMatrix` | `Matrix4x4` | `` | Structured data supplied by the consuming application. |

#### `ColorF` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Luminance` | `float` | `` | Numeric value supplied by the consuming application. |

#### `CompareFunction` (enum)

Comparison functions for depth tests and shadow samplers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Never` | `` | `0` |  |
| `Less` | `` | `1` |  |
| `Equal` | `` | `2` |  |
| `LessEqual` | `` | `3` |  |
| `Greater` | `` | `4` |  |
| `NotEqual` | `` | `5` |  |
| `GreaterEqual` | `` | `6` |  |
| `Always` | `` | `7` |  |

#### `DepthOfFieldSettings` (class)

Blur that grows with the distance from a focus plane, like a camera lens.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Enabled` | `bool` | `` | False skips the pass. |
| `FocusDistance` | `float` | `` | Distance from the camera that is sharp, in world units. |
| `FocusRange` | `float` | `` | Depth of the fully sharp zone around FocusDistance, in world units. |
| `Falloff` | `float` | `` | Distance beyond the sharp zone over which the blur grows to its maximum, in world units. |
| `MaxBlur` | `float` | `` | Largest blur radius in pixels. |

#### `Fog` (class)

Distance fog blended over lit materials.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Color` | `ColorF` | `` | Structured data supplied by the consuming application. |
| `Mode` | `FogMode` | `` | Structured data supplied by the consuming application. |
| `Near` | `float` | `` | Numeric value supplied by the consuming application. |
| `Far` | `float` | `` | Numeric value supplied by the consuming application. |
| `Density` | `float` | `` | Numeric value supplied by the consuming application. |

#### `FogMode` (enum)

How fog density grows with distance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Linear` | `` | `0` | Linear between Near and Far. |
| `Exponential` | `` | `1` | Exponential squared with Density. |

#### `Material` (class)

Base of all materials: the state shared by every way of shading a surface. Concrete materials add their own properties; all of them are built from shader nodes, and the `...Node` properties replace a built-in property with any node graph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number (used in sort keys). |
| `Name` | `string` | `` | A name for debugging. |
| `Side` | `Side` | `` | Which faces are drawn. |
| `Transparent` | `bool` | `` | True draws the object blended, after all opaque objects, back to front. |
| `Blending` | `BlendMode` | `` | How a transparent object is blended. |
| `Opacity` | `float` | `` | Overall opacity, 0..1. Has a visible effect only with Transparent or AlphaTest. |
| `AlphaTest` | `float` | `` | Pixels with opacity below this value are discarded; 0 turns the test off. |
| `AlphaToCoverage` | `bool` | `` | With multisampling, turns opacity into coverage: smooth cut-out edges without sorting. |
| `DepthTest` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DepthWrite` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DepthCompare` | `CompareFunction` | `` | Structured data supplied by the consuming application. |
| `ColorWrite` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `PolygonOffsetFactor` | `float` | `` | Slope-scaled depth offset, to draw coplanar surfaces without flicker. |
| `PolygonOffsetUnits` | `float` | `` | Constant depth offset. |
| `Visible` | `bool` | `` | False skips every object drawn with the material. |
| `VertexColors` | `bool` | `` | True multiplies the color by the geometry's `color` attribute. |
| `FlatShading` | `bool` | `` | True shades each triangle with its face normal. |
| `Fog` | `bool` | `` | False keeps scene fog off this material. |
| `ToneMapped` | `bool` | `` | False bypasses the renderer's tone mapping (for UI-like overlays). |
| `PositionNode` | `ShaderNode?` | `` | Replaces the vertex position (vec3, object space). Use PositionLocal for the original. |
| `ColorNode` | `ShaderNode?` | `` | Replaces the base color (vec3, or vec4 whose alpha multiplies opacity). |
| `OpacityNode` | `ShaderNode?` | `` | Replaces opacity (float). |
| `NormalNode` | `ShaderNode?` | `` | Replaces the shading normal (vec3, world space). |
| `Version` | `int` | `` | Changes whenever the generated shader has to change. |
| `IsDisposed` | `bool` | `` | True after Dispose. |

#### `MipFilter` (enum)

How mip levels are chosen.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Sample the base level only. |
| `Nearest` | `` | `1` |  |
| `Linear` | `` | `2` |  |

#### `Object3D` (class)

A node of the scene graph: a transform relative to its parent, and children. World matrices are computed on demand and cached, so WorldMatrix is always current; there is no "update matrices" step.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number. |
| `Name` | `string` | `` | A name for lookups and debugging. |
| `Tag` | `object?` | `` | Anything the application wants to attach. |
| `RenderOrder` | `int` | `` | Objects with a higher value draw later within the opaque and within the transparent group. |
| `Parent` | `Object3D?` | `` | Structured data supplied by the consuming application. |
| `Scene` | `Scene?` | `` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<Object3D>` | `` | Collection data supplied by the consuming application. |
| `Position` | `Vector3` | `` | Position relative to the parent. |
| `Rotation` | `Quaternion` | `` | Rotation relative to the parent. |
| `Scale` | `Vector3` | `` | Scale relative to the parent. |
| `EulerAngles` | `Vector3` | `` | The rotation as intrinsic XYZ Euler angles in radians. |
| `Visible` | `bool` | `` | False hides this node and everything below it. |
| `Layers` | `Layers` | `` | The layers this node is in (not inherited by children). |
| `CastShadow` | `bool` | `` | True when the object is drawn into shadow maps. |
| `ReceiveShadow` | `bool` | `` | True when shadows darken the object. |
| `FrustumCulled` | `bool` | `` | False draws the object even when its bounds are outside the camera's view. |
| `LocalMatrix` | `Matrix4x4` | `` | The transform relative to the parent. |
| `WorldMatrix` | `Matrix4x4` | `` | The transform to world space. Always current. |
| `WorldPosition` | `Vector3` | `` | Structured data supplied by the consuming application. |
| `WorldRotation` | `Quaternion` | `` | The rotation in world space (assuming no skew). |
| `WorldDirection` | `Vector3` | `` | The direction of the local +Z axis in world space. |

#### `OutlineSettings` (class)

A colored line around chosen objects, for selection and hover. The line follows the objects' silhouette and shows through whatever is in front of them.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Objects` | `List<Object3D>` | `` | The objects to outline; each one stands for itself and everything below it. |
| `Color` | `ColorF` | `` | The line color. |
| `Thickness` | `float` | `` | Line width in pixels. |
| `Strength` | `float` | `` | How much glow is added (0 = none). |
| `Enabled` | `bool` | `` | False skips the pass. |

#### `PostPass` (class)

A full-screen pass of your own, built from shader nodes like a material: it computes each pixel of the picture from the picture so far (Input), the position on screen (Uv), uniforms and textures. Passes run in list order on the linear, scene-referred picture, after depth of field and before bloom, so the built-in grading and tone mapping still follow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Color` | `ShaderNode` | `` | The line color. |
| `Enabled` | `bool` | `` | False skips the pass. |

#### `PostProcessing` (class)

Effects applied to the finished picture, in a fixed order: ambient occlusion, depth of field, bloom, vignette, color grading, tone mapping, outlines, then anti-aliasing. All are off by default, and when all are off the renderer skips the extra passes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `AmbientOcclusion` | `AmbientOcclusionSettings` | `` | Darker creases and contact areas. |
| `DepthOfField` | `DepthOfFieldSettings` | `` | Blur away from a focus distance. |
| `Outline` | `OutlineSettings` | `` | A line around chosen objects. |
| `Bloom` | `BloomSettings` | `` | Glow around bright parts. |
| `Vignette` | `VignetteSettings` | `` | Darker corners. |
| `Passes` | `List<PostPass>` | `` | Full-screen passes of your own, run in order after depth of field and before bloom. |
| `Fxaa` | `bool` | `` | Fast approximate anti-aliasing on the final picture. Smooths what multisampling does not: shader aliasing, alpha-tested edges and highlights. |
| `Saturation` | `float` | `` | Color saturation; 1 leaves it, 0 is grayscale. |
| `Contrast` | `float` | `` | Contrast about middle gray; 1 leaves it. |
| `IsActive` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

#### `RayHit` (struct)

One intersection of a ray with an object, as reported by Raycaster.

#### `RenderStatistics` (struct)

What the last Render(Scene, Camera, RenderTarget?) call did.

#### `Scene` (class)

The root of a scene graph, plus what surrounds the objects: background, environment lighting and fog.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Background` | `ColorF?` | `` | Background color; null leaves the target's clear color to the renderer. |
| `BackgroundTexture` | `Texture?` | `` | Background image: an equirectangular or cube texture drawn behind everything. Takes precedence over Background. |
| `BackgroundIntensity` | `float` | `` | Multiplies the background image. |
| `BackgroundBlurriness` | `float` | `` | 0 shows the background image sharp, 1 fully blurred (needs BackgroundTexture to be the Environment). |
| `Environment` | `Texture?` | `` | Image-based lighting for physically based materials: an equirectangular or cube texture. |
| `EnvironmentIntensity` | `float` | `` | Multiplies the environment lighting. |
| `EnvironmentRotation` | `float` | `` | Rotates environment and background about the Y axis, in radians. |
| `Fog` | `Fog?` | `` | Distance fog blended over lit materials. |
| `OverrideMaterial` | `Material?` | `` | When set, every object is drawn with this material. |

#### `ShaderNode` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `ShaderType` | `` | Structured data supplied by the consuming application. |
| `X` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Y` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Z` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `W` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Xy` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Xyz` | `ShaderNode` | `` | Structured data supplied by the consuming application. |

#### `ShaderType` (enum)

The value type a shader node produces.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Float` | `` | `0` | The value of a float uniform. |
| `Vec2` | `` | `1` |  |
| `Vec3` | `` | `2` |  |
| `Vec4` | `` | `3` |  |
| `Mat3` | `` | `4` |  |
| `Mat4` | `` | `5` |  |
| `Bool` | `` | `6` |  |

#### `Side` (enum)

Which faces of a triangle are drawn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Front` | `` | `0` |  |
| `Back` | `` | `1` |  |
| `Double` | `` | `2` |  |

#### `SoftwareRenderStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Width` | `int` | `` | Numeric value supplied by the consuming application. |
| `Height` | `int` | `` | Numeric value supplied by the consuming application. |
| `MeshesDrawn` | `int` | `` | Numeric value supplied by the consuming application. |
| `TrianglesDrawn` | `int` | `` | Numeric value supplied by the consuming application. |
| `PixelsShaded` | `int` | `` | Numeric value supplied by the consuming application. |

#### `Texture` (class)

An image with sampling settings, used by materials, the scene background and environment lighting.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number. |
| `Name` | `string` | `` | A name for debugging. |
| `Image` | `TextureImage?` | `` | The pixels. Setting it schedules an upload. |
| `WrapU` | `TextureWrap` | `` | Structured data supplied by the consuming application. |
| `WrapV` | `TextureWrap` | `` | Structured data supplied by the consuming application. |
| `MagFilter` | `TextureFilter` | `` | Structured data supplied by the consuming application. |
| `MinFilter` | `TextureFilter` | `` | Structured data supplied by the consuming application. |
| `MipFilter` | `MipFilter` | `` | Structured data supplied by the consuming application. |
| `Anisotropy` | `float` | `` | Anisotropic filtering samples; 1 turns it off. |
| `GenerateMipmaps` | `bool` | `` | When true (default) the renderer builds the mip chain after each upload. |
| `ColorSpace` | `TextureColorSpace` | `` | How the stored colors are encoded. |
| `FlipY` | `bool` | `` | When true (default) V = 0 is the bottom image row, the convention of the built-in geometries. glTF uses V = 0 at the top; its loader sets this to false. |
| `Mapping` | `TextureMapping` | `` | How the texture maps to directions when it is a background or environment. |
| `Offset` | `Vector2` | `` | UV offset applied by built-in material maps. |
| `Repeat` | `Vector2` | `` | UV scale applied by built-in material maps. |
| `Rotation` | `float` | `` | UV rotation in radians about Center, applied by built-in material maps. |
| `Center` | `Vector2` | `` | The pivot of Rotation and Repeat. |
| `Channel` | `int` | `` | Which UV set of the geometry built-in material maps sample this texture with: 0 (`uv`, default) or 1 (`uv1`, typically a light map or occlusion layout). Set it before giving the texture to a material; afterwards call Invalidate on the materials that use it. |
| `Version` | `int` | `` | Changes whenever the pixels need to be uploaded again. |
| `IsDisposed` | `bool` | `` | True after Dispose. |
| `Dimension` | `TextureDimension` | `` | Structured data supplied by the consuming application. |
| `Width` | `int` | `` | Numeric value supplied by the consuming application. |
| `Height` | `int` | `` | Numeric value supplied by the consuming application. |

#### `TextureColorSpace` (enum)

How the colors stored in a texture are encoded.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Linear` | `` | `0` | Data that is used as is (normals, roughness, HDR images). |
| `Srgb` | `` | `1` | sRGB-encoded colors (base color and emissive images); decoded to linear when sampled. |

#### `TextureDimension` (enum)

The shape of a texture.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Texture2D` | `` | `0` |  |
| `Cube` | `` | `1` |  |
| `Texture2DArray` | `` | `2` |  |
| `Texture3D` | `` | `3` |  |

#### `TextureFilter` (enum)

Texel filtering.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nearest` | `` | `0` |  |
| `Linear` | `` | `1` |  |

#### `TextureFormat` (enum)

Pixel formats. Names give channel order, bits and type; `Srgb` formats decode to linear when sampled.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `R8` | `` | `0` |  |
| `RG8` | `` | `1` |  |
| `RGBA8` | `` | `2` |  |
| `RGBA8Srgb` | `` | `3` |  |
| `R16F` | `` | `4` |  |
| `RG16F` | `` | `5` |  |
| `RGBA16F` | `` | `6` |  |
| `R32F` | `` | `7` |  |
| `RG32F` | `` | `8` |  |
| `RGBA32F` | `` | `9` |  |
| `RG11B10F` | `` | `10` |  |
| `Depth16` | `` | `11` |  |
| `Depth24` | `` | `12` |  |
| `Depth32F` | `` | `13` |  |
| `Depth24Stencil8` | `` | `14` |  |
| `Bc1Rgba` | `` | `15` |  |
| `Bc1RgbaSrgb` | `` | `16` |  |
| `Bc3Rgba` | `` | `17` |  |
| `Bc3RgbaSrgb` | `` | `18` |  |
| `Bc4R` | `` | `19` |  |
| `Bc5RG` | `` | `20` |  |
| `Bc6HRgbUFloat` | `` | `21` |  |
| `Bc7Rgba` | `` | `22` |  |
| `Bc7RgbaSrgb` | `` | `23` |  |
| `Etc2Rgb8` | `` | `24` |  |
| `Etc2Rgb8Srgb` | `` | `25` |  |
| `Etc2Rgba8` | `` | `26` |  |
| `Etc2Rgba8Srgb` | `` | `27` |  |
| `Astc4x4` | `` | `28` |  |
| `Astc4x4Srgb` | `` | `29` |  |

#### `TextureImage` (class)

Pixels in memory: 8-bit data as bytes, float formats as 32-bit floats per channel. Rows run top to bottom.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Width` | `int` | `` | Numeric value supplied by the consuming application. |
| `Height` | `int` | `` | Numeric value supplied by the consuming application. |
| `Format` | `TextureFormat` | `` | Structured data supplied by the consuming application. |
| `Data` | `Array` | `` | Collection data supplied by the consuming application. |
| `Mipmaps` | `TextureImage[]?` | `` | Smaller versions of the image, level 1 first. When set, the renderer uploads them instead of generating mipmaps (required for compressed formats). |

#### `TextureMapping` (enum)

How a texture that surrounds the scene maps to directions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Uv` | `` | `0` | An ordinary texture addressed by UV coordinates. |
| `Equirectangular` | `` | `1` | A 2:1 latitude/longitude panorama. |
| `Cube` | `` | `2` | Six faces (a CubeTexture). |

#### `TextureWrap` (enum)

Texture coordinate wrapping.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Repeat` | `` | `0` |  |
| `ClampToEdge` | `` | `1` |  |
| `MirroredRepeat` | `` | `2` |  |

#### `ToneMapping` (enum)

How scene-referred (HDR) colors are compressed into the displayable range.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No compression: values above 1 clip. |
| `Linear` | `` | `1` | Exposure only. |
| `Reinhard` | `` | `2` |  |
| `Cineon` | `` | `3` |  |
| `AcesFilmic` | `` | `4` | The ACES filmic curve: contrasty, saturated highlights shift toward white. |
| `AgX` | `` | `5` | AgX: softer, keeps hue in bright colors. |
| `Neutral` | `` | `6` | Khronos PBR Neutral: keeps base colors true; meant for product display. |

#### `Viewport3DFrameEventArgs` (class)

Event arguments for FrameRendering.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Elapsed` | `TimeSpan` | `` | Time elapsed since the previous frame (zero on the first frame after an idle pause). |
| `GpuRenderer` | `Renderer?` | `` | The active GPU Renderer, or null when falling back to SoftwareRenderer3D. |
| `RequestNextFrame` | `bool` | `` | Set to true to schedule another frame immediately after this one (e.g. while an animation runs). |

#### `Viewport3DPresentation` (enum)

How a Viewport3D delivers rendered frames to AwAUI.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `SharedSurface` | `` | `1` | Zero-copy GPU texture sharing (macOS CGL OpenGL 4.1 Core -> IOSurface -> Metal). |
| `GpuBitmap` | `` | `2` | Off-screen OpenGL GPU rendering with CPU bitmap readback. |
| `Software` | `` | `3` | Pure-managed CPU SoftwareRenderer3D fallback (headless CI / no OpenGL driver). |

#### `Viewport3DRenderMode` (enum)

When a Viewport3D draws frames.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OnDemand` | `` | `0` | Draw only when the scene, camera, size, or animations request a frame. |
| `Continuous` | `` | `1` | Draw on every display frame while mounted. |

#### `VignetteSettings` (class)

Darkening toward the corners.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Enabled` | `bool` | `` | False skips the pass. |
| `Intensity` | `float` | `` | How dark the corners get, 0..1. |
| `Smoothness` | `float` | `` | How gradually the darkening starts, 0..1. |

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AnimationClip` (class)

A named set of tracks that play together, such as "Walk".

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Tracks` | `KeyframeTrack[]` | `` | Collection data supplied by the consuming application. |
| `Duration` | `float` | `` | Length in seconds. |

### `BlendMode` (enum)

Color blending presets (premultiplied alpha is not assumed).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Opaque` | `` | `0` | No blending; the fragment replaces the target. |
| `Alpha` | `` | `1` | src.rgb * src.a + dst.rgb * (1 - src.a). |
| `PremultipliedAlpha` | `` | `2` | src.rgb + dst.rgb * (1 - src.a). |
| `Additive` | `` | `3` | src.rgb * src.a + dst.rgb. |
| `Multiply` | `` | `4` | src.rgb * dst.rgb. |
| `Subtractive` | `` | `5` | dst.rgb * (1 - src.rgb). |

### `BoundingBox` (struct)

An axis-aligned box.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Center` | `Vector3` | `` | Structured data supplied by the consuming application. |
| `Size` | `Vector3` | `` | Structured data supplied by the consuming application. |
| `SurfaceArea` | `float` | `` | The surface area (used by the BVH builder). |

### `BoundingSphere` (struct)

A sphere.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `BufferGeometry` (class)

Vertex data: named attributes, an optional index, and how they form primitives. Shared between any number of objects. Follows the vertex conventions of glTF and three.js: counter-clockwise front faces, tangents as xyzw with the handedness in w.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number (used in sort keys). |
| `Name` | `string` | `` | A name for debugging. |
| `Topology` | `PrimitiveTopology` | `` | How vertices form primitives. |
| `DrawStart` | `int` | `` | First index (or vertex) to draw. |
| `DrawCount` | `int` | `` | Number of indices (or vertices) to draw; negative draws everything. |
| `Groups` | `IReadOnlyList<GeometryGroup>` | `` | Collection data supplied by the consuming application. |
| `Attributes` | `IReadOnlyList<KeyValuePair<string, VertexAttribute>>` | `` | Collection data supplied by the consuming application. |
| `MorphTargets` | `IReadOnlyList<MorphTarget>` | `` | Collection data supplied by the consuming application. |
| `StructureVersion` | `int` | `` | Changes when attributes or the index are added, removed or replaced. |
| `IndexVersion` | `int` | `` | Changes when index contents change. |
| `MorphVersion` | `int` | `` | Changes when morph targets change. |
| `IsDisposed` | `bool` | `` | True after Dispose. |
| `Index` | `Array?` | `` | Collection data supplied by the consuming application. |
| `IndexCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `VertexCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `IndexFormat` | `IndexFormat` | `` | Structured data supplied by the consuming application. |
| `ElementCount` | `int` | `` | Numeric value supplied by the consuming application. |
| `BoundingBox` | `BoundingBox` | `` | The box around all positions (morph targets and skinning are not considered). |
| `BoundingSphere` | `BoundingSphere` | `` | The sphere around all positions. |

### `Camera` (class)

A viewpoint. Cameras look down their local -Z axis with +Y up. ProjectionMatrix is the canonical projection: right-handed, clip depth 0 (near) to 1 (far); the renderer adapts it to the device.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Near` | `float` | `` | Distance of the near plane. |
| `Far` | `float` | `` | Distance of the far plane. |
| `Zoom` | `float` | `` | Magnification; 2 shows half as much. |
| `IsOrthographic` | `bool` | `` | True for orthographic cameras. |
| `ProjectionMatrix` | `Matrix4x4` | `` | View space to clip space (clip depth 0..1). |
| `ViewMatrix` | `Matrix4x4` | `` | Structured data supplied by the consuming application. |
| `ViewProjectionMatrix` | `Matrix4x4` | `` | Structured data supplied by the consuming application. |

### `ColorF` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Luminance` | `float` | `` | Numeric value supplied by the consuming application. |

### `CompareFunction` (enum)

Comparison functions for depth tests and shadow samplers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Never` | `` | `0` |  |
| `Less` | `` | `1` |  |
| `Equal` | `` | `2` |  |
| `LessEqual` | `` | `3` |  |
| `Greater` | `` | `4` |  |
| `NotEqual` | `` | `5` |  |
| `GreaterEqual` | `` | `6` |  |
| `Always` | `` | `7` |  |

### `Fog` (class)

Distance fog blended over lit materials.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Color` | `ColorF` | `` | Structured data supplied by the consuming application. |
| `Mode` | `FogMode` | `` | Structured data supplied by the consuming application. |
| `Near` | `float` | `` | Numeric value supplied by the consuming application. |
| `Far` | `float` | `` | Numeric value supplied by the consuming application. |
| `Density` | `float` | `` | Numeric value supplied by the consuming application. |

### `FogMode` (enum)

How fog density grows with distance.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Linear` | `` | `0` | Linear between Near and Far. |
| `Exponential` | `` | `1` | Exponential squared with Density. |

### `GltfAsset` (class)

What GltfLoader produced from one glTF file: scene objects ready to add to a Scene, and the resources they share. Dispose the asset to free those resources on the GPU.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scene` | `Group` | `` | The root of the file's default scene. |
| `Scenes` | `IReadOnlyList<Group>` | `` | The roots of all scenes of the file. |
| `Animations` | `IReadOnlyList<AnimationClip>` | `` | The animations, bound to the loaded objects. |
| `Cameras` | `IReadOnlyList<Camera>` | `` | The cameras, each a child of the node that carries it. |
| `Lights` | `IReadOnlyList<Light>` | `` | The lights of `KHR_lights_punctual`, each a child of the node that carries it. |
| `Materials` | `IReadOnlyList<Material>` | `` | Every material that was created (one glTF material can give several, for example with and without vertex colors). |
| `Textures` | `IReadOnlyList<Texture>` | `` | Every texture that was created. |
| `Geometries` | `IReadOnlyList<BufferGeometry>` | `` | Every geometry that was created. |
| `Warnings` | `IReadOnlyList<string>` | `` | Things in the file that were skipped because the engine does not support them. |

### `Group` (class)

A node with no content of its own, for grouping.

### `IndexFormat` (enum)

Index element size.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `UInt16` | `` | `0` |  |
| `UInt32` | `` | `1` |  |

### `Layers` (struct)

A set of up to 32 layers. An object is drawn by a camera when their layer sets share a layer.

### `Light` (class)

Base of all lights. Lights that have a direction shine from their position toward `Target`, or along their local -Z axis when `Target` is null.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Color` | `ColorF` | `` | The light color. |
| `Intensity` | `float` | `` | The strength. Directional: illuminance scale; point and spot: candela. |

### `Material` (class)

Base of all materials: the state shared by every way of shading a surface. Concrete materials add their own properties; all of them are built from shader nodes, and the `...Node` properties replace a built-in property with any node graph.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number (used in sort keys). |
| `Name` | `string` | `` | A name for debugging. |
| `Side` | `Side` | `` | Which faces are drawn. |
| `Transparent` | `bool` | `` | True draws the object blended, after all opaque objects, back to front. |
| `Blending` | `BlendMode` | `` | How a transparent object is blended. |
| `Opacity` | `float` | `` | Overall opacity, 0..1. Has a visible effect only with Transparent or AlphaTest. |
| `AlphaTest` | `float` | `` | Pixels with opacity below this value are discarded; 0 turns the test off. |
| `AlphaToCoverage` | `bool` | `` | With multisampling, turns opacity into coverage: smooth cut-out edges without sorting. |
| `DepthTest` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DepthWrite` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `DepthCompare` | `CompareFunction` | `` | Structured data supplied by the consuming application. |
| `ColorWrite` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `PolygonOffsetFactor` | `float` | `` | Slope-scaled depth offset, to draw coplanar surfaces without flicker. |
| `PolygonOffsetUnits` | `float` | `` | Constant depth offset. |
| `Visible` | `bool` | `` | False skips every object drawn with the material. |
| `VertexColors` | `bool` | `` | True multiplies the color by the geometry's `color` attribute. |
| `FlatShading` | `bool` | `` | True shades each triangle with its face normal. |
| `Fog` | `bool` | `` | False keeps scene fog off this material. |
| `ToneMapped` | `bool` | `` | False bypasses the renderer's tone mapping (for UI-like overlays). |
| `PositionNode` | `ShaderNode?` | `` | Replaces the vertex position (vec3, object space). Use PositionLocal for the original. |
| `ColorNode` | `ShaderNode?` | `` | Replaces the base color (vec3, or vec4 whose alpha multiplies opacity). |
| `OpacityNode` | `ShaderNode?` | `` | Replaces opacity (float). |
| `NormalNode` | `ShaderNode?` | `` | Replaces the shading normal (vec3, world space). |
| `Version` | `int` | `` | Changes whenever the generated shader has to change. |
| `IsDisposed` | `bool` | `` | True after Dispose. |

### `MipFilter` (enum)

How mip levels are chosen.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | Sample the base level only. |
| `Nearest` | `` | `1` |  |
| `Linear` | `` | `2` |  |

### `ModelViewerEnvironmentPreset` (enum)

Public enum used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Studio` | `` | `0` |  |
| `Outdoor` | `` | `1` |  |
| `Sunset` | `` | `2` |  |
| `Neutral` | `` | `3` |  |
| `Night` | `` | `4` |  |
| `None` | `` | `5` |  |

### `Object3D` (class)

A node of the scene graph: a transform relative to its parent, and children. World matrices are computed on demand and cached, so WorldMatrix is always current; there is no "update matrices" step.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number. |
| `Name` | `string` | `` | A name for lookups and debugging. |
| `Tag` | `object?` | `` | Anything the application wants to attach. |
| `RenderOrder` | `int` | `` | Objects with a higher value draw later within the opaque and within the transparent group. |
| `Parent` | `Object3D?` | `` | Structured data supplied by the consuming application. |
| `Scene` | `Scene?` | `` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<Object3D>` | `` | Collection data supplied by the consuming application. |
| `Position` | `Vector3` | `` | Position relative to the parent. |
| `Rotation` | `Quaternion` | `` | Rotation relative to the parent. |
| `Scale` | `Vector3` | `` | Scale relative to the parent. |
| `EulerAngles` | `Vector3` | `` | The rotation as intrinsic XYZ Euler angles in radians. |
| `Visible` | `bool` | `` | False hides this node and everything below it. |
| `Layers` | `Layers` | `` | The layers this node is in (not inherited by children). |
| `CastShadow` | `bool` | `` | True when the object is drawn into shadow maps. |
| `ReceiveShadow` | `bool` | `` | True when shadows darken the object. |
| `FrustumCulled` | `bool` | `` | False draws the object even when its bounds are outside the camera's view. |
| `LocalMatrix` | `Matrix4x4` | `` | The transform relative to the parent. |
| `WorldMatrix` | `Matrix4x4` | `` | The transform to world space. Always current. |
| `WorldPosition` | `Vector3` | `` | Structured data supplied by the consuming application. |
| `WorldRotation` | `Quaternion` | `` | The rotation in world space (assuming no skew). |
| `WorldDirection` | `Vector3` | `` | The direction of the local +Z axis in world space. |

### `PerspectiveCamera` (class)

A camera with perspective: distant objects are smaller.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Fov` | `float` | `` | Vertical field of view in degrees. |
| `Aspect` | `float` | `` | Width divided by height. |
| `IsOrthographic` | `bool` | `` | True for orthographic cameras. |

### `PrimitiveTopology` (enum)

Primitive assembly.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Triangles` | `` | `0` |  |
| `TriangleStrip` | `` | `1` |  |
| `Lines` | `` | `2` |  |
| `LineStrip` | `` | `3` |  |
| `Points` | `` | `4` |  |

### `RayHit` (struct)

One intersection of a ray with an object, as reported by Raycaster.

### `Scene` (class)

The root of a scene graph, plus what surrounds the objects: background, environment lighting and fog.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Background` | `ColorF?` | `` | Background color; null leaves the target's clear color to the renderer. |
| `BackgroundTexture` | `Texture?` | `` | Background image: an equirectangular or cube texture drawn behind everything. Takes precedence over Background. |
| `BackgroundIntensity` | `float` | `` | Multiplies the background image. |
| `BackgroundBlurriness` | `float` | `` | 0 shows the background image sharp, 1 fully blurred (needs BackgroundTexture to be the Environment). |
| `Environment` | `Texture?` | `` | Image-based lighting for physically based materials: an equirectangular or cube texture. |
| `EnvironmentIntensity` | `float` | `` | Multiplies the environment lighting. |
| `EnvironmentRotation` | `float` | `` | Rotates environment and background about the Y axis, in radians. |
| `Fog` | `Fog?` | `` | Distance fog blended over lit materials. |
| `OverrideMaterial` | `Material?` | `` | When set, every object is drawn with this material. |

### `ShaderNode` (class)

Public class used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Type` | `ShaderType` | `` | Structured data supplied by the consuming application. |
| `X` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Y` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Z` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `W` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Xy` | `ShaderNode` | `` | Structured data supplied by the consuming application. |
| `Xyz` | `ShaderNode` | `` | Structured data supplied by the consuming application. |

### `Side` (enum)

Which faces of a triangle are drawn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Front` | `` | `0` |  |
| `Back` | `` | `1` |  |
| `Double` | `` | `2` |  |

### `SoftwareRenderStats` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Width` | `int` | `` | Numeric value supplied by the consuming application. |
| `Height` | `int` | `` | Numeric value supplied by the consuming application. |
| `MeshesDrawn` | `int` | `` | Numeric value supplied by the consuming application. |
| `TrianglesDrawn` | `int` | `` | Numeric value supplied by the consuming application. |
| `PixelsShaded` | `int` | `` | Numeric value supplied by the consuming application. |

### `Texture` (class)

An image with sampling settings, used by materials, the scene background and environment lighting.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `` | A process-wide unique number. |
| `Name` | `string` | `` | A name for debugging. |
| `Image` | `TextureImage?` | `` | The pixels. Setting it schedules an upload. |
| `WrapU` | `TextureWrap` | `` | Structured data supplied by the consuming application. |
| `WrapV` | `TextureWrap` | `` | Structured data supplied by the consuming application. |
| `MagFilter` | `TextureFilter` | `` | Structured data supplied by the consuming application. |
| `MinFilter` | `TextureFilter` | `` | Structured data supplied by the consuming application. |
| `MipFilter` | `MipFilter` | `` | Structured data supplied by the consuming application. |
| `Anisotropy` | `float` | `` | Anisotropic filtering samples; 1 turns it off. |
| `GenerateMipmaps` | `bool` | `` | When true (default) the renderer builds the mip chain after each upload. |
| `ColorSpace` | `TextureColorSpace` | `` | How the stored colors are encoded. |
| `FlipY` | `bool` | `` | When true (default) V = 0 is the bottom image row, the convention of the built-in geometries. glTF uses V = 0 at the top; its loader sets this to false. |
| `Mapping` | `TextureMapping` | `` | How the texture maps to directions when it is a background or environment. |
| `Offset` | `Vector2` | `` | UV offset applied by built-in material maps. |
| `Repeat` | `Vector2` | `` | UV scale applied by built-in material maps. |
| `Rotation` | `float` | `` | UV rotation in radians about Center, applied by built-in material maps. |
| `Center` | `Vector2` | `` | The pivot of Rotation and Repeat. |
| `Channel` | `int` | `` | Which UV set of the geometry built-in material maps sample this texture with: 0 (`uv`, default) or 1 (`uv1`, typically a light map or occlusion layout). Set it before giving the texture to a material; afterwards call Invalidate on the materials that use it. |
| `Version` | `int` | `` | Changes whenever the pixels need to be uploaded again. |
| `IsDisposed` | `bool` | `` | True after Dispose. |
| `Dimension` | `TextureDimension` | `` | Structured data supplied by the consuming application. |
| `Width` | `int` | `` | Numeric value supplied by the consuming application. |
| `Height` | `int` | `` | Numeric value supplied by the consuming application. |

### `TextureColorSpace` (enum)

How the colors stored in a texture are encoded.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Linear` | `` | `0` | Data that is used as is (normals, roughness, HDR images). |
| `Srgb` | `` | `1` | sRGB-encoded colors (base color and emissive images); decoded to linear when sampled. |

### `TextureDimension` (enum)

The shape of a texture.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Texture2D` | `` | `0` |  |
| `Cube` | `` | `1` |  |
| `Texture2DArray` | `` | `2` |  |
| `Texture3D` | `` | `3` |  |

### `TextureFilter` (enum)

Texel filtering.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Nearest` | `` | `0` |  |
| `Linear` | `` | `1` |  |

### `TextureImage` (class)

Pixels in memory: 8-bit data as bytes, float formats as 32-bit floats per channel. Rows run top to bottom.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Width` | `int` | `` | Numeric value supplied by the consuming application. |
| `Height` | `int` | `` | Numeric value supplied by the consuming application. |
| `Format` | `TextureFormat` | `` | Structured data supplied by the consuming application. |
| `Data` | `Array` | `` | Collection data supplied by the consuming application. |
| `Mipmaps` | `TextureImage[]?` | `` | Smaller versions of the image, level 1 first. When set, the renderer uploads them instead of generating mipmaps (required for compressed formats). |

### `TextureMapping` (enum)

How a texture that surrounds the scene maps to directions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Uv` | `` | `0` | An ordinary texture addressed by UV coordinates. |
| `Equirectangular` | `` | `1` | A 2:1 latitude/longitude panorama. |
| `Cube` | `` | `2` | Six faces (a CubeTexture). |

### `TextureWrap` (enum)

Texture coordinate wrapping.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Repeat` | `` | `0` |  |
| `ClampToEdge` | `` | `1` |  |
| `MirroredRepeat` | `` | `2` |  |

### `ToneMapping` (enum)

How scene-referred (HDR) colors are compressed into the displayable range.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No compression: values above 1 clip. |
| `Linear` | `` | `1` | Exposure only. |
| `Reinhard` | `` | `2` |  |
| `Cineon` | `` | `3` |  |
| `AcesFilmic` | `` | `4` | The ACES filmic curve: contrasty, saturated highlights shift toward white. |
| `AgX` | `` | `5` | AgX: softer, keeps hue in bright colors. |
| `Neutral` | `` | `6` | Khronos PBR Neutral: keeps base colors true; meant for product display. |

### `Viewport3DPresentation` (enum)

How a Viewport3D delivers rendered frames to AwAUI.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `SharedSurface` | `` | `1` | Zero-copy GPU texture sharing (macOS CGL OpenGL 4.1 Core -> IOSurface -> Metal). |
| `GpuBitmap` | `` | `2` | Off-screen OpenGL GPU rendering with CPU bitmap readback. |
| `Software` | `` | `3` | Pure-managed CPU SoftwareRenderer3D fallback (headless CI / no OpenGL driver). |

## Implementation notes

Turnkey 3D model viewer wrapping Viewport3D with automatic bounding-box framing, glTF/GLB asset loading, skeletal/node animation playback (AnimationMixer), computed studio IBL &amp; lighting environment presets, soft ground shadow catcher, auto-rotation, wireframe inspection, camera reset, and click raycasting.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.
- Turnkey 3D model viewer wrapping Viewport3D with automatic bounding-box framing, glTF/GLB asset loading, skeletal/node animation playback (AnimationMixer), computed studio IBL &amp; lighting environment presets, soft ground shadow catcher, auto-rotation, wireframe inspection, camera reset, and click raycasting.

## Responsive and platform behavior

- GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.
- Turnkey 3D model viewer wrapping Viewport3D with automatic bounding-box framing, glTF/GLB asset loading, skeletal/node animation playback (AnimationMixer), computed studio IBL &amp; lighting environment presets, soft ground shadow catcher, auto-rotation, wireframe inspection, camera reset, and click raycasting.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive 3D ModelViewer — Dafeiyu

Real glTF 2.0 (.glb) character model with painted textures and three looping animations (Idle, Swim, Wave), rendered through GPU OpenGL with zero-copy Metal presentation on macOS and automatic CPU fallback. Drag to orbit, scroll to zoom, right-drag to pan, or click any part to inspect via Raycaster.

````csharp
new ModelViewer
{
    GltfBytes = dafeiyuGlbBytes,
    DefaultPreset = ModelViewerEnvironmentPreset.None,
    ToneMapping = ToneMapping.None,
    DefaultAnimation = "Idle",
    Width = 700f,
    Height = 480f,
};
````

### Lighting, PBR Materials & Ground Shadows

Polished gold metal, clearcoat red paint, and matte white ceramic demonstrate computed studio/outdoor IBL reflections, auto-rotation, and soft ground shadows.

````csharp
new ModelViewer
{
    Model = materialsGroup,
    DefaultPreset = ModelViewerEnvironmentPreset.Studio,
    ShadowIntensity = 0.35f,
    AutoRotate = true,
    Width = 700f,
    Height = 360f,
};
````

### Direct Viewport3D & OrbitControls

Low-level Viewport3D mounted directly onto a custom Scene, PerspectiveCamera, shadows, OrbitControls, and OnFrameRendering animation loop.

````csharp
var scene = new Scene();
var camera = new PerspectiveCamera(45f, 2f, 0.1f, 100f) { Position = new Vector3(3.2f, 2.6f, 4.2f) };
new Viewport3D
{
    Scene = scene,
    Camera = camera,
    Orbit = new OrbitControls(camera) { EnableDamping = true },
    OnFrameRendering = e => { box.RotateY((float)e.Elapsed.TotalSeconds * 1.2f); e.RequestNextFrame = true; },
};
````

## Related

- [Terminal](https://awaui.com/arc/components/terminal-view.md): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [PDF viewer](https://awaui.com/arc/components/pdf-viewer.md): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Audio player](https://awaui.com/arc/components/audio-player.md): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Video player](https://awaui.com/arc/components/video-player.md): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.

## Source and validation

- `src/AwA.Arc.Graphics3D/UI/ModelViewer.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
