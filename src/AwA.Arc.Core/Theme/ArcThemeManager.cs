using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Runtime theme manager for AwA.Arc. Applies computed <see cref="ArcDesignTokens"/> onto attached
/// <see cref="UIRoot"/> or <see cref="Element"/> targets via CSS custom properties and <c>data-arc-*</c> attributes,
/// and exposes reactive <see cref="Current"/> and <see cref="Tokens"/> for custom-drawn controls (charts, canvas).
/// </summary>
public static class ArcThemeManager
{
    private static readonly State<ArcThemeState> s_state = new(ArcThemeState.Default);
    private static readonly State<ArcMotionLevel> s_motionLevel = new(ArcThemeState.Default.MotionLevel);
    private static readonly State<ArcAppearance> s_appearance = new(ArcThemeState.Default.Appearance);
    private static readonly State<ArcContrastMode> s_contrastMode = new(ArcThemeState.Default.ContrastMode);
    private static readonly State<ArcTextDirection> s_direction = new(ArcThemeState.Default.Direction);
    private static readonly State<ArcDesignTokens> s_tokens = new(ArcThemeState.Default.ResolveTokens());
    private static readonly List<WeakReference<Element>> s_attached = new();
    private static readonly object s_gate = new();
    private static readonly List<Action> s_styleRegistrars = new();
    private static bool s_stylesRegistered;

    /// <summary>Current reactive theme state. Reading inside a component <c>Build()</c> subscribes to theme changes.</summary>
    public static ArcThemeState Current => s_state.Value;

    /// <summary>Current theme state without registering a reactive dependency.</summary>
    public static ArcThemeState Peek() => s_state.Peek();

    /// <summary>Current reactive motion level. Only notifies subscribers when <see cref="ArcThemeState.MotionLevel"/> changes.</summary>
    public static ArcMotionLevel MotionLevel => s_motionLevel.Value;

    /// <summary>Current reactive appearance (Light/Dark). Only notifies subscribers when <see cref="ArcThemeState.Appearance"/> changes.</summary>
    public static ArcAppearance Appearance => s_appearance.Value;

    /// <summary>Current reactive contrast mode (Standard/High). Only notifies subscribers when <see cref="ArcThemeState.ContrastMode"/> changes.</summary>
    public static ArcContrastMode ContrastMode => s_contrastMode.Value;

    /// <summary>Current reactive text direction override (Auto/Ltr/Rtl). Only notifies subscribers when <see cref="ArcThemeState.Direction"/> changes.</summary>
    public static ArcTextDirection Direction => s_direction.Value;

    /// <summary>Current computed tokens (memoized; only notifies subscribers when resolved tokens change).</summary>
    public static ArcDesignTokens Tokens => s_tokens.Value;

    /// <summary>Current computed tokens without registering a reactive dependency.</summary>
    public static ArcDesignTokens PeekTokens() => s_tokens.Peek();

    /// <summary>Raised whenever <see cref="Apply(ArcThemeState)"/> changes the active theme.</summary>
    public static event Action<ArcThemeState>? Changed;

    /// <summary>Called by AwA.Arc packages to hook up generated Tailwind stylesheet registration.</summary>
    public static void SetStyleRegistrar(Action registrar) => AddStyleRegistrar(registrar);

    /// <summary>Adds an idempotent Tailwind stylesheet registrar invoked by <see cref="RegisterStyles"/> (or immediately if styles were already registered).</summary>
    public static void AddStyleRegistrar(Action registrar)
    {
        ArgumentNullException.ThrowIfNull(registrar);
        bool invokeNow = false;
        lock (s_gate)
        {
            if (!s_styleRegistrars.Contains(registrar))
            {
                s_styleRegistrars.Add(registrar);
                invokeNow = s_stylesRegistered;
            }
        }
        if (invokeNow)
        {
            registrar();
        }
    }

    /// <summary>Ensures all bundled Arc stylesheets from loaded packages are registered with AwAUI and declares Arc as the active <see cref="AppTheme"/>.</summary>
    public static void RegisterStyles()
    {
        AppTheme.Use(ArcTheme.ThemeName);
        Action[] snapshot;
        lock (s_gate)
        {
            s_stylesRegistered = true;
            if (s_styleRegistrars.Count == 0) return;
            snapshot = s_styleRegistrars.ToArray();
        }
        foreach (var registrar in snapshot)
        {
            registrar();
        }
    }

    /// <summary>Attaches a <see cref="UIRoot"/> so all future <see cref="Apply(Action{ArcThemeBuilder})"/> calls update it automatically.</summary>
    public static void Attach(UIRoot root)
    {
        ArgumentNullException.ThrowIfNull(root);
        Attach(root.RootElement);
    }

    /// <summary>Attaches an <see cref="Element"/> to receive Arc theme CSS variables and attributes.</summary>
    public static void Attach(Element element)
    {
        ArgumentNullException.ThrowIfNull(element);
        lock (s_gate)
        {
            PruneDeadLocked();
            foreach (var weak in s_attached)
            {
                if (weak.TryGetTarget(out var existing) && ReferenceEquals(existing, element))
                {
                    ApplyToElement(element, s_state.Peek());
                    return;
                }
            }
            s_attached.Add(new WeakReference<Element>(element));
        }
        ApplyToElement(element, s_state.Peek());
    }

    /// <summary>Updates the global Arc theme state using a fluent builder.</summary>
    public static ArcThemeState Apply(Action<ArcThemeBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new ArcThemeBuilder(s_state.Peek());
        configure(builder);
        return Apply(builder.Build());
    }

    /// <summary>Updates appearance and contrast mode from host OS media preferences in a single atomic theme update.</summary>
    public static ArcThemeState ApplySystemPreferences(bool prefersDark, bool prefersHighContrast = false)
        => Apply(t => t
            .Appearance(ArcDesignTokens.ResolveAppearanceForColorScheme(prefersDark))
            .Contrast(ArcDesignTokens.ResolveContrastForPreference(prefersHighContrast)));

    /// <summary>Replaces the global Arc theme state and pushes all CSS custom properties to attached roots.</summary>
    public static ArcThemeState Apply(ArcThemeState next)
    {
        ArgumentNullException.ThrowIfNull(next);
        var prev = s_state.Peek();
        if (ReferenceEquals(prev, next) || (prev.Equals(next) && DictEquals(prev.CssOverrides, next.CssOverrides)))
        {
            return prev;
        }

        s_state.Value = next;
        if (prev.MotionLevel != next.MotionLevel)
        {
            s_motionLevel.Value = next.MotionLevel;
        }
        if (prev.Appearance != next.Appearance)
        {
            s_appearance.Value = next.Appearance;
        }
        if (prev.ContrastMode != next.ContrastMode)
        {
            s_contrastMode.Value = next.ContrastMode;
        }
        if (prev.Direction != next.Direction)
        {
            s_direction.Value = next.Direction;
        }
        var nextTokens = next.ResolveTokens();
        if (!ReferenceEquals(s_tokens.Peek(), nextTokens) && !s_tokens.Peek().Equals(nextTokens))
        {
            s_tokens.Value = nextTokens;
        }

        List<Element> targets;
        lock (s_gate)
        {
            PruneDeadLocked();
            targets = new List<Element>(s_attached.Count);
            foreach (var weak in s_attached)
            {
                if (weak.TryGetTarget(out var el))
                {
                    targets.Add(el);
                }
            }
        }
        foreach (var el in targets)
        {
            ApplyToElement(el, next);
        }
        Changed?.Invoke(next);
        return next;
    }

    private static bool DictEquals(
        System.Collections.Immutable.ImmutableDictionary<string, string> a,
        System.Collections.Immutable.ImmutableDictionary<string, string> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.Count != b.Count) return false;
        foreach (var kv in a)
        {
            if (!b.TryGetValue(kv.Key, out var val) || !string.Equals(kv.Value, val, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Applies a theme state directly to a single root without changing the global state.</summary>
    public static void ApplyToRoot(UIRoot root, ArcThemeState state)
    {
        ArgumentNullException.ThrowIfNull(root);
        ApplyToElement(root.RootElement, state);
    }

    /// <summary>Applies a theme state directly to a single element (useful for scoped theme previews).</summary>
    public static void ApplyToElement(Element element, ArcThemeState state)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(state);

        bool isDark = state.Appearance == ArcAppearance.Dark;
        element.SetAttributeOverride("data-aw-theme", isDark ? "dark" : "light");
        element.SetAttributeOverride("data-arc-theme", isDark ? "dark" : "light");
        element.SetAttributeOverride("data-arc-density", state.Density == ArcDensity.Compact ? "compact" : "comfortable");
        element.SetAttributeOverride("data-arc-motion", state.MotionLevel switch
        {
            ArcMotionLevel.Off => "off",
            ArcMotionLevel.Reduced => "reduced",
            _ => "full"
        });
        element.SetAttributeOverride("data-arc-contrast", state.ContrastMode == ArcContrastMode.High ? "high" : null);
        element.SetAttributeOverride("dir", state.Direction switch
        {
            ArcTextDirection.Rtl => "rtl",
            ArcTextDirection.Ltr => "ltr",
            _ => null
        });

        var tokens = state.ResolveTokens();
        element.SetAttributeOverride("data-arc-accent", tokens.AccentPreset);

        var baseVars = tokens.GetBaseCssVariables();
        if (state.CssOverrides.Count == 0)
        {
            element.SetStyleOverrides(baseVars);
        }
        else
        {
            var combined = new KeyValuePair<string, string>[baseVars.Length + state.CssOverrides.Count];
            baseVars.CopyTo(combined);
            int idx = baseVars.Length;
            foreach (var kv in state.CssOverrides)
            {
                combined[idx++] = kv;
            }
            element.SetStyleOverrides(combined);
        }
    }

    private static void PruneDeadLocked()
    {
        for (int i = s_attached.Count - 1; i >= 0; i--)
        {
            if (!s_attached[i].TryGetTarget(out _))
            {
                s_attached.RemoveAt(i);
            }
        }
    }
}

/// <summary>Ergonomic static entry point mirroring TKCode.Arc's <c>ArcTheme</c> API.</summary>
public static class ArcTheme
{
    /// <summary>The <see cref="AppTheme"/> name declared when AwA.Arc styles are registered.</summary>
    public const string ThemeName = "arc";

    public static ArcThemeState Current => ArcThemeManager.Current;
    public static ArcDesignTokens Tokens => ArcThemeManager.Tokens;

    public static void Register() => ArcThemeManager.RegisterStyles();
    public static void Attach(UIRoot root) => ArcThemeManager.Attach(root);
    public static ArcThemeState Apply(Action<ArcThemeBuilder> configure) => ArcThemeManager.Apply(configure);
    public static ArcThemeState Apply(ArcThemeState state) => ArcThemeManager.Apply(state);

    public static void SetDark(UIRoot root, bool dark)
    {
        ArcThemeManager.Attach(root);
        ArcThemeManager.Apply(t => t.Dark(dark));
    }

    /// <summary>Attaches <paramref name="root"/> and toggles global high-contrast mode.</summary>
    public static void SetHighContrast(UIRoot root, bool highContrast)
    {
        ArcThemeManager.Attach(root);
        ArcThemeManager.Apply(t => t.HighContrast(highContrast));
    }

    /// <summary>Attaches <paramref name="root"/> and applies an explicit text direction override.</summary>
    public static void SetDirection(UIRoot root, ArcTextDirection direction)
    {
        ArcThemeManager.Attach(root);
        ArcThemeManager.Apply(t => t.Direction(direction));
    }
}
