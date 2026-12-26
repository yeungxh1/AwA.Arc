using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Text;

namespace AwA.Arc.Special;

internal sealed partial class ServerRackStageEngine
{
    public void Paint(DrawingContext dc, Rect bounds, TextEngine textEngine)
    {
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        UpdateRackHorizontalBounds(bounds.Width);

        if (_ordered.Count == 0 || _rackWidth <= 0.0)
        {
            return;
        }

        var cache = _cache ??= ServerRackRenderCache.Build(_palette);
        var textures = cache.Textures;
        var reduced = _owner.EffectiveMotionLevel != ArcMotionLevel.Full;
        var restartSec = Math.Max(0.8, _owner.RestartDuration.TotalSeconds);

        var rackTop = (float)StagePadTop;
        var rackHeight = (float)(RackTopPad + _wellHeight + PlinthMarginTop + PlinthHeight);
        var rackRect = new Rect((float)_rackLeft, rackTop, (float)_rackWidth, rackHeight);

        var camY = _cam + _bump;
        // Translate horizontally for tiny hard-stop recoil sway (<= ~0.2 deg) so the rack CTM stays strictly
        // positive-scale+translate and never forces 500+ GPU quads to fall back to CPU path rasterization.
        var swayDx = Math.Abs(_sway) > 1e-4 ? (float)(Math.Sin(_sway * Math.PI / 180.0) * rackHeight * 0.6) : 0f;
        var hasRackTransform = MathF.Abs(swayDx) > 1e-3f || Math.Abs(camY) > 1e-3;
        if (hasRackTransform)
        {
            dc.Save();
            dc.Translate(swayDx, (float)camY);
        }

        // Static chassis layer (cached DPI-independent DisplayList: floor shadow + frame + powder grain + plinth + well + cage-nut holes)
        var chassisList = EnsureChassisDisplayList(rackRect, cache);
        dc.DrawDisplayList(chassisList);

        var maxExtend = 0.0;
        for (var i = 0; i < _ordered.Count; i++)
        {
            maxExtend = Math.Max(maxExtend, ServerRackMath.Clamp(_ordered[i].S));
        }

        // Pass 1: resting units (z-index 1)
        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            if (GetUnitZLayer(st) == 1)
            {
                DrawUnit(dc, textEngine, st, cache, textures, reduced, restartSec);
            }
        }

        // Dimming veil over resting units when any drawer is pulled out (z-index 2)
        var veilStep = ServerRackRenderCache.QuantizeOpacity(maxExtend);
        if (veilStep > 0)
        {
            var wellRect = new Rect((float)_wellLeft, (float)_wellTop, (float)_wellWidth, (float)_wellHeight);
            dc.FillRoundRect(new RoundRect(wellRect, 2f), cache.VeilSteps[veilStep]);
        }

        // Pass 2: hovered/lifted units (z-index 2)
        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            if (GetUnitZLayer(st) == 2)
            {
                DrawUnit(dc, textEngine, st, cache, textures, reduced, restartSec);
            }
        }

        // Pass 3: extended / open drawer (z-index 3)
        for (var i = 0; i < _ordered.Count; i++)
        {
            var st = _ordered[i];
            if (GetUnitZLayer(st) == 3)
            {
                DrawUnit(dc, textEngine, st, cache, textures, reduced, restartSec);
            }
        }

        if (hasRackTransform)
        {
            dc.Restore();
        }

        // Top 14px & bottom 10px edge fade overlays (replaces expensive full-stage OpacityMask SaveLayer!)
        ServerRackRenderCache.FillUnitGradient(dc, new Rect(0f, 0f, bounds.Width, 14f), cache.StageFadeTopGrad);
        ServerRackRenderCache.FillUnitGradient(dc, new Rect(0f, MathF.Max(0f, bounds.Height - 10f), bounds.Width, 10f), cache.StageFadeBottomGrad);
    }

    private int GetUnitZLayer(ServerRackUnitState st)
    {
        if (st.S > 0.0005 || st.Target >= 0.5)
        {
            return 3;
        }
        var u = ServerRackMath.Clamp(st.S, 0.0, 1.4);
        var dy = st.S * _lidDepth + 2.2 * st.Hover * (1.0 - 0.6 * u) + 2.0 * st.Pop;
        return dy > 0.05 ? 2 : 1;
    }

    private DisplayList EnsureChassisDisplayList(Rect rackRect, ServerRackRenderCache cache)
    {
        var key = new ChassisCacheKey(
            _paletteVersion,
            (int)Math.Round(_rackLeft * 2.0),
            (int)Math.Round(_rackWidth * 2.0),
            (int)Math.Round(_wellHeight * 2.0),
            (int)Math.Round(_frameWidth * 2.0),
            (int)Math.Round(_uHeight * 2.0));

        if (_chassisDisplayList is not null && _chassisCacheKey == key)
        {
            return _chassisDisplayList;
        }

        using var rec = new DrawingContext(1024);
        DrawFloorShadow(rec, rackRect, cache);
        DrawChassisFrame(rec, rackRect, cache);
        DrawPlinthAndFeet(rec, rackRect, cache);
        DrawWellAndMountHoles(rec, cache);

        _chassisDisplayList = rec.Finish();
        _chassisCacheKey = key;
        return _chassisDisplayList;
    }

    private void DrawFloorShadow(DrawingContext dc, Rect rackRect, ServerRackRenderCache cache)
    {
        var alpha = _palette.Floor.A;
        if (alpha <= 0.005f)
        {
            return;
        }
        var shadowRect = new Rect(
            rackRect.X + rackRect.Width * 0.06f,
            rackRect.Bottom,
            rackRect.Width * 0.88f,
            18f);
        dc.DrawImage(cache.Textures.SoftShadowTop, shadowRect, ImageSampling.Linear, alpha);
    }

    private void DrawChassisFrame(DrawingContext dc, Rect rackRect, ServerRackRenderCache cache)
    {
        var rounded = new RoundRect(rackRect, 12f, 12f, 5f, 5f);
        ServerRackRenderCache.FillRoundUnitGradient(dc, rounded, cache.ChassisBaseGrad);

        dc.Save();
        dc.ClipRoundRect(rounded);

        // Tile 96x96 powder grain texture across chassis
        var grain = cache.Textures.PowderGrain;
        var tileW = (float)grain.Width;
        var tileH = (float)grain.Height;
        for (var ty = rackRect.Y; ty < rackRect.Bottom; ty += tileH)
        {
            for (var tx = rackRect.X; tx < rackRect.Right; tx += tileW)
            {
                dc.DrawImage(grain, new Rect(tx, ty, tileW, tileH), ImageSampling.Linear, 1f);
            }
        }

        ServerRackRenderCache.FillUnitGradient(dc, rackRect, cache.ChassisSideGrad);
        dc.FillRect(new Rect(rackRect.X, rackRect.Y, rackRect.Width, 1f), cache.ChassisTopLineColor);
        dc.Restore();

        dc.StrokeRoundRect(rounded, cache.ChassisBorderColor, cache.Stroke10);

        // Top chassis vent dots (batched FillRects recorded once into _chassisDisplayList)
        var ventLeft = rackRect.X + rackRect.Width * 0.24f;
        var ventRight = rackRect.X + rackRect.Width * 0.76f;
        var ventCy = rackRect.Y + 6f;
        Span<Rect> ventDots = stackalloc Rect[128];
        int ventDotCount = 0;
        for (var dx = ventLeft + 1.5f; dx <= ventRight - 1.5f; dx += 6f)
        {
            if (ventDotCount == ventDots.Length)
            {
                dc.FillRects(ventDots, cache.TopVentDotColor);
                ventDotCount = 0;
            }
            ventDots[ventDotCount++] = new Rect(dx - 1.1f, ventCy - 1.1f, 2.2f, 2.2f);
        }
        if (ventDotCount > 0)
        {
            dc.FillRects(ventDots[..ventDotCount], cache.TopVentDotColor);
        }
    }

    private static void DrawPlinthAndFeet(DrawingContext dc, Rect rackRect, ServerRackRenderCache cache)
    {
        dc.FillRoundRect(new RoundRect(new Rect(rackRect.X + 18f, rackRect.Bottom - 1f, 26f, 6f), 0f, 0f, 3f, 3f), cache.FootColor);
        dc.FillRoundRect(new RoundRect(new Rect(rackRect.Right - 18f - 26f, rackRect.Bottom - 1f, 26f, 6f), 0f, 0f, 3f, 3f), cache.FootColor);

        var plinthRect = new Rect(rackRect.X, rackRect.Bottom - (float)PlinthHeight, rackRect.Width, (float)PlinthHeight);
        var plinthRounded = new RoundRect(plinthRect, 0f, 0f, 5f, 5f);
        dc.FillRoundRect(plinthRounded, cache.FrameLoColor);

        dc.Save();
        dc.ClipRoundRect(plinthRounded);
        ServerRackRenderCache.FillUnitGradient(dc, plinthRect, cache.PlinthTopShadowGrad);
        dc.FillRect(new Rect(plinthRect.X, plinthRect.Y, plinthRect.Width, 1f), cache.PlinthTopLineColor);
        dc.Restore();
    }

    private void DrawWellAndMountHoles(DrawingContext dc, ServerRackRenderCache cache)
    {
        var wellRect = new Rect((float)_wellLeft, (float)_wellTop, (float)_wellWidth, (float)_wellHeight);
        var wellRounded = new RoundRect(wellRect, 2f);
        dc.FillRoundRect(wellRounded, cache.CavityColor);
        dc.StrokeRoundRect(wellRounded, cache.WellBorderColor, cache.Stroke10);

        dc.Save();
        dc.ClipRoundRect(wellRounded);
        ServerRackRenderCache.FillUnitGradient(dc, new Rect(wellRect.X, wellRect.Y, wellRect.Width, 6f), cache.CavityTopShadowGrad);
        dc.Restore();

        // Standard EIA 1/3-U cage-nut mounting holes along left & right frame posts (batched FillRects)
        var step = _uHeight / 3.0;
        var leftX = (float)(_wellLeft - _frameWidth * 0.5 - 2.0);
        var rightX = (float)(_wellLeft + _wellWidth + _frameWidth * 0.5 - 2.0);
        Span<Rect> holeRects = stackalloc Rect[128];
        Span<Rect> rimRects = stackalloc Rect[128];
        int holeCount = 0;
        for (var y = 0.0; y + step <= _wellHeight + 0.5; y += step)
        {
            if (holeCount + 2 > holeRects.Length)
            {
                dc.FillRects(holeRects[..holeCount], cache.MountHoleColor);
                dc.FillRects(rimRects[..holeCount], cache.MountHoleRimColor);
                holeCount = 0;
            }
            var holeY = (float)(_wellTop + y + (step - 3.5));
            holeRects[holeCount] = new Rect(leftX, holeY, 4f, 3f);
            rimRects[holeCount] = new Rect(leftX, holeY + 3f, 4f, 0.5f);
            holeCount++;
            holeRects[holeCount] = new Rect(rightX, holeY, 4f, 3f);
            rimRects[holeCount] = new Rect(rightX, holeY + 3f, 4f, 0.5f);
            holeCount++;
        }
        if (holeCount > 0)
        {
            dc.FillRects(holeRects[..holeCount], cache.MountHoleColor);
            dc.FillRects(rimRects[..holeCount], cache.MountHoleRimColor);
        }
    }

    private void DrawUnit(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        bool reduced,
        double restartSec)
    {
        var d = st.S;
        var u = ServerRackMath.Clamp(d, 0.0, 1.4);
        var dy = d * _lidDepth + 2.2 * st.Hover * (1.0 - 0.6 * u) + 2.0 * st.Pop;
        var scale = 1.0 + 0.026 * u + 0.005 * st.Hover - 0.008 * st.Press + 0.014 * st.Pop;
        var unitAlpha = st.Fade < 1.0 ? 0.3 + 0.7 * st.Fade : 1.0;

        bool pushedOpacity = unitAlpha < 0.995;
        if (pushedOpacity)
        {
            dc.PushLayer(new LayerOptions((float)unitAlpha));
        }

        // 1. Slot: telescopic rails + sliding lid + telemetry glass display
        if (d > 0.0005 || dy > 0.25)
        {
            DrawSlotAndLid(dc, textEngine, st, cache, textures, dy, u, reduced, restartSec);
        }

        // 2. Drawer faceplate
        var restFace = new Rect((float)_wellLeft, (float)(_wellTop + st.Top), (float)_wellWidth, (float)Math.Max(0.0, st.Height - 1.0));
        var hasTransform = Math.Abs(dy) > 1e-3 || Math.Abs(scale - 1.0) > 1e-4;
        var drawerMatrix = Matrix3x2.Identity;
        if (hasTransform)
        {
            var cx = restFace.X + restFace.Width * 0.5f;
            var cy = restFace.Y + restFace.Height * 0.5f;
            drawerMatrix = Matrix3x2.CreateScale((float)scale, (float)scale, new Vector2(cx, cy))
                * Matrix3x2.CreateTranslation(0f, (float)dy);
            dc.Save();
            dc.Transform(drawerMatrix);
        }

        if (u > 0.005)
        {
            var dropRect = new Rect(
                restFace.X + restFace.Width * 0.03f,
                restFace.Bottom - 5f + (float)(5.0 * u),
                restFace.Width * 0.94f,
                (float)(24.0 * (0.45 + u)));
            var dropAlpha = (float)(_palette.Drop.A * ServerRackMath.Clamp(u));
            if (dropAlpha > 0.005f)
            {
                dc.DrawImage(textures.SoftShadowTop, dropRect, ImageSampling.Linear, dropAlpha);
            }
        }

        DrawFaceplate(dc, textEngine, st, restFace, cache, textures, u, reduced, restartSec);

        // 3. Keyboard focus ring (only when :focus-visible)
        if (_focusedVisible && _focusedIndex == st.Index)
        {
            if (_focusedKind == ServerRackTargetKind.Unit)
            {
                dc.StrokeRoundRect(new RoundRect(restFace.Inflate(2f), 5f), cache.FocusRingColor, cache.Stroke20);
            }
            else if (_focusedKind == ServerRackTargetKind.PowerButton)
            {
                var pw = st.Size == 2 ? 20f : 16f;
                var px = restFace.X + (float)(_earWidth + _colGap) + pw * 0.5f;
                var py = restFace.Y + restFace.Height * 0.5f;
                ArcSpecialParts.StrokeCircle(dc, px, py, pw * 0.5f + 3f, cache.FocusRingColor, cache.Stroke20);
            }
        }

        if (hasTransform)
        {
            dc.Restore();
        }

        if (pushedOpacity)
        {
            dc.PopLayer();
        }
    }

    private DisplayList EnsureUnitFaceplateBase(
        TextEngine textEngine,
        ServerRackUnitState st,
        Size faceSize,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        double readoutW,
        bool compact480,
        bool compact380,
        double labelLocalX,
        double labelW,
        double nameFontSize,
        bool showRole,
        double midLocalX,
        double midW,
        double healthLocalX,
        double actLocalX)
    {
        var key = new FaceplateCacheKey(
            (int)Math.Round(faceSize.Width * 2.0),
            (int)Math.Round(faceSize.Height * 2.0),
            _paletteVersion,
            _fontVersion,
            (int)Math.Round(readoutW * 2.0),
            st.Unit.Name,
            st.Unit.Role,
            st.Kind,
            st.Size,
            compact480,
            compact380,
            (int)Math.Round(st.ScrewBase * 10.0));

        if (_faceplateCache.TryGetValue(st.Id, out var existing) && existing.Key == key)
        {
            return existing.List;
        }

        var localFace = new Rect(0f, 0f, faceSize.Width, faceSize.Height);
        var localRounded = new RoundRect(localFace, 3f);
        var cy = localFace.Height * 0.5f;

        using var rec = new DrawingContext(1024);
        rec.Save();
        rec.ClipRoundRect(localRounded);

        rec.DrawImage(textures.BrushedMetal, localFace, ImageSampling.Linear, 1f);
        DrawRackEar(rec, st, new Rect(0f, 0f, (float)_earWidth, localFace.Height), isEnd: false, cache, textures, screwDeltaOverride: 0.0);
        DrawRackEar(rec, st, new Rect(localFace.Width - (float)_earWidth, 0f, (float)_earWidth, localFace.Height), isEnd: true, cache, textures, screwDeltaOverride: 0.0);

        rec.DrawImage(textures.LedSocket, new Rect((float)healthLocalX - 3.6f, cy - 3.6f, 7.2f, 7.2f), ImageSampling.Linear, 1f);
        rec.DrawImage(textures.LedSocket, new Rect((float)actLocalX - 3.6f, cy - 3.6f, 7.2f, 7.2f), ImageSampling.Linear, 1f);

        DrawFaceLabel(rec, textEngine, st, (float)labelLocalX, 0f, localFace.Height, (float)labelW, (float)nameFontSize, showRole);

        if (midW > 10.0)
        {
            if (st.Kind == ServerRackUnitKind.Switch)
            {
                DrawSwitchPortSockets(rec, new Rect((float)midLocalX, localFace.Height * 0.16f, (float)midW, localFace.Height * 0.68f), cache);
            }
            else if (st.Kind == ServerRackUnitKind.Storage)
            {
                DrawStorageDriveBays(rec, new Rect((float)midLocalX, localFace.Height * 0.10f, (float)midW, localFace.Height * 0.80f), cache);
            }
            else if (st.Size != 2 && !compact380)
            {
                DrawVentSlots(rec, new Rect((float)midLocalX, localFace.Height * 0.22f, (float)midW, localFace.Height * 0.56f), cache);
            }
        }

        // Inset faceplate bevels
        rec.FillRect(new Rect(0f, 0f, localFace.Width, 1f), cache.BevelHiColor);
        rec.FillRect(new Rect(0f, localFace.Height - 1f, localFace.Width, 1f), cache.BevelLoColor);
        rec.FillRect(new Rect(0f, 0f, 1f, localFace.Height), cache.BevelSideColor);
        rec.FillRect(new Rect(localFace.Width - 1f, 0f, 1f, localFace.Height), cache.BevelLoColor);

        rec.Restore();

        var list = rec.Finish();
        if (existing is not null)
        {
            existing.Key = key;
            existing.List = list;
        }
        else
        {
            _faceplateCache[st.Id] = new CachedUnitFaceplate { Key = key, List = list };
        }
        return list;
    }

    private void DrawFaceplate(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        Rect face,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        double u,
        bool reduced,
        double restartSec)
    {
        var faceRounded = new RoundRect(face, 3f);
        var phase = st.GetRestartPhase(restartSec);
        var bootElapsed = phase == ServerRackRestartPhase.Boot ? st.RestartElapsed - 0.30 * restartSec : -1.0;
        var cpuNow = ServerRackMath.Clamp(ServerRackMath.SampleHead(st.Cpu, st.Phase));

        var compact480 = _containerWidth <= 480.0;
        var compact380 = _containerWidth <= 380.0;
        var pw = st.Size == 2 ? 20.0 : 16.0;
        var ctrlGap = compact380 ? 4.0 : 5.0;

        // Horizontal layout offsets relative to face.X
        var powerLocalX = _earWidth + _colGap;
        var healthLocalX = powerLocalX + pw + 3.0 + ctrlGap + 3.0;
        var actLocalX = healthLocalX + 3.0 + ctrlGap + 3.0;
        var labelLocalX = actLocalX + 3.0 + _colGap;

        var readoutMinW = compact480 ? 34.0 : (st.Size == 2 ? 46.0 : 40.0);
        var readoutPadX = compact480 ? 4.0 : 6.0;
        var (readoutText, readoutToneKind, readoutColor) = ComputeReadout(st, phase, cpuNow);
        var readoutTextLayout = string.IsNullOrEmpty(readoutText)
            ? null
            : _textCache.Get(textEngine, readoutText, (float)_typeXS, medium: true, tabular: true);
        var readoutW = Math.Max(readoutMinW, (readoutTextLayout?.Width ?? 0.0) + 2.0 * readoutPadX);
        var readoutH = ServerRackMath.Clamp(face.Height * 0.55, 16.0, 22.0);
        var readoutX = face.Right - (float)_earWidth - (float)_colGap - (float)readoutW;
        var readoutRect = new Rect(readoutX, face.Y + (face.Height - (float)readoutH) * 0.5f, (float)readoutW, (float)readoutH);

        var showRole = !string.IsNullOrWhiteSpace(st.Unit.Role) && (st.Size == 2 || !compact480);
        var nameFontSize = st.Size == 2 ? _typeSM : _typeXS;
        var nameFull = _textCache.Get(textEngine, st.Unit.Name, (float)nameFontSize, medium: true);
        var roleFull = showRole ? _textCache.Get(textEngine, st.Unit.Role!, (float)_typeXS, medium: false) : null;

        var rightBoundLocal = face.Width - _earWidth - _colGap - readoutW - _colGap;
        var availableForLabelAndMid = Math.Max(0.0, rightBoundLocal - labelLocalX);
        var desiredLabelW = Math.Max((double)nameFull.Width, roleFull?.Width ?? 0.0);
        var maxLabelW = compact380 && st.Kind == ServerRackUnitKind.Server && st.Size == 1
            ? availableForLabelAndMid
            : Math.Min(desiredLabelW, Math.Max(56.0, availableForLabelAndMid * 0.42));
        var labelW = Math.Min(desiredLabelW, maxLabelW);

        var midLocalX = labelLocalX + labelW + _colGap;
        var midW = rightBoundLocal - midLocalX;

        // 1. Replay static faceplate base DisplayList (zero allocation!)
        var faceBase = EnsureUnitFaceplateBase(
            textEngine,
            st,
            face.Size,
            cache,
            textures,
            readoutW,
            compact480,
            compact380,
            labelLocalX,
            labelW,
            nameFontSize,
            showRole,
            midLocalX,
            midW,
            healthLocalX,
            actLocalX);

        dc.Save();
        dc.Translate(face.X, face.Y);
        dc.DrawDisplayList(faceBase);
        dc.Restore();

        // 2. Dynamic per-frame faceplate overlays clipped to faceRounded
        dc.Save();
        dc.ClipRoundRect(faceRounded);

        // Moving vertical specular sheen (quantized unit-space LinearGradientBrush, zero SaveLayer)
        var rowFrac = _wellHeight > 0 ? (st.Top + st.Height * 0.5) / _wellHeight : 0.5;
        var sheenW = (float)(0.46 * face.Width);
        var sheenX = (float)(_light * face.Width * 1.25 - 0.125 * face.Width - sheenW * 0.5
            + (rowFrac - 0.5) * face.Width * 0.09
            + u * face.Width * 0.06);
        var sheenOpacity = ServerRackMath.Clamp(0.5 + (1.0 - rowFrac) * 0.22 + 0.3 * u + 0.25 * st.Hover + 0.5 * st.Pop);
        var sheenStep = ServerRackRenderCache.QuantizeOpacity(sheenOpacity);
        if (sheenStep > 0)
        {
            ServerRackRenderCache.FillUnitGradient(dc, new Rect(face.X + sheenX, face.Y, sheenW, face.Height), cache.SpecularSheenGradSteps[sheenStep]);
        }

        // Redraw rack ears only when thumbscrews are actively turned (open/opening drawer)
        if (Math.Abs(st.Screw) > 0.05)
        {
            DrawRackEar(dc, st, new Rect(face.X, face.Y, (float)_earWidth, face.Height), isEnd: false, cache, textures);
            DrawRackEar(dc, st, new Rect(face.Right - (float)_earWidth, face.Y, (float)_earWidth, face.Height), isEnd: true, cache, textures);
        }

        var powerCx = face.X + (float)(powerLocalX + pw * 0.5);
        var powerCy = face.Y + face.Height * 0.5f;
        var ringLamp = bootElapsed >= 0.0 && !reduced ? ServerRackMath.SinPulse(bootElapsed / 0.20) : 0.0;
        var ringOpacity = ServerRackMath.Clamp(Math.Max(Math.Max(0.85 * st.Power, st.Ring), ringLamp));
        DrawPowerButton(dc, st, powerCx, powerCy, (float)pw, (float)ringOpacity, cache, textures);

        // Health LED
        var (healthKind, healthOpacity) = ComputeHealthLed(st, phase, reduced);
        var healthLamp = bootElapsed >= 0.0 && !reduced ? ServerRackMath.SinPulse((bootElapsed - 0.035) / 0.20) : 0.0;
        var healthFinal = ServerRackMath.Clamp(Math.Max(healthOpacity, healthLamp));
        var waveBoost = 0.0;
        if (_waveActive && !reduced)
        {
            var dist = Math.Abs(st.Index - _waveOrigin);
            waveBoost = ServerRackMath.SinPulse((_waveTime - 0.07 * dist) / 0.45) * (dist == 0 ? 1.0 : 0.7);
        }
        var healthSprite = healthKind switch
        {
            1 => textures.LedGlowWarn,
            2 => textures.LedGlowAct,
            _ => textures.LedGlowOk,
        };
        DrawLed(dc, face.X + (float)healthLocalX, powerCy, healthSprite, (float)healthFinal, (float)(1.0 + 0.9 * waveBoost), st.BloomElapsed, cache);

        // Activity LED
        var actBase = reduced
            ? (phase == ServerRackRestartPhase.Off ? 0.0 : (0.3 + 0.6 * cpuNow) * st.Power)
            : st.Act * st.Power;
        var actLamp = bootElapsed >= 0.0 && !reduced ? ServerRackMath.SinPulse((bootElapsed - 0.070) / 0.20) : 0.0;
        var actOpacity = ServerRackMath.Clamp(Math.Max(actBase, actLamp));
        DrawLed(dc, face.X + (float)actLocalX, powerCy, textures.LedGlowAct, (float)actOpacity, 1f, -1.0, cache);

        // Right-aligned recessed LCD readout
        DrawReadout(dc, readoutRect, readoutTextLayout, readoutColor, readoutToneKind, (float)ServerRackMath.Clamp(0.2 + 0.8 * st.Power), cache);

        // Dynamic middle hardware graphic
        var midX = face.X + (float)midLocalX;
        if (midW > 10.0)
        {
            if (st.Kind == ServerRackUnitKind.Switch)
            {
                var switchRect = new Rect(midX, face.Y + face.Height * 0.16f, (float)midW, face.Height * 0.68f);
                DrawSwitchPortLeds(dc, st, switchRect, reduced, bootElapsed, cache);
            }
            else if (st.Kind == ServerRackUnitKind.Storage)
            {
                var storageRect = new Rect(midX, face.Y + face.Height * 0.10f, (float)midW, face.Height * 0.80f);
                DrawStorageDriveLeds(dc, st, storageRect, reduced, bootElapsed, cache);
            }
            else if (st.Size == 2)
            {
                DrawFanGrille(dc, st, new Rect(midX, face.Y + face.Height * 0.12f, (float)midW, face.Height * 0.76f), cache, textures, reduced);
            }
        }

        // Recovery celebration light sweep glint
        if (st.GlintElapsed >= 0.0 && st.GlintElapsed < 1.0)
        {
            var gp = ServerRackMath.CubicBezier(0.3, 0.6, 0.2, 1.0, st.GlintElapsed);
            double gAlpha;
            if (st.GlintElapsed < 0.22)
            {
                gAlpha = st.GlintElapsed / 0.22;
            }
            else if (st.GlintElapsed < 0.72)
            {
                gAlpha = 1.0 - 0.1 * ((st.GlintElapsed - 0.22) / 0.50);
            }
            else
            {
                gAlpha = 0.9 * (1.0 - (st.GlintElapsed - 0.72) / 0.28);
            }

            var gStep = ServerRackRenderCache.QuantizeOpacity(gAlpha);
            if (gStep > 0)
            {
                var glintW = face.Width * 0.38f;
                var tx = (float)((-1.10 + 3.90 * gp) * glintW);
                var glintH = face.Height * 1.4f;
                var skewRad = (float)(-18.0 * Math.PI / 180.0);
                var skewMatrix = new Matrix3x2(1f, 0f, MathF.Tan(skewRad), 1f, face.X + tx, face.Y - face.Height * 0.2f);

                dc.Save();
                dc.Transform(skewMatrix);
                ServerRackRenderCache.FillUnitGradient(dc, new Rect(0f, 0f, glintW, glintH), cache.GlintSweepGradSteps[gStep]);
                dc.Restore();
            }
        }

        dc.Restore();
    }

    private void DrawRackEar(
        DrawingContext dc,
        ServerRackUnitState st,
        Rect earRect,
        bool isEnd,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        double? screwDeltaOverride = null)
    {
        ServerRackRenderCache.FillUnitGradient(dc, earRect, isEnd ? cache.EarEndGrad : cache.EarStartGrad);

        if (!isEnd)
        {
            dc.FillRect(new Rect(earRect.Right - 1f, earRect.Y, 1f, earRect.Height), cache.CreaseLoColor);
            dc.FillRect(new Rect(earRect.Right - 2f, earRect.Y, 1f, earRect.Height), cache.CreaseHiColor);
        }
        else
        {
            dc.FillRect(new Rect(earRect.X, earRect.Y, 1f, earRect.Height), cache.CreaseLoColor);
            dc.FillRect(new Rect(earRect.X + 1f, earRect.Y, 1f, earRect.Height), cache.CreaseHiColor);
        }

        var cx = earRect.X + earRect.Width * 0.5f;
        if (st.Size == 2)
        {
            var handleH = earRect.Height * 0.36f;
            var freeSpace = MathF.Max(0f, earRect.Height - 2f * (float)_screwSize - handleH);
            var gap = freeSpace / 4f;
            var topScrewCy = earRect.Y + gap + (float)_screwSize * 0.5f;
            var handleTop = earRect.Y + 2f * gap + (float)_screwSize;
            var botScrewCy = handleTop + handleH + gap + (float)_screwSize * 0.5f;

            DrawThumbscrew(dc, st, isEnd ? 2 : 0, cx, topScrewCy, cache, textures, screwDeltaOverride);
            DrawPullHandle(dc, new Rect(cx - (float)_handleWidth * 0.5f, handleTop, (float)_handleWidth, handleH), cache);
            DrawThumbscrew(dc, st, isEnd ? 3 : 1, cx, botScrewCy, cache, textures, screwDeltaOverride);
        }
        else
        {
            DrawThumbscrew(dc, st, isEnd ? 1 : 0, cx, earRect.Y + earRect.Height * 0.5f, cache, textures, screwDeltaOverride);
        }
    }

    private void DrawThumbscrew(
        DrawingContext dc,
        ServerRackUnitState st,
        int screwIndex,
        float cx,
        float cy,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        double? screwDeltaOverride = null)
    {
        var r = (float)_screwSize * 0.5f;
        var dst = new Rect(cx - r, cy - r, (float)_screwSize, (float)_screwSize);
        ArcSpecialParts.DrawCircle(dc, cx, cy + 1f, r + 0.5f, cache.DropBlackColor);

        var angleDeg = st.ScrewBase + 67.0 * screwIndex + (screwDeltaOverride ?? st.Screw);
        var wrapped = ((angleDeg % ServerRackTextureSet.ScrewPeriodDeg) + ServerRackTextureSet.ScrewPeriodDeg) % ServerRackTextureSet.ScrewPeriodDeg;
        var frame = (int)(wrapped / ServerRackTextureSet.ScrewPeriodDeg * ServerRackTextureSet.ScrewStripFrames) % ServerRackTextureSet.ScrewStripFrames;
        const float framePx = ServerRackTextureSet.ScrewStripFrameSize;
        var src = new Rect(frame * framePx, 0f, framePx, framePx);
        dc.DrawImage(textures.ScrewHeadStrip, src, dst, ImageSampling.Linear, 1f);

        // Fixed specular dome overlay (single pre-baked sprite)
        dc.DrawImage(textures.ScrewDomeOverlay, dst, ImageSampling.Linear, 1f);
    }

    private static void DrawPullHandle(DrawingContext dc, Rect rect, ServerRackRenderCache cache)
    {
        dc.FillRoundRect(new RoundRect(rect.Offset(0.8f, 1.0f), 3f), cache.HandleShadowColor);
        ServerRackRenderCache.FillRoundUnitGradient(dc, new RoundRect(rect, 3f), cache.HandleGrad);
    }

    private static void DrawPowerButton(
        DrawingContext dc,
        ServerRackUnitState st,
        float cx,
        float cy,
        float pw,
        float ringOpacity,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures)
    {
        var r = pw * 0.5f;
        var scale = (float)st.PowerScale;
        var scaled = MathF.Abs(scale - 1f) > 0.002f;
        if (scaled)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(cx, cy)));
        }

        if (ringOpacity > 0.01f)
        {
            var ringHalf = (r + 3.5f) / 0.68f;
            dc.DrawImage(textures.PowerRingGlow, new Rect(cx - ringHalf, cy - ringHalf, ringHalf * 2f, ringHalf * 2f), ImageSampling.Linear, ringOpacity);
        }

        var capHalf = r / 0.80f;
        var capBmp = st.Size == 2
            ? (st.PowerHovered ? textures.PowerButtonCap2UHover : textures.PowerButtonCap2U)
            : (st.PowerHovered ? textures.PowerButtonCap1UHover : textures.PowerButtonCap1U);
        dc.DrawImage(capBmp, new Rect(cx - capHalf, cy - capHalf, capHalf * 2f, capHalf * 2f), ImageSampling.Linear, 1f);

        if (scaled)
        {
            dc.Restore();
        }
    }

    // Tone kind: 0 = ok, 1 = warn, 2 = boot/act
    private (int ToneKind, double Opacity) ComputeHealthLed(ServerRackUnitState st, ServerRackRestartPhase phase, bool reduced)
    {
        int toneKind;
        double opacity;
        if (phase == ServerRackRestartPhase.Shutdown)
        {
            toneKind = st.RestartWasError ? 1 : 0;
            opacity = st.Power;
        }
        else if (phase == ServerRackRestartPhase.Off)
        {
            toneKind = 0;
            opacity = 0.0;
        }
        else if (phase == ServerRackRestartPhase.Boot)
        {
            toneKind = 2;
            opacity = reduced || Math.Sin(st.RestartElapsed * Math.PI * 6.4) > 0.0 ? 1.0 : 0.12;
        }
        else if (st.Status == ServerRackUnitStatus.Error)
        {
            toneKind = 1;
            var pulse = 0.5 + 0.5 * Math.Cos(_simTime * Math.PI * 2.4);
            opacity = reduced ? 1.0 : 0.1 + 0.9 * pulse * pulse;
        }
        else
        {
            toneKind = 0;
            opacity = reduced ? 1.0 : 0.8 + 0.2 * (0.5 + 0.5 * Math.Sin(1.4 * _simTime + st.Index));
        }

        if (st.Jolt > 0.0 && !reduced)
        {
            opacity *= st.NextRandom() > 0.5 ? 1.0 : 0.15;
        }
        return (toneKind, opacity);
    }

    private static void DrawLed(
        DrawingContext dc,
        float cx,
        float cy,
        Bitmap glowSprite,
        float opacity,
        float scale,
        double bloomElapsed,
        ServerRackRenderCache cache)
    {
        if (opacity > 0.01f)
        {
            var half = 13f * scale;
            dc.DrawImage(glowSprite, new Rect(cx - half, cy - half, half * 2f, half * 2f), ImageSampling.Linear, opacity);
        }

        if (bloomElapsed >= 0.0 && bloomElapsed < 0.82)
        {
            var bp = ServerRackMath.CubicBezier(0.16, 1.0, 0.3, 1.0, bloomElapsed / 0.82);
            var br = (float)(4.0 * (0.6 + 4.0 * bp));
            var ba = 0.95 * (1.0 - bp);
            var bStep = ServerRackRenderCache.QuantizeOpacity(ba);
            if (bStep > 0)
            {
                ArcSpecialParts.StrokeCircle(dc, cx, cy, br, cache.BloomOuterColors[bStep], cache.Stroke45);
                ArcSpecialParts.StrokeCircle(dc, cx, cy, br, cache.BloomInnerColors[bStep], cache.Stroke15);
            }
        }
    }

    private (string Text, int ToneKind, Color Color) ComputeReadout(ServerRackUnitState st, ServerRackRestartPhase phase, double cpuNow)
    {
        if (phase == ServerRackRestartPhase.Off || (phase == ServerRackRestartPhase.Shutdown && st.Power < 0.3))
        {
            return (string.Empty, 0, _palette.LcdOk);
        }
        if (phase == ServerRackRestartPhase.Boot)
        {
            return ("Boot", 2, _palette.LcdBoot);
        }
        if (st.Status == ServerRackUnitStatus.Error || (phase == ServerRackRestartPhase.Shutdown && st.RestartWasError))
        {
            return ("Fault", 1, _palette.LedWarn);
        }
        return (ServerRackMath.FormatPercent(cpuNow), 0, _palette.LcdOk);
    }

    private static void DrawReadout(
        DrawingContext dc,
        Rect rect,
        TextLayout? layout,
        Color textColor,
        int toneKind,
        float textOpacity,
        ServerRackRenderCache cache)
    {
        var rounded = new RoundRect(rect, 4f);
        dc.StrokeRoundRect(new RoundRect(rect.Offset(0f, 0.5f), 4f), cache.BevelHiColor, cache.Stroke075);
        ServerRackRenderCache.FillRoundUnitGradient(dc, rounded, cache.ReadoutBgGrad);
        dc.StrokeRoundRect(rounded, cache.ReadoutBorderColor, cache.Stroke075);

        if (layout is not null && textOpacity > 0.01f)
        {
            var tx = rect.X + (rect.Width - layout.Width) * 0.5f;
            var ty = rect.Y + (rect.Height - layout.Height) * 0.5f;
            var glow = toneKind switch
            {
                1 => cache.ReadoutGlowWarn,
                2 => cache.ReadoutGlowBoot,
                _ => cache.ReadoutGlowOk,
            };

            if (textOpacity >= 0.35f)
            {
                ServerRackRenderCache.FillRoundUnitGradient(dc, rounded, glow);
            }
            ServerRackTextCache.Paint(dc, layout, tx, ty, textColor, textOpacity);
        }
    }

    private void DrawFaceLabel(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        float x,
        float faceTop,
        float faceH,
        float maxWidth,
        float nameFontSize,
        bool showRole)
    {
        if (maxWidth <= 4f)
        {
            return;
        }
        var nameLay = _textCache.Get(textEngine, st.Unit.Name, nameFontSize, medium: true, tabular: false, maxWidth: maxWidth);
        var embossY = (float)_palette.EmbossOffsetY;

        if (showRole && !string.IsNullOrWhiteSpace(st.Unit.Role))
        {
            var roleLay = _textCache.Get(textEngine, st.Unit.Role!, (float)_typeXS, medium: false, tabular: false, maxWidth: maxWidth);
            var gap = st.Size == 2 ? 2f : 0f;
            var totalH = nameLay.Height + gap + roleLay.Height;
            var topY = faceTop + (faceH - totalH) * 0.5f;

            ServerRackTextCache.Paint(dc, nameLay, x, topY + embossY, _palette.Emboss);
            ServerRackTextCache.Paint(dc, nameLay, x, topY, _palette.Ink);
            ServerRackTextCache.Paint(dc, roleLay, x, topY + nameLay.Height + gap + embossY, _palette.Emboss);
            ServerRackTextCache.Paint(dc, roleLay, x, topY + nameLay.Height + gap, _palette.InkSoft);
        }
        else
        {
            var topY = faceTop + (faceH - nameLay.Height) * 0.5f;
            ServerRackTextCache.Paint(dc, nameLay, x, topY + embossY, _palette.Emboss);
            ServerRackTextCache.Paint(dc, nameLay, x, topY, _palette.Ink);
        }
    }

    private static void DrawVentSlots(DrawingContext dc, Rect rect, ServerRackRenderCache cache)
    {
        if (rect.Width < 12f)
        {
            return;
        }
        var rowH = rect.Height * 0.42f;
        var row2Y = rect.Y + rect.Height - rowH;
        var innerLeft = rect.X + 4f;
        var innerRight = rect.Right - 4f;
        for (var x = innerLeft; x + 3.2f <= innerRight; x += 6f)
        {
            dc.FillRect(new Rect(x, rect.Y, 2.5f, rowH), cache.VentHoleColor);
            dc.FillRect(new Rect(x + 2.5f, rect.Y, 0.7f, rowH), cache.VentEdgeColor);
        }
        for (var x = innerLeft + 3f; x + 3.2f <= innerRight; x += 6f)
        {
            dc.FillRect(new Rect(x, row2Y, 2.5f, rowH), cache.VentHoleColor);
            dc.FillRect(new Rect(x + 2.5f, row2Y, 0.7f, rowH), cache.VentEdgeColor);
        }
    }

    private static void DrawFanGrille(
        DrawingContext dc,
        ServerRackUnitState st,
        Rect rect,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        bool reduced)
    {
        var rounded = new RoundRect(rect, 3f);
        dc.StrokeRoundRect(new RoundRect(rect.Offset(0f, 0.5f), 3f), cache.BevelHiColor, cache.Stroke06);
        ServerRackRenderCache.FillRoundUnitGradient(dc, rounded, cache.FanRecessGrad);

        dc.Save();
        dc.ClipRoundRect(rounded);

        var fanDia = rect.Height * 0.94f;
        var fanR = fanDia * 0.5f;
        var cy = rect.Y + rect.Height * 0.5f;
        var c1 = rect.X + rect.Width * 0.25f;
        var c2 = rect.X + rect.Width * 0.75f;

        if (reduced)
        {
            dc.DrawImage(textures.FanRotorCrisp, new Rect(c1 - fanR, cy - fanR, fanDia, fanDia), ImageSampling.Linear, 1f);
            dc.DrawImage(textures.FanRotorCrisp, new Rect(c2 - fanR, cy - fanR, fanDia, fanDia), ImageSampling.Linear, 1f);
        }
        else
        {
            var wrapped = ((st.FanAngle % ServerRackTextureSet.FanPeriodDeg) + ServerRackTextureSet.FanPeriodDeg) % ServerRackTextureSet.FanPeriodDeg;
            var frame = (int)(wrapped / ServerRackTextureSet.FanPeriodDeg * ServerRackTextureSet.FanStripFrames) % ServerRackTextureSet.FanStripFrames;
            const float framePx = ServerRackTextureSet.FanStripFrameSize;
            var src = new Rect(frame * framePx, 0f, framePx, framePx);
            dc.DrawImage(textures.FanRotorBlurredStrip, src, new Rect(c1 - fanR, cy - fanR, fanDia, fanDia), ImageSampling.Linear, 1f);
            dc.DrawImage(textures.FanRotorBlurredStrip, src, new Rect(c2 - fanR, cy - fanR, fanDia, fanDia), ImageSampling.Linear, 1f);
        }

        // Tile 2x honeycomb hex grille mesh at 48x26 logical tile size
        var hex = textures.HexGrilleMask;
        const float tileW = 48f;
        const float tileH = 26f;
        for (var ty = rect.Y; ty < rect.Bottom; ty += tileH)
        {
            for (var tx = rect.X; tx < rect.Right; tx += tileW)
            {
                dc.DrawImage(hex, new Rect(tx, ty, tileW, tileH), ImageSampling.Linear, 1f);
            }
        }

        dc.Restore();
        dc.StrokeRoundRect(rounded, cache.FanBorderColor, cache.Stroke075);
    }

    private static void DrawSwitchPortSockets(DrawingContext dc, Rect rect, ServerRackRenderCache cache)
    {
        const float gap = 3f;
        var cols = Math.Max(1, (int)MathF.Floor((rect.Width + gap) / (10f + gap)));
        cols = Math.Min(12, cols);
        var cellW = (rect.Width - (cols - 1) * gap) / cols;
        var cellH = (rect.Height - gap) * 0.5f;
        if (cellW <= 2f || cellH <= 2f)
        {
            return;
        }

        var totalVisible = Math.Min(ServerRackMath.SwitchPortCount, cols * 2);
        for (var i = 0; i < totalVisible; i++)
        {
            var r = i / cols;
            var c = i % cols;
            var px = rect.X + c * (cellW + gap);
            var py = rect.Y + r * (cellH + gap);

            dc.FillRect(new Rect(px, py + cellH, cellW, 0.5f), cache.BevelHiColor);
            ServerRackRenderCache.FillRoundUnitGradient(dc, new RoundRect(new Rect(px, py, cellW, cellH), 1.5f), cache.SwitchPortBgGrad);
            dc.FillRect(new Rect(px + cellW * 0.30f, py + cellH * 0.70f, cellW * 0.40f, cellH * 0.30f), cache.SwitchTabColor);
        }
    }

    private static void DrawSwitchPortLeds(DrawingContext dc, ServerRackUnitState st, Rect rect, bool reduced, double bootElapsed, ServerRackRenderCache cache)
    {
        const float gap = 3f;
        var cols = Math.Max(1, (int)MathF.Floor((rect.Width + gap) / (10f + gap)));
        cols = Math.Min(12, cols);
        var cellW = (rect.Width - (cols - 1) * gap) / cols;
        var cellH = (rect.Height - gap) * 0.5f;
        if (cellW <= 2f || cellH <= 2f)
        {
            return;
        }

        var totalVisible = Math.Min(ServerRackMath.SwitchPortCount, cols * 2);
        Span<int> steps = stackalloc int[totalVisible];
        Span<Rect> haloRects = stackalloc Rect[totalVisible];
        Span<Rect> coreRects = stackalloc Rect[totalVisible];
        Span<int> stepCounts = stackalloc int[ServerRackRenderCache.OpacitySteps + 1];
        stepCounts.Clear();
        int active = 0;

        for (var i = 0; i < totalVisible; i++)
        {
            var plugged = !ServerRackMath.IsUnpluggedSwitchPort(i);
            var baseOp = plugged
                ? (reduced ? 0.6 : 0.26 + 0.74 * (i < st.Leds.Length ? st.Leds[i] : 0)) * st.Power
                : 0.0;
            var lampVal = bootElapsed >= 0.0 && !reduced ? ServerRackMath.SinPulse((bootElapsed - 0.035 * (3.0 + 0.35 * i)) / 0.20) : 0.0;
            var op = ServerRackMath.Clamp(Math.Max(baseOp, lampVal));
            var step = ServerRackRenderCache.QuantizeOpacity(op);
            steps[i] = step;
            if (step > 0)
            {
                stepCounts[step]++;
                active++;
            }
        }
        if (active == 0)
        {
            return;
        }

        Span<int> offsets = stackalloc int[ServerRackRenderCache.OpacitySteps + 1];
        int cursor = 0;
        for (int s = 1; s < stepCounts.Length; s++)
        {
            offsets[s] = cursor;
            cursor += stepCounts[s];
        }

        for (var i = 0; i < totalVisible; i++)
        {
            int step = steps[i];
            if (step <= 0) continue;
            var r = i / cols;
            var c = i % cols;
            var px = rect.X + c * (cellW + gap);
            var py = rect.Y + r * (cellH + gap);
            var ledRect = new Rect(px + 1.5f, py + 1.5f, 3f, 2f);
            int idx = offsets[step]++;
            haloRects[idx] = ledRect.Inflate(1.5f);
            coreRects[idx] = ledRect;
        }

        int start = 0;
        for (int s = 1; s < stepCounts.Length; s++)
        {
            int cnt = stepCounts[s];
            if (cnt > 0)
            {
                dc.FillRoundRects(haloRects.Slice(start, cnt), 2f, cache.LedActHaloSteps[s]);
                dc.FillRoundRects(coreRects.Slice(start, cnt), 1f, cache.LedActSteps[s]);
                start += cnt;
            }
        }
    }

    private static void DrawStorageDriveBays(DrawingContext dc, Rect rect, ServerRackRenderCache cache)
    {
        const int cols = 6;
        const int rows = 2;
        const float gap = 3f;
        var cellW = (rect.Width - (cols - 1) * gap) / cols;
        var cellH = (rect.Height - (rows - 1) * gap) / rows;
        if (cellW <= 6f || cellH <= 6f)
        {
            return;
        }

        for (var i = 0; i < ServerRackMath.StorageDriveCount; i++)
        {
            var r = i / cols;
            var c = i % cols;
            var dx = rect.X + c * (cellW + gap);
            var dy = rect.Y + r * (cellH + gap);

            dc.FillRect(new Rect(dx, dy + cellH, cellW, 0.5f), cache.BevelHiColor);
            var bayRR = new RoundRect(new Rect(dx, dy, cellW, cellH), 2f);
            ServerRackRenderCache.FillRoundUnitGradient(dc, bayRR, cache.DriveBgGrad);
            dc.StrokeRoundRect(bayRR, cache.DriveBorderColor, cache.Stroke075);
            dc.FillRect(new Rect(dx + 1f, dy + 0.75f, MathF.Max(0f, cellW - 2f), 0.75f), cache.DriveTopHiliteColor);

            var vx0 = dx + cellW * 0.16f;
            var vx1 = dx + cellW * 0.66f;
            var vy = dy + cellH * 0.5f - 1.5f;
            for (var vx = vx0; vx + 1f <= vx1; vx += 3f)
            {
                dc.FillRect(new Rect(vx, vy, 1f, 3f), cache.DriveVentDarkColor);
            }

            var lcx = dx + cellW * 0.88f - 1.5f;
            var lcy = dy + cellH * 0.5f;
            ArcSpecialParts.DrawCircle(dc, lcx, lcy, 1.5f, cache.DriveDarkSocketColor);
        }
    }

    private static void DrawStorageDriveLeds(DrawingContext dc, ServerRackUnitState st, Rect rect, bool reduced, double bootElapsed, ServerRackRenderCache cache)
    {
        const int cols = 6;
        const int rows = 2;
        const float gap = 3f;
        var cellW = (rect.Width - (cols - 1) * gap) / cols;
        var cellH = (rect.Height - (rows - 1) * gap) / rows;
        if (cellW <= 6f || cellH <= 6f)
        {
            return;
        }

        Span<CircleInstance> ledCircles = stackalloc CircleInstance[ServerRackMath.StorageDriveCount * 2];
        int circleCount = 0;
        for (var i = 0; i < ServerRackMath.StorageDriveCount; i++)
        {
            var baseOp = (reduced ? 0.6 : 0.16 + 0.84 * (i < st.Leds.Length ? st.Leds[i] : 0)) * st.Power;
            var lampVal = bootElapsed >= 0.0 && !reduced ? ServerRackMath.SinPulse((bootElapsed - 0.035 * (3.0 + 0.35 * i)) / 0.20) : 0.0;
            var op = ServerRackMath.Clamp(Math.Max(baseOp, lampVal));
            var step = ServerRackRenderCache.QuantizeOpacity(op);
            if (step > 0)
            {
                var r = i / cols;
                var c = i % cols;
                var dx = rect.X + c * (cellW + gap);
                var dy = rect.Y + r * (cellH + gap);
                var center = new Point(dx + cellW * 0.88f - 1.5f, dy + cellH * 0.5f);
                ledCircles[circleCount++] = new CircleInstance(center, 3.2f, cache.LedActHaloSteps[step]);
                ledCircles[circleCount++] = new CircleInstance(center, 1.5f, cache.LedActSteps[step]);
            }
        }
        if (circleCount > 0)
        {
            dc.FillCircles(ledCircles[..circleCount]);
        }
    }

    private void DrawSlotAndLid(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        double dy,
        double u,
        bool reduced,
        double restartSec)
    {
        var slotRect = new Rect((float)(_wellLeft + 1.0), (float)(_wellTop + st.Top), (float)Math.Max(0.0, _wellWidth - 2.0), (float)(_lidDepth + 40.0));
        dc.Save();
        // Pure axis-aligned integer bounds clip (no analytic ClipShape) so inner panelRounded stays on GPU SDF fast path.
        dc.ClipRect(slotRect, antiAlias: false);

        var lidH = _lidDepth + LidOverhang;
        var lidOffsetY = dy - _lidDepth - LidOverhang;
        var midRailOffsetY = 0.55 * dy - _lidDepth - LidOverhang;

        DrawTelescopicRailSide(dc, slotRect, isEnd: false, lidOffsetY, midRailOffsetY, lidH, st.Click, cache);
        DrawTelescopicRailSide(dc, slotRect, isEnd: true, lidOffsetY, midRailOffsetY, lidH, st.Click, cache);

        var lidX = slotRect.X + (float)_earWidth - 1f;
        var lidW = MathF.Max(0f, slotRect.Width - 2f * ((float)_earWidth - 1f));
        var lidRect = new Rect(lidX, slotRect.Y + (float)lidOffsetY, lidW, (float)lidH);
        DrawLid(dc, textEngine, st, lidRect, cache, textures, lidOffsetY, u, reduced, restartSec);

        var mouthOp = ServerRackMath.Clamp(5.0 * st.S);
        var mouthStep = ServerRackRenderCache.QuantizeOpacity(mouthOp);
        if (mouthStep > 0)
        {
            ServerRackRenderCache.FillUnitGradient(dc, new Rect(slotRect.X, slotRect.Y, slotRect.Width, 18f), cache.MouthShadowGradSteps[mouthStep]);
        }

        dc.Restore();
    }

    private void DrawTelescopicRailSide(
        DrawingContext dc,
        Rect slotRect,
        bool isEnd,
        double lidOffsetY,
        double midRailOffsetY,
        double railH,
        double latchFlash,
        ServerRackRenderCache cache)
    {
        var earW = (float)_earWidth;
        var chX = isEnd ? slotRect.Right - earW : slotRect.X;
        ServerRackRenderCache.FillUnitGradient(dc, new Rect(chX, slotRect.Y + (float)lidOffsetY, earW, (float)railH), isEnd ? cache.RailChannelEndGrad : cache.RailChannelStartGrad);

        var midW = earW * 0.66f;
        var midX = isEnd ? slotRect.Right - earW * 0.10f - midW : slotRect.X + earW * 0.10f;
        var midRect = new Rect(midX, slotRect.Y + (float)midRailOffsetY, midW, (float)railH);
        var midRR = new RoundRect(midRect, 1f);
        ServerRackRenderCache.FillRoundUnitGradient(dc, midRR, cache.RailMiddleGrad);
        dc.StrokeRoundRect(midRR, cache.RailMidBorderColor, cache.Stroke075);

        // Ball bearings every 7px down middle rail (only visible portion, batched FillRects)
        var ballCx = midRect.X + midRect.Width * 0.5f;
        var visTop = MathF.Max(midRect.Y + 3.5f, slotRect.Y - 4f);
        var visBot = MathF.Min(midRect.Bottom - 6f, slotRect.Bottom);
        var startBall = midRect.Y + MathF.Ceiling((visTop - midRect.Y) / 7f) * 7f;
        Span<Rect> ballRings = stackalloc Rect[64];
        Span<Rect> ballCores = stackalloc Rect[64];
        int ballCount = 0;
        for (var by = startBall; by <= visBot; by += 7f)
        {
            if (ballCount == ballRings.Length)
            {
                dc.FillRects(ballRings, cache.RailBallRingColor);
                dc.FillRects(ballCores, cache.RailBallCoreColor);
                ballCount = 0;
            }
            ballRings[ballCount] = new Rect(ballCx - 1.5f, by - 1.5f, 3f, 3f);
            ballCores[ballCount] = new Rect(ballCx - 1.0f, by - 1.0f, 2f, 2f);
            ballCount++;
        }
        if (ballCount > 0)
        {
            dc.FillRects(ballRings[..ballCount], cache.RailBallRingColor);
            dc.FillRects(ballCores[..ballCount], cache.RailBallCoreColor);
        }

        dc.FillRect(new Rect(midRect.X, midRect.Bottom - 4f, midRect.Width, 4f), cache.RailBumperColor);
        var latchStep = ServerRackRenderCache.QuantizeOpacity(latchFlash);
        if (latchStep > 0)
        {
            var capRect = new Rect(midRect.X - 1f, midRect.Bottom - 5f, midRect.Width + 2f, 5f);
            dc.FillRoundRect(new RoundRect(capRect.Inflate(2.5f), 2.5f), cache.RailLatchGlowSteps[latchStep]);
            dc.FillRoundRect(new RoundRect(capRect, 1f), cache.RailLatchSteps[latchStep]);
        }

        var inW = earW * 0.32f;
        var inX = isEnd ? slotRect.Right - earW * 0.62f - inW : slotRect.X + earW * 0.62f;
        var inRR = new RoundRect(new Rect(inX, slotRect.Y + (float)lidOffsetY, inW, (float)railH), 1f);
        ServerRackRenderCache.FillRoundUnitGradient(dc, inRR, cache.RailInnerGrad);
        dc.StrokeRoundRect(inRR, cache.RailInBorderColor, cache.Stroke075);
    }

    private void DrawLid(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        Rect lidRect,
        ServerRackRenderCache cache,
        ServerRackTextureSet textures,
        double lidOffsetY,
        double u,
        bool reduced,
        double restartSec)
    {
        dc.Save();
        // Top 3px corners of lidRect stay 48px above slotRect.Top (never visible); axis-aligned bounds clip avoids nested ClipRoundRect masks.
        dc.ClipRect(lidRect, antiAlias: false);

        dc.DrawImage(textures.BrushedMetal, lidRect, ImageSampling.Linear, 1f);
        ServerRackRenderCache.FillUnitGradient(dc, lidRect, cache.LidDepthShadeGrad);

        var lidSheenY = (float)(0.3 * _lidDepth - lidOffsetY - 40.0);
        var lidSheenOp = ServerRackMath.Clamp(0.45 + Math.Min(0.55, 0.25 * Math.Abs(st.V)));
        var lidSheenStep = ServerRackRenderCache.QuantizeOpacity(lidSheenOp);
        if (lidSheenStep > 0)
        {
            ServerRackRenderCache.FillUnitGradient(dc, new Rect(lidRect.X, lidRect.Y + lidSheenY, lidRect.Width, 80f), cache.LidSheenGradSteps[lidSheenStep]);
        }

        // Lid vent perforations (batched FillRects, single command instead of ~45 individual FillRects)
        var panelH = (float)(_lidDepth - 22.0);
        var dotCy = lidRect.Bottom - panelH - 13.5f;
        var dotLeft = lidRect.X + lidRect.Width * 0.24f + 1.5f;
        var dotRight = lidRect.X + lidRect.Width * 0.76f - 1.5f;
        Span<Rect> lidDots = stackalloc Rect[128];
        int lidDotCount = 0;
        for (var dx = dotLeft; dx <= dotRight; dx += 7f)
        {
            if (lidDotCount == lidDots.Length)
            {
                dc.FillRects(lidDots, cache.LidVentDotColor);
                lidDotCount = 0;
            }
            lidDots[lidDotCount++] = new Rect(dx - 1.2f, dotCy - 1.2f, 2.4f, 2.4f);
        }
        if (lidDotCount > 0)
        {
            dc.FillRects(lidDots[..lidDotCount], cache.LidVentDotColor);
        }

        dc.FillRect(new Rect(lidRect.X, lidRect.Y, 1f, lidRect.Height), cache.BevelHiColor);
        dc.FillRect(new Rect(lidRect.Right - 1f, lidRect.Y, 1f, lidRect.Height), cache.BevelLoColor);

        var panelRect = new Rect(lidRect.X + 6f, lidRect.Bottom - 6f - panelH, MathF.Max(0f, lidRect.Width - 12f), panelH);
        DrawLidDisplayPanel(dc, textEngine, st, panelRect, u, reduced, restartSec, cache);

        dc.Restore();
    }

    private void DrawLidDisplayPanel(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        Rect panelRect,
        double u,
        bool reduced,
        double restartSec,
        ServerRackRenderCache cache)
    {
        if (panelRect.Width <= 16f || panelRect.Height <= 16f)
        {
            return;
        }

        var panelRounded = new RoundRect(panelRect, 10f);
        dc.StrokeRoundRect(new RoundRect(panelRect.Offset(0f, 1f), 10f), cache.BevelHiColor, cache.Stroke10);
        ServerRackRenderCache.FillRoundUnitGradient(dc, panelRounded, cache.PanelBgGrad);
        dc.StrokeRoundRect(panelRounded, cache.PanelBorderColor, cache.Stroke10);

        var isError = st.Status == ServerRackUnitStatus.Error;
        var isRestarting = st.Status == ServerRackUnitStatus.Restarting;
        var compact480 = _containerWidth <= 480.0;
        var wide640 = _containerWidth >= 640.0;

        dc.Save();
        dc.ClipRoundRect(panelRounded);

        dc.FillRect(new Rect(panelRect.X, panelRect.Y, panelRect.Width, 1f), cache.GlassRimColor);

        var glassRect = new Rect(
            panelRect.X - panelRect.Width * 0.10f,
            panelRect.Y - panelRect.Height * 0.30f - (float)(26.0 * u),
            panelRect.Width * 1.20f,
            panelRect.Height * 1.20f);
        ServerRackRenderCache.FillUnitGradient(dc, glassRect, cache.GlassReflectionGrad);

        if (st.IsRestarting)
        {
            var prog = ServerRackMath.Clamp(st.RestartElapsed / restartSec);
            var barW = MathF.Max(0f, panelRect.Width - 24f) * (float)prog;
            dc.FillRoundRect(new RoundRect(new Rect(panelRect.X + 12f, panelRect.Y, barW, 2f), 0f, 0f, 2f, 2f), cache.SparkColor);
        }

        dc.Restore();

        var padX = compact480 ? 10f : 12f;
        var padY = compact480 ? 8f : 10f;
        var rowGap = compact480 ? 6f : 8f;

        var wake = reduced ? 1.0 : ServerRackMath.EaseOutCubic(2.2 * st.Chart);
        var wakeOp = (float)(0.15 + 0.85 * wake);
        var wakeDy = wake >= 1.0 ? 0f : (float)((1.0 - wake) * 5.0);
        var topRowRect = new Rect(panelRect.X + padX, panelRect.Y + padY, MathF.Max(0f, panelRect.Width - 2f * padX), 28f);

        // Apply wakeOp directly to top-row paints instead of PushLayer to avoid per-frame offscreen FBO passes during expansion.
        bool translatedWake = MathF.Abs(wakeDy) > 0.01f;
        if (translatedWake)
        {
            dc.Save();
            dc.Translate(0f, wakeDy);
        }

        var btnW = compact480 ? 96f : 108f;
        var btnRect = new Rect(topRowRect.Right - btnW, topRowRect.Y, btnW, 28f);
        DrawLidCycleButton(dc, textEngine, st, btnRect, isError, isRestarting, reduced, wakeOp, cache);

        var noteMaxW = MathF.Max(0f, btnRect.X - topRowRect.X - 10f);
        var phase = st.GetRestartPhase(restartSec);
        var noteText = phase == ServerRackRestartPhase.Boot
            ? "Booting"
            : phase != ServerRackRestartPhase.None
                ? "Shutting down"
                : isError
                    ? st.Issue
                    : st.GetCachedUptime(_clock - st.UpStart);

        var noteTextColor = isError ? cache.GlassInkColor : cache.GlassMutedColor;
        var noteGlyph = isError ? ServerRackRenderCache.WarnGlyph : isRestarting ? ServerRackRenderCache.CycleGlyph : ServerRackRenderCache.OkGlyph;
        var iconColor = isError ? cache.LedWarnColor : isRestarting ? cache.SparkColor : cache.LedOkColor;
        if (wakeOp < 0.995f)
        {
            iconColor = new Color(iconColor.R, iconColor.G, iconColor.B, iconColor.A * wakeOp);
        }

        var iconY = topRowRect.Y + (28f - 16f) * 0.5f;
        const float iconScale = 16f / 24f;
        dc.Save();
        if (isRestarting && !reduced)
        {
            var icx = topRowRect.X + 8f;
            var icy = iconY + 8f;
            dc.Transform(Matrix3x2.CreateRotation((float)((_clock * 360.0 % 360.0) * Math.PI / 180.0), new Vector2(icx, icy)));
        }
        dc.Transform(new Matrix3x2(iconScale, 0f, 0f, iconScale, topRowRect.X, iconY));
        dc.StrokePath(noteGlyph, iconColor, cache.NoteIconStroke);
        dc.Restore();

        if (noteMaxW > 24f)
        {
            var noteLayout = _textCache.Get(textEngine, noteText, (float)_typeXS, medium: false, tabular: false, maxWidth: noteMaxW - 22f);
            ServerRackTextCache.Paint(dc, noteLayout, topRowRect.X + 22f, topRowRect.Y + (28f - noteLayout.Height) * 0.5f, noteTextColor, wakeOp);
        }

        if (translatedWake)
        {
            dc.Restore();
        }

        var metricsTop = topRowRect.Bottom + rowGap;
        var metricsH = MathF.Max(0f, panelRect.Bottom - padY - metricsTop);
        var metricsRect = new Rect(panelRect.X + padX, metricsTop, MathF.Max(0f, panelRect.Width - 2f * padX), metricsH);
        DrawMetricsGrid(dc, textEngine, st, metricsRect, isError, compact480, wide640, reduced, cache);

        if (_focusedVisible && _focusedIndex == st.Index && _focusedKind == ServerRackTargetKind.LidCycleButton)
        {
            var focusBtnRect = new Rect(panelRect.Right - padX - btnW, panelRect.Y + padY, btnW, 28f).Inflate(2f);
            dc.StrokeRoundRect(new RoundRect(focusBtnRect, 16f), cache.FocusRingColor, cache.Stroke20);
        }
    }

    private void DrawLidCycleButton(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        Rect btnRect,
        bool isError,
        bool isRestarting,
        bool reduced,
        float opacity,
        ServerRackRenderCache cache)
    {
        var scale = (float)st.CycleScale;
        var scaled = MathF.Abs(scale - 1f) > 0.002f;
        if (scaled)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(btnRect.X + btnRect.Width * 0.5f, btnRect.Y + btnRect.Height * 0.5f)));
        }

        var rounded = new RoundRect(btnRect, 14f);
        Color bg;
        Color fg;
        bool hasBorder;
        if (isError)
        {
            bg = st.CycleHovered ? cache.CycleBgWarnHover : cache.CycleBgWarn;
            fg = cache.CycleWarnFgColor;
            hasBorder = false;
        }
        else
        {
            bg = !isRestarting && st.CycleHovered ? cache.CycleBgHover : cache.CycleBgNormal;
            fg = isRestarting ? cache.GlassMutedColor : cache.GlassInkColor;
            hasBorder = true;
        }

        var borderCol = cache.CycleBorderColor;
        if (opacity < 0.995f)
        {
            bg = new Color(bg.R, bg.G, bg.B, bg.A * opacity);
            fg = new Color(fg.R, fg.G, fg.B, fg.A * opacity);
            borderCol = new Color(borderCol.R, borderCol.G, borderCol.B, borderCol.A * opacity);
        }

        dc.FillRoundRect(rounded, bg);
        if (hasBorder)
        {
            dc.StrokeRoundRect(rounded, borderCol, cache.Stroke10);
        }

        var padL = _containerWidth <= 480.0 ? 8f : 10f;
        var iconX = btnRect.X + padL;
        var iconY = btnRect.Y + (btnRect.Height - 14f) * 0.5f;
        const float iconScale = 14f / 24f;
        dc.Save();
        if (isRestarting && !reduced)
        {
            var icx = iconX + 7f;
            var icy = iconY + 7f;
            dc.Transform(Matrix3x2.CreateRotation((float)((_clock * 360.0 % 360.0) * Math.PI / 180.0), new Vector2(icx, icy)));
        }
        dc.Transform(new Matrix3x2(iconScale, 0f, 0f, iconScale, iconX, iconY));
        dc.StrokePath(ServerRackRenderCache.CycleGlyph, fg, cache.CycleIconStroke);
        dc.Restore();

        var labelX = iconX + 20f;
        for (var l = 0; l < 3; l++)
        {
            var p = st.CycleLabelProgress[l];
            if (p < 0.01)
            {
                continue;
            }
            var layout = _textCache.Get(textEngine, s_cycleLabels[l], (float)_typeXS, medium: true);
            var ly = btnRect.Y + (btnRect.Height - layout.Height) * 0.5f + (float)((1.0 - p) * 4.0);
            ServerRackTextCache.Paint(dc, layout, labelX, ly, fg, (float)p);
        }

        if (scaled)
        {
            dc.Restore();
        }
    }

    private void DrawMetricsGrid(
        DrawingContext dc,
        TextEngine textEngine,
        ServerRackUnitState st,
        Rect rect,
        bool isError,
        bool compact480,
        bool wide640,
        bool reduced,
        ServerRackRenderCache cache)
    {
        if (rect.Width <= 30f || rect.Height <= 24f)
        {
            return;
        }

        var colW = rect.Width / 3f;
        var padInline = compact480 ? 7f : 10f;
        var valFontSize = (float)(wide640 ? _typeBase : _typeSM);
        var phase = reduced ? 1.0 : st.Phase;

        var lineColor = isError ? cache.SparkWarnColor : cache.SparkColor;
        var dotFill = isError ? cache.SparkWarnColor : cache.SparkColor;
        var dotGlow = isError ? cache.DotGlowWarnGrad : cache.DotGlowOkGrad;

        var needRebuildBitmap = st.SparkDirty || st.LastSparkColor != lineColor;
        var lastSparkH = st.LastSparkHeight;

        for (var i = 0; i < 3; i++)
        {
            var colX = rect.X + i * colW;
            if (i > 0)
            {
                dc.FillRect(new Rect(colX, rect.Y, 1f, rect.Height), cache.GlassLineColor);
            }

            var leftPad = i == 0 ? 0f : padInline;
            var rightPad = i == 2 ? 0f : padInline;
            var innerX = colX + leftPad;
            var innerW = MathF.Max(0f, colW - leftPad - rightPad);

            var series = i == 0 ? st.Cpu : i == 1 ? st.Mem : st.Net;
            var maxVal = i == 2 ? st.Base.NetMax : 1.0;
            var reveal = reduced ? 1.0 : ServerRackMath.EaseOutCubic((st.Chart - 0.14 * i) / 0.72);
            var headVal = Math.Max(0.0, ServerRackMath.SampleHead(series, phase));
            var displayedText = i == 2
                ? st.GetCachedNetwork(headVal * reveal)
                : ServerRackMath.FormatPercent(headVal * reveal);

            var nameLay = _textCache.Get(textEngine, s_metricLabels[i], (float)_typeXS, medium: false);
            var valLay = _textCache.Get(textEngine, displayedText, valFontSize, medium: true, tabular: true);
            var headH = MathF.Max(nameLay.Height, valLay.Height);
            ServerRackTextCache.Paint(dc, nameLay, innerX, rect.Y + headH - nameLay.Height, cache.GlassMutedColor);
            ServerRackTextCache.Paint(dc, valLay, innerX + MathF.Max(nameLay.Width + 4f, innerW - valLay.Width), rect.Y + headH - valLay.Height, cache.GlassInkColor);

            var sparkY = rect.Y + headH + 6f;
            var sparkH = MathF.Max(22f, rect.Bottom - sparkY);
            var sparkRect = new Rect(innerX, sparkY, innerW, sparkH);

            dc.FillRect(new Rect(sparkRect.X, sparkRect.Bottom - 3f, sparkRect.Width, 1f), cache.GlassLineColor);

            var revealW = MathF.Max(0f, sparkRect.Width - 5f);
            var trackW = revealW * 35f / 34f;
            if (trackW > 4f)
            {
                if (needRebuildBitmap || st.SparkBitmaps[i] is null || st.SparkBitmaps[i]!.IsDisposed
                    || Math.Abs(st.LastSparkWidths[i] - trackW) > 0.5 || Math.Abs(st.LastSparkHeight - sparkH) > 0.5)
                {
                    st.SparkBitmaps[i] = ServerRackTextures.RenderSparklineBitmap(st.SparkBitmaps[i], series, maxVal, trackW, sparkH, lineColor);
                    st.LastSparkWidths[i] = trackW;
                    lastSparkH = sparkH;
                }

                var clipW = revealW * (float)reveal;
                if (clipW > 0.5f && st.SparkBitmaps[i] is { IsDisposed: false } sparkBmp)
                {
                    // Source-rect crop implements both horizontal phase scrolling and reveal animation with zero ClipRect/ClipPath.
                    var pxPerX = sparkBmp.Width / trackW;
                    var srcX = (float)(phase / 35.0) * sparkBmp.Width;
                    var srcW = MathF.Min(sparkBmp.Width - srcX, clipW * pxPerX);
                    if (srcW > 0.5f)
                    {
                        var dstW = srcW / pxPerX;
                        dc.DrawImage(
                            sparkBmp,
                            new Rect(srcX, 0f, srcW, sparkBmp.Height),
                            new Rect(sparkRect.X, sparkRect.Y, dstW, sparkH),
                            ImageSampling.Linear,
                            1f);
                    }
                }

                var dotScale = (float)Math.Max(0.0, st.Dots[i]);
                if (dotScale > 0.01f)
                {
                    var dotX = sparkRect.Right - 5f;
                    var dotY = sparkRect.Y + (float)((37.0 - 33.0 * ServerRackMath.Clamp(headVal / maxVal)) / 40.0 * sparkH);
                    var dr = 3.5f * dotScale;
                    var gr = dr + 6.5f * dotScale;
                    ServerRackRenderCache.FillUnitGradient(dc, new Rect(dotX - gr, dotY - gr, gr * 2f, gr * 2f), dotGlow);
                    ArcSpecialParts.DrawCircle(dc, dotX, dotY, dr, dotFill);
                    ArcSpecialParts.StrokeCircle(dc, dotX, dotY, dr, cache.DotRimColor, cache.Stroke20);
                }
            }
        }

        st.LastSparkHeight = lastSparkH;
        st.LastSparkColor = lineColor;
        st.SparkDirty = false;
    }
}
