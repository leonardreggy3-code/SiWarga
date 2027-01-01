const fs = require('fs');
const path = require('path');
let chromium;
try { ({ chromium } = require('playwright')); }
catch {
  const fallback = process.env.SIWARGA_PLAYWRIGHT_MODULE || path.join(process.env.APPDATA || '', 'npm/node_modules/@playwright/cli/node_modules/playwright');
  ({ chromium } = require(fallback));
}
const assert = require('node:assert/strict');
const fixture = JSON.parse(fs.readFileSync(path.join(__dirname, 'experience-browser-fixture.json'), 'utf8').replace(/^\uFEFF/, ''));
(async () => {
  const browser = await chromium.launch({ headless: true, channel: 'chrome' });
  try {
    const adminContext = await browser.newContext({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
    const residentContext = await browser.newContext({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
    const admin = await adminContext.newPage();
    const resident = await residentContext.newPage();
    const errors = [];
    for (const page of [admin, resident]) { page.setDefaultTimeout(12000); page.on('pageerror', error => errors.push(error.message)); }
    const login = async (page, username, password, role) => {
      await page.goto(fixture.baseUrl + '/Account/Login');
      await page.locator(`label[for="login-role-${role}"]`).click();
      await page.locator('#Username').fill(username); await page.locator('#Password').fill(password);
      await page.getByRole('button', { name: 'Masuk', exact: true }).click();
    };
    await login(admin, 'admin_pengumuman_uji', fixture.adminPassword, 'admin');
    await login(resident, 'warga_pengumuman_uji', fixture.residentPassword, 'warga');
    await admin.goto(fixture.baseUrl + '/Notifications/Index');
    await admin.getByRole('button', { name: 'Tandai halaman ini dibaca', exact: true }).click();
    await admin.goto(fixture.baseUrl + '/Pengurus/Dashboard');
    assert.equal(await admin.locator('[data-unread-dot]').isVisible(), false);
    await resident.locator('[data-live-notification-toggle]').click();
    await resident.waitForFunction(() => document.querySelector('[data-unread-dot]').hidden === true);
    assert.equal(await resident.locator('[data-live-notification-panel]').isVisible(), true);
    await resident.keyboard.press('Escape');
    assert.equal(await resident.locator('[data-live-notification-panel]').isVisible(), false);
    await resident.goto(fixture.baseUrl + '/Warga/JanjiTemu');
    await resident.locator('#Purpose').fill('Permintaan janji temu uji notifikasi');
    const future = new Date(Date.now() + 21 * 86400000).toISOString().slice(0, 10);
    await resident.locator('#Date').fill(future); await resident.locator('#Time').fill('16:33');
    await resident.getByRole('button', { name: 'Kirim Pengajuan', exact: true }).click();
    await admin.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
    await admin.waitForFunction(() => document.querySelector('[data-unread-dot]').hidden === false);
    await admin.locator('[data-live-notification-toggle]').click();
    await admin.waitForFunction(() => document.querySelector('[data-unread-dot]').hidden === true);
    await admin.getByRole('link', { name: /Permintaan janji temu/ }).first().click();
    await admin.waitForURL('**/Pengurus/JanjiTemu');

    await resident.locator('[data-profile-toggle]').focus(); await resident.keyboard.press('Enter');
    assert.equal(await resident.locator('[data-profile-links]').isVisible(), true);
    await resident.getByRole('link', { name: 'Pengaturan akun', exact: true }).click();
    await resident.locator('#DisplayName').fill('Profil Warga Browser');
    await resident.locator('#Phone').fill('0812 8888-9999');
    await resident.locator('#Photo').setInputFiles(fixture.image);
    await resident.getByRole('button', { name: 'Simpan Pengaturan', exact: true }).click();
    await resident.getByRole('status').filter({ hasText: 'Pengaturan akun tersimpan' }).waitFor();
    await resident.waitForFunction(() => document.querySelector('.resident-profile__avatar img')?.naturalWidth > 0);
    await resident.screenshot({ path: path.join(__dirname, 'profile-desktop.png'), fullPage: true, animations: 'disabled' });
    await resident.setViewportSize({ width: 390, height: 844 });
    await resident.locator('[data-profile-toggle]').click();
    await resident.screenshot({ path: path.join(__dirname, 'profile-menu-mobile.png'), fullPage: true, animations: 'disabled' });
    assert.equal(await resident.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
    await resident.keyboard.press('Escape');
    assert.equal(await resident.locator('[data-profile-links]').isVisible(), false);
    await resident.locator('[data-live-notification-toggle]').click();
    await resident.locator('[data-live-notification-panel]').waitFor();
    assert.equal(await resident.evaluate(() => document.documentElement.scrollWidth > innerWidth + 1), false);
    await resident.screenshot({ path: path.join(__dirname, 'notifications-mobile.png'), fullPage: true, animations: 'disabled' });

    await admin.goto(fixture.baseUrl + '/Pengurus/UbahDokumentasi');
    await admin.locator('[name=Title]').fill('Foto kegiatan publik uji browser');
    await admin.locator('[name=TakenOn]').fill(new Date().toISOString().slice(0, 10));
    await admin.locator('[name=Photo]').setInputFiles(fixture.image);
    await admin.getByRole('button', { name: /Simpan/ }).click();
    const publicContext = await browser.newContext({ viewport: { width: 1440, height: 1000 } });
    const publicPage = await publicContext.newPage();
    await publicPage.goto(fixture.baseUrl + '/');
    await publicPage.getByRole('img', { name: 'Foto kegiatan publik uji browser', exact: true }).waitFor();
    assert.equal(await publicPage.getByRole('img', { name: 'Foto kegiatan publik uji browser', exact: true }).evaluate(img => img.complete && img.naturalWidth > 0), true);
    await publicPage.screenshot({ path: path.join(__dirname, 'public-gallery-desktop.png'), fullPage: true, animations: 'disabled' });
    await publicPage.goto(fixture.baseUrl + '/Account/Daftar');
    assert.equal(await publicPage.locator('#registration-nik-help').count(), 0);
    assert.equal(await publicPage.locator('#registration-phone-help').count(), 0);
    const restrictedContext = await browser.newContext();
    const restricted = await restrictedContext.newPage();
    await login(restricted, 'cash_staff', fixture.adminPassword, 'admin');
    const denied = await restricted.goto(fixture.baseUrl + '/Pengurus/PelayananSurat');
    assert.equal(denied.status(), 403);
    assert.match(await restricted.locator('body').textContent(), /tidak memiliki akses/);
    await restrictedContext.close();
    await resident.keyboard.press('Escape');
    await resident.locator('[data-profile-toggle]').click();
    await resident.getByRole('button', { name: 'Keluar (Logout)', exact: true }).click();
    await resident.waitForURL(fixture.baseUrl + '/');
    await resident.goto(fixture.baseUrl + '/Account/Pengaturan');
    await resident.waitForURL('**/Account/Login?**');
    assert.deepEqual(errors, []);
    console.log('PASS: Real desktop/mobile profile dropdown/settings/avatar/logout; notification auto-read, no fake red dot, new activity poll, deep links; public uploaded gallery image; no JS errors or horizontal overflow.');
    await publicContext.close(); await residentContext.close(); await adminContext.close();
  } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
