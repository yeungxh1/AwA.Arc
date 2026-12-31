const languageKey = 'awa-arc-gallery-language';
const url = new URL(location.href);
const dark = url.searchParams.get('theme') === 'dark' || url.searchParams.get('dark') === '1';

function language() {
    let stored;
    try { stored = localStorage.getItem(languageKey); } catch { /* private browsing */ }
    return /^zh/i.test(url.searchParams.get('lang') || stored || navigator.language) ? 'zh-CN' : 'en-US';
}

const locale = language();
const zh = locale === 'zh-CN';
const text = (en, cn) => zh ? cn : en;
const labelOf = entry => zh && entry.zh ? entry.zh : entry.title;

function element(tag, content, className) {
    const node = document.createElement(tag);
    if (content !== undefined) node.textContent = content;
    if (className) node.className = className;
    return node;
}

function link(label, href) {
    const anchor = element('a', label);
    anchor.href = href;
    return anchor;
}

function docURL(path) {
    const dest = new URL(path, location.href);
    if (dest.origin === location.origin && dest.pathname.startsWith('/arc/')) {
        // Keep automatic fallbacks in reading mode until the explicit retry.
        dest.searchParams.set('reader', '1');
        if (dark) dest.searchParams.set('dark', '1');
        dest.searchParams.set('lang', locale);
    }
    return dest;
}

function route(entry) {
    const segment = entry.directory.startsWith('gallery-docs/Guides/') ? 'docs' : entry.bundle;
    return docURL('/arc/' + segment + '/' + encodeURIComponent(entry.slug));
}

// Only the Markdown constructs used in GalleryDocs. No raw HTML, inline styles
// or arbitrary URL schemes are interpreted, even inside examples.
function inline(target, source) {
    const pattern = /`([^`]+)`|\*\*(.+?)\*\*|\[([^\]]+)\]\(([^)\s]+)\)/g;
    let offset = 0;
    for (const match of source.matchAll(pattern)) {
        target.append(source.slice(offset, match.index));
        if (match[1]) target.append(element('code', match[1]));
        else if (match[2]) target.append(element('strong', match[2]));
        else {
            let dest;
            try { dest = docURL(match[4]); } catch { /* show only the label */ }
            target.append(dest && ['http:', 'https:'].includes(dest.protocol)
                ? link(match[3], dest) : match[3]);
        }
        offset = match.index + match[0].length;
    }
    target.append(source.slice(offset));
    return target;
}

function codeBlock(source, language) {
    const box = element('section', undefined, 'sample');
    const toolbar = element('div', language);
    const copy = element('button', text('Copy', '复制'));
    copy.onclick = async () => {
        try {
            await navigator.clipboard.writeText(source);
            copy.textContent = text('Copied', '已复制');
        } catch {
            const range = document.createRange();
            range.selectNodeContents(pre);
            const selection = window.getSelection();
            selection.removeAllRanges();
            selection.addRange(range);
            copy.textContent = text('Selected', '已选中');
        }
        setTimeout(() => { copy.textContent = text('Copy', '复制'); }, 1600);
    };
    toolbar.append(copy);
    const pre = element('pre');
    pre.append(element('code', source));
    box.append(toolbar, pre);
    return box;
}

function renderMarkdown(article, toc, source, entry) {
    const lines = source.replace(/\r\n?/g, '\n').split('\n');
    let i = 0;
    const meta = {};
    if (lines[0] === '---') {
        for (i = 1; i < lines.length && lines[i] !== '---'; i++) {
            const match = /^(title|summary):\s*"?(.+?)"?$/.exec(lines[i]);
            if (match) meta[match[1]] = match[2].replace(/\\"/g, '"');
        }
        i++;
    }
    document.title = (meta.title || labelOf(entry)) + ' · AwA.Arc';
    article.append(element('h1', meta.title || labelOf(entry)));
    if (meta.summary) article.append(inline(element('p', undefined, 'summary'), meta.summary));
    let heading = 0;
    while (i < lines.length) {
        const line = lines[i++].trim();
        if (!line || /^<Demo\b.*\/?>$/i.test(line) || /^<!--.*-->$/.test(line)) continue;
        if (line.startsWith('```')) {
            const code = [];
            while (i < lines.length && !lines[i].trim().startsWith('```')) code.push(lines[i++]);
            i++;
            article.append(codeBlock(code.join('\n'), line.slice(3).trim()));
            continue;
        }
        const title = /^(#{1,6})\s+(.+)$/.exec(line);
        if (title) {
            const h = inline(element('h' + Math.max(2, title[1].length)), title[2]);
            h.id = 'section-' + (++heading);
            article.append(h);
            if (title[1].length <= 2) toc.append(link(h.textContent, new URL('#' + h.id, url)));
            continue;
        }
        if (line.startsWith('|') && /^\s*\|?\s*:?-{2,}/.test(lines[i] || '')) {
            const table = element('table');
            const addRow = (raw, cell) => {
                const row = table.insertRow();
                for (const column of raw.trim().replace(/^\||\|$/g, '').split(/(?<!\\)\|/)) {
                    row.append(inline(element(cell), column.trim().replace(/\\\|/g, '|')));
                }
            };
            addRow(line, 'th');
            i++;
            while (i < lines.length && lines[i].trim().startsWith('|')) addRow(lines[i++], 'td');
            const wrapper = element('div', undefined, 'table-wrap');
            wrapper.append(table);
            article.append(wrapper);
            continue;
        }
        const item = /^(?:[-*]|\d+\.)\s+(.+)$/.exec(line);
        if (item) {
            const kind = /\d/.test(line[0]) ? 'ol' : 'ul';
            let list = article.lastElementChild;
            if (list?.localName !== kind) article.append(list = element(kind));
            list.append(inline(element('li'), item[1]));
        } else {
            article.append(inline(element(line.startsWith('> ') ? 'blockquote' : 'p'), line.replace(/^> /, '')));
        }
    }
}

async function readPage(entry, lang) {
    if (!/^gallery-docs\/[\w/-]+$/.test(entry.directory)) throw new Error('Invalid document path');
    const href = new URL('./' + entry.directory + '/' + lang + '.md', import.meta.url);
    const response = await fetch(href);
    if (!response.ok || response.headers.get('content-type')?.startsWith('text/html')) {
        if (lang === 'zh-CN') return readPage(entry, 'en-US');
        throw new Error('Gallery document HTTP ' + response.status);
    }
    return { href, source: await response.text() };
}

export async function showDocs(reason, { entries, byName }) {
    const parts = url.pathname.split('/').filter(Boolean);
    if (parts[0]?.toLowerCase() === 'arc') parts.shift();
    const slug = (parts[1] || parts[0] || url.searchParams.get('page') || 'getting-started').toLowerCase();
    const entry = byName.get(slug);
    // Overlap the HTTP request with building and laying out the navigation.
    const page = entry && readPage(entry, locale);
    const root = element('div', undefined, 'reader');
    root.classList.toggle('dark', dark);
    document.documentElement.lang = locale;
    const bar = element('header');
    const home = link('AwA.Arc', route(byName.get('getting-started')));
    const label = element('span', text('Documentation', '文档'));
    const switchURL = docURL(url);
    const nextLanguage = zh ? 'en-US' : 'zh-CN';
    switchURL.searchParams.set('lang', nextLanguage);
    const toggle = link(zh ? 'English' : '中文', switchURL);
    toggle.addEventListener('click', () => {
        try { localStorage.setItem(languageKey, nextLanguage); } catch { /* use the URL */ }
    });
    bar.append(home, label, toggle);
    const live = new URL(url);
    live.searchParams.delete('reader');
    bar.append(link(reason === 'requested' ? text('Open gallery', '交互模式') : text('Retry interactive mode', '重试交互模式'), live));

    const menu = element('nav');
    const search = element('input');
    search.type = 'search';
    search.placeholder = text('Find a component…', '搜索组件…');
    search.setAttribute('aria-label', search.placeholder);
    const links = element('div');
    const rows = entries.map(item => {
        const row = link(labelOf(item), route(item));
        if (item === entry) row.setAttribute('aria-current', 'page');
        links.append(row);
        return { row, terms: [item.title, item.zh, item.type, item.slug].join(' ').toLowerCase() };
    });
    let previous = '';
    search.oninput = () => {
        const term = search.value.trim().toLowerCase();
        if (term === previous) return;
        previous = term;
        for (const { row, terms } of rows) {
            const hidden = !terms.includes(term);
            if (row.hidden !== hidden) row.hidden = hidden;
        }
        links.scrollTop = 0;
    };
    menu.append(search, links);
    const body = element('main');
    const article = element('article');
    const toc = element('aside');
    if (reason === 'unsupported') {
        article.append(element('p', text(
            'Reading mode. This browser session lacks the WebAssembly features needed for live examples. In Edge, enhanced security or an organization policy may restrict the interpreter.',
            '已切换至阅读模式。当前浏览器环境缺少交互示例所需的 WebAssembly 功能。Edge 的增强安全模式或组织策略可能限制了这些功能。'), 'notice'));
    }
    body.append(article, toc);
    root.append(bar, menu, body);
    document.body.replaceChildren(root);
    links.querySelector('[aria-current]')?.scrollIntoView({ block: 'center' });
    if (!entry) {
        article.append(element('h1', text('Components', '组件')));
        if (slug !== 'components') article.append(element('p', text('Page not found.', '未找到此页。')));
        const all = element('div', undefined, 'catalog');
        for (const item of entries) all.append(link(labelOf(item), route(item)));
        article.append(all);
        return;
    }
    try {
        const { href, source } = await page;
        renderMarkdown(article, toc, source, entry);
        article.append(link(text('View Markdown source', '查看 Markdown 源文件'), href));
        if (location.hash) document.getElementById(location.hash.slice(1))?.scrollIntoView();
    } catch (error) {
        console.error(error);
        article.append(element('h1', labelOf(entry)),
            element('p', text('Could not load the document.', '未能加载文档。')),
            link(text('Try again', '重试'), url));
    }
}
