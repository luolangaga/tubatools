/**
 * 图吧工具箱CE 官网 Cloudflare Worker
 *
 * 职责：
 * 1. /api/* 数据代理：GitCode / GitHub Releases 与站点统计（边缘缓存 + stale 兜底，避免浏览器端限流 403）
 * 2. 静态资源分发：带 hash 的 /assets/* 一年 immutable 强缓存；视频/图片缓存与 Range 透传；安全响应头
 * 3. 页面路由与真实 404：合法 SPA 路由回退 index.html（200），未知路径返回 404.html 与 HTTP 404，
 *    缺失的静态文件（JS/CSS/图片等）返回真 404，杜绝软 404 与发版后旧 chunk 返回 HTML 导致的白屏。
 */

import routesManifest from './routes.json';
import {
  loadGitCodeFromToken,
  loadGitCodeFromWebApi,
  loadGitHubReleases,
  enrichGithubAssets,
  loadSiteStats,
  loadLeaderboardData,
  getFallbackReleases,
  pickLatest,
} from './upstream.mjs';

const FRESH_TTL = 300;
const STALE_TTL = 3600;

const CORS = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Methods': 'GET, HEAD, OPTIONS',
  'Access-Control-Allow-Headers': 'Content-Type',
};

const SECURITY_HEADERS = {
  'X-Content-Type-Options': 'nosniff',
  'Referrer-Policy': 'strict-origin-when-cross-origin',
  'X-Frame-Options': 'SAMEORIGIN',
  'Strict-Transport-Security': 'max-age=31536000; includeSubDomains',
  'Permissions-Policy': 'camera=(), microphone=(), geolocation=()',
  'Content-Security-Policy': "frame-ancestors 'self'; base-uri 'self'",
};

function jsonResponse(body, { status = 200, ttl = FRESH_TTL, source = 'edge' } = {}) {
  return new Response(JSON.stringify(body), {
    status,
    headers: {
      'Content-Type': 'application/json; charset=utf-8',
      'Cache-Control': `public, max-age=${ttl}`,
      'X-Source': source,
      ...CORS,
      ...SECURITY_HEADERS,
    },
  });
}

function withHeaders(response, extra = {}) {
  const headers = new Headers(response.headers);
  for (const [k, v] of Object.entries(SECURITY_HEADERS)) headers.set(k, v);
  for (const [k, v] of Object.entries(extra)) headers.set(k, v);
  return new Response(response.body, {
    status: response.status,
    statusText: response.statusText,
    headers,
  });
}

/** 带边缘缓存与过期兜底的通用 JSON 接口加载器 */
async function serveCachedJson(env, ctx, { freshUrl, staleUrl, load, fallback, sourceLabel, ttl = FRESH_TTL }) {
  const cache = caches.default;
  const freshKey = new Request(freshUrl, { method: 'GET' });

  const fresh = await cache.match(freshKey);
  if (fresh) {
    return withHeaders(fresh, { 'X-Cache': 'HIT', ...CORS });
  }

  try {
    const data = await load();
    if (data == null || (Array.isArray(data) && data.length === 0)) {
      throw new Error('empty payload');
    }

    const freshResp = jsonResponse(data, { source: sourceLabel, ttl });
    freshResp.headers.set('X-Cache', 'MISS');
    const staleResp = jsonResponse(data, { ttl: STALE_TTL, source: `${sourceLabel}-stale` });

    ctx.waitUntil(cache.put(freshKey, freshResp.clone()));
    ctx.waitUntil(cache.put(new Request(staleUrl), staleResp));

    return freshResp;
  } catch (err) {
    const stale = await cache.match(new Request(staleUrl));
    if (stale) {
      return withHeaders(stale, { 'X-Cache': 'STALE', ...CORS });
    }
    if (fallback !== undefined) {
      return jsonResponse(fallback, { status: 200, ttl: 60, source: 'fallback-snapshot' });
    }
    return jsonResponse({ error: String(err?.message || err) }, { status: 502, ttl: 30, source: 'error' });
  }
}

async function getGitCodeReleases(env, ctx) {
  return serveCachedJson(env, ctx, {
    freshUrl: 'https://tubawinui3.cn/__cache/gitcode-releases-fresh-v2',
    staleUrl: 'https://tubawinui3.cn/__cache/gitcode-releases-stale-v2',
    sourceLabel: env.GITCODE_TOKEN ? 'token' : 'web-api',
    load: () => (env.GITCODE_TOKEN ? loadGitCodeFromToken(env) : loadGitCodeFromWebApi()),
    fallback: getFallbackReleases(),
  });
}

async function getGitHubReleases(env, ctx) {
  return serveCachedJson(env, ctx, {
    freshUrl: 'https://tubawinui3.cn/__cache/github-releases-fresh-v2',
    staleUrl: 'https://tubawinui3.cn/__cache/github-releases-stale-v2',
    sourceLabel: 'github-api-cached',
    ttl: 600,
    load: async () => enrichGithubAssets(await loadGitHubReleases(env.GITHUB_TOKEN)),
    fallback: getFallbackReleases(),
  });
}

async function handleApi(request, env, ctx, url) {
  if (request.method !== 'GET' && request.method !== 'HEAD') {
    return new Response(JSON.stringify({ error: 'method not allowed' }), {
      status: 405,
      headers: {
        'Content-Type': 'application/json; charset=utf-8',
        'Allow': 'GET, HEAD, OPTIONS',
        'Cache-Control': 'no-store',
        ...CORS,
        ...SECURITY_HEADERS,
      },
    });
  }

  const pathname = url.pathname.replace(/\/+$/, '') || '/api';

  if (pathname === '/api/health') {
    return jsonResponse(
      { ok: true, upstream: env.GITCODE_TOKEN ? 'token' : 'web-api' },
      { ttl: 30 }
    );
  }

  if (pathname === '/api/releases') {
    return getGitCodeReleases(env, ctx);
  }

  if (pathname === '/api/releases/latest') {
    const resp = await getGitCodeReleases(env, ctx);
    if (resp.status !== 200) return resp;
    try {
      const releases = await resp.json();
      const latest = pickLatest(releases);
      if (!latest) return jsonResponse({ error: 'no releases' }, { status: 404, ttl: 30 });
      return jsonResponse(latest, { source: resp.headers.get('X-Source') || 'web-api' });
    } catch {
      return jsonResponse({ error: 'invalid payload' }, { status: 502, ttl: 30 });
    }
  }

  if (pathname === '/api/github/releases') {
    return getGitHubReleases(env, ctx);
  }

  if (pathname === '/api/github/releases/latest') {
    const resp = await getGitHubReleases(env, ctx);
    if (resp.status !== 200) return resp;
    try {
      const releases = await resp.json();
      const latest = pickLatest(releases.filter(r => !r.draft && !r.prerelease)) || pickLatest(releases);
      if (!latest) return jsonResponse({ error: 'no releases' }, { status: 404, ttl: 30 });
      return jsonResponse(latest, { source: resp.headers.get('X-Source') || 'github-api-cached' });
    } catch {
      return jsonResponse({ error: 'invalid payload' }, { status: 502, ttl: 30 });
    }
  }

  if (pathname === '/api/leaderboard') {
    return serveCachedJson(env, ctx, {
      freshUrl: 'https://tubawinui3.cn/__cache/leaderboard-fresh-v1',
      staleUrl: 'https://tubawinui3.cn/__cache/leaderboard-stale-v1',
      sourceLabel: 'leaderboard-upstream',
      ttl: 1800,
      load: loadLeaderboardData,
      fallback: { reports: [] },
    });
  }

  if (pathname === '/api/site/stats') {
    return serveCachedJson(env, ctx, {
      freshUrl: 'https://tubawinui3.cn/__cache/site-stats-fresh-v2',
      staleUrl: 'https://tubawinui3.cn/__cache/site-stats-stale-v2',
      sourceLabel: 'site-stats',
      ttl: 1800,
      load: async () => {
        let ghReleases = null;
        let isFallbackSnapshot = false;
        try {
          const ghResp = await getGitHubReleases(env, ctx);
          isFallbackSnapshot = ghResp.headers.get('X-Source') === 'fallback-snapshot';
          if (ghResp.status === 200) ghReleases = await ghResp.json();
        } catch { /* ignore */ }
        return loadSiteStats(ghReleases, { token: env.GITHUB_TOKEN, isFallbackSnapshot });
      },
    });
  }

  return jsonResponse({ error: 'not found' }, { status: 404, ttl: 0 });
}

const VALID_PAGES = new Set(routesManifest.pages || []);
const VALID_DOCS = new Set(routesManifest.docs || []);

// 分类根路径（如 /guide）→ 该分类首篇文档
const CAT_DEFAULTS = {};
for (const d of routesManifest.docs || []) {
  const [cat] = d.split('/');
  if (!CAT_DEFAULTS[cat]) CAT_DEFAULTS[cat] = d;
}

// 旧链接与分类根路径 → 目标地址（302 跳转，便于 SEO 与用户收藏兼容）
const REDIRECTS = {
  '/dmca': '/about#license',
  '/guide': CAT_DEFAULTS.guide ? `/${CAT_DEFAULTS.guide}` : '/',
  '/tools': CAT_DEFAULTS.tools ? `/${CAT_DEFAULTS.tools}` : '/',
  '/tutorials': CAT_DEFAULTS.tutorials ? `/${CAT_DEFAULTS.tutorials}` : '/',
  '/dev': CAT_DEFAULTS.dev ? `/${CAT_DEFAULTS.dev}` : '/',
};

const ASSET_EXT_RE = /\.(?:js|mjs|css|map|json|png|jpe?g|webp|gif|svg|ico|woff2?|ttf|otf|mp4|webm|mp3|ogg|wasm|txt|xml|webmanifest|pdf|zip|exe)$/i;

function isHtmlNavigation(request, url) {
  if (request.method !== 'GET' && request.method !== 'HEAD') return false;
  if (ASSET_EXT_RE.test(url.pathname)) return false;
  const accept = request.headers.get('Accept') || '';
  return accept.includes('text/html') || accept.includes('*/*') || accept === '';
}

function isValidSpaRoute(pathname) {
  const clean = pathname !== '/' && pathname.endsWith('/') ? pathname.slice(0, -1) : pathname;
  if (VALID_PAGES.has(clean)) return true;
  if (clean === '/download/thanks') return true;
  const m = /^\/(guide|tools|tutorials|dev)\/([a-zA-Z0-9_-]+)$/.exec(clean);
  if (m) return VALID_DOCS.has(`${m[1]}/${m[2]}`);
  return false;
}

function escapeHtml(str) {
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/"/g, '&quot;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;');
}

function replaceMetaAttr(html, attrName, attrVal, content) {
  const re = new RegExp(`(<meta\\s+${attrName}="${attrVal}"\\s+content=")[^"]*(")`, 'i');
  return html.replace(re, `$1${escapeHtml(content)}$2`);
}

/** 为子路由注入首屏 title / description / canonical / og，使不执行 JS 的爬虫也能拿到各页独立摘要 */
function injectRouteMeta(html, pathname) {
  const clean = pathname !== '/' && pathname.endsWith('/') ? pathname.slice(0, -1) : pathname;
  let entry = routesManifest.meta?.[clean];
  if (!entry) {
    const m = /^\/([^/]+)\/([^/]+)$/.exec(clean);
    if (m) entry = routesManifest.docMeta?.[`${m[1]}/${m[2]}`];
  }
  if (!entry) return html;

  const canonicalUrl = `https://tubawinui3.cn${clean === '/' ? '/' : clean}`;
  let out = html.replace(/<title>[\s\S]*?<\/title>/i, `<title>${escapeHtml(entry.title)}</title>`);
  out = replaceMetaAttr(out, 'name', 'description', entry.description);
  out = replaceMetaAttr(out, 'property', 'og:title', entry.title);
  out = replaceMetaAttr(out, 'property', 'og:description', entry.description);
  out = replaceMetaAttr(out, 'property', 'og:url', canonicalUrl);
  out = replaceMetaAttr(out, 'name', 'twitter:title', entry.title);
  out = replaceMetaAttr(out, 'name', 'twitter:description', entry.description);
  out = out.replace(/(<link\s+rel="canonical"\s+href=")[^"]*(")/i, `$1${canonicalUrl}$2`);
  return out;
}

/** 当响应体被重新生成或读取为文本时，清除会使旧长度/压缩失效的实体头 */
function rebuildTextResponse(sourceResp, text, { status = 200, cacheControl, extraHeaders = {}, headOnly = false } = {}) {
  const headers = new Headers(sourceResp.headers);
  for (const h of ['content-length', 'content-encoding', 'etag', 'last-modified', 'content-range', 'accept-ranges']) {
    headers.delete(h);
  }
  for (const [k, v] of Object.entries(SECURITY_HEADERS)) headers.set(k, v);
  headers.set('Content-Type', 'text/html; charset=utf-8');
  if (cacheControl) headers.set('Cache-Control', cacheControl);
  for (const [k, v] of Object.entries(extraHeaders)) headers.set(k, v);
  return new Response(headOnly ? null : text, { status, headers });
}

async function handleAssets(request, env, url) {
  const assetResp = await env.ASSETS.fetch(request);

  if (assetResp.status !== 404) {
    const extra = {};
    const p = url.pathname;

    if (p.startsWith('/assets/') || p.startsWith('/fonts/')) {
      extra['Cache-Control'] = 'public, max-age=31536000, immutable';
    } else if (p.endsWith('.html') || p === '/' || p.endsWith('/')) {
      extra['Cache-Control'] = 'public, max-age=0, must-revalidate';
    } else if (p.startsWith('/screenshots/') || p.startsWith('/comparison/') || p.startsWith('/tutorials/')) {
      // 文件名不含内容 hash 的截图：1h 强缓存 + 24h 后台再验证，兼顾加载速度与换图及时生效
      extra['Cache-Control'] = 'public, max-age=3600, stale-while-revalidate=86400';
    } else if (p.startsWith('/videos/')) {
      extra['Cache-Control'] = 'public, max-age=86400, stale-while-revalidate=604800';
    } else if (p === '/robots.txt' || p === '/sitemap.xml') {
      extra['Cache-Control'] = 'public, max-age=3600';
    } else if (p.endsWith('.png') || p.endsWith('.webp') || p.endsWith('.jpg') || p.endsWith('.svg') || p.endsWith('.ico')) {
      extra['Cache-Control'] = 'public, max-age=86400';
    }

    if (request.method === 'HEAD') {
      return withHeaders(new Response(null, { status: assetResp.status, headers: assetResp.headers }), extra);
    }
    return withHeaders(assetResp, extra);
  }

  // 404：静态资源直接返回真实 404（绝不回退 HTML，避免旧 hash chunk 返回 HTML 白屏）
  if (!isHtmlNavigation(request, url)) {
    return withHeaders(new Response(null, { status: 404, headers: assetResp.headers }), { 'Cache-Control': 'no-store' });
  }

  const cleanPath = url.pathname !== '/' && url.pathname.endsWith('/')
    ? url.pathname.slice(0, -1)
    : url.pathname;

  if (REDIRECTS[cleanPath]) {
    const target = new URL(REDIRECTS[cleanPath], url.origin);
    return new Response(null, {
      status: 302,
      headers: { Location: target.toString(), 'Cache-Control': 'public, max-age=3600', ...SECURITY_HEADERS },
    });
  }

  if (isValidSpaRoute(cleanPath)) {
    const indexUrl = new URL('/index.html', url.origin);
    const indexResp = await env.ASSETS.fetch(new Request(indexUrl.toString(), {
      method: 'GET',
      headers: { 'Accept': 'text/html' },
    }));
    const rawHtml = await indexResp.text();
    const html = injectRouteMeta(rawHtml, cleanPath);
    return rebuildTextResponse(indexResp, html, {
      status: 200,
      cacheControl: 'public, max-age=0, must-revalidate',
      headOnly: request.method === 'HEAD',
    });
  }

  // 非法路径：返回自定义 404 页面 + HTTP 404 状态码 + 禁索引头
  const notFoundUrl = new URL('/404.html', url.origin);
  const nfResp = await env.ASSETS.fetch(new Request(notFoundUrl.toString(), { method: 'GET' }));
  const nfHtml = await nfResp.text();
  return rebuildTextResponse(nfResp, nfHtml, {
    status: 404,
    cacheControl: 'public, max-age=60',
    extraHeaders: { 'X-Robots-Tag': 'noindex, nofollow' },
    headOnly: request.method === 'HEAD',
  });
}

export default {
  async fetch(request, env, ctx) {
    const url = new URL(request.url);

    if (url.pathname.startsWith('/api/')) {
      if (request.method === 'OPTIONS') {
        return new Response(null, { status: 204, headers: { ...CORS, ...SECURITY_HEADERS } });
      }
      return handleApi(request, env, ctx, url);
    }

    return handleAssets(request, env, url);
  },
};
