// 批量生成站点 WebP 图片与尺寸元数据（使用本机 Chrome/Edge 原生 Canvas WebP 编码，零第三方图像库依赖）
// 用法：node scripts/build-webp.mjs
// 说明：不会删除或移动任何原始 PNG/JPG 文件；网页运行时引用生成的 .webp，原图保留用于 og:image / 存档。
import fs from 'node:fs';
import path from 'node:path';
import http from 'node:http';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const publicDir = path.join(root, 'public');
const metaOutDir = path.join(root, 'src', 'site', 'services', 'generated');
const metaOutFile = path.join(metaOutDir, 'screenshotMeta.json');

const MIME = {
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.jpeg': 'image/jpeg',
  '.webp': 'image/webp',
  '.svg': 'image/svg+xml',
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8'
};

// 查找 playwright-core：优先本站，其次相邻的 website-toolbox 或根目录
function loadPlaywright() {
  const candidates = [
    path.join(root, 'package.json'),
    path.resolve(root, '../website-toolbox/package.json'),
    path.resolve(root, '../package.json')
  ];
  for (const pkg of candidates) {
    try {
      const req = createRequire(pkg);
      return req('playwright-core');
    } catch {
      /* try next */
    }
  }
  throw new Error('未找到 playwright-core，请先执行 npm i -D playwright-core 后重试。');
}

function findBrowserExecutable() {
  const candidates = [
    process.env.CHROME_PATH,
    'C:/Program Files/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
    'C:/Program Files/Microsoft/Edge/Application/msedge.exe'
  ].filter(Boolean);
  const found = candidates.find(p => fs.existsSync(p));
  if (!found) throw new Error('未找到 Chrome / Edge 浏览器可执行文件，可设置 CHROME_PATH 环境变量。');
  return found;
}

// 启动仅用于本地图片读取的临时 HTTP 服务（避免 file:// 导致 canvas 跨域污染）
function startStaticServer() {
  return new Promise((resolve) => {
    const server = http.createServer((req, res) => {
      const urlPath = decodeURIComponent((req.url || '/').split('?')[0]);
      const filePath = path.join(publicDir, path.normalize(urlPath).replace(/^([/\\])+/, ''));
      if (!filePath.startsWith(publicDir) || !fs.existsSync(filePath) || fs.statSync(filePath).isDirectory()) {
        res.writeHead(404);
        res.end('not found');
        return;
      }
      res.writeHead(200, { 'Content-Type': MIME[path.extname(filePath).toLowerCase()] || 'application/octet-stream' });
      fs.createReadStream(filePath).pipe(res);
    });
    server.listen(0, '127.0.0.1', () => resolve({ server, port: server.address().port }));
  });
}

async function main() {
  const { chromium } = loadPlaywright();
  const { server, port } = await startStaticServer();
  const browser = await chromium.launch({
    executablePath: findBrowserExecutable(),
    headless: true,
    args: ['--no-sandbox']
  });

  const results = { screenshots: {}, comparison: {}, tutorials: {} };
  let savedBytes = 0;

  try {
    const page = await browser.newPage();
    await page.goto(`http://127.0.0.1:${port}/volume-shader/index.html`);

    // 浏览器内通用编码函数：按目标最大宽度等比缩放并输出 WebP
    await page.addScriptTag({
      content: `
        window.__encodeWebp = async function(srcUrl, maxWidth, quality) {
          const img = new Image();
          img.decoding = 'sync';
          img.src = srcUrl;
          await img.decode();
          const naturalWidth = img.naturalWidth;
          const naturalHeight = img.naturalHeight;
          const scale = Math.min(1, maxWidth / naturalWidth);
          const w = Math.round(naturalWidth * scale);
          const h = Math.round(naturalHeight * scale);
          const canvas = document.createElement('canvas');
          canvas.width = w;
          canvas.height = h;
          const ctx = canvas.getContext('2d');
          ctx.imageSmoothingEnabled = true;
          ctx.imageSmoothingQuality = 'high';
          ctx.drawImage(img, 0, 0, w, h);
          const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/webp', quality));
          const buf = await blob.arrayBuffer();
          const bytes = new Uint8Array(buf);
          let binary = '';
          const chunk = 0x8000;
          for (let i = 0; i < bytes.length; i += chunk) {
            binary += String.fromCharCode.apply(null, bytes.subarray(i, i + chunk));
          }
          return { w, h, naturalWidth, naturalHeight, base64: btoa(binary), size: blob.size };
        };
      `
    });

    const encode = (srcUrl, maxWidth, quality) =>
      page.evaluate(([u, mw, q]) => window.__encodeWebp(u, mw, q), [srcUrl, maxWidth, quality]);

    const writeWebp = (absPath, b64) => {
      fs.writeFileSync(absPath, Buffer.from(b64, 'base64'));
    };

    // 1. 功能展示截图：卡片缩略图 (-thumb.webp, 960w) + 高清大图 (.webp, 1920w)
    const shotsDir = path.join(publicDir, 'screenshots');
    for (const file of fs.readdirSync(shotsDir).filter(f => f.endsWith('.png')).sort()) {
      const id = file.slice(0, -4);
      const srcUrl = `/screenshots/${encodeURIComponent(file)}`;
      const [thumb, full] = await Promise.all([
        encode(srcUrl, 960, 0.82),
        encode(srcUrl, 1920, 0.86)
      ]);
      writeWebp(path.join(shotsDir, `${id}-thumb.webp`), thumb.base64);
      writeWebp(path.join(shotsDir, `${id}.webp`), full.base64);
      results.screenshots[id] = {
        w: full.w,
        h: full.h,
        tw: thumb.w,
        th: thumb.h,
        thumbKB: Math.round(thumb.size / 1024),
        fullKB: Math.round(full.size / 1024)
      };
      const origSize = fs.statSync(path.join(shotsDir, file)).size;
      savedBytes += (origSize - thumb.size);
      console.log(`screenshots/${id}: thumb ${thumb.w}x${thumb.h} ${(thumb.size/1024).toFixed(0)}KB, full ${full.w}x${full.h} ${(full.size/1024).toFixed(0)}KB (orig ${(origSize/1024).toFixed(0)}KB)`);
    }

    // 2. 对比页图片：comparison/<name>.webp（最大宽 1600）
    const compDir = path.join(publicDir, 'comparison');
    for (const file of fs.readdirSync(compDir).filter(f => f.endsWith('.png')).sort()) {
      const id = file.slice(0, -4);
      const srcUrl = `/comparison/${encodeURIComponent(file)}`;
      const full = await encode(srcUrl, 1600, 0.84);
      writeWebp(path.join(compDir, `${id}.webp`), full.base64);
      results.comparison[id] = { w: full.w, h: full.h };
      console.log(`comparison/${id}: ${full.w}x${full.h} ${(full.size/1024).toFixed(0)}KB`);
    }

    // 3. 教程图片：同名 .webp（最大宽 1280 保证文字清晰）
    const tutDir = path.join(publicDir, 'tutorials', 'images');
    if (fs.existsSync(tutDir)) {
      const tutorialFiles = fs.readdirSync(tutDir).filter(f => /\.(png|jpe?g)$/i.test(f)).sort();
      for (const file of tutorialFiles) {
        const base = file.replace(/\.(png|jpe?g)$/i, '');
        const srcUrl = `/tutorials/images/${encodeURIComponent(file)}`;
        const outPath = path.join(tutDir, `${base}.webp`);
        // 幂等：若已存在同名 webp 且晚于源文件修改时间则跳过编码
        if (fs.existsSync(outPath) && fs.statSync(outPath).mtimeMs >= fs.statSync(path.join(tutDir, file)).mtimeMs) {
          const dims = await page.evaluate(async (u) => {
            const img = new Image();
            img.src = u;
            await img.decode();
            return { w: img.naturalWidth, h: img.naturalHeight };
          }, `/tutorials/images/${encodeURIComponent(base)}.webp`);
          results.tutorials[`${base}${path.extname(file).toLowerCase()}`] = true;
          continue;
        }
        const encoded = await encode(srcUrl, 1280, 0.84);
        writeWebp(outPath, encoded.base64);
        results.tutorials[`${base}${path.extname(file).toLowerCase()}`] = true;
        savedBytes += (fs.statSync(path.join(tutDir, file)).size - encoded.size);
      }
      console.log(`tutorials: ${Object.keys(results.tutorials).length} images -> .webp`);
    }
  } finally {
    await browser.close();
    server.close();
  }

  fs.mkdirSync(metaOutDir, { recursive: true });
  fs.writeFileSync(metaOutFile, JSON.stringify({
    screenshots: results.screenshots,
    comparison: results.comparison
  }, null, 2) + '\n', 'utf8');

  console.log(`Saved metadata -> ${path.relative(root, metaOutFile)}`);
  console.log(`Estimated page image savings: ~${(savedBytes / 1024 / 1024).toFixed(1)} MB`);
}

main().catch(err => {
  console.error(err);
  process.exit(1);
});
