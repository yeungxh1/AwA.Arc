using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Closed-form velocity-preserving physical spring scalar backed by <see cref="SpringSolver"/>.
/// Settles cleanly to <see cref="Target"/> with zero residual drift or idle timers.
/// </summary>
internal struct SocialProofSpringScalar
{
    private SpringSpec _spec;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private double _value;
    private double _velocity;
    private double _target;
    private bool _animating;
    private bool _initialized;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;

    public void Jump(double value)
    {
        _initialized = true;
        _value = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.001)
    {
        if (!_initialized)
        {
            _initialized = true;
            if (!animate)
            {
                Jump(target);
                return;
            }
        }
        if (Math.Abs(_target - target) < restDelta && (_animating || Math.Abs(_value - target) < restDelta))
        {
            return;
        }
        if (!animate)
        {
            Jump(target);
            return;
        }
        _spec = spec;
        _target = target;
        _x0 = _value - target;
        _v0 = _velocity;
        _elapsed = 0.0;
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.01)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.001, double restVelocity = 0.01)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if ((Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity) || _elapsed > 3.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Eased scalar tween used for toast opacity fades, content fades, dismiss button fades, and exit shrink.</summary>
internal struct SocialProofTweenScalar
{
    private double _from;
    private double _target;
    private double _value;
    private double _elapsed;
    private double _duration;
    private bool _useEnterEase;
    private bool _animating;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;

    public void Jump(double value)
    {
        _from = value;
        _target = value;
        _value = value;
        _elapsed = 0.0;
        _duration = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, double durationSeconds, bool useEnterEase, bool animate)
    {
        if (!animate || durationSeconds <= 0.0001)
        {
            Jump(target);
            return;
        }
        if (Math.Abs(_target - target) < 0.0005 && (_animating || Math.Abs(_value - target) < 0.0005))
        {
            return;
        }
        if (Math.Abs(_value - target) < 0.0005)
        {
            Jump(target);
            return;
        }
        _from = _value;
        _target = target;
        _elapsed = 0.0;
        _duration = durationSeconds;
        _useEnterEase = useEnterEase;
        _animating = true;
    }

    public bool Step(double dt)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        double t = _duration > 0.0 ? Math.Clamp(_elapsed / _duration, 0.0, 1.0) : 1.0;
        double eased = _useEnterEase
            ? SocialProofToastTokens.EaseEnter(t)
            : SocialProofToastTokens.EaseStandard(t);
        _value = _from + (_target - _from) * eased;
        if (t >= 1.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Cached vector display-list drawer for Lucide &amp; custom <see cref="SvgDocument"/> marks.</summary>
internal sealed class SocialProofIconCache
{
    private readonly record struct Key(SvgDocument Doc, uint Rgba, int SizeTenths);
    private const int MaxEntries = 64;
    private readonly Dictionary<Key, DisplayList> _cache = new();

    public void Draw(DrawingContext dc, SvgDocument doc, Rect target, Color color)
    {
        if (target.Width <= 0f || target.Height <= 0f || color.A <= 0.004f)
        {
            return;
        }
        uint rgba = PackRgba(color);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new Key(doc, rgba, sizeTenths);
        if (!_cache.TryGetValue(key, out var list))
        {
            if (_cache.Count >= MaxEntries)
            {
                _cache.Clear();
            }
            list = doc.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _cache[key] = list;
        }
        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public void Clear() => _cache.Clear();

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}

/// <summary>
/// Pooled retained card slot inside <see cref="SocialProofToastEngine"/> holding one toast's event,
/// formatted strings, and velocity-preserving spring/tween motion channels.
/// </summary>
internal sealed class SocialProofCardSlot
{
    public SocialProofEvent Event { get; private set; } = null!;
    public bool IsExiting { get; private set; }
    public bool IsCovered { get; private set; }
    public int ZIndex { get; set; }

    public string NameText { get; private set; } = string.Empty;
    public string ActionSuffix { get; private set; } = string.Empty;
    public string MetaText { get; private set; } = string.Empty;
    public string? VerifiedText { get; private set; }
    public string MonogramText { get; private set; } = string.Empty;
    public string InitialsText { get; private set; } = string.Empty;
    public string AccessibleName { get; private set; } = string.Empty;
    public string DismissLabel { get; private set; } = string.Empty;

    // Cached TextLayouts for zero-allocation steady-state repainting (dwell hairline, fades)
    internal TextEngine? CachedEngine;
    internal TextLayout? TitleLayout;
    internal string? CachedTitleName;
    internal string? CachedTitleAction;
    internal float CachedTitleMaxW;
    internal uint CachedTitleNameColor;
    internal uint CachedTitleActionColor;
    internal TextLayout? BadgeLayout;
    internal string? CachedBadgeText;
    internal float CachedBadgeMaxW;
    internal TextLayout? MetaLayout;
    internal string? CachedMetaText;
    internal float CachedMetaMaxW;
    internal TextLayout? MarkLayout;
    internal string? CachedMarkText;
    internal float CachedMarkFontSize;
    internal FontWeight CachedMarkWeight;
    internal float CachedMarkBoxW;

    private SocialProofSpringScalar _y;
    private SocialProofSpringScalar _scale;
    private SocialProofTweenScalar _shrinkScale;
    private SocialProofTweenScalar _opacity;
    private SocialProofTweenScalar _contentOpacity;
    private SocialProofTweenScalar _dismissOpacity;
    private bool _useShrinkTween;

    public double OffsetY => _y.Value;
    public double CurrentScale => _useShrinkTween ? _shrinkScale.Value : _scale.Value;
    public double CurrentOpacity => _opacity.Value;
    public double CurrentContentOpacity => _contentOpacity.Value;
    public double CurrentDismissOpacity => _dismissOpacity.Value;
    public double TargetY => _y.Target;
    public double TargetScale => _useShrinkTween ? _shrinkScale.Target : _scale.Target;
    public double TargetOpacity => _opacity.Target;

    public bool IsAnimating =>
        _y.IsAnimating ||
        _scale.IsAnimating ||
        _shrinkScale.IsAnimating ||
        _opacity.IsAnimating ||
        _contentOpacity.IsAnimating ||
        _dismissOpacity.IsAnimating;

    public void Bind(SocialProofEvent ev, SocialProofToastLabels labels, DateTimeOffset now)
    {
        Event = ev;
        IsExiting = false;
        IsCovered = false;
        _useShrinkTween = false;
        RefreshCopy(labels, now);
    }

    public void RefreshCopy(SocialProofToastLabels labels, DateTimeOffset now)
    {
        if (Event is null)
        {
            return;
        }
        NameText = Event.Name;
        ActionSuffix = string.IsNullOrEmpty(Event.Action) ? string.Empty : " " + Event.Action;
        MetaText = SocialProofToastFormat.Meta(Event, now, labels);
        VerifiedText = SocialProofToastFormat.Verified(Event, labels);
        MonogramText = SocialProofToastFormat.Monogram(Event.Name);
        InitialsText = SocialProofToastFormat.PersonInitials(Event.Name);
        AccessibleName = SocialProofToastFormat.Accessible(Event, now, labels);
        DismissLabel = labels.Dismiss(Event.Sentence);
    }

    public void Jump(double y, double scale, double opacity, double contentOpacity, double dismissOpacity)
    {
        _useShrinkTween = false;
        _y.Jump(y);
        _scale.Jump(scale);
        _shrinkScale.Jump(scale);
        _opacity.Jump(opacity);
        _contentOpacity.Jump(contentOpacity);
        _dismissOpacity.Jump(dismissOpacity);
    }

    public void Place(double y, double scale, bool springAnimate)
    {
        _useShrinkTween = false;
        _y.AnimateTo(y, SocialProofToastTokens.MoveSpring, springAnimate, restDelta: 0.08);
        _scale.AnimateTo(scale, SocialProofToastTokens.MoveSpring, springAnimate, restDelta: 0.0008);
    }

    public void SetCovered(bool covered, ArcMotionLevel motion)
    {
        IsCovered = covered;
        double target = covered ? 0.0 : 1.0;
        bool animate = motion != ArcMotionLevel.Off;
        _contentOpacity.AnimateTo(target, SocialProofToastTokens.ContentFadeSeconds, useEnterEase: false, animate);
    }

    public void SetDismissVisible(bool visible, ArcMotionLevel motion)
    {
        double target = visible ? 1.0 : 0.0;
        bool animate = motion != ArcMotionLevel.Off;
        _dismissOpacity.AnimateTo(target, SocialProofToastTokens.DismissFadeSeconds, useEnterEase: false, animate);
    }

    public void FadeTo(double opacity, double durationSeconds, bool useEnterEase, ArcMotionLevel motion)
    {
        bool animate = motion != ArcMotionLevel.Off;
        _opacity.AnimateTo(opacity, durationSeconds, useEnterEase, animate);
    }

    public void MarkExiting(bool steppingBack, double exitDepthY, double exitDepthScale, ArcMotionLevel motion)
    {
        IsExiting = true;
        if (steppingBack)
        {
            Place(exitDepthY, exitDepthScale, motion == ArcMotionLevel.Full);
        }
        else if (motion == ArcMotionLevel.Full)
        {
            double startScale = CurrentScale;
            _shrinkScale.Jump(startScale);
            _shrinkScale.AnimateTo(TargetScale * SocialProofToastTokens.ExitScale, SocialProofToastTokens.ExitFadeSeconds, useEnterEase: false, animate: true);
            _useShrinkTween = true;
        }
        FadeTo(0.0, SocialProofToastTokens.ExitFadeSeconds, useEnterEase: false, motion);
    }

    public void SnapAll()
    {
        _y.Jump(_y.Target);
        _scale.Jump(_scale.Target);
        _shrinkScale.Jump(_shrinkScale.Target);
        _opacity.Jump(_opacity.Target);
        _contentOpacity.Jump(_contentOpacity.Target);
        _dismissOpacity.Jump(_dismissOpacity.Target);
    }

    public bool Step(double dt)
    {
        bool changed = false;
        if (_y.Step(dt, restDelta: 0.08, restVelocity: 0.5)) changed = true;
        if (_scale.Step(dt, restDelta: 0.0008, restVelocity: 0.005)) changed = true;
        if (_shrinkScale.Step(dt)) changed = true;
        if (_opacity.Step(dt)) changed = true;
        if (_contentOpacity.Step(dt)) changed = true;
        if (_dismissOpacity.Step(dt)) changed = true;
        return changed;
    }
}

/// <summary>
/// Retained zero-allocation rendering &amp; spring-stack physics engine for <see cref="SocialProofToast"/>.
/// Paints the full depth-stacked toast deck, avatar/monogram/logo marks, single-line title + meta/badge row,
/// dismiss button, hover/focus highlights, and subtle bottom dwell hairline onto a single <see cref="DrawingSurface"/>
/// with strictly 0 per-frame DOM rebuilds.
/// </summary>
internal sealed class SocialProofToastEngine
{
    internal bool Activity { get; set; }
    private float CardRadius => Activity ? 14 : SocialProofToastTokens.CardRadius;
    private float DismissSize => Activity ? 32 : SocialProofToastTokens.DismissSize;
    private float PadRight => Activity ? 7 : SocialProofToastTokens.CardPadRight;
    private float BadgeSize => Activity ? 14 : SocialProofToastTokens.BadgeGlyphSize;
    private float ContentWidth(Size size) => MathF.Max(16f, size.Width - (Activity ? 0 : SocialProofToastTokens.CardInsetX * 2f));

    // Step back from the top edge while stacked. Fan-out cards keep their full height.
    private float VerticalCenter(SocialProofCardSlot card, Size size, bool top)
    {
        float anchor = top ? SocialProofToastTokens.ShadowPadTop
            : MathF.Max(SocialProofToastTokens.ShadowPadTop, size.Height - SocialProofToastTokens.CardHeight - SocialProofToastTokens.ShadowPadBottom);
        float scale = Activity && !top ? (float)card.CurrentScale : 1;
        return anchor + SocialProofToastTokens.CardHeight * .5f * scale + (float)card.OffsetY;
    }

    private const int PoolSize = 2;

    private readonly List<SocialProofCardSlot> _live = [];
    private readonly List<SocialProofCardSlot> _exiting = [];
    private readonly Stack<SocialProofCardSlot> _pool = new();
    private readonly SocialProofIconCache _iconCache = new();

    public IReadOnlyList<SocialProofCardSlot> LiveCards => _live;
    public int ExitingCount => _exiting.Count;
    public bool HasActiveAnimations
    {
        get
        {
            for (int i = 0; i < _live.Count; i++)
            {
                if (_live[i].IsAnimating) return true;
            }
            return _exiting.Count > 0;
        }
    }

    public SocialProofCardSlot AcquireSlot(SocialProofEvent ev, SocialProofToastLabels labels, DateTimeOffset now)
    {
        var slot = _pool.Count > 0 ? _pool.Pop() : new SocialProofCardSlot();
        slot.Bind(ev, labels, now);
        return slot;
    }

    public SocialProofCardSlot InsertFront(
        SocialProofEvent ev,
        SocialProofToastLabels labels,
        DateTimeOffset now,
        bool animate,
        bool isTopAnchored,
        bool isFanned,
        bool touchMode,
        ArcMotionLevel motion)
    {
        if (ev.Id.Length > 0)
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                if (string.Equals(_live[i].Event.Id, ev.Id, StringComparison.Ordinal))
                {
                    var dup = _live[i];
                    _live.RemoveAt(i);
                    BeginExit(dup, steppingBack: false, maxVisible: 3, isTopAnchored, isFanned, motion);
                    break;
                }
            }
        }

        var slot = AcquireSlot(ev, labels, now);
        _live.Insert(0, slot);

        if (animate && motion != ArcMotionLevel.Off)
        {
            double fromY = motion == ArcMotionLevel.Full
                ? (isTopAnchored ? -SocialProofToastTokens.EnterOffset : SocialProofToastTokens.EnterOffset)
                : 0.0;
            slot.Jump(fromY, 1.0, opacity: 0.0, contentOpacity: 1.0, dismissOpacity: touchMode ? 1.0 : 0.0);
            slot.FadeTo(1.0, Activity ? .128 : SocialProofToastTokens.EnterFadeSeconds, useEnterEase: true, motion);
        }
        else
        {
            slot.Jump(0.0, 1.0, opacity: 1.0, contentOpacity: 1.0, dismissOpacity: touchMode ? 1.0 : 0.0);
        }

        for (int i = 1; i < _live.Count; i++)
        {
            _live[i].RefreshCopy(labels, now);
        }

        return slot;
    }

    public void TrimOverflow(int maxVisible, bool isTopAnchored, bool isFanned, ArcMotionLevel motion)
    {
        int cap = Math.Max(1, maxVisible);
        while (_live.Count > cap)
        {
            var old = _live[^1];
            _live.RemoveAt(_live.Count - 1);
            BeginExit(old, steppingBack: true, cap, isTopAnchored, isFanned, motion);
        }
    }

    public SocialProofEvent? DismissAt(int index, int maxVisible, bool isTopAnchored, bool isFanned, ArcMotionLevel motion)
    {
        if ((uint)index >= (uint)_live.Count)
        {
            return null;
        }
        var card = _live[index];
        _live.RemoveAt(index);
        BeginExit(card, steppingBack: false, maxVisible, isTopAnchored, isFanned, motion);
        return card.Event;
    }

    public void BeginExit(
        SocialProofCardSlot card,
        bool steppingBack,
        int maxVisible,
        bool isTopAnchored,
        bool isFanned,
        ArcMotionLevel motion)
    {
        card.SetCovered(!isFanned, motion);
        if (motion == ArcMotionLevel.Off)
        {
            Recycle(card);
            return;
        }
        double depthY = ComputeOffset(maxVisible, isTopAnchored, isFanned);
        double depthScale = ComputeScale(maxVisible, isFanned);
        card.MarkExiting(steppingBack, depthY, depthScale, motion);
        _exiting.Add(card);
    }

    public void Restack(
        bool animate,
        bool isTopAnchored,
        bool isFanned,
        int hoveredCardIndex,
        bool hasFocus,
        int focusedIndex,
        bool touchMode,
        ArcMotionLevel motion)
    {
        bool springAnimate = animate && motion == ArcMotionLevel.Full;
        for (int i = 0; i < _live.Count; i++)
        {
            var card = _live[i];
            card.ZIndex = 1000 - i;
            bool covered = !isFanned && i > 0;
            card.SetCovered(covered, animate ? motion : ArcMotionLevel.Off);
            bool showDismiss = !covered && (touchMode || hoveredCardIndex == i || (hasFocus && focusedIndex == i));
            card.SetDismissVisible(showDismiss, animate ? motion : ArcMotionLevel.Off);

            double y = ComputeOffset(i, isTopAnchored, isFanned);
            double scale = ComputeScale(i, isFanned);
            if (animate)
            {
                card.Place(y, scale, springAnimate);
            }
            else
            {
                card.Jump(y, scale, card.TargetOpacity, covered ? 0.0 : 1.0, showDismiss ? 1.0 : 0.0);
            }
        }
    }

    public void UpdateDismissVisibility(int hoveredCardIndex, bool hasFocus, int focusedIndex, bool touchMode, bool isFanned, ArcMotionLevel motion)
    {
        for (int i = 0; i < _live.Count; i++)
        {
            bool covered = !isFanned && i > 0;
            bool show = !covered && (touchMode || hoveredCardIndex == i || (hasFocus && focusedIndex == i));
            _live[i].SetDismissVisible(show, motion);
        }
    }

    public void RefreshAllCopy(SocialProofToastLabels labels, DateTimeOffset now)
    {
        for (int i = 0; i < _live.Count; i++)
        {
            _live[i].RefreshCopy(labels, now);
        }
    }

    public bool Step(double dt)
    {
        bool changed = false;
        for (int i = 0; i < _live.Count; i++)
        {
            if (_live[i].Step(dt)) changed = true;
        }
        for (int i = _exiting.Count - 1; i >= 0; i--)
        {
            var card = _exiting[i];
            if (card.Step(dt)) changed = true;
            if (!card.IsAnimating || card.CurrentOpacity <= 0.005)
            {
                _exiting.RemoveAt(i);
                Recycle(card);
                changed = true;
            }
        }
        return changed;
    }

    public void SnapAll()
    {
        for (int i = 0; i < _live.Count; i++)
        {
            _live[i].SnapAll();
        }
        for (int i = _exiting.Count - 1; i >= 0; i--)
        {
            var card = _exiting[i];
            _exiting.RemoveAt(i);
            Recycle(card);
        }
    }

    public void Clear()
    {
        _live.Clear();
        _exiting.Clear();
        _pool.Clear();
    }

    public void DisposeResources()
    {
        Clear();
        _iconCache.Clear();
    }

    private void Recycle(SocialProofCardSlot card)
    {
        if (_pool.Count < PoolSize)
        {
            _pool.Push(card);
        }
    }

    public static double ComputeOffset(int depth, bool isTopAnchored, bool isFanned)
    {
        double step = isFanned
            ? SocialProofToastTokens.CardHeight + SocialProofToastTokens.FanGap
            : SocialProofToastTokens.StackStep;
        return (isTopAnchored ? 1.0 : -1.0) * step * depth;
    }

    public static double ComputeScale(int depth, bool isFanned) =>
        isFanned ? 1.0 : Math.Max(0.5, 1.0 - SocialProofToastTokens.StackScaleStep * depth);

    // ---- Hit-testing & Geometry Inspection ----

    public Rect GetCardVisualRect(int index, Size size, bool isTopAnchored)
    {
        if ((uint)index >= (uint)_live.Count || size.Width <= 0f || size.Height <= 0f)
        {
            return Rect.Empty;
        }
        var card = _live[index];
        return ComputeCardRect(card, size, isTopAnchored);
    }

    public Rect GetDismissVisualRect(int index, Size size, bool isTopAnchored)
    {
        var cardRect = GetCardVisualRect(index, size, isTopAnchored);
        if (cardRect.IsEmpty)
        {
            return Rect.Empty;
        }
        float scale = (float)cardRect.Height / SocialProofToastTokens.CardHeight;
        float btnSize = DismissSize * scale;
        float padRight = PadRight * scale;
        float x = cardRect.Right - padRight - btnSize;
        float y = cardRect.Y + (cardRect.Height - btnSize) * 0.5f;
        return new Rect(x, y, btnSize, btnSize);
    }

    public bool HitTest(Point localPoint, Size size, bool isTopAnchored, out int cardIndex, out bool isDismissButton)
    {
        cardIndex = -1;
        isDismissButton = false;
        if (size.Width <= 0f || size.Height <= 0f)
        {
            return false;
        }
        for (int i = 0; i < _live.Count; i++)
        {
            var rect = ComputeCardRect(_live[i], size, isTopAnchored);
            if (!rect.Contains(localPoint))
            {
                continue;
            }
            cardIndex = i;
            var dismissRect = GetDismissVisualRect(i, size, isTopAnchored);
            var hitDismiss = new Rect(dismissRect.X - 3f, dismissRect.Y - 3f, dismissRect.Width + 6f, dismissRect.Height + 6f);
            if (!_live[i].IsCovered && hitDismiss.Contains(localPoint))
            {
                isDismissButton = true;
            }
            return true;
        }
        return false;
    }

    private Rect ComputeCardRect(SocialProofCardSlot card, Size size, bool isTopAnchored)
    {
        float scale = (float)card.CurrentScale;
        float baseW = ContentWidth(size);
        float w = baseW * scale;
        float h = SocialProofToastTokens.CardHeight * scale;
        float x = (size.Width - w) * 0.5f;
        float centerY = VerticalCenter(card, size, isTopAnchored);
        float y = centerY - h * 0.5f;
        return new Rect(x, y, w, h);
    }

    // ---- Retained Paint ----

    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_stroke2 = new(2f);
    private static readonly VectorPath s_avatarSlotPath = VectorPath.FromRoundRect(
        new RoundRect(
            new Rect(
                SocialProofToastTokens.CardPadLeft,
                (SocialProofToastTokens.CardHeight - SocialProofToastTokens.SlotSize) * 0.5f,
                SocialProofToastTokens.SlotSize,
                SocialProofToastTokens.SlotSize),
            SocialProofToastTokens.SlotSize * 0.5f));
    private static readonly VectorPath s_companySlotPath = VectorPath.FromRoundRect(
        new RoundRect(
            new Rect(
                SocialProofToastTokens.CardPadLeft,
                (SocialProofToastTokens.CardHeight - SocialProofToastTokens.SlotSize) * 0.5f,
                SocialProofToastTokens.SlotSize,
                SocialProofToastTokens.SlotSize),
            SocialProofToastTokens.CompanyMonogramRadius));

    private VectorPath? _cachedCardBorderPath;
    private VectorPath? _cachedFocusBorderPath;
    private float _cachedCardBorderWidth = -1f;

    private VectorPath GetCardBorderPath(float w, float h)
    {
        if (_cachedCardBorderPath is null || MathF.Abs(_cachedCardBorderWidth - w) > 0.01f)
        {
            _cachedCardBorderWidth = w;
            _cachedCardBorderPath = VectorPath.FromRoundRect(new RoundRect(new Rect(0f, 0f, w, h), CardRadius));
            _cachedFocusBorderPath = VectorPath.FromRoundRect(new RoundRect(new Rect(-3f, -3f, w + 6f, h + 6f), CardRadius + 3f));
        }
        return _cachedCardBorderPath;
    }

    private VectorPath GetFocusBorderPath(float w, float h)
    {
        _ = GetCardBorderPath(w, h);
        return _cachedFocusBorderPath!;
    }

    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine textEngine,
        Size size,
        ArcDesignTokens tokens,
        bool isTopAnchored,
        bool isSelectable,
        bool hasFocus,
        int focusedIndex,
        int hoveredCardIndex,
        int hoveredDismissIndex,
        double dwellProgress,
        bool dwellPaused,
        bool showDwellHairline)
    {
        if (size.Width <= 2f || size.Height <= 2f)
        {
            return;
        }

        // 1. Exiting cards behind live cards
        for (int i = _exiting.Count - 1; i >= 0; i--)
        {
            PaintCard(
                dc,
                textEngine,
                _exiting[i],
                size,
                tokens,
                isTopAnchored,
                isFront: false,
                isSelectable: false,
                isHovered: false,
                isDismissHovered: false,
                isFocused: false,
                dwellProgress: 0.0,
                dwellPaused: false,
                showDwellHairline: false);
        }

        // 2. Live cards back-to-front so index 0 (front) always sits cleanly on top
        for (int i = _live.Count - 1; i >= 0; i--)
        {
            PaintCard(
                dc,
                textEngine,
                _live[i],
                size,
                tokens,
                isTopAnchored,
                isFront: i == 0,
                isSelectable: isSelectable,
                isHovered: hoveredCardIndex == i,
                isDismissHovered: hoveredDismissIndex == i,
                isFocused: hasFocus && focusedIndex == i,
                dwellProgress: dwellProgress,
                dwellPaused: dwellPaused,
                showDwellHairline: showDwellHairline);
        }
    }

    private void PaintCard(
        DrawingContext dc,
        TextEngine textEngine,
        SocialProofCardSlot card,
        Size size,
        ArcDesignTokens tokens,
        bool isTopAnchored,
        bool isFront,
        bool isSelectable,
        bool isHovered,
        bool isDismissHovered,
        bool isFocused,
        double dwellProgress,
        bool dwellPaused,
        bool showDwellHairline)
    {
        float opacity = (float)Math.Clamp(card.CurrentOpacity, 0.0, 1.0);
        if (opacity <= 0.008f)
        {
            return;
        }

        float w = ContentWidth(size);
        float h = SocialProofToastTokens.CardHeight;
        float scale = (float)Math.Clamp(card.CurrentScale, 0.25, 1.25);

        dc.Save();
        // Transform around horizontal center & card vertical center (1:1 Avalonia RenderTransform Center)
        float cx = size.Width * 0.5f;
        dc.Translate(cx, VerticalCenter(card, size, isTopAnchored));
        if (MathF.Abs(scale - 1f) > 0.0005f)
        {
            dc.Transform(Matrix3x2.CreateScale(scale, scale));
        }
        dc.Translate(-w * 0.5f, -h * 0.5f);

        var cardRect = new Rect(0f, 0f, w, h);
        var cardRRect = new RoundRect(cardRect, CardRadius);

        // Soft raised elevation shadow (Light & Dark parity)
        float shadowBaseAlpha = (tokens.IsDark ? 0.34f : 0.085f) * opacity;
        if (Activity)
        {
            var shade = new Color(0, 0, 0, shadowBaseAlpha);
            dc.DrawBoxShadow(cardRRect, new BoxShadow(0, 16, 31, -8, ArcSpecialAiParts.ScaleAlpha(shade, 1.4f)));
            dc.DrawBoxShadow(cardRRect, new BoxShadow(0, 3, 8, -2, ArcSpecialAiParts.ScaleAlpha(shade, .5f)));
        }
        else if (shadowBaseAlpha > 0.005f)
        {
            var shadowOuter = new RoundRect(new Rect(-1f, 4f, w + 2f, h + 2f), CardRadius + 1f);
            dc.FillRoundRect(shadowOuter, new Color(0f, 0f, 0f, shadowBaseAlpha * 0.55f));
            var shadowTight = new RoundRect(new Rect(0f, 2f, w, h), CardRadius);
            dc.FillRoundRect(shadowTight, new Color(0f, 0f, 0f, shadowBaseAlpha));
        }

        // Card surface & border
        bool hoverHighlight = isSelectable && isHovered && !card.IsExiting;
        Color surfaceColor = hoverHighlight ? tokens.SurfaceRaised : tokens.Surface;
        Color borderColor = hoverHighlight ? tokens.BorderStrong : Activity ? tokens.BorderSubtle : tokens.Border;

        dc.FillRoundRect(cardRRect, SocialProofToastTokens.WithAlpha(surfaceColor, opacity));
        dc.StrokePath(GetCardBorderPath(w, h), SocialProofToastTokens.WithAlpha(borderColor, opacity), s_stroke1);

        // Keyboard focus ring
        if (isFocused && !card.IsExiting && !Activity)
        {
            dc.StrokePath(GetFocusBorderPath(w, h), SocialProofToastTokens.WithAlpha(tokens.FocusRing, opacity), s_stroke2);
        }

        // Subtle dwell progress hairline along bottom edge of front card
        if (isFront && !card.IsExiting && showDwellHairline && dwellProgress > 0.005)
        {
            float clamped = (float)Math.Clamp(dwellProgress, 0.0, 1.0);
            float lineAlpha = (dwellPaused ? 0.24f : 0.52f) * opacity;
            dc.Save();
            dc.ClipRoundRect(cardRRect);
            float barH = SocialProofToastTokens.DwellHairlineHeight;
            var trackRect = new Rect(0f, h - barH, w, barH);
            dc.FillRect(trackRect, SocialProofToastTokens.WithAlpha(tokens.BorderSubtle, 0.45f * opacity));
            var fillRect = new Rect(0f, h - barH, w * clamped, barH);
            dc.FillRect(fillRect, SocialProofToastTokens.WithAlpha(tokens.Accent, lineAlpha));
            dc.Restore();
        }

        // Card content (fades smoothly to 0 on covered back cards so text never collides)
        float contentAlpha = opacity * (float)Math.Clamp(card.CurrentContentOpacity, 0.0, 1.0);
        if (contentAlpha > 0.01f)
        {
            PaintCardContent(dc, textEngine, card, w, h, tokens, contentAlpha, isDismissHovered, isFocused);
        }

        dc.Restore();
    }

    private void PaintCardContent(
        DrawingContext dc,
        TextEngine textEngine,
        SocialProofCardSlot card,
        float w,
        float h,
        ArcDesignTokens tokens,
        float alpha,
        bool isDismissHovered,
        bool isFocused)
    {
        var ev = card.Event;

        // 1. Mark slot (36x36 vertically centered at x = 14)
        float slotX = SocialProofToastTokens.CardPadLeft;
        float slotY = (h - SocialProofToastTokens.SlotSize) * 0.5f;
        var slotRect = new Rect(slotX, slotY, SocialProofToastTokens.SlotSize, SocialProofToastTokens.SlotSize);

        bool isCompany = ev.Actor == SocialProofActor.Company;
        bool hasLogo = ev.Logo is not null;
        bool isAvatar = !isCompany && !hasLogo;
        float slotRadius = isCompany && !Activity ? SocialProofToastTokens.CompanyMonogramRadius : SocialProofToastTokens.SlotSize * 0.5f;
        var slotRRect = new RoundRect(slotRect, slotRadius);

        if (isAvatar && Activity)
        {
            GrowthMarks.PaintAvatar(dc, ev.Id, slotRect, alpha);
        }
        else if (isAvatar)
        {
            var (fill, fg, edge) = SocialProofToastTokens.AvatarPalette(ev.Name, tokens, ev.AvatarTint);
            dc.FillRoundRect(slotRRect, SocialProofToastTokens.WithAlpha(fill, alpha));
            dc.StrokePath(s_avatarSlotPath, SocialProofToastTokens.WithAlpha(edge, alpha), s_stroke1);
            DrawCenteredText(
                dc,
                textEngine,
                card,
                card.InitialsText,
                slotRect,
                SocialProofToastTokens.AvatarInitialsFontSize,
                FontWeight.SemiBold,
                SocialProofToastTokens.WithAlpha(fg, alpha));
        }
        else
        {
            dc.FillRoundRect(slotRRect, SocialProofToastTokens.WithAlpha(tokens.SurfaceMuted, alpha));
            dc.StrokePath(isCompany && !Activity ? s_companySlotPath : s_avatarSlotPath, SocialProofToastTokens.WithAlpha(Activity ? tokens.Border : tokens.BorderSubtle, alpha), s_stroke1);
            if (hasLogo && ev.Logo is not null)
            {
                float logoOffset = (SocialProofToastTokens.SlotSize - SocialProofToastTokens.LogoSize) * 0.5f;
                var logoRect = new Rect(
                    slotX + logoOffset,
                    slotY + logoOffset,
                    SocialProofToastTokens.LogoSize,
                    SocialProofToastTokens.LogoSize);
                Color ink = Activity && ev.Id == "raycast" ? Color.FromRgb(255, 99, 99) : tokens.Foreground;
                _iconCache.Draw(dc, ev.Logo, logoRect, SocialProofToastTokens.WithAlpha(ink, alpha));
            }
            else
            {
                DrawCenteredText(
                    dc,
                    textEngine,
                    card,
                    card.MonogramText,
                    slotRect,
                    Activity ? 13 : SocialProofToastTokens.TitleFontSize,
                    FontWeight.Medium,
                    SocialProofToastTokens.WithAlpha(tokens.Foreground, alpha));
            }
        }

        // 2. Center text stack
        float textX = slotX + SocialProofToastTokens.SlotSize + SocialProofToastTokens.TextMarginLeft;
        float dismissReserve = DismissSize + PadRight + (Activity ? 6 : SocialProofToastTokens.TextMarginRight);
        float textWidth = MathF.Max(16f, w - textX - dismissReserve);

        float totalTextH = SocialProofToastTokens.TitleLineHeight + SocialProofToastTokens.MetaLineHeight;
        float textTop = (h - totalTextH) * 0.5f - (Activity ? 1 : 0);

        // Line 1: Name (Medium, Foreground) + Action (Regular, TextSecondary), truncated cleanly
        PaintTitleLine(dc, textEngine, card, textX, textTop, textWidth, tokens, alpha);

        // Line 2: Meta + Time, followed by Verified badge right after (meta truncates first, badge keeps full width!)
        float metaY = textTop + SocialProofToastTokens.TitleLineHeight + (Activity ? 2 : 0);
        PaintMetaRow(dc, textEngine, card, textX, metaY, textWidth, tokens, alpha);

        // 3. Dismiss button (24x24 round, vertically centered on right)
        float dismissAlpha = alpha * (float)Math.Clamp(card.CurrentDismissOpacity, 0.0, 1.0);
        if (dismissAlpha > 0.01f)
        {
            float btnSize = DismissSize;
            float btnX = w - PadRight - btnSize;
            float btnY = (h - btnSize) * 0.5f;
            var btnRect = new Rect(btnX, btnY, btnSize, btnSize);
            if (Activity && isFocused)
            {
                var ring = new RoundRect(new Rect(btnX - 2, btnY - 2, btnSize + 4, btnSize + 4), 14);
                dc.StrokePath(VectorPath.FromRoundRect(ring), ArcSpecialAiParts.WithAlpha(tokens.Accent, dismissAlpha), s_stroke2);
            }
            if (isDismissHovered)
            {
                dc.FillRoundRect(
                    new RoundRect(btnRect, btnSize * 0.5f),
                    SocialProofToastTokens.WithAlpha(tokens.SurfaceMuted, dismissAlpha));
            }
            float iconPad = (btnSize - SocialProofToastTokens.DismissGlyphSize) * 0.5f;
            var xRect = new Rect(btnX + iconPad, btnY + iconPad, SocialProofToastTokens.DismissGlyphSize, SocialProofToastTokens.DismissGlyphSize);
            Color xColor = isDismissHovered ? tokens.Foreground : tokens.TextMuted;
            _iconCache.Draw(dc, ArcIcons.X, xRect, SocialProofToastTokens.WithAlpha(xColor, dismissAlpha));
        }
    }

    private void PaintTitleLine(
        DrawingContext dc,
        TextEngine engine,
        SocialProofCardSlot card,
        float x,
        float y,
        float maxWidth,
        ArcDesignTokens tokens,
        float alpha)
    {
        if (string.IsNullOrEmpty(card.NameText) && string.IsNullOrEmpty(card.ActionSuffix))
        {
            return;
        }

        Color nameColor = SocialProofToastTokens.WithAlpha(tokens.Foreground, alpha);
        Color actionColor = SocialProofToastTokens.WithAlpha(tokens.TextSecondary, alpha);
        uint nameKey = PackRgba(nameColor);
        uint actionKey = PackRgba(actionColor);

        if (!ReferenceEquals(card.CachedEngine, engine))
        {
            card.CachedEngine = engine;
            card.TitleLayout = null;
            card.BadgeLayout = null;
            card.MetaLayout = null;
            card.MarkLayout = null;
        }

        var layout = card.TitleLayout;
        if (layout is null
            || !string.Equals(card.CachedTitleName, card.NameText, StringComparison.Ordinal)
            || !string.Equals(card.CachedTitleAction, card.ActionSuffix, StringComparison.Ordinal)
            || MathF.Abs(card.CachedTitleMaxW - maxWidth) > 0.5f
            || card.CachedTitleNameColor != nameKey
            || card.CachedTitleActionColor != actionKey)
        {
            var actionStyle = new TextStyle
            {
                FontFamilies = SocialProofToastTokens.UiFonts,
                FontSize = Activity ? 13 : SocialProofToastTokens.TitleFontSize,
                LetterSpacing = Activity ? .18f : 0,
                FontWeight = FontWeight.Normal,
                Color = actionColor,
            };
            var nameStyle = new TextStyle
            {
                FontFamilies = SocialProofToastTokens.UiFonts,
                FontSize = Activity ? 13 : SocialProofToastTokens.TitleFontSize,
                LetterSpacing = Activity ? .18f : 0,
                FontWeight = FontWeight.Medium,
                Color = nameColor,
            };
            var para = new ParagraphStyle
            {
                TextStyle = actionStyle,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
                Ellipsis = "\u2026",
            };

            var pb = engine.CreateParagraphBuilder(para);
            if (!string.IsNullOrEmpty(card.NameText))
            {
                pb.PushStyle(nameStyle);
                pb.AddText(card.NameText);
                pb.Pop();
            }
            if (!string.IsNullOrEmpty(card.ActionSuffix))
            {
                pb.AddText(card.ActionSuffix);
            }
            layout = pb.Build();
            layout.Layout(maxWidth);
            card.TitleLayout = layout;
            card.CachedTitleName = card.NameText;
            card.CachedTitleAction = card.ActionSuffix;
            card.CachedTitleMaxW = maxWidth;
            card.CachedTitleNameColor = nameKey;
            card.CachedTitleActionColor = actionKey;
        }

        float drawY = y + MathF.Max(0f, (SocialProofToastTokens.TitleLineHeight - layout.Height) * 0.5f);
        layout.Paint(dc, new Point(x, drawY));
    }

    private void PaintMetaRow(
        DrawingContext dc,
        TextEngine engine,
        SocialProofCardSlot card,
        float x,
        float y,
        float maxWidth,
        ArcDesignTokens tokens,
        float alpha)
    {
        bool hasMeta = !string.IsNullOrEmpty(card.MetaText);
        bool hasBadge = !string.IsNullOrEmpty(card.VerifiedText);
        if (!hasMeta && !hasBadge)
        {
            return;
        }

        float gap = hasMeta && hasBadge ? (Activity ? 12 : SocialProofToastTokens.BadgeSpacing) : 0f;
        float badgeWidth = 0f;
        TextLayout? badgeLayout = null;
        Color badgeTextColor = SocialProofToastTokens.WithAlpha(tokens.TextSecondary, alpha);

        if (hasBadge)
        {
            float badgeMaxTextW = MathF.Max(1f, maxWidth - gap - BadgeSize - SocialProofToastTokens.BadgeGap);
            badgeLayout = card.BadgeLayout;
            if (badgeLayout is null
                || !string.Equals(card.CachedBadgeText, card.VerifiedText, StringComparison.Ordinal)
                || MathF.Abs(card.CachedBadgeMaxW - badgeMaxTextW) > 0.5f)
            {
                var badgeStyle = new TextStyle
                {
                    FontFamilies = SocialProofToastTokens.UiFonts,
                    FontSize = SocialProofToastTokens.MetaFontSize,
                    LetterSpacing = Activity ? .22f : 0,
                    FontWeight = FontWeight.Normal,
                    Color = Color.Black,
                };
                var badgePara = new ParagraphStyle
                {
                    TextStyle = badgeStyle,
                    MaxLines = 1,
                    WhiteSpace = WhiteSpace.NoWrap,
                    Ellipsis = "\u2026",
                };
                badgeLayout = engine.CreateLayout(card.VerifiedText!, badgePara, badgeMaxTextW);
                card.BadgeLayout = badgeLayout;
                card.CachedBadgeText = card.VerifiedText;
                card.CachedBadgeMaxW = badgeMaxTextW;
            }
            badgeWidth = BadgeSize + SocialProofToastTokens.BadgeGap + badgeLayout.Width;
        }

        float metaWidth = 0f;
        if (hasMeta)
        {
            float metaMaxW = MathF.Max(0f, maxWidth - gap - badgeWidth);
            if (metaMaxW > 6f)
            {
                Color metaColor = SocialProofToastTokens.WithAlpha(tokens.TextMuted, alpha);
                var metaLayout = card.MetaLayout;
                if (metaLayout is null
                    || !string.Equals(card.CachedMetaText, card.MetaText, StringComparison.Ordinal)
                    || MathF.Abs(card.CachedMetaMaxW - metaMaxW) > 0.5f)
                {
                    var metaStyle = new TextStyle
                    {
                        FontFamilies = SocialProofToastTokens.UiFonts,
                        FontSize = SocialProofToastTokens.MetaFontSize,
                        LetterSpacing = Activity ? .22f : 0,
                        FontWeight = FontWeight.Normal,
                        Color = Color.Black,
                    };
                    var metaPara = new ParagraphStyle
                    {
                        TextStyle = metaStyle,
                        MaxLines = 1,
                        WhiteSpace = WhiteSpace.NoWrap,
                        Ellipsis = "\u2026",
                    };
                    metaLayout = engine.CreateLayout(card.MetaText, metaPara, metaMaxW);
                    card.MetaLayout = metaLayout;
                    card.CachedMetaText = card.MetaText;
                    card.CachedMetaMaxW = metaMaxW;
                }
                float metaDrawY = y + MathF.Max(0f, (SocialProofToastTokens.MetaLineHeight - metaLayout.Height) * 0.5f);
                metaLayout.Paint(dc, new Point(x, metaDrawY), new Paint(metaColor));
                metaWidth = MathF.Min(metaLayout.Width, metaMaxW);
            }
        }

        if (hasBadge && badgeLayout is not null)
        {
            float badgeX = x + (metaWidth > 0f ? metaWidth + gap : 0f);
            float glyphY = y + (SocialProofToastTokens.MetaLineHeight - BadgeSize) * 0.5f;
            if (Activity && metaWidth > 0)
                dc.FillCircle(new Point(badgeX - gap * .5f, y + 8), .85f, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha));
            _iconCache.Draw(
                dc,
                Activity ? GrowthMarks.Verified : ArcIcons.CircleCheck,
                new Rect(badgeX, glyphY, BadgeSize, BadgeSize),
                SocialProofToastTokens.WithAlpha(Activity ? tokens.Accent : tokens.Success, alpha));

            float badgeTextX = badgeX + BadgeSize + SocialProofToastTokens.BadgeGap;
            float badgeTextY = y + MathF.Max(0f, (SocialProofToastTokens.MetaLineHeight - badgeLayout.Height) * 0.5f);
            badgeLayout.Paint(dc, new Point(badgeTextX, badgeTextY), new Paint(badgeTextColor));
        }
    }

    private static void DrawCenteredText(
        DrawingContext dc,
        TextEngine engine,
        SocialProofCardSlot card,
        string text,
        Rect box,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        if (!ReferenceEquals(card.CachedEngine, engine))
        {
            card.CachedEngine = engine;
            card.TitleLayout = null;
            card.BadgeLayout = null;
            card.MetaLayout = null;
            card.MarkLayout = null;
        }
        var layout = card.MarkLayout;
        if (layout is null
            || !string.Equals(card.CachedMarkText, text, StringComparison.Ordinal)
            || MathF.Abs(card.CachedMarkFontSize - fontSize) > 0.05f
            || card.CachedMarkWeight != weight
            || MathF.Abs(card.CachedMarkBoxW - box.Width) > 0.5f)
        {
            var style = new TextStyle
            {
                FontFamilies = SocialProofToastTokens.UiFonts,
                FontSize = fontSize,
                FontWeight = weight,
                Color = Color.Black,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            layout = engine.CreateLayout(text, para, box.Width);
            card.MarkLayout = layout;
            card.CachedMarkText = text;
            card.CachedMarkFontSize = fontSize;
            card.CachedMarkWeight = weight;
            card.CachedMarkBoxW = box.Width;
        }
        float tx = box.X + (box.Width - layout.Width) * 0.5f;
        float ty = box.Y + (box.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(tx, ty), new Paint(color));
    }
}
