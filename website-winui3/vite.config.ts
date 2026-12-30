import { defineConfig } from 'vite';
import type { Plugin } from 'vite';
import plugin from '@vitejs/plugin-vue';
import fs from 'node:fs';
import path from 'node:path';
import { writeGeneratedSiteData, collectSiteData, buildRobotsTxt, buildSitemapXml } from './scripts/site-data.mjs';
import {
    loadGitCodeFromWebApi,
    loadGitHubReleases,
    enrichGithubAssets,
    loadSiteStats,
    loadLeaderboardData,
    getFallbackReleases,
    pickLatest,
} from './worker/upstream.mjs';

let outDir = 'dist';

/** 本地 dev 中间件缓存（与 Worker 的边缘缓存对应） */
const devCache = new Map<string, { at: number; value: unknown }>();
async function cached<T>(key: string, ttlMs: number, loader: () => Promise<T>): Promise<T> {
    const hit = devCache.get(key);
    if (hit && Date.now() - hit.at < ttlMs) return hit.value as T;
    const value = await loader();
    devCache.set(key, { at: Date.now(), value });
    return value;
}

function sendJson(res: any, status: number, body: unknown) {
    res.statusCode = status;
    res.setHeader('Content-Type', 'application/json; charset=utf-8');
    res.setHeader('Cache-Control', 'public, max-age=300');
    res.end(JSON.stringify(body));
}

/** 生成带 noindex 与专属标题的 404 静态页，避免搜索引擎将 404 当软 404 收录 */
function build404Html(indexHtml: string): string {
    return indexHtml
        .replace(/<title>[\s\S]*?<\/title>/i, '<title>404 页面未找到 — 图吧工具箱CE</title>')
        .replace(/<meta\s+name="robots"\s+content="[^"]*"\s*\/?>/i, '<meta name="robots" content="noindex, nofollow">')
        .replace(/<link\s+rel="canonical"\s+href="[^"]*"\s*\/?>\s*/i, '');
}

/** 站点基础设施插件：生成搜索索引/文档清单/路由白名单、输出 robots/sitemap、本地 API 代理 */
function siteInfrastructure(): Plugin {
    let currentData = collectSiteData();

    return {
        name: 'site-infrastructure',
        buildStart() {
            writeGeneratedSiteData();
            currentData = collectSiteData();
        },
        generateBundle() {
            this.emitFile({ type: 'asset', fileName: 'robots.txt', source: buildRobotsTxt() });
            this.emitFile({ type: 'asset', fileName: 'sitemap.xml', source: buildSitemapXml(currentData.sitemapEntries) });
        },
        configureServer(server) {
            server.middlewares.use(async (req, res, next) => {
                const rawUrl = req.url || '/';
                const url = new URL(rawUrl, 'http://localhost');
                const p = url.pathname.replace(/\/+$/, '') || '/';

                if (p === '/robots.txt') {
                    res.statusCode = 200;
                    res.setHeader('Content-Type', 'text/plain; charset=utf-8');
                    res.end(buildRobotsTxt());
                    return;
                }
                if (p === '/sitemap.xml') {
                    res.statusCode = 200;
                    res.setHeader('Content-Type', 'application/xml; charset=utf-8');
                    res.end(buildSitemapXml(collectSiteData().sitemapEntries));
                    return;
                }

                if (!p.startsWith('/api/')) return next();

                try {
                    if (p === '/api/health') {
                        return sendJson(res, 200, { ok: true, upstream: 'dev-middleware' });
                    }
                    if (p === '/api/leaderboard') {
                        const lb = await cached('leaderboard', 1800000, async () => {
                            try { return await loadLeaderboardData(); } catch { return { reports: [] }; }
                        });
                        return sendJson(res, 200, lb);
                    }
                    if (p === '/api/releases' || p === '/api/releases/latest') {
                        const list = await cached('gc-releases', 300000, () => loadGitCodeFromWebApi());
                        if (p === '/api/releases/latest') {
                            const latest = pickLatest(list as any[]);
                            return sendJson(res, latest ? 200 : 404, latest || { error: 'no releases' });
                        }
                        return sendJson(res, 200, list);
                    }
                    if (p === '/api/github/releases' || p === '/api/github/releases/latest') {
                        const list = await cached('gh-releases', 600000, async () =>
                            enrichGithubAssets(await loadGitHubReleases(process.env.GITHUB_TOKEN || process.env.GH_TOKEN)));
                        if (p === '/api/github/releases/latest') {
                            const latest = pickLatest((list as any[]).filter(r => !r.prerelease)) || pickLatest(list as any[]);
                            return sendJson(res, latest ? 200 : 404, latest || { error: 'no releases' });
                        }
                        return sendJson(res, 200, list);
                    }
                    if (p === '/api/site/stats') {
                        const stats = await cached('site-stats', 1800000, async () => {
                            let gh: any[] | null = null;
                            let isFallbackSnapshot = false;
                            try {
                                gh = await cached('gh-releases', 600000, async () =>
                                    enrichGithubAssets(await loadGitHubReleases(process.env.GITHUB_TOKEN || process.env.GH_TOKEN))) as any[];
                            } catch {
                                isFallbackSnapshot = true;
                            }
                            return loadSiteStats(gh, { token: process.env.GITHUB_TOKEN || process.env.GH_TOKEN, isFallbackSnapshot });
                        });
                        return sendJson(res, 200, stats);
                    }
                    return sendJson(res, 404, { error: 'not found' });
                } catch (err: any) {
                    if (p.startsWith('/api/releases') || p.startsWith('/api/github/releases')) {
                        return sendJson(res, 200, getFallbackReleases());
                    }
                    return sendJson(res, 200, { error: String(err?.message || err) });
                }
            });
        }
    };
}

export default defineConfig({
    base: '/',
    plugins: [plugin(), siteInfrastructure(), {
        name: 'generate-404-fallback',
        configResolved(config) {
            outDir = config.build.outDir;
        },
        generateBundle(_options, bundle) {
            // Worker 在未知路径时读取 404.html 并以 HTTP 404 返回；sponsors.html 保留兼容旧静态托管链路
            const index = bundle['index.html'];
            if (!index || !('source' in index)) return;
            const source = String(index.source);
            this.emitFile({ type: 'asset', fileName: '404.html', source: build404Html(source) });
            this.emitFile({ type: 'asset', fileName: 'sponsors.html', source });
        },
        closeBundle() {
            try {
                const indexPath = path.join(outDir, 'index.html');
                if (!fs.existsSync(indexPath)) return;
                const raw = fs.readFileSync(indexPath, 'utf8');
                const nfTarget = path.join(outDir, '404.html');
                if (!fs.existsSync(nfTarget)) fs.writeFileSync(nfTarget, build404Html(raw), 'utf8');
                const spTarget = path.join(outDir, 'sponsors.html');
                if (!fs.existsSync(spTarget)) fs.copyFileSync(indexPath, spTarget);
            } catch {
                /* 构建产物缺失时不阻断构建 */
            }
        }
    }],
    build: {
        target: 'es2022',
        chunkSizeWarningLimit: 900,
        rollupOptions: {
            output: {
                manualChunks(id) {
                    if (id.includes('node_modules/vue') || id.includes('node_modules/@vue') || id.includes('node_modules/vue-router')) {
                        return 'vendor-vue';
                    }
                    if (id.includes('node_modules/marked')) {
                        return 'vendor-marked';
                    }
                }
            }
        }
    },
    server: {
        port: 63179,
    }
})
