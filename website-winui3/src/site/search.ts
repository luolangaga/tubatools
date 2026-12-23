import { t } from './i18n';
import { getDocCategories } from './services/docsService';

export interface SearchItem {
  id: string;
  title: string;
  subtitle: string;
  categoryLabel: string;
  path: string;
  glyph: string;
  group: 'page' | 'doc';
  score: number;
  snippet?: string;
}

interface RawSearchDoc {
  cat: string;
  file: string;
  title: string;
  text: string;
}

let cachedRawDocs: RawSearchDoc[] | null = null;
let loadingPromise: Promise<RawSearchDoc[]> | null = null;

export function preloadSearchIndex(): Promise<RawSearchDoc[]> {
  if (cachedRawDocs) return Promise.resolve(cachedRawDocs);
  if (loadingPromise) return loadingPromise;
  loadingPromise = import('./generated/searchIndexData.json')
    .then(m => {
      cachedRawDocs = (m.default || m) as RawSearchDoc[];
      return cachedRawDocs;
    })
    .catch(() => [])
    .finally(() => { loadingPromise = null; });
  return loadingPromise;
}

function getStaticPages(): Array<{ title: string; desc: string; path: string; glyph: string }> {
  return [
    { title: t('nav.home'), desc: t('search.desc-home'), path: '/', glyph: '\ue80f' },
    { title: t('nav.download'), desc: t('search.desc-download'), path: '/download', glyph: '\ue896' },
    { title: t('nav.features'), desc: t('search.desc-features'), path: '/features', glyph: '\ue8a9' },
    { title: t('nav.why'), desc: t('search.desc-why'), path: '/why', glyph: '\ue7a7' },
    { title: t('nav.ranking'), desc: t('search.desc-ranking'), path: '/ranking', glyph: '\ue9d2' },
    { title: t('nav.latency'), desc: t('search.desc-latency'), path: '/latency', glyph: '\ue767' },
    { title: t('nav.mushroom'), desc: t('search.desc-mushroom'), path: '/mushroom', glyph: '\ue738' },
    { title: t('nav.about'), desc: t('search.desc-about'), path: '/about', glyph: '\ue946' },
    { title: t('nav.sponsors'), desc: t('search.desc-sponsors'), path: '/sponsors', glyph: '\ue707' }
  ];
}

function makeSnippet(text: string, query: string, radius = 28): string {
  const idx = text.toLowerCase().indexOf(query.toLowerCase());
  if (idx < 0) return text.slice(0, radius * 2);
  const start = Math.max(0, idx - radius);
  const end = Math.min(text.length, idx + query.length + radius);
  return `${start > 0 ? '…' : ''}${text.slice(start, end)}${end < text.length ? '…' : ''}`;
}

export function searchSite(query: string, limit = 16): SearchItem[] {
  const q = query.trim().toLowerCase();
  const pages = getStaticPages();
  const cats = getDocCategories();
  const results: SearchItem[] = [];

  if (!q) {
    // 默认推荐：常用页面 + 入门文档
    const popularPaths = ['/', '/download', '/features', '/ranking'];
    for (const p of pages.filter(p => popularPaths.includes(p.path))) {
      results.push({
        id: `page:${p.path}`,
        title: p.title,
        subtitle: p.desc,
        categoryLabel: t('search.group-page'),
        path: p.path,
        glyph: p.glyph,
        group: 'page',
        score: 1
      });
    }
    for (const c of cats) {
      for (const f of c.files.slice(0, c.id === 'guide' ? 3 : 1)) {
        results.push({
          id: `doc:${c.id}/${f.file}`,
          title: f.title,
          subtitle: c.title,
          categoryLabel: c.title,
          path: f.path,
          glyph: c.icon,
          group: 'doc',
          score: 0.5
        });
      }
    }
    return results.slice(0, limit);
  }

  for (const p of pages) {
    const titleHit = p.title.toLowerCase().includes(q);
    const descHit = p.desc.toLowerCase().includes(q);
    if (titleHit || descHit) {
      results.push({
        id: `page:${p.path}`,
        title: p.title,
        subtitle: p.desc,
        categoryLabel: t('search.group-page'),
        path: p.path,
        glyph: p.glyph,
        group: 'page',
        score: (titleHit ? 10 : 4) + (p.title.toLowerCase() === q ? 5 : 0)
      });
    }
  }

  const catTitleMap = new Map(cats.map(c => [c.id, c]));
  const docTitles = new Map<string, { icon: string; catTitle: string }>();
  for (const c of cats) {
    for (const f of c.files) docTitles.set(`${c.id}/${f.file}`, { icon: c.icon, catTitle: c.title });
  }

  if (cachedRawDocs) {
    for (const d of cachedRawDocs) {
      const titleLower = d.title.toLowerCase();
      const textLower = d.text.toLowerCase();
      const titleHit = titleLower.includes(q);
      const textIdx = textLower.indexOf(q);
      if (!titleHit && textIdx < 0) continue;
      const meta = catTitleMap.get(d.cat);
      const known = docTitles.get(`${d.cat}/${d.file}`);
      results.push({
        id: `doc:${d.cat}/${d.file}`,
        title: d.title,
        subtitle: known?.catTitle || meta?.title || d.cat,
        categoryLabel: known?.catTitle || meta?.title || d.cat,
        path: `/${d.cat}/${d.file}`,
        glyph: known?.icon || meta?.icon || '\ue8a5',
        group: 'doc',
        score: titleHit ? (titleLower === q ? 12 : 8) : 2,
        snippet: titleHit ? undefined : makeSnippet(d.text, q)
      });
    }
  } else {
    // 全文索引尚未就绪时先用文档标题匹配
    for (const c of cats) {
      for (const f of c.files) {
        if (!f.title.toLowerCase().includes(q) && !f.description.toLowerCase().includes(q)) continue;
        results.push({
          id: `doc:${c.id}/${f.file}`,
          title: f.title,
          subtitle: c.title,
          categoryLabel: c.title,
          path: f.path,
          glyph: c.icon,
          group: 'doc',
          score: f.title.toLowerCase().includes(q) ? 8 : 2
        });
      }
    }
  }

  results.sort((a, b) => b.score - a.score || a.title.length - b.title.length);
  return results.slice(0, limit);
}
