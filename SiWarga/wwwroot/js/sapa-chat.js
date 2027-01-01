(() => {
    'use strict';
    const root = document.querySelector('[data-sapa-chat]');
    if (!root) return;
    const log = root.querySelector('[data-chat-log]');
    const form = root.querySelector('[data-chat-compose]');
    const older = root.querySelector('[data-chat-older]');
    const newButton = root.querySelector('[data-chat-new]');
    const error = root.querySelector('[data-chat-error]');
    const status = root.querySelector('[data-chat-status]');
    let conversation = Number(root.dataset.conversation) || null;
    let polling = false, sending = false, reading = false, stopped = false, readThrough = 0;
    const ids = () => Array.from(log?.querySelectorAll('[data-message-id]') || [], x => Number(x.dataset.messageId));
    const nearBottom = () => !log || log.scrollHeight - log.scrollTop - log.clientHeight < 45;
    const token = () => form?.elements.__RequestVerificationToken.value;
    const bottom = () => { if (log) log.scrollTop = log.scrollHeight; if (newButton) newButton.hidden = true; };
    async function request(url, options = {}) {
        let response;
        try {
            response = await fetch(url, { credentials: 'same-origin', cache: 'no-store', redirect: 'error',
                signal: AbortSignal.timeout(12000), ...options, headers: { Accept: 'application/json', ...options.headers } });
        } catch {
            throw new Error('Koneksi terputus atau terlalu lama. Pesan tetap tersimpan di kolom pesan. Coba kirim kembali atau masuk ulang jika sesi berakhir.');
        }
        if (!response.ok) {
            const data = await response.json().catch(() => ({}));
            throw new Error(data.error || 'Pesan belum berhasil diproses. Coba lagi atau masuk kembali jika sesi berakhir.');
        }
        return response.status === 204 ? null : response.json();
    }
    const timeFormat = new Intl.DateTimeFormat('id-ID', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Jakarta' });
    function message(item) {
        const article = document.createElement('article');
        article.className = 'sapa-message' + (item.mine ? ' sapa-message--mine' : '');
        article.dataset.messageId = item.id;
        const name = document.createElement('strong'); name.textContent = item.mine ? 'Anda' : item.sender;
        const body = document.createElement('p'); body.textContent = item.body;
        const time = document.createElement('time'); time.dateTime = item.sentAt; time.textContent = timeFormat.format(new Date(item.sentAt)) + ' WIB';
        article.append(name, body, time); return article;
    }
    async function markRead() {
        const latest = Math.max(0, ...ids());
        if (!conversation || !latest || latest <= readThrough || reading || document.hidden || !nearBottom()) return;
        reading = true;
        try {
            await request('/Chat/Read', { method: 'POST', body: new URLSearchParams({ conversationId: conversation,
                lastMessageId: latest, __RequestVerificationToken: token() }) });
            readThrough = latest;
            document.dispatchEvent(new Event('siwarga:notifications-changed'));
        } catch { /* Retry on the next poll, retaining unread state until the request succeeds. */ }
        finally { reading = false; }
    }
    function merge(feed, prepend = false) {
        if (!log) return;
        if (feed.conversationId) { conversation = feed.conversationId; form.elements.ConversationId.value = conversation; }
        const known = new Set(ids()), wasBottom = nearBottom(), height = log.scrollHeight, top = log.scrollTop;
        const fresh = feed.messages.filter(x => !known.has(x.id));
        if (prepend) log.setAttribute('aria-live', 'off');
        const fragment = document.createDocumentFragment(); fresh.forEach(x => fragment.append(message(x)));
        if (prepend) { log.prepend(fragment); log.scrollTop = top + log.scrollHeight - height; log.setAttribute('aria-live', 'polite'); }
        else {
            log.append(fragment);
            if (wasBottom) bottom(); else if (fresh.length) newButton.hidden = false;
        }
        root.querySelector('[data-chat-empty]').hidden = ids().length > 0;
        if (prepend || known.size === 0) older.hidden = !feed.hasOlder;
        if (!prepend) void markRead();
    }
    async function refreshThreads() {
        const nav = root.querySelector('[data-chat-threads]');
        if (!nav) return;
        const threads = await request('/Chat/Threads?' + new URLSearchParams({ search: root.dataset.search || '' }));
        const existing = new Map(Array.from(nav.querySelectorAll('[data-thread-id]'), x => [Number(x.dataset.threadId), x]));
        const focused = nav.contains(document.activeElement), wanted = new Set(threads.map(x => x.id));
        // Moving DOM nodes can blur a keyboard-focused link. Defer reconciliation while the list has focus.
        for (const thread of threads) {
            let link = existing.get(thread.id);
            if (!link) {
                link = document.createElement('a'); link.dataset.threadId = thread.id;
                link.href = '/Pengurus/SapaPakRt/' + thread.id + '?' + new URLSearchParams({ search: root.dataset.search || '' });
                const name = document.createElement('strong'); name.dataset.threadName = '';
                const user = document.createElement('span'); user.dataset.threadUser = '';
                const unread = document.createElement('span'); unread.dataset.threadUnread = '';
                link.append(name, user, unread); nav.append(link);
            }
            link.querySelector('[data-thread-name]').textContent = thread.name;
            link.querySelector('[data-thread-user]').textContent = '@' + thread.username;
            link.querySelector('[data-thread-unread]').textContent = thread.unread ? thread.unread + ' pesan belum dibaca' : 'Sudah dibaca';
            if (thread.id === conversation) link.setAttribute('aria-current', 'page');
            if (!focused) nav.append(link);
        }
        if (!focused) for (const [id, link] of existing) if (!wanted.has(id)) link.remove();
        root.querySelector('[data-thread-empty]').hidden = threads.length > 0;
    }
    async function poll() {
        if (polling || stopped || document.hidden) return;
        polling = true;
        try {
            if (log) {
                const query = new URLSearchParams({ after: Math.max(0, ...ids()) });
                if (conversation) query.set('conversationId', conversation);
                merge(await request('/Chat/Feed?' + query));
                status.textContent = '';
            }
            await refreshThreads();
        } catch { if (status) status.textContent = 'Pembaruan chat tertunda. Periksa koneksi atau masuk kembali jika sesi berakhir.'; }
        finally { polling = false; }
    }
    if (form) {
        form.addEventListener('submit', async event => {
            event.preventDefault();
            if (sending) return;
            if (!form.elements.Body.value.trim()) { error.textContent = 'Tuliskan pesan Anda.'; return; }
            sending = true; error.textContent = '';
            const button = form.querySelector('[type=submit]'), textarea = form.elements.Body;
            const data = new FormData(form); button.disabled = true; textarea.readOnly = true;
            try {
                const result = await request('/Chat/Send', { method: 'POST', body: data });
                conversation = result.conversationId; form.elements.ConversationId.value = conversation;
                textarea.value = ''; form.elements.ClientMessageId.value = crypto.randomUUID();
                await poll();
            } catch (ex) { error.textContent = ex.message; }
            finally { sending = false; button.disabled = false; textarea.readOnly = false; }
        });
        // An edited draft represents a different send; an unchanged retry keeps its idempotency key.
        form.elements.Body.addEventListener('input', () => { form.elements.ClientMessageId.value = crypto.randomUUID(); });
        older.addEventListener('click', async () => {
            older.disabled = true;
            try {
                const feed = await request('/Chat/Feed?' + new URLSearchParams({ conversationId: conversation, before: Math.min(...ids()) }));
                merge(feed, true);
            } catch (ex) { error.textContent = ex.message; }
            finally { older.disabled = false; }
        });
        newButton.addEventListener('click', () => { bottom(); void markRead(); });
        log.addEventListener('scroll', () => { if (nearBottom()) { newButton.hidden = true; void markRead(); } }, { passive: true });
        bottom(); void markRead();
    }
    let timer = null;
    const resume = () => { stopped = false; if (timer === null) timer = window.setInterval(poll, 5000); void poll(); };
    document.addEventListener('visibilitychange', () => { if (!document.hidden) void poll(); });
    window.addEventListener('pagehide', () => { stopped = true; window.clearInterval(timer); timer = null; });
    window.addEventListener('pageshow', resume);
    resume();
})();
