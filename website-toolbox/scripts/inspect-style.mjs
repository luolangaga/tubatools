import { chromium } from 'playwright-core';
const browser = await chromium.launch({ executablePath: 'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe', headless: true });
const page = await browser.newPage({ viewport: { width: 1440, height: 960 } });
await page.goto('http://localhost:4173/websites', { waitUntil: 'domcontentloaded' });
await page.waitForSelector('.website-search');
await page.waitForTimeout(1200);
const info = await page.evaluate(() => {
  const active = document.activeElement;
  const els = document.elementsFromPoint(1300, 93);
  return {
    active: active ? `${active.tagName}.${active.className}` : null,
    scrollOpacity: getComputedStyle(document.querySelector('.page-scroll')).opacity,
    els: els.map((el) => ({ tag: el.tagName, cls: el.className, bg: getComputedStyle(el).backgroundColor, opacity: getComputedStyle(el).opacity })),
  };
});
console.log(JSON.stringify(info, null, 2));
await page.screenshot({ path: '.preview/websites-debug.png' });
await page.locator('.website-search').screenshot({ path: '.preview/searchbox2.png' });
await browser.close();
