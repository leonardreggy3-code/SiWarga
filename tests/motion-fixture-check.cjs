// Agent-authored static fixture only. Does not load the application, its old scripts or its data.
const assert = require('node:assert/strict');
const fs = require('fs');
const path = require('path');
let chromium;
try { ({ chromium } = require('playwright')); }
catch { ({ chromium } = require(process.env.SIWARGA_PLAYWRIGHT_MODULE || path.join(process.env.APPDATA || '', 'npm/node_modules/@playwright/cli/node_modules/playwright'))); }
const assets = path.join(__dirname, '../SiWarga/ClientAssets');
const fixture = `<!doctype html><html lang="id"><meta charset="utf-8"><style>
body{font:16px system-ui;margin:20px}section{padding:12px}article{padding:20px;margin:8px;background:#eef7f1;border:1px solid #ddd}h1{font-size:24px}
</style><main class="resident-main"><header><h1>Ringkasan Layanan</h1></header>
<article class="resident-summary-card">Pengajuan surat</article><article class="resident-summary-card">Kas RT</article>
<article class="resident-summary-card">Janji temu</article><article class="resident-summary-card">Inventaris</article>
<label>Username<input id="fixture-username"></label><button id="fixture-button">Lanjutkan</button>
<section style="margin-top:1200px"><article class="public-card" id="offscreen">Tetap terlihat</article></section></main></html>`;
(async () => {
  const browser = await chromium.launch({ headless: true, channel: 'chrome' });
  try {
    for (const width of [1440, 390]) {
      const context = await browser.newContext({ viewport: { width, height: 900 } });
      await context.route('**/*', route => route.abort());
      const page = await context.newPage(); const errors = [];
      page.on('pageerror', e => errors.push(e.message));
      await page.emulateMedia({ reducedMotion: 'no-preference' });
      await page.setContent(fixture);
      await page.addScriptTag({ path: path.join(assets, 'gsap.min.js') });
      await page.addScriptTag({ path: path.join(assets, 'motion.js') });
      assert.equal(await page.evaluate(() => window.gsap.version), '3.15.1');
      assert.equal(await page.locator('#offscreen').getAttribute('style'), null);
      assert.ok(await page.evaluate(() => gsap.getTweensOf(document.querySelectorAll('.resident-summary-card')).length > 0));
      await page.locator('#fixture-username').focus();
      assert.equal(await page.evaluate(() => document.activeElement.id), 'fixture-username');
      await page.waitForFunction(() => [...document.querySelectorAll('header, .resident-summary-card')].every(el => !el.style.transform && !el.style.opacity));
      assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
      await page.emulateMedia({ reducedMotion: 'reduce' });
      await page.waitForFunction(() => !gsap.globalTimeline.getChildren().some(t => t.isActive()));
      assert.equal(await page.locator('.resident-summary-card').first().isVisible(), true);
      assert.deepEqual(errors, []);
      await context.close();
    }
    const context = await browser.newContext({ reducedMotion: 'reduce' });
    await context.route('**/*', route => route.abort());
    const page = await context.newPage();
    await page.setContent(fixture);
    await page.addScriptTag({ path: path.join(assets, 'motion.js') }); // GSAP absent is a safe no-op.
    assert.equal(await page.locator('.resident-summary-card').first().isVisible(), true);
    await page.addScriptTag({ path: path.join(assets, 'gsap.min.js') });
    await page.addScriptTag({ path: path.join(assets, 'motion.js') });
    assert.equal(await page.evaluate(() => gsap.globalTimeline.getChildren().length), 0);
    assert.equal(await page.locator('.resident-summary-card').first().getAttribute('style'), null);
    await context.close();
    console.log('PASS: GSAP 3.15.1 on authored fixture; desktop/mobile, focus stability, offscreen visibility, reduced motion, preference changes and missing-library fallback. No application server or real data executed.');
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
