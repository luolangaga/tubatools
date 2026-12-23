// 生成站点文档清单、懒加载搜索索引、Worker 合法路由清单，以及 robots.txt / sitemap.xml 内容
// 由 vite.config.ts 的 buildStart / generateBundle 自动调用，也可独立执行：node scripts/site-data.mjs
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { pageSeoZh } from '../src/site/seoData.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const docsDir = path.join(root, 'src', 'docs');
const SITE_ORIGIN = 'https://tubawinui3.cn';

export const SITE_ROUTES = [
  { path: '/', name: 'home', priority: '1.0', changefreq: 'weekly' },
  { path: '/download', name: 'download', priority: '0.9', changefreq: 'daily' },
  { path: '/features', name: 'features', priority: '0.8', changefreq: 'weekly' },
  { path: '/why', name: 'why', priority: '0.8', changefreq: 'monthly' },
  { path: '/ranking', name: 'ranking', priority: '0.7', changefreq: 'daily' },
  { path: '/latency', name: 'latency', priority: '0.6', changefreq: 'weekly' },
  { path: '/mushroom', name: 'mushroom', priority: '0.6', changefreq: 'monthly' },
  { path: '/sponsors', name: 'sponsors', priority: '0.5', changefreq: 'monthly' },
  { path: '/about', name: 'about', priority: '0.5', changefreq: 'monthly' }
];

export const DOC_CATEGORY_ORDER = ['guide', 'tools', 'tutorials', 'dev'];

const DEV_TITLES_FALLBACK = {
  index: '开发者文档索引',
  'app-entry': '应用入口与启动流程',
  'main-window': '主窗口架构',
  'tool-catalog': '工具目录服务',
  'hardware-info': '硬件信息服务',
  'lite-monitor': '实时监控服务',
  'builtin-tools': '内置工具系统',
  models: '数据模型',
  'services-api': '服务层 API 参考',
  pages: '页面与导航'
};

const stripFrontmatter = (raw) => {
  const match = /^---\r?\n([\s\S]*?)\r?\n---\r?\n?/.exec(raw);
  return {
    fm: match ? match[1] : '',
    body: match ? raw.slice(match[0].length) : raw
  };
};

const parseFmField = (fm, field) => {
  if (!fm) return '';
  const re = new RegExp(`^${field}:\\s*(.+)$`, 'm');
  const m = re.exec(fm);
  return m ? m[1].trim().replace(/^['"]|['"]$/g, '') : '';
};

const toPlainText = (md) => md
  .replace(/```[\s\S]*?```/g, ' ')
  .replace(/`([^`]*)`/g, '$1')
  .replace(/!\[[^\]]*\]\([^)]*\)/g, ' ')
  .replace(/\[([^\]]*)\]\([^)]*\)/g, '$1')
  .replace(/:::+\s*\w*[^\n]*/g, ' ')
  .replace(/^#{1,6}\s+/gm, '')
  .replace(/<[^>]+>/g, ' ')
  .replace(/[>|\-*_~:]{1,}/g, ' ')
  .replace(/\s+/g, ' ')
  .trim();

export function collectSiteData() {
  const categories = [];
  const searchDocs = [];
  const docUrls = [];

  for (const cat of DOC_CATEGORY_ORDER) {
    const catDir = path.join(docsDir, cat);
    const files = [];
    if (fs.existsSync(catDir)) {
      for (const entry of fs.readdirSync(catDir).filter(f => f.endsWith('.md')).sort()) {
        const slug = entry.slice(0, -3);
        const raw = fs.readFileSync(path.join(catDir, entry), 'utf8');
        const { fm, body } = stripFrontmatter(raw);
        const fullTitle = parseFmField(fm, 'title') || DEV_TITLES_FALLBACK[slug] || slug;
        const title = fullTitle.split('——')[0].trim() || slug;
        const description = parseFmField(fm, 'description') || `图吧工具箱CE文档：${title}`;
        const h1Match = /^\s*#\s+(.+)$/m.exec(body);
        const plain = toPlainText(body).slice(0, 12000);

        files.push({ file: slug, title, description });
        searchDocs.push({ cat, file: slug, title, text: plain });
        docUrls.push({
          url: `${SITE_ORIGIN}/${cat}/${slug}`,
          title: `${title} - 图吧工具箱CE文档`,
          lastmod: (() => {
            try { return fs.statSync(path.join(catDir, entry)).mtime.toISOString().slice(0, 10); }
            catch { return new Date().toISOString().slice(0, 10); }
          })(),
          priority: cat === 'guide' ? '0.7' : '0.6'
        });
      }
    }
    if (files.length) categories.push({ id: cat, files });
  }

  // 文档排序约定：guide 默认把 getting-started 排最前；dev 把 index 排最前；其余按字母序稳定排列
  for (const cat of categories) {
    const preferred = cat.id === 'guide' ? 'getting-started' : cat.id === 'dev' ? 'index' : null;
    if (!preferred) continue;
    cat.files.sort((a, b) => {
      if (a.file === preferred) return -1;
      if (b.file === preferred) return 1;
      return a.file.localeCompare(b.file, 'zh-CN');
    });
  }

  const legalDocs = [];
  const docMeta = {};
  for (const cat of categories) {
    for (const f of cat.files) {
      legalDocs.push(`${cat.id}/${f.file}`);
      docMeta[`${cat.id}/${f.file}`] = {
        title: `${f.title} — 图吧工具箱CE文档`,
        description: f.description
      };
    }
  }

  const pageMeta = {};
  for (const r of SITE_ROUTES) {
    const pair = pageSeoZh[r.name];
    if (pair) pageMeta[r.path] = { title: pair[0], description: pair[1] };
  }
  if (pageSeoZh.thanks) pageMeta['/download/thanks'] = { title: pageSeoZh.thanks[0], description: pageSeoZh.thanks[1] };

  return {
    manifest: { categories },
    searchIndex: searchDocs,
    routesJson: {
      pages: SITE_ROUTES.map(r => r.path),
      docs: legalDocs,
      meta: pageMeta,
      docMeta
    },
    sitemapEntries: [
      ...SITE_ROUTES.map(r => ({
        url: `${SITE_ORIGIN}${r.path === '/' ? '/' : r.path}`,
        changefreq: r.changefreq,
        priority: r.priority,
        lastmod: new Date().toISOString().slice(0, 10)
      })),
      ...docUrls
    ]
  };
}

export function buildRobotsTxt() {
  return [
    'User-agent: *',
    'Allow: /',
    'Disallow: /api/',
    'Disallow: /download/thanks',
    '',
    `Sitemap: ${SITE_ORIGIN}/sitemap.xml`,
    ''
  ].join('\n');
}

export function buildSitemapXml(entries) {
  const urls = entries.map(e => `  <url>
    <loc>${e.url}</loc>
    <lastmod>${e.lastmod}</lastmod>
    <changefreq>${e.changefreq}</changefreq>
    <priority>${e.priority}</priority>
  </url>`).join('\n');
  return `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${urls}\n</urlset>\n`;
}

export function writeGeneratedSiteData() {
  const data = collectSiteData();
  const genDir = path.join(root, 'src', 'site', 'generated');
  fs.mkdirSync(genDir, { recursive: true });
  fs.writeFileSync(path.join(genDir, 'docsManifest.json'), JSON.stringify(data.manifest, null, 2) + '\n', 'utf8');
  fs.writeFileSync(path.join(genDir, 'searchIndexData.json'), JSON.stringify(data.searchIndex) + '\n', 'utf8');

  const workerDir = path.join(root, 'worker');
  fs.mkdirSync(workerDir, { recursive: true });
  fs.writeFileSync(path.join(workerDir, 'routes.json'), JSON.stringify(data.routesJson, null, 2) + '\n', 'utf8');
  return data;
}

// 支持独立运行
if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) {
  const d = writeGeneratedSiteData();
  console.log(`Generated docs manifest (${d.manifest.categories.reduce((s, c) => s + c.files.length, 0)} docs), search index, worker routes.`);
}
