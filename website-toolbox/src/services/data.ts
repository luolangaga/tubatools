import toolboxJson from '../data/toolbox.json';
import siteIconMap from '../data/site-icons.json';

export interface ToolLink {
  id: string;
  kind: 'external' | 'builtin';
  name: string;
  description: string;
  publisher: string;
  version: string;
  tags: string[];
  category: string;
  categories: string[];
  tutorialUrl: string;
  homepage: string;
  icon: string;
  glyph: string;
  builtinId?: string;
  dir?: string;
  downloadUrl?: string;
  wingetId?: string;
  order: number;
}

export interface ToolCategory {
  id: string;
  name: string;
  glyph: string;
  description: string;
  kind: 'external' | 'builtin';
  count: number;
}

export interface WebsiteCategory {
  name: string;
  glyph: string;
  sites: { name: string; url: string; description: string }[];
}

export interface ToolboxData {
  generatedAt: string;
  stats: { external: number; builtin: number; total: number; websites: number; categories: number };
  categories: ToolCategory[];
  tools: ToolLink[];
  websites: WebsiteCategory[];
}

export const toolboxData = toolboxJson as ToolboxData;
export const allTools = toolboxData.tools;
export const externalTools = allTools.filter((tool) => tool.kind === 'external' && Boolean(tool.homepage));
export const builtinTools = allTools.filter((tool) => tool.kind === 'builtin');
export const externalCategories = toolboxData.categories.filter((category) => category.kind === 'external');
export const builtinCategories = toolboxData.categories.filter((category) => category.kind === 'builtin');
export const websiteCategories = toolboxData.websites;

export const OFFICIAL_SITE = 'https://tubawinui3.cn';
export const DOWNLOAD_URL = 'https://tubawinui3.cn/download';
export const GITHUB_URL = 'https://github.com/luolangaga/TubaWinUi3';

export function getTool(id: string | null | undefined): ToolLink | undefined {
  if (!id) return undefined;
  return allTools.find((tool) => tool.id === id);
}

export function toolsInCategory(categoryId: string): ToolLink[] {
  return allTools.filter((tool) => tool.categories.includes(categoryId));
}

export function titleForCategory(categoryId: string): string {
  return toolboxData.categories.find((category) => category.id === categoryId)?.id ?? categoryId;
}

export function categoryOf(categoryId: string): ToolCategory | undefined {
  return toolboxData.categories.find((category) => category.id === categoryId);
}

export function searchTools(query: string): ToolLink[] {
  const keyword = query.trim().toLowerCase();
  if (!keyword) return [];
  return externalTools
    .map((tool) => {
      const haystack = [tool.name, tool.description, tool.publisher, ...(tool.tags ?? []), tool.category]
        .join(' ')
        .toLowerCase();
      const index = haystack.indexOf(keyword);
      return { tool, index };
    })
    .filter((item) => item.index >= 0)
    .sort((a, b) => a.index - b.index || a.tool.name.length - b.tool.name.length)
    .map((item) => item.tool);
}

export function faviconCandidates(url: string): string[] {
  try {
    const parsed = new URL(url);
    const host = parsed.host;
    const bare = host.replace(/^www\./, '');
    const local = (siteIconMap as Record<string, string>)[host]
      ?? (siteIconMap as Record<string, string>)[bare];
    return [
      ...(local ? [local] : []),
      `https://favicon.im/${host}?larger=true`,
      `https://icons.duckduckgo.com/ip3/${host}.ico`,
      `https://www.google.com/s2/favicons?domain=${host}&sz=64`,
      `${parsed.origin}/favicon.ico`
    ];
  } catch {
    return [];
  }
}

export function hostOf(url: string): string {
  try {
    return new URL(url).host.replace(/^www\./, '');
  } catch {
    return url;
  }
}
