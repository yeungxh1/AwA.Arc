// 直接复用 AwAUI.Browser 原始 JS 胶水（由 .csproj 从 $(AwAUIRoot) 暂存到中间目录），补齐 location.search 查询辅助。
export * from './awaui-browser.js';

export function getLocationSearch() {
    return typeof location !== 'undefined' && typeof location.search === 'string'
        ? location.search
        : '';
}

export function getLocationPathname() {
    return typeof location !== 'undefined' && typeof location.pathname === 'string'
        ? location.pathname
        : '';
}

// Every bundle is its own WebAssembly instance, so the language has to live outside of them.
const LANGUAGE_KEY = 'awa-arc-gallery-language';

export function getSavedLanguage() {
    // Storage throws when the browser blocks it; the gallery then just starts in English.
    try { return localStorage.getItem(LANGUAGE_KEY) || ''; } catch { return ''; }
}

export function saveLanguage(language) {
    try { localStorage.setItem(LANGUAGE_KEY, language); } catch { /* ignore */ }
}

export function pushRoutePath(path) {
    if (typeof history !== 'undefined' && typeof location !== 'undefined' && path) {
        const next = new URL(location.href);
        next.pathname = path;
        next.hash = '';
        // The new path is authoritative, including when returning to /arc.
        next.searchParams.delete('page');
        next.searchParams.delete('bundle');
        if (next.href !== location.href) history.pushState(null, '', next);
    }
}

export function takeFont(name) {
    const fonts = globalThis.getDotnetRuntime().galleryFonts;
    const bytes = fonts.get(name);
    if (!bytes) throw new Error("Missing gallery font: " + name);
    fonts.delete(name);
    return bytes;
}

export async function fetchAssetBytes(url) {
    const res = await (globalThis.__arcTakeResponse?.(url) ?? fetch(url));
    if (!res.ok) {
        throw new Error(`Failed to fetch asset ${url}: ${res.status}`);
    }
    return new Uint8Array(await res.arrayBuffer());
}

export function switchBundle(bundle, slug, dark) {
    if (typeof globalThis.__awauiSwitchBundle === 'function') {
        globalThis.__awauiSwitchBundle(bundle, slug, dark);
    }
}

let clockRafId = 0;
const clockTimers = new Map();

export function scheduleClockRaf() {
    if (clockRafId) return;
    clockRafId = requestAnimationFrame(() => {
        clockRafId = 0;
        const app = globalThis.__awauiActiveApp;
        if (app && typeof app.onClockRaf === 'function') {
            app.onClockRaf();
        }
    });
}

export function cancelClockRaf() {
    if (clockRafId) {
        cancelAnimationFrame(clockRafId);
        clockRafId = 0;
    }
}

export function scheduleClockTimer(id, delayMs) {
    const handle = setTimeout(() => {
        clockTimers.delete(id);
        const app = globalThis.__awauiActiveApp;
        if (app && typeof app.onClockTimer === 'function') {
            app.onClockTimer(id);
        }
    }, Math.max(0, delayMs | 0));
    clockTimers.set(id, handle);
}

export function cancelClockTimer(id) {
    const handle = clockTimers.get(id);
    if (handle !== undefined) {
        clearTimeout(handle);
        clockTimers.delete(id);
    }
}
