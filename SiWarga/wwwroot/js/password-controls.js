(() => {
  const fields = [...document.querySelectorAll("[data-password-field]")];

  for (const field of fields) {
    const input = field.querySelector("input");
    const toggle = field.querySelector("[data-password-toggle]");
    if (!(input instanceof HTMLInputElement) || !(toggle instanceof HTMLButtonElement)) continue;
    toggle.hidden = false;

    const hidePassword = () => {
      input.type = "password";
      toggle.setAttribute("aria-pressed", "false");
      const label = `Tampilkan ${toggle.dataset.passwordLabel}`;
      toggle.setAttribute("aria-label", label);
      toggle.title = label;
    };

    toggle.addEventListener("click", () => {
      const visible = input.type === "password";
      const start = input.selectionStart;
      const end = input.selectionEnd;
      input.type = visible ? "text" : "password";
      toggle.setAttribute("aria-pressed", String(visible));
      const label = `${visible ? "Sembunyikan" : "Tampilkan"} ${toggle.dataset.passwordLabel}`;
      toggle.setAttribute("aria-label", label);
      toggle.title = label;
      if (start !== null && end !== null) input.setSelectionRange(start, end);
    });

    input.form?.addEventListener("submit", hidePassword);
    window.addEventListener("pageshow", hidePassword);
  }

  const panel = document.querySelector("[data-password-strength]");
  if (!(panel instanceof HTMLElement)) return;
  const form = panel.closest("form");
  const password = form?.elements.namedItem("Password");
  const confirmation = form?.elements.namedItem("ConfirmPassword");
  const meter = panel.querySelector("[role=meter]");
  const status = panel.querySelector("[data-password-strength-status]");
  const advice = panel.querySelector("[data-password-strength-advice]");
  const confirmationFeedback = form?.querySelector("[data-password-confirm-feedback]");
  if (!(password instanceof HTMLInputElement) || !meter || !status || !advice) return;
  panel.hidden = false;

  // Local, advisory feedback only. This does not change the server's password rules.
  // Passwords are never submitted to a strength-checking service or stored here.
  const ratePassword = value => {
    if (!value) return { score: 0, label: "Belum diisi", tip: "Gunakan kata sandi yang panjang dan unik." };
    const length = [...value].length;
    if (length < password.minLength) return { score: 1, label: "Lemah", tip: `Tambahkan karakter hingga minimal ${password.minLength}.` };

    const normalized = value.normalize("NFKC").toLocaleLowerCase("id-ID");
    const compact = normalized.replace(/[^\p{L}\p{N}]/gu, "");
    const personalParts = ["Username", "Name", "Email", "Nik"].flatMap(name => {
      const input = form.elements.namedItem(name);
      return input instanceof HTMLInputElement
        ? input.value.toLocaleLowerCase("id-ID").split(/[\s@._-]+/u).filter(part => part.length >= 4)
        : [];
    });
    const common = /p[a4@]ssw[o0]rd|katasandi|qwerty|rahasia|admin|ketuart|siwarga|letmein|welcome|indonesia|bismillah/i.test(compact);
    const repeated = /(.)\1{3,}/u.test(value) || /^(.{1,6})\1+$/u.test(value);
    const sequence = /012345|123456|654321|abcdef|fedcba|asdfgh|zxcvbn/i.test(compact);
    const personal = personalParts.some(part => compact.includes(part.replace(/[^\p{L}\p{N}]/gu, "")));
    const unique = new Set(normalized).size;
    if (common || repeated || sequence || personal || /^\p{N}+$/u.test(value) || unique < 5) {
      return { score: 1, label: "Lemah", tip: "Hindari kata umum, data diri, urutan angka, dan pola berulang." };
    }

    const varieties = [/\p{Ll}/u, /\p{Lu}/u, /\p{N}/u, /[^\p{L}\p{N}]/u].filter(pattern => pattern.test(value)).length;
    const strong = unique >= 10 && (length >= 20 || (length >= 16 && varieties >= 3));
    return strong
      ? { score: 3, label: "Kuat", tip: "Pertahankan kata sandi yang panjang dan unik. Jangan gunakan ulang di akun lain." }
      : { score: 2, label: "Cukup", tip: "Panjang minimum terpenuhi. Buat lebih panjang dan unik, misalnya beberapa kata yang tidak berkaitan." };
  };

  const updateConfirmation = () => {
    if (!(confirmation instanceof HTMLInputElement) || !confirmationFeedback) return;
    const mismatch = confirmation.value.length > 0 && confirmation.value !== password.value;
    confirmation.setCustomValidity(mismatch ? "Konfirmasi kata sandi belum cocok." : "");
    confirmation.setAttribute("aria-invalid", String(mismatch));
    confirmationFeedback.textContent = mismatch ? "Konfirmasi kata sandi belum cocok."
      : confirmation.value ? "Konfirmasi kata sandi sudah cocok." : "";
    confirmationFeedback.classList.toggle("field-validation-error", mismatch);
    confirmationFeedback.classList.toggle("registration-feedback--available", !mismatch && !!confirmation.value);
  };

  const updateStrength = () => {
    const result = ratePassword(password.value);
    panel.dataset.strength = String(result.score);
    meter.setAttribute("aria-valuenow", String(result.score));
    meter.setAttribute("aria-valuetext", result.label);
    status.textContent = `Perkiraan kekuatan: ${result.label}`;
    advice.textContent = result.tip;
  };

  password.addEventListener("input", () => { updateStrength(); updateConfirmation(); });
  password.addEventListener("change", updateStrength);
  confirmation?.addEventListener("input", updateConfirmation);
  for (const name of ["Username", "Name", "Email", "Nik"]) form.elements.namedItem(name)?.addEventListener("input", updateStrength);
  form.addEventListener("reset", () => queueMicrotask(() => { updateStrength(); updateConfirmation(); }));
  window.addEventListener("pageshow", updateStrength);
  updateStrength();
})();
