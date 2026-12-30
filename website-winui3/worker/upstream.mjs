/**
 * 上游数据源共享逻辑：Cloudflare Worker 与 Vite 本地 dev 中间件共用，保证两端返回结构一致。
 */

import projectStatsSnapshot from '../src/site/generated/projectStats.json' with { type: 'json' };

export const GH_OWNER = 'luolangaga';
export const GH_REPO = 'tubatools';
export const GC_OWNER = 'luolangaga';
export const GC_REPO = 'tubatool';

const WEB_API =
  `https://web-api.gitcode.com/api/v2/projects/${encodeURIComponent(GC_OWNER)}%2F${GC_REPO}/releases` +
  `?repoId=${encodeURIComponent(GC_OWNER)}%252F${GC_REPO}&page=1&per_page=100`;

const TOKEN_API = `https://api.gitcode.com/api/v5/repos/${GC_OWNER}/${GC_REPO}/releases?per_page=100&direction=desc`;

const UA = 'TubaWinUi3-Site/1.0 (+https://tubawinui3.cn)';

/** web-api 发行版对象 → 官方 v5 API 兼容结构 */
export function normalizeWebApi(payload) {
  const content = Array.isArray(payload?.content) ? payload.content : [];

  const releases = content
    .filter(r => r && r.tag_name)
    .map(r => ({
      tag_name: r.tag_name,
      name: r.name || r.tag_name,
      body: r.description || '',
      draft: false,
      prerelease: Boolean(r.prerelease ?? r.pre_release ?? /preview|beta|alpha|rc/i.test(r.tag_name || '')),
      created_at: r.created_at || '',
      published_at: r.created_at || '',
      assets: (Array.isArray(r.assets?.links) ? r.assets.links : []).map(l => ({
        name: l.name,
        size: (Number(l.size) || 0) * 1024, // web-api 的 size 单位是 KB，归一化为字节
        browser_download_url: l.url,
        sha256: l.sha256 || null,
        type: 'asset',
      })),
    }));

  releases.sort((a, b) => Date.parse(b.published_at || 0) - Date.parse(a.published_at || 0));
  return releases;
}

export function pickLatest(releases) {
  if (!Array.isArray(releases) || releases.length === 0) return null;
  return releases.reduce((newest, r) =>
    (Date.parse(r.published_at || r.created_at || 0) || 0) >
    (Date.parse(newest.published_at || newest.created_at || 0) || 0) ? r : newest
  );
}

export async function loadGitCodeFromToken(env) {
  const resp = await fetch(TOKEN_API, {
    headers: {
      Accept: 'application/json',
      Authorization: `Bearer ${env.GITCODE_TOKEN}`,
      'PRIVATE-TOKEN': env.GITCODE_TOKEN,
    },
    signal: AbortSignal.timeout(8000),
  });
  if (!resp.ok) throw new Error(`token api ${resp.status}`);
  const data = await resp.json();
  return Array.isArray(data) ? data : [];
}

export async function loadGitCodeFromWebApi() {
  const resp = await fetch(WEB_API, {
    headers: { Accept: 'application/json', 'User-Agent': UA },
    cf: { cacheTtl: 300, cacheEverything: true },
    signal: AbortSignal.timeout(8000),
  });
  if (!resp.ok) throw new Error(`web-api ${resp.status}`);
  return normalizeWebApi(await resp.json());
}

/** 从 release 正文提取某个附件名的 SHA-256（兜底：部分源只给正文哈希） */
export function extractSha256FromBody(body, assetName) {
  if (!body || !assetName) return null;
  const row = String(body).split(/\r?\n/).find(line => line.includes(assetName));
  if (!row) return null;
  const match = /\b([a-fA-F0-9]{64})\b/.exec(row);
  return match ? match[1].toLowerCase() : null;
}

function githubHeaders(token) {
  const headers = {
    Accept: 'application/vnd.github+json',
    'User-Agent': UA,
    'X-GitHub-Api-Version': '2022-11-28',
  };
  if (token) headers.Authorization = `Bearer ${token}`;
  return headers;
}

export async function loadGitHubReleases(token) {
  const all = [];
  // 分页拉取全部 release，避免只统计第一页导致下载量偏少；保护性上限 5 页（500 个）
  for (let page = 1; page <= 5; page++) {
    const resp = await fetch(`https://api.github.com/repos/${GH_OWNER}/${GH_REPO}/releases?per_page=100&page=${page}`, {
      headers: githubHeaders(token),
      cf: { cacheTtl: 600, cacheEverything: true },
      signal: AbortSignal.timeout(8000),
    });
    if (!resp.ok) throw new Error(`github releases ${resp.status}`);
    const data = await resp.json();
    const batch = Array.isArray(data) ? data : [];
    all.push(...batch);
    if (batch.length < 100) break;
  }
  return all;
}

/** 为每条 release 的 assets 补齐 sha256（GitHub API 部分版本在 digest 字段，或正文哈希表） */
export function enrichGithubAssets(releases) {
  return (releases || []).map(r => ({
    ...r,
    assets: (r.assets || []).map(a => {
      const digestHash = typeof a.digest === 'string' && a.digest.startsWith('sha256:')
        ? a.digest.slice(7).toLowerCase()
        : null;
      const sha256 = a.sha256 || digestHash || extractSha256FromBody(r.body, a.name);
      return { ...a, sha256 };
    }),
  }));
}

async function fetchGitHubStars(token) {
  // 优先官方 REST API，限流 403 时回退解析仓库主页 HTML 中的 stargazerCount
  try {
    const resp = await fetch(`https://api.github.com/repos/${GH_OWNER}/${GH_REPO}`, {
      headers: githubHeaders(token),
      cf: { cacheTtl: 3600, cacheEverything: true },
      signal: AbortSignal.timeout(6000),
    });
    if (resp.ok) {
      const data = await resp.json();
      if (Number.isFinite(data?.stargazers_count) && data.stargazers_count > 0) {
        return data.stargazers_count;
      }
    }
  } catch {
    /* fallback below */
  }

  try {
    const resp = await fetch(`https://github.com/${GH_OWNER}/${GH_REPO}`, {
      headers: { 'User-Agent': UA },
      cf: { cacheTtl: 3600, cacheEverything: true },
      signal: AbortSignal.timeout(6000),
    });
    if (resp.ok) {
      const html = await resp.text();
      const m = /"stargazerCount"\s*:\s*(\d+)/.exec(html)
        || /aria-label="([0-9,]+)\s+(?:users\s+)?starred/i.exec(html);
      if (m) {
        const n = Number(m[1].replace(/,/g, ''));
        if (Number.isFinite(n) && n > 0) return n;
      }
    }
  } catch {
    /* use fallback */
  }
  return projectStatsSnapshot.stars || 0;
}

async function fetchGitCodeDownloads() {
  try {
    const resp = await fetch(`https://api.gitcode.com/api/v5/repos/${GC_OWNER}/${GC_REPO}/download_statistics?direction=desc`, {
      headers: { Accept: 'application/json', 'User-Agent': UA },
      cf: { cacheTtl: 3600, cacheEverything: true },
      signal: AbortSignal.timeout(6000),
    });
    if (resp.ok) {
      const data = await resp.json();
      const n = Number(data?.download_statistics_history_total);
      if (Number.isFinite(n) && n > 0) return n;
    }
  } catch {
    /* fallback */
  }
  return projectStatsSnapshot.gitcodeDownloads || 0;
}

async function fetchLatestReleaseVersion(token, releasesCache, isFallbackSnapshot) {
  try {
    const resp = await fetch(`https://api.github.com/repos/${GH_OWNER}/${GH_REPO}/releases/latest`, {
      headers: githubHeaders(token),
      cf: { cacheTtl: 600, cacheEverything: true },
      signal: AbortSignal.timeout(6000),
    });
    if (resp.ok) {
      const data = await resp.json();
      if (data?.tag_name && !data.draft && !data.prerelease) {
        return String(data.tag_name).replace(/^v/i, '');
      }
    }
  } catch {
    /* fallback below */
  }
  if (!isFallbackSnapshot && Array.isArray(releasesCache) && releasesCache.length) {
    const latest = pickLatest(releasesCache.filter(r => !r?.prerelease && !r?.draft));
    if (latest?.tag_name) return String(latest.tag_name).replace(/^v/i, '');
  }
  return projectStatsSnapshot.version;
}

/** 从 raw.githubusercontent.com（CDN 无 REST API 限流）实时读取目录元数据与内置工具注册表 */
async function fetchRawRepoFile(path) {
  try {
    const resp = await fetch(`https://raw.githubusercontent.com/${GH_OWNER}/${GH_REPO}/master/${path}`, {
      headers: { 'User-Agent': UA },
      cf: { cacheTtl: 1800, cacheEverything: true },
      signal: AbortSignal.timeout(6000),
    });
    if (resp.ok) return await resp.text();
  } catch {
    /* fallback */
  }
  return null;
}

async function fetchToolStats() {
  const [toolsRaw, registryRaw] = await Promise.all([
    fetchRawRepoFile('TubaWinUi3.WinUI3/Metadata/tools.json'),
    fetchRawRepoFile('TubaWinUi3.WinUI3/Services/BuiltinToolRegistry.cs'),
  ]);

  let bundled = 0;
  let placedBuiltin = 0;
  if (toolsRaw) {
    try {
      const parsed = JSON.parse(toolsRaw);
      const list = Array.isArray(parsed?.tools) ? parsed.tools : [];
      for (const item of list) {
        if (item && String(item.builtin || '').trim()) placedBuiltin++;
        else bundled++;
      }
    } catch {
      /* ignore malformed json */
    }
  }

  let registryBuiltin = 0;
  if (registryRaw) {
    const m = /RegisterDefaults\(\)\s*\{([\s\S]*?)\n\s*\}/.exec(registryRaw);
    if (m) {
      registryBuiltin = (m[1].match(/Register\(new\s+\w+\(\)\)/g) || []).length;
    }
  }

  const bundledTools = bundled > 0 ? bundled : projectStatsSnapshot.bundledTools;
  const builtinCandidate = registryBuiltin > 0 ? registryBuiltin : placedBuiltin;
  const builtinTools = builtinCandidate > 0 ? builtinCandidate : projectStatsSnapshot.builtinTools;

  return {
    bundledTools,
    builtinTools,
    totalTools: bundledTools + builtinTools,
  };
}

/** 聚合并一次返回 stars、累计下载量、最新版本与工具条目统计，前端不再直连第三方受限接口 */
export async function loadSiteStats(releasesCache, options = {}) {
  const token = options?.token || undefined;
  const isFallbackSnapshot = Boolean(options?.isFallbackSnapshot);

  const [stars, gcDownloads, ghReleases, version, toolStats] = await Promise.all([
    fetchGitHubStars(token),
    fetchGitCodeDownloads(),
    releasesCache ? Promise.resolve(releasesCache) : loadGitHubReleases(token).catch(() => null),
    fetchLatestReleaseVersion(token, releasesCache, isFallbackSnapshot),
    fetchToolStats(),
  ]);

  let ghDownloads = projectStatsSnapshot.githubDownloads || 0;
  if (!isFallbackSnapshot && Array.isArray(ghReleases) && ghReleases.length) {
    const sum = ghReleases.reduce((acc, r) => {
      if (r?.draft) return acc;
      const assets = Array.isArray(r?.assets) ? r.assets : [];
      return acc + assets.reduce((s, a) => s + Number(a?.download_count ?? 0), 0);
    }, 0);
    if (sum > 0) ghDownloads = sum;
  }

  const safeStars = stars > 0 ? stars : (projectStatsSnapshot.stars || 0);
  const safeGc = gcDownloads > 0 ? gcDownloads : (projectStatsSnapshot.gitcodeDownloads || 0);

  return {
    stars: safeStars,
    gitcodeDownloads: safeGc,
    githubDownloads: ghDownloads,
    downloads: safeGc + ghDownloads,
    version,
    bundledTools: toolStats.bundledTools,
    builtinTools: toolStats.builtinTools,
    totalTools: toolStats.totalTools,
    updatedAt: new Date().toISOString(),
  };
}

const PLUGIN_REPO = 'tubatoolsPlugin';

function decodeContentsBase64Node(payload) {
  if (!payload || typeof payload.content !== 'string') throw new Error('missing base64 content');
  if (String(payload.encoding || 'base64') === 'base64') {
    const cleaned = String(payload.content).replace(/[\r\n]/g, '');
    const bytes = Uint8Array.from(atob(cleaned), ch => ch.charCodeAt(0));
    return new TextDecoder('utf-8').decode(bytes);
  }
  return String(payload.content);
}

function isValidLeaderboard(data) {
  if (!data || typeof data !== 'object') return false;
  if (Array.isArray(data.reports)) return true;
  return Array.isArray(data?.leaderboards?.gaming);
}

export async function loadLeaderboardData() {
  const urls = [
    `https://raw.githubusercontent.com/${GH_OWNER}/${PLUGIN_REPO}/main/leaderboard.json`,
    `https://api.github.com/repos/${GH_OWNER}/${PLUGIN_REPO}/contents/leaderboard.json`,
    `https://api.gitcode.com/api/v5/repos/${GH_OWNER}/${PLUGIN_REPO}/contents/leaderboard.json`,
  ];
  let lastErr = new Error('no leaderboard source');
  for (const url of urls) {
    try {
      const resp = await fetch(url, {
        headers: { Accept: url.includes('api.github') ? 'application/vnd.github+json' : 'application/json, */*', 'User-Agent': UA },
        signal: AbortSignal.timeout(10000),
      });
      if (!resp.ok) throw new Error(`HTTP ${resp.status}`);
      const text = await resp.text();
      let data;
      if (url.includes('/contents/')) {
        data = JSON.parse(decodeContentsBase64Node(JSON.parse(text)));
      } else {
        data = JSON.parse(text);
      }
      if (isValidLeaderboard(data)) return data;
      lastErr = new Error('invalid leaderboard schema');
    } catch (err) {
      lastErr = err;
    }
  }
  throw lastErr;
}

/** 静态兜底快照：基于实测 v2.0.0 正式版文件大小与 SHA-256，上游全挂时仍提供真实可下载包 */
export function getFallbackReleases() {
  const baseGh = `https://github.com/${GH_OWNER}/${GH_REPO}/releases/download/v2.0.0`;
  return [
    {
      tag_name: 'v2.0.0',
      name: 'v2.0.0',
      body: 'Tuba Toolbox CE 2.0.0 正式版（快照兜底数据）',
      published_at: '2026-12-18T00:00:00Z',
      created_at: '2026-12-18T00:00:00Z',
      prerelease: false,
      draft: false,
      html_url: `https://github.com/${GH_OWNER}/${GH_REPO}/releases/tag/v2.0.0`,
      assets: [
        { name: 'TubaWinUi3_Setup_2.0.0_x64.exe', size: 310885272, browser_download_url: `${baseGh}/TubaWinUi3_Setup_2.0.0_x64.exe`, sha256: '29ed4451ecfe5647c1b6258372df269a88543b3d444a9b6ae591156fbfa811e8' },
        { name: 'TubaWinUi3_Setup_2.0.0_arm64.exe', size: 302888634, browser_download_url: `${baseGh}/TubaWinUi3_Setup_2.0.0_arm64.exe`, sha256: 'd2eeb4eac88f642f581f673d0db3d8dcf4968042d6f68d045b362125d1d1f33b' },
        { name: 'TubaWinUi3_Portable_2.0.0_x64.zip', size: 408612289, browser_download_url: `${baseGh}/TubaWinUi3_Portable_2.0.0_x64.zip`, sha256: '1e0d65959657056abcc678bffbcb646062a0cdd22ef618f3d96ce4fbc4c26bb7' },
        { name: 'TubaWinUi3_Portable_2.0.0_arm64.zip', size: 400524139, browser_download_url: `${baseGh}/TubaWinUi3_Portable_2.0.0_arm64.zip`, sha256: '4a622100ff39c93905d1b0aee61b3419fa2b6f202c0968f37a7c873621154d98' },
        { name: 'TubaWinUi3_Lite_2.0.0_x64.zip', size: 219025140, browser_download_url: `${baseGh}/TubaWinUi3_Lite_2.0.0_x64.zip`, sha256: 'c6d4db8dd545a9c99faae97a33796cc5b8d7c250cd31f0d2ff1341ab100dc292' },
      ],
    },
  ];
}
