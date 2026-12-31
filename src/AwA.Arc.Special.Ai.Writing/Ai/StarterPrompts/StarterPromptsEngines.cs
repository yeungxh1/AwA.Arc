using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild gliding highlight pill renderer for the <see cref="StarterPrompts"/>
/// category filter tabs. Animates X and Width on the bounce-free 0.26s settle spring under <c>Full</c> motion;
/// snaps immediately under <c>Reduced</c>/<c>Off</c>.
/// </summary>
internal sealed class StarterPromptsTabGlideEngine
{
    public bool Conversation { get; set; }
    private double _x;
    private double _vx;
    private double _targetX;
    private double _width;
    private double _vw;
    private double _targetWidth;
    private bool _hasTarget;

    public bool HasTarget => _hasTarget;
    public double CurrentX => _x;
    public double CurrentWidth => _width;
    public double TargetX => _targetX;
    public double TargetWidth => _targetWidth;
    public int PaintCount { get; private set; }

    public bool IsAnimating =>
        _hasTarget
        && (Math.Abs(_x - _targetX) > 0.05 || Math.Abs(_vx) > 0.05
            || Math.Abs(_width - _targetWidth) > 0.05 || Math.Abs(_vw) > 0.05);

    public bool MoveTo(double targetX, double targetWidth, ArcMotionLevel level, bool animate)
    {
        if (targetWidth <= 0.5) return false;
        if (_hasTarget && Math.Abs(_targetX - targetX) < 0.25 && Math.Abs(_targetWidth - targetWidth) < 0.25)
        {
            return false;
        }

        _targetX = targetX;
        _targetWidth = targetWidth;

        if (!_hasTarget || !animate || level != ArcMotionLevel.Full)
        {
            _x = targetX;
            _vx = 0.0;
            _width = targetWidth;
            _vw = 0.0;
            _hasTarget = true;
            return true;
        }

        _hasTarget = true;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_hasTarget || !IsAnimating) return false;
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }

        bool movedX = StarterPromptsToken.StepCriticallyDamped(ref _x, ref _vx, _targetX, dt, StarterPromptsToken.SettleOmega, 0.05, 0.05);
        bool movedW = StarterPromptsToken.StepCriticallyDamped(ref _width, ref _vw, _targetWidth, dt, StarterPromptsToken.SettleOmega, 0.05, 0.05);
        return movedX || movedW;
    }

    public void Snap()
    {
        _x = _targetX;
        _vx = 0.0;
        _width = _targetWidth;
        _vw = 0.0;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (!_hasTarget || _width <= 1.0 || bounds.Height <= 1.0) return;

        float pad = Conversation ? 4 : StarterPromptsToken.TabTrackPadding;
        float h = MathF.Max(1f, bounds.Height - pad * 2f);
        float radius = Conversation ? 10f : h * 0.5f;
        var pill = new Rect((float)_x, pad, (float)_width, h);

        bool dark = StarterPromptsToken.IsDarkPalette(tokens);
        Color shadow = dark ? new Color(0f, 0f, 0f, 0.28f) : new Color(0f, 0f, 0f, 0.07f);
        dc.FillRoundRect(new RoundRect(new Rect(pill.X, pill.Y + 1f, pill.Width, pill.Height), radius), shadow);
        dc.FillRoundRect(new RoundRect(pill, radius), tokens.Surface);
        dc.StrokeRoundRect(
            new RoundRect(pill, radius),
            ArcSpecialAiParts.WithAlpha(tokens.Border, dark ? 0.85f : 0.95f),
            new Stroke(1f));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild shuffle icon renderer: draws the Lucide shuffle glyph with a crisp
/// 360° spring rotation kick when triggered under <c>Full</c> motion.
/// </summary>
internal sealed class StarterPromptsShuffleEngine
{
    private double _spinElapsed = StarterPromptsToken.ShuffleSpinSeconds;
    private bool _spinning;
    private bool _enabled = true;
    private bool _hovered;

    public int PaintCount { get; private set; }
    public bool IsAnimating => _spinning;
    public double SpinProgress => _spinning
        ? Math.Clamp(_spinElapsed / StarterPromptsToken.ShuffleSpinSeconds, 0.0, 1.0)
        : 0.0;

    public void SetState(bool enabled, bool hovered)
    {
        _enabled = enabled;
        _hovered = hovered;
    }

    public void TriggerSpin(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            _spinning = false;
            _spinElapsed = StarterPromptsToken.ShuffleSpinSeconds;
            return;
        }
        _spinning = true;
        _spinElapsed = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_spinning) return false;
        if (level != ArcMotionLevel.Full)
        {
            _spinning = false;
            _spinElapsed = StarterPromptsToken.ShuffleSpinSeconds;
            return true;
        }
        _spinElapsed += Math.Min(dt, 0.05);
        if (_spinElapsed >= StarterPromptsToken.ShuffleSpinSeconds)
        {
            _spinning = false;
            _spinElapsed = StarterPromptsToken.ShuffleSpinSeconds;
        }
        return true;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, StarterPromptsIconCache icons)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float size = 15f;
        float cx = bounds.Width * 0.5f;
        float cy = bounds.Height * 0.5f;
        Color col = !_enabled
            ? ArcSpecialAiParts.WithAlpha(tokens.TextMuted, 0.55f)
            : _hovered
                ? tokens.Foreground
                : tokens.TextSecondary;

        dc.Save();
        if (_spinning)
        {
            double t = StarterPromptsToken.EaseEnter(_spinElapsed / StarterPromptsToken.ShuffleSpinSeconds);
            float angle = (float)(t * Math.PI * 2.0);
            dc.Transform(Matrix3x2.CreateRotation(angle, new Vector2(cx, cy)));
        }
        icons.Draw(dc, StarterPromptsIcons.Shuffle, new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), col);
        dc.Restore();
    }
}

/// <summary>
/// Retained zero-DOM-rebuild starter card renderer for one fixed slot inside <see cref="StarterPrompts"/>:
/// <list type="bullet">
///   <item>Staggered 2-phase content crossfade: <c>35 ms × slot</c> delay → <c>100 ms</c> fade out → midpoint swap →
///     <c>160 ms</c> fade in + <c>2 px</c> rise on <c>EaseEnter</c>.</item>
///   <item>Critically damped hover/focus spring: <c>-2 px</c> subtle lift, surface-muted fill, border-strong stroke,
///     and top-right <c>ArrowUpRight</c> slide-in reveal.</item>
///   <item>Connected app mark square (26×26, radius 8) in <c>AccentSubtle</c> with <c>Accent</c> glyph or monogram
///     letter, or category glyph in <c>SurfaceMuted</c>.</item>
///   <item>Loading skeleton mode with 1.6 s breathing opacity cycle under <c>Full</c> motion (static under <c>Reduced</c>/<c>Off</c>).</item>
/// </list>
/// </summary>
internal sealed class StarterPromptsCardEngine
{
    public bool Conversation { get; set; }
    private static readonly Stroke s_focusRingStroke = new(2f);
    private static readonly Stroke s_cardBorderStroke = new(1f);
    private static readonly ParagraphStyle s_letterPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = StarterPromptsToken.UiFonts,
            FontSize = 11f,
            FontWeight = FontWeight.SemiBold,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
    private static readonly ParagraphStyle s_appPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = StarterPromptsToken.UiFonts,
            FontSize = StarterPromptsToken.AppFontSize,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
    private static readonly ParagraphStyle s_titlePara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = StarterPromptsToken.UiFonts,
            FontSize = StarterPromptsToken.TitleFontSize,
            LineHeight = new AwAUI.Text.LineHeight(new PixelLineHeight(StarterPromptsToken.TitleLineHeight)),
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
    private static readonly ParagraphStyle s_descPara = new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = StarterPromptsToken.UiFonts,
            FontSize = StarterPromptsToken.CardDescriptionFontSize,
            LineHeight = new AwAUI.Text.LineHeight(new PixelLineHeight(StarterPromptsToken.CardDescriptionLineHeight)),
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private TextEngine? _cachedEngine;
    private TextLayout? _letterLayout;
    private string? _cachedLetter;
    private TextLayout? _appLayout;
    private string? _cachedAppName;
    private float _cachedAppRoom = float.NaN;
    private TextLayout? _titleLayout;
    private string? _cachedTitle;
    private float _cachedTitleW = float.NaN;
    private TextLayout? _descLayout;
    private string? _cachedDesc;
    private float _cachedDescW = float.NaN;

    private enum SwapPhase
    {
        Idle,
        DelayOut,
        FadingOut,
        DelayIn,
        FadingIn,
    }

    private StarterPrompt? _displayedPrompt;
    private StarterPromptCategory? _displayedCategory;
    private StarterPrompt? _targetPrompt;
    private StarterPromptCategory? _targetCategory;

    private SwapPhase _swapPhase = SwapPhase.Idle;
    private double _swapElapsed;
    private double _swapDelay;
    private double _contentOpacity = 1.0;
    private float _contentRise;

    private bool _isLoading;
    private double _skeletonPhase;

    private bool _hovered;
    private bool _pressed;
    private bool _focused;
    private double _hoverProgress;
    private double _hoverVel;

    public StarterPrompt? Prompt => _displayedPrompt;
    public StarterPrompt? Target => _targetPrompt;
    public bool IsSwapping => _swapPhase != SwapPhase.Idle;
    public double ContentOpacity => _contentOpacity;
    public float ContentRise => _contentRise;
    public double HoverProgress => _hoverProgress;
    public bool IsLoading => _isLoading;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_swapPhase != SwapPhase.Idle) return true;
        if (_isLoading && level == ArcMotionLevel.Full) return true;
        double hoverTarget = (_hovered || _focused) && !_isLoading && _targetPrompt is not null ? 1.0 : 0.0;
        return Math.Abs(_hoverProgress - hoverTarget) > 0.005 || Math.Abs(_hoverVel) > 0.005;
    }

    public void SetLoading(bool loading)
    {
        _isLoading = loading;
        if (!loading)
        {
            _skeletonPhase = 0.0;
        }
    }

    public void SetInteraction(bool hovered, bool pressed, bool focused, ArcMotionLevel level)
    {
        _hovered = hovered;
        _pressed = pressed;
        _focused = focused;
        if (level != ArcMotionLevel.Full)
        {
            _hoverProgress = (_hovered || _focused) && !_isLoading && _targetPrompt is not null ? 1.0 : 0.0;
            _hoverVel = 0.0;
        }
    }

    /// <summary>
    /// Moves this card slot to <paramref name="prompt"/>. Under <c>Full</c> motion with <paramref name="animate"/> = true,
    /// runs the staggered 2-phase crossfade (35ms*i delay, 100ms out, midpoint swap, 160ms in + 2px rise).
    /// Under <c>Reduced</c>/<c>Off</c> or non-animated updates, applies immediately.
    /// </summary>
    public void SwapTo(
        StarterPrompt? prompt,
        StarterPromptCategory? category,
        double delaySeconds,
        bool animate,
        bool fromEmpty,
        ArcMotionLevel level)
    {
        _targetPrompt = prompt;
        _targetCategory = category;

        if (fromEmpty)
        {
            _displayedPrompt = null;
            _displayedCategory = null;
            _contentOpacity = 0.0;
        }

        bool same = ReferenceEquals(prompt, _displayedPrompt) && ReferenceEquals(category, _displayedCategory);
        if (same && _swapPhase == SwapPhase.Idle && !fromEmpty)
        {
            return;
        }

        if (!animate || _isLoading || level != ArcMotionLevel.Full)
        {
            _displayedPrompt = prompt;
            _displayedCategory = category;
            _swapPhase = SwapPhase.Idle;
            _swapElapsed = 0.0;
            _swapDelay = 0.0;
            _contentOpacity = 1.0;
            _contentRise = 0f;
            return;
        }

        _swapDelay = Math.Max(0.0, delaySeconds);
        _swapElapsed = 0.0;

        if (_displayedPrompt is not null && _contentOpacity > 0.01)
        {
            _swapPhase = _swapDelay > 0.0 ? SwapPhase.DelayOut : SwapPhase.FadingOut;
        }
        else
        {
            _displayedPrompt = prompt;
            _displayedCategory = category;
            _contentOpacity = 0.0;
            _contentRise = StarterPromptsToken.CardRisePx;
            _swapPhase = _swapDelay > 0.0 ? SwapPhase.DelayIn : SwapPhase.FadingIn;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        double clampedDt = Math.Min(Math.Max(0.0, dt), 0.05);

        // 1. Skeleton breathing (1.6s period in Full motion)
        if (_isLoading)
        {
            if (level == ArcMotionLevel.Full)
            {
                _skeletonPhase = (_skeletonPhase + clampedDt / StarterPromptsToken.SkeletonBreathPeriodSec) % 1.0;
                changed = true;
            }
            else if (_skeletonPhase != 0.0)
            {
                _skeletonPhase = 0.0;
                changed = true;
            }
        }

        // 2. Staggered 2-phase content crossfade
        if (_swapPhase != SwapPhase.Idle)
        {
            if (level != ArcMotionLevel.Full)
            {
                _displayedPrompt = _targetPrompt;
                _displayedCategory = _targetCategory;
                _swapPhase = SwapPhase.Idle;
                _contentOpacity = 1.0;
                _contentRise = 0f;
                changed = true;
            }
            else
            {
                _swapElapsed += clampedDt;
                changed = true;

                switch (_swapPhase)
                {
                    case SwapPhase.DelayOut:
                        if (_swapElapsed >= _swapDelay)
                        {
                            _swapElapsed -= _swapDelay;
                            _swapPhase = SwapPhase.FadingOut;
                            goto case SwapPhase.FadingOut;
                        }
                        break;

                    case SwapPhase.FadingOut:
                    {
                        double t = _swapElapsed / StarterPromptsToken.CardOutSeconds;
                        if (t >= 1.0)
                        {
                            _displayedPrompt = _targetPrompt;
                            _displayedCategory = _targetCategory;
                            _contentOpacity = 0.0;
                            _contentRise = StarterPromptsToken.CardRisePx;
                            _swapElapsed = Math.Max(0.0, _swapElapsed - StarterPromptsToken.CardOutSeconds);
                            _swapPhase = SwapPhase.FadingIn;
                            goto case SwapPhase.FadingIn;
                        }
                        _contentOpacity = 1.0 - StarterPromptsToken.EaseStandard(t);
                        break;
                    }

                    case SwapPhase.DelayIn:
                        if (_swapElapsed >= _swapDelay)
                        {
                            _swapElapsed -= _swapDelay;
                            _swapPhase = SwapPhase.FadingIn;
                            goto case SwapPhase.FadingIn;
                        }
                        break;

                    case SwapPhase.FadingIn:
                    {
                        double t = _swapElapsed / StarterPromptsToken.CardInSeconds;
                        if (t >= 1.0)
                        {
                            _contentOpacity = 1.0;
                            _contentRise = 0f;
                            _swapPhase = SwapPhase.Idle;
                            _swapElapsed = 0.0;
                        }
                        else
                        {
                            double e = StarterPromptsToken.EaseEnter(t);
                            _contentOpacity = e;
                            _contentRise = StarterPromptsToken.CardRisePx * (float)(1.0 - e);
                        }
                        break;
                    }
                }
            }
        }

        // 3. Hover / focus spring lift + arrow reveal
        double hoverTarget = (_hovered || _focused) && !_isLoading && _targetPrompt is not null ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (Math.Abs(_hoverProgress - hoverTarget) > 0.001)
            {
                _hoverProgress = hoverTarget;
                _hoverVel = 0.0;
                changed = true;
            }
        }
        else if (Math.Abs(_hoverProgress - hoverTarget) > 0.005 || Math.Abs(_hoverVel) > 0.005)
        {
            StarterPromptsToken.StepCriticallyDamped(
                ref _hoverProgress,
                ref _hoverVel,
                hoverTarget,
                clampedDt,
                StarterPromptsToken.HoverOmega,
                0.005,
                0.005);
            changed = true;
        }

        return changed;
    }

    public void Paint(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        StarterPromptsIconCache icons,
        ArcMotionLevel level)
    {
        PaintCount++;
        if (bounds.Width <= 2f || bounds.Height <= 2f) return;

        // Empty slot (not loading, no displayed or target prompt): stays invisible, preserves grid height
        if (!_isLoading && _displayedPrompt is null && _targetPrompt is null)
        {
            return;
        }

        // Inset 3px so focus ring & -2px hover lift fit cleanly inside surface bounds without clipping
        float inset = Conversation ? .5f : 3f;
        float hoverT = (float)Math.Clamp(_hoverProgress, 0.0, 1.0);
        float liftY = (Conversation || _isLoading || level != ArcMotionLevel.Full) ? 0f : -StarterPromptsToken.CardHoverLiftPx * hoverT;
        if (!Conversation && _pressed && !_isLoading) liftY += 0.75f;

        var frameRect = new Rect(
            inset,
            inset + liftY,
            MathF.Max(1f, bounds.Width - inset * 2f),
            MathF.Max(1f, bounds.Height - inset * 2f));
        float radius = Conversation ? 14 : StarterPromptsToken.CardCornerRadius;

        // Focus ring (2px, 3px outside card frame)
        if (!Conversation && _focused && !_isLoading && _targetPrompt is not null)
        {
            var ringRect = new Rect(
                frameRect.X - 2f,
                frameRect.Y - 2f,
                frameRect.Width + 4f,
                frameRect.Height + 4f);
            dc.StrokeRoundRect(
                new RoundRect(ringRect, StarterPromptsToken.CardFocusRingRadius),
                tokens.FocusRing,
                s_focusRingStroke);
        }

        // Card frame fill + border
        Color bg;
        Color border;
        if (_isLoading)
        {
            bg = tokens.Surface;
            border = Conversation ? tokens.Border : tokens.BorderSubtle;
        }
        else
        {
            bg = StarterPromptsToken.LerpColor(tokens.Surface, tokens.SurfaceMuted, hoverT);
            border = Conversation && (_focused || (Selected is not null && _displayedPrompt == Selected))
                ? tokens.BorderStrong
                : StarterPromptsToken.LerpColor(tokens.Border, tokens.BorderStrong, Conversation ? hoverT * .65f : hoverT);
        }

        // Subtle resting/hover shadow
        bool dark = StarterPromptsToken.IsDarkPalette(tokens);
        if (!Conversation && !_isLoading && hoverT > 0.02f)
        {
            Color shadowCol = dark
                ? new Color(0f, 0f, 0f, 0.24f * hoverT)
                : new Color(0f, 0f, 0f, 0.06f * hoverT);
            dc.FillRoundRect(
                new RoundRect(new Rect(frameRect.X, frameRect.Y + 2f, frameRect.Width, frameRect.Height), radius),
                shadowCol);
        }

        dc.FillRoundRect(new RoundRect(frameRect, radius), bg);
        dc.StrokeRoundRect(new RoundRect(frameRect, radius), border, s_cardBorderStroke);

        float innerX = frameRect.X + StarterPromptsToken.CardPaddingX;
        float innerY = frameRect.Y + StarterPromptsToken.CardPaddingY;
        float innerW = MathF.Max(1f, frameRect.Width - StarterPromptsToken.CardPaddingX * 2f);

        if (_isLoading)
        {
            PaintSkeleton(dc, innerX, innerY, innerW, tokens, level);
            return;
        }

        var prompt = _displayedPrompt;
        if (prompt is null || _contentOpacity <= 0.005)
        {
            return;
        }

        float alpha = (float)Math.Clamp(_contentOpacity, 0.0, 1.0);
        float riseY = _contentRise;
        if (Conversation)
        {
            if (textEngine is not null)
                PaintConversationCard(dc, textEngine, icons, prompt, bounds.Width, tokens, alpha, riseY);
            return;
        }

        // 1. Mark square (26x26, radius 8) + App name + top-right hover arrow
        var app = prompt.ResolveApp();
        bool hasApp = app is not null;
        float markSize = StarterPromptsToken.MarkSize;
        var markRect = new Rect(innerX, innerY + riseY, markSize, markSize);

        Color markBg = hasApp
            ? ArcSpecialAiParts.ScaleAlpha(tokens.AccentSubtle, alpha)
            : ArcSpecialAiParts.ScaleAlpha(tokens.SurfaceMuted, alpha);
        dc.FillRoundRect(new RoundRect(markRect, StarterPromptsToken.MarkCornerRadius), markBg);

        SvgDocument? markDoc = hasApp
            ? app!.Mark
            : _displayedCategory?.Icon ?? StarterPromptsPresets.FallbackCategoryIcon(prompt.Category);

        if (textEngine is not null && !ReferenceEquals(_cachedEngine, textEngine))
        {
            _cachedEngine = textEngine;
            _letterLayout = null;
            _appLayout = null;
            _titleLayout = null;
            _descLayout = null;
        }

        if (markDoc is not null)
        {
            float gs = StarterPromptsToken.MarkGlyphSize;
            float gx = markRect.X + (markSize - gs) * 0.5f;
            float gy = markRect.Y + (markSize - gs) * 0.5f;
            Color glyphCol = hasApp
                ? ArcSpecialAiParts.ScaleAlpha(tokens.Accent, alpha)
                : ArcSpecialAiParts.ScaleAlpha(tokens.TextSecondary, alpha);
            icons.Draw(dc, markDoc, new Rect(gx, gy, gs, gs), glyphCol);
        }
        else if (hasApp && !string.IsNullOrEmpty(app!.Name) && textEngine is not null)
        {
            string letter = app.Name.Substring(0, 1).ToUpperInvariant();
            if (_letterLayout is null || !string.Equals(_cachedLetter, letter, StringComparison.Ordinal))
            {
                _letterLayout = textEngine.CreateLayout(letter, s_letterPara, markSize);
                _cachedLetter = letter;
            }
            _letterLayout.Paint(
                dc,
                new Point(
                    markRect.X + (markSize - _letterLayout.Width) * 0.5f,
                    markRect.Y + (markSize - _letterLayout.Height) * 0.5f),
                new Paint(ArcSpecialAiParts.ScaleAlpha(tokens.Accent, alpha)));
        }

        // Top-right hover arrow (ArrowUpRight) glides in (-4px -> 0px) and fades in (0 -> 1)
        float arrowSpace = 0f;
        if (hoverT > 0.02f)
        {
            const float arrowSize = 14f;
            arrowSpace = 20f;
            float slide = (1f - hoverT) * 4f;
            float ax = innerX + innerW - arrowSize - slide;
            float ay = innerY + riseY + (markSize - arrowSize) * 0.5f + slide * 0.5f;
            icons.Draw(
                dc,
                ArcIcons.ArrowUpRight,
                new Rect(ax, ay, arrowSize, arrowSize),
                ArcSpecialAiParts.ScaleAlpha(tokens.TextSecondary, hoverT * alpha));
        }

        // App name beside mark
        if (hasApp && !string.IsNullOrWhiteSpace(app!.Name) && textEngine is not null)
        {
            float appX = innerX + markSize + 8f;
            float appRoom = MathF.Max(1f, innerW - markSize - 8f - arrowSpace);
            if (_appLayout is null || !string.Equals(_cachedAppName, app.Name, StringComparison.Ordinal) || MathF.Abs(_cachedAppRoom - appRoom) >= 0.5f)
            {
                _appLayout = textEngine.CreateLayout(app.Name, s_appPara, appRoom);
                _cachedAppName = app.Name;
                _cachedAppRoom = appRoom;
            }
            _appLayout.Paint(dc, new Point(appX, markRect.Y + (markSize - _appLayout.Height) * 0.5f),
                new Paint(ArcSpecialAiParts.ScaleAlpha(tokens.TextMuted, alpha)));
        }

        if (textEngine is null) return;

        // 2. Title (14/20 medium, single-line ellipsis, 10px under mark)
        float titleY = innerY + markSize + StarterPromptsToken.TitleMarginTop + riseY;
        string titleText = prompt.Title ?? string.Empty;
        if (_titleLayout is null || !string.Equals(_cachedTitle, titleText, StringComparison.Ordinal) || MathF.Abs(_cachedTitleW - innerW) >= 0.5f)
        {
            _titleLayout = textEngine.CreateLayout(titleText, s_titlePara, innerW);
            _cachedTitle = titleText;
            _cachedTitleW = innerW;
        }
        _titleLayout.Paint(dc, new Point(innerX, titleY), new Paint(ArcSpecialAiParts.ScaleAlpha(tokens.Foreground, alpha)));

        // 3. Description (13/18 muted, single-line ellipsis)
        string desc = !string.IsNullOrEmpty(prompt.Description) ? prompt.Description! : prompt.Prompt;
        if (!string.IsNullOrEmpty(desc))
        {
            float descY = titleY + StarterPromptsToken.TitleLineHeight + 2f;
            if (_descLayout is null || !string.Equals(_cachedDesc, desc, StringComparison.Ordinal) || MathF.Abs(_cachedDescW - innerW) >= 0.5f)
            {
                _descLayout = textEngine.CreateLayout(desc, s_descPara, innerW);
                _cachedDesc = desc;
                _cachedDescW = innerW;
            }
            _descLayout.Paint(dc, new Point(innerX, descY), new Paint(ArcSpecialAiParts.ScaleAlpha(tokens.TextMuted, alpha)));
        }
    }

    public int Index { get; init; }
    public StarterPrompt? Selected { get; set; }
    internal static readonly string[] ConversationFonts = ["Geist", "Inter", "system-ui", "sans-serif"];
    private static readonly ParagraphStyle s_meta = ConversationStyle(12, FontWeight.Normal);
    private static readonly ParagraphStyle s_head = ConversationStyle(13, FontWeight.Medium);
    private static readonly ParagraphStyle s_detail = ConversationStyle(13, FontWeight.Normal);
    private StarterPrompt? _cachedPrompt;
    private TextLayout? _categoryLayout;

    private static ParagraphStyle ConversationStyle(float size, FontWeight weight) => new()
    {
        TextStyle = new TextStyle { FontFamilies = ConversationFonts, FontSize = size, FontWeight = weight, Color = Color.Black },
        MaxLines = 1,
        Ellipsis = ParagraphStyle.HorizontalEllipsis,
    };

    private void PaintConversationCard(DrawingContext dc, TextEngine engine, StarterPromptsIconCache icons,
        StarterPrompt prompt, float width, ArcDesignTokens tokens, float opacity, float rise)
    {
        float room = MathF.Max(1, width - 34);
        var app = prompt.ResolveApp();
        if (engine != _cachedEngine || _cachedPrompt != prompt || MathF.Abs(_cachedTitleW - room) >= .5f)
        {
            _cachedEngine = engine;
            _cachedPrompt = prompt;
            _cachedTitleW = room;
            string category = prompt.Category.Length == 0 ? string.Empty : char.ToUpperInvariant(prompt.Category[0]) + prompt.Category[1..];
            _categoryLayout = engine.CreateLayout(category, s_meta, room);
            _titleLayout = engine.CreateLayout(prompt.Title, s_head, room);
            _descLayout = engine.CreateLayout(prompt.Description ?? prompt.Prompt, s_detail, room);
            _appLayout = app is null ? null : engine.CreateLayout(app.Name, s_meta, MathF.Max(1, room - 108));
        }

        Color ink = prompt.Category switch
        {
            "write" => new Color(.16f, .54f, 1),
            "code" => new Color(.6f, .29f, .95f),
            "analyze" => new Color(1, .55f, 0),
            _ => new Color(0, .7f, .58f),
        };
        if (opacity < 1f) dc.PushLayer(new LayerOptions(opacity));
        icons.Draw(dc, StarterPromptsPresets.FallbackCategoryIcon(prompt.Category), new Rect(17, 16 + rise, 14, 14), ink);
        PaintText(_categoryLayout!, 37, 23, tokens.TextMuted);
        if (_appLayout is not null && app is not null)
        {
            float x = width - 17 - _appLayout.Width;
            if (app.Mark is not null) icons.Draw(dc, app.Mark, new Rect(x - 20, 16 + rise, 14, 14), tokens.Foreground);
            PaintText(_appLayout, x, 23, tokens.TextMuted);
        }
        PaintText(_titleLayout!, 17, 51, tokens.Foreground);
        PaintText(_descLayout!, 17, 73, tokens.TextMuted);
        if (opacity < 1f) dc.PopLayer();

        void PaintText(TextLayout text, float x, float y, Color color)
            => text.Paint(dc, new Point(x, y + rise - text.Height / 2), new Paint(color));
    }

    private void PaintSkeleton(DrawingContext dc, float x, float y, float w, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        float breath = level == ArcMotionLevel.Full
            ? 0.75f + 0.25f * MathF.Cos((float)(_skeletonPhase * Math.PI * 2.0))
            : 0.85f;
        Color bar = ArcSpecialAiParts.ScaleAlpha(tokens.SurfaceMuted, breath);
        if (Conversation)
        {
            dc.FillRoundRect(new RoundRect(new Rect(17, 19, 64, 8), 4), bar);
            dc.FillRoundRect(new RoundRect(new Rect(17, 46, w * (.67f - .07f * (Index % 4)), 10), 5), bar);
            dc.FillRoundRect(new RoundRect(new Rect(17, 68, w * (.81f - .05f * (Index % 4)), 10), 5), bar);
            return;
        }

        float markSize = StarterPromptsToken.MarkSize;
        dc.FillRoundRect(new RoundRect(new Rect(x, y, markSize, markSize), StarterPromptsToken.MarkCornerRadius), bar);

        float titleY = y + markSize + StarterPromptsToken.TitleMarginTop + (StarterPromptsToken.TitleLineHeight - StarterPromptsToken.SkeletonTitleHeight) * 0.5f;
        dc.FillRoundRect(
            new RoundRect(new Rect(x, titleY, w * 0.60f, StarterPromptsToken.SkeletonTitleHeight), StarterPromptsToken.SkeletonCornerRadius),
            bar);

        float descY = y + markSize + StarterPromptsToken.TitleMarginTop + StarterPromptsToken.TitleLineHeight + 2f
            + (StarterPromptsToken.CardDescriptionLineHeight - StarterPromptsToken.SkeletonLineHeight) * 0.5f;
        dc.FillRoundRect(
            new RoundRect(new Rect(x, descY, w * 0.80f, StarterPromptsToken.SkeletonLineHeight), StarterPromptsToken.SkeletonCornerRadius),
            bar);
    }
}

/// <summary>
/// Retained zero-DOM-rebuild composer footer status renderer: crossfades cleanly between
/// Idle (blank), Sending (rotating 12px arc spinner + "Sending"), Sent (check + "Sent" / "Sent (simulated)"),
/// Stopped (square + "Stopped"), and Failed (circle-alert + error message).
/// </summary>
internal sealed class StarterPromptsStatusEngine
{
    public bool Conversation { get; set; }
    private StarterPromptsSendStatus _status = StarterPromptsSendStatus.Idle;
    private string _text = string.Empty;
    private double _fade = 1.0;
    private double _spinAngle;

    public StarterPromptsSendStatus Status => _status;
    public string Text => _text;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level) =>
        (_status == StarterPromptsSendStatus.Sending && level == ArcMotionLevel.Full)
        || (_fade < 0.995 && level == ArcMotionLevel.Full);

    public void SetStatus(StarterPromptsSendStatus status, string text, ArcMotionLevel level)
    {
        bool changed = _status != status || !string.Equals(_text, text, StringComparison.Ordinal);
        _status = status;
        _text = text ?? string.Empty;
        if (changed)
        {
            _fade = level == ArcMotionLevel.Full ? 0.0 : 1.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        double clamped = Math.Min(Math.Max(0.0, dt), 0.05);

        if (_status == StarterPromptsSendStatus.Sending)
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + clamped * Math.PI * 2.4) % (Math.PI * 2.0);
                changed = true;
            }
        }

        if (_fade < 1.0)
        {
            if (level != ArcMotionLevel.Full)
            {
                _fade = 1.0;
                changed = true;
            }
            else
            {
                _fade = Math.Min(1.0, _fade + clamped / StarterPromptsToken.StatusFadeSeconds);
                changed = true;
            }
        }

        return changed;
    }

    public void Paint(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        TextEngine? textEngine,
        StarterPromptsIconCache icons)
    {
        PaintCount++;
        if (_status == StarterPromptsSendStatus.Idle || string.IsNullOrEmpty(_text) || bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        float alpha = (float)StarterPromptsToken.EaseEnter(_fade);
        float cy = bounds.Height * 0.5f;
        bool spinnerOnButton = Conversation && _status == StarterPromptsSendStatus.Sending;
        float glyphSize = StarterPromptsToken.StatusGlyphSize;
        float x = 0f;

        if (!spinnerOnButton && _status == StarterPromptsSendStatus.Sending)
        {
            // Rotating 12px arc spinner
            float r = 5.5f;
            float cx = x + glyphSize * 0.5f;
            Color trackCol = ArcSpecialAiParts.WithAlpha(tokens.Border, 0.7f * alpha);
            Color arcCol = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha);
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, trackCol, new Stroke(1.5f));

            const int segs = 10;
            float start = (float)_spinAngle;
            float sweep = MathF.PI * 1.15f;
            var stroke = new Stroke(1.6f);
            for (int i = 0; i < segs; i++)
            {
                float a0 = start + sweep * (i / (float)segs);
                float a1 = start + sweep * ((i + 1) / (float)segs);
                dc.DrawLine(
                    new Point(cx + MathF.Cos(a0) * r, cy + MathF.Sin(a0) * r),
                    new Point(cx + MathF.Cos(a1) * r, cy + MathF.Sin(a1) * r),
                    arcCol,
                    stroke);
            }
        }
        else if (!spinnerOnButton)
        {
            SvgDocument glyph = _status switch
            {
                StarterPromptsSendStatus.Sent => ArcIcons.Check,
                StarterPromptsSendStatus.Stopped => ArcIcons.Square,
                StarterPromptsSendStatus.Failed => ArcIcons.CircleAlert,
                _ => ArcIcons.Check,
            };
            Color glyphColor = _status switch
            {
                StarterPromptsSendStatus.Sent => ArcSpecialAiParts.WithAlpha(tokens.Success, alpha),
                StarterPromptsSendStatus.Failed => ArcSpecialAiParts.WithAlpha(tokens.Danger, alpha),
                _ => ArcSpecialAiParts.WithAlpha(tokens.TextMuted, alpha),
            };
            icons.Draw(dc, glyph, new Rect(x, cy - glyphSize * 0.5f, glyphSize, glyphSize), glyphColor);
        }

        if (textEngine is null) return;
        float textX = spinnerOnButton ? 0 : glyphSize + 6f;
        float room = MathF.Max(1f, bounds.Width - textX);
        Color textColor = _status == StarterPromptsSendStatus.Failed
            ? ArcSpecialAiParts.WithAlpha(tokens.Danger, alpha)
            : ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, alpha);

        var style = new TextStyle
        {
            FontFamilies = Conversation ? StarterPromptsCardEngine.ConversationFonts : StarterPromptsToken.UiFonts,
            FontSize = StarterPromptsToken.StatusFontSize,
            FontWeight = FontWeight.Normal,
            Color = textColor,
        };
        var layout = textEngine.CreateLayout(
            _text,
            new ParagraphStyle { TextStyle = style, MaxLines = 1, WhiteSpace = WhiteSpace.NoWrap },
            room);
        layout.Paint(dc, new Point(textX, cy - layout.Height * 0.5f));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild round send button renderer: smoothly crossfades between the
/// <c>ArrowUp</c> send glyph and the rounded <c>10×10</c> Stop square over 160ms.
/// </summary>
internal sealed class StarterPromptsSendEngine
{
    public bool Conversation { get; set; }
    private bool _isSending;
    private bool _isEnabled;
    private bool _hovered;
    private float _angle;
    private double _morph; // 0 = ArrowUp, 1 = Stop square

    public double MorphProgress => _morph;
    public int PaintCount { get; private set; }

    public bool IsAnimating(ArcMotionLevel level)
    {
        double target = _isSending ? 1.0 : 0.0;
        return level == ArcMotionLevel.Full && ((Conversation && _isSending) || Math.Abs(_morph - target) > 0.005);
    }

    public void SetState(bool isSending, bool isEnabled, bool hovered, ArcMotionLevel level)
    {
        _isSending = isSending;
        _isEnabled = isEnabled;
        _hovered = hovered;
        if (level != ArcMotionLevel.Full)
        {
            _morph = isSending ? 1.0 : 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        double target = _isSending ? 1.0 : 0.0;
        bool rotating = Conversation && _isSending && level == ArcMotionLevel.Full;
        if (rotating) _angle += (float)(Math.Tau * dt);
        if (Math.Abs(_morph - target) <= 0.005)
        {
            if (_morph != target)
            {
                _morph = target;
                return true;
            }
            return rotating;
        }

        if (level != ArcMotionLevel.Full)
        {
            _morph = target;
            return true;
        }

        double step = Math.Min(Math.Max(0.0, dt), 0.05) / StarterPromptsToken.SendMorphSeconds;
        _morph = target > _morph ? Math.Min(1.0, _morph + step) : Math.Max(0.0, _morph - step);
        return true;
    }

    public void Paint(DrawingContext dc, Rect bounds, ArcDesignTokens tokens, StarterPromptsIconCache icons)
    {
        PaintCount++;
        if (bounds.Width <= 1f || bounds.Height <= 1f) return;

        float size = MathF.Min(bounds.Width, bounds.Height);
        float radius = Conversation ? 12 : size * 0.5f;
        var pill = new Rect((bounds.Width - size) * 0.5f, (bounds.Height - size) * 0.5f, size, size);

        Color bg = !_isEnabled
            ? tokens.SurfaceMuted
            : _hovered
                ? tokens.AccentStrong
                : tokens.Accent;
        Color fg = !_isEnabled ? tokens.TextMuted : tokens.AccentForeground;

        if (Conversation)
        {
            bg = ArcSpecialAiParts.ScaleAlpha(tokens.Foreground, !_isEnabled ? .52f : _hovered ? .9f : 1);
            fg = tokens.Background;
        }
        dc.FillRoundRect(new RoundRect(pill, radius), bg);

        float m = (float)StarterPromptsToken.EaseStandard(_morph);
        float arrowA = 1f - m;
        float cx = pill.X + size * 0.5f;
        float cy = pill.Y + size * 0.5f;

        if (arrowA > 0.02f)
        {
            float gs = StarterPromptsToken.SendGlyphSize * (0.85f + 0.15f * arrowA);
            icons.Draw(
                dc,
                ArcIcons.ArrowUp,
                new Rect(cx - gs * 0.5f, cy - gs * 0.5f, gs, gs),
                ArcSpecialAiParts.WithAlpha(fg, arrowA));
        }

        if (m > 0.02f)
        {
            if (Conversation)
            {
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, 6, ArcSpecialAiParts.ScaleAlpha(fg, m * .25f), new Stroke(1.6f));
                for (int i = 0; i < 10; i++)
                {
                    float angle = _angle + i * .22f;
                    dc.DrawLine(new Point(cx + 6 * MathF.Cos(angle), cy + 6 * MathF.Sin(angle)),
                        new Point(cx + 6 * MathF.Cos(angle + .22f), cy + 6 * MathF.Sin(angle + .22f)),
                        ArcSpecialAiParts.ScaleAlpha(fg, m), new Stroke(1.6f));
                }
            }
            float sq = (Conversation ? 5f : 10f) * (0.80f + 0.20f * m);
            dc.FillRoundRect(
                new RoundRect(new Rect(cx - sq * 0.5f, cy - sq * 0.5f, sq, sq), 2.5f),
                ArcSpecialAiParts.WithAlpha(fg, m));
        }
    }
}
