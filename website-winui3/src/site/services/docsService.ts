import docsManifest from '../generated/docsManifest.json';
import { t } from '../i18n';

export interface DocMeta {
  file: string;
  title: string;
  description: string;
  path: string;
}

export interface DocCategoryMeta {
  id: string;
  title: string;
  icon: string;
  files: DocMeta[];
}

const CAT_META: Record<string, { icon: string; labelKey: string; devTitles?: Record<string, string> }> = {
  guide: { icon: '\ue8a5', labelKey: 'docs.cat-guide' },
  tools: { icon: '\ue8b0', labelKey: 'docs.cat-tools' },
  tutorials: { icon: '\ue756', labelKey: 'docs.cat-tutorials' },
  dev: {
    icon: '\ue7a6',
    labelKey: 'docs.cat-dev'
  }
};

const devTitleMap: Record<string, { zh: string; en: string }> = {
  index: { zh: '开发者文档索引', en: 'Developer Docs Index' },
  plugin: { zh: '插件开发（API v2）', en: 'Plugin Development (API v2)' },
  'app-entry': { zh: '应用入口与启动流程', en: 'App Entry & Startup' },
  'main-window': { zh: '主窗口架构', en: 'Main Window Architecture' },
  'tool-catalog': { zh: '工具目录服务', en: 'Tool Catalog Service' },
  'hardware-info': { zh: '硬件信息服务', en: 'Hardware Info Service' },
  'lite-monitor': { zh: '实时监控服务', en: 'Live Monitor Service' },
  'builtin-tools': { zh: '内置工具系统', en: 'Built-in Tools System' },
  models: { zh: '数据模型', en: 'Data Models' },
  'services-api': { zh: '服务层 API 参考', en: 'Services API Reference' },
  pages: { zh: '页面与导航', en: 'Pages & Navigation' }
};

export function getDocCategories(): DocCategoryMeta[] {
  const zh = t('nav.home') === '首页';
  return (docsManifest.categories as Array<{ id: string; files: Array<{ file: string; title: string; description: string }> }>)
    .filter(cat => cat.files.length > 0)
    .map(cat => {
      const meta = CAT_META[cat.id] || { icon: '\ue8a5', labelKey: 'docs.cat-guide' };
      return {
        id: cat.id,
        title: t(meta.labelKey),
        icon: meta.icon,
        files: cat.files.map(f => {
          const customDev = cat.id === 'dev' && devTitleMap[f.file]
            ? (zh ? devTitleMap[f.file].zh : devTitleMap[f.file].en)
            : null;
          return {
            file: f.file,
            title: customDev || f.title,
            description: f.description,
            path: `/${cat.id}/${f.file}`
          };
        })
      };
    });
}

export function findDocByPath(cat: string, file: string): DocMeta | null {
  for (const category of getDocCategories()) {
    if (category.id !== cat) continue;
    const found = category.files.find(f => f.file === file);
    return found || null;
  }
  return null;
}

export function getDefaultDocForCategory(cat: string): string | null {
  const found = (docsManifest.categories as Array<{ id: string; files: Array<{ file: string }> }>)
    .find(c => c.id === cat);
  return found?.files?.[0] ? `${cat}/${found.files[0].file}` : null;
}

export function getAdjacentDocs(cat: string, file: string): { prev: DocMeta | null; next: DocMeta | null } {
  const cats = getDocCategories();
  const flat: DocMeta[] = cats.flatMap(c => c.files);
  const idx = flat.findIndex(d => d.path === `/${cat}/${file}`);
  if (idx < 0) return { prev: null, next: null };
  return {
    prev: idx > 0 ? flat[idx - 1] : null,
    next: idx < flat.length - 1 ? flat[idx + 1] : null
  };
}
