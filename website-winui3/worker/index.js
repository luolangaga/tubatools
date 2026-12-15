/**
 * 官网 GitCode 发布数据代理
 *
 * 背景：api.gitcode.com 的匿名调用被平台统一计入 p_repoRobot 账号，每小时
 * 10 万次额度被打满后整站 429；而 GitCode 站点自身使用的 web-api.gitcode.com
 * 不受该额度影响，未登录也能取到发行版与附件列表。
 *
 * 默认走 web-api，并做 5 分钟边缘缓存；若配置了 GITCODE_TOKEN（只读令牌），
 * 则改用带鉴权的官方 v5 API（令牌独立配额）。
 */

const WEB_API =
  'https://web-api.gitcode.com/api/v2/projects/luolangaga%2Ftubatool/releases' +
  '?repoId=luolangaga%252Ftubatool&page=1&per_page=100';

const TOKEN_API =
  'https://api.gitcode.com/api/v5/repos/luolangaga/tubatool/releases' +
  '?per_page=100&direction=desc';

const FRESH_KEY = 'https://tubawinui3.cn/__cache/gitcode-releases-fresh-v2';
const STALE_KEY = 'https://tubawinui3.cn/__cache/gitcode-releases-stale-v2';
const FRESH_TTL = 300;
const STALE_TTL = 3600;

const CORS = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Methods': 'GET, HEAD, OPTIONS',
  'Access-Control-Allow-Headers': 'Content-Type',
};

function jsonResponse(body, { status = 200, ttl = FRESH_TTL, source = 'web-api' } = {}) {
  return new Response(JSON.stringify(body), {
    status,
    headers: {
      'Content-Type': 'application/json; charset=utf-8',
      'Cache-Control': `public, max-age=${ttl}`,
      'X-Source': source,
      ...CORS,
    },
  });
}

/** web-api 发行版对象 → 官方 v5 API 兼容结构（官网现有解析逻辑无需修改） */
function normalizeWebApi(payload) {
  const content = Array.isArray(payload?.content) ? payload.content : [];

  const releases = content
    .filter(r => r && r.tag_name)
    .map(r => ({
      tag_name: r.tag_name,
      name: r.name || r.tag_name,
      body: r.description || '',
      draft: false,
      prerelease: false,
      created_at: r.created_at || '',
      published_at: r.created_at || '',
      assets: (Array.isArray(r.assets?.links) ? r.assets.links : []).map(l => ({
        name: l.name,
        size: (Number(l.size) || 0) * 1024, // web-api 的 size 单位是 KB，这里归一化为字节
        browser_download_url: l.url,
        sha256: l.sha256 || null,
        type: 'asset',
      })),
    }));

  releases.sort((a, b) => Date.parse(b.published_at) - Date.parse(a.published_at));
  return releases;
}

function pickLatest(releases) {
  if (!Array.isArray(releases) || releases.length === 0) return null;
  return releases.reduce((newest, r) =>
    Date.parse(r.published_at) > Date.parse(newest.published_at) ? r : newest
  );
}

async function loadFromToken(env) {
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

async function loadFromWebApi() {
  const resp = await fetch(WEB_API, {
    headers: {
      Accept: 'application/json',
      'User-Agent': 'TubaWinUi3-Site/1.0 (+https://tubawinui3.cn)',
    },
    cf: { cacheTtl: FRESH_TTL, cacheEverything: true },
    signal: AbortSignal.timeout(8000),
  });
  if (!resp.ok) throw new Error(`web-api ${resp.status}`);
  return normalizeWebApi(await resp.json());
}

async function getReleases(env, ctx) {
  const cache = caches.default;

  const fresh = await cache.match(FRESH_KEY);
  if (fresh) {
    const hit = new Response(fresh.body, fresh);
    hit.headers.set('X-Cache', 'HIT');
    return hit;
  }

  let releases = [];
  let source = env.GITCODE_TOKEN ? 'token' : 'web-api';

  try {
    releases = env.GITCODE_TOKEN ? await loadFromToken(env) : await loadFromWebApi();
    if (!Array.isArray(releases) || releases.length === 0) throw new Error('empty releases');
  } catch (err) {
    const stale = await cache.match(STALE_KEY);
    if (stale) return stale;
    return jsonResponse(
      { error: String(err?.message || err) },
      { status: 502, ttl: 30, source: 'error' }
    );
  }

  const freshResp = jsonResponse(releases, { source });
  freshResp.headers.set('X-Cache', 'MISS');

  const staleResp = jsonResponse(releases, {
    ttl: STALE_TTL,
    source: `${source}-stale`,
  });

  ctx.waitUntil(cache.put(FRESH_KEY, freshResp.clone()));
  ctx.waitUntil(cache.put(STALE_KEY, staleResp.clone()));

  return freshResp;
}

export default {
  async fetch(request, env, ctx) {
    const url = new URL(request.url);

    if (request.method === 'OPTIONS') {
      return new Response(null, { status: 204, headers: CORS });
    }

    if (url.pathname === '/api/health') {
      return jsonResponse(
        { ok: true, upstream: env.GITCODE_TOKEN ? 'token' : 'web-api' },
        { ttl: 30 }
      );
    }

    if (url.pathname === '/api/releases' || url.pathname === '/api/releases/') {
      return getReleases(env, ctx);
    }

    if (url.pathname === '/api/releases/latest') {
      const resp = await getReleases(env, ctx);
      if (resp.status !== 200) return resp;

      let releases;
      try {
        releases = await resp.json();
      } catch {
        return jsonResponse({ error: 'invalid payload' }, { status: 502, ttl: 30, source: 'error' });
      }

      const latest = pickLatest(releases);
      if (!latest) {
        return jsonResponse({ error: 'no releases' }, { status: 404, ttl: 30, source: 'error' });
      }

      return jsonResponse(latest, {
        ttl: FRESH_TTL,
        source: resp.headers.get('X-Source') || 'web-api',
      });
    }

    return env.ASSETS.fetch(request);
  },
};
