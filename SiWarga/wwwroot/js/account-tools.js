(() => {
  const tools = document.querySelector("[data-account-tools]");
  if (!(tools instanceof HTMLElement)) return;
  const profileToggle = tools.querySelector("[data-profile-toggle]");
  const profileLinks = tools.querySelector("[data-profile-links]");
  const bell = tools.querySelector("[data-live-notification-toggle]");
  const panel = tools.querySelector("[data-live-notification-panel]");
  const list = tools.querySelector("[data-notification-list]");
  const status = tools.querySelector("[data-notification-status]");
  const dot = tools.querySelector("[data-unread-dot]");
  const count = tools.querySelector("[data-unread-count]");
  const readButton = tools.querySelector("[data-notification-read-visible]");
  const token = tools.querySelector('[name="__RequestVerificationToken"]')?.value;
  let visibleIds = [];
  let generation = 0;
  let polling = false;

  const closeProfile = () => { profileLinks.hidden = true; profileToggle.setAttribute("aria-expanded", "false"); };
  const closeNotifications = () => { panel.hidden = true; bell.setAttribute("aria-expanded", "false"); };
  profileToggle.addEventListener("click", () => {
    const open = profileLinks.hidden;
    closeNotifications(); profileLinks.hidden = !open;
    profileToggle.setAttribute("aria-expanded", String(open));
  });

  const render = feed => {
    visibleIds = feed.visibleIds;
    dot.hidden = feed.unread === 0;
    bell.setAttribute("aria-label", feed.unread ? `Notifikasi, ${feed.unread} belum dibaca` : "Notifikasi, tidak ada yang belum dibaca");
    count.textContent = `${feed.unread} belum dibaca`;
    list.replaceChildren();
    for (const item of feed.items) {
      const li = document.createElement("li");
      li.className = item.read ? "is-read" : "is-unread";
      const link = document.createElement("a");
      if (!item.url.startsWith("/") || item.url.startsWith("//")) continue;
      link.href = item.url;
      const title = document.createElement("strong"); title.textContent = item.title;
      const message = document.createElement("span"); message.textContent = item.message;
      const time = document.createElement("time"); time.dateTime = item.createdAt;
      time.textContent = new Date(item.createdAt).toLocaleString("id-ID", { timeZone: "Asia/Jakarta", day: "2-digit", month: "short", hour: "2-digit", minute: "2-digit" }) + " WIB";
      link.append(title, message, time);
      link.addEventListener("click", async event => {
        if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
        event.preventDefault();
        try { await markRead([item.id]); } catch { /* The protected destination remains usable if read tracking is unavailable. */ }
        window.location.assign(link.href);
      });
      li.append(link); list.append(li);
    }
    status.textContent = feed.items.length ? "" : "Belum ada notifikasi.";
    readButton.disabled = !feed.items.some(item => !item.read);
  };

  const json = async (url, options = {}) => {
    const response = await fetch(url, { ...options, credentials: "same-origin", cache: "no-store", signal: AbortSignal.timeout(12000) });
    if (!response.ok || !response.headers.get("content-type")?.includes("application/json")) throw new Error("Notifications unavailable");
    return response.json();
  };
  const markRead = async ids => {
    if (!ids.length) return;
    const version = ++generation;
    const body = new URLSearchParams({ __RequestVerificationToken: token });
    ids.forEach(id => body.append("ids", String(id)));
    const feed = await json(tools.dataset.readUrl, { method: "POST", body });
    if (version === generation) render(feed);
  };
  const refresh = async readVisible => {
    const version = ++generation;
    try {
      const feed = await json(tools.dataset.feedUrl);
      if (version !== generation) return;
      render(feed);
      // Mark only IDs actually rendered from this snapshot; later arrivals remain unread.
      if (readVisible && !panel.hidden && feed.items.some(item => !item.read)) await markRead([...visibleIds]);
    } catch {
      if (version === generation && !panel.hidden) status.textContent = "Notifikasi belum dapat dimuat. Tutup lalu buka panel untuk mencoba lagi.";
    }
  };
  bell.addEventListener("click", () => {
    const open = panel.hidden;
    closeProfile(); panel.hidden = !open; bell.setAttribute("aria-expanded", String(open));
    if (open) refresh(true);
  });
  readButton.addEventListener("click", async () => {
    readButton.disabled = true;
    try { await markRead([...visibleIds]); }
    catch { status.textContent = "Status baca belum tersimpan. Silakan coba lagi."; readButton.disabled = false; }
  });
  document.addEventListener("click", event => {
    if (!tools.contains(event.target)) { closeProfile(); closeNotifications(); }
  });
  document.addEventListener("keydown", event => {
    if (event.key !== "Escape") return;
    if (!profileLinks.hidden) { closeProfile(); profileToggle.focus(); }
    if (!panel.hidden) { closeNotifications(); bell.focus(); }
  });
  const poll = async () => {
    if (document.hidden || polling) return;
    polling = true;
    try { await refresh(false); } finally { polling = false; }
  };
  document.addEventListener("visibilitychange", () => { if (!document.hidden) poll(); });
  document.addEventListener("siwarga:notifications-changed", poll);
  let interval = null;
  const resumePolling = () => {
    if (interval === null) interval = window.setInterval(poll, 30000);
    poll();
  };
  window.addEventListener("pageshow", resumePolling);
  window.addEventListener("pagehide", () => { window.clearInterval(interval); interval = null; });
  resumePolling();
})();
