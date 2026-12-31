using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using AwA.Arc.Graphics3D;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class Graphics3DTests
{
    private static byte[] BuildMinimalTriangleGlb()
    {
        // Single equilateral-ish triangle in XY plane (3 float3 positions = 36 bytes)
        float[] verts =
        [
            -0.8f, -0.6f, 0f,
             0.8f, -0.6f, 0f,
             0.0f,  0.8f, 0f,
        ];
        byte[] bin = new byte[verts.Length * 4];
        Buffer.BlockCopy(verts, 0, bin, 0, bin.Length);

        string json = """
        {"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"mesh":0,"name":"TriangleNode"}],"meshes":[{"name":"TriMesh","primitives":[{"attributes":{"POSITION":0}}]}],"buffers":[{"byteLength":36}],"bufferViews":[{"buffer":0,"byteOffset":0,"byteLength":36,"target":34962}],"accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[-0.8,-0.6,0],"max":[0.8,0.8,0]}]}
        """;
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
        int jsonPad = (4 - (jsonBytes.Length % 4)) % 4;
        int jsonChunkLen = jsonBytes.Length + jsonPad;
        int binPad = (4 - (bin.Length % 4)) % 4;
        int binChunkLen = bin.Length + binPad;
        int totalLen = 12 + 8 + jsonChunkLen + 8 + binChunkLen;

        byte[] glb = new byte[totalLen];
        var span = glb.AsSpan();
        BinaryPrimitives.WriteUInt32LittleEndian(span[0..], 0x46546C67u); // "glTF"
        BinaryPrimitives.WriteUInt32LittleEndian(span[4..], 2u);
        BinaryPrimitives.WriteUInt32LittleEndian(span[8..], (uint)totalLen);

        int offset = 12;
        BinaryPrimitives.WriteUInt32LittleEndian(span[offset..], (uint)jsonChunkLen);
        BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 4)..], 0x4E4F534Au); // JSON
        jsonBytes.CopyTo(span[(offset + 8)..]);
        for (int i = 0; i < jsonPad; i++) span[offset + 8 + jsonBytes.Length + i] = (byte)' ';
        offset += 8 + jsonChunkLen;

        BinaryPrimitives.WriteUInt32LittleEndian(span[offset..], (uint)binChunkLen);
        BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 4)..], 0x004E4942u); // BIN\0
        bin.CopyTo(span[(offset + 8)..]);
        return glb;
    }

    [Fact]
    public void SceneRaycasterAndOrbitControls_WorkTogether()
    {
        var scene = new Scene();
        var cube = new Mesh(new BoxGeometry(2f, 2f, 2f), new StandardMaterial
        {
            Color = new ColorF(0.25f, 0.55f, 0.95f),
            Metalness = 0.2f,
            Roughness = 0.35f,
        })
        {
            Name = "HeroCube",
        };
        scene.Add(cube);

        var camera = new PerspectiveCamera(45f, 16f / 9f, 0.1f, 100f)
        {
            Position = new Vector3(0f, 0f, 6f),
        };
        camera.LookAt(Vector3.Zero);

        var orbit = new OrbitControls(camera) { EnableDamping = false };
        orbit.FitToBounds(scene.ComputeBounds(), 1.3f);
        orbit.RotateLeft(0.3f);
        orbit.Update(1f / 60f);

        var raycaster = new Raycaster();
        raycaster.SetFromCamera(new Vector2(0f, 0f), camera);
        Assert.True(raycaster.IntersectFirst(scene, out var hit));
        Assert.Same(cube, hit.Object);
        Assert.True(hit.Distance > 0f);
    }

    [Fact]
    public void GltfLoader_LoadsBinaryGlbIntoSceneGraph()
    {
        byte[] glb = BuildMinimalTriangleGlb();
        using var asset = GltfLoader.Load(glb);

        Assert.NotNull(asset.Scene);
        Assert.Single(asset.Geometries);
        Assert.Equal(3, asset.Geometries[0].VertexCount);
        Assert.NotEmpty(asset.Scene.Children);
    }

    [Fact]
    public void SoftwareRenderer3D_RasterizesPbrSceneAndWireframeIntoBitmap()
    {
        var scene = new Scene { Background = new ColorF(0.05f, 0.06f, 0.09f) };
        scene.Add(new AmbientLight(ColorF.White, 0.4f));
        scene.Add(new DirectionalLight(new ColorF(1f, 0.96f, 0.9f), 2.0f) { Position = new Vector3(4f, 6f, 5f) });
        scene.Add(new Mesh(new SphereGeometry(1.2f, 20, 14), new StandardMaterial
        {
            Color = new ColorF(0.9f, 0.32f, 0.24f),
            Metalness = 0.35f,
            Roughness = 0.28f,
        }));

        var camera = new PerspectiveCamera(45f, 4f / 3f, 0.1f, 100f) { Position = new Vector3(0f, 0.8f, 4.2f) };
        camera.LookAt(Vector3.Zero);

        var renderer = new SoftwareRenderer3D();
        using var bmp = new Bitmap(new PixelSize(240, 180), PixelFormat.Rgba8888);
        var stats = renderer.Render(scene, camera, bmp);

        Assert.Equal(1, stats.MeshesDrawn);
        Assert.True(stats.TrianglesDrawn > 100);
        Assert.True(stats.PixelsShaded > 2000);

        renderer.Wireframe = true;
        var wireStats = renderer.Render(scene, camera, bmp);
        Assert.True(wireStats.TrianglesDrawn > 100);
    }

    [Fact]
    public void Viewport3DAndModelViewer_HeadlessSoftwareRenderAndPick()
    {
        byte[] glb = BuildMinimalTriangleGlb();
        var viewer = new ModelViewer
        {
            GltfBytes = glb,
            Width = 520f,
            Height = 320f,
        };

        using var host = new MediaProtocolHost(640f, 480f);
        host.Mount(viewer);

        Assert.NotNull(host.FindBySlot("arc-model-viewer"));
        Assert.NotNull(host.FindBySlot("arc-viewport-3d"));
        Assert.True(viewer.LastStats.TrianglesDrawn >= 1);

        // Switch preset and wireframe
        viewer.SetPreset(ModelViewerEnvironmentPreset.Sunset);
        viewer.SetWireframe(true);
        host.Frame();
        Assert.Equal("sunset", host.FindBySlot("arc-model-viewer")?.GetAttribute("data-preset"));

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 100000);
    }

    private static string ResolveDafeiyuPath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "samples", "AwA.Arc.Gallery", "Assets", "Graphics3D", "Dafeiyu.glb");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Could not locate samples/AwA.Arc.Gallery/Assets/Graphics3D/Dafeiyu.glb");
    }

    [Fact]
    public void DafeiyuGlb_LoadsRealModelWithTextureAndAnimations()
    {
        string path = ResolveDafeiyuPath();
        using var asset = GltfLoader.Load(path);

        Assert.NotNull(asset.Scene);
        Assert.NotEmpty(asset.Textures);
        Assert.Equal(3, asset.Animations.Count);
        Assert.Contains(asset.Animations, a => a.Name == "Idle");
        Assert.Contains(asset.Animations, a => a.Name == "Swim");
        Assert.Contains(asset.Animations, a => a.Name == "Wave");

        var scene = new Scene();
        scene.Add(asset.Scene);
        var bounds = scene.ComputeBounds();
        Assert.False(bounds.IsEmpty);
        Assert.True(bounds.Size.Y > 0.1f);
    }

    [Fact]
    public void ModelViewer_RendersRealDafeiyuModel_AnimationsOrbitPickAndSnapshots()
    {
        byte[] glbBytes = File.ReadAllBytes(ResolveDafeiyuPath());
        RayHit? pickedHit = null;
        ModelViewer? viewer = null;
        viewer = new ModelViewer
        {
            GltfBytes = glbBytes,
            DefaultPreset = ModelViewerEnvironmentPreset.None,
            ToneMapping = ToneMapping.None,
            ShadowIntensity = 0.3f,
            DefaultAnimation = "Idle",
            ShowEnvironmentPresets = false,
            Width = 640f,
            Height = 460f,
            OnModelLoaded = () =>
            {
                viewer!.FrameFromDirection(new Vector3(0.18f, 0.06f, 1f), padding: 1.25f, saveAsDefault: true);
            },
            OnPick = hit => pickedHit = hit,
        };

        using var host = new MediaProtocolHost(720f, 560f);
        host.Mount(viewer);

        Assert.Equal(3, viewer.Animations.Count);
        Assert.True(viewer.PlayingAnimationIndex >= 0);
        Assert.True(viewer.LastStats.TrianglesDrawn > 50000, $"Expected >50k triangles drawn, got {viewer.LastStats.TrianglesDrawn}");

        using var gpuFrame = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(gpuFrame, Color.White) > 150000);

        // Verify animation switching
        Assert.True(viewer.PlayAnimation("Swim"));
        Assert.True(viewer.PlayAnimation("Wave"));
        viewer.StopAnimation();
        Assert.Equal(-1, viewer.PlayingAnimationIndex);

        // Verify orbit camera changes on drag & click raycasting hits Dafeiyu
        var camBefore = viewer.Camera.Position;
        viewer.Orbit.RotateLeft(0.6f);
        viewer.Orbit.Update(1f / 60f);
        viewer.RequestRender();
        host.Frame();
        Assert.NotEqual(camBefore, viewer.Camera.Position);

        var raycaster = new Raycaster();
        raycaster.SetFromCamera(new Vector2(0f, 0f), viewer.Camera);
        Assert.True(raycaster.IntersectFirst(viewer.Scene, out var centerHit));
        Assert.NotNull(centerHit.Object);
        Assert.False(string.IsNullOrWhiteSpace(centerHit.Object.Name));

        // Optional visual inspection snapshots when AWA_GRAPHICS3D_SHOTS_DIR is set.
        string? shotsDir = Environment.GetEnvironmentVariable("AWA_GRAPHICS3D_SHOTS_DIR");
        if (!string.IsNullOrWhiteSpace(shotsDir))
        {
            Directory.CreateDirectory(shotsDir);
            viewer.ResetView();
            host.Frame();
            using var heroShot = host.RenderBitmap(Color.White);
            File.WriteAllBytes(Path.Combine(shotsDir, "dafeiyu_gpu.png"), AwAUI.Imaging.PngCodec.Encode(heroShot));

            // Also verify CPU SoftwareRenderer3D textured output
            var swViewer = new ModelViewer
            {
                GltfBytes = glbBytes,
                DefaultPreset = ModelViewerEnvironmentPreset.None,
                ToneMapping = ToneMapping.None,
                ForceSoftwareRenderer = true,
                ShowEnvironmentPresets = false,
                Width = 480f,
                Height = 360f,
            };
            using var swHost = new MediaProtocolHost(560f, 440f);
            swHost.Mount(swViewer);
            swViewer.FrameFromDirection(new Vector3(0.18f, 0.06f, 1f), padding: 1.25f, saveAsDefault: true);
            swHost.Frame();
            using var swShot = swHost.RenderBitmap(Color.White);
            File.WriteAllBytes(Path.Combine(shotsDir, "dafeiyu_software.png"), AwAUI.Imaging.PngCodec.Encode(swShot));

            // Also snapshot the PBR Lighting showcase (gold sphere, clearcoat box, matte cone + ground shadow)
            var pbrGroup = new Group();
            pbrGroup.Add(new Mesh(new SphereGeometry(0.55f, 64, 32), new StandardMaterial { Color = ColorF.FromHex(0xf5c451), Roughness = 0.18f, Metalness = 1f })
            {
                Position = new Vector3(-1.3f, 0.55f, 0f),
            });
            pbrGroup.Add(new Mesh(new RoundedBoxGeometry(0.9f, 0.9f, 0.9f, 4, 0.12f), new PhysicalMaterial { Color = ColorF.FromHex(0xb91c1c), Roughness = 0.45f, Clearcoat = 1f, ClearcoatRoughness = 0.05f })
            {
                Position = new Vector3(0f, 0.45f, 0f),
            });
            pbrGroup.Add(new Mesh(new ConeGeometry(0.5f, 1.1f, 64), new StandardMaterial { Color = ColorF.FromHex(0xf4f4f5), Roughness = 0.85f })
            {
                Position = new Vector3(1.3f, 0.55f, 0f),
            });
            var pbrViewer = new ModelViewer
            {
                Model = pbrGroup,
                DefaultPreset = ModelViewerEnvironmentPreset.Studio,
                ShadowIntensity = 0.45f,
                Width = 640f,
                Height = 360f,
            };
            using var pbrHost = new MediaProtocolHost(720f, 460f);
            pbrHost.Mount(pbrViewer);
            using var pbrShot = pbrHost.RenderBitmap(Color.White);
            File.WriteAllBytes(Path.Combine(shotsDir, "pbr_lighting_gpu.png"), AwAUI.Imaging.PngCodec.Encode(pbrShot));
        }

        _ = pickedHit;
    }

    [Fact]
    public void SoftwareRenderer3D_IndexedProjectionMatchesExpandedGeometryAcrossDraws()
    {
        Vector3[] points =
        [
            new(-0.9f, -0.8f, 0.2f), new(0.9f, -0.8f, -0.1f),
            new(0.9f, 0.8f, 0.2f), new(-0.9f, 0.8f, -0.1f),
        ];
        ushort[] indices = [0, 1, 2, 0, 2, 3];
        var camera = new PerspectiveCamera(50f, 1.25f, 0.1f, 100f) { Position = new Vector3(0f, 0f, 3f) };
        camera.LookAt(Vector3.Zero);
        var renderer = new SoftwareRenderer3D { ToneMapping = ToneMapping.None };
        using var indexed = new Bitmap(new PixelSize(125, 100), PixelFormat.Bgra8888);
        using var expanded = new Bitmap(new PixelSize(125, 100), PixelFormat.Bgra8888);

        Scene MakeScene(BufferGeometry geometry)
        {
            var scene = new Scene();
            scene.Add(new Mesh(geometry, new BasicMaterial { Color = ColorF.White, Side = Side.Double })
                { Position = new Vector3(-0.6f, 0f, 0f) });
            scene.Add(new Mesh(geometry, new BasicMaterial { Color = ColorF.FromHex(0x1265be), Side = Side.Double })
                { Position = new Vector3(0.6f, 0.1f, 0.15f) });
            return scene;
        }

        foreach (bool largeIndices in new[] { false, true })
        {
            var geometry = new BufferGeometry().SetAttribute(BufferGeometry.Position, VertexAttribute.Float(points));
            if (largeIndices) geometry.SetIndex(Array.ConvertAll(indices, i => (uint)i));
            else geometry.SetIndex(indices);
            var plain = new BufferGeometry().SetAttribute(BufferGeometry.Position,
                VertexAttribute.Float(Array.ConvertAll(indices, i => points[i])));
            var stats = renderer.Render(MakeScene(geometry), camera, indexed);
            Assert.True(stats.PixelsShaded > 1000);
            Assert.Equal(renderer.Render(MakeScene(plain), camera, expanded), stats);
            for (int y = 0; y < indexed.Height; y++)
                Assert.True(indexed.GetRow(y).SequenceEqual(expanded.GetRow(y)), $"Mismatch at row {y}");

            points[0].Y += 0.27f;
            camera.Position += new Vector3(0.2f, 0.35f, 0f);
            camera.LookAt(Vector3.Zero);
        }
    }

    [Fact]
    public void SoftwareRenderer3D_SubpixelTriangleCanCoverExactlyOnePixelCenter()
    {
        // Map world coordinates directly to pixel coordinates. One tiny triangle
        // contains a pixel center, the other lies strictly between samples.
        Vector3[] points =
        [
            new(9.4f, 7.4f, 0f), new(9.6f, 7.4f, 0f), new(9.5f, 7.6f, 0f),
            new(2.1f, 2.1f, 0f), new(2.25f, 2.1f, 0f), new(2.15f, 2.2f, 0f),
        ];
        var scene = new Scene();
        var geometry = new BufferGeometry().SetAttribute(BufferGeometry.Position, VertexAttribute.Float(points));
        scene.Add(new Mesh(geometry, new BasicMaterial { Color = ColorF.White, Side = Side.Double }));
        var camera = new OrthographicCamera(0, 16, 16, 0, 0.1f, 10f) { Position = new Vector3(0f, 0f, 1f) };
        camera.LookAt(Vector3.Zero);
        using var bitmap = new Bitmap(new PixelSize(16, 16), PixelFormat.Rgba8888);
        var renderer = new SoftwareRenderer3D { ToneMapping = ToneMapping.None };
        var stats = renderer.Render(scene, camera, bitmap);
        Assert.Equal(2, stats.TrianglesDrawn);
        Assert.Equal(1, stats.PixelsShaded);
        Assert.Equal(255, bitmap.GetRow(8)[9 * 4]);
    }

    [Theory]
    [InlineData(TextureColorSpace.Srgb, PixelFormat.Rgba8888)]
    [InlineData(TextureColorSpace.Srgb, PixelFormat.Bgra8888)]
    [InlineData(TextureColorSpace.Linear, PixelFormat.Rgba8888)]
    [InlineData(TextureColorSpace.Linear, PixelFormat.Bgra8888)]
    public void SoftwareRenderer3D_UnlitTextureMatchesTintAndExposurePath(TextureColorSpace space, PixelFormat format)
    {
        // Include all component values. The sRGB decode/encode tables quantize
        // several dark values, so copying the source bytes would be incorrect.
        byte[] rgba = new byte[256 * 4];
        for (int i = 0; i < 256; i++)
        {
            rgba[i * 4] = (byte)i;
            rgba[i * 4 + 1] = (byte)(255 - i);
            rgba[i * 4 + 2] = (byte)(i ^ 0x5a);
            rgba[i * 4 + 3] = (byte)(i % 5 == 0 ? 0 : 255);
        }

        var texture = new Texture(new TextureImage(16, 16, rgba), space);
        var material = new BasicMaterial { Color = ColorF.White, Map = texture };
        var scene = new Scene { Background = new ColorF(0.1f, 0.2f, 0.3f) };
        scene.Add(new Mesh(new PlaneGeometry(2f, 2f), material));
        var camera = new OrthographicCamera(-1f, 1f, 1f, -1f, 0.1f, 10f) { Position = new Vector3(0f, 0f, 2f) };
        camera.LookAt(Vector3.Zero);
        var renderer = new SoftwareRenderer3D();
        using var fast = new Bitmap(new PixelSize(32, 32), format);
        using var general = new Bitmap(new PixelSize(32, 32), format);
        foreach (var tone in new[] { ToneMapping.None, ToneMapping.Linear })
        {
            renderer.ToneMapping = tone;
            material.AlphaTest = tone == ToneMapping.None ? 0f : 0.5f;
            material.Color = ColorF.White;
            renderer.Exposure = 1f;
            var actual = renderer.Render(scene, camera, fast);
            // Half the tint and double the exposure cancel exactly on the general path.
            material.Color = new ColorF(0.5f, 0.5f, 0.5f);
            renderer.Exposure = 2f;
            var expected = renderer.Render(scene, camera, general);
            Assert.Equal(expected, actual);
            Assert.InRange(actual.PixelsShaded, 700, tone == ToneMapping.None ? 1024 : 900);
            for (int y = 0; y < 32; ++y)
                Assert.True(general.GetRow(y).SequenceEqual(fast.GetRow(y)), $"Row {y} differs ({tone})");
        }
    }

    [Fact]
    public void SoftwareRenderer3D_IncrementsBitmapVersionAndSamplesTexture()
    {
        var scene = new Scene { Background = new ColorF(0.05f, 0.05f, 0.08f) };
        var tex = new Texture(TextureImage.Solid(30, 180, 240, 255), TextureColorSpace.Srgb);
        var quad = new Mesh(new PlaneGeometry(2f, 2f), new BasicMaterial { Color = ColorF.White, Map = tex });
        scene.Add(quad);

        var camera = new PerspectiveCamera(45f, 1f, 0.1f, 50f) { Position = new Vector3(0f, 0f, 3.2f) };
        camera.LookAt(Vector3.Zero);

        var renderer = new SoftwareRenderer3D { ToneMapping = ToneMapping.None };
        using var bmp = new Bitmap(new PixelSize(128, 128), PixelFormat.Rgba8888);
        long v0 = bmp.Version;
        var stats = renderer.Render(scene, camera, bmp);
        long v1 = bmp.Version;

        Assert.True(v1 > v0, "SoftwareRenderer3D must call Bitmap.Invalidate() so GPU texture caches refresh.");
        Assert.True(stats.PixelsShaded > 1000);

        var center = bmp.GetPixel(64, 64);
        Assert.True(center.B > center.R + 0.4f, $"Expected cyan-blue textured center pixel, got {center}");
    }

    [Fact]
    public void MacSurfacePresenter_CreatesIoSurfaceSlotsAndRendersDafeiyuWithZeroGlErrors()
    {
        if (!OperatingSystem.IsMacOS()) return;

        using var cgl = CglOffscreenContext.TryCreate(out var err);
        Assert.True(cgl is not null, err);

        var stubInterop = new StubIoSurfaceInterop();
        using var presenter = MacSurfacePresenter.TryCreate(cgl!, stubInterop);
        Assert.NotNull(presenter);

        using var asset = GltfLoader.Load(ResolveDafeiyuPath());
        var scene = new Scene { Background = ColorF.FromHex(0x14171f) };
        scene.Add(asset.Scene);
        var bounds = scene.ComputeBounds();
        var camera = new PerspectiveCamera(45f, 4f / 3f, 0.05f, 200f) { Position = bounds.Center + new Vector3(0.18f, 0.06f, 1f) };
        var orbit = new OrbitControls(camera) { EnableDamping = false };
        orbit.FitToBounds(bounds, 1.08f);

        cgl!.MakeCurrent();
        try
        {
            using var device = new AwA.Arc.Graphics3D.Rhi.OpenGL.GlDevice(cgl.GetProcAddress);
            using var renderer = new Renderer(device) { ToneMapping = ToneMapping.None, Samples = 4 };

            for (int frame = 0; frame < 4; frame++)
            {
                uint fbo = presenter!.BeginSlot(320, 240, out var imported);
                Assert.True(fbo != 0);
                Assert.True(imported.IsValid);
                renderer.SetSurface((nint)fbo, 320, 240);
                renderer.Render(scene, camera);
                presenter.FinishSlot();
                Assert.True(renderer.Statistics.Triangles > 50000);
            }

            Assert.Empty(device.DrainErrors());
            Assert.Equal(3, stubInterop.ImportCount);
            presenter!.Dispose();
        }
        finally
        {
            cgl.Release();
        }
    }

    private sealed class StubIoSurfaceInterop : AwAUI.Graphics.Interop.GpuInteropFeature
    {
        public int ImportCount { get; private set; }
        public override string BackendApi => "Metal";
        public override bool IsAvailable => true;
        public override IReadOnlyList<AwAUI.Graphics.Interop.ExternalGpuHandleKind> SupportedHandleKinds =>
            [AwAUI.Graphics.Interop.ExternalGpuHandleKind.IOSurface];
        public override IReadOnlyList<AwAUI.Graphics.Interop.ExternalGpuSyncKind> SupportedSyncKinds =>
            [AwAUI.Graphics.Interop.ExternalGpuSyncKind.ImplicitSameQueue];

        public override AwAUI.Graphics.Interop.ImportedGpuTexture ImportTexture(in AwAUI.Graphics.Interop.ExternalGpuTextureDesc desc)
        {
            Assert.Equal(AwAUI.Graphics.Interop.ExternalGpuHandleKind.IOSurface, desc.HandleKind);
            Assert.NotEqual(0, desc.Handle);
            Assert.False(desc.TopLeftOrigin);
            Assert.True(desc.IsPremultiplied);
            ImportCount++;
            return new StubImportedTexture(desc);
        }

        private sealed class StubImportedTexture(AwAUI.Graphics.Interop.ExternalGpuTextureDesc desc) : AwAUI.Graphics.Interop.ImportedGpuTexture
        {
            private bool _disposed;
            public override PixelSize Size => new(desc.Width, desc.Height);
            public override AwAUI.Graphics.Interop.ExternalGpuPixelFormat Format => desc.Format;
            public override bool TopLeftOrigin => desc.TopLeftOrigin;
            public override bool IsPremultiplied => desc.IsPremultiplied;
            public override bool IsValid => !_disposed;
            public override void Dispose() => _disposed = true;
        }
    }
}
