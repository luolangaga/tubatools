export const GH_OWNER: string;
export const GH_REPO: string;
export const GC_OWNER: string;
export const GC_REPO: string;

export function normalizeWebApi(payload: unknown): any[];
export function pickLatest(releases: any[]): any | null;
export function loadGitCodeFromToken(env: any): Promise<any[]>;
export function loadGitCodeFromWebApi(): Promise<any[]>;
export function extractSha256FromBody(body: string, assetName: string): string | null;
export function loadGitHubReleases(token?: string): Promise<any[]>;
export function enrichGithubAssets(releases: any[]): any[];
export function loadSiteStats(
  releasesCache?: any[] | null,
  options?: { token?: string; isFallbackSnapshot?: boolean }
): Promise<{
  stars: number;
  gitcodeDownloads: number;
  githubDownloads: number;
  downloads: number;
  version: string;
  bundledTools: number;
  builtinTools: number;
  totalTools: number;
  updatedAt: string;
}>;
export function loadLeaderboardData(): Promise<Record<string, unknown>>;
export function getFallbackReleases(): any[];
