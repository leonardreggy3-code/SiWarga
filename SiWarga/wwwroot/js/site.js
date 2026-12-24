const mapDialog = document.querySelector("#map-dialog");

if (mapDialog instanceof HTMLDialogElement) {
  const mapOpenButtons = document.querySelectorAll("[data-map-open]");
  const mapCloseButton = mapDialog.querySelector("[data-map-close]");
  let lastMapTrigger = null;

  mapOpenButtons.forEach((button) => {
    button.addEventListener("click", () => {
      lastMapTrigger = button;
      mapDialog.showModal();
    });
  });

  mapCloseButton?.addEventListener("click", () => mapDialog.close());

  mapDialog.addEventListener("click", (event) => {
    if (event.target === mapDialog) {
      mapDialog.close();
    }
  });

  mapDialog.addEventListener("close", () => {
    lastMapTrigger?.focus();
  });
}

document.querySelectorAll("[data-ui-only-form]").forEach((form) => {
  const status = form.parentElement?.querySelector("[data-form-status]");
  const isRegistrationForm = form.hasAttribute("data-register-form");

  if (isRegistrationForm) {
    const password = form.querySelector("[data-password]");
    const confirmation = form.querySelector("[data-password-confirm]");

    const validatePasswordConfirmation = () => {
      if (password instanceof HTMLInputElement && confirmation instanceof HTMLInputElement) {
        confirmation.setCustomValidity(
          confirmation.value && confirmation.value !== password.value
            ? "Konfirmasi kata sandi belum sama."
            : ""
        );
      }
    };

    password?.addEventListener("input", validatePasswordConfirmation);
    confirmation?.addEventListener("input", validatePasswordConfirmation);
  }

  form.addEventListener("submit", (event) => {
    event.preventDefault();

    if (status instanceof HTMLElement) {
      status.textContent = isRegistrationForm
        ? "Form pendaftaran masih berupa tampilan. Data belum dikirim atau disimpan."
        : "Form login masih berupa tampilan. Data belum dikirim atau disimpan.";
      status.hidden = false;
    }
  });
});

const residentDashboard = document.querySelector("[data-dashboard-shell]");

if (residentDashboard instanceof HTMLElement) {
  const logoutDialog = residentDashboard.querySelector("[data-dashboard-logout-dialog]");
  const logoutOpenButton = residentDashboard.querySelector("[data-logout-open]");
  const logoutCancelButton = logoutDialog?.querySelector("[data-logout-cancel]");
  const logoutConfirmButton = logoutDialog?.querySelector("[data-logout-confirm]");
  const sidebarToggle = residentDashboard.querySelector("[data-sidebar-toggle]");
  const sidebarClose = residentDashboard.querySelector("[data-sidebar-close]");
  const notificationToggle = residentDashboard.querySelector("[data-notification-toggle]");
  const notificationPanel = residentDashboard.querySelector("#resident-notification-panel");
  const letterApplication = residentDashboard.querySelector("[data-letter-application-form]");
  const mobileNavigation = window.matchMedia("(max-width: 48rem)");

  if (logoutDialog instanceof HTMLDialogElement && logoutOpenButton instanceof HTMLButtonElement) {
    logoutOpenButton.addEventListener("click", () => logoutDialog.showModal());
    logoutCancelButton?.addEventListener("click", () => logoutDialog.close());
    logoutConfirmButton?.addEventListener("click", () => window.location.assign("/"));

    logoutDialog.addEventListener("click", (event) => {
      if (event.target === logoutDialog) {
        logoutDialog.close();
      }
    });
  }

  if (letterApplication instanceof HTMLElement) {
    const fileInputs = [...letterApplication.querySelectorAll("[data-letter-file]")];
    const feedback = letterApplication.querySelector("[data-letter-feedback]");
    const submitButton = letterApplication.querySelector("[data-letter-submit]");

    const showLetterFeedback = (message, isError = false) => {
      if (feedback instanceof HTMLElement) {
        feedback.textContent = message;
        feedback.classList.toggle("is-error", isError);
        feedback.hidden = false;
      }
    };

    fileInputs.forEach((input) => {
      if (!(input instanceof HTMLInputElement)) return;

      input.addEventListener("change", () => {
        const fileName = input.closest(".resident-application-document")?.querySelector("[data-file-name]");
        if (fileName instanceof HTMLElement) {
          fileName.textContent = input.files?.[0]?.name || "Belum ada berkas";
        }
      });
    });

    submitButton?.addEventListener("click", () => {
      const requiredFields = [...letterApplication.querySelectorAll("input[required], textarea[required]")];
      const invalidField = requiredFields.find((field) =>
        field instanceof HTMLInputElement || field instanceof HTMLTextAreaElement
          ? !field.checkValidity()
          : false);

      if (invalidField instanceof HTMLInputElement || invalidField instanceof HTMLTextAreaElement) {
        invalidField.reportValidity();
        return;
      }

      const missingFile = fileInputs.find((input) =>
        input instanceof HTMLInputElement
        && input.dataset.required === "true"
        && (!input.files || input.files.length === 0));

      if (missingFile instanceof HTMLInputElement) {
        showLetterFeedback("Pilih berkas KTP dan Kartu Keluarga yang ditandai wajib.", true);
        missingFile.focus();
        return;
      }

      showLetterFeedback("Formulir sudah siap. Pengajuan dan berkas belum dikirim atau disimpan karena database belum tersambung.");
    });

    letterApplication.addEventListener("keydown", (event) => {
      if (event.key === "Enter"
        && event.target instanceof HTMLInputElement
        && event.target.type !== "file"
        && event.target.type !== "date") {
        event.preventDefault();
        submitButton?.click();
      }
    });
  }

  const revisionFile = residentDashboard.querySelector("[data-revision-file]");
  const revisionFeedback = residentDashboard.querySelector("[data-revision-feedback]");
  revisionFile?.addEventListener("change", () => {
    if (!(revisionFile instanceof HTMLInputElement) || !(revisionFeedback instanceof HTMLElement)) return;
    const file = revisionFile.files?.[0];
    revisionFeedback.textContent = file
      ? `${file.name} dipilih. Berkas belum dikirim atau disimpan.`
      : "";
  });

  const cashPeriodForm = residentDashboard.querySelector("[data-cash-period-form]");
  const cashPeriodInput = cashPeriodForm?.querySelector("[data-cash-period]");
  if (cashPeriodForm instanceof HTMLFormElement && cashPeriodInput instanceof HTMLInputElement) {
    cashPeriodInput.addEventListener("change", () => cashPeriodForm.requestSubmit());
  }

  const inventoryPage = residentDashboard.querySelector("[data-inventory-page]");
  const inventoryForm = inventoryPage?.querySelector("[data-inventory-loan-form]");
  if (inventoryPage instanceof HTMLElement && inventoryForm instanceof HTMLFormElement) {
    const searchInput = inventoryPage.querySelector("[data-inventory-search]");
    const rows = [...inventoryPage.querySelectorAll("[data-inventory-row]")];
    const selectButtons = [...inventoryPage.querySelectorAll("[data-inventory-select]")];
    const emptyState = inventoryPage.querySelector("[data-inventory-empty]");
    const countLabel = inventoryPage.querySelector("[data-inventory-count]");
    const selectedName = inventoryForm.querySelector("[data-inventory-selected-name]");
    const selectedId = inventoryForm.querySelector("[data-inventory-selected-id]");
    const quantityInput = inventoryForm.querySelector("[data-inventory-quantity]");
    const stockNote = inventoryForm.querySelector("[data-inventory-stock-note]");
    const startDate = inventoryForm.querySelector("[data-inventory-start]");
    const returnDate = inventoryForm.querySelector("[data-inventory-return]");
    const feedback = inventoryForm.querySelector("[data-inventory-feedback]");
    const resetButton = inventoryForm.querySelector("[data-inventory-reset]");

    const updateSelectedItem = (button) => {
      const name = button.dataset.itemName || "";
      const id = button.dataset.itemId || "";
      const stock = Math.max(0, Number(button.dataset.itemStock) || 0);
      const unit = button.dataset.itemUnit || "unit";

      if (selectedName instanceof HTMLInputElement) selectedName.value = name;
      if (selectedId instanceof HTMLInputElement) selectedId.value = id;
      if (quantityInput instanceof HTMLInputElement) {
        quantityInput.max = String(stock);
        quantityInput.value = "";
      }
      if (stockNote instanceof HTMLElement) stockNote.textContent = `Stok tersedia ${stock} ${unit}`;
      if (feedback instanceof HTMLElement) feedback.hidden = true;

      selectButtons.forEach((item) => {
        const isSelected = item === button;
        item.classList.toggle("is-selected", isSelected);
        item.setAttribute("aria-pressed", String(isSelected));
      });
    };

    selectButtons.forEach((button) => {
      button.addEventListener("click", () => updateSelectedItem(button));
    });

    searchInput?.addEventListener("input", () => {
      const query = searchInput.value.trim().toLocaleLowerCase("id");
      let visibleCount = 0;
      rows.forEach((row) => {
        const matches = (row.dataset.inventoryName || "").toLocaleLowerCase("id").includes(query);
        row.hidden = !matches;
        if (matches) visibleCount += 1;
      });
      if (emptyState instanceof HTMLElement) emptyState.hidden = visibleCount !== 0;
      if (countLabel instanceof HTMLElement) countLabel.textContent = `Menampilkan ${visibleCount} barang`;
    });

    inventoryForm.addEventListener("submit", (event) => {
      event.preventDefault();
      if (!inventoryForm.reportValidity()) return;

      if (startDate instanceof HTMLInputElement && returnDate instanceof HTMLInputElement
        && startDate.value > returnDate.value) {
        returnDate.setCustomValidity("Tanggal kembali harus sama atau setelah tanggal pinjam.");
        returnDate.reportValidity();
        returnDate.addEventListener("input", () => returnDate.setCustomValidity(""), { once: true });
        return;
      }

      if (feedback instanceof HTMLElement) {
        feedback.textContent = "Permohonan sudah siap. Data belum dikirim atau disimpan karena database belum tersambung.";
        feedback.hidden = false;
      }
    });

    resetButton?.addEventListener("click", () => {
      inventoryForm.reset();
      const defaultSelection = selectButtons.find((button) => button.dataset.itemId === "1" && !button.disabled);
      if (defaultSelection instanceof HTMLButtonElement) updateSelectedItem(defaultSelection);
      if (feedback instanceof HTMLElement) feedback.hidden = true;
    });
  }

  const adminAidDialog = residentDashboard.querySelector("[data-admin-aid-dialog]");
  const adminAidOpen = residentDashboard.querySelector("[data-admin-aid-open]");
  const adminAidForm = residentDashboard.querySelector("[data-admin-aid-form]");
  const adminAidCloseButtons = residentDashboard.querySelectorAll("[data-admin-aid-close]");
  const adminAidList = residentDashboard.querySelector("[data-admin-aid-list]");
  const adminAidFeedback = residentDashboard.querySelector("[data-admin-aid-feedback]");

  if (adminAidDialog instanceof HTMLDialogElement && adminAidOpen instanceof HTMLButtonElement) {
    adminAidOpen.addEventListener("click", () => adminAidDialog.showModal());
    adminAidCloseButtons.forEach((button) => button.addEventListener("click", () => adminAidDialog.close()));
    adminAidDialog.addEventListener("click", (event) => {
      if (event.target === adminAidDialog) adminAidDialog.close();
    });

    if (adminAidForm instanceof HTMLFormElement && adminAidList instanceof HTMLTableSectionElement) {
      const nameInput = adminAidForm.querySelector("#admin-aid-name");
      const typeInput = adminAidForm.querySelector("#admin-aid-type");
      const publicationInput = adminAidForm.querySelector("#admin-aid-publication");
      const formFeedback = adminAidForm.querySelector("[data-admin-aid-dialog-feedback]");

      adminAidForm.addEventListener("submit", (event) => {
        event.preventDefault();
        if (!adminAidForm.reportValidity()
          || !(nameInput instanceof HTMLInputElement)
          || !(typeInput instanceof HTMLSelectElement)
          || !(publicationInput instanceof HTMLSelectElement)) return;

        const publicationLabel = publicationInput.value === "name-only"
          ? "Hanya Nama"
          : "Tidak Dipublikasikan";
        const row = document.createElement("tr");
        const numberCell = document.createElement("th");
        numberCell.scope = "row";
        numberCell.dataset.label = "No.";
        numberCell.dataset.aidNumber = "";
        numberCell.textContent = String(adminAidList.querySelectorAll("tr").length + 1);

        const nameCell = document.createElement("td");
        nameCell.dataset.label = "Nama Penerima";
        nameCell.textContent = nameInput.value.trim();
        const typeCell = document.createElement("td");
        typeCell.dataset.label = "Jenis Bansos";
        typeCell.textContent = typeInput.value;
        const publicationCell = document.createElement("td");
        publicationCell.dataset.label = "Status Publikasi";
        const publicationBadge = document.createElement("span");
        publicationBadge.className = `admin-aid-publication admin-aid-publication--${publicationInput.value}`;
        publicationBadge.textContent = publicationLabel;
        publicationCell.append(publicationBadge);
        row.append(numberCell, nameCell, typeCell, publicationCell);
        adminAidList.append(row);

        if (adminAidFeedback instanceof HTMLElement) {
          adminAidFeedback.textContent = "Data ditambahkan untuk pratinjau. Perubahan belum tersimpan ke database.";
          adminAidFeedback.hidden = false;
        }
        adminAidForm.reset();
        if (formFeedback instanceof HTMLElement) formFeedback.hidden = true;
        adminAidDialog.close();
      });
    }
  }

  const adminInventoryDialog = residentDashboard.querySelector("[data-admin-inventory-dialog]");
  const adminInventoryForm = residentDashboard.querySelector("[data-admin-inventory-form]");
  const adminInventoryList = residentDashboard.querySelector("[data-admin-inventory-list]");
  const adminLoanList = residentDashboard.querySelector("[data-admin-loan-list]");
  const adminInventoryFeedback = residentDashboard.querySelector("[data-admin-inventory-feedback]");

  if (adminInventoryDialog instanceof HTMLDialogElement
    && adminInventoryForm instanceof HTMLFormElement
    && adminInventoryList instanceof HTMLTableSectionElement) {
    const addButton = residentDashboard.querySelector("[data-admin-inventory-add]");
    const closeButtons = adminInventoryDialog.querySelectorAll("[data-admin-inventory-close]");
    const editIdInput = adminInventoryForm.querySelector("[data-admin-inventory-edit-id]");
    const nameInput = adminInventoryForm.querySelector("[data-admin-inventory-name]");
    const quantityInput = adminInventoryForm.querySelector("[data-admin-inventory-quantity]");
    const unitInput = adminInventoryForm.querySelector("[data-admin-inventory-unit]");
    const availableInput = adminInventoryForm.querySelector("[data-admin-inventory-available]");
    const dialogTitle = adminInventoryDialog.querySelector("#admin-inventory-dialog-title");
    const dialogFeedback = adminInventoryDialog.querySelector("[data-admin-inventory-dialog-feedback]");
    const searchInput = residentDashboard.querySelector("[data-admin-inventory-search]");

    const setInventoryFeedback = (message) => {
      if (adminInventoryFeedback instanceof HTMLElement) {
        adminInventoryFeedback.textContent = message;
        adminInventoryFeedback.hidden = false;
      }
    };

    const setDialogMode = (mode, itemRow = null) => {
      if (!(editIdInput instanceof HTMLInputElement)
        || !(nameInput instanceof HTMLInputElement)
        || !(quantityInput instanceof HTMLInputElement)
        || !(unitInput instanceof HTMLSelectElement)
        || !(availableInput instanceof HTMLInputElement)) return;

      adminInventoryForm.reset();
      if (dialogFeedback instanceof HTMLElement) dialogFeedback.hidden = true;
      if (mode === "edit" && itemRow instanceof HTMLTableRowElement) {
        editIdInput.value = itemRow.dataset.itemId || "";
        nameInput.value = itemRow.querySelector("[data-item-name]")?.textContent?.trim() || "";
        quantityInput.value = itemRow.dataset.itemQuantity || "0";
        unitInput.value = itemRow.dataset.itemUnit || "unit";
        availableInput.value = itemRow.dataset.itemAvailable || "0";
        availableInput.max = quantityInput.value;
        if (dialogTitle instanceof HTMLElement) dialogTitle.textContent = "Ubah Stok Barang";
      } else {
        editIdInput.value = "";
        quantityInput.value = "1";
        availableInput.value = "1";
        availableInput.max = "1";
        if (dialogTitle instanceof HTMLElement) dialogTitle.textContent = "Tambah Barang";
      }
      adminInventoryDialog.showModal();
    };

    const updateInventoryRow = (row, name, quantity, unit, available) => {
      const itemName = row.querySelector("[data-item-name]");
      const quantityLabel = row.querySelector("[data-item-quantity-label]");
      const availableLabel = row.querySelector("[data-item-available-label]");
      const unitLabel = row.querySelector("[data-item-unit-label]");
      const unitCopy = row.querySelector("[data-item-unit-copy]");
      const status = row.querySelector("[data-item-status]");
      if (itemName instanceof HTMLElement) itemName.textContent = name;
      if (quantityLabel instanceof HTMLElement) quantityLabel.textContent = String(quantity);
      if (availableLabel instanceof HTMLElement) availableLabel.textContent = String(available);
      if (unitLabel instanceof HTMLElement) unitLabel.textContent = unit;
      if (unitCopy instanceof HTMLElement) unitCopy.textContent = unit;
      row.dataset.itemQuantity = String(quantity);
      row.dataset.itemAvailable = String(available);
      row.dataset.itemUnit = unit;

      if (status instanceof HTMLElement) {
        const statusKey = available < quantity ? "partial" : "available";
        status.className = `admin-inventory-status admin-inventory-status--${statusKey}`;
        status.textContent = available === 0 ? "Dipinjam" : available < quantity ? "Sebagian Dipinjam" : "Tersedia";
      }
      const editButton = row.querySelector("[data-admin-inventory-edit]");
      if (editButton instanceof HTMLButtonElement) editButton.setAttribute("aria-label", `Ubah stok ${name}`);
    };

    const updateInventoryMetrics = () => {
      const rows = [...adminInventoryList.querySelectorAll("[data-admin-inventory-row]")];
      const totalAvailable = rows.reduce((sum, row) => sum + (Number(row.dataset.itemAvailable) || 0), 0);
      const totalItemCount = residentDashboard.querySelector("[data-inventory-total-items]");
      const totalAvailableLabel = residentDashboard.querySelector("[data-inventory-total-available]");
      const pendingCount = residentDashboard.querySelector("[data-inventory-pending-count]");
      const activeCount = residentDashboard.querySelector("[data-inventory-active-count]");
      if (totalItemCount instanceof HTMLElement) totalItemCount.textContent = String(rows.length);
      if (totalAvailableLabel instanceof HTMLElement) totalAvailableLabel.textContent = String(totalAvailable);
      if (adminLoanList instanceof HTMLTableSectionElement) {
        const loans = [...adminLoanList.querySelectorAll("[data-admin-loan-row]")];
        if (pendingCount instanceof HTMLElement) pendingCount.textContent = String(loans.filter((row) => row.dataset.loanStatus === "pending").length);
        if (activeCount instanceof HTMLElement) activeCount.textContent = String(loans.filter((row) => row.dataset.loanStatus === "active").length);
      }
    };

    const createInventoryRow = (id, name, quantity, unit, available) => {
      const row = document.createElement("tr");
      row.dataset.adminInventoryRow = "";
      row.dataset.itemId = id;
      row.dataset.itemQuantity = String(quantity);
      row.dataset.itemAvailable = String(available);
      row.dataset.itemUnit = unit;

      const createCell = (tag, label, text) => {
        const cell = document.createElement(tag);
        cell.dataset.label = label;
        cell.textContent = text;
        return cell;
      };
      const nameCell = createCell("th", "Barang", name);
      nameCell.scope = "row";
      nameCell.dataset.itemName = "";
      const quantityCell = createCell("td", "Jumlah", "");
      const quantityValue = document.createElement("span");
      quantityValue.dataset.itemQuantityLabel = "";
      quantityValue.textContent = String(quantity);
      const unitValue = document.createElement("span");
      unitValue.dataset.itemUnitLabel = "";
      unitValue.textContent = unit;
      quantityCell.append(quantityValue, document.createTextNode(" "), unitValue);
      const availableCell = createCell("td", "Siap Dipinjam", "");
      const availableValue = document.createElement("span");
      availableValue.dataset.itemAvailableLabel = "";
      availableValue.textContent = String(available);
      const availableUnit = document.createElement("span");
      availableUnit.dataset.itemUnitCopy = "";
      availableUnit.textContent = unit;
      availableCell.append(availableValue, document.createTextNode(" "), availableUnit);
      const statusCell = createCell("td", "Status", "");
      const status = document.createElement("span");
      status.dataset.itemStatus = "";
      statusCell.append(status);
      const actionCell = createCell("td", "Aksi", "");
      const editButton = document.createElement("button");
      editButton.type = "button";
      editButton.className = "admin-inventory-edit-button";
      editButton.dataset.adminInventoryEdit = "";
      editButton.textContent = "Ubah Stok";
      editButton.setAttribute("aria-label", `Ubah stok ${name}`);
      actionCell.append(editButton);
      row.append(nameCell, quantityCell, availableCell, statusCell, actionCell);
      updateInventoryRow(row, name, quantity, unit, available);
      return row;
    };

    addButton?.addEventListener("click", () => setDialogMode("add"));
    closeButtons.forEach((button) => button.addEventListener("click", () => adminInventoryDialog.close()));
    adminInventoryDialog.addEventListener("click", (event) => {
      if (event.target === adminInventoryDialog) adminInventoryDialog.close();
    });

    adminInventoryList.addEventListener("click", (event) => {
      if (!(event.target instanceof Element)) return;
      const editButton = event.target.closest("[data-admin-inventory-edit]");
      const row = editButton?.closest("[data-admin-inventory-row]");
      if (row instanceof HTMLTableRowElement) setDialogMode("edit", row);
    });

    quantityInput?.addEventListener("input", () => {
      if (!(quantityInput instanceof HTMLInputElement) || !(availableInput instanceof HTMLInputElement)) return;
      availableInput.max = quantityInput.value || "0";
      if ((Number(availableInput.value) || 0) > (Number(quantityInput.value) || 0)) {
        availableInput.value = quantityInput.value;
      }
    });

    adminInventoryForm.addEventListener("submit", (event) => {
      event.preventDefault();
      if (!adminInventoryForm.reportValidity()
        || !(editIdInput instanceof HTMLInputElement)
        || !(nameInput instanceof HTMLInputElement)
        || !(quantityInput instanceof HTMLInputElement)
        || !(unitInput instanceof HTMLSelectElement)
        || !(availableInput instanceof HTMLInputElement)) return;

      const name = nameInput.value.trim();
      const quantity = Math.max(0, Number(quantityInput.value) || 0);
      const available = Math.max(0, Number(availableInput.value) || 0);
      if (available > quantity) {
        availableInput.setCustomValidity("Stok siap dipinjam tidak boleh melebihi jumlah total.");
        availableInput.reportValidity();
        availableInput.addEventListener("input", () => availableInput.setCustomValidity(""), { once: true });
        return;
      }

      if (editIdInput.value) {
        const existingRow = [...adminInventoryList.querySelectorAll("[data-admin-inventory-row]")]
          .find((row) => row.dataset.itemId === editIdInput.value);
        if (existingRow instanceof HTMLTableRowElement) {
          updateInventoryRow(existingRow, name, quantity, unitInput.value, available);
        }
      } else {
        const newId = String(Date.now());
        adminInventoryList.append(createInventoryRow(newId, name, quantity, unitInput.value, available));
      }
      updateInventoryMetrics();
      setInventoryFeedback("Perubahan inventaris tampil untuk pratinjau dan belum tersimpan ke database.");
      adminInventoryForm.reset();
      adminInventoryDialog.close();
    });

    searchInput?.addEventListener("input", () => {
      const query = searchInput.value.trim().toLocaleLowerCase("id");
      adminInventoryList.querySelectorAll("[data-admin-inventory-row]").forEach((row) => {
        const name = row.querySelector("[data-item-name]")?.textContent || "";
        row.hidden = !name.toLocaleLowerCase("id").includes(query);
      });
      const empty = residentDashboard.querySelector("[data-admin-inventory-empty]");
      const hasVisibleRow = [...adminInventoryList.querySelectorAll("[data-admin-inventory-row]")]
        .some((row) => !row.hidden);
      if (empty instanceof HTMLElement) empty.hidden = hasVisibleRow;
    });

    if (adminLoanList instanceof HTMLTableSectionElement) {
      adminLoanList.addEventListener("click", (event) => {
        if (!(event.target instanceof Element)) return;
        const actionButton = event.target.closest("[data-admin-loan-action]");
        const loanRow = actionButton?.closest("[data-admin-loan-row]");
        if (!(actionButton instanceof HTMLButtonElement) || !(loanRow instanceof HTMLTableRowElement)) return;

        const action = actionButton.dataset.adminLoanAction;
        const itemRow = [...adminInventoryList.querySelectorAll("[data-admin-inventory-row]")]
          .find((row) => row.dataset.itemId === loanRow.dataset.itemId);
        const quantity = Number(loanRow.dataset.loanQuantity) || 0;
        const statusCell = loanRow.querySelector("[data-label='Status']");
        const actionCell = loanRow.querySelector("[data-label='Aksi']");
        if (!(statusCell instanceof HTMLElement) || !(actionCell instanceof HTMLElement)) return;

        if (action === "approve") {
          if (!(itemRow instanceof HTMLTableRowElement)) return;
          const available = Number(itemRow.dataset.itemAvailable) || 0;
          if (available < quantity) {
            setInventoryFeedback("Stok yang siap dipinjam tidak mencukupi untuk permohonan ini.");
            return;
          }
          updateInventoryRow(
            itemRow,
            itemRow.querySelector("[data-item-name]")?.textContent?.trim() || "",
            Number(itemRow.dataset.itemQuantity) || 0,
            itemRow.dataset.itemUnit || "unit",
            available - quantity);
          loanRow.dataset.loanStatus = "active";
          statusCell.innerHTML = '<span class="admin-inventory-loan-status admin-inventory-loan-status--active" data-loan-status-label>Dipinjam</span>';
          actionCell.innerHTML = '<button type="button" class="admin-inventory-loan-action admin-inventory-loan-action--return" data-admin-loan-action="return">Tandai Dikembalikan</button>';
          setInventoryFeedback("Permohonan disetujui untuk pratinjau. Perubahan belum tersimpan ke database.");
        } else if (action === "reject") {
          loanRow.dataset.loanStatus = "rejected";
          statusCell.innerHTML = '<span class="admin-inventory-loan-status admin-inventory-loan-status--rejected" data-loan-status-label>Ditolak</span>';
          actionCell.innerHTML = '<span class="admin-inventory-no-action">—</span>';
          setInventoryFeedback("Permohonan ditolak untuk pratinjau. Perubahan belum tersimpan ke database.");
        } else if (action === "return") {
          if (itemRow instanceof HTMLTableRowElement) {
            updateInventoryRow(
              itemRow,
              itemRow.querySelector("[data-item-name]")?.textContent?.trim() || "",
              Number(itemRow.dataset.itemQuantity) || 0,
              itemRow.dataset.itemUnit || "unit",
              (Number(itemRow.dataset.itemAvailable) || 0) + quantity);
          }
          loanRow.dataset.loanStatus = "returned";
          statusCell.innerHTML = '<span class="admin-inventory-loan-status admin-inventory-loan-status--returned" data-loan-status-label>Dikembalikan</span>';
          actionCell.innerHTML = '<span class="admin-inventory-no-action">—</span>';
          setInventoryFeedback("Pengembalian dicatat untuk pratinjau. Perubahan belum tersimpan ke database.");
        }
        updateInventoryMetrics();
      });
    }
  }

  const appointmentForm = residentDashboard.querySelector("[data-appointment-form]");
  const appointmentDialog = document.querySelector("#resident-appointment-dialog");

  if (appointmentDialog instanceof HTMLDialogElement) {
    const appointmentDialogMessage = appointmentDialog.querySelector("[data-appointment-dialog-message]");
    const appointmentDialogClose = appointmentDialog.querySelector("[data-appointment-dialog-close]");
    const showAppointmentMessage = (message) => {
      if (appointmentDialogMessage instanceof HTMLElement) {
        appointmentDialogMessage.textContent = message;
      }
      appointmentDialog.showModal();
    };

    if (appointmentForm instanceof HTMLFormElement) {
      appointmentForm.addEventListener("submit", (event) => {
        event.preventDefault();
        showAppointmentMessage("Formulir sudah siap. Pengajuan belum dikirim atau disimpan karena database belum tersambung.");
      });
    }

    residentDashboard.querySelector("[data-appointment-whatsapp]")?.addEventListener("click", () => {
      showAppointmentMessage("Nomor WhatsApp Ketua RT belum diatur. Tambahkan nomor kontak RT sebelum tombol ini digunakan.");
    });

    appointmentDialogClose?.addEventListener("click", () => appointmentDialog.close());
    appointmentDialog.addEventListener("click", (event) => {
      if (event.target === appointmentDialog) appointmentDialog.close();
    });
  }

  const closeMobileNavigation = () => {
    residentDashboard.removeAttribute("data-sidebar-open");
    sidebarToggle?.setAttribute("aria-expanded", "false");
    sidebarToggle?.setAttribute("aria-label", "Buka navigasi");
    if (sidebarClose instanceof HTMLButtonElement) {
      sidebarClose.hidden = true;
    }
  };

  const synchronizeNavigationMode = () => {
    residentDashboard.removeAttribute("data-sidebar-collapsed");
    closeMobileNavigation();
    if (!mobileNavigation.matches) {
      sidebarToggle?.setAttribute("aria-expanded", "true");
      sidebarToggle?.setAttribute("aria-label", "Ciutkan navigasi");
    }
  };

  synchronizeNavigationMode();

  sidebarToggle?.addEventListener("click", () => {
    if (mobileNavigation.matches) {
      const isOpen = residentDashboard.getAttribute("data-sidebar-open") === "true";
      if (isOpen) {
        residentDashboard.removeAttribute("data-sidebar-open");
      } else {
        residentDashboard.setAttribute("data-sidebar-open", "true");
      }
      sidebarToggle.setAttribute("aria-expanded", String(!isOpen));
      sidebarToggle.setAttribute("aria-label", isOpen ? "Buka navigasi" : "Tutup navigasi");
      if (sidebarClose instanceof HTMLButtonElement) {
        sidebarClose.hidden = isOpen;
      }
      return;
    }

    const isCollapsed = residentDashboard.getAttribute("data-sidebar-collapsed") === "true";
    if (isCollapsed) {
      residentDashboard.removeAttribute("data-sidebar-collapsed");
    } else {
      residentDashboard.setAttribute("data-sidebar-collapsed", "true");
    }
    sidebarToggle.setAttribute("aria-expanded", String(isCollapsed));
    sidebarToggle.setAttribute("aria-label", isCollapsed ? "Ciutkan navigasi" : "Perluas navigasi");
  });

  sidebarClose?.addEventListener("click", closeMobileNavigation);

  notificationToggle?.addEventListener("click", () => {
    if (!(notificationPanel instanceof HTMLElement)) {
      return;
    }

    notificationPanel.hidden = !notificationPanel.hidden;
    notificationToggle.setAttribute("aria-expanded", String(!notificationPanel.hidden));
  });

  document.addEventListener("click", (event) => {
    if (notificationPanel instanceof HTMLElement
      && notificationToggle instanceof HTMLButtonElement
      && !notificationPanel.hidden
      && !notificationPanel.contains(event.target)
      && !notificationToggle.contains(event.target)) {
      notificationPanel.hidden = true;
      notificationToggle.setAttribute("aria-expanded", "false");
    }
  });

  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape") {
      if (mobileNavigation.matches) {
        closeMobileNavigation();
      }
      if (notificationPanel instanceof HTMLElement && notificationToggle instanceof HTMLButtonElement) {
        notificationPanel.hidden = true;
        notificationToggle.setAttribute("aria-expanded", "false");
      }
    }
  });

  mobileNavigation.addEventListener("change", synchronizeNavigationMode);
}

const adminCashbook = document.querySelector("[data-cash-transaction-list]");

if (adminCashbook instanceof HTMLTableSectionElement) {
  const filterButtons = document.querySelectorAll("[data-cash-filter]");
  const transactionRows = adminCashbook.querySelectorAll("[data-cash-transaction-row]");
  const addButton = document.querySelector("[data-cash-add]");
  const feedback = document.querySelector("[data-cash-feedback]");

  filterButtons.forEach((button) => {
    button.addEventListener("click", () => {
      if (!(button instanceof HTMLButtonElement)) return;
      const selectedFilter = button.dataset.cashFilter || "all";

      filterButtons.forEach((candidate) => {
        const isActive = candidate === button;
        candidate.classList.toggle("is-active", isActive);
        candidate.setAttribute("aria-pressed", String(isActive));
      });

      transactionRows.forEach((row) => {
        row.hidden = selectedFilter !== "all" && row.dataset.cashCategory !== selectedFilter;
      });
    });
  });

  addButton?.addEventListener("click", () => {
    if (feedback instanceof HTMLElement) {
      feedback.textContent = "Form tambah transaksi belum tersedia. Contoh data ini belum tersimpan ke database.";
      feedback.hidden = false;
    }
  });
}
