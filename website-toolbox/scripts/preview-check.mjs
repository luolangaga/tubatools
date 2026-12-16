import { chromium } from 'playwright-core';
import path from 'node:path';
import fs from 'node:fs';

const out = path.resolve('.preview');
fs.mkdirSync(out, { recursive: true });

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

async function shot(name) {
  await page.waitForTimeout(450);
  await page.screenshot({ path: path.join(out, `${name}.png`), fullPage: false });
}

await page.goto('http://localhost:4173/', { waitUntil: 'domcontentloaded' });
await page.waitForSelector('.page-scroll');
await shot('check-home-dark');

await page.click('.titlebar-icon-btn[title*="主题"]');
await shot('check-home-light');

await page.click('.titlebar-icon-btn[title*="主题"]');
await page.click('.titlebar-icon-btn[title*="主题"]');
await shot('check-home-dark-2');

await page.click('.tool-card');
await page.waitForSelector('.tool-dialog');
await shot('check-dialog-dark');
console.log('dialog title:', await page.locator('.tool-dialog-title-row h2').innerText());
console.log('dialog footer buttons:', await page.locator('.tool-dialog-footer button').count());
await page.click('.tool-dialog-head-actions button[title="关闭"]');

await page.goto('http://localhost:4173/websites', { waitUntil: 'domcontentloaded' });
await shot('check-websites-dark');

await page.goto('http://localhost:4173/builtin', { waitUntil: 'domcontentloaded' });
await shot('check-builtin-dark');

await page.goto('http://localhost:4173/settings', { waitUntil: 'domcontentloaded' });
await shot('check-settings-dark');

await page.goto('http://localhost:4173/about', { waitUntil: 'domcontentloaded' });
await shot('check-about-dark');

// mobile
const mobile = await browser.newPage({ viewport: { width: 420, height: 880 }, deviceScaleFactor: 2 });
await mobile.goto('http://localhost:4173/', { waitUntil: 'domcontentloaded' });
await mobile.screenshot({ path: path.join(out, 'check-mobile.png') });

console.log('console errors:', errors.length ? errors : 'none');
await browser.close();
