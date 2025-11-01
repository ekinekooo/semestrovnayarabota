/* ============ Mini utils ============ */
const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];
const pad = (n) => String(n).padStart(2, "0");
const addDaysISO = (isoOrNow, n) => {
  const d = new Date(isoOrNow || new Date());
  d.setDate(d.getDate() + n);
  return d.toISOString().slice(0, 10);
};

/* Eski sayfalar için bırakıyoruz */
function validateEmail(s) {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(s);
}
function validateName(s) {
  return /^[A-Za-zÇĞİÖŞÜçğıöşüа-яА-ЯёЁ\s'-]{2,}$/.test(s);
}

function validateBooking(form) {
  const email = form.querySelector("[name='email']").value.trim();
  const full = form.querySelector("[name='fullname']").value.trim();
  if (!validateEmail(email) || !validateName(full)) {
    alert("Lütfen geçerli ad ve e-posta giriniz.");
    return false;
  }
  const ci = $("#checkIn")?.value?.trim(),
    co = $("#checkOut")?.value?.trim();
  if (ci) form.querySelector("[name='checkin']").value = ci;
  if (co) form.querySelector("[name='checkout']").value = co;
  return true;
}

/* ===== Admin: Oda formu doğrulama ===== */
function wireRoomFormValidation() {
  // action içinde /admin/rooms/save geçen formlar
  $$('form[action*="/admin/rooms/save"]').forEach((form) => {
    form.addEventListener(
      "submit",
      (e) => {
        const name = form.querySelector('[name="name"]')?.value?.trim() || "";
        const price = form.querySelector('[name="price"]')?.value?.trim() || "";
        const capacity =
          form.querySelector('[name="capacity"]')?.value?.trim() || "";
        const qty =
          form.querySelector('[name="quantity"]')?.value?.trim() || "";

        const nameRe = /^[A-Za-zÇĞİÖŞÜçğıöşü\s'-]{3,}$/;
        const numRe = /^\d+$/;

        let msg = [];
        if (!nameRe.test(name)) msg.push("Ad en az 3 harf olmalı.");
        if (!numRe.test(price)) msg.push("Gece fiyatı sayı olmalı.");
        if (!numRe.test(capacity)) msg.push("Kapasite sayı olmalı.");
        if (!numRe.test(qty)) msg.push("Stok sayı olmalı.");

        if (msg.length) {
          e.preventDefault();
          alert(msg.join("\n"));
        }
      },
      true
    );
  });
}

/* ===== Tarihler: canlı ve sert kural ===== */
function initDates() {
  const ci = $("#checkIn"),
    co = $("#checkOut");
  if (!(ci && co)) return;

  // Varsayılanlar
  const todayISO = new Date().toISOString().slice(0, 10);
  if (!ci.value) ci.value = addDaysISO(todayISO, 1);
  if (!co.value) co.value = addDaysISO(ci.value, 1);

  // Minimumlar
  ci.type === "date" && (ci.min = todayISO);
  co.type === "date" && (co.min = ci.value);

  // Giriş değiştiğinde: çıkış min ve değer düzeltme
  ci.addEventListener("input", () => {
    if (!ci.value) return;
    if (co.type === "date") co.min = ci.value;
    if (!co.value || co.value <= ci.value) {
      co.value = addDaysISO(ci.value, 1);
    }
  });
  ci.addEventListener("change", () => {
    if (!ci.value) return;
    if (co.type === "date") co.min = ci.value;
    if (!co.value || co.value <= ci.value) {
      co.value = addDaysISO(ci.value, 1);
    }
  });

  // Çıkış değişince de kuralı koru
  co.addEventListener("input", () => {
    if (ci.value && co.value <= ci.value) {
      co.value = addDaysISO(ci.value, 1);
    }
  });
  co.addEventListener("change", () => {
    if (ci.value && co.value <= ci.value) {
      co.value = addDaysISO(ci.value, 1);
    }
  });
}

/* ===== Misafir popover ===== */
function initGuests() {
  const trigger = $("#js-guests-trigger"),
    pop = $("#js-guests-popover");
  if (!trigger || !pop) return;

  const adults = $("#js-adults"),
    kids = $("#js-kids"),
    hidden = $("#js-guests"),
    label = $("#js-guests-label"),
    sub = $("#js-guests-sub");

  const total = () =>
    (Number(adults.textContent) || 0) + (Number(kids.textContent) || 0);

  function open() {
    pop.hidden = false;
    trigger.setAttribute("aria-expanded", "true");
    const host = trigger.closest(".search-card") || document.body;
    const r = trigger.getBoundingClientRect();
    const hr = host.getBoundingClientRect();
    pop.style.left = `${r.left - hr.left}px`;
    pop.style.top = `${r.bottom - hr.top + 6}px`;
  }
  function close() {
    pop.hidden = true;
    trigger.setAttribute("aria-expanded", "false");
  }

  trigger.addEventListener("click", () => (pop.hidden ? open() : close()));
  trigger.addEventListener("keydown", (e) => {
    if (e.key === "Enter" || e.key === " ") {
      e.preventDefault();
      open();
    }
  });
  document.addEventListener("click", (e) => {
    if (pop.hidden) return;
    if (!pop.contains(e.target) && !trigger.contains(e.target)) close();
  });

  pop.addEventListener("click", (e) => {
    const btn = e.target.closest(".gp-btn");
    if (!btn) return;
    const delta = Number(btn.dataset.delta || 0);
    const target = btn.dataset.target === "kids" ? kids : adults;
    const floor = target === adults ? 1 : 0;
    const next = Math.max(floor, (Number(target.textContent) || floor) + delta);
    target.textContent = String(next);
  });

  $("#js-guests-apply")?.addEventListener("click", () => {
    const t = total();
    hidden.value = String(t);
    label.textContent = `${t} Misafir`;
    sub.textContent = String(t);
    close();
  });
}

/* ===== Popüler aramalar ===== */
function initPopularShortcuts() {
  $$(".popular a").forEach((a) => {
    a.addEventListener("click", (e) => {
      e.preventDefault();
      const q = a.dataset.q || a.textContent.replace(/→/g, "").trim();
      const inp = $("#searchCity");
      if (inp) {
        inp.value = q;
        inp.focus();
      }
    });
  });
}

/* ===== Arama formu guard ===== */
function wireSearchForm() {
  const form = $("#searchForm");
  if (!form) return;
  form.addEventListener("submit", (e) => {
    const cin = $("#checkIn")?.value,
      cout = $("#checkOut")?.value;
    if (!(cin && cout && cout > cin)) {
      e.preventDefault();
      alert("Geçerli giriş/çıkış tarihi seçin.");
    }
  });
}

function initAjaxAvailability() {
  const btn = $("#chkAvail");
  if (!btn) return;

  btn.addEventListener("click", async () => {
    const hotelId = btn.dataset.hotelId;
    const roomTypeId = $("#js-room-sel")?.value;
    const checkIn = $("#checkInAjax")?.value;
    const checkOut = $("#checkOutAjax")?.value;
    const out = $("#availResult");

    if (!(hotelId && roomTypeId && checkIn && checkOut)) {
      alert("Lütfen oda ve tarih seçin.");
      return;
    }

    try {
      const url = `/api/availability?hotelId=${encodeURIComponent(
        hotelId
      )}&roomTypeId=${encodeURIComponent(
        roomTypeId
      )}&checkIn=${encodeURIComponent(checkIn)}&checkOut=${encodeURIComponent(
        checkOut
      )}`;

      const res = await fetch(url);
      if (!res.ok) throw new Error("İstek başarısız");
      const data = await res.json(); // { available: true/false }

      out.textContent = data?.available ? "Müsait ✅" : "Müsait değil ❌";
    } catch (err) {
      out.textContent = "Hata oluştu ❌";
      console.error(err);
    }
  });
}

/* ===== Boot ===== */
document.addEventListener("DOMContentLoaded", () => {
  initDates();
  initGuests();
  initPopularShortcuts();
  wireSearchForm();
  wireRoomFormValidation();
  initAjaxAvailability();
});
