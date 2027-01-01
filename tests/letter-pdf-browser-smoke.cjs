const fs = require('fs');
const path = require('path');
const assert = require('node:assert/strict');
let chromium;
try { ({ chromium } = require('playwright')); }
catch { ({ chromium } = require(process.env.SIWARGA_PLAYWRIGHT_MODULE || path.join(process.env.APPDATA || '', 'npm/node_modules/@playwright/cli/node_modules/playwright'))); }
const fixture = JSON.parse(fs.readFileSync(path.join(__dirname, 'experience-browser-fixture.json'), 'utf8').replace(/^\uFEFF/, ''));
(async () => {
  const browser = await chromium.launch({ headless: true, channel: 'chrome' });
  try {
    const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
    const page = await context.newPage();
    const errors = []; page.on('pageerror', e => errors.push(e.message));
    const login = async (username, password, role) => {
      await page.goto(fixture.baseUrl + '/Account/Login');
      await page.locator(`label[for="login-role-${role}"]`).click();
      await page.locator('#Username').fill(username);
      await page.locator('#Password').fill(password);
      await page.getByRole('button', { name: 'Masuk', exact: true }).click();
    };
    await login('warga_pengumuman_uji', fixture.residentPassword, 'warga');
    await page.goto(fixture.baseUrl + '/Warga/RiwayatSurat');
    await page.getByRole('row').filter({ hasText: 'Disetujui' }).first().getByRole('link', { name: 'Lihat Detail' }).click();
    const detailUrl = page.url();
    const pdfLink = page.getByRole('link', { name: 'Unduh Surat PDF', exact: true });
    assert.equal(await pdfLink.isVisible(), true);
    assert.ok((await page.locator('.resident-request-detail-card__title').boundingBox()).width > 200);
    fs.mkdirSync(path.join(__dirname, 'artifacts'), { recursive: true });
    await page.screenshot({ path: path.join(__dirname, 'artifacts/letter-detail-desktop.png'), fullPage: true });
    await page.setViewportSize({ width: 390, height: 844 });
    assert.equal(await page.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
    await pdfLink.scrollIntoViewIfNeeded();
    assert.ok((await pdfLink.boundingBox()).height >= 44);
    await page.screenshot({ path: path.join(__dirname, 'artifacts/letter-detail-mobile.png'), fullPage: true });
    const downloadEvent = page.waitForEvent('download');
    await pdfLink.click();
    const download = await downloadEvent;
    assert.match(download.suggestedFilename(), /^Surat-\d+\.pdf$/);
    const downloadPath = path.join(__dirname, 'artifacts/browser-letter.pdf');
    await download.saveAs(downloadPath);
    assert.equal(fs.readFileSync(downloadPath).subarray(0, 5).toString(), '%PDF-');
    assert.equal(page.url(), detailUrl);
    await context.clearCookies();
    await login('technical_staff', fixture.adminPassword, 'admin');
    await page.getByRole('heading', { name: /Dashboard Pengurus/ }).waitFor();
    assert.match(await page.locator('body').textContent(), /Superadmin/);
    await page.goto(fixture.baseUrl + '/Account/Teknis');
    await page.getByRole('heading', { name: 'Pengaturan Teknis', exact: true }).waitFor();
    assert.deepEqual(errors, []);
    console.log('PASS: Desktop/mobile PDF download button, actual browser download and Superadmin login via Admin choice; no overflow or JavaScript errors.');
    await context.close();
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
