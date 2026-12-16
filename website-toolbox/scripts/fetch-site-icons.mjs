import fs from 'node:fs';
import path from 'node:path';

const root = path.resolve('.');
const data = JSON.parse(fs.readFileSync(path.join(root, 'src/data/toolbox.json'), 'utf8'));
const outDir = path.join(root, 'public/icons/sites');
fs.mkdirSync(outDir, { recursive: true });

const sites = data.websites.flatMap((group) => group.sites);
const manifestPath = path.join(root, 'src/data/site-icons.json');
const manifest = fs.existsSync(manifestPath)
  ? JSON.parse(fs.readFileSync(manifestPath, 'utf8'))
  : {};

function safeName(host) {
  return host.replace(/^www\./, '').replace(/[^a-zA-Z0-9.-]/g, '_');
}

function extFor(buffer, contentType) {
  if (buffer.length >= 8 && buffer.subarray(0, 8).equals(Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]))) return 'png';
  if (buffer.length >= 3 && buffer[0] === 0xff && buffer[1] === 0xd8 && buffer[2] === 0xff) return 'jpg';
  if (buffer.length >= 6 && buffer.subarray(0, 3).toString() === 'GIF') return 'gif';
  if (buffer.length >= 4 && buffer[0] === 0 && buffer[1] === 0 && buffer[2] === 1 && buffer[3] === 0) return 'ico';
  const head = buffer.subarray(0, 200).toString('utf8').trimStart();
  if (head.startsWith('<svg') || head.startsWith('<?xml')) return 'svg';
  if (contentType?.includes('png')) return 'png';
  if (contentType?.includes('svg')) return 'svg';
  if (contentType?.includes('jpeg')) return 'jpg';
  return 'ico';
}

async function download(url, timeout = 12000) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeout);
  try {
    const res = await fetch(url, {
      signal: controller.signal,
      redirect: 'follow',
      headers: {
        'User-Agent': 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/131 Safari/537.36',
        Accept: 'image/avif,image/webp,image/png,image/svg+xml,image/*,*/*;q=0.8',
      },
    });
    if (!res.ok) return null;
    const buffer = Buffer.from(await res.arrayBuffer());
    if (buffer.length < 120) return null;
    return { buffer, contentType: res.headers.get('content-type') || '' };
  } catch {
    return null;
  } finally {
    clearTimeout(timer);
  }
}

let done = 0;
let ok = 0;
const failed = [];
const queue = [...sites];

async function worker() {
  while (queue.length) {
    const site = queue.shift();
    done += 1;
    let host;
    try {
      host = new URL(site.url).host;
    } catch {
      continue;
    }
    if (manifest[host]) {
      ok += 1;
      continue;
    }
    const candidates = [
      `https://favicon.im/${host}?larger=true`,
      `https://icons.duckduckgo.com/ip3/${host}.ico`,
      `https://www.google.com/s2/favicons?domain=${host}&sz=64`,
      `${new URL(site.url).origin}/favicon.ico`,
    ];
    let saved = null;
    for (const candidate of candidates) {
      const result = await download(candidate);
      if (!result) continue;
      const ext = extFor(result.buffer, result.contentType);
      const file = `${safeName(host)}.${ext}`;
      fs.writeFileSync(path.join(outDir, file), result.buffer);
      saved = `/icons/sites/${file}`;
      manifest[host] = saved;
      break;
    }
    if (saved) {
      ok += 1;
      fs.writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + '\n');
    } else {
      failed.push(host);
    }
    if (done % 10 === 0) console.log(`${done}/${sites.length} ok=${ok} failed=${failed.length}`);
  }
}

await Promise.all(Array.from({ length: 6 }, () => worker()));
fs.writeFileSync(manifestPath, JSON.stringify(manifest, null, 2) + '\n');
console.log(`DONE total=${sites.length} ok=${ok} failed=${failed.length}`);
if (failed.length) console.log('FAILED:', failed.join(', '));
