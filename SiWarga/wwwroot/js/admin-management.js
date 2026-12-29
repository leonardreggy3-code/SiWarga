function matchesManagementFilter(rowStatus, filter, text, query) {
  return (filter === "all" || rowStatus === filter)
    && text.toLocaleLowerCase("id").includes(query.trim().toLocaleLowerCase("id"));
}

function initAdminReview(panel) {
  const rows = [...panel.querySelectorAll("[data-review-row]")];
  const filters = [...panel.querySelectorAll("[data-review-filter]")];
  const details = [...panel.querySelectorAll("[data-review-detail]")];
  const search = panel.querySelector("[data-review-search]");
  const empty = panel.querySelector("[data-review-empty]");
  const feedback = panel.querySelector("[data-management-feedback]");
  let activeFilter = panel.dataset.initialFilter;
  let selectedRow = null;

  function updateDetail() {
    rows.forEach((row) => {
      const selected = row === selectedRow;
      row.classList.toggle("is-selected", selected);
      row.querySelector("[data-review-select]").setAttribute("aria-expanded", String(selected));
    });

    for (const detail of details) {
      detail.hidden = detail.dataset.reviewDetail !== selectedRow?.dataset.reviewRow;
      if (detail.hidden) continue;

      const status = selectedRow.dataset.status;
      const actions = [...detail.querySelectorAll("[data-review-to]")];
      for (const button of actions) {
        button.hidden = !button.dataset.from.split(" ").includes(status);
      }

      const editor = detail.querySelector("[data-note-editor]");
      const readout = detail.querySelector("[data-note-readout]");
      const note = detail.querySelector("[data-note-text]");
      editor.hidden = !actions.some((button) => !button.hidden);
      readout.hidden = !editor.hidden || !note.textContent.trim()
        || (readout.dataset.noteFor && readout.dataset.noteFor !== status);
    }
  }

  function render() {
    for (const filter of filters) {
      const key = filter.dataset.reviewFilter;
      filter.setAttribute("aria-pressed", String(key === activeFilter));
      const count = filter.querySelector("[data-review-count]");
      if (count) count.textContent = rows.filter((row) => row.dataset.status === key).length;
    }

    for (const row of rows) {
      row.hidden = !matchesManagementFilter(row.dataset.status, activeFilter, row.dataset.searchValue, search.value);
    }

    const firstVisible = rows.find((row) => !row.hidden);
    empty.hidden = Boolean(firstVisible);
    if (!selectedRow || selectedRow.hidden) selectedRow = firstVisible ?? null;
    updateDetail();
  }

  for (const filter of filters) {
    filter.addEventListener("click", () => {
      activeFilter = filter.dataset.reviewFilter;
      render();
    });
  }

  search.addEventListener("input", render);

  for (const row of rows) {
    row.querySelector("[data-review-select]").addEventListener("click", () => {
      selectedRow = row;
      updateDetail();
      details.find((detail) => !detail.hidden)?.querySelector("h2").focus();
    });
  }

  for (const detail of details) {
    const note = detail.querySelector("[data-note-input]");
    note.addEventListener("input", () => note.setCustomValidity(""));

    for (const button of detail.querySelectorAll("[data-review-to]")) {
      button.addEventListener("click", () => {
        const row = rows.find((item) => item.dataset.reviewRow === detail.dataset.reviewDetail);
        const nextFilter = filters.find((filter) => filter.dataset.reviewFilter === button.dataset.reviewTo);
        if (!row || !nextFilter || !button.dataset.from.split(" ").includes(row.dataset.status)) return;

        const message = note.value.trim();
        if (button.hasAttribute("data-requires-note") && !message) {
          note.setCustomValidity(button.dataset.noteMessage || "Tulis catatan perbaikan untuk warga.");
          note.reportValidity();
          return;
        }
        note.setCustomValidity("");

        const status = nextFilter.dataset.reviewFilter;
        const label = nextFilter.dataset.filterLabel;
        row.dataset.status = status;
        detail.querySelector("[data-note-text]").textContent = message;
        for (const badge of [...row.querySelectorAll("[data-review-badge]"), ...detail.querySelectorAll("[data-review-badge]")]) {
          badge.dataset.state = status;
          badge.textContent = label;
        }

        selectedRow = row;
        if (activeFilter !== "all") activeFilter = status;
        feedback.textContent = "Status pratinjau diperbarui menjadi " + label + ".";
        render();
        detail.querySelector("h2").focus();
      });
    }
  }

  render();
}

function initAdminPopulation(panel) {
  const list = panel.querySelector("[data-resident-list]");
  const search = panel.querySelector("[data-resident-search]");
  const filter = panel.querySelector("[data-resident-filter]");
  const empty = panel.querySelector("[data-resident-empty]");
  const detail = panel.querySelector("[data-family-detail]");
  const feedback = panel.querySelector("[data-management-feedback]");
  const membersToggle = detail.querySelector("[data-family-members-toggle]");
  const membersList = detail.querySelector("[data-family-members]");
  const dialog = panel.querySelector("[data-resident-dialog]");
  const form = panel.querySelector("[data-resident-form]");
  const nameField = form.elements.namedItem("residentName");
  const nikField = form.elements.namedItem("nikEnding");
  const familyField = form.elements.namedItem("familyId");
  const statusField = form.elements.namedItem("status");
  const families = new Map([...familyField.options].map((option) => [option.value, option.dataset]));
  const rows = () => [...list.querySelectorAll("[data-resident-row]")];
  const nameOf = (row) => row.querySelector("[data-resident-name]").textContent;
  let selectedRow = null;
  let editingRow = null;

  function showMembers(show) {
    membersList.hidden = !show;
    membersToggle.setAttribute("aria-expanded", String(show));
    membersToggle.textContent = show ? "Sembunyikan Anggota" : "Lihat Anggota";
  }

  function selectRow(row) {
    selectedRow = row;
    for (const item of rows()) {
      item.classList.toggle("is-selected", item === selectedRow);
      item.querySelector("[data-resident-details]").setAttribute("aria-expanded", String(item === selectedRow));
    }

    detail.hidden = !selectedRow;
    if (!selectedRow) return;

    const familyId = selectedRow.dataset.familyId;
    const family = families.get(familyId);
    const members = rows().filter((item) => item.dataset.familyId === familyId);
    detail.querySelector("[data-family-card]").textContent = family.card;
    detail.querySelector("[data-family-head]").textContent = family.head;
    detail.querySelector("[data-family-count]").textContent = members.length + " orang";

    membersList.replaceChildren(...members.map((item) => {
      const member = document.createElement("li");
      member.textContent = nameOf(item);
      return member;
    }));
    showMembers(false);
  }

  function render() {
    const records = rows();
    for (const row of records) {
      const nik = row.querySelector("[data-resident-nik]").textContent;
      row.hidden = !matchesManagementFilter(row.dataset.status, filter.value, nameOf(row) + " " + nik, search.value);
    }
    const firstVisible = records.find((row) => !row.hidden);
    empty.hidden = Boolean(firstVisible);
    if (!selectedRow || selectedRow.hidden) selectRow(firstVisible ?? null);
  }

  function openEditor(row = null) {
    editingRow = row;
    form.reset();
    nameField.setCustomValidity("");
    nikField.setCustomValidity("");
    dialog.querySelector("[data-editor-title]").textContent = row ? "Ubah Data Penduduk" : "Tambah Data Penduduk";
    if (row) {
      nameField.value = nameOf(row);
      nikField.value = row.dataset.nikEnding;
      familyField.value = row.dataset.familyId;
      statusField.value = row.dataset.status;
    }
    dialog.showModal();
  }

  list.addEventListener("click", (event) => {
    const button = event.target.closest("[data-resident-details]");
    if (!button) return;
    selectRow(button.closest("[data-resident-row]"));
    detail.querySelector("h2").focus();
  });

  search.addEventListener("input", render);
  filter.addEventListener("change", render);
  membersToggle.addEventListener("click", () => showMembers(membersList.hidden));
  panel.querySelector("[data-resident-add]").addEventListener("click", () => openEditor());
  panel.querySelector("[data-resident-edit]").addEventListener("click", () => openEditor(selectedRow));
  dialog.querySelector("[data-resident-cancel]").addEventListener("click", () => dialog.close());
  nameField.addEventListener("input", () => nameField.setCustomValidity(""));
  nikField.addEventListener("input", () => nikField.setCustomValidity(""));

  form.addEventListener("submit", (event) => {
    event.preventDefault();
    const name = nameField.value.trim();
    if (!name) {
      nameField.setCustomValidity("Masukkan nama penduduk.");
      nameField.reportValidity();
      return;
    }

    const records = rows();
    if (records.some((row) => row !== editingRow && row.dataset.nikEnding === nikField.value)) {
      nikField.setCustomValidity("Empat digit ini sudah dipakai oleh data contoh lain.");
      nikField.reportValidity();
      return;
    }

    const family = families.get(familyField.value);
    const row = editingRow ?? records[0].cloneNode(true);
    row.dataset.familyId = familyField.value;
    row.dataset.nikEnding = nikField.value;
    row.dataset.status = statusField.value;
    row.querySelector("[data-resident-nik]").textContent = "3175••••••••" + nikField.value;
    row.querySelector("[data-resident-name]").textContent = name;
    row.querySelector("[data-resident-card]").textContent = family.card;
    row.querySelector("[data-resident-address]").textContent = family.address;
    row.querySelector("[data-resident-details]").setAttribute("aria-label", "Detail keluarga " + name);
    const badge = row.querySelector("[data-resident-status]");
    badge.dataset.state = statusField.value;
    badge.textContent = statusField.selectedOptions[0].textContent;

    if (!editingRow) {
      row.querySelector("[data-resident-number]").textContent = records.length + 1;
      list.append(row);
    }

    panel.querySelector("[data-resident-count]").textContent = rows().length;
    feedback.textContent = "Data " + name + (editingRow ? " diperbarui" : " ditambahkan") + " di pratinjau.";
    search.value = "";
    filter.value = "all";
    selectRow(row);
    render();
    dialog.close();
  });

  render();
}

document.querySelectorAll("[data-review-panel]").forEach(initAdminReview);
document.querySelectorAll("[data-population-panel]").forEach(initAdminPopulation);
