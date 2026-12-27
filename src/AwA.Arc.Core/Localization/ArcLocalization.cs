using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using AwAUI.Localization;
using AwAUI.Localization.Json;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Bridge between AwA.Arc components and the <see cref="AwAUI.Localization"/> runtime.
/// <para>
/// Localized Arc UI packages embed their own <c>en</c>, <c>zh-Hans</c>, and <c>ru</c> catalogs (<c>AwA.Arc.Localization.{culture}.json</c>).
/// Register the packages a host uses with <see cref="AddArcLocalization(LocalizationManager, Assembly[])"/> so unused
/// package catalogs are never loaded or embedded in a single core payload.
/// </para>
/// </summary>
public static class ArcLocalization
{
    /// <summary>Manifest resource name pattern of each Arc package's built-in catalogs.</summary>
    public const string ResourcePattern = "AwA.Arc.Localization.{culture}.json";

    private static readonly ConditionalWeakTable<LocalizationManager, ManagerState> s_states = new();
    private static readonly ConcurrentDictionary<string, CultureInfo> s_cultures = new(StringComparer.OrdinalIgnoreCase);

    private sealed class ManagerState
    {
        public readonly object Gate = new();
        public readonly HashSet<Assembly> Assemblies = new();
        public readonly Dictionary<(Type Type, string Culture), object> Cache = new();
        public int CacheVersion = -1;
        public int SourcesVersion = -1;
        public bool HasSources;
        public bool InvariantFallbackAdded;
    }

    /// <summary>
    /// Gets or creates a <see cref="CultureInfo"/> for <paramref name="name"/>. Under
    /// <c>InvariantGlobalization=true</c> (for example NetWasm), named cultures cannot be created by .NET;
    /// this helper returns a lightweight named culture with a fallback parent chain so catalog lookup still works.
    /// </summary>
    public static CultureInfo GetCulture(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return CultureInfo.InvariantCulture;
        string normalized = LocalizationSource.NormalizeCultureName(name);
        try
        {
            return CultureInfo.GetCultureInfo(normalized);
        }
        catch (CultureNotFoundException)
        {
        }
        catch (ArgumentException)
        {
        }
        return s_cultures.GetOrAdd(normalized, static n => CreateInvariantNamedCulture(n));
    }

    private static CultureInfo CreateInvariantNamedCulture(string name)
    {
        // Under invariant globalization AwAUI.Localization cannot construct CultureInfo instances for named
        // cultures. Keep the requested name so host-provided catalogs (ja, fr, ...) still match, and build a
        // fallback hierarchy (zh-CN -> zh-Hans -> zh -> en, zh-TW -> zh-Hant -> zh -> en, ja-JP -> ja -> en).
        string canonical = CanonicalizeInvariantCultureName(name);
        if (string.Equals(canonical, "en", StringComparison.OrdinalIgnoreCase))
        {
            return new NamedCulture(canonical, CultureInfo.InvariantCulture);
        }
        (string? parentName, bool implicitFallback) = InvariantParentInfo(canonical);
        CultureInfo parent = parentName is null ? CultureInfo.InvariantCulture : GetCulture(parentName);
        return new NamedCulture(canonical, parent, parentIsImplicitFallback: implicitFallback);
    }

    private static string CanonicalizeInvariantCultureName(string name)
    {
        if (string.Equals(name, "zh-Hans", StringComparison.OrdinalIgnoreCase)) return "zh-Hans";
        if (string.Equals(name, "zh-Hant", StringComparison.OrdinalIgnoreCase)) return "zh-Hant";
        return name;
    }

    private static (string? ParentName, bool ParentIsImplicitFallback) InvariantParentInfo(string name)
    {
        if (name.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
        {
            if (string.Equals(name, "zh", StringComparison.OrdinalIgnoreCase)) return ("en", true);
            bool traditional = name.IndexOf("-Hant", StringComparison.OrdinalIgnoreCase) >= 0
                || HasSubtag(name, "TW", StringComparison.OrdinalIgnoreCase)
                || HasSubtag(name, "HK", StringComparison.OrdinalIgnoreCase)
                || HasSubtag(name, "MO", StringComparison.OrdinalIgnoreCase);
            if (traditional)
            {
                return (string.Equals(name, "zh-Hant", StringComparison.OrdinalIgnoreCase) ? "zh" : "zh-Hant", false);
            }
            return (string.Equals(name, "zh-Hans", StringComparison.OrdinalIgnoreCase) ? "zh" : "zh-Hans", false);
        }
        int dash = name.LastIndexOf('-');
        if (dash > 0) return (name.Substring(0, dash), false);
        return ("en", true);
    }

    private static bool HasSubtag(string name, string subtag, StringComparison comparison)
    {
        int start = 0;
        while (start <= name.Length)
        {
            int next = name.IndexOf('-', start);
            ReadOnlySpan<char> part = next < 0 ? name.AsSpan(start) : name.AsSpan(start, next - start);
            if (part.Equals(subtag.AsSpan(), comparison)) return true;
            if (next < 0) break;
            start = next + 1;
        }
        return false;
    }

    private sealed class NamedCulture : CultureInfo
    {
        private readonly string _name;
        private readonly CultureInfo _parent;

        public NamedCulture(string name, CultureInfo parent, bool parentIsImplicitFallback = false)
            : base(string.Empty, useUserOverride: false)
        {
            _name = name;
            _parent = parent;
            ParentIsImplicitFallback = parentIsImplicitFallback;
        }

        public override string Name => _name;

        public override CultureInfo Parent => _parent;

        internal bool ParentIsImplicitFallback { get; }

        public override string ToString() => _name;
    }

    /// <summary>Switches culture using <see cref="GetCulture"/>, safe under <c>InvariantGlobalization=true</c>.</summary>
    public static void SetArcCulture(this LocalizationManager manager, string? cultureName)
    {
        ArgumentNullException.ThrowIfNull(manager);
        manager.SetCulture(GetCulture(cultureName));
    }

    /// <summary>Creates a manager with the given culture/fallback culture, optionally pre-registering Arc catalogs.</summary>
    public static LocalizationManager CreateManager(
        CultureInfo? culture = null,
        CultureInfo? fallbackCulture = null,
        params Assembly[] assemblies)
    {
        var manager = new LocalizationManager(culture, fallbackCulture);
        if (assemblies is { Length: > 0 })
        {
            manager.AddArcLocalization(assemblies);
        }
        return manager;
    }

    /// <summary>
    /// Registers Arc package catalogs on <paramref name="manager"/> for the given assemblies. Register the packages a
    /// host uses (for example <c>typeof(WalletStack).Assembly</c>); registration is idempotent per manager/assembly.
    /// </summary>
    public static LocalizationManager AddArcLocalization(this LocalizationManager manager, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(manager);
        EnsureInvariantFallback(manager);
        if (assemblies is not null)
        {
            for (int i = 0; i < assemblies.Length; i++)
            {
                EnsureCatalogs(manager, assemblies[i] ?? throw new ArgumentNullException(nameof(assemblies)));
            }
        }
        return manager;
    }

    private static void EnsureInvariantFallback(LocalizationManager manager)
    {
        var state = s_states.GetValue(manager, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (state.InvariantFallbackAdded) return;
            state.InvariantFallbackAdded = true;
        }
        manager.AddSource(new InvariantFallbackSource(manager));
    }

    /// <summary>
    /// Restores culture-parent fallback for <see cref="NamedCulture"/> under invariant globalization: the upstream
    /// manager rebuilds fallback chains through <c>CultureInfo.GetCultureInfo</c>, which only resolves invariant
    /// culture in that mode. This bridge loads parent cultures directly from the manager's other sources, preserving
    /// source priority, the manager's configured fallback culture, and hot-reload invalidation.
    /// </summary>
    private sealed class InvariantFallbackSource : LocalizationSource
    {
        private readonly LocalizationManager _manager;
        private readonly object _gate = new();
        private readonly List<LocalizationSource> _watched = new();
        private bool _disposed;

        public InvariantFallbackSource(LocalizationManager manager)
        {
            _manager = manager;
            Name = "arc:invariant-fallback";
        }

        public override IReadOnlyList<string> GetAvailableCultures() => Array.Empty<string>();

        public override LocalizationCatalog? Load(CultureInfo culture)
        {
            if (culture is not NamedCulture named)
            {
                return null;
            }
            SyncWatchers();

            var parents = new List<CultureInfo>();
            CultureInfo? parent = named.Parent;
            bool implicitFallback = named.ParentIsImplicitFallback;
            while (parent is not null && parent.Name.Length > 0)
            {
                if (implicitFallback) break;
                parents.Add(parent);
                if (parent is NamedCulture nc)
                {
                    implicitFallback = nc.ParentIsImplicitFallback;
                    parent = nc.Parent;
                }
                else
                {
                    parent = null;
                }
            }

            CultureInfo fallback = _manager.FallbackCulture;
            if (fallback.Name.Length == 0) fallback = GetCulture("en");
            bool duplicateFallback = string.Equals(fallback.Name, culture.Name, StringComparison.OrdinalIgnoreCase);
            for (int i = 0; i < parents.Count && !duplicateFallback; i++)
            {
                if (string.Equals(parents[i].Name, fallback.Name, StringComparison.OrdinalIgnoreCase)) duplicateFallback = true;
            }
            if (!duplicateFallback) parents.Add(fallback);

            if (parents.Count == 0) return null;
            var sources = _manager.Sources;
            int selfIndex = -1;
            for (int i = 0; i < sources.Count; i++)
            {
                if (ReferenceEquals(sources[i], this)) { selfIndex = i; break; }
            }

            var merged = new LocalizationCatalog(culture);
            for (int p = parents.Count - 1; p >= 0; p--)
            {
                CultureInfo parentCulture = parents[p];
                var layer = new LocalizationCatalog(parentCulture);
                for (int i = 0; i < sources.Count; i++)
                {
                    if (ReferenceEquals(sources[i], this)) continue;
                    LocalizationCatalog? catalog = sources[i].Load(parentCulture);
                    if (catalog is { Count: > 0 }) layer.Merge(catalog);
                }
                if (layer.Count > 0) merged.Merge(layer);
            }

            // Sources registered before this bridge have already contributed direct current-culture entries;
            // remove matching fallback keys so the direct entries are not shadowed.
            for (int i = 0; i < selfIndex; i++)
            {
                LocalizationCatalog? direct = sources[i].Load(culture);
                if (direct is { Count: > 0 })
                {
                    foreach (string key in direct.Keys) merged.Remove(key);
                }
            }
            return merged.Count > 0 ? merged : null;
        }

        private void SyncWatchers()
        {
            var sources = _manager.Sources;
            lock (_gate)
            {
                if (_disposed) return;
                for (int i = 0; i < sources.Count; i++)
                {
                    LocalizationSource source = sources[i];
                    if (ReferenceEquals(source, this)) continue;
                    bool seen = false;
                    for (int w = 0; w < _watched.Count; w++)
                    {
                        if (ReferenceEquals(_watched[w], source)) { seen = true; break; }
                    }
                    if (!seen)
                    {
                        source.Changed += OnOtherSourceChanged;
                        _watched.Add(source);
                    }
                }
                for (int w = _watched.Count - 1; w >= 0; w--)
                {
                    bool present = false;
                    for (int i = 0; i < sources.Count; i++)
                    {
                        if (ReferenceEquals(sources[i], _watched[w])) { present = true; break; }
                    }
                    if (!present)
                    {
                        _watched[w].Changed -= OnOtherSourceChanged;
                        _watched.RemoveAt(w);
                    }
                }
            }
        }

        private void OnOtherSourceChanged() => RaiseChanged();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                lock (_gate)
                {
                    if (!_disposed)
                    {
                        _disposed = true;
                        for (int i = 0; i < _watched.Count; i++) _watched[i].Changed -= OnOtherSourceChanged;
                        _watched.Clear();
                    }
                }
            }
            base.Dispose(disposing);
        }
    }

    private static readonly LocalizationManager s_untouchedManager =
        new(CultureInfo.InvariantCulture, CultureInfo.InvariantCulture);

    /// <summary>
    /// Resolves the localization manager that applies to <paramref name="component"/>. When there is no
    /// <see cref="LocalizationProvider"/> and <see cref="LocalizationManager.Default"/> has not been configured,
    /// labels keep their built-in English defaults (backward-compatible behavior).
    /// </summary>
    public static LocalizationManager ResolveManager(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        var manager = component.UseLocalization();
        if (ReferenceEquals(manager, LocalizationManager.Default)
            && !HasSources(manager)
            && string.Equals(manager.Culture.Name, CultureInfo.CurrentUICulture.Name, StringComparison.OrdinalIgnoreCase))
        {
            return s_untouchedManager;
        }
        return manager;
    }

    private static bool HasSources(LocalizationManager manager)
    {
        int version = manager.Version.Value;
        var state = s_states.GetValue(manager, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (state.SourcesVersion != version)
            {
                state.HasSources = manager.Sources.Count > 0;
                state.SourcesVersion = version;
            }
            return state.HasSources;
        }
    }

    /// <summary>
    /// Returns a cached labels instance for <typeparamref name="T"/> keyed by manager, culture name and data version,
    /// and tracks the current culture/version so callers inside <c>Build()</c> rebuild reactively.
    /// <para>
    /// The returned instance is shared by every caller using the same manager, culture and data version. Callers must
    /// treat it as read-only and must not mutate its properties; use <c>XxxLabels.FromLocalization</c> when an
    /// independent mutable copy is required.
    /// </para>
    /// </summary>
    public static T GetLabels<T>(LocalizationManager localization, Func<LocalizationManager, T> factory)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(factory);

        CultureInfo culture = localization.Culture;
        int version = localization.Version.Value;
        var state = s_states.GetValue(localization, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (state.CacheVersion != version)
            {
                state.Cache.Clear();
                state.CacheVersion = version;
            }
            var key = (typeof(T), culture.Name);
            if (state.Cache.TryGetValue(key, out object? cached))
            {
                return (T)cached;
            }
            T value = factory(localization);
            state.Cache[key] = value;
            return value;
        }
    }

    private static void EnsureCatalogs(LocalizationManager manager, Assembly assembly)
    {
        var state = s_states.GetValue(manager, static _ => new ManagerState());
        lock (state.Gate)
        {
            if (!state.Assemblies.Add(assembly)) return;
        }
        if (!HasCatalogResource(assembly)) return;
        var source = JsonLocalizationSource.FromEmbeddedResources(assembly, ResourcePattern);
        source.Name = "arc:" + assembly.GetName().Name;
        manager.AddSource(source);
    }

    private static bool HasCatalogResource(Assembly assembly)
    {
        if (assembly.IsDynamic) return false;
        string[] names = assembly.GetManifestResourceNames();
        for (int i = 0; i < names.Length; i++)
        {
            if (names[i].StartsWith("AwA.Arc.Localization.", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Translates <paramref name="key"/> using the manager that applies to <paramref name="component"/>.</summary>
    public static string Text(Component component, string key, string englishDefault, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args));

    /// <summary>Translates <paramref name="key"/> with named arguments.</summary>
    public static string Text(Component component, string key, string englishDefault, IReadOnlyDictionary<string, object?> namedArgs) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(null, namedArgs));

    /// <summary>Translates <paramref name="key"/> using a manager (used by <c>*Labels</c> factories).</summary>
    public static string Text(LocalizationManager manager, string key, string englishDefault, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args));
    }

    /// <summary>Translates <paramref name="key"/> with named arguments using a manager.</summary>
    public static string Text(LocalizationManager manager, string key, string englishDefault, IReadOnlyDictionary<string, object?> namedArgs)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(null, namedArgs));
    }

    /// <summary>Plural translation (integral count).</summary>
    public static string Plural(Component component, string key, string englishDefault, long count, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args, null, count));

    /// <summary>Plural translation (fractional count).</summary>
    public static string Plural(Component component, string key, string englishDefault, double count, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args, null, count));

    /// <summary>Plural translation (decimal count preserving visible decimals).</summary>
    public static string Plural(Component component, string key, string englishDefault, decimal count, params object?[] args) =>
        ResolveManager(component).Format(key, englishDefault, new LocalizationArguments(args, null, count));

    /// <summary>Plural translation using a manager.</summary>
    public static string Plural(LocalizationManager manager, string key, string englishDefault, long count, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args, null, count));
    }

    /// <summary>Plural translation using a manager (fractional count).</summary>
    public static string Plural(LocalizationManager manager, string key, string englishDefault, double count, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args, null, count));
    }

    /// <summary>Plural translation using a manager (decimal count).</summary>
    public static string Plural(LocalizationManager manager, string key, string englishDefault, decimal count, params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(manager);
        return manager.Format(key, englishDefault, new LocalizationArguments(args, null, count));
    }
}
