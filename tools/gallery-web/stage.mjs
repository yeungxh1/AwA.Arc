// node tools/gallery-web/stage.mjs <publish-parent> <new-site-directory> [--brotli]
// Each child's name is the ArcGalleryBundle used to publish it. The SDK puts
// each runtime in browser/ and copies the same site assets beside it.
import { copyFileSync, existsSync, mkdirSync, readFileSync, readdirSync, unlinkSync, writeFileSync } from 'node:fs';
import { join, resolve, sep } from 'node:path';
import { createHash } from 'node:crypto';
import { brotliCompressSync, constants } from 'node:zlib';

const [input, output, option] = process.argv.slice(2);
if (!input || !output || (option && option !== '--brotli')) {
    throw new Error('Expected publish parent, empty output directory and optionally --brotli');
}
const source = resolve(input);
const destination = resolve(output);
const bundles = readdirSync(source, { withFileTypes: true }).filter(d => d.isDirectory() &&
    /^(core|ai|blocks|editor|markdown|studio|office)$/i.test(d.name)).map(d => d.name);
if (!bundles.length) throw new Error('No Gallery bundles in ' + source);
if (new Set(bundles.map(b => b.toLowerCase())).size !== bundles.length) throw new Error('Duplicate bundle names');
if (destination.startsWith(source + sep)) throw new Error('Output must be outside the publish parent');
if (existsSync(destination) && readdirSync(destination).length) throw new Error('Output directory must be empty');

function copyTree(from, to, shared) {
    mkdirSync(to, { recursive: true });
    for (const item of readdirSync(from, { withFileTypes: true })) {
        if (item.isSymbolicLink()) throw new Error('Unexpected symbolic link in ' + from);
        // browser/ is staged below. runtimes/ contains desktop-only native assets.
        if (to === destination && (item.name === 'browser' || item.name === 'runtimes')) continue;
        const src = join(from, item.name);
        const dest = join(to, item.name);
        if (item.isDirectory()) {
            copyTree(src, dest, shared);
        } else if (shared && existsSync(dest)) {
            if (!readFileSync(src).equals(readFileSync(dest))) throw new Error('Conflicting shared file ' + src);
        } else {
            copyFileSync(src, dest);
        }
    }
}

for (const bundle of bundles) {
    const dir = join(source, bundle);
    const browser = join(dir, 'browser');
    if (!existsSync(join(browser, 'deployment.json')) || !existsSync(join(browser, 'AwA.Arc.Gallery.NetWasm.wasm'))) {
        throw new Error('Publish with NetWasmPublishTarget=browser before staging ' + bundle);
    }
    copyTree(dir, destination, true);
    copyTree(browser, join(destination, 'bundles', bundle.toLowerCase()), false);
}
// Compressing the faces together also lets Brotli share data between weights.
// The content hash makes it safe to reuse this one response between documents.
const fontDir = join(destination, 'Assets', 'Fonts');
const names = readdirSync(fontDir).filter(name => name.endsWith('.ttf')).sort();
const index = join(destination, 'index.html');
let html = readFileSync(index, 'utf8');
if (!html.includes('<base ')) html = html.replace('<head>', '<head>\n  <base href="/arc/">');
if (names.length) {
    if (names.some(name => !/^[\w.-]+\.ttf$/.test(name))) throw new Error('Unexpected font filename');
    const files = names.map(name => readFileSync(join(fontDir, name)));
    const bytes = Buffer.concat(files);
    const hash = createHash('sha256').update(bytes).digest('hex').slice(0, 20);
    const path = 'Assets/Fonts/gallery-' + hash + '.bin';
    const faces = JSON.stringify(names.map((name, i) => [name, files[i].length]));
    const meta = `<meta name="arc-gallery-fonts" content="${path}" data-faces='${faces}'>`;
    if (!html.includes('</head>')) throw new Error('Missing gallery HTML head');
    html = html.replace('</head>', '  ' + meta + '\n</head>');
    writeFileSync(join(destination, path), bytes);
    for (const name of names) unlinkSync(join(fontDir, name));
}
// Group the catalog's slugs by directory so the first article and its runtime
// can start loading without waiting for a separate routing request.
const catalog = join(destination, 'gallery-index.json');
if (existsSync(catalog)) {
    const groups = new Map();
    for (const { slug, directory, bundle } of JSON.parse(readFileSync(catalog, 'utf8'))) {
        const folder = directory.slice('gallery-docs/'.length, -slug.length - 1);
        if (!/^[\w-]+$/.test(slug) || !/^[\w/-]+$/.test(folder) ||
            directory !== 'gallery-docs/' + folder + '/' + slug) throw new Error('Unexpected article ' + directory);
        const key = bundle + '/' + folder;
        if (!groups.has(key)) groups.set(key, [bundle, folder, []]);
        groups.get(key)[2].push(slug);
    }
    const startups = {};
    const scopes = {};
    for (const name of bundles) {
        const key = name.toLowerCase();
        const startup = shareStartupRequests(join(destination, 'bundles', key));
        if (!startup) continue;
        startups[key] = startup;
        // Studio allocates large drawing buffers on its first scroll. Deferring
        // that idle collection can force a synchronous collection in OnFrame.
        if (key !== 'studio') scopeIdleScheduler(key, startup, scopes);
    }
    if (Object.keys(scopes).length) {
        // Import maps must precede the first module preload. The base URL
        // comes from the <base> above, including for nested document URLs.
        const map = JSON.stringify({ scopes });
        html = html.replace('<link rel="modulepreload"', '<script type="importmap">' + map +
            '</script>\n  <link rel="modulepreload"');
    }
    const localePath = join(fontDir, 'NotoSansSC-Subset.otf');
    const localeFont = existsSync(localePath)
        ? createHash('sha256').update(readFileSync(localePath)).digest('hex').slice(0, 20) : undefined;
    const routes = JSON.stringify({ routes: [...groups.values()], startups, localeFont }).replaceAll('<', '\\u003c');
    html = html.replace('</head>', '  <script id="arc-routes" type="application/json">' + routes + '</script>\n</head>');
}
writeFileSync(index, html);

// NetWasm 0.18.1 starts a fixed set of requests on importing its public entry.
// Let that entry reuse responses acquired while it was downloading. If the SDK
// changes the entry shape, leave it alone and use its normal loading sequence.
// Do not touch the manifest, integrity-checked artifacts or runtime code.
function shareStartupRequests(dir) {
    const name = 'AwA.Arc.Gallery.NetWasm.mjs';
    const entry = join(dir, name);
    if (!existsSync(entry)) return;
    const code = readFileSync(entry, 'utf8');
    const hook = 'const response = fetch(url);';
    const files = /const prefetched = new Map\(\);\s*for \(const path of (\[[^\]]+\])\)/.exec(code);
    const scripts = /for \(const path of (\[[^\]]+\])\) \{\s*const link = document.createElement\("link"\)/.exec(code);
    if (!files || !scripts || code.split(hook).length !== 2) return;
    const manifest = JSON.parse(readFileSync(join(dir, 'deployment.json'), 'utf8'));
    if (manifest.artifacts?.some(item => item.relativePath === name)) return;
    let requests, modules;
    try {
        requests = JSON.parse(files[1]);
        modules = JSON.parse(scripts[1]).map(path => path.replace(/^\.\//, ''));
    } catch { return; }
    if (![...requests, ...modules].every(file =>
        typeof file === 'string' && /^[\w-][\w.-]*$/.test(file) && existsSync(join(dir, file)))) return;
    writeFileSync(entry, code.replace(hook,
        'const response = globalThis.__arcTakeResponse?.(url) ?? fetch(url);'));
    const digest = manifest.artifacts?.find(item => item.relativePath === 'AwA.Arc.Gallery.NetWasm.wasm')?.sha256;
    const wasm = /^[a-f0-9]{64}$/.test(digest) ? digest.slice(0, 20) : undefined;
    return { fetch: requests, modules, wasm };
}

// NetWasm 0.18.1 exposes no page-open option for idle work. Only the page
// factory may use this adapter. The specifiers and minified export belong to
// these exact SDK builds, so fall back to the original host on any change.
function scopeIdleScheduler(key, startup, scopes) {
    const page = 'netwasm.runtime.page.BXfhK5-V.mjs';
    const host = 'netwasm.runtime.BIZ55LGK.mjs';
    const dir = join(destination, 'bundles', key);
    const matches = (file, digest) => startup.modules.includes(file) &&
        createHash('sha256').update(readFileSync(join(dir, file))).digest('hex') === digest;
    if (!matches(page, '943782a86533bf48e2a731e6029c4c1307454c034b05fbe7c632f3166658dac6') ||
        !matches(host, '51c997b0668e316c563944ad44ec2ce59b1f9af09fc313f3ca7116d3ad107cac')) return;

    const source = readFileSync(new URL('./idle-scheduler.mjs', import.meta.url), 'utf8') +
        `\nimport { o as selectIdleScheduler } from './${host}';\n` +
        `export * from './${host}';\n` +
        'export function o(scope) { return afterInput(scope, selectIdleScheduler(scope)); }\n';
    const hash = createHash('sha256').update(source).digest('hex').slice(0, 20);
    const file = 'arc-idle-' + hash + '.mjs';
    writeFileSync(join(dir, file), source);
    const path = './bundles/' + key + '/';
    scopes[path + page] = { [path + host]: path + file };
    startup.modules.push(file);
}

function compress(dir) {
    for (const item of readdirSync(dir, { withFileTypes: true })) {
        const path = join(dir, item.name);
        if (item.isDirectory()) {
            compress(path);
            continue;
        }
        if (!/\.(wasm|mjs|css|json|html|bin|otf|glb|md)$/.test(item.name)) continue;
        const raw = readFileSync(path);
        const br = brotliCompressSync(raw, {
            params: {
                [constants.BROTLI_PARAM_QUALITY]: /\.(wasm|bin|otf|glb)$/.test(item.name) ? 11 : 9,
                [constants.BROTLI_PARAM_SIZE_HINT]: raw.byteLength,
                // Distant repetitions in the Wasm code benefit from a 16 MiB
                // window. Keep the default for small files and font data.
                [constants.BROTLI_PARAM_LGWIN]: item.name.endsWith('.wasm') ? 24 : constants.BROTLI_DEFAULT_WINDOW,
            },
        });
        if (br.byteLength < raw.byteLength) writeFileSync(path + '.br', br);
        if (item.name.endsWith('.wasm')) console.log(dir, raw.length, 'bytes, Brotli', br.length);
    }
}
if (option === '--brotli') compress(destination);
console.log('Staged', bundles.join(', '), 'under', destination);
