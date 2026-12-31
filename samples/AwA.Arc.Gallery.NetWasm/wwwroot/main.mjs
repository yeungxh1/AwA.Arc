const VALID_BUNDLES = new Set(['core', 'ai', 'blocks', 'editor', 'markdown', 'studio', 'office']);
const BUNDLE_LABELS = {
    core: 'Core & Pro',
    ai: 'AI & Special',
    blocks: 'Blocks & Charts',
    editor: 'Code Editor · Diff · Formula',
    markdown: 'Markdown · Chat · RichText · A2UI',
    studio: 'Studio (Workspace · 3D · Media)',
    office: 'Office (Spreadsheet · Reports · Planning)',
};

let activeApp = null;
let activeBundle = null;
let lifetime = null;
let starting = true;
let redirecting = false;
let reading = false;

// Generated from GalleryCatalog by tools/AwA.Arc.AgentDocs, not from URL input.
let indexRequest;

function loadIndex() {
    return indexRequest ??= (async () => {
        const response = await fetch(new URL('./gallery-index.json', import.meta.url));
        if (!response.ok) throw new Error('Gallery index HTTP ' + response.status);
        const entries = await response.json();
        if (!Array.isArray(entries) || !entries.length) throw new Error('Invalid gallery index');
        const byName = new Map();
        for (const item of entries) {
            byName.set(item.type.toLowerCase(), item);
        }
        // Canonical URLs win over class aliases (Toast vs. toast-card).
        for (const item of entries) byName.set(item.slug.toLowerCase(), item);
        byName.set('ai-command', byName.get('ai-command-palette'));
        return { entries, byName };
    })().catch(error => {
        indexRequest = null;
        throw error;
    });
}

function routeParts(url) {
    const parts = url.pathname.split('/').filter(Boolean);
    if (parts[0]?.toLowerCase() === 'arc') parts.shift();
    return parts;
}

function explicitBundle(url, parts) {
    const prefix = parts[0]?.toLowerCase();
    if (parts.length >= 2 && VALID_BUNDLES.has(prefix)) return prefix;
    const requested = url.searchParams.get('bundle')?.toLowerCase();
    return VALID_BUNDLES.has(requested) ? requested : null;
}

async function resolveBundleFromLocation() {
    const url = new URL(location.href);
    const parts = routeParts(url);
    const bundle = explicitBundle(url, parts);
    if (bundle) return bundle;
    const prefix = parts[0]?.toLowerCase();
    if (parts.length > 1 || prefix === 'components') return 'core';
    const slug = prefix || url.searchParams.get('page');
    if (!slug) return 'core';

    // Unrecognized aliases need the full index. A stale or unavailable index still
    // has the managed GalleryBundleRouter as its source of truth.
    try {
        const hint = globalThis.__arcShortLink;
        const entry = hint?.slug === slug.toLowerCase()
            ? hint
            : (await loadIndex()).byName.get(slug.toLowerCase());
        if (entry && VALID_BUNDLES.has(entry.bundle) && entry.bundle !== 'core') {
            url.pathname = '/arc/' + entry.bundle + '/' + encodeURIComponent(entry.slug);
            history.replaceState(history.state, '', url);
            return entry.bundle;
        }
    } catch (error) {
        console.warn('Gallery index unavailable, using Core routing.', error);
    }
    return 'core';
}

function loadReaderStyle() {
    const css = document.createElement('link');
    css.rel = 'stylesheet';
    css.href = new URL('./reader.css', import.meta.url);
    const styled = new Promise((resolve, reject) => {
        css.onload = resolve;
        css.onerror = () => reject(new Error('Could not load reader.css'));
    });
    document.head.append(css);
    return styled;
}

async function openReader(reason) {
    reading = true;
    try {
        const [{ showDocs }, index] = await Promise.all([
            import('./reader.mjs'),
            loadIndex(),
            loadReaderStyle(),
        ]);
        await showDocs(reason, index);
    } catch (error) {
        console.error('Failed to open documentation', error);
        showFailure();
    }
}

function showFailure() {
    const overlay = document.getElementById('loading');
    if (!overlay) return;
    const retry = document.createElement('button');
    retry.textContent = 'Retry';
    retry.onclick = () => location.reload();
    const link = document.createElement('a');
    link.href = new URL('./llms.txt', import.meta.url);
    link.textContent = 'Markdown documentation';
    overlay.replaceChildren('AwA.Arc could not load. Check your connection and try again.', retry, link);
    overlay.setAttribute('role', 'alert');
}

function showOverlay(message, dark) {
    const overlay = document.getElementById('loading');
    overlay.classList.toggle('dark', dark);
    document.getElementById('loading-text').textContent = message;
}

function hideOverlay() {
    const overlay = document.getElementById('loading');
    requestAnimationFrame(() => {
        overlay.classList.add('hide');
        overlay.addEventListener('transitionend', () => overlay.remove(), { once: true });
        setTimeout(() => overlay.remove(), 120);
    });
}

async function closeApp() {
    const app = activeApp;
    if (!app) return;
    activeApp = null;
    // stop releases the managed lifetime, close releases the NetWasm export session.
    try { app.stop(); } catch (error) { console.warn('Gallery teardown failed', error); }
    lifetime?.abort();
    lifetime = null;
    globalThis.__awauiActiveApp = null;
    globalThis.__awauiNetWasmHeap = null;
    delete globalThis.getDotnetRuntime;
    try { await app.close(); } catch (error) { console.warn('Wasm teardown failed', error); }
}

// WebAssembly has no system font directory. Fetch in parallel with the
// runtime and reuse the HTTP cache across bundles. Reader mode skips these.
async function loadGalleryFonts() {
    const pack = document.querySelector('meta[name="arc-gallery-fonts"]');
    if (pack) {
        // stage.mjs packs the original faces into one content-addressed file.
        // Views share the same buffer and no extra copies are needed here.
        const url = new URL(pack.content, import.meta.url);
        const response = await (globalThis.__arcTakeResponse?.(url) ?? fetch(url, { cache: 'force-cache' }));
        if (!response.ok) throw new Error('Failed to load gallery fonts (' + response.status + ')');
        const bytes = new Uint8Array(await response.arrayBuffer());
        const fonts = new Map();
        let offset = 0;
        for (const [name, size] of JSON.parse(pack.dataset.faces)) {
            fonts.set(name, bytes.subarray(offset, offset + size));
            offset += size;
        }
        if (offset !== bytes.length) throw new Error('Incomplete gallery font data');
        return fonts;
    }

    // A single dotnet publish can also be served directly, without staging.
    const files = [
        'Geist-Regular.ttf', 'Geist-Medium.ttf', 'GeistMono-Regular.ttf', 'GeistMono-Medium.ttf',
        'Silkscreen-Regular.ttf', 'Silkscreen-Bold.ttf', 'VT323-Regular.ttf', 'NotoSans-Regular.ttf',
    ];
    return new Map(await Promise.all(files.map(async name => {
        const response = await fetch(new URL('./Assets/Fonts/' + name, import.meta.url));
        if (!response.ok) throw new Error('Failed to load ' + name + ' (' + response.status + ')');
        return [name, new Uint8Array(await response.arrayBuffer())];
    })));
}

async function mountBundle(bundle) {
    const target = VALID_BUNDLES.has(bundle) ? bundle : 'core';
    const isDark = /[?&](dark=1|theme=dark)\b/i.test(location.search);
    showOverlay(`Loading AwA.Arc · ${BUNDLE_LABELS[target] || target}…`, isDark);

    try {
        const [opened, fonts] = await Promise.allSettled([
            import(`./bundles/${target}/AwA.Arc.Gallery.NetWasm.mjs`).then(mod => mod.open()),
            loadGalleryFonts(),
        ]);
        if (opened.status === 'rejected') throw opened.reason;
        const app = activeApp = opened.value;
        if (fonts.status === 'rejected') throw fonts.reason;
        const heapState = (globalThis.__awauiNetWasmHeap = { buf: null, u8: null });
        globalThis.__awauiActiveApp = app;
        lifetime = new AbortController();

        globalThis.getDotnetRuntime = () => ({
            awauiLifetime: lifetime.signal,
            galleryFonts: fonts.value,
            localHeapViewU8() {
                if (heapState.buf === null || heapState.buf.byteLength === 0) {
                    app.SyncHeap();
                }
                return heapState.u8;
            },
            async getAssemblyExports(name) {
                if (name === 'AwAUI.Browser') {
                    return { AwAUI: { Browser: { Interop: { BrowserCallbacks: app } } } };
                }
                if (name === 'AwAUI.Rhi.WebGL') {
                    return { AwAUI: { Rhi: { WebGL: { Interop: { WebGLCallbacks: app } } } } };
                }
                return {};
            },
        });

        activeBundle = target;
        await app.start();
        starting = false;
        if (!redirecting) hideOverlay();
    } catch (err) {
        // A failed import can leave early responses without a consumer.
        delete globalThis.__arcTakeResponse;
        await closeApp();
        if (redirecting) return;
        if (err?.name === 'NetWasmUnsupportedBrowserError'
            || [err, err?.cause].some(e => e?.name === 'CompileError' && /exnref not supported by the Wasm interpreter/i.test(e.message))) {
            console.warn('Interactive examples unavailable in this browser mode.', err);
            await openReader('unsupported');
            return;
        }
        console.error(`Failed to start AwA.Arc bundle "${target}":`, err);
        showFailure();
    }
}

// NetWasm 0.18.1 imports a fresh blob: adapter on every open(). Even after
// close(), the document's ES module cache can retain its Wasm memory. Keep
// one runtime per document. A cross-bundle navigation gives the browser
// ownership of the old document, including Back/Forward cache eviction.
globalThis.__awauiSwitchBundle = (bundle, slug, dark) => {
    if (reading || redirecting || !VALID_BUNDLES.has(bundle)) return;
    const next = new URL(location.href);
    next.pathname = slug ? `/arc/${bundle}/${encodeURIComponent(slug)}` : '/arc';
    next.searchParams.delete('bundle');
    next.searchParams.delete('page');
    if (dark) next.searchParams.set('dark', '1');
    else {
        next.searchParams.delete('dark');
        next.searchParams.delete('theme');
    }
    if (starting) {
        // The managed router corrected a stale short link. Back must not bounce here.
        redirecting = true;
        location.replace(next);
    } else {
        next.hash = '';
        location.assign(next);
    }
};

// A shared guide can be pushed by Blocks, then reloaded in Core. Its earlier
// component entries still belong to Blocks. Reload in place to keep Forward.
window.addEventListener('popstate', () => {
    if (reading || redirecting) return;
    const url = new URL(location.href);
    const bundle = explicitBundle(url, routeParts(url));
    if (starting || (bundle && bundle !== activeBundle)) {
        location.reload();
        return;
    }
    activeApp?.restoreRoute();
});

window.addEventListener('pagehide', event => {
    if (!event.persisted) void closeApp();
});

if (new URLSearchParams(location.search).get('reader') === '1') {
    openReader('requested');
} else if (globalThis.__arcGalleryWasm === false || !globalThis.WebAssembly) {
    openReader('unsupported');
} else {
    resolveBundleFromLocation().then(mountBundle);
}

if (!reading && /[?&]fps=1\b/i.test(location.search)) {
    const hud = document.createElement('div');
    hud.style.cssText = 'position:fixed;right:10px;bottom:10px;z-index:99999;padding:4px 8px;border-radius:6px;background:rgba(0,0,0,.72);color:#4ade80;font:600 12px/1.2 ui-monospace,monospace;pointer-events:none;font-variant-numeric:tabular-nums;';
    hud.textContent = '-- fps';
    document.body.appendChild(hud);
    let frames = 0;
    let last = performance.now();
    const tick = (now) => {
        if (reading) return;
        frames++;
        const dt = now - last;
        if (dt >= 500) {
            const fps = Math.round((frames * 1000) / dt);
            hud.textContent = `${fps} fps · ${(dt / frames).toFixed(1)} ms`;
            frames = 0;
            last = now;
        }
        requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
}
