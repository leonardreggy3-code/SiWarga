const adminDateFormatter = new Intl.DateTimeFormat("id-ID", { day: "numeric", month: "short", year: "numeric" });
const adminImageTypes = ["image/jpeg", "image/png", "image/webp"];

function formatOperationsDate(date) {
  return adminDateFormatter.format(new Date(date + "T12:00:00"));
}

function watchRequiredText(form, fieldNames) {
  const fields = fieldNames.map((name) => form.elements.namedItem(name));
  for (const field of fields) {
    field.addEventListener("input", () => field.setCustomValidity(""));
  }
  return () => {
    const blank = fields.find((field) => !field.value.trim());
    if (!blank) return true;
    blank.setCustomValidity("Isi kolom ini sebelum menyimpan.");
    blank.reportValidity();
    return false;
  };
}

async function createAdminImagePreview(file) {
  if (!file) return null;
  if (!adminImageTypes.includes(file.type) || file.size > 5 * 1024 * 1024) {
    throw new Error("Pilih gambar JPG, PNG, atau WebP dengan ukuran maksimal 5 MB.");
  }

  const url = URL.createObjectURL(file);
  try {
    const image = new Image();
    image.src = url;
    await image.decode();
    return url;
  } catch {
    URL.revokeObjectURL(url);
    throw new Error("Gambar tidak dapat dibuka. Pilih file gambar lain.");
  }
}

function initAdminAppointmentSchedule(form) {
  const panel = form.closest("[data-review-panel]");
  const detail = form.closest("[data-review-detail]");
  const row = [...panel.querySelectorAll("[data-review-row]")]
    .find((item) => item.dataset.reviewRow === detail.dataset.reviewDetail);
  if (!row) return;

  const requireText = watchRequiredText(form, ["location"]);
  const submit = form.querySelector("button[type='submit']");
  const notice = panel.querySelector("[data-management-feedback]");

  submit.disabled = false;
  form.addEventListener("submit", (event) => {
    event.preventDefault();
    if (!requireText()) return;
    if (!["pending", "approved"].includes(row.dataset.status)) return;

    const date = form.elements.namedItem("date").value;
    const time = form.elements.namedItem("time").value;
    const location = form.elements.namedItem("location").value.trim();
    const dateLabel = formatOperationsDate(date);
    const timeLabel = time.replace(":", ".") + " WIB";

    const rowDate = row.querySelector("[data-schedule-row-date]");
    rowDate.dateTime = date;
    rowDate.textContent = dateLabel;
    const rowTime = row.querySelector("[data-schedule-row-time]");
    rowTime.dateTime = time;
    rowTime.textContent = timeLabel;
    detail.querySelector("[data-schedule-summary]").textContent = dateLabel + ", " + timeLabel + " · " + location;
    notice.textContent = "Jadwal diperbarui di pratinjau.";
  });
}

function initAdminPublications(panel) {
  const list = panel.querySelector("[data-publication-list]");
  const template = panel.querySelector("[data-publication-template]");
  const dialog = panel.querySelector("[data-publication-dialog]");
  const form = panel.querySelector("[data-publication-form]");
  const search = panel.querySelector("[data-publication-search]");
  const filter = panel.querySelector("[data-publication-filter]");
  const empty = panel.querySelector("[data-publication-empty]");
  const feedback = panel.querySelector("[data-publication-feedback]");
  const submit = form.querySelector("button[type='submit']");
  const title = form.elements.namedItem("title");
  const category = form.elements.namedItem("category");
  const date = form.elements.namedItem("date");
  const description = form.elements.namedItem("description");
  const photo = form.elements.namedItem("photo");
  const kind = panel.dataset.publicationKind;
  const requireText = watchRequiredText(form, ["title", "description"]);
  const imageUrls = new Map();
  let editing = null;

  function render() {
    const query = search.value.trim().toLocaleLowerCase("id");
    const cards = [...list.children];
    for (const card of cards) {
      const heading = card.querySelector("[data-publication-title]").textContent;
      const categoryName = card.querySelector("[data-publication-category]").textContent;
      const matchesStatus = filter.value === "all" || card.dataset.status === filter.value;
      card.hidden = !matchesStatus || !(heading + " " + categoryName).toLocaleLowerCase("id").includes(query);
    }
    empty.hidden = cards.some((card) => !card.hidden);
  }

  function openEditor(card = null) {
    editing = card;
    form.reset();
    title.setCustomValidity("");
    description.setCustomValidity("");
    photo?.setCustomValidity("");
    dialog.querySelector("[data-publication-editor-title]").textContent = (card ? "Ubah " : "Tambah ") + kind;
    if (card) {
      title.value = card.querySelector("[data-publication-title]").textContent;
      category.value = card.querySelector("[data-publication-category]").textContent;
      date.value = card.querySelector("[data-publication-date]").dateTime;
      description.value = card.querySelector("[data-publication-description]").textContent;
    }
    dialog.showModal();
  }

  function releaseImage(card) {
    const previousUrl = imageUrls.get(card);
    if (previousUrl) URL.revokeObjectURL(previousUrl);
    imageUrls.delete(card);
  }

  submit.disabled = false;
  panel.querySelector("[data-publication-add]").addEventListener("click", () => openEditor());
  dialog.querySelector("[data-publication-cancel]").addEventListener("click", () => {
    if (!submit.disabled) dialog.close();
  });
  dialog.addEventListener("cancel", (event) => {
    if (submit.disabled) event.preventDefault();
  });
  photo?.addEventListener("change", () => photo.setCustomValidity(""));
  search.addEventListener("input", render);
  filter.addEventListener("change", render);

  list.addEventListener("click", (event) => {
    const button = event.target.closest("button");
    const card = button?.closest("[data-publication-card]");
    if (!card) return;

    const heading = card.querySelector("[data-publication-title]").textContent;
    if (button.hasAttribute("data-publication-edit")) {
      openEditor(card);
    } else if (button.hasAttribute("data-publication-toggle")) {
      const publish = card.dataset.status === "draft";
      if (publish && photo && !imageUrls.has(card)) {
        openEditor(card);
        photo.setCustomValidity("Tambahkan foto sebelum menerbitkan dokumentasi.");
        photo.reportValidity();
        return;
      }

      const badge = card.querySelector("[data-publication-badge]");
      card.dataset.status = publish ? "published" : "draft";
      badge.dataset.state = publish ? "approved" : "draft";
      badge.textContent = publish ? "Terbit" : "Draf";
      button.textContent = publish ? "Tarik Publikasi" : "Terbitkan";
      feedback.textContent = heading + (publish ? " diterbitkan di pratinjau." : " dikembalikan ke draf.");
      render();
      if (card.hidden) filter.focus();
    } else if (button.hasAttribute("data-publication-remove")) {
      if (!window.confirm("Hapus “" + heading + "” dari pratinjau?")) return;
      releaseImage(card);
      card.remove();
      feedback.textContent = heading + " dihapus dari pratinjau.";
      render();
      filter.focus();
    }
  });

  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (submit.disabled || !requireText()) return;

    const values = new FormData(form);
    const heading = values.get("title").trim();
    const record = editing ?? template.content.firstElementChild.cloneNode(true);
    const file = photo?.files[0];
    let url = null;

    if (file) {
      submit.disabled = true;
      try {
        url = await createAdminImagePreview(file);
      } catch (error) {
        photo.setCustomValidity(error.message);
        photo.reportValidity();
        return;
      } finally {
        submit.disabled = false;
      }
    }

    record.querySelector("[data-publication-title]").textContent = heading;
    record.querySelector("[data-publication-category]").textContent = values.get("category");
    record.querySelector("[data-publication-description]").textContent = values.get("description").trim();
    const dateLabel = record.querySelector("[data-publication-date]");
    dateLabel.dateTime = values.get("date");
    dateLabel.textContent = formatOperationsDate(dateLabel.dateTime);

    if (photo) {
      const preview = record.querySelector("[data-publication-photo]");
      if (url) {
        releaseImage(record);
        imageUrls.set(record, url);
        preview.src = url;
        preview.hidden = false;
        record.querySelector("[data-photo-placeholder]").hidden = true;
      }
      preview.alt = "Foto " + heading;
    }

    if (!editing) list.prepend(record);
    feedback.textContent = heading + (editing ? " diperbarui di pratinjau." : " disimpan sebagai draf.");
    search.value = "";
    filter.value = "all";
    render();
    dialog.close();
  });

  render();
}

function initAdminMap(panel) {
  const form = panel.querySelector("[data-map-editor]");
  const submit = form.querySelector("button[type='submit']");
  const photo = form.elements.namedItem("photo");
  const requireText = watchRequiredText(form, ["title", "description"]);
  let currentUrl = null;
  submit.disabled = false;
  photo.addEventListener("change", () => photo.setCustomValidity(""));

  form.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (submit.disabled || !requireText()) return;

    const values = new FormData(form);
    const file = photo.files[0];
    const title = values.get("title").trim();
    const published = values.get("status") === "published";

    if (file) {
      submit.disabled = true;
      try {
        const url = await createAdminImagePreview(file);
        for (const image of panel.querySelectorAll("[data-admin-map-image]")) image.src = url;
        if (currentUrl) URL.revokeObjectURL(currentUrl);
        currentUrl = url;
        if (photo.files[0] === file) photo.value = "";
      } catch (error) {
        photo.setCustomValidity(error.message);
        photo.reportValidity();
        return;
      } finally {
        submit.disabled = false;
      }
    }

    for (const image of panel.querySelectorAll("[data-admin-map-image]")) image.alt = title;
    for (const label of panel.querySelectorAll("[data-map-name]")) label.textContent = title;
    panel.querySelector("[data-map-description]").textContent = values.get("description").trim();
    const badge = panel.querySelector("[data-map-visibility]");
    badge.dataset.state = published ? "approved" : "draft";
    badge.textContent = published ? "Terbit" : "Draf";
    panel.querySelector("[data-map-feedback]").textContent = "Denah diperbarui di pratinjau.";
  });
}

function initAdminSettings(panel) {
  const form = panel.querySelector("[data-settings-form]");
  const requireText = watchRequiredText(form, ["office", "hours"]);
  form.querySelector("button[type='submit']").disabled = false;

  form.addEventListener("submit", (event) => {
    event.preventDefault();
    if (!requireText()) return;

    const values = new FormData(form);
    const rt = values.get("rt").padStart(2, "0");
    const rw = values.get("rw");
    panel.querySelector("[data-settings-region]").textContent = "RT " + rt + (rw ? " / RW " + rw.padStart(2, "0") : "");
    for (const field of panel.querySelectorAll("[data-settings-preview]")) {
      field.textContent = values.get(field.dataset.settingsPreview).trim() || "Belum diisi";
    }
    panel.querySelector("[data-settings-feedback]").textContent = "Informasi RT diperbarui di pratinjau.";
  });
}

document.querySelectorAll("[data-admin-schedule-form]").forEach(initAdminAppointmentSchedule);
document.querySelectorAll("[data-admin-publications]").forEach(initAdminPublications);
document.querySelectorAll("[data-admin-map]").forEach(initAdminMap);
document.querySelectorAll("[data-admin-settings]").forEach(initAdminSettings);
