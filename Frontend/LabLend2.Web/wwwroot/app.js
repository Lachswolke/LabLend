import { api } from "./api.js";

const $ = id => document.getElementById(id);
const h = value => String(value ?? "—").replace(/[&<>"']/g, char => ({
  "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
})[char]);
const fmt = value => value ? String(value).slice(0, 10).split("-").reverse().join(".") : "—";
const time = value => value ? new Date(value).toLocaleString("de-AT", { timeZone: "Europe/Vienna" }) : "—";
const today = () => new Intl.DateTimeFormat("sv-SE", { timeZone: "Europe/Vienna", year: "numeric", month: "2-digit", day: "2-digit" }).format(new Date());
const tomorrow = () => {
  const d = new Date(today() + "T00:00:00Z");
  d.setUTCDate(d.getUTCDate() + 1);
  return d.toISOString().slice(0, 10);
};
const fields = form => Object.fromEntries(new FormData(form));
const empty = (columns, text = "Keine Einträge vorhanden.") => '<tr><td class="empty" colspan="' + columns + '">' + h(text) + '</td></tr>';
const btn = (label, action, id, type = "secondary") => '<button type="button" class="button small ' + type + '" data-action="' + h(action) + '" data-id="' + h(id) + '">' + h(label) + '</button>';
const badge = device => device.isDefective ? '<span class="badge bad">Defekt</span>' :
  device.isAvailable ? '<span class="badge good">Verfügbar</span>' : '<span class="badge">Nicht verfügbar</span>';
const option = (id, name) => '<option value="' + h(id) + '">' + h(name) + '</option>';

const pages = { dashboard: "Übersicht", devices: "Geräte", categories: "Kategorien",
  loans: "Ausleihe & Rückgabe", reservations: "Reservierungen", statistics: "Statistiken" };
let currentPage = "dashboard";
let loadSequence = 0;
let devices = [];
let categories = [];
let reservationDevices = [];
let loanDevices = [];
let currentLoan = null;
let pendingLoanId = null;
let dialogAction = null;
const selected = new Map();

function connection(ok) {
  $("connection-dot").className = "status-dot " + (ok ? "online" : "offline");
  $("connection-text").textContent = ok ? "API verbunden" : "API nicht erreichbar";
}

function notice(message, kind = "") {
  const element = $("notice");
  element.hidden = !message;
  element.className = kind;
  element.textContent = message;
}
function errorText(error) {
  return (error.status ? "HTTP " + error.status + " – " : "") + (error.message || "Unbekannter Fehler");
}
function report(error) {
  if ([0, 502, 504].includes(error.status)) connection(false);
  notice(errorText(error), "error");
}
async function request(path, opts) {
  const result = await api(path, opts);
  connection(true);
  return result;
}
function fillSelect(id, rows, first, label) {
  const select = $(id);
  const old = select.value;
  select.innerHTML = option("", first) + rows.map(row => option(row.id, label(row))).join("");
  if ([...select.options].some(o => o.value === old)) select.value = old;
}
function setBusy(form, busy) {
  form.dataset.busy = busy ? "1" : "0";
  form.querySelectorAll('button[type="submit"]').forEach(button => button.disabled = busy);
}

async function dashboard() {
  const [inventory, overdue] = await Promise.all([request("/devices"), request("/loans/overdue")]);
  const cards = [["Geräte gesamt", inventory.length, ""],
    ["Verfügbar", inventory.filter(d => d.isAvailable).length, "accent"],
    ["Defekt", inventory.filter(d => d.isDefective).length, "warning"],
    ["Überfällig", overdue.length, "warning"]];
  $("metrics").innerHTML = cards.map(([label, count, cls]) =>
    '<div class="metric ' + cls + '"><span>' + h(label) + '</span><strong>' + count + '</strong></div>').join("");
  $("overdue-rows").innerHTML = overdue.map(row =>
    '<tr><td><strong>' + h(row.deviceName) + '</strong><small>' + h(row.inventoryNumber) + '</small></td>' +
    '<td>' + h(row.firstName + " " + row.lastName) + '<small>Schüler #' + h(row.studentId) + '</small></td>' +
    '<td>' + h(row.schoolClass) + '<small>' + h(row.email) + '</small></td><td><span class="badge bad">' +
    fmt(row.dueDate) + '</span></td><td>' + btn("Ausleihe öffnen", "open-loan", row.loanId) + '</td></tr>'
  ).join("") || empty(5, "Keine überfälligen Geräte.");
}

async function loadCategories() {
  categories = await request("/categories");
  fillSelect("device-category", categories, "Alle Kategorien", c => c.name);
}
let deviceSequence = 0;
async function loadDevices() {
  const sequence = ++deviceSequence;
  await loadCategories();
  const result = await request("/devices", { query: { categoryId: $("device-category").value, available: $("device-available").value } });
  if (sequence !== deviceSequence) return;
  devices = result;
  renderDevices();
}
function renderDevices() {
  const search = $("device-search").value.trim().toLocaleLowerCase("de");
  $("device-rows").innerHTML = devices.filter(d =>
    (d.name + " " + d.inventoryNumber).toLocaleLowerCase("de").includes(search)).map(d =>
    '<tr><td><strong>' + h(d.name) + '</strong><small>' + h(d.inventoryNumber) + ' · #' + h(d.id) + '</small></td>' +
    '<td>' + h(d.categoryName) + '</td><td>' + fmt(d.purchaseDate) + '</td><td>' + badge(d) + '</td>' +
    '<td><div class="actions">' + btn("Details", "device-detail", d.id) + btn("Bearbeiten", "edit-device", d.id) +
    (d.isDefective ? btn("Repariert", "repair-device", d.id) : "") + btn("Löschen", "delete-device", d.id, "danger") +
    '</div></td></tr>').join("") || empty(5);
}
async function categoryPage() {
  await loadCategories();
  $("category-rows").innerHTML = categories.map(c => '<tr><td>' + h(c.id) +
    '</td><td><strong>' + h(c.name) + '</strong></td><td>' + h(c.maxLoanDays) +
    ' Tage</td><td>' + btn("Details", "category-detail", c.id) + '</td></tr>').join("") || empty(4);
}
function details(rows) {
  return '<dl class="detail-grid">' + rows.map(([label, value]) => '<div><dt>' + h(label) +
    '</dt><dd>' + h(value) + '</dd></div>').join("") + '</dl>';
}
function showDialog(title, html, action = null, submitLabel = "Speichern") {
  dialogAction = action;
  $("dialog-title").textContent = title;
  $("dialog-content").innerHTML = html;
  $("dialog-error").hidden = true;
  $("dialog-submit").hidden = !action;
  $("dialog-submit").textContent = submitLabel;
  setBusy($("dialog-form"), false);
  if (!$("dialog").open) $("dialog").showModal();
}
async function deviceDialog(id = null) {
  const d = id == null ? null : await request("/devices/" + id);
  await loadCategories();
  if (!categories.length) throw new Error("Bitte zuerst eine Kategorie anlegen.");
  showDialog(d ? "Gerät bearbeiten" : "Gerät anlegen",
    '<div class="form-grid"><label>Inventarnummer<input name="inventoryNumber" required maxlength="20" value="' + h(d?.inventoryNumber ?? "") + '"></label>' +
    '<label>Bezeichnung<input name="name" required maxlength="100" value="' + h(d?.name ?? "") + '"></label>' +
    '<label>Anschaffungsdatum<input name="purchaseDate" type="date" required max="' + today() + '" value="' + h(d?.purchaseDate ?? today()) + '"></label>' +
    '<label>Kategorie<select name="categoryId" required>' + option("", "Auswählen") +
    categories.map(c => option(c.id, c.name)).join("") + '</select></label></div>',
    async values => {
      await request("/devices" + (d ? "/" + d.id : ""), {
        method: d ? "PUT" : "POST", body: { ...values, categoryId: Number(values.categoryId) }
      });
      return d ? "Gerät aktualisiert." : "Gerät angelegt.";
    });
  if (d) $("dialog-form").elements.categoryId.value = String(d.categoryId);
}

async function loadLoanDevices() {
  loanDevices = await request("/devices", { query: { available: true } });
  const availableIds = new Set(loanDevices.map(d => d.id));
  for (const id of selected.keys()) if (!availableIds.has(id)) selected.delete(id);
  renderLoanDevices();
}
function renderLoanDevices() {
  $("loan-device-rows").innerHTML = loanDevices.map(d => {
    const checked = selected.has(d.id);
    return '<div class="loan-option"><label><input type="checkbox" data-select-device="' + h(d.id) +
      '" aria-label="' + h(d.name + " auswählen") + '"' + (checked ? " checked" : "") + '></label>' +
      '<div><strong>' + h(d.name) + '</strong><small>' + h(d.inventoryNumber) + ' · ' + h(d.categoryName) + '</small></div>' +
      '<label>Fällig am (optional)<input type="date" min="' + today() + '" data-due-device="' + h(d.id) +
      '" value="' + h(selected.get(d.id) ?? "") + '"' + (checked ? "" : " disabled") + '></label></div>';
  }).join("") || '<p class="empty">Keine verfügbaren Geräte.</p>';
  $("selection-count").textContent = selected.size + " ausgewählt";
}
function conditionText(condition) {
  return ({ Good: "In Ordnung", Damaged: "Beschädigt", Defective: "Defekt" })[condition] || "—";
}
function renderLoan() {
  if (!currentLoan) {
    $("loan-detail").innerHTML = '<p class="muted">Noch kein Vorgang ausgewählt.</p>';
    return;
  }
  const loan = currentLoan;
  $("loan-detail").innerHTML = '<h3>Ausleihe #' + h(loan.id) + '</h3><div class="loan-meta"><span>Schüler #' +
    h(loan.studentId) + '</span><span>Personal #' + h(loan.staffId) + '</span><span>Ausgegeben: ' + h(time(loan.loanedAt)) +
    '</span></div><div class="table-wrap"><table><thead><tr><th>Gerät-ID</th><th>Fälligkeit</th><th>Rückgabe</th><th>Zustand</th><th>Bemerkung</th><th>Aktion</th></tr></thead><tbody>' +
    loan.devices.map(d => '<tr><td>#' + h(d.deviceId) + '</td><td>' + fmt(d.dueDate) +
    '</td><td>' + (d.returnedAt ? h(time(d.returnedAt)) : '<span class="badge">Offen</span>') +
    '</td><td>' + h(conditionText(d.returnCondition)) + '</td><td>' + h(d.remark) + '</td><td>' +
    (d.returnedAt ? "—" : btn("Zurückgeben", "return-device", d.deviceId, "primary")) +
    '</td></tr>').join("") + '</tbody></table></div>';
}
let loanSequence = 0;
async function openLoan(id) {
  const sequence = ++loanSequence;
  currentLoan = null;
  renderLoan();
  const loan = await request("/loans/" + id);
  if (sequence !== loanSequence) return;
  currentLoan = loan;
  $("loan-lookup").elements.loanId.value = loan.id;
  renderLoan();
}
async function loansPage() {
  await loadLoanDevices();
  const id = pendingLoanId ?? currentLoan?.id;
  pendingLoanId = null;
  if (id) await openLoan(id); else renderLoan();
}

async function reservationsPage() {
  reservationDevices = await request("/devices");
  const deviceLabel = d => d.inventoryNumber + " · " + d.name;
  fillSelect("reservation-device", reservationDevices.filter(d => !d.isDefective), "Gerät auswählen", deviceLabel);
  fillSelect("reservation-filter", reservationDevices, "Alle Geräte", deviceLabel);
  await renderReservations();
}
let reservationSequence = 0;
async function renderReservations() {
  const sequence = ++reservationSequence;
  const rows = await request("/reservations", { query: { deviceId: $("reservation-filter").value } });
  if (sequence !== reservationSequence) return;
  $("reservation-rows").innerHTML = rows.map(r => {
    const device = reservationDevices.find(d => d.id === r.deviceId);
    return '<tr><td><strong>' + h(device?.name ?? ("Gerät #" + r.deviceId)) + '</strong><small>#' +
      h(r.deviceId) + '</small></td><td>#' + h(r.teacherId) + '</td><td>' + fmt(r.startDate) + ' – ' +
      fmt(r.endDate) + '</td><td>' + h(r.purpose) + '</td><td>' + btn("Details", "reservation-detail", r.id) + '</td></tr>';
  }).join("") || empty(5);
}
function bars(title, rows) {
  const maximum = rows.reduce((max, row) => Math.max(max, row.loanCount), 0);
  return '<article class="panel"><h2>' + h(title) + '</h2><p class="muted">Nach Anzahl der Ausleihen</p><div class="bar-list">' +
    (rows.map(row => '<div><div class="bar-label"><span>' + h(row.name) + ' <small class="muted">#' +
      h(row.id) + '</small></span><strong>' + h(row.loanCount) + '</strong></div><div class="bar-track" aria-hidden="true">' +
      '<div class="bar-fill" style="width:' + (maximum ? Math.min(100, Math.max(0, row.loanCount / maximum * 100)) : 0) +
      '%"></div></div></div>').join("") || '<p class="empty">Keine Ausleihen im Zeitraum.</p>') + '</div></article>';
}
async function statisticsPage() {
  const form = $("statistics-form");
  const values = fields(form);
  if (!values.from || !values.to) return;
  if (values.from > values.to) throw new Error("Das Startdatum darf nicht nach dem Enddatum liegen.");
  $("statistics-result").innerHTML = '<p class="muted">Statistik wird geladen …</p>';
  try {
    const result = await request("/statistics/loans", { query: values });
    $("statistics-result").innerHTML = '<div class="metric accent"><span>Geräteausleihen gesamt · ' +
      fmt(result.from) + ' – ' + fmt(result.to) + '</span><strong>' + h(result.totalLoanCount) +
      '</strong></div><div class="stat-grid">' + bars("Geräte", result.devices) + bars("Kategorien", result.categories) + '</div>';
  } catch (error) {
    $("statistics-result").innerHTML = '<p class="muted">Keine Statistik geladen.</p>';
    throw error;
  }
}

const loaders = { dashboard, devices: loadDevices, categories: categoryPage,
  loans: loansPage, reservations: reservationsPage, statistics: statisticsPage };

async function loadPage({ preserveNotice = false } = {}) {
  const sequence = ++loadSequence;
  const page = currentPage;
  $("refresh").disabled = true;
  if (!preserveNotice) notice("Daten werden geladen …", "loading");
  try {
    await loaders[page]();
    if (sequence === loadSequence && !preserveNotice) notice("");
  } catch (error) {
    if (sequence === loadSequence) report(error);
  } finally {
    if (sequence === loadSequence) $("refresh").disabled = false;
  }
}
function navigate() {
  const hash = location.hash.slice(1);
  currentPage = Object.hasOwn(pages, hash) ? hash : "dashboard";
  document.querySelectorAll(".page").forEach(section => section.hidden = section.id !== currentPage);
  document.querySelectorAll("nav a").forEach(a => {
    if (a.dataset.page === currentPage) a.setAttribute("aria-current", "page");
    else a.removeAttribute("aria-current");
  });
  $("page-title").textContent = pages[currentPage];
  document.title = "LabLend | " + pages[currentPage];
  void loadPage();
}

const actions = {
  "new-device": () => deviceDialog(),
  "edit-device": id => deviceDialog(id),
  "device-detail": async id => {
    const d = await request("/devices/" + id);
    showDialog("Gerät #" + d.id, details([["Bezeichnung", d.name], ["Inventarnummer", d.inventoryNumber],
      ["Kategorie", d.categoryName], ["Anschaffungsdatum", fmt(d.purchaseDate)],
      ["Defekt", d.isDefective ? "Ja" : "Nein"], ["Verfügbar", d.isAvailable ? "Ja" : "Nein"]]));
  },
  "delete-device": id => showDialog("Gerät löschen", '<p>Gerät #' + h(id) +
    ' endgültig löschen? Geräte mit Ausleih- oder Reservierungshistorie können nicht gelöscht werden.</p>',
    async () => { await request("/devices/" + id, { method: "DELETE" }); return "Gerät gelöscht."; }, "Löschen"),
  "repair-device": id => showDialog("Reparatur bestätigen", '<p>Ist Gerät #' + h(id) + ' wieder funktionsfähig?</p>',
    async () => { await request("/devices/" + id + "/repair", { method: "POST" }); return "Reparatur erfasst."; }, "Repariert melden"),
  "new-category": () => showDialog("Kategorie anlegen", '<div class="form-grid"><label>Kategoriename<input name="name" required maxlength="50"></label>' +
    '<label>Max. Ausleihdauer (Tage)<input name="maxLoanDays" type="number" min="1" max="2147483647" required></label></div>',
    async values => {
      await request("/categories", { method: "POST", body: { name: values.name, maxLoanDays: Number(values.maxLoanDays) } });
      return "Kategorie angelegt.";
    }),
  "category-detail": async id => {
    const c = await request("/categories/" + id);
    showDialog("Kategorie #" + c.id, details([["Name", c.name], ["Max. Ausleihdauer", c.maxLoanDays + " Tage"]]));
  },
  "open-loan": async id => {
    if (currentPage === "loans") await openLoan(id);
    else { pendingLoanId = id; location.hash = "loans"; }
  },
  "return-device": id => {
    if (!currentLoan) return;
    const loanId = currentLoan.id;
    showDialog("Gerät #" + id + " zurückgeben",
      '<label>Rückgabezustand<select name="returnCondition" required><option value="Good">In Ordnung</option>' +
      '<option value="Damaged">Beschädigt</option><option value="Defective">Defekt</option></select></label>' +
      '<label>Bemerkung (optional)<textarea name="remark" maxlength="200" rows="3"></textarea></label>',
      async values => {
        await request("/loans/" + loanId + "/items/" + id + "/return", { method: "POST",
          body: { returnCondition: values.returnCondition, remark: values.remark || null } });
        pendingLoanId = loanId;
        return "Rückgabe gebucht.";
      }, "Rückgabe buchen");
  },
  "reservation-detail": async id => {
    const r = await request("/reservations/" + id);
    showDialog("Reservierung #" + r.id, details([["Gerät", "#" + r.deviceId], ["Lehrkraft", "#" + r.teacherId],
      ["Beginn", fmt(r.startDate)], ["Ende", fmt(r.endDate)], ["Zweck", r.purpose]]));
  },
  "close-dialog": () => { if ($("dialog-form").dataset.busy !== "1") $("dialog").close(); }
};

document.addEventListener("click", async event => {
  const target = event.target.closest("[data-action]");
  if (!target || target.disabled) return;
  const action = actions[target.dataset.action];
  if (!action) return;
  target.disabled = true;
  try { await action(Number(target.dataset.id)); }
  catch (error) { report(error); }
  finally { target.disabled = false; }
});
$("dialog").addEventListener("cancel", event => {
  if ($("dialog-form").dataset.busy === "1") event.preventDefault();
});
$("dialog-form").addEventListener("submit", async event => {
  event.preventDefault();
  const form = event.currentTarget;
  if (!dialogAction || form.dataset.busy === "1") return;
  setBusy(form, true);
  $("dialog-error").hidden = true;
  try {
    const message = await dialogAction(fields(form));
    $("dialog").close();
    notice(message);
    await loadPage({ preserveNotice: true });
  } catch (error) {
    $("dialog-error").textContent = errorText(error);
    $("dialog-error").hidden = false;
  } finally { setBusy(form, false); }
});
$("loan-device-rows").addEventListener("change", event => {
  const input = event.target;
  if (input.dataset.selectDevice) {
    const id = Number(input.dataset.selectDevice);
    if (input.checked) selected.set(id, ""); else selected.delete(id);
    const dateInput = input.closest(".loan-option").querySelector("[data-due-device]");
    dateInput.disabled = !input.checked;
    if (!input.checked) dateInput.value = "";
    $("selection-count").textContent = selected.size + " ausgewählt";
  } else if (input.dataset.dueDevice && selected.has(Number(input.dataset.dueDevice))) {
    selected.set(Number(input.dataset.dueDevice), input.value);
  }
});
function submit(id, handler) {
  $(id).addEventListener("submit", async event => {
    event.preventDefault();
    const form = event.currentTarget;
    if (form.dataset.busy === "1") return;
    setBusy(form, true);
    notice("");
    try { await handler(fields(form), form); }
    catch (error) { report(error); }
    finally { setBusy(form, false); }
  });
}
submit("loan-form", async values => {
  if (!selected.size) throw new Error("Bitte mindestens ein Gerät auswählen.");
  const loan = await request("/loans", { method: "POST", body: {
    studentId: Number(values.studentId), staffId: Number(values.staffId),
    devices: [...selected].map(([deviceId, dueDate]) => ({ deviceId, dueDate: dueDate || null }))
  } });
  selected.clear();
  currentLoan = loan;
  pendingLoanId = loan.id;
  $("loan-lookup").elements.loanId.value = loan.id;
  renderLoan();
  notice("Ausleihe #" + loan.id + " gebucht.");
  await loadPage({ preserveNotice: true });
});
submit("loan-lookup", async values => openLoan(Number(values.loanId)));
submit("reservation-form", async (values, form) => {
  if (values.startDate > values.endDate) throw new Error("Das Ende darf nicht vor dem Beginn liegen.");
  const r = await request("/reservations", { method: "POST", body: {
    ...values, teacherId: Number(values.teacherId), deviceId: Number(values.deviceId),
    purpose: values.purpose || null
  } });
  form.elements.purpose.value = "";
  notice("Reservierung #" + r.id + " angelegt.");
  await loadPage({ preserveNotice: true });
});
submit("statistics-form", statisticsPage);
$("device-search").addEventListener("input", renderDevices);
$("device-category").addEventListener("change", () => void loadPage());
$("device-available").addEventListener("change", () => void loadPage());
$("reservation-filter").addEventListener("change", () => void loadPage());
$("refresh").addEventListener("click", () => void loadPage());
const reservationForm = $("reservation-form");
reservationForm.elements.startDate.min = tomorrow();
reservationForm.elements.endDate.min = tomorrow();
reservationForm.elements.startDate.value = tomorrow();
reservationForm.elements.endDate.value = tomorrow();
reservationForm.elements.startDate.addEventListener("change", () => {
  const start = reservationForm.elements.startDate.value || tomorrow();
  reservationForm.elements.endDate.min = start;
  if (reservationForm.elements.endDate.value < start) reservationForm.elements.endDate.value = start;
});
const date = today();
const year = Number(date.slice(0, 4)) - (Number(date.slice(5, 7)) < 9 ? 1 : 0);
$("statistics-form").elements.from.value = year + "-09-01";
$("statistics-form").elements.to.value = date;
window.addEventListener("hashchange", navigate);
navigate();
