import { ref } from 'vue';
import { projectStats } from './projectStats';

export const GH_OWNER = 'luolangaga';
export const GH_REPO = 'tubatools';
export const GC_OWNER = 'luolangaga';
export const GC_REPO = 'tubatool';

export const GITHUB_REPO_URL = `https://github.com/${GH_OWNER}/${GH_REPO}`;
export const GITCODE_REPO_URL = `https://gitcode.com/${GC_OWNER}/${GC_REPO}`;
export const QUARK_PAN_URL = 'https://pan.quark.cn/s/6bda8431fd54';
// 与主程序 SettingsPage.xaml.cs 中 StoreProductId 保持一致（实测 9pm7b56dqjxt 已 410 失效）
export const MS_STORE_URL = 'https://apps.microsoft.com/detail/9P15095X7MGB?hl=zh-cn&gl=CN';
// 实测可用的 GitHub 公益加速代理（拼接完整 github.com 文件 URL）
export const GH_ACCELERATOR = 'https://gh-proxy.com/';

export interface ReleaseAsset {
  name: string;
  size: number;
  browser_download_url: string;
  sha256?: string | null;
  download_count?: number;
}

export interface ReleaseInfo {
  tag_name: string;
  name?: string;
  body?: string;
  published_at?: string;
  created_at?: string;
  prerelease?: boolean;
  draft?: boolean;
  assets: ReleaseAsset[];
  html_url?: string;
}

export interface ReleaseBundle {
  gitcodeReleases: ReleaseInfo[];
  githubReleases: ReleaseInfo[];
  primaryRelease: ReleaseInfo | null;
  version: string;
  publishedAt: string;
  loading: boolean;
  loaded: boolean;
}

export interface SiteStats {
  stars: number;
  downloads: number;
  gitcodeDownloads: number;
  githubDownloads: number;
  version?: string;
  bundledTools?: number;
  builtinTools?: number;
  totalTools?: number;
  updatedAt?: string;
}

const CACHE_KEY = 'tubawin:release-cache:v5';
const STATS_CACHE_KEY = 'tubawin:stats-cache:v3';
const CACHE_TTL = 10 * 60 * 1000;

const SNAPSHOT_VERSION = '2.0.0';
const SNAPSHOT_TAG = `v${SNAPSHOT_VERSION}`;
const SNAPSHOT_DATE = '2026-12-18T17:38:26+08:00';
const GC_RELEASES_PAGE = `https://gitcode.com/${GC_OWNER}/${GC_REPO}/releases`;

/** 经 GitHub Releases 官方 digest 与 HTTP Content-Length 实测校准的 v2.0.0 正式版数据（直链均实测 200） */
const SNAPSHOT_ARTIFACTS: { kind: PackageKind; arch: CpuArch; name: string; size: number; sha256: string }[] = [
  { kind: 'setup', arch: 'x64', name: 'TubaWinUi3_Setup_2.0.0_x64.exe', size: 310885272, sha256: '29ed4451ecfe5647c1b6258372df269a88543b3d444a9b6ae591156fbfa811e8' },
  { kind: 'setup', arch: 'arm64', name: 'TubaWinUi3_Setup_2.0.0_arm64.exe', size: 302888634, sha256: 'd2eeb4eac88f642f581f673d0db3d8dcf4968042d6f68d045b362125d1d1f33b' },
  { kind: 'portable', arch: 'x64', name: 'TubaWinUi3_Portable_2.0.0_x64.zip', size: 408612289, sha256: '1e0d65959657056abcc678bffbcb646062a0cdd22ef618f3d96ce4fbc4c26bb7' },
  { kind: 'portable', arch: 'arm64', name: 'TubaWinUi3_Portable_2.0.0_arm64.zip', size: 400524139, sha256: '4a622100ff39c93905d1b0aee61b3419fa2b6f202c0968f37a7c873621154d98' },
  { kind: 'lite', arch: 'x64', name: 'TubaWinUi3_Lite_2.0.0_x64.zip', size: 219025140, sha256: 'c6d4db8dd545a9c99faae97a33796cc5b8d7c250cd31f0d2ff1341ab100dc292' }
];

function buildSnapshotRelease(source: 'gitcode' | 'github'): ReleaseInfo {
  const isGc = source === 'gitcode';
  const page = isGc ? GC_RELEASES_PAGE : `https://github.com/${GH_OWNER}/${GH_REPO}/releases`;
  return {
    tag_name: SNAPSHOT_TAG,
    name: '图吧工具箱 CE v2.0.0 正式版',
    body: '',
    prerelease: false,
    draft: false,
    published_at: SNAPSHOT_DATE,
    created_at: SNAPSHOT_DATE,
    html_url: `${page}/tag/${SNAPSHOT_TAG}`,
    assets: SNAPSHOT_ARTIFACTS.map(a => ({
      name: a.name,
      size: a.size,
      sha256: a.sha256,
      browser_download_url: isGc
        ? `https://gitcode.com/${GC_OWNER}/${GC_REPO}/releases/download/${SNAPSHOT_TAG}/${a.name}`
        : `https://github.com/${GH_OWNER}/${GH_REPO}/releases/download/${SNAPSHOT_TAG}/${a.name}`
    }))
  };
}

/** 上游（如 GitCode 列表接口）未给 size/sha256 时，仅在版本号严格等于实测快照版本时按同名文件补齐 */
function enrichWithSnapshot(list: ReleaseInfo[], source: 'gitcode' | 'github'): ReleaseInfo[] {
  return list.map(r => {
    const ver = (r.tag_name || '').replace(/^v/i, '');
    const baseAssets = (r.assets || []).map(a => {
      let size = Number(a.size) || 0;
      let sha256 = (a.sha256 || '').trim().toLowerCase() || undefined;
      if (ver === SNAPSHOT_VERSION) {
        const snap = SNAPSHOT_ARTIFACTS.find(s => s.name.toLowerCase() === a.name.toLowerCase());
        if (snap) {
          if (!size) size = snap.size;
          if (!sha256) sha256 = snap.sha256;
        }
      }
      return { ...a, size, sha256: sha256 || null };
    });
    // 若列表里的正式版条目没有任何可下载安装包（例如只返回源码链接），用同版本快照补齐资产
    const hasPkg = baseAssets.some(a => /\.(exe|zip)$/i.test(a.name) && !/^tools/i.test(a.name));
    const finalAssets = hasPkg ? baseAssets : buildSnapshotRelease(source).assets;
    return { ...r, assets: finalAssets };
  });
}

export const releaseBundle = ref<ReleaseBundle>({
  gitcodeReleases: [],
  githubReleases: [],
  primaryRelease: null,
  version: projectStats.version,
  publishedAt: '',
  loading: false,
  loaded: false
});

export const siteStats = ref<SiteStats>({
  stars: projectStats.stars,
  downloads: projectStats.downloads,
  gitcodeDownloads: projectStats.gitcodeDownloads,
  githubDownloads: projectStats.githubDownloads,
  version: projectStats.version,
  bundledTools: projectStats.bundledTools,
  builtinTools: projectStats.builtinTools,
  totalTools: projectStats.totalTools
});

let releasePromise: Promise<void> | null = null;
let statsPromise: Promise<void> | null = null;

async function fetchJsonWithTimeout(url: string, timeoutMs = 8000): Promise<any | null> {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);
  try {
    const resp = await fetch(url, {
      signal: controller.signal,
      headers: { Accept: 'application/json' }
    });
    if (!resp.ok) return null;
    const type = resp.headers.get('content-type') || '';
    if (type.includes('text/html')) return null;
    return await resp.json();
  } catch {
    return null;
  } finally {
    clearTimeout(timer);
  }
}

function isNewerRelease(a?: ReleaseInfo | null, b?: ReleaseInfo | null): boolean {
  const ta = Date.parse(a?.published_at || a?.created_at || '') || 0;
  const tb = Date.parse(b?.published_at || b?.created_at || '') || 0;
  return ta >= tb;
}

function pickPrimary(gc?: ReleaseInfo, gh?: ReleaseInfo): ReleaseInfo | null {
  if (gc && gh) return isNewerRelease(gc, gh) ? gc : gh;
  return gc || gh || null;
}

function readSessionCache(key: string): any | null {
  try {
    const raw = sessionStorage.getItem(key);
    if (!raw) return null;
    const parsed = JSON.parse(raw);
    if (!parsed?.at || Date.now() - parsed.at > CACHE_TTL) return null;
    return parsed.data;
  } catch {
    return null;
  }
}

function writeSessionCache(key: string, data: unknown) {
  try {
    sessionStorage.setItem(key, JSON.stringify({ at: Date.now(), data }));
  } catch {
    /* quota */
  }
}

export async function ensureReleaseBundle(force = false): Promise<void> {
  if (!force && releaseBundle.value.loaded) return;
  if (!force && releasePromise) return releasePromise;

  const cached = !force ? readSessionCache(CACHE_KEY) : null;
  if (cached) {
    applyReleaseBundle(cached);
    // 已有缓存直接展示，后台再静默刷新最新数据
    releasePromise = fetchReleaseBundle(true).finally(() => { releasePromise = null; });
    return releasePromise;
  }

  releaseBundle.value.loading = true;
  releasePromise = fetchReleaseBundle(false).finally(() => { releasePromise = null; });
  return releasePromise;
}

async function fetchReleaseBundle(silent: boolean) {
  // 统一走同源 /api/*（Worker 边缘缓存 + stale/快照兜底），浏览器端不裸连外部 API：
  // 避免 web-api.gitcode.com 的 CORS 拦截红屏，以及校园网 NAT 共享出口触发 api.github.com 60次/小时限流。
  const [gcList, ghList] = await Promise.all([
    (async () => {
      const fromProxy = await fetchJsonWithTimeout('/api/releases');
      if (Array.isArray(fromProxy) && fromProxy.length) return fromProxy as ReleaseInfo[];
      if (fromProxy && Array.isArray((fromProxy as any).content)) {
        return (fromProxy as any).content.map((r: any) => ({
          tag_name: r.tag_name,
          name: r.name || r.tag_name,
          body: r.description || r.body || '',
          prerelease: Boolean(r.prerelease),
          published_at: r.created_at || r.published_at || '',
          created_at: r.created_at || '',
          assets: Array.isArray(r.assets) ? r.assets : []
        })) as ReleaseInfo[];
      }
      return [] as ReleaseInfo[];
    })(),
    (async () => {
      const fromProxy = await fetchJsonWithTimeout('/api/github/releases');
      if (Array.isArray(fromProxy) && fromProxy.length) return fromProxy as ReleaseInfo[];
      if (fromProxy && typeof fromProxy === 'object' && Array.isArray((fromProxy as any).assets)) {
        return [fromProxy as ReleaseInfo];
      }
      return [] as ReleaseInfo[];
    })()
  ]);

  const cleanGcAll = gcList.filter(r => !r.draft);
  const cleanGhAll = ghList.filter(r => !r.draft);
  const enrichedGc = cleanGcAll.length ? enrichWithSnapshot(cleanGcAll, 'gitcode') : [buildSnapshotRelease('gitcode')];
  const enrichedGh = cleanGhAll.length ? enrichWithSnapshot(cleanGhAll, 'github') : [buildSnapshotRelease('github')];

  const stableGc = enrichedGc.filter(r => !r.prerelease);
  const stableGh = enrichedGh.filter(r => !r.prerelease);
  const gcLatest = pickLatest(stableGc);
  const ghLatest = pickLatest(stableGh);
  const primary = pickPrimary(gcLatest || undefined, ghLatest || undefined);

  const data = {
    gitcodeReleases: enrichedGc,
    // 保留 prerelease 供预览版专区使用；正式版解析处自行过滤 !prerelease
    githubReleases: enrichedGh,
    version: primary ? primary.tag_name.replace(/^v/i, '') : SNAPSHOT_VERSION,
    publishedAt: primary ? (primary.published_at || primary.created_at || '') : SNAPSHOT_DATE
  };

  if (!silent || data.version) {
    writeSessionCache(CACHE_KEY, data);
    applyReleaseBundle(data);
  }
  releaseBundle.value.loading = false;
  releaseBundle.value.loaded = true;
}

function pickLatest(list: ReleaseInfo[]): ReleaseInfo | undefined {
  return list.reduce<ReleaseInfo | undefined>((best, item) => {
    if (!best) return item;
    return isNewerRelease(item, best) ? item : best;
  }, undefined);
}

function applyReleaseBundle(data: any) {
  const gc = Array.isArray(data.gitcodeReleases) && data.gitcodeReleases.length
    ? enrichWithSnapshot(data.gitcodeReleases.filter((r: ReleaseInfo) => !r.draft), 'gitcode')
    : [buildSnapshotRelease('gitcode')];
  const gh = Array.isArray(data.githubReleases) && data.githubReleases.length
    ? enrichWithSnapshot(data.githubReleases.filter((r: ReleaseInfo) => !r.draft), 'github')
    : [buildSnapshotRelease('github')];
  releaseBundle.value.gitcodeReleases = gc;
  releaseBundle.value.githubReleases = gh;
  const stableGc = gc.filter(r => !r.prerelease);
  const stableGh = gh.filter(r => !r.prerelease);
  const latest = pickPrimary(pickLatest(stableGc), pickLatest(stableGh));
  releaseBundle.value.version = (latest?.tag_name || `v${data.version || SNAPSHOT_VERSION}`).replace(/^v/i, '');
  releaseBundle.value.publishedAt = latest?.published_at || latest?.created_at || data.publishedAt || '';
  releaseBundle.value.primaryRelease = latest;
  releaseBundle.value.loaded = true;
}

function applySiteStatsData(data: Partial<SiteStats> | null | undefined) {
  if (!data || typeof data !== 'object') return;
  const positiveNum = (v: unknown): v is number => typeof v === 'number' && Number.isFinite(v) && v > 0;

  const next: SiteStats = { ...siteStats.value };
  if (positiveNum(data.stars)) next.stars = data.stars;
  if (positiveNum(data.gitcodeDownloads)) next.gitcodeDownloads = data.gitcodeDownloads;
  if (positiveNum(data.githubDownloads)) next.githubDownloads = data.githubDownloads;
  if (next.gitcodeDownloads + next.githubDownloads > 0) {
    next.downloads = next.gitcodeDownloads + next.githubDownloads;
  } else if (positiveNum(data.downloads)) {
    next.downloads = data.downloads;
  }
  if (typeof data.version === 'string' && data.version.trim()) {
    next.version = data.version.replace(/^v/i, '');
    projectStats.version = next.version;
  }
  if (positiveNum(data.bundledTools)) {
    next.bundledTools = data.bundledTools;
    projectStats.bundledTools = data.bundledTools;
  }
  if (positiveNum(data.builtinTools)) {
    next.builtinTools = data.builtinTools;
    projectStats.builtinTools = data.builtinTools;
  }
  if (positiveNum(data.totalTools)) {
    next.totalTools = data.totalTools;
    projectStats.totalTools = data.totalTools;
  }
  siteStats.value = next;
  projectStats.stars = next.stars;
  projectStats.downloads = next.downloads;
  projectStats.gitcodeDownloads = next.gitcodeDownloads;
  projectStats.githubDownloads = next.githubDownloads;
}

export async function ensureSiteStats(force = false): Promise<void> {
  if (!force && statsPromise) return statsPromise;

  const cached = !force ? readSessionCache(STATS_CACHE_KEY) : null;
  if (cached?.stars) {
    applySiteStatsData(cached as Partial<SiteStats>);
  }

  statsPromise = (async () => {
    try {
      const data = await fetchJsonWithTimeout('/api/site/stats', 8000);
      if (data && typeof data === 'object' && Number(data.stars) > 0) {
        applySiteStatsData(data as Partial<SiteStats>);
        writeSessionCache(STATS_CACHE_KEY, siteStats.value);
      }
    } catch {
      /* 使用 projectStats 快照值兜底 */
    }
  })().finally(() => { statsPromise = null; });

  return statsPromise;
}

export type PackageKind = 'setup' | 'portable' | 'lite';
export type CpuArch = 'x64' | 'arm64';

export interface ResolvedPackage {
  asset: ReleaseAsset | null;
  fileName: string;
  arch: CpuArch;
  /** GitCode 直链（国内首选） */
  gitcodeUrl: string;
  /** GitHub 官方直链 */
  githubUrl: string;
  /** GitHub 公益加速直链 */
  mirrorUrl: string;
  gitcodeReleaseUrl: string;
  githubReleaseUrl: string;
  /** 是否有精确匹配到安装文件（而非仅跳转 release 目录页） */
  isDirectFile: boolean;
  sizeText: string;
  sha256: string;
}

export function formatBytes(bytes: number): string {
  if (!bytes || bytes <= 0) return '';
  const mb = bytes / (1024 * 1024);
  if (mb >= 1024) return `${(mb / 1024).toFixed(2)} GB`;
  return `${mb >= 100 ? mb.toFixed(0) : mb.toFixed(1)} MB`;
}

function matchAsset(release: ReleaseInfo | null, kind: PackageKind, arch: CpuArch): ReleaseAsset | null {
  if (!release?.assets?.length) return null;
  const assets = release.assets;
  const kw = kind === 'setup' ? 'setup' : kind === 'portable' ? 'portable' : 'lite';

  const byArch = assets.find(a => {
    const n = a.name.toLowerCase();
    if (!n.endsWith('.exe') && !n.endsWith('.zip')) return false;
    const matchKind = kw === 'setup' ? (n.includes('setup') && !n.includes('lite')) : n.includes(kw);
    return matchKind && n.includes(arch.toLowerCase());
  });
  if (byArch) return byArch;

  return assets.find(a => {
    const n = a.name.toLowerCase();
    const matchKind = kw === 'setup' ? (n.includes('setup') && !n.includes('lite')) : n.includes(kw);
    return matchKind && !n.includes('arm64');
  }) || null;
}

export function resolvePackage(kind: PackageKind, arch: CpuArch): ResolvedPackage {
  const effArch: CpuArch = kind === 'lite' ? 'x64' : arch;
  const stableGc = releaseBundle.value.gitcodeReleases.filter(r => !r.prerelease);
  const stableGh = releaseBundle.value.githubReleases.filter(r => !r.prerelease);
  const gcRelease = pickLatest(stableGc) || buildSnapshotRelease('gitcode');
  const ghRelease = pickLatest(stableGh) || buildSnapshotRelease('github');

  const gcAsset = matchAsset(gcRelease, kind, effArch);
  const ghAsset = matchAsset(ghRelease, kind, effArch);

  const gcTag = gcRelease?.tag_name || SNAPSHOT_TAG;
  const ghTag = ghRelease?.tag_name || gcTag;

  // 精确直链兜底：按同一 tag（带 v 前缀）和真实命名规则构造，均实测 200
  const ext = kind === 'setup' ? 'exe' : 'zip';
  const kindLabel = kind === 'setup' ? 'Setup' : kind === 'portable' ? 'Portable' : 'Lite';
  const guessName = `TubaWinUi3_${kindLabel}_${gcTag.replace(/^v/i, '')}_${effArch}.${ext}`;

  const githubUrl = ghAsset?.browser_download_url
    || `https://github.com/${GH_OWNER}/${GH_REPO}/releases/download/${ghTag}/${guessName}`;
  const gitcodeUrl = gcAsset?.browser_download_url
    || `https://gitcode.com/${GC_OWNER}/${GC_REPO}/releases/download/${gcTag}/${guessName}`;

  const mirrorUrl = githubUrl.startsWith('https://github.com/')
    ? `${GH_ACCELERATOR}${githubUrl}`
    : gitcodeUrl;

  const chosen = gcAsset || ghAsset || null;
  const snap = SNAPSHOT_ARTIFACTS.find(s => s.kind === kind && s.arch === effArch && gcTag.toLowerCase() === SNAPSHOT_TAG.toLowerCase());
  const size = chosen?.size && chosen.size > 1024 ? chosen.size : (snap?.size || 0);
  const sha256 = ((chosen?.sha256 || snap?.sha256 || '') as string).toLowerCase();

  return {
    asset: chosen,
    fileName: chosen?.name || guessName,
    arch: effArch,
    gitcodeUrl,
    githubUrl,
    mirrorUrl,
    gitcodeReleaseUrl: `${GC_RELEASES_PAGE}/tag/${gcTag}`,
    githubReleaseUrl: `https://github.com/${GH_OWNER}/${GH_REPO}/releases/tag/${ghTag}`,
    isDirectFile: true,
    sizeText: size ? formatBytes(size) : '',
    sha256
  };
}

export function resolvePreviewPackage(arch: CpuArch): { release: ReleaseInfo | null; portableUrl: string; setupUrl: string } {
  const all = [...releaseBundle.value.gitcodeReleases, ...releaseBundle.value.githubReleases];
  const previews = all
    .filter(r => !r.draft && r.prerelease)
    .sort((a, b) => (Date.parse(b.published_at || b.created_at || '') || 0) - (Date.parse(a.published_at || a.created_at || '') || 0));
  const release = previews[0] || null;
  if (!release) return { release: null, portableUrl: '', setupUrl: '' };
  const p = matchAsset(release, 'portable', arch);
  const s = matchAsset(release, 'setup', arch);
  const fallbackPage = release.html_url || `${GC_RELEASES_PAGE}/tag/${release.tag_name}`;
  return {
    release,
    portableUrl: p?.browser_download_url || fallbackPage,
    setupUrl: s?.browser_download_url || fallbackPage
  };
}

export function formatCount(n: number): string {
  if (!n || n <= 0) return '0';
  if (n >= 1000000) return `${(n / 1000000).toFixed(2)}M`;
  if (n >= 10000) return `${(n / 1000).toFixed(1)}k`;
  return n.toLocaleString('en-US');
}
