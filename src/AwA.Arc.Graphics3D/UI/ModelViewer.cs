using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Graphics3D;

public enum ModelViewerEnvironmentPreset
{
    Studio,
    Outdoor,
    Sunset,
    Neutral,
    Night,
    None,
}

/// <summary>
/// Turnkey 3D model viewer wrapping <see cref="Viewport3D"/> with automatic bounding-box framing,
/// glTF/GLB asset loading, skeletal/node animation playback (<see cref="AnimationMixer"/>),
/// computed studio IBL &amp; lighting environment presets, soft ground shadow catcher,
/// auto-rotation, wireframe inspection, camera reset, and click raycasting.
/// </summary>
public sealed partial class ModelViewer : Component
{
    private readonly State<int> _revision = new(0);
    private readonly State<bool> _wireframe = new(false);
    private readonly State<bool> _autoRotate = new(false);
    private readonly State<ModelViewerEnvironmentPreset> _preset = new(ModelViewerEnvironmentPreset.Studio);
    private readonly State<string?> _errorMessage = new((string?)null);

    private readonly Scene _scene = new();
    private readonly PerspectiveCamera _camera = new(45f, 16f / 9f, 0.05f, 500f);
    private readonly OrbitControls _orbit;
    private readonly Group _rigLights = new() { Name = "ModelViewerLights" };
    private readonly Group _modelRoot = new() { Name = "ModelViewerRoot" };
    private readonly Mesh _groundShadow;
    private readonly ShadowMaterial _shadowMaterial;
    private readonly AnimationMixer _mixer = new();

    private static CubeTexture? s_studioEnv;
    private DirectionalLight? _keyLight;
    private Object3D? _attachedModel;
    private GltfAsset? _ownedAsset;
    private ReadOnlyMemory<byte> _loadedBytes;
    private string? _loadedSource;
    private IReadOnlyList<AnimationClip> _animations = [];
    private AnimationAction? _currentAction;
    private int _playingAnimationIndex = -1;
    private ModelViewerEnvironmentPreset? _appliedPreset;
    private bool _presetOverridden;
    private bool _autoRotateInitialized;
    private bool _inBuild;
    private float _appliedShadowIntensity = -1f;
    private float _appliedEnvIntensity = -1f;
    private BoundingBox _modelBounds = BoundingBox.Empty;

    public ModelViewer()
    {
        _orbit = new OrbitControls(_camera)
        {
            EnableDamping = true,
            DampingFactor = 0.08f,
        };
        _camera.Position = new Vector3(0f, 1.5f, 4f);

        _shadowMaterial = new ShadowMaterial { Opacity = 0.35f };
        _groundShadow = new Mesh(new PlaneGeometry(1f, 1f), _shadowMaterial)
        {
            Name = "ModelViewerGround",
            ReceiveShadow = true,
            CastShadow = false,
            Visible = false,
        };
        _groundShadow.RotateX(-MathF.PI / 2f);

        _scene.Add(_rigLights);
        _scene.Add(_groundShadow);
        _scene.Add(_modelRoot);
    }

    public Object3D? Model { get; set; }
    public GltfAsset? Asset { get; set; }
    public ReadOnlyMemory<byte> GltfBytes { get; set; }
    public string? Source { get; set; }
    public ModelViewerEnvironmentPreset DefaultPreset { get; set; } = ModelViewerEnvironmentPreset.Studio;
    public ToneMapping ToneMapping { get; set; } = ToneMapping.Neutral;
    public float Exposure { get; set; } = 1.0f;
    public float EnvironmentIntensity { get; set; } = 1.0f;
    public float ShadowIntensity { get; set; } = 0.35f;
    public bool AutoRotate { get; set; }
    public float AutoRotateSpeed { get; set; } = 12f;
    public bool CameraControlsEnabled { get; set; } = true;
    public string? DefaultAnimation { get; set; }
    public bool ShowControls { get; set; } = true;
    public bool ShowEnvironmentPresets { get; set; } = true;
    public ColorF? StageColor { get; set; }
    public float Width { get; set; } = 640f;
    public float Height { get; set; } = 400f;
    public bool ForceSoftwareRenderer { get; set; }
    public Action<RayHit?>? OnPick { get; set; }
    public Action? OnModelLoaded { get; set; }
    public Action<Exception>? OnLoadFailed { get; set; }
    public Action<bool>? OnAutoRotateChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public event EventHandler? ModelLoaded;
    public event EventHandler<Exception>? LoadFailed;

    public Scene Scene => _scene;
    public PerspectiveCamera Camera => _camera;
    public OrbitControls Orbit => _orbit;
    public OrbitControls CameraControls => _orbit;
    public IReadOnlyList<AnimationClip> Animations => _animations;
    public int PlayingAnimationIndex => _playingAnimationIndex;
    public string? ErrorMessage => _errorMessage.Peek();
    public SoftwareRenderStats LastStats { get; private set; }
    public Viewport3DPresentation Presentation { get; private set; }

    protected override void OnUnmount()
    {
        StopAnimation();
        _ownedAsset?.Dispose();
        _ownedAsset = null;
        _groundShadow.Geometry.Dispose();
        _shadowMaterial.Dispose();
    }

    public void ResetCamera()
    {
        _orbit.Reset();
        if (_orbit.Distance < 1e-4f)
        {
            FitCameraToModel();
        }
        BumpRevision();
    }

    public void ResetView() => ResetCamera();

    public void SetCameraView(Vector3 position, Vector3? target = null)
    {
        var lookTarget = target ?? _orbit.Target;
        _orbit.Target = lookTarget;
        _camera.Position = position;
        _camera.LookAt(lookTarget);
        _orbit.Update(0f);
        BumpRevision();
    }

    /// <summary>Places the camera along a normalized direction vector from the model's framed center.</summary>
    public void FrameFromDirection(Vector3 direction, float padding = 1.32f, bool saveAsDefault = true)
    {
        var bounds = ComputeModelBounds();
        if (bounds.IsEmpty) return;

        var dir = direction.LengthSquared() > 1e-8f ? Vector3.Normalize(direction) : Vector3.UnitZ;
        _orbit.Target = bounds.Center;
        _camera.Position = bounds.Center + dir;
        _orbit.FitToBounds(bounds, padding);
        _camera.LookAt(_orbit.Target);
        _orbit.Update(0f);
        if (saveAsDefault)
        {
            _orbit.SaveState();
        }
        BumpRevision();
    }

    public void RequestRender() => BumpRevision();

    public void SetPreset(ModelViewerEnvironmentPreset preset)
    {
        _presetOverridden = true;
        _preset.Value = preset;
    }

    public void SetWireframe(bool enabled)
    {
        _wireframe.Value = enabled;
    }

    public void SetAutoRotate(bool enabled)
    {
        _autoRotateInitialized = true;
        _autoRotate.Value = enabled;
        _orbit.AutoRotate = enabled;
        OnAutoRotateChanged?.Invoke(enabled);
        BumpRevision();
    }

    private void BumpRevision()
    {
        if (!_inBuild)
        {
            _revision.Value = _revision.Peek() + 1;
        }
    }

    /// <summary>Loads a binary .glb or self-contained .gltf stream asynchronously.</summary>
    public async Task LoadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        try
        {
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms, cancellationToken).ConfigureAwait(false);
            var bytes = ms.ToArray();
            var asset = await GltfLoader.LoadAsync(bytes, cancellationToken: cancellationToken).ConfigureAwait(false);
            _ownedAsset?.Dispose();
            _ownedAsset = asset;
            _loadedBytes = bytes;
            _loadedSource = null;
            _errorMessage.Value = null;
            AttachModel(asset.Scene, asset.Animations);
            _revision.Value = _revision.Peek() + 1;
        }
        catch (Exception ex)
        {
            _errorMessage.Value = ex.Message;
            OnLoadFailed?.Invoke(ex);
            LoadFailed?.Invoke(this, ex);
        }
    }

    /// <summary>Plays one of <see cref="Animations"/> in a loop by index, stopping any previous clip.</summary>
    public void PlayAnimation(int index)
    {
        if ((uint)index >= (uint)_animations.Count)
        {
            StopAnimation();
            return;
        }

        if (_playingAnimationIndex == index && _currentAction is not null)
        {
            return;
        }

        _mixer.StopAllActions();
        var clip = _animations[index];
        var action = _mixer.ClipAction(clip);
        action.Reset();
        action.Loop = AnimationLoop.Repeat;
        action.Play();
        _currentAction = action;
        _playingAnimationIndex = index;
        _mixer.Update(0f);
        BumpRevision();
    }

    /// <summary>Plays a named clip from <see cref="Animations"/>, or stops animation if not found.</summary>
    public bool PlayAnimation(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            StopAnimation();
            return false;
        }

        for (int i = 0; i < _animations.Count; i++)
        {
            if (string.Equals(_animations[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                PlayAnimation(i);
                return true;
            }
        }

        StopAnimation();
        return false;
    }

    /// <summary>Stops the active animation and restores the model's rest pose.</summary>
    public void StopAnimation()
    {
        if (_playingAnimationIndex < 0 && _currentAction is null)
        {
            return;
        }

        _mixer.StopAllActions();
        _currentAction = null;
        _playingAnimationIndex = -1;
        BumpRevision();
    }

    private void SyncModel()
    {
        Object3D? desired = Model ?? Asset?.Scene;
        IReadOnlyList<AnimationClip> animations = Asset?.Animations ?? [];

        if (desired is null && !GltfBytes.IsEmpty)
        {
            if (!_loadedBytes.Equals(GltfBytes))
            {
                try
                {
                    _ownedAsset?.Dispose();
                    _ownedAsset = GltfLoader.Load(GltfBytes);
                    _loadedBytes = GltfBytes;
                    _loadedSource = null;
                    _errorMessage.Value = null;
                }
                catch (Exception ex)
                {
                    _ownedAsset = null;
                    _loadedBytes = GltfBytes;
                    _errorMessage.Value = ex.Message;
                    OnLoadFailed?.Invoke(ex);
                    LoadFailed?.Invoke(this, ex);
                }
            }
            desired = _ownedAsset?.Scene;
            animations = _ownedAsset?.Animations ?? [];
        }
        else if (desired is null && !string.IsNullOrWhiteSpace(Source))
        {
            if (!string.Equals(_loadedSource, Source, StringComparison.Ordinal))
            {
                try
                {
                    _ownedAsset?.Dispose();
                    _ownedAsset = GltfLoader.Load(Source);
                    _loadedSource = Source;
                    _loadedBytes = ReadOnlyMemory<byte>.Empty;
                    _errorMessage.Value = null;
                }
                catch (Exception ex)
                {
                    _ownedAsset = null;
                    _loadedSource = Source;
                    _errorMessage.Value = ex.Message;
                    OnLoadFailed?.Invoke(ex);
                    LoadFailed?.Invoke(this, ex);
                }
            }
            desired = _ownedAsset?.Scene;
            animations = _ownedAsset?.Animations ?? [];
        }

        if (ReferenceEquals(desired, _attachedModel))
        {
            return;
        }

        AttachModel(desired, animations);
    }

    private void AttachModel(Object3D? desired, IReadOnlyList<AnimationClip> animations)
    {
        _mixer.StopAllActions();
        _currentAction = null;
        _playingAnimationIndex = -1;

        if (_attachedModel is not null)
        {
            _modelRoot.Remove(_attachedModel);
        }

        _attachedModel = desired;
        _animations = animations;

        if (desired is not null)
        {
            desired.Traverse(node =>
            {
                if (node is Mesh mesh)
                {
                    mesh.CastShadow = true;
                    mesh.ReceiveShadow = true;
                }
            });

            _modelRoot.Add(desired);
            FitCameraToModel();

            if (!string.IsNullOrEmpty(DefaultAnimation))
            {
                PlayAnimation(DefaultAnimation);
            }

            OnModelLoaded?.Invoke();
            ModelLoaded?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            _groundShadow.Visible = false;
            _modelBounds = BoundingBox.Empty;
        }
    }

    private BoundingBox ComputeModelBounds()
    {
        if (_attachedModel is null) return BoundingBox.Empty;
        var box = BoundingBox.Empty;
        _attachedModel.TraverseVisible(node =>
        {
            if (node is Renderable r && !r.LocalBoundingBox.IsEmpty)
            {
                box.Expand(r.LocalBoundingBox.Transform(r.WorldMatrix));
            }
        });
        return box;
    }

    private void FitCameraToModel()
    {
        var bounds = ComputeModelBounds();
        _modelBounds = bounds;
        if (!bounds.IsEmpty)
        {
            var size = bounds.Size;
            float radius = MathF.Max(size.Length() * 0.5f, 0.1f);

            // Position ground shadow catcher directly beneath the model's base.
            float planeExtent = MathF.Max(radius * 6f, 4f);
            _groundShadow.Position = new Vector3(bounds.Center.X, bounds.Min.Y - 0.002f, bounds.Center.Z);
            _groundShadow.Scale = new Vector3(planeExtent, 1f, planeExtent);
            _groundShadow.Visible = ShadowIntensity > 0.001f;

            // Aim key directional shadow light toward the model center.
            if (_keyLight is not null)
            {
                _keyLight.Target = bounds.Center;
                _keyLight.Position = bounds.Center + new Vector3(radius * 1.6f, radius * 2.6f, radius * 1.8f);
                _keyLight.Shadow.OrthoSize = radius * 1.4f;
                _keyLight.Shadow.Near = MathF.Max(0.05f, radius * 0.2f);
                _keyLight.Shadow.Far = radius * 10f;
            }

            _orbit.Target = bounds.Center;
            _camera.Position = bounds.Center + new Vector3(0.38f, 0.22f, 1f);
            _orbit.MinDistance = MathF.Max(0.05f, radius * 0.45f);
            _orbit.MaxDistance = MathF.Max(10f, radius * 12f);
            _orbit.FitToBounds(bounds, 1.32f);
            _camera.LookAt(_orbit.Target);
            _orbit.Update(0f);
            _orbit.SaveState();
        }
        else
        {
            _groundShadow.Visible = false;
            _camera.Position = new Vector3(0f, 1.5f, 4f);
            _camera.LookAt(Vector3.Zero);
            _orbit.Target = Vector3.Zero;
            _orbit.SaveState();
        }
    }

    private void SyncLighting(ModelViewerEnvironmentPreset preset)
    {
        float shadowInt = Math.Clamp(ShadowIntensity, 0f, 1f);
        float envInt = Math.Clamp(EnvironmentIntensity, 0f, 5f);

        if (_appliedShadowIntensity != shadowInt)
        {
            _appliedShadowIntensity = shadowInt;
            _shadowMaterial.Opacity = shadowInt;
            _groundShadow.Visible = !_modelBounds.IsEmpty && shadowInt > 0.001f;
        }

        if (_appliedEnvIntensity != envInt)
        {
            _appliedEnvIntensity = envInt;
            _scene.EnvironmentIntensity = envInt;
        }

        if (_appliedPreset == preset)
        {
            if (StageColor.HasValue) _scene.Background = StageColor.Value;
            return;
        }

        _appliedPreset = preset;
        while (_rigLights.Children.Count > 0)
        {
            _rigLights.Remove(_rigLights.Children[^1]);
        }

        _keyLight = null;
        s_studioEnv ??= StudioEnvironment.Create(64);

        switch (preset)
        {
            case ModelViewerEnvironmentPreset.Outdoor:
                _scene.Background = StageColor ?? ColorF.FromHex(0x161b24);
                _scene.Environment = s_studioEnv;
                _scene.EnvironmentIntensity = envInt * 1.15f;
                _rigLights.Add(new HemisphereLight(ColorF.FromHex(0xcbe2ff), ColorF.FromHex(0x40382c), 0.95f));
                _keyLight = CreateKeyLight(ColorF.FromHex(0xfff1d6), 2.5f, new Vector3(4f, 7f, 4f));
                _rigLights.Add(_keyLight);
                _rigLights.Add(new DirectionalLight(ColorF.FromHex(0x88b4ff), 0.7f) { Position = new Vector3(-5f, 3f, -4f) });
                break;

            case ModelViewerEnvironmentPreset.Sunset:
                _scene.Background = StageColor ?? new ColorF(0.14f, 0.08f, 0.11f);
                _scene.Environment = s_studioEnv;
                _scene.EnvironmentIntensity = envInt * 0.9f;
                _rigLights.Add(new HemisphereLight(new ColorF(1f, 0.72f, 0.52f), new ColorF(0.18f, 0.12f, 0.22f), 0.8f));
                _keyLight = CreateKeyLight(new ColorF(1f, 0.64f, 0.38f), 2.4f, new Vector3(4f, 3.5f, 3f));
                _rigLights.Add(_keyLight);
                _rigLights.Add(new DirectionalLight(new ColorF(0.45f, 0.52f, 0.95f), 0.85f) { Position = new Vector3(-4f, 2f, -3f) });
                break;

            case ModelViewerEnvironmentPreset.Neutral:
                _scene.Background = StageColor ?? new ColorF(0.16f, 0.17f, 0.19f);
                _scene.Environment = s_studioEnv;
                _scene.EnvironmentIntensity = envInt * 0.85f;
                _rigLights.Add(new AmbientLight(ColorF.White, 0.55f));
                _keyLight = CreateKeyLight(ColorF.White, 1.8f, new Vector3(3f, 5.5f, 4f));
                _rigLights.Add(_keyLight);
                break;

            case ModelViewerEnvironmentPreset.Night:
                _scene.Background = StageColor ?? new ColorF(0.03f, 0.04f, 0.07f);
                _scene.Environment = s_studioEnv;
                _scene.EnvironmentIntensity = envInt * 0.45f;
                _rigLights.Add(new HemisphereLight(new ColorF(0.28f, 0.42f, 0.75f), new ColorF(0.04f, 0.05f, 0.08f), 0.75f));
                _keyLight = CreateKeyLight(new ColorF(0.55f, 0.78f, 1f), 2.0f, new Vector3(2.8f, 4f, 3.2f));
                _rigLights.Add(_keyLight);
                _rigLights.Add(new PointLight(new ColorF(0.95f, 0.62f, 0.4f), 1.6f) { Position = new Vector3(-2.5f, 2f, -2f) });
                break;

            case ModelViewerEnvironmentPreset.None:
                _scene.Background = StageColor ?? ColorF.FromHex(0x14171f);
                _scene.Environment = null;
                _rigLights.Add(new HemisphereLight(new ColorF(0.96f, 0.97f, 1f), new ColorF(0.26f, 0.28f, 0.34f), 0.85f));
                _keyLight = CreateKeyLight(ColorF.White, 1.5f, new Vector3(3f, 5f, 4f));
                _rigLights.Add(_keyLight);
                break;

            default: // Studio
                _scene.Background = StageColor ?? new ColorF(0.09f, 0.10f, 0.13f);
                _scene.Environment = s_studioEnv;
                _scene.EnvironmentIntensity = envInt;
                _rigLights.Add(new HemisphereLight(new ColorF(0.95f, 0.97f, 1f), new ColorF(0.22f, 0.24f, 0.28f), 0.8f));
                _keyLight = CreateKeyLight(new ColorF(1f, 0.98f, 0.94f), 2.0f, new Vector3(4f, 6f, 5f));
                _rigLights.Add(_keyLight);
                _rigLights.Add(new DirectionalLight(new ColorF(0.65f, 0.78f, 1f), 0.85f) { Position = new Vector3(-5f, 2.5f, -3f) });
                break;
        }

        if (!_modelBounds.IsEmpty && _keyLight is not null)
        {
            float radius = MathF.Max(_modelBounds.Size.Length() * 0.5f, 0.1f);
            _keyLight.Target = _modelBounds.Center;
            _keyLight.Position = _modelBounds.Center + new Vector3(radius * 1.6f, radius * 2.6f, radius * 1.8f);
            _keyLight.Shadow.OrthoSize = radius * 1.4f;
        }
    }

    private static DirectionalLight CreateKeyLight(ColorF color, float intensity, Vector3 position)
    {
        var light = new DirectionalLight(color, intensity)
        {
            Position = position,
            CastShadow = true,
        };
        light.Shadow.MapSize = 1024;
        light.Shadow.AutoFit = true;
        light.Shadow.Radius = 2.5f;
        light.Shadow.Bias = -0.0005f;
        light.Shadow.NormalBias = 0.02f;
        return light;
    }

    private void HandleFrameRendering(Viewport3DFrameEventArgs e)
    {
        if (_playingAnimationIndex >= 0 && _mixer.ScheduledActionCount > 0)
        {
            _mixer.Update((float)e.Elapsed.TotalSeconds);
            e.RequestNextFrame = true;
        }

        if (_orbit.AutoRotate)
        {
            e.RequestNextFrame = true;
        }
    }

    private void HandlePick(RayHit? hit)
    {
        if (OnPick is null) return;
        if (hit is { } h && ReferenceEquals(h.Object, _groundShadow))
        {
            OnPick(null);
            return;
        }
        OnPick(hit);
    }

    protected override Node Build()
    {
        int rev = _revision.Value;
        string? error = _errorMessage.Value;
        var preset = _presetOverridden ? _preset.Value : DefaultPreset;
        bool autoRotate = _autoRotateInitialized ? _autoRotate.Value : AutoRotate;

        _orbit.Enabled = CameraControlsEnabled;
        _orbit.AutoRotate = autoRotate;
        _orbit.AutoRotateSpeed = AutoRotateSpeed / 6f;

        _inBuild = true;
        try
        {
            SyncLighting(preset);
            SyncModel();
        }
        finally
        {
            _inBuild = false;
        }

        float w = Math.Clamp(Width, 240f, 2048f);
        float h = Math.Clamp(Height, 160f, 1536f);
        bool wire = _wireframe.Value;

        var viewport = new Viewport3D
        {
            Scene = _scene,
            Camera = _camera,
            Orbit = _orbit,
            Wireframe = wire,
            ToneMapping = ToneMapping,
            Exposure = Exposure,
            Shadows = ShadowIntensity > 0.001f,
            Samples = 4,
            Width = w,
            Height = h,
            // Keep the rounded viewport inside the panel's border. Otherwise
            // the right-hand corners overlap and require a full-size clip mask.
            Class = "max-w-full",
            ForceSoftwareRenderer = ForceSoftwareRenderer,
            RenderVersion = rev,
            OnFrameRendering = HandleFrameRendering,
            OnPick = OnPick is not null ? HandlePick : null,
            OnRendered = stats => LastStats = stats,
        };

        var stageChildren = new NodeList(2) { viewport };
        if (!string.IsNullOrEmpty(error))
        {
            stageChildren.Add(new Div
            {
                Class = "pointer-events-none absolute inset-0 flex items-center justify-center bg-black/60 p-4 text-center text-xs text-danger",
                Children = [new UIText($"Failed to load 3D model: {error}")],
            });
        }

        var stage = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", h),
            Class = "relative overflow-hidden",
            Children = stageChildren,
        };

        var children = new NodeList(2) { stage };

        if (ShowControls)
        {
            var leftButtons = new NodeList(5);
            if (ShowEnvironmentPresets)
            {
                leftButtons.Add(PresetBtn("Studio", ModelViewerEnvironmentPreset.Studio, preset));
                leftButtons.Add(PresetBtn("Outdoor", ModelViewerEnvironmentPreset.Outdoor, preset));
                leftButtons.Add(PresetBtn("Sunset", ModelViewerEnvironmentPreset.Sunset, preset));
                leftButtons.Add(PresetBtn("Night", ModelViewerEnvironmentPreset.Night, preset));
                leftButtons.Add(PresetBtn("None", ModelViewerEnvironmentPreset.None, preset));
            }
            else
            {
                leftButtons.Add(new UIText("Drag to orbit · Scroll to zoom · Right-drag to pan")
                {
                    Class = "text-xs text-muted",
                });
            }

            var bar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border bg-surface px-3 py-2 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5",
                        Children = leftButtons,
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            ActionBtn(autoRotate ? "Stop Spin" : "Auto-Rotate", () => SetAutoRotate(!autoRotate), active: autoRotate, slot: "arc-mv-autorotate"),
                            ActionBtn(wire ? "Shaded" : "Wireframe", () => _wireframe.Value = !wire, active: wire, slot: "arc-mv-wireframe"),
                            ActionBtn("Reset View", ResetCamera, slot: "arc-mv-reset"),
                        ],
                    },
                ],
            };
            bar.Attributes["data-slot"] = "arc-model-viewer-controls";
            children.Add(bar);
        }

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", w),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-model-viewer";
        root.Attributes["data-preset"] = preset.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("inline-flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting", root.Class.Text, Class);
        return root;
    }

    private UIButton PresetBtn(string label, ModelViewerEnvironmentPreset value, ModelViewerEnvironmentPreset current)
        => ActionBtn(label, () => SetPreset(value), active: value == current);

    private static UIButton ActionBtn(string label, Action onClick, bool active = false, string? slot = null)
    {
        var btn = new UIButton
        {
            Class = active
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs font-medium text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        if (slot is not null) btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
