const registrationForm = document.querySelector("form[data-account-check-url]");

if (registrationForm) {
  const token = registrationForm.elements.namedItem("__RequestVerificationToken").value;

  const phone = registrationForm.elements.namedItem("Phone");
  const phoneFeedback = document.getElementById("registration-phone-feedback");
  if (phone instanceof HTMLInputElement && phoneFeedback) {
    const phoneError = "Nomor telepon harus 8–14 angka; tanda + hanya boleh di awal. Contoh: 081234567890 atau +6281234567890.";
    const validatePhone = () => {
      const normalized = phone.value.replace(/[\s()\-]/gu, "");
      const invalid = normalized.length > 0 && !/^\+?[0-9]{8,14}$/u.test(normalized);
      phone.setCustomValidity(invalid ? phoneError : "");
      phone.setAttribute("aria-invalid", String(invalid));
      phoneFeedback.textContent = invalid ? phoneError : "";
      phoneFeedback.classList.toggle("field-validation-error", invalid);
      return normalized;
    };
    phone.addEventListener("input", validatePhone);
    phone.addEventListener("blur", () => { phone.value = validatePhone(); });
  }

  for (const field of ["Username", "Email"]) {
    const input = registrationForm.elements.namedItem(field);
    const feedback = document.getElementById(input.getAttribute("aria-describedby"));
    let requestVersion = 0;

    function showFeedback(message, invalid = false, available = false) {
      feedback.textContent = message;
      feedback.classList.remove("field-validation-error");
      feedback.classList.toggle("registration-feedback--available", available);
      input.setAttribute("aria-invalid", String(invalid));
      input.setCustomValidity(invalid ? message : "");
    }

    input.addEventListener("input", () => {
      requestVersion++;
      showFeedback("");
    });

    input.addEventListener("blur", async () => {
      if (!input.value.trim()) {
        return;
      }

      const version = ++requestVersion;
      const body = new URLSearchParams({ __RequestVerificationToken: token, [field]: input.value });
      try {
        const response = await fetch(registrationForm.dataset.accountCheckUrl, { method: "POST", body });
        if (!response.ok) {
          throw new Error("Registration check unavailable.");
        }

        const { message, invalid } = await response.json();
        if (version === requestVersion) {
          showFeedback(message ?? "", invalid, field === "Username" && !invalid);
        }
      } catch {
        if (version === requestVersion) {
          showFeedback("Pengecekan sementara tidak tersedia. Kamu tetap bisa mencoba mengirim formulir.");
        }
      }
    });
  }
}
