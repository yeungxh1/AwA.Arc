using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using AwA.Arc.Graphics3D.Rhi;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Graphics3D;

public readonly record struct SoftwareRenderStats(
    int Width,
    int Height,
    int MeshesDrawn,
    int TrianglesDrawn,
    int PixelsShaded);

/// <summary>
/// Pure-managed CPU PBR software rasterizer rendering a <see cref="Scene"/> through a <see cref="Camera"/>
/// into an AwAUI <see cref="Bitmap"/> (RGBA8888 / BGRA8888) with Z-buffering, perspective-correct UV and
/// texture sampling, barycentric interpolation, metallic-roughness direct lighting (Ambient, Hemisphere,
/// Directional, Point, Spot), selectable tone mapping, and optional wireframe overlay.
/// Works reliably in headless CI environments without GPU drivers.
/// </summary>
public sealed class SoftwareRenderer3D
{
    private const int LinearLutSize = 1024;
    private static readonly float[] s_srgbToLinear = BuildSrgbToLinearLut();
    private static readonly byte[] s_linearToSrgb = BuildLinearToSrgbLut();
    private static readonly byte[] s_unlitSrgb = BuildUnlitLut(true);
    private static readonly byte[] s_unlitLinear = BuildUnlitLut(false);

    // Scratch space belongs to this renderer, not to the mesh. Every draw projects
    // from current positions and matrices, even when the same geometry is instanced.
    private ProjectedVertex[] _vertices = [];
    private float[] _depthBuffer = [];
    private readonly List<Mesh> _meshes = new();
    private readonly List<Light> _lights = new();

    public bool Wireframe { get; set; }
    public float Exposure { get; set; } = 1.0f;
    public ToneMapping ToneMapping { get; set; } = ToneMapping.AcesFilmic;
    public ColorF ClearColor { get; set; } = new(0.08f, 0.09f, 0.12f);
    public float ClearAlpha { get; set; } = 1.0f;

    public SoftwareRenderStats Render(Scene scene, Camera camera, Bitmap target)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentNullException.ThrowIfNull(camera);
        ArgumentNullException.ThrowIfNull(target);

        int width = target.Width;
        int height = target.Height;
        if (width <= 0 || height <= 0)
        {
            return default;
        }

        int pixelCount = width * height;
        if (_depthBuffer.Length < pixelCount)
        {
            _depthBuffer = new float[pixelCount];
        }
        Array.Fill(_depthBuffer, float.PositiveInfinity, 0, pixelCount);

        var bg = scene.Background ?? ClearColor;
        float bgAlpha = scene.Background.HasValue ? 1f : Math.Clamp(ClearAlpha, 0f, 1f);
        bool isBgra = target.Format == PixelFormat.Bgra8888;
        ClearTarget(target, bg, bgAlpha, isBgra);

        _meshes.Clear();
        _lights.Clear();
        CollectScene(scene);

        var viewProj = camera.ViewProjectionMatrix;
        var camPos = camera.WorldPosition;
        var toneMapping = ToneMapping;

        int trianglesDrawn = 0;
        int pixelsShaded = 0;
        int meshesDrawn = 0;

        foreach (var mesh in _meshes)
        {
            var geom = mesh.Geometry;
            var posAttr = geom?.GetAttribute(BufferGeometry.Position);
            if (geom is null || posAttr is null || posAttr.Count < 3) continue;

            var mat = scene.OverrideMaterial ?? mesh.Material;
            if (mat is { Visible: false } || mat is ShadowMaterial) continue;

            ExtractMaterial(
                mat,
                out var baseColor,
                out var emissive,
                out float metalness,
                out float roughness,
                out bool unlit,
                out var side,
                out var mapTex,
                out float alphaTest);

            var normAttr = geom.GetAttribute(BufferGeometry.Normal);
            var colAttr = mat is { VertexColors: true } ? geom.GetAttribute(BufferGeometry.Color) : null;
            var uvAttr = mapTex is not null
                ? geom.GetAttribute(mapTex.Channel == 1 ? BufferGeometry.Uv1 : BufferGeometry.Uv)
                : null;
            byte[]? mapBytes = mapTex?.Image is { Format: TextureFormat.RGBA8, Data: byte[] texBytes } ? texBytes : null;
            int mapW = mapTex?.Image?.Width ?? 0;
            int mapH = mapTex?.Image?.Height ?? 0;
            bool hasMap = mapBytes is not null && mapW > 0 && mapH > 0 && uvAttr is not null;
            bool mapSrgb = mapTex?.ColorSpace == TextureColorSpace.Srgb;
            bool mapFlipY = mapTex?.FlipY ?? true;
            var mapWrapU = mapTex?.WrapU ?? TextureWrap.Repeat;
            var mapWrapV = mapTex?.WrapV ?? TextureWrap.Repeat;
            var mapOffset = mapTex?.Offset ?? Vector2.Zero;
            var mapRepeat = mapTex?.Repeat ?? Vector2.One;

            // When there is no tint, lighting or tone curve, the output
            // component depends only on the corresponding 8-bit texel.
            byte[]? transfer = unlit && hasMap && colAttr is null && baseColor == Vector3.One
                && Exposure == 1f && toneMapping is ToneMapping.None or ToneMapping.Linear
                ? (mapSrgb ? s_unlitSrgb : s_unlitLinear) : null;
            bool drawWire = Wireframe;

            var worldMat = mesh.WorldMatrix;
            Matrix4x4 normalMat = default;
            if (!unlit)
            {
                Matrix4x4.Invert(worldMat, out var invWorld);
                normalMat = Matrix4x4.Transpose(invWorld);
            }

            var indices = geom.Index;
            int vertexCount = posAttr.Count;
            int indexCount = indices is not null ? geom.IndexCount : vertexCount;
            int drawStart = Math.Max(0, geom.DrawStart);
            int drawEnd = geom.DrawCount >= 0 ? Math.Min(indexCount, drawStart + geom.DrawCount) : indexCount;
            bool meshHadTris = false;

            // Dense indexed meshes reuse each vertex across several triangles. Project
            // once per vertex. Keep small draw ranges and large sparse meshes on demand.
            bool cache = indices is not null && vertexCount <= 65536 && drawEnd - drawStart > vertexCount;
            int required = cache ? vertexCount : 3;
            if (_vertices.Length < required)
                _vertices = new ProjectedVertex[required];
            var vertices = _vertices;
            if (cache)
            {
                for (int i = 0; i < vertexCount; i++)
                    vertices[i] = Project(posAttr.GetVector3(i), worldMat, viewProj, width, height);
            }

            var u16 = indices as ushort[];
            var u32 = indices as uint[];
            for (int t = drawStart; t + 2 < drawEnd; t += 3)
            {
                int i0, i1, i2;
                if (u16 is not null)
                {
                    i0 = u16[t]; i1 = u16[t + 1]; i2 = u16[t + 2];
                }
                else if (u32 is not null)
                {
                    i0 = (int)u32[t]; i1 = (int)u32[t + 1]; i2 = (int)u32[t + 2];
                }
                else
                {
                    i0 = t; i1 = t + 1; i2 = t + 2;
                }
                if ((uint)i0 >= (uint)vertexCount || (uint)i1 >= (uint)vertexCount || (uint)i2 >= (uint)vertexCount)
                    continue;

                // Reuse the first three slots for sparse draws. Keep the original
                // indices for normals, vertex colors and texture coordinates.
                int ia = i0, ib = i1, ic = i2;
                if (!cache)
                {
                    ia = 0; ib = 1; ic = 2;
                    vertices[0] = Project(posAttr.GetVector3(i0), worldMat, viewProj, width, height);
                    vertices[1] = Project(posAttr.GetVector3(i1), worldMat, viewProj, width, height);
                    vertices[2] = Project(posAttr.GetVector3(i2), worldMat, viewProj, width, height);
                }
                ref readonly var va = ref vertices[ia];
                ref readonly var vb = ref vertices[ib];
                ref readonly var vc = ref vertices[ic];
                if (va.InvW == 0f || vb.InvW == 0f || vc.InvW == 0f || (va.Outside & vb.Outside & vc.Outside) != 0)
                    continue;

                float sx0 = va.X, sy0 = va.Y, sx1 = vb.X, sy1 = vb.Y, sx2 = vc.X, sy2 = vc.Y;
                float invW0 = va.InvW, invW1 = vb.InvW, invW2 = vc.InvW;

                float area = EdgeFunction(sx0, sy0, sx1, sy1, sx2, sy2);
                if (MathF.Abs(area) < 1e-4f) continue;

                // In screen space (Y down), CCW world triangles have positive EdgeFunction area
                bool frontFace = area > 0f;
                if (side == Side.Front && !frontFace) continue;
                if (side == Side.Back && frontFace) continue;

                trianglesDrawn++;
                meshHadTris = true;
                if (drawWire)
                {
                    var wireCol = ToneMapToBytes(baseColor * 1.1f + emissive, toneMapping);
                    DrawLine(target, (int)sx0, (int)sy0, (int)sx1, (int)sy1, wireCol, isBgra);
                    DrawLine(target, (int)sx1, (int)sy1, (int)sx2, (int)sy2, wireCol, isBgra);
                    DrawLine(target, (int)sx2, (int)sy2, (int)sx0, (int)sy0, wireCol, isBgra);
                    pixelsShaded += 16;
                    continue;
                }

                // The rasterizer samples at pixel centers. Many projected triangles
                // in high-detail models span no sample at all. Reject them before
                // fetching normals, vertex colors or UVs. Two barycentric weights
                // may each be slightly negative, so retain that margin on both axes.
                float left = MathF.Min(sx0, MathF.Min(sx1, sx2));
                float right = MathF.Max(sx0, MathF.Max(sx1, sx2));
                float top = MathF.Min(sy0, MathF.Min(sy1, sy2));
                float bottom = MathF.Max(sy0, MathF.Max(sy1, sy2));
                const float edgeTolerance = 1e-4f;
                const float roundingMargin = 0.01f;
                float margin = roundingMargin + (2f * edgeTolerance) * MathF.Max(right - left, bottom - top);
                int minX, maxX, minY, maxY;
                if (margin < 0.5f)
                {
                    minX = Math.Max(0, (int)MathF.Ceiling(left - 0.5f - margin));
                    maxX = Math.Min(width - 1, (int)MathF.Floor(right - 0.5f + margin));
                    if (minX > maxX) continue;
                    minY = Math.Max(0, (int)MathF.Ceiling(top - 0.5f - margin));
                    maxY = Math.Min(height - 1, (int)MathF.Floor(bottom - 0.5f + margin));
                }
                else
                {
                    // Near-plane vertices can project far outside the viewport.
                    minX = Math.Clamp((int)MathF.Floor(left), 0, width - 1);
                    maxX = Math.Clamp((int)MathF.Ceiling(right), 0, width - 1);
                    minY = Math.Clamp((int)MathF.Floor(top), 0, height - 1);
                    maxY = Math.Clamp((int)MathF.Ceiling(bottom), 0, height - 1);
                }
                if (minX > maxX || minY > maxY) continue;

                Vector3 faceN = default;
                Vector3 n0 = default, n1 = default, n2 = default;
                if (!unlit)
                {
                    faceN = Vector3.Cross(vb.World - va.World, vc.World - va.World);
                    float faceLen = faceN.Length();
                    faceN = faceLen > 1e-6f ? faceN / faceLen : Vector3.UnitY;

                    n0 = normAttr is not null ? SafeNormalize(Vector3.TransformNormal(normAttr.GetVector3(i0), normalMat), faceN) : faceN;
                    n1 = normAttr is not null ? SafeNormalize(Vector3.TransformNormal(normAttr.GetVector3(i1), normalMat), faceN) : faceN;
                    n2 = normAttr is not null ? SafeNormalize(Vector3.TransformNormal(normAttr.GetVector3(i2), normalMat), faceN) : faceN;

                    if (!frontFace)
                    {
                        n0 = -n0; n1 = -n1; n2 = -n2;
                    }
                }

                Vector3 vc0 = colAttr is not null ? colAttr.GetVector3(i0) : Vector3.One;
                Vector3 vc1 = colAttr is not null ? colAttr.GetVector3(i1) : Vector3.One;
                Vector3 vc2 = colAttr is not null ? colAttr.GetVector3(i2) : Vector3.One;

                Vector2 uv0 = default, uv1 = default, uv2 = default;
                if (hasMap)
                {
                    uv0 = uvAttr!.GetVector2(i0) * invW0;
                    uv1 = uvAttr.GetVector2(i1) * invW1;
                    uv2 = uvAttr.GetVector2(i2) * invW2;
                }

                float invArea = 1f / area;
                for (int py = minY; py <= maxY; py++)
                {
                    var row = target.GetRow(py);
                    int rowOffset = py * width;
                    float y = py + 0.5f;
                    for (int px = minX; px <= maxX; px++)
                    {
                        float x = px + 0.5f;
                        float w0 = EdgeFunction(sx1, sy1, sx2, sy2, x, y) * invArea;
                        float w1 = EdgeFunction(sx2, sy2, sx0, sy0, x, y) * invArea;
                        float w2 = 1f - w0 - w1;
                        if (w0 < -edgeTolerance || w1 < -edgeTolerance || w2 < -edgeTolerance) continue;

                        float depth = w0 * va.Depth + w1 * vb.Depth + w2 * vc.Depth;
                        if (depth < 0f || depth > 1f) continue;
                        int idx = rowOffset + px;
                        if (depth >= _depthBuffer[idx]) continue;

                        Vector3 albedo = baseColor;
                        if (colAttr is not null)
                        {
                            albedo *= vc0 * w0 + vc1 * w1 + vc2 * w2;
                        }

                        if (hasMap)
                        {
                            float invW = w0 * invW0 + w1 * invW1 + w2 * invW2;
                            if (invW > 1e-8f)
                            {
                                float rec = 1f / invW;
                                float u = ((uv0.X * w0 + uv1.X * w1 + uv2.X * w2) * rec) * mapRepeat.X + mapOffset.X;
                                float v = ((uv0.Y * w0 + uv1.Y * w1 + uv2.Y * w2) * rec) * mapRepeat.Y + mapOffset.Y;
                                if (mapFlipY) v = 1f - v;

                                int texel = SampleOffset(mapW, mapH, u, v, mapWrapU, mapWrapV);
                                if (alphaTest > 0f && mapBytes![texel + 3] * (1f / 255f) < alphaTest) continue;
                                if (transfer is not null)
                                {
                                    _depthBuffer[idx] = depth;
                                    int dst = px * 4;
                                    row[dst] = transfer[mapBytes![texel + (isBgra ? 2 : 0)]];
                                    row[dst + 1] = transfer[mapBytes[texel + 1]];
                                    row[dst + 2] = transfer[mapBytes[texel + (isBgra ? 0 : 2)]];
                                    row[dst + 3] = 255;
                                    pixelsShaded++;
                                    continue;
                                }
                                albedo *= ReadRgb(mapBytes!, texel, mapSrgb);
                            }
                        }

                        _depthBuffer[idx] = depth;

                        Vector3 shaded;
                        if (unlit)
                        {
                            shaded = albedo;
                        }
                        else
                        {
                            Vector3 worldPos = va.World * w0 + vb.World * w1 + vc.World * w2;
                            Vector3 normal = SafeNormalize(n0 * w0 + n1 * w1 + n2 * w2, faceN);
                            shaded = ShadePbr(worldPos, normal, camPos, albedo, emissive, metalness, roughness);
                        }

                        var (r, g, b) = ToneMapToBytes(shaded, toneMapping);
                        int off = px * 4;
                        if (!isBgra)
                        {
                            row[off] = r;
                            row[off + 1] = g;
                            row[off + 2] = b;
                        }
                        else
                        {
                            row[off] = b;
                            row[off + 1] = g;
                            row[off + 2] = r;
                        }
                        row[off + 3] = 255;
                        pixelsShaded++;
                    }
                }
            }

            if (meshHadTris) meshesDrawn++;
        }

        scene.AcknowledgeChanges();
        target.Invalidate();
        return new SoftwareRenderStats(width, height, meshesDrawn, trianglesDrawn, pixelsShaded);
    }

    private struct ProjectedVertex
    {
        public Vector3 World;
        public float InvW, X, Y, Depth;
        public int Outside;
    }

    private static ProjectedVertex Project(Vector3 position, in Matrix4x4 world, in Matrix4x4 viewProj, int width, int height)
    {
        Vector3 p = Vector3.Transform(position, world);
        Vector4 clip = Vector4.Transform(new Vector4(p, 1f), viewProj);
        if (clip.W <= 1e-4f) return default;

        float invW = 1f / clip.W;
        float x = clip.X * invW, y = clip.Y * invW, z = clip.Z * invW;
        // Only reject a triangle when all three vertices are outside the same plane.
        int outside = (x < -1.2f ? 1 : x > 1.2f ? 2 : 0)
                    | (y < -1.2f ? 4 : y > 1.2f ? 8 : 0)
                    | (z > 1.05f ? 16 : 0);
        return new ProjectedVertex
        {
            World = p, InvW = invW, Outside = outside,
            X = (x * 0.5f + 0.5f) * width, Y = (0.5f - y * 0.5f) * height, Depth = z,
        };
    }

    private static int SampleOffset(int w, int h, float u, float v, TextureWrap wrapU, TextureWrap wrapV)
    {
        u = WrapCoord(u, wrapU);
        v = WrapCoord(v, wrapV);
        int x = Math.Clamp((int)(u * w), 0, w - 1);
        int y = Math.Clamp((int)(v * h), 0, h - 1);
        return ((y * w) + x) * 4;
    }

    private static Vector3 ReadRgb(byte[] data, int o, bool srgb)
    {
        if (srgb)
        {
            return new Vector3(s_srgbToLinear[data[o]], s_srgbToLinear[data[o + 1]], s_srgbToLinear[data[o + 2]]);
        }
        const float inv255 = 1f / 255f;
        return new Vector3(data[o] * inv255, data[o + 1] * inv255, data[o + 2] * inv255);
    }

    private static float WrapCoord(float t, TextureWrap wrap) => wrap switch
    {
        TextureWrap.ClampToEdge => Math.Clamp(t, 0f, 0.999999f),
        TextureWrap.MirroredRepeat => MathF.Abs(((t % 2f) + 2f) % 2f - 1f) is var m ? 1f - m : 0f,
        _ => t - MathF.Floor(t),
    };

    private Vector3 ShadePbr(
        Vector3 worldPos,
        Vector3 n,
        Vector3 camPos,
        Vector3 albedo,
        Vector3 emissive,
        float metalness,
        float roughness)
    {
        Vector3 v = SafeNormalize(camPos - worldPos, Vector3.UnitZ);
        float rough = Math.Clamp(roughness, 0.05f, 1f);
        float shininess = MathF.Pow(2f, (1f - rough) * 7f + 1f);
        Vector3 f0 = Vector3.Lerp(new Vector3(0.04f), albedo, metalness);
        Vector3 diffuseBase = albedo * (1f - metalness);

        Vector3 total = emissive;
        bool hasAnyLight = _lights.Count > 0;

        if (!hasAnyLight)
        {
            Vector3 keyDir = Vector3.Normalize(new Vector3(0.55f, 0.8f, 0.65f));
            float ndl = MathF.Max(0f, Vector3.Dot(n, keyDir));
            total += diffuseBase * (0.28f + 0.72f * ndl);
            return total;
        }

        for (int i = 0; i < _lights.Count; i++)
        {
            var light = _lights[i];
            Vector3 lc = new Vector3(light.Color.R, light.Color.G, light.Color.B) * light.Intensity;
            switch (light)
            {
                case AmbientLight:
                    total += albedo * lc * 0.45f;
                    break;
                case HemisphereLight hemi:
                {
                    float t = n.Y * 0.5f + 0.5f;
                    Vector3 sky = new(hemi.Color.R, hemi.Color.G, hemi.Color.B);
                    Vector3 gnd = new(hemi.GroundColor.R, hemi.GroundColor.G, hemi.GroundColor.B);
                    total += albedo * Vector3.Lerp(gnd, sky, t) * hemi.Intensity * 0.55f;
                    break;
                }
                case DirectionalLight dir:
                {
                    Vector3 l = SafeNormalize(-dir.Direction, Vector3.UnitY);
                    total += DirectLightContribution(n, v, l, lc, diffuseBase, f0, shininess, rough);
                    break;
                }
                case PointLight pt:
                {
                    Vector3 toL = pt.WorldPosition - worldPos;
                    float dist = toL.Length();
                    if (pt.Distance > 0f && dist > pt.Distance) break;
                    Vector3 l = dist > 1e-5f ? toL / dist : Vector3.UnitY;
                    float atten = 1f / (1f + 0.08f * dist * dist);
                    total += DirectLightContribution(n, v, l, lc * atten, diffuseBase, f0, shininess, rough);
                    break;
                }
                case SpotLight spot:
                {
                    Vector3 toL = spot.WorldPosition - worldPos;
                    float dist = toL.Length();
                    if (spot.Distance > 0f && dist > spot.Distance) break;
                    Vector3 l = dist > 1e-5f ? toL / dist : Vector3.UnitY;
                    float theta = Vector3.Dot(-l, SafeNormalize(spot.Direction, -Vector3.UnitY));
                    float cutoff = MathF.Cos(spot.Angle);
                    if (theta < cutoff) break;
                    float atten = 1f / (1f + 0.06f * dist * dist);
                    total += DirectLightContribution(n, v, l, lc * atten, diffuseBase, f0, shininess, rough);
                    break;
                }
            }
        }

        return total;
    }

    private static Vector3 DirectLightContribution(
        Vector3 n,
        Vector3 v,
        Vector3 l,
        Vector3 radiance,
        Vector3 diffuseBase,
        Vector3 f0,
        float shininess,
        float roughness)
    {
        float ndl = MathF.Max(0f, Vector3.Dot(n, l));
        if (ndl <= 0f) return Vector3.Zero;
        Vector3 h = SafeNormalize(l + v, n);
        float ndh = MathF.Max(0f, Vector3.Dot(n, h));
        float vdh = MathF.Max(0f, Vector3.Dot(v, h));
        float oneMinusVdh = 1f - vdh;
        float oneMinusVdh2 = oneMinusVdh * oneMinusVdh;
        float fresnelFactor = oneMinusVdh2 * oneMinusVdh2 * oneMinusVdh;
        Vector3 fresnel = f0 + (Vector3.One - f0) * fresnelFactor;
        float spec = MathF.Pow(ndh, shininess) * (1.2f - roughness * 0.8f);
        return (diffuseBase + fresnel * spec) * radiance * ndl;
    }

    private (byte R, byte G, byte B) ToneMapToBytes(Vector3 hdr, ToneMapping mode)
    {
        Vector3 c = hdr * Exposure;
        switch (mode)
        {
            case ToneMapping.None:
            case ToneMapping.Linear:
                break;
            case ToneMapping.Reinhard:
                c = c / (Vector3.One + c);
                break;
            case ToneMapping.Neutral:
            {
                // Khronos PBR Neutral approximation
                const float startCompression = 0.8f - 0.04f;
                const float desaturation = 0.15f;
                float x = MathF.Min(c.X, MathF.Min(c.Y, c.Z));
                float offset = x < 0.08f ? x - 6.25f * x * x : 0.04f;
                c -= new Vector3(offset);
                float peak = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
                if (peak >= startCompression)
                {
                    float d = 1f - startCompression;
                    float newPeak = 1f - d * d / (peak + d - startCompression);
                    c *= newPeak / peak;
                    float g = 1f - 1f / (desaturation * (peak - newPeak) + 1f);
                    c = Vector3.Lerp(c, new Vector3(newPeak), g);
                }
                break;
            }
            default:
                // ACES Filmic curve
                c = (c * (2.51f * c + new Vector3(0.03f))) / (c * (2.43f * c + new Vector3(0.59f)) + new Vector3(0.14f));
                break;
        }

        return (LinearToSrgbByte(c.X), LinearToSrgbByte(c.Y), LinearToSrgbByte(c.Z));
    }

    private static byte LinearToSrgbByte(float v)
    {
        if (v <= 0f) return 0;
        if (v >= 1f) return 255;
        return s_linearToSrgb[(int)(v * (LinearLutSize - 1) + 0.5f)];
    }

    private void CollectScene(Object3D node)
    {
        if (!node.Visible) return;
        if (node is Mesh m) _meshes.Add(m);
        else if (node is Light l) _lights.Add(l);
        for (int i = 0; i < node.Children.Count; i++)
        {
            CollectScene(node.Children[i]);
        }
    }

    private static void ExtractMaterial(
        Material? mat,
        out Vector3 baseColor,
        out Vector3 emissive,
        out float metalness,
        out float roughness,
        out bool unlit,
        out Side side,
        out Texture? map,
        out float alphaTest)
    {
        baseColor = new Vector3(0.75f, 0.78f, 0.84f);
        emissive = Vector3.Zero;
        metalness = 0.1f;
        roughness = 0.5f;
        unlit = false;
        side = Side.Front;
        map = null;
        alphaTest = 0f;

        if (mat is null) return;
        side = mat.Side;
        alphaTest = mat.AlphaTest;

        switch (mat)
        {
            case NodeMaterial nodeMat:
                baseColor = new Vector3(nodeMat.Color.R, nodeMat.Color.G, nodeMat.Color.B);
                emissive = new Vector3(nodeMat.Emissive.R, nodeMat.Emissive.G, nodeMat.Emissive.B) * nodeMat.EmissiveIntensity;
                metalness = nodeMat.Metalness;
                roughness = nodeMat.Roughness;
                map = nodeMat.Map;
                unlit = !nodeMat.Lit;
                break;
            case StandardMaterial std:
                baseColor = new Vector3(std.Color.R, std.Color.G, std.Color.B);
                emissive = new Vector3(std.Emissive.R, std.Emissive.G, std.Emissive.B) * std.EmissiveIntensity;
                metalness = std.Metalness;
                roughness = std.Roughness;
                map = std.Map;
                break;
            case LitMaterial lit:
                baseColor = new Vector3(lit.Color.R, lit.Color.G, lit.Color.B);
                emissive = new Vector3(lit.Emissive.R, lit.Emissive.G, lit.Emissive.B) * lit.EmissiveIntensity;
                map = lit.Map;
                break;
            case BasicMaterial basic:
                baseColor = new Vector3(basic.Color.R, basic.Color.G, basic.Color.B);
                map = basic.Map;
                unlit = true;
                break;
        }
    }

    private static float EdgeFunction(float ax, float ay, float bx, float by, float cx, float cy)
        => (cx - ax) * (by - ay) - (cy - ay) * (bx - ax);

    private static Vector3 SafeNormalize(Vector3 v, Vector3 fallback)
    {
        float lenSq = v.LengthSquared();
        return lenSq > 1e-8f ? v / MathF.Sqrt(lenSq) : fallback;
    }

    private static void ClearTarget(Bitmap bmp, ColorF bg, float alpha, bool isBgra)
    {
        var srgb = bg.ToSrgb();
        byte a = (byte)Math.Clamp((int)(alpha * 255f + 0.5f), 0, 255);
        byte r = (byte)Math.Clamp((int)(srgb.X * alpha * 255f + 0.5f), 0, 255);
        byte g = (byte)Math.Clamp((int)(srgb.Y * alpha * 255f + 0.5f), 0, 255);
        byte b = (byte)Math.Clamp((int)(srgb.Z * alpha * 255f + 0.5f), 0, 255);
        byte c0 = isBgra ? b : r;
        byte c2 = isBgra ? r : b;
        uint pixel = MemoryMarshal.Read<uint>(stackalloc byte[] { c0, g, c2, a });
        for (int y = 0; y < bmp.Height; y++)
            MemoryMarshal.Cast<byte, uint>(bmp.GetRow(y)[..(bmp.Width * 4)]).Fill(pixel);
    }

    private static void DrawLine(Bitmap bmp, int x0, int y0, int x1, int y1, (byte R, byte G, byte B) col, bool isBgra)
    {
        int dx = Math.Abs(x1 - x0);
        int dy = -Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int err = dx + dy;
        byte c0 = isBgra ? col.B : col.R;
        byte c2 = isBgra ? col.R : col.B;
        for (int steps = 0; steps < 4096; steps++)
        {
            if ((uint)x0 < (uint)bmp.Width && (uint)y0 < (uint)bmp.Height)
            {
                var row = bmp.GetRow(y0);
                int off = x0 * 4;
                row[off] = c0;
                row[off + 1] = col.G;
                row[off + 2] = c2;
                row[off + 3] = 255;
            }
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }

    private static byte[] BuildUnlitLut(bool srgb)
    {
        // The quantized conversion does not round-trip every dark sRGB
        // component. Compose the existing tables to preserve exact output.
        var lut = new byte[256];
        for (int i = 0; i < lut.Length; ++i)
            lut[i] = LinearToSrgbByte(srgb ? s_srgbToLinear[i] : i * (1f / 255f));
        return lut;
    }

    private static float[] BuildSrgbToLinearLut()
    {
        var lut = new float[256];
        for (int i = 0; i < 256; i++)
        {
            float s = i / 255f;
            lut[i] = s <= 0.04045f ? s / 12.92f : MathF.Pow((s + 0.055f) / 1.055f, 2.4f);
        }
        return lut;
    }

    private static byte[] BuildLinearToSrgbLut()
    {
        var lut = new byte[LinearLutSize];
        for (int i = 0; i < LinearLutSize; i++)
        {
            float c = (float)i / (LinearLutSize - 1);
            float srgb = c <= 0.0031308f ? c * 12.92f : 1.055f * MathF.Pow(c, 1f / 2.4f) - 0.055f;
            lut[i] = (byte)Math.Clamp((int)MathF.Round(srgb * 255f), 0, 255);
        }
        return lut;
    }
}
