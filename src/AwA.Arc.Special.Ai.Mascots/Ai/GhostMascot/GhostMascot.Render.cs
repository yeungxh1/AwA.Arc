using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation per-frame vector renderer for <see cref="GhostMascot"/> on AwAUI's <see cref="DrawingContext"/>,
/// matching official <c>TKCode.Arc</c>'s <c>GhostMascot.Render.cs</c> 1:1 in a 100 unit square: domed head, flared
/// sides, two-wave cubic Hermite hem with rounded corners, clipped form shade, hairline edge, expressive eyes (ovals,
/// droop, happy arcs, sleepy arcs), smile, inward spiral swirl, word-by-word writing pen &amp; line, twin four-point
/// sparkles, floating Z marks, and height-responsive ground shadow.
/// </summary>
public sealed partial class GhostMascot
{
    // The sheet at rest (drawing units, before the pose).
    private const double HeadCenterY = 42.0;
    private const double HeadRadius = 24.0;
    private const double HemBaseline = 78.0;
    private const double HemHalfWidth = 26.0;
    private const double HemCorner = 5.0;
    private const int HemSegments = 10;
    private const double BodyPivotY = 60.0;
    internal const double BodyEyeY = 45.0;
    private const double EyeSpacing = 8.5;
    private const double EyeRadiusX = 3.2;
    private const double EyeRadiusY = 4.4;
    private const int SwirlSegments = 20;
    private const float Kappa = 0.5522847498f;

    // Shared immutable geometries (allocated once for the lifetime of the process).
    private static readonly VectorPath s_star = BuildStar();
    private static readonly VectorPath s_unitCircle = new PathBuilder().AddCircle(Point.Zero, 1f).ToPath();

    // The sheet's outline: the start, the two head arcs' ends, then three points for each of the 14 curves
    // (right side, right corner, the hem's ten pieces, left corner, left side).
    private const int OutlineHem = 9;
    private const int OutlinePoints = 3 + 3 * (HemSegments + 4);

    private Point[] _outline = null!;
    private bool _outlineReady;
    private bool _bodyDirty = true;
    private VectorPath? _bodyPath;

    // Dedicated reusable PathBuilders (allocated lazily on demand; ToPathShared() is zero-array-allocation in steady state).
    private PathBuilder? _bodyBuilder;
    private PathBuilder? _happyLeftBuilder;
    private PathBuilder? _happyRightBuilder;
    private PathBuilder? _smileBuilder;
    private PathBuilder? _swirlBuilder;
    private PathBuilder? _sleepLeftBuilder;
    private PathBuilder? _sleepRightBuilder;
    private PathBuilder? _sleepZ1Builder;
    private PathBuilder? _sleepZ2Builder;

    // Swirl memoization.
    private VectorPath? _swirlPath;
    private Point _swirlCenter;
    private double _swirlRadius;
    private double _swirlTail;
    private double _swirlHead;

    // Cached resolved colors (recomputed only when tokens / tone / custom color props change).
    private Color _bodyColor;
    private Color _eyeColor;
    private Color _markColor;
    private Color _shadeColor;
    private Color _groundColor;
    private Color _hairlineColor;
    private bool _hasHairline;

    // Cached Strokes (recomputed only when size / layout changes).
    private Stroke _hairlineStroke = null!;
    private Stroke _markStroke = null!;
    private Stroke _swirlStroke = null!;
    private Stroke _shaftStroke = null!;
    private Stroke _nibStroke = null!;
    private Stroke _featureStroke = null!;
    private Stroke _sleepZStroke = null!;
    private float _lastStrokeSize = float.NaN;
    private bool _lastStrokeCompact;

    private GhostMascotLayout _layout = GhostMascotLayout.Regular;
    private bool _drawingReady;

    /// <summary>The drawing in use: compact under 56px, regular from there up.</summary>
    public GhostMascotLayout Layout => IsCompact ? GhostMascotLayout.Compact : GhostMascotLayout.Regular;

    /// <summary>The sheet's path for the pose now (test hook).</summary>
    public VectorPath BodyGeometry
    {
        get
        {
            EnsureMotion();
            return BuildOrReuseBodyPath();
        }
    }

    /// <summary>Where piece <paramref name="index"/> of the hem ends (0 is the rightmost; test hook).</summary>
    public Point HemEnd(int index)
    {
        EnsureMotion();
        return _outline[OutlineHem + 3 * index + 2];
    }

    public Color ResolvedBodyColor { get { EnsureMotion(); return _bodyColor; } }
    public Color ResolvedEyeColor { get { EnsureMotion(); return _eyeColor; } }
    public Color ResolvedMarkColor { get { EnsureMotion(); return _markColor; } }
    public Color ResolvedShadeColor { get { EnsureMotion(); return _shadeColor; } }
    public Color ResolvedGroundColor { get { EnsureMotion(); return _groundColor; } }
    public bool HasHairline { get { EnsureMotion(); return _hasHairline; } }

    private void CreateDrawing()
    {
        _outline ??= new Point[OutlinePoints];
        _drawingReady = true;
        UpdateDrawingLayout();
        UpdateColors(ArcThemeManager.PeekTokens());
        UpdateStrokes();
    }

    private static VectorPath BuildStar()
    {
        var pb = new PathBuilder { FillRule = FillRule.EvenOdd };
        pb.MoveTo(0f, -1f);
        pb.QuadTo(new Point(0.14f, -0.14f), new Point(1f, 0f));
        pb.QuadTo(new Point(0.14f, 0.14f), new Point(0f, 1f));
        pb.QuadTo(new Point(-0.14f, 0.14f), new Point(-1f, 0f));
        pb.QuadTo(new Point(-0.14f, -0.14f), new Point(0f, -1f));
        return pb.Close().ToPath();
    }

    /// <summary>Picks the drawing for the size (read once per change, not per frame).</summary>
    private void UpdateDrawingLayout()
    {
        _layout = IsCompact ? GhostMascotLayout.Compact : GhostMascotLayout.Regular;
    }

    /// <summary>Stroke weights follow the drawing (heavier in the compact one) and the hairline stays 1px at any size.</summary>
    private void UpdateStrokes()
    {
        if (!_drawingReady)
        {
            return;
        }
        float size = EffectiveSize();
        bool compact = IsCompact;
        if (_hairlineStroke is not null && _lastStrokeSize == size && _lastStrokeCompact == compact)
        {
            return;
        }
        _lastStrokeSize = size;
        _lastStrokeCompact = compact;
        var layout = _layout;
        double unit = Math.Max(0.01, size / 100.0 * layout.Frame);
        float strokeScale = (float)layout.Stroke;
        _hairlineStroke = new Stroke((float)(GhostMascotToken.HairlineWidth / unit));
        _markStroke = new Stroke(1.7f * strokeScale, StrokeCap.Round);
        _swirlStroke = new Stroke(1.7f * strokeScale, StrokeCap.Round, StrokeJoin.Round);
        _shaftStroke = new Stroke(2.8f * strokeScale, StrokeCap.Round);
        _nibStroke = new Stroke(1.1f * strokeScale, StrokeCap.Round);
        _featureStroke = new Stroke(1.6f * strokeScale, StrokeCap.Round, StrokeJoin.Round);
        _sleepZStroke = new Stroke(1.5f * strokeScale, StrokeCap.Round, StrokeJoin.Round);
    }

    /// <summary>Moves the sheet's outline to the pose now (frames and property changes, never Render).</summary>
    private void SyncOutline()
    {
        if (!_drawingReady)
        {
            return;
        }
        UpdateBodyOutline();
    }

    private void UpdateBodyOutline()
    {
        var velocity = FloatVelocity;
        // The hem trails the float: it hangs lower on the way up and lifts and flares on the way down.
        var baseline = HemBaseline - 0.33 * velocity;
        var half = HemHalfWidth + 0.25 * Math.Max(0.0, velocity);
        var amp = _pose[GhostMascotPose.HemAmp];
        var phase = IsStill ? 0.0 : _hemPhase;
        const double cx = 50.0;
        var left = cx - HeadRadius;
        var right = cx + HeadRadius;
        var at = 0;
        var moved = !_outlineReady;

        Put(new Point((float)left, (float)HeadCenterY));
        Put(new Point((float)cx, (float)(HeadCenterY - HeadRadius)));
        Put(new Point((float)right, (float)HeadCenterY));

        var xr = cx + half;
        var xl = cx - half;
        var hemRight = xr - HemCorner;
        var hemLeft = xl + HemCorner;
        var (yr, mr) = GhostMascotPose.Hem(hemRight, baseline, amp, phase);
        var (yl, ml) = GhostMascotPose.Hem(hemLeft, baseline, amp, phase);
        var sideRight = yr - HemCorner;
        var sideLeft = yl - HemCorner;

        Put(new Point((float)right, (float)(HeadCenterY + 14.0)));
        Put(new Point((float)xr, (float)(sideRight - 12.0)));
        Put(new Point((float)xr, (float)sideRight));

        // The rounded corner leaves the side going straight down and meets the hem along its slope (heading left).
        var nr = Math.Sqrt(1.0 + mr * mr);
        Put(new Point((float)xr, (float)(sideRight + 0.55 * HemCorner)));
        Put(new Point((float)(hemRight + 0.55 * HemCorner / nr), (float)(yr + 0.55 * HemCorner * mr / nr)));
        Put(new Point((float)hemRight, (float)yr));

        // The hem from right to left: cubic Hermite pieces through samples of the two waves, exact in x.
        var x0 = hemRight;
        var y0 = yr;
        var m0 = mr;
        var step = (hemLeft - hemRight) / HemSegments;
        for (var i = 0; i < HemSegments; i++)
        {
            var x1 = i == HemSegments - 1 ? hemLeft : x0 + step;
            var (y1, m1) = GhostMascotPose.Hem(x1, baseline, amp, phase);
            var h = x1 - x0;
            Put(new Point((float)(x0 + h / 3.0), (float)(y0 + m0 * h / 3.0)));
            Put(new Point((float)(x1 - h / 3.0), (float)(y1 - m1 * h / 3.0)));
            Put(new Point((float)x1, (float)y1));
            x0 = x1;
            y0 = y1;
            m0 = m1;
        }

        var nl = Math.Sqrt(1.0 + ml * ml);
        Put(new Point((float)(hemLeft - 0.55 * HemCorner / nl), (float)(yl - 0.55 * HemCorner * ml / nl)));
        Put(new Point((float)xl, (float)(sideLeft + 0.55 * HemCorner)));
        Put(new Point((float)xl, (float)sideLeft));

        Put(new Point((float)xl, (float)(sideLeft - 12.0)));
        Put(new Point((float)left, (float)(HeadCenterY + 14.0)));
        Put(new Point((float)left, (float)HeadCenterY));

        _outlineReady = true;
        if (moved)
        {
            _bodyDirty = true;
        }

        void Put(Point point)
        {
            if (_outline[at] != point)
            {
                _outline[at] = point;
                moved = true;
            }
            at++;
        }
    }

    /// <summary>The sheet's path for the outline now: two arcs over the head, then the sides, corners and hem as cubics.</summary>
    private VectorPath BuildOrReuseBodyPath()
    {
        if (!_bodyDirty && _bodyPath is not null)
        {
            return _bodyPath;
        }

        var pts = _outline;
        float cx = 50f;
        float headY = (float)HeadCenterY;
        float r = (float)HeadRadius;
        float k = r * Kappa;
        float left = cx - r;
        float right = cx + r;

        var bodyBuilder = _bodyBuilder ??= new PathBuilder { FillRule = FillRule.EvenOdd };
        bodyBuilder.Clear();
        bodyBuilder.MoveTo(pts[0]);
        // Two 90-degree clockwise circular arcs forming the domed head (matching Avalonia ArcTo).
        bodyBuilder.CubicTo(
            new Point(left, headY - k),
            new Point(cx - k, headY - r),
            pts[1]);
        bodyBuilder.CubicTo(
            new Point(cx + k, headY - r),
            new Point(right, headY - k),
            pts[2]);

        for (var i = 3; i < OutlinePoints; i += 3)
        {
            bodyBuilder.CubicTo(pts[i], pts[i + 1], pts[i + 2]);
        }
        bodyBuilder.Close();

        _bodyPath = bodyBuilder.ToPathShared();
        _bodyDirty = false;
        return _bodyPath;
    }

    /// <summary>The eyes now (body coordinates): left and right centers, their height and radii, gaze included.</summary>
    private (double Left, double Right, double Y, double RadiusX, double RadiusY) EyeGeometry(GhostMascotLayout layout)
    {
        var size = layout.EyeScale * _pose[GhostMascotPose.EyeSize];
        var spacing = EyeSpacing * (layout.EyeScale > 1.0 ? 1.08 : 1.0);
        var ox = _gazeX * 2.4 * layout.EyeScale;
        var oy = _gazeY * 2.0 * layout.EyeScale;
        var droop = _pose[GhostMascotPose.Droop];
        var y = BodyEyeY + oy + 1.2 * droop;
        var radiusY = EyeRadiusY * size * Math.Max(0.0, _pose[GhostMascotPose.EyeOpen]) * (1.0 - 0.9 * BlinkNow) * (1.0 - 0.38 * droop);
        return (50.0 - spacing + ox, 50.0 + spacing + ox, y, EyeRadiusX * size, radiusY);
    }

    /// <summary>The pen tip now, in drawing units before the framing.</summary>
    private (double X, double Y) PenTip(GhostMascotLayout layout)
    {
        var (_, pen, lift) = WritingNow;
        return (layout.LineStart + (layout.LineEnd - layout.LineStart) * pen, layout.LineY - lift);
    }

    /// <summary>Recomputes resolved sheet, eye, mark, shade, ground, and hairline colors from theme tokens and overrides.</summary>
    private void UpdateColors(ArcDesignTokens tokens)
    {
        var ghostTokens = GhostMascotToken.Resolve(tokens.IsDark);
        Color accent = tokens.Accent;
        Color accentForeground = tokens.AccentForeground;
        Color foreground = tokens.Foreground;
        Color background = tokens.Background;
        Color raised = tokens.SurfaceRaised;
        Color muted = tokens.SurfaceMuted;
        Color hairline = tokens.Border;

        Color body;
        Color eye;
        Color mark;
        switch (_tone)
        {
            case GhostMascotTone.Sheet:
                body = raised;
                eye = foreground;
                mark = accent;
                break;

            case GhostMascotTone.Muted:
                body = muted;
                eye = foreground;
                mark = accent;
                break;

            case GhostMascotTone.Ink:
            case GhostMascotTone.Neutral:
                body = foreground;
                eye = background;
                mark = foreground;
                break;

            default: // GhostMascotTone.Accent
                body = accent;
                eye = accentForeground;
                mark = accent;
                break;
        }

        _hasHairline = (_tone == GhostMascotTone.Sheet || _tone == GhostMascotTone.Muted) && !_sheetColor.HasValue;
        if (_sheetColor is { } customSheet)
        {
            body = customSheet;
            eye = Oklch.MixOklab(body, Color.Black, GhostMascotToken.EyeDarkMix);
        }
        if (_eyeColorOverride is { } customEye)
        {
            eye = customEye;
        }
        if (_markColorOverride is { } customMark)
        {
            mark = customMark;
        }

        Color shade = _shadeColorOverride
            ?? Oklch.WithAlpha(Oklch.MixOklab(body, Color.Black, 0.55), ghostTokens.ShadeOpacity);
        Color ground = _groundColorOverride
            ?? Oklch.WithAlpha(foreground, ghostTokens.GroundOpacity);

        _bodyColor = body;
        _eyeColor = eye;
        _markColor = mark;
        _shadeColor = shade;
        _groundColor = ground;
        _hairlineColor = hairline;
    }

    private void RenderMascot(DrawingContext dc, Rect bounds)
    {
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0f)
        {
            return;
        }

        var layout = Layout;
        float unit = side / 100f;
        var pivot = layout.FramePivot;
        float ox = bounds.X + (bounds.Width - side) * 0.5f;
        float oy = bounds.Y + (bounds.Height - side) * 0.5f;

        var frame =
            Matrix3x2.CreateTranslation(-pivot.X, -pivot.Y) *
            Matrix3x2.CreateScale((float)layout.Frame) *
            Matrix3x2.CreateTranslation(pivot.X, pivot.Y) *
            Matrix3x2.CreateScale(unit) *
            Matrix3x2.CreateTranslation(ox, oy);

        var motion = layout.Motion;
        var wobble = WobbleNow;
        var (bounceHopY, bounceScaleX, bounceScaleY) = BounceNow;
        var lift = (_pose[GhostMascotPose.Lift] + FloatOffset + bounceHopY) * motion;
        var shift = (_pose[GhostMascotPose.Shift] + 0.2 * wobble) * motion;
        var tilt = (float)((_pose[GhostMascotPose.Tilt] + wobble) * Math.PI / 180.0);
        var scale = (float)_pose[GhostMascotPose.Scale];
        var scaleX = scale * (float)bounceScaleX;
        var scaleY = scale * (float)bounceScaleY;

        dc.Save();
        dc.Transform(frame);

        if (layout.HasGround && _showGround)
        {
            DrawGround(dc, lift, shift);
        }

        var bodyMatrix =
            Matrix3x2.CreateTranslation(-50f, -(float)BodyPivotY) *
            Matrix3x2.CreateScale(scaleX, scaleY) *
            Matrix3x2.CreateRotation(tilt) *
            Matrix3x2.CreateTranslation(50f + (float)shift, (float)(BodyPivotY + lift));

        dc.Save();
        dc.Transform(bodyMatrix);

        float sheetOpacity = (float)Math.Clamp(_pose[GhostMascotPose.Opacity], 0.0, 1.0);
        bool useLayer = sheetOpacity < 0.999f;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions(sheetOpacity));
        }

        var body = BuildOrReuseBodyPath();
        dc.FillPath(body, _bodyColor);

        dc.Save();
        dc.ClipPath(body);
        // Keep the shade along the moving hem and right edge of the sheet.
        dc.Translate(1.2f, 3f);
        dc.FillPath(body, _shadeColor);
        dc.Translate(-2.4f, -6f);
        dc.FillPath(body, _bodyColor);
        dc.Restore();

        if (_hasHairline)
        {
            dc.StrokePath(body, _hairlineColor, _hairlineStroke);
        }

        if (useLayer)
        {
            dc.PopLayer();
        }

        DrawFace(dc, layout);
        dc.Restore();

        DrawSwirl(dc, layout, shift, lift);
        DrawSparkle(dc, layout, shift, lift);
        DrawWriting(dc, layout);
        DrawSleepZ(dc, layout, shift, lift);

        dc.Restore();
    }

    private void DrawGround(DrawingContext dc, double lift, double shift)
    {
        // The shadow shrinks and fades as the ghost rises (lift is negative going up).
        var rise = Math.Clamp(-lift, -4.0, 10.0);
        var opacity = Math.Min(1.0, Math.Clamp(1.0 - 0.06 * rise, 0.2, 1.2) * 0.85);
        var radius = (float)(19.5 * Math.Clamp(1.0 - 0.035 * rise, 0.6, 1.15));
        Color color = MultiplyAlpha(_groundColor, (float)opacity);
        DrawEllipseFast(dc, 50f + (float)(shift * 0.5), 93f, radius, 2.6f, color);
    }

    private void DrawFace(DrawingContext dc, GhostMascotLayout layout)
    {
        var (lx, rx, ey, radiusX, radiusY) = EyeGeometry(layout);
        var happy = Math.Clamp(_pose[GhostMascotPose.Happy], 0.0, 1.0);
        var sleep = Math.Clamp(_pose[GhostMascotPose.Sleep], 0.0, 1.0);
        var droop = _pose[GhostMascotPose.Droop];
        var ovalFactor = Math.Max(0.0, 1.0 - happy) * Math.Max(0.0, 1.0 - sleep);

        if (ovalFactor > 0.02 && radiusY > 0.05)
        {
            var ovalY = radiusY * ovalFactor;
            Color eyeFill = MultiplyAlpha(_eyeColor, (float)ovalFactor);
            DrawEye(dc, (float)lx, (float)ey, (float)radiusX, (float)ovalY, (float)(-16.0 * droop), eyeFill);
            DrawEye(dc, (float)rx, (float)ey, (float)radiusX, (float)ovalY, (float)(16.0 * droop), eyeFill);
        }

        if (happy > 0.02)
        {
            float arcRx = (float)(EyeRadiusX * layout.EyeScale * 1.1);
            float arcRy = (float)(EyeRadiusY * layout.EyeScale);
            Color arcColor = MultiplyAlpha(_eyeColor, (float)happy);
            dc.StrokePath(BuildHappyArc(_happyLeftBuilder ??= new(), (float)lx, (float)ey, arcRx, arcRy), arcColor, _featureStroke);
            dc.StrokePath(BuildHappyArc(_happyRightBuilder ??= new(), (float)rx, (float)ey, arcRx, arcRy), arcColor, _featureStroke);
        }

        if (sleep > 0.02)
        {
            float arcRx = (float)(EyeRadiusX * layout.EyeScale * 1.1);
            float arcRy = (float)(EyeRadiusY * layout.EyeScale * 0.65);
            Color arcColor = MultiplyAlpha(_eyeColor, (float)sleep);
            dc.StrokePath(BuildSleepArc(_sleepLeftBuilder ??= new(), (float)lx, (float)ey, arcRx, arcRy), arcColor, _featureStroke);
            dc.StrokePath(BuildSleepArc(_sleepRightBuilder ??= new(), (float)rx, (float)ey, arcRx, arcRy), arcColor, _featureStroke);
        }

        var smile = _pose[GhostMascotPose.Smile];
        if (smile > 0.02)
        {
            float mx = (float)((lx + rx) * 0.5);
            float my = (float)(ey + EyeRadiusY * layout.EyeScale + 3.0);
            float half = (float)(3.6 * Math.Min(1.25, layout.EyeScale));
            var sb = _smileBuilder ??= new();
            sb.Clear();
            sb.MoveTo(mx - half, my);
            sb.QuadTo(new Point(mx, my + (float)(3.4 * smile)), new Point(mx + half, my));
            Color smileColor = MultiplyAlpha(_eyeColor, (float)Math.Clamp(smile, 0.0, 1.0));
            dc.StrokePath(sb.ToPathShared(), smileColor, _featureStroke);
        }
    }

    private static VectorPath BuildHappyArc(PathBuilder pb, float cx, float cy, float rx, float ry)
    {
        pb.Clear();
        pb.MoveTo(cx - rx, cy + ry * 0.3f);
        pb.QuadTo(new Point(cx, cy - ry * 1.2f), new Point(cx + rx, cy + ry * 0.3f));
        return pb.ToPathShared();
    }

    private static VectorPath BuildSleepArc(PathBuilder pb, float cx, float cy, float rx, float ry)
    {
        pb.Clear();
        pb.MoveTo(cx - rx, cy - ry * 0.25f);
        pb.QuadTo(new Point(cx, cy + ry * 1.15f), new Point(cx + rx, cy - ry * 0.25f));
        return pb.ToPathShared();
    }

    private static void DrawEye(DrawingContext dc, float x, float y, float radiusX, float radiusY, float degrees, Color color)
    {
        if (MathF.Abs(degrees) < 0.05f)
        {
            DrawEllipseFast(dc, x, y, radiusX, radiusY, color);
            return;
        }
        var m =
            Matrix3x2.CreateScale(radiusX, radiusY) *
            Matrix3x2.CreateRotation(degrees * (MathF.PI / 180f)) *
            Matrix3x2.CreateTranslation(x, y);
        dc.Save();
        dc.Transform(m);
        dc.FillPath(s_unitCircle, color);
        dc.Restore();
    }

    private static void DrawEllipseFast(DrawingContext dc, float cx, float cy, float rx, float ry, Color color)
    {
        if (rx <= 0.01f || ry <= 0.01f || color.A <= 0.001f)
        {
            return;
        }
        var m = Matrix3x2.CreateScale(rx, ry) * Matrix3x2.CreateTranslation(cx, cy);
        dc.Save();
        dc.Transform(m);
        dc.FillPath(s_unitCircle, color);
        dc.Restore();
    }

    private void DrawSwirl(DrawingContext dc, GhostMascotLayout layout, double shift, double lift)
    {
        var visible = Math.Clamp(_pose[GhostMascotPose.Swirl], 0.0, 1.0);
        if (visible < 0.01)
        {
            return;
        }
        var (tail, head) = SwirlNow;
        if (head - tail < 0.004)
        {
            return;
        }
        var center = new Point(layout.SwirlCenter.X + (float)shift, layout.SwirlCenter.Y + (float)lift);
        Color color = MultiplyAlpha(_markColor, (float)visible);
        dc.StrokePath(BuildOrReuseSwirl(center, layout.SwirlRadius, tail, head), color, _swirlStroke);
    }

    private VectorPath BuildOrReuseSwirl(Point center, double radius, double tail, double head)
    {
        if (_swirlPath is not null &&
            center == _swirlCenter &&
            radius == _swirlRadius &&
            tail == _swirlTail &&
            head == _swirlHead)
        {
            return _swirlPath;
        }

        _swirlCenter = center;
        _swirlRadius = radius;
        _swirlTail = tail;
        _swirlHead = head;

        var swirlBuilder = _swirlBuilder ??= new();
        swirlBuilder.Clear();
        swirlBuilder.MoveTo(SwirlPoint(center, radius, tail));
        for (var i = 1; i <= SwirlSegments; i++)
        {
            swirlBuilder.LineTo(SwirlPoint(center, radius, tail + (head - tail) * i / SwirlSegments));
        }
        _swirlPath = swirlBuilder.ToPathShared();
        return _swirlPath;
    }

    /// <summary>A point on the swirl: <paramref name="u"/> 0 is its outer end, 1 its center (an inward spiral, 1.6 turns).</summary>
    public static Point SwirlPoint(Point center, double radius, double u)
    {
        var r = radius * (1.0 - 0.8 * u);
        var angle = -0.35 * Math.PI + u * 1.6 * 2.0 * Math.PI;
        return new Point(
            center.X + (float)(r * Math.Cos(angle)),
            center.Y + (float)(r * Math.Sin(angle)));
    }

    private void DrawSparkle(DrawingContext dc, GhostMascotLayout layout, double shift, double lift)
    {
        var visible = Math.Clamp(_pose[GhostMascotPose.Sparkle], 0.0, 1.0) * SparkleGrowNow;
        if (visible < 0.01)
        {
            return;
        }
        var grow = SparkleGrowNow;
        // The sparkle grows with a quarter turn, then twinkles slowly (full motion only).
        var turn = (float)((1.0 - grow) * Math.PI * 0.5);
        var twinkle = IsStill ? 1.0 : 1.0 + 0.12 * Math.Sin(2.0 * Math.PI * 0.7 * _clock);
        var twinkleSmall = IsStill ? 1.0 : 1.0 + 0.18 * Math.Sin(2.0 * Math.PI * 0.7 * _clock + 2.1);
        float cx = layout.SparkleCenter.X + (float)shift;
        float cy = layout.SparkleCenter.Y + (float)lift;
        float size = (float)(layout.SparkleSize * visible);

        var big =
            Matrix3x2.CreateScale(size * (float)twinkle) *
            Matrix3x2.CreateRotation(turn) *
            Matrix3x2.CreateTranslation(cx, cy);
        dc.Save();
        dc.Transform(big);
        dc.FillPath(s_star, _markColor);
        dc.Restore();

        var small =
            Matrix3x2.CreateScale(size * 0.45f * (float)twinkleSmall) *
            Matrix3x2.CreateRotation(-turn) *
            Matrix3x2.CreateTranslation(cx + (float)(layout.SparkleSize * 0.9), cy + (float)(layout.SparkleSize * 1.5));
        dc.Save();
        dc.Transform(small);
        dc.FillPath(s_star, _markColor);
        dc.Restore();
    }

    private void DrawWriting(DrawingContext dc, GhostMascotLayout layout)
    {
        var visible = Math.Clamp(_pose[GhostMascotPose.Pen], 0.0, 1.0);
        if (visible < 0.01)
        {
            return;
        }
        var (written, _, _) = WritingNow;
        var (tipX, tipY) = PenTip(layout);
        var length = layout.LineEnd - layout.LineStart;
        Color mark = MultiplyAlpha(_markColor, (float)visible);

        float lineY = (float)layout.LineY;
        for (var i = 0; i < GhostMascotPose.WordStarts.Length; i++)
        {
            var a = GhostMascotPose.WordStarts[i];
            var b = Math.Min(GhostMascotPose.WordEnds[i], written);
            if (b > a + 0.002)
            {
                // Trace each word progressively, lifting between strokes.
                Color ink = MultiplyAlpha(mark, 0.55f);
                float x0 = (float)(layout.LineStart + length * a);
                float x1 = (float)(layout.LineStart + length * b);
                var start = new Point(x0, lineY);
                for (float x = x0; x < x1; x += 0.75f)
                {
                    float next = Math.Min(x + 0.75f, x1);
                    var endPoint = new Point(next, lineY - MathF.Sin((next - x0) * 1.4f) * 1.2f);
                    dc.DrawLine(start, endPoint, ink, _markStroke);
                    start = endPoint;
                }
            }
        }

        // A tiny pen leaning up and away from its tip.
        const double dx = 0.42;
        const double dy = -0.907;
        var tip = new Point((float)tipX, (float)tipY);
        var nib = new Point((float)(tipX + dx * 2.6), (float)(tipY + dy * 2.6));
        var shaftStart = new Point((float)(nib.X + dx * 0.6), (float)(nib.Y + dy * 0.6));
        var end = new Point((float)(tipX + dx * layout.PenLength), (float)(tipY + dy * layout.PenLength));
        dc.DrawLine(tip, nib, mark, _nibStroke);
        dc.DrawLine(shaftStart, end, mark, _shaftStroke);
    }

    private void DrawSleepZ(DrawingContext dc, GhostMascotLayout layout, double shift, double lift)
    {
        var visible = Math.Clamp(_pose[GhostMascotPose.Sleep], 0.0, 1.0);
        if (visible < 0.01)
        {
            return;
        }

        float baseX = layout.SwirlCenter.X + (float)shift - 3f;
        float baseY = layout.SwirlCenter.Y + (float)lift + 6f;

        double p1 = IsStill ? 0.35 : GhostMascotPose.Frac(_clock * 0.32);
        double p2 = IsStill ? 0.72 : GhostMascotPose.Frac(_clock * 0.32 + 0.5);

        DrawSingleZ(dc, _sleepZ1Builder ??= new(), baseX, baseY, p1, 4.8f, visible);
        DrawSingleZ(dc, _sleepZ2Builder ??= new(), baseX + 5.5f, baseY - 2f, p2, 3.6f, visible * 0.85);
    }

    private void DrawSingleZ(DrawingContext dc, PathBuilder pb, float x, float y, double phase, float size, double visible)
    {
        float alpha = (float)(visible * Math.Sin(Math.PI * Math.Clamp(phase, 0.0, 1.0)));
        if (alpha < 0.02f)
        {
            return;
        }
        float rise = (float)(phase * 11.0);
        float drift = (float)(Math.Sin(phase * Math.PI * 2.0) * 1.4);
        float cx = x + drift;
        float cy = y - rise;
        float half = size * (0.75f + 0.3f * (float)phase) * 0.5f;

        pb.Clear();
        pb.MoveTo(cx - half, cy - half);
        pb.LineTo(cx + half, cy - half);
        pb.LineTo(cx - half, cy + half);
        pb.LineTo(cx + half, cy + half);

        dc.StrokePath(pb.ToPathShared(), MultiplyAlpha(_markColor, alpha), _sleepZStroke);
    }

    private static Color MultiplyAlpha(Color color, float factor)
        => new(color.R, color.G, color.B, Math.Clamp(color.A * factor, 0f, 1f));
}
