export const SITE_ROUTES: string[];

export interface SiteDataInfo {
  docEntries: Array<{ cat: string; file: string; title: string; description: string }>;
  sitemapEntries: Array<{ loc: string; priority?: string; changefreq?: string }>;
  [key: string]: unknown;
}

export function collectSiteData(): SiteDataInfo;
export function writeGeneratedSiteData(): SiteDataInfo;
export function buildRobotsTxt(): string;
export function buildSitemapXml(entries: Array<{ loc: string; priority?: string; changefreq?: string }>): string;
