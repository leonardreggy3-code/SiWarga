const fs = require('fs');
const path = require('path');
const assert = require('node:assert/strict');
let chromium;
try { ({ chromium } = require('playwright')); }
catch { ({ chromium } = require(process.env.SIWARGA_PLAYWRIGHT_MODULE || path.join(process.env.APPDATA, 'npm/node_modules/@playwright/cli/node_modules/playwright'))); }
const fixture = JSON.parse(fs.readFileSync(path.join(__dirname, 'experience-browser-fixture.json'), 'utf8').replace(/^\uFEFF/, ''));
(async () => {
    const browser = await chromium.launch({ headless: true, channel: 'chrome' });
    try {
        const aContext = await browser.newContext({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
        const rContext = await browser.newContext({ viewport: { width: 1440, height: 1000 }, reducedMotion: 'reduce' });
        const admin = await aContext.newPage(), resident = await rContext.newPage();
        const errors = [];
        for (const page of [admin, resident]) { page.setDefaultTimeout(15000); page.on('pageerror', e => errors.push(e.message)); }
        async function login(page, username, role) {
            await page.goto(fixture.baseUrl + '/Account/Login');
            await page.locator(`label[for="login-role-${role}"]`).click();
            await page.locator('#Username').fill(username);
            await page.locator('#Password').fill(role === 'admin' ? fixture.adminPassword : fixture.residentPassword);
            await page.getByRole('button', { name: 'Masuk', exact: true }).click();
        }
        await login(admin, 'admin_pengumuman_uji', 'admin');
        await login(resident, 'warga_pengumuman_uji', 'warga');
        await resident.goto(fixture.baseUrl + '/Warga/SapaPakRt');
        assert.equal(await resident.getByRole('heading', { name: 'Sapa Pak RT', exact: true }).count(), 1);
        assert.equal(await resident.locator('.resident-sidebar__nav a[href="/Warga/SapaPakRt"]').count(), 1);
        assert.equal(await resident.locator('.resident-sidebar__nav a[href="/Warga/JanjiTemu"]').count(), 1);
        await resident.locator('[data-chat-older]').click();
        await resident.waitForFunction(() => document.querySelector('[data-chat-log]').textContent.includes('CHAT_LITERAL'));
        assert.equal(await resident.locator('[data-chat-log] script').count(), 0);
        assert.equal(await resident.locator('[data-chat-log]').getAttribute('role'), 'log');
        await resident.locator('#sapa-body').fill('BROWSER_WARGA_KE_KETUA');
        await resident.getByRole('button', { name: 'Kirim pesan', exact: true }).click();
        await resident.waitForFunction(() => document.querySelector('#sapa-body').value === '');
        await admin.goto(fixture.baseUrl + '/Pengurus/SapaPakRt');
        await admin.waitForFunction(() => document.querySelector('[data-chat-log]').textContent.includes('BROWSER_WARGA_KE_KETUA'));
        await resident.bringToFront();
        await resident.locator('[data-chat-log]').evaluate(el => { el.scrollTop = 0; });
        await resident.locator('#sapa-body').focus();
        await admin.locator('#sapa-body').fill('BROWSER_BALASAN_KETUA');
        await admin.getByRole('button', { name: 'Kirim pesan', exact: true }).click();
        await admin.waitForFunction(() => document.querySelector('#sapa-body').value === '');
        await resident.bringToFront();
        await resident.waitForFunction(() => document.querySelector('[data-chat-log]').textContent.includes('BROWSER_BALASAN_KETUA'));
        assert.equal(await resident.locator('#sapa-body').evaluate(el => document.activeElement === el), true, 'Polling stole composer focus');
        assert.equal(await resident.locator('[data-chat-log]').evaluate(el => el.scrollTop < 10), true, 'Incoming message moved the history scroll');
        assert.equal(await resident.locator('[data-chat-new]').isVisible(), true);
        await resident.locator('[data-chat-new]').click();
        await resident.waitForFunction(() => document.querySelector('[data-chat-log]').scrollHeight - document.querySelector('[data-chat-log]').scrollTop - document.querySelector('[data-chat-log]').clientHeight < 45);
        await resident.waitForFunction(async () => {
            const feed = await (await fetch('/Notifications/Feed')).json();
            return !feed.items.some(x => x.url === '/Warga/SapaPakRt' && !x.read);
        });
        await resident.reload();
        assert.equal(await resident.locator('[data-chat-log]').textContent().then(x => x.includes('BROWSER_BALASAN_KETUA')), true, 'Reply was not persisted');
        const out = path.join(__dirname, 'artifacts'); fs.mkdirSync(out, { recursive: true });
        await admin.screenshot({ path: path.join(out, 'sapa-chat-chairman.png'), fullPage: true });
        await resident.setViewportSize({ width: 390, height: 844 });
        assert.equal(await resident.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true, 'Mobile page overflowed');
        assert.equal(await resident.locator('[data-chat-log]').evaluate(el => el.scrollWidth <= el.clientWidth), true, 'Long message overflowed');
        await resident.screenshot({ path: path.join(out, 'sapa-chat-mobile.png'), fullPage: true });
        // A black-holed send must release the composer while preserving an unchanged retry.
        let stalledRoute;
        await resident.route('**/Chat/Send', route => { stalledRoute = route; });
        await resident.locator('#sapa-body').fill('DRAFT_SURVIVES_TIMEOUT');
        const retryKey = await resident.locator('[name=ClientMessageId]').inputValue();
        await resident.getByRole('button', { name: 'Kirim pesan', exact: true }).click();
        await resident.waitForFunction(() => !document.querySelector('[data-chat-compose] button[type=submit]').disabled, null, { timeout: 15000 });
        assert.equal(await resident.locator('#sapa-body').inputValue(), 'DRAFT_SURVIVES_TIMEOUT');
        assert.equal(await resident.locator('#sapa-body').evaluate(el => el.readOnly), false);
        assert.equal(await resident.locator('[name=ClientMessageId]').inputValue(), retryKey);
        assert.equal(await resident.locator('[data-chat-error]').textContent().then(Boolean), true);
        await resident.unroute('**/Chat/Send');
        if (stalledRoute) await stalledRoute.abort().catch(() => {});
        await resident.getByRole('button', { name: 'Kirim pesan', exact: true }).click();
        await resident.waitForFunction(() => document.querySelector('#sapa-body').value === '');
        // Reconcile newest-first ordering and the bounded thread set without destroying focus.
        const realThreads = await (await aContext.request.get(fixture.baseUrl + '/Chat/Threads')).json();
        const fakeNew = { ...realThreads[0], id: 2147483002, name: 'Newest test thread', unread: 2 };
        const fakeOlder = { ...realThreads[0], id: 2147483001, name: 'Older test thread', unread: 1 };
        let threadResponse = [fakeNew, fakeOlder, ...realThreads];
        await admin.route('**/Chat/Threads?*', route => route.fulfill({ json: threadResponse }));
        await admin.bringToFront();
        const order = page => page.locator('[data-chat-threads] [data-thread-id]').evaluateAll(nodes => nodes.map(n => Number(n.dataset.threadId)));
        await admin.waitForFunction(() => document.querySelector('[data-chat-threads] a')?.dataset.threadId === '2147483002');
        assert.deepEqual(await order(admin), threadResponse.map(x => x.id));
        const focusedThread = admin.locator(`[data-thread-id="${realThreads[0].id}"]`);
        await focusedThread.focus();
        threadResponse = [{ ...realThreads[0], unread: 7 }, fakeNew];
        await admin.waitForFunction(id => document.querySelector(`[data-thread-id="${id}"] [data-thread-unread]`).textContent.startsWith('7 '), realThreads[0].id);
        assert.equal(await focusedThread.evaluate(el => el === document.activeElement), true);
        await admin.locator('#sapa-body').focus();
        await admin.waitForFunction(id => {
            const nodes = Array.from(document.querySelectorAll('[data-chat-threads] [data-thread-id]'));
            return nodes.length === 2 && Number(nodes[0].dataset.threadId) === id;
        }, realThreads[0].id);
        assert.deepEqual(await order(admin), threadResponse.map(x => x.id));
        await admin.unroute('**/Chat/Threads?*');
        // Progressive enhancement: native send and redirect also work without JavaScript.
        const nativeContext = await browser.newContext({ javaScriptEnabled: false });
        const native = await nativeContext.newPage();
        await login(native, 'warga_pengumuman_uji', 'warga');
        await native.goto(fixture.baseUrl + '/Warga/SapaPakRt');
        await native.locator('#sapa-body').fill('NATIVE_FORM_CHAT');
        await native.getByRole('button', { name: 'Kirim pesan', exact: true }).click();
        assert.equal(await native.locator('[data-chat-log]').textContent().then(x => x.includes('NATIVE_FORM_CHAT')), true);
        await native.getByRole('button', { name: 'Tandai pesan di atas sudah dibaca', exact: true }).click();
        await native.goto(fixture.baseUrl + '/Warga/JanjiTemu');
        assert.equal(await native.getByRole('heading', { name: 'Janji Temu', exact: true }).count(), 1);
        assert.equal(await native.locator('form[action="/Warga/JanjiTemu"] input[type=date]').count(), 1);
        assert.equal(await native.locator('[data-chat-compose]').count(), 0);
        assert.deepEqual(errors, []);
        console.log('PASS: Chrome two-context chat/reply, persistent history, safe HTML, older messages, preserved focus/scroll, unread clearing, 390px layout, native no-JS forms, stalled-send recovery/retry and focused thread-list reconciliation.');
    } finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
