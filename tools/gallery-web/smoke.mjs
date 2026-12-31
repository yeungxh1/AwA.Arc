// Optional integration test against a staged Gallery served at /arc/.
// Run in a directory with Playwright installed. See the NetWasm sample README.
import assert from 'node:assert/strict';
import { chromium } from 'playwright';

const base = new URL(process.env.ARC_GALLERY_URL || 'http://127.0.0.1:5080/arc/');
const options = { headless: true, executablePath: process.env.ARC_GALLERY_BROWSER };
const browser = await chromium.launch(options);

async function pageForTests(locale = 'en-US') {
    const page = await browser.newPage({ locale, viewport: { width: 1552, height: 856 } });
    const errors = [];
    const modules = [];
    const indices = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('request', request => {
        const path = new URL(request.url()).pathname;
        if (path.endsWith('/gallery-index.json')) indices.push(path);
        const match = /\/bundles\/([^/]+)\/[^/]+\.wasm$/.exec(path);
        if (match) modules.push(match[1]);
    });
    return { page, errors, modules, indices };
}

async function delayedDocument() {
    const { page, errors, modules } = await pageForTests();
    const requests = [];
    let release;
    const held = new Promise(resolve => { release = resolve; });
    await page.route('**/audio-player/en-US.md', async route => {
        requests.push(route.request().url());
        await held;
        await route.continue();
    });
    const selector = value => '[data-awaui-id][aria-label="' + value + '"]';
    const loading = selector('Loading documentation…');
    // Observe the first pending render in the page. Two browser round trips
    // can straddle the 1.2 s timeout that deliberately enables the offline demo.
    await page.addInitScript(({ loading, copy }) => {
        const observer = new MutationObserver(() => {
            if (!document.querySelector(loading)) return;
            globalThis.firstPendingCodeCount = document.querySelectorAll(copy).length;
            observer.disconnect();
        });
        observer.observe(document, { subtree: true, childList: true, attributeFilter: ['aria-label'] });
    }, { loading, copy: selector('Copy code') });
    try {
        await page.goto(new URL('studio/audio-player', base).href);
        await page.waitForFunction(() => globalThis.firstPendingCodeCount !== undefined);
        assert.equal(await page.evaluate(() => globalThis.firstPendingCodeCount), 0);
        release();
        await page.locator(selector('Copy page')).first().waitFor({ state: 'attached' });
        assert.equal(await page.locator(loading).count(), 0);
        assert.equal(requests.length, 1);
        assert.deepEqual(modules, ['studio']);
        // Avoid deferring idle collections into Studio's first large frame.
        const delayedGc = await page.evaluate(() => {
            const routes = document.getElementById('arc-routes');
            const modules = routes && JSON.parse(routes.textContent).startups.studio?.modules;
            return modules?.some(name => name.startsWith('arc-idle-')) ?? false;
        });
        assert.equal(delayedGc, false);
        assert.deepEqual(errors, []);
    } finally {
        release();
        await page.close();
    }
}

async function interactive() {
    const { page, errors, modules, indices } = await pageForTests();
    await page.goto(new URL('agent-run?dark=1', base).href);
    const retry = page.locator('[role=button][aria-label="Retry"]');
    await retry.waitFor({ state: 'attached' });
    await page.locator('#loading').waitFor({ state: 'detached' });
    assert.equal(new URL(page.url()).pathname, '/arc/blocks/agent-run');
    assert.equal(new URL(page.url()).searchParams.get('dark'), '1');
    assert.deepEqual(modules, ['blocks']);
    // Staged sites resolve canonical short links before main.mjs arrives.
    assert.equal(indices.length, await page.locator('#arc-routes').count() ? 0 : 1);

    // Activate the accessible action directly. In the pinned 0.3.25 bridge,
    // a nested proxy's DOM position includes the offsets of its ancestors.
    const button = page.locator('[role=button][aria-label="Getting started"]').first();
    await button.dispatchEvent('click');
    await page.waitForURL('**/arc/docs/getting-started?dark=1');
    await retry.waitFor({ state: 'detached' });
    const length = await page.evaluate(() => history.length);
    for (let i = 0; i < 3; ++i) {
        await page.goBack();
        await retry.waitFor({ state: 'attached' });
        await page.goForward();
        await retry.waitFor({ state: 'detached' });
    }
    assert.equal(await page.evaluate(() => history.length), length);
    assert.deepEqual(modules, ['blocks']);

    // Another bundle uses a fresh document so module caches cannot pin old heaps.
    await page.evaluate(() => globalThis.__awauiSwitchBundle('core', 'button', true));
    await page.waitForURL('**/arc/core/button?dark=1');
    await page.locator('#loading').waitFor({ state: 'detached' });
    assert.deepEqual(modules, ['blocks', 'core']);
    await page.goBack();
    await page.locator('#loading').waitFor({ state: 'detached' });
    await page.locator('[data-awaui-a11y]').waitFor({ state: 'attached' });
    assert.equal(await page.locator('textarea').count(), 1);
    assert.equal(await page.locator('[data-awaui-a11y]').count(), 1);

    // Reloading a shared guide selects Core even when Blocks pushed it.
    await page.reload();
    await page.locator('#loading').waitFor({ state: 'detached' });
    await page.goBack();
    await page.waitForURL('**/arc/blocks/agent-run?dark=1');
    await retry.waitFor({ state: 'attached' });
    await page.goForward();
    await page.waitForURL('**/arc/docs/getting-started?dark=1');
    await retry.waitFor({ state: 'detached' });
    assert.deepEqual(errors, []);
    await page.close();
}

async function directStartup() {
    // A deep link can start the SDK while main.mjs is still in flight.
    // Hold the main response until the Wasm request has actually started.
    const { page, errors, modules, indices } = await pageForTests();
    const entries = [];
    page.on('request', request => {
        const path = new URL(request.url()).pathname;
        if (path.endsWith('/AwA.Arc.Gallery.NetWasm.mjs')) entries.push(path);
    });
    try {
        const started = page.waitForRequest(request =>
            new URL(request.url()).pathname.endsWith('/AwA.Arc.Gallery.NetWasm.wasm'), { timeout: 8000 });
        await page.route('**/main.mjs', async route => {
            // The Promise.all below owns the timeout failure.
            await started.catch(() => {});
            await route.continue();
        });
        await Promise.all([started, page.goto(new URL('blocks/agent-run', base).href)]);
        await page.locator('#loading').waitFor({ state: 'detached' });
        assert.deepEqual(entries, [new URL('bundles/blocks/AwA.Arc.Gallery.NetWasm.mjs', base).pathname]);
        const hint = await page.evaluate(() => {
            const routes = document.getElementById('arc-routes');
            return routes && JSON.parse(routes.textContent).startups.blocks?.wasm;
        });
        if (hint) {
            const request = new URL((await started).url());
            assert.equal(request.searchParams.get('v'), hint);
            const manifest = await page.request.get(new URL('bundles/blocks/deployment.json', base).href);
            const { artifacts } = await manifest.json();
            const wasm = artifacts.find(file => file.relativePath.endsWith('.wasm'));
            assert.equal(hint, wasm.sha256.slice(0, 20));
        }
        assert.deepEqual(modules, ['blocks']);
        assert.deepEqual(indices, []);
        assert.equal(await page.locator('[data-awaui-a11y]').count(), 1);
        assert.deepEqual(errors, []);
    } finally {
        await page.close();
    }
}

async function checkGalleryRoutes() {
    // Check both the requested document and a live interactive frame. "Toast"
    // is a class alias for another URL, and the Blocks routes format numbers
    // at mount on a runtime that can operate without named cultures.
    for (const route of [
        'core/toast', 'core/toast-card',
        'blocks/activity-terrain', 'blocks/revenue-globe', 'blocks/customer-galaxy',
        'blocks/semantic-zoom', 'blocks/crm-contacts',
    ]) {
        const [bundle, slug] = route.split('/');
        const { page, errors, modules, indices } = await pageForTests();
        page.on('console', event => {
            if (event.type() === 'error') errors.push(event.text());
        });
        try {
            const docs = page.waitForResponse(response => {
                const path = new URL(response.url()).pathname;
                return path.includes('/' + slug + '/') && path.endsWith('.md');
            });
            await page.goto(new URL(route, base).href);
            assert.ok((await docs).ok(), slug);
            await page.locator('[data-awaui-a11y] [role=button]').first().waitFor({ state: 'attached' });
            await page.locator('#loading').waitFor({ state: 'detached' });
            assert.deepEqual(modules, [bundle], slug);
            assert.deepEqual(indices, [], slug);
            assert.deepEqual(errors, [], slug);
        } finally {
            await page.close();
        }
    }
}

async function reader() {
    const { page, errors, modules, indices } = await pageForTests('zh-CN');
    const fonts = [];
    page.on('request', r => { if (r.url().includes('/Assets/Fonts/')) fonts.push(r.url()); });
    await page.addInitScript(() => {
        Object.defineProperty(globalThis, 'WebAssembly', { value: undefined });
    });
    await page.goto(new URL('blocks/agent-run?dark=1', base).href);
    assert.equal(await page.locator('article h1').innerText(), '智能体运行追踪');
    assert.equal(await page.locator('.notice').count(), 1);
    assert.equal(indices.length, 1);
    assert.ok(await page.locator('pre').count() > 0);
    assert.ok(await page.locator('table').count() > 0);
    await page.locator('aside a').filter({ hasText: '用法' }).click();
    await page.waitForFunction(() => document.querySelector('main').scrollTop > 0);
    await page.locator('header a', { hasText: 'English' }).click();
    assert.equal(await page.locator('article h1').innerText(), 'Agent run');
    await page.setViewportSize({ width: 380, height: 736 });
    await page.locator('nav input').fill('快速开始');
    await page.locator('nav a:visible', { hasText: 'Getting started' }).click();
    assert.equal(await page.locator('article h1').innerText(), 'Getting started');
    assert.ok(await page.evaluate(() => document.body.scrollWidth <= innerWidth));
    assert.deepEqual(modules, []);
    assert.deepEqual(fonts, []);
    assert.deepEqual(errors, []);
    await page.close();
}

async function requestedReader() {
    const { page, errors } = await pageForTests();
    const assets = [];
    page.on('request', request => {
        const path = new URL(request.url()).pathname;
        if (path.includes('/bundles/') || path.includes('/Assets/Fonts/')) assets.push(path);
    });
    try {
        await page.goto(new URL('blocks/agent-run?reader=1&lang=en-US', base).href);
        assert.equal(await page.locator('article h1').innerText(), 'Agent run');
        const search = page.locator('nav input');
        const visible = page.locator('nav a:not([hidden])');
        const count = await visible.count();
        await search.fill('Agent run');
        const filtered = await visible.count();
        assert.ok(filtered > 0 && filtered < count);
        await search.fill('  AGENT RUN ');
        assert.equal(await visible.count(), filtered);
        await search.fill('');
        assert.equal(await visible.count(), count);
        assert.deepEqual(assets, []);
        assert.deepEqual(errors, []);
    } finally {
        await page.close();
    }
}

async function fontRecovery() {
    const { page, errors } = await pageForTests();
    // Both layouts must recover, whether a raw publish serves separate
    // faces or the staged site serves one immutable file.
    await page.route('**/Assets/Fonts/*', route => route.fulfill({ status: 404 }));
    await page.goto(new URL('core/button', base).href);
    const retry = page.locator('#loading[role=alert] button');
    await retry.waitFor();
    assert.equal(await page.evaluate(() => Boolean(globalThis.__awauiActiveApp)), false);
    await page.unroute('**/Assets/Fonts/*');
    await retry.click();
    await page.locator('[data-awaui-a11y] [role=button]').first().waitFor({ state: 'attached' });
    await page.locator('#loading').waitFor({ state: 'detached' });
    assert.deepEqual(errors, []);
    await page.close();
}

async function startupFailure(interpreter) {
    const { page, errors, indices } = await pageForTests();
    const entries = [];
    page.on('request', request => {
        if (request.url().endsWith('/AwA.Arc.Gallery.NetWasm.mjs')) entries.push(request.url());
    });
    await page.route('**/bundles/core/AwA.Arc.Gallery.NetWasm.mjs', route => route.fulfill({
        contentType: 'text/javascript',
        body: interpreter
            ? 'export function open(){throw new Error("open", {cause: new WebAssembly.CompileError("exnref not supported by the Wasm interpreter")})}'
            : 'export function open(){throw new TypeError("fetch failed")}',
    }));
    // A late Wasm error must still allow the reader to acquire its index once.
    await page.goto(new URL(interpreter ? 'button' : 'core/button', base).href);
    if (interpreter) {
        assert.equal(await page.locator('article h1').innerText(), 'Button');
        assert.equal(indices.length, 1);
        await page.locator('nav a[href*="/blocks/agent-run?"]').click();
        assert.equal(await page.locator('article h1').innerText(), 'Agent run');
        await page.locator('header a', { hasText: '中文' }).click();
        assert.equal(await page.locator('article h1').innerText(), '智能体运行追踪');
        assert.equal(entries.length, 1);
        const live = await page.locator('header a').last().getAttribute('href');
        assert.equal(new URL(live).searchParams.has('reader'), false);
    } else {
        await page.locator('#loading[role=alert] button').waitFor();
        assert.equal(await page.locator('article').count(), 0);
    }
    assert.deepEqual(errors, []);
    await page.close();
}

try {
    await directStartup();
    await delayedDocument();
    await interactive();
    await checkGalleryRoutes();
    await reader();
    await requestedReader();
    await fontRecovery();
    await startupFailure(true);
    await startupFailure(false);
    console.log('Gallery navigation, numeric formatting, reader and startup checks passed.');
} finally {
    await browser.close();
}
