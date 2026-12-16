import { chromium } from 'playwright-core';

const base = process.env.BASE_URL || 'http://localhost:4173';
const browser = await chromium.launch({
  executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
  headless: true,
});
const page = await browser.newPage({ viewport: { width: 1440, height: 960 } });
const errors = [];
page.on('console', (msg) => {
  if (msg.type() === 'error') errors.push(msg.text());
});
page.on('pageerror', (err) => errors.push(String(err)));

const results = [];
function check(name, ok, extra = '') {
  results.push(`${ok ? 'PASS' : 'FAIL'} ${name}${extra ? ` — ${extra}` : ''}`);
}

await page.goto(`${base}/`, { waitUntil: 'domcontentloaded' });
await page.waitForSelector('.tool-card');
check('首页工具卡片', (await page.locator('.tool-card').count()) === 132, String(await page.locator('.tool-card').count()));

// 卡片详情
await page.locator('.tool-card').first().click();
await page.waitForSelector('.tool-dialog');
const dialogBg = await page.locator('.tool-dialog').evaluate((el) => getComputedStyle(el).backgroundColor);
check('详情弹窗打开', await page.locator('.tool-dialog').isVisible());
check('详情弹窗不透明', dialogBg !== 'rgba(0, 0, 0, 0)', dialogBg);
check('详情按钮', (await page.locator('.tool-dialog-footer button').count()) === 3);
await page.locator('.tool-dialog-head-actions button[title="关闭"]').click();
await page.waitForSelector('.tool-dialog', { state: 'detached' });

// 收藏
const card = page.locator('.tool-card').first();
await card.hover();
await card.locator('.tool-card-star').click();
const favCount = await page.evaluate(() => JSON.parse(localStorage.getItem('tuba-web-favorites') || '[]').length);
check('收藏写入', favCount >= 1, String(favCount));

// 搜索页
await page.goto(`${base}/tools?q=cpu`, { waitUntil: 'domcontentloaded' });
await page.waitForSelector('.search-banner');
const filtered = await page.locator('.tool-card').count();
check('搜索过滤', filtered > 0 && filtered < 132, String(filtered));

// 分类页
await page.goto(`${base}/category/${encodeURIComponent('显卡工具')}`, { waitUntil: 'domcontentloaded' });
await page.waitForSelector('.page-title-row h1');
check('分类页标题', (await page.locator('.page-title-row h1').innerText()).includes('显卡'));

// 官网导航搜索
await page.goto(`${base}/websites`, { waitUntil: 'domcontentloaded' });
await page.waitForSelector('.website-row');
const allSites = await page.locator('.website-row').count();
await page.locator('.site-search input').fill('steam');
await page.waitForTimeout(150);
const steamRows = await page.locator('.website-row').count();
check('官网搜索过滤', allSites > 50 && steamRows === 1, `${allSites} -> ${steamRows}`);

// 导航
await page.locator('.win-nav-item', { hasText: '内置工具' }).first().click();
await page.waitForURL('**/builtin', { timeout: 10000 }).catch(() => {});
await page.waitForTimeout(300);
check('侧栏导航', page.url().includes('/builtin'), page.url());

// 内置分类 0 计数隐藏
const zeroChips = await page.locator('.tag-chip', { hasText: '硬件工具' }).count();
check('零计数分类隐藏', zeroChips === 0);

// 主题切换持久化
await page.goto(`${base}/settings`, { waitUntil: 'domcontentloaded' });
await page.getByRole('button', { name: '浅色', exact: true }).click();
await page.waitForTimeout(200);
const theme = await page.evaluate(() => document.documentElement.className);
check('主题切换', theme.includes('theme-light'), theme);

// 移动端无横向溢出
const mobile = await browser.newPage({ viewport: { width: 390, height: 844 } });
await mobile.goto(`${base}/`, { waitUntil: 'domcontentloaded' });
await mobile.waitForSelector('.tool-card');
const overflow = await mobile.evaluate(() => document.documentElement.scrollWidth - window.innerWidth);
check('移动端无横向溢出', overflow <= 0, String(overflow));

check('控制台无错误', errors.length === 0, errors.join(' | '));

console.log(results.join('\n'));
await browser.close();
if (results.some((line) => line.startsWith('FAIL'))) process.exitCode = 1;
