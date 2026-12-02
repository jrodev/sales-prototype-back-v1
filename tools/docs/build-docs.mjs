// Genera una página .html con diseño por cada archivo .md de /docs.
// Uso: desde tools/docs ejecutar `npm install` (una vez) y `npm run build`.
//
// Reglas:
//  - Cada carpeta de /docs es una sección. Las carpetas se ordenan por nombre (00-, 01-, ...).
//  - README.md se convierte en index.html de su carpeta.
//  - Los enlaces relativos a otros .md se reescriben a .html.
//  - Los bloques ```mermaid se renderizan en el navegador con Mermaid (requiere internet;
//    sin conexión se muestra el código del diagrama).

import { readdir, readFile, writeFile, stat } from 'node:fs/promises';
import { join, relative, dirname, basename, sep, posix } from 'node:path';
import { fileURLToPath } from 'node:url';
import { Marked } from 'marked';

const here = dirname(fileURLToPath(import.meta.url));
const docsRoot = join(here, '..', '..', 'docs');

const escapeHtml = (s) =>
  s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');

const slugify = (s) =>
  s
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/<[^>]+>/g, '')
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');

async function listMarkdown(dir) {
  const result = [];
  for (const entry of await readdir(dir, { withFileTypes: true })) {
    if (entry.name === 'assets' || entry.name === 'node_modules') continue;
    const full = join(dir, entry.name);
    if (entry.isDirectory()) result.push(...(await listMarkdown(full)));
    else if (entry.name.toLowerCase().endsWith('.md')) result.push(full);
  }
  return result;
}

const outputPathFor = (mdPath) =>
  basename(mdPath).toLowerCase() === 'readme.md'
    ? join(dirname(mdPath), 'index.html')
    : mdPath.replace(/\.md$/i, '.html');

function titleOf(markdown, fallback) {
  const match = markdown.match(/^#\s+(.+)$/m);
  if (!match) return fallback;
  // Para el menú y el <title>: sin la numeración inicial ("1. ") ni los acentos graves del código.
  return match[1].trim().replace(/^\d+(\.\d+)*\.?\s+/, '').replace(/`/g, '');
}

// Convierte la ruta de un enlace .md en la de su .html
function rewriteHref(href) {
  if (!href || /^(https?:|mailto:|#|\/)/i.test(href)) return href;
  const [path, hash] = href.split('#');
  if (!/\.md$/i.test(path)) return href;
  const converted = /(^|\/)readme\.md$/i.test(path)
    ? path.replace(/readme\.md$/i, 'index.html')
    : path.replace(/\.md$/i, '.html');
  return hash ? `${converted}#${hash}` : converted;
}

function createRenderer(headings) {
  const marked = new Marked({ gfm: true });
  marked.use({
    renderer: {
      heading({ tokens, depth, text }) {
        const inner = this.parser.parseInline(tokens);
        const id = slugify(text);
        if (depth >= 2 && depth <= 3) headings.push({ depth, id, text: text.replace(/<[^>]+>/g, '') });
        return `<h${depth} id="${id}"><a class="anchor" href="#${id}" aria-hidden="true">#</a>${inner}</h${depth}>\n`;
      },
      code({ text, lang }) {
        if (lang === 'mermaid') return `<pre class="mermaid">${escapeHtml(text)}</pre>\n`;
        const cls = lang ? ` class="language-${escapeHtml(lang)}"` : '';
        const label = lang ? `<span class="code-lang">${escapeHtml(lang)}</span>` : '';
        return `<div class="code-block">${label}<pre><code${cls}>${escapeHtml(text)}</code></pre></div>\n`;
      },
      link({ href, title, tokens }) {
        const text = this.parser.parseInline(tokens);
        const target = rewriteHref(href);
        const external = /^https?:/i.test(target) ? ' target="_blank" rel="noopener noreferrer"' : '';
        const t = title ? ` title="${escapeHtml(title)}"` : '';
        return `<a href="${escapeHtml(target)}"${t}${external}>${text}</a>`;
      },
      table(token) {
        const header = token.header
          .map((c) => `<th>${this.parser.parseInline(c.tokens)}</th>`)
          .join('');
        const rows = token.rows
          .map((r) => `<tr>${r.map((c) => `<td>${this.parser.parseInline(c.tokens)}</td>`).join('')}</tr>`)
          .join('\n');
        return `<div class="table-wrap"><table><thead><tr>${header}</tr></thead><tbody>\n${rows}\n</tbody></table></div>\n`;
      },
    },
  });
  return marked;
}

function buildNav(pages, current) {
  const sections = new Map();
  for (const page of pages) {
    const key = page.section;
    if (!sections.has(key)) sections.set(key, []);
    sections.get(key).push(page);
  }

  const currentDir = dirname(current.outputPath);
  const href = (page) => relative(currentDir, page.outputPath).split(sep).join(posix.sep);

  let html = '';
  for (const [section, items] of [...sections.entries()].sort(([a], [b]) => a.localeCompare(b))) {
    items.sort((a, b) => {
      const aIndex = basename(a.outputPath) === 'index.html' ? 0 : 1;
      const bIndex = basename(b.outputPath) === 'index.html' ? 0 : 1;
      return aIndex - bIndex || a.mdPath.localeCompare(b.mdPath);
    });
    const index = items.find((p) => basename(p.outputPath) === 'index.html');
    const heading = index ? index.title : section;
    html += `<div class="nav-section"><div class="nav-title">${escapeHtml(heading)}</div><ul>`;
    for (const item of items) {
      const active = item.outputPath === current.outputPath ? ' class="active"' : '';
      const label = basename(item.outputPath) === 'index.html' ? 'Resumen' : item.title;
      html += `<li><a${active} href="${escapeHtml(href(item))}">${escapeHtml(label)}</a></li>`;
    }
    html += '</ul></div>';
  }
  return html;
}

function template({ page, body, headings, nav, cssHref, homeHref, generated }) {
  const toc = headings.filter((h) => h.depth === 2);
  const tocHtml = toc.length
    ? `<aside class="toc"><div class="toc-title">En esta página</div><ul>${toc
        .map((h) => `<li><a href="#${h.id}">${escapeHtml(h.text)}</a></li>`)
        .join('')}</ul></aside>`
    : '';

  return `<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${escapeHtml(page.title)} · Sales Platform</title>
<link rel="stylesheet" href="${cssHref}">
</head>
<body>
<header class="topbar">
  <a class="brand" href="${homeHref}"><span class="brand-mark">S</span> Sales Platform <span class="brand-sub">Documentación técnica</span></a>
  <button class="menu-toggle" aria-label="Mostrar u ocultar el menú" onclick="document.body.classList.toggle('nav-open')">Menú</button>
</header>
<div class="layout">
  <nav class="sidebar">${nav}</nav>
  <main class="content">
    <article class="doc">
${body}
    </article>
    <footer class="footer">Generado el ${generated} desde <code>${escapeHtml(page.sourceRelative)}</code>. No editar este HTML: modifique el .md y ejecute <code>npm run build</code> en <code>tools/docs</code>.</footer>
  </main>
  ${tocHtml}
</div>
<script type="module">
  const diagrams = document.querySelectorAll('pre.mermaid');
  if (diagrams.length) {
    try {
      const { default: mermaid } = await import('https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs');
      const dark = window.matchMedia('(prefers-color-scheme: dark)').matches;
      mermaid.initialize({ startOnLoad: false, theme: dark ? 'dark' : 'default' });
      await mermaid.run({ nodes: diagrams });
    } catch (e) {
      diagrams.forEach(d => d.classList.add('mermaid-offline'));
    }
  }
</script>
</body>
</html>
`;
}

async function main() {
  await stat(docsRoot);
  const files = (await listMarkdown(docsRoot)).sort();
  const generated = new Date().toLocaleDateString('es-ES', { year: 'numeric', month: 'long', day: 'numeric' });

  const pages = [];
  for (const mdPath of files) {
    const markdown = await readFile(mdPath, 'utf8');
    const relativeDir = relative(docsRoot, dirname(mdPath));
    pages.push({
      mdPath,
      markdown,
      outputPath: outputPathFor(mdPath),
      title: titleOf(markdown, basename(mdPath, '.md')),
      section: relativeDir === '' ? '' : relativeDir.split(sep)[0],
      sourceRelative: relative(join(docsRoot, '..'), mdPath).split(sep).join(posix.sep),
    });
  }

  for (const page of pages) {
    const headings = [];
    const body = createRenderer(headings).parse(page.markdown);
    const outDir = dirname(page.outputPath);
    const cssHref = relative(outDir, join(docsRoot, 'assets', 'estilo.css')).split(sep).join(posix.sep);
    const homeHref = relative(outDir, join(docsRoot, 'index.html')).split(sep).join(posix.sep);
    const html = template({
      page,
      body,
      headings,
      nav: buildNav(pages, page),
      cssHref,
      homeHref,
      generated,
    });
    await writeFile(page.outputPath, html, 'utf8');
  }

  console.log(`Documentación generada: ${pages.length} páginas.`);
}

main().catch((error) => {
  console.error(error);
  process.exit(1);
});
