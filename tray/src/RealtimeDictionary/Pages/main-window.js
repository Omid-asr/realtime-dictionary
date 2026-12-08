// The main window's page. It talks to the tray app with the same local API as the
// extension; the window it runs in adds the secret of this start to every request. The
// section on show is in the address after "#", so the app can open the window on one.
"use strict";

const SECTIONS = ["overview", "notebook", "lookup", "models", "panel", "sites", "apps", "app", "key"];

/**
 * A Windows reading app as the app lists it: its program files (Acrobat has two), its group
 * ("tried", "not-tried", or "added" by the reader), and whether it is on.
 * @typedef {{ name: string, programs: string[], group: string, on: boolean }} ListedReadingApp
 */
/**
 * @typedef {ModelSettings & { startWithWindows: { on: boolean, available: boolean },
 *   paused: boolean, doubleClick: boolean, dictionaryMode: boolean,
 *   explanationLanguage: string, textSize: string, sitesOff: string[], panelMoved: boolean,
 *   readingApps: ListedReadingApp[], readsEnglish: boolean }} Settings
 */
/** @type {Settings | null} */
let settings = null;
/** @type {Overview | null} */
let overview = null;
let section = "overview";
/** The section the key page goes back to after the key is saved, or when it is left with Cancel. */
let backFromKey = "overview";

/** What is wrong with the Anthropic key, while one of Claude's models answers. */
function keyProblem() {
  if (!settings || !claudeIsChosen(settings)) return null;
  if (!settings.key.entered) return NOTICES["key-missing"];
  return settings.key.rejected ? NOTICES["key-rejected"] : null;
}

function show(next) {
  if (next === "key" && section !== "key") backFromKey = section;
  const before = section;
  section = next;
  history.replaceState(null, "", `#${next}`);
  render();
  if (next === "key") byId("key-input").focus();
  if (next === "notebook") notebookSection.shown();
  // A Flag set or a Lookup deleted in the Notebook changes the month's figures.
  if (next === "overview" && before !== "overview") load();
}

/** The section the address asks for, or null. */
function askedSection() {
  const asked = location.hash.slice(1);
  return SECTIONS.includes(asked) ? asked : null;
}

function renderOverview() {
  if (!overview) return;
  showStatus(byId("status"), overview);
  // A missing or refused key has its own box above every section.
  const noticeBox = byId("notice-box");
  if (NOTICES[overview.notice]?.key) noticeBox.hidden = true;
  else showNotice(noticeBox, overview);
  showReminder(byId("reminder-box"), overview);
  byId("lookups").textContent = figure(overview.lookups);
  byId("rejected").textContent = figure(overview.rejected);
  byId("flagged").textContent = figure(overview.flagged);
  byId("cost").textContent = dollars(overview.costNanoUsd);
  showCost(byId("cost-bar"), overview.costNanoUsd);
  const bad = overview.badAnswersOneIn === null
    ? t("جواب‌های بد: این ماه هیچ.")
    : t("جواب‌های بد: حدود ۱ از هر {n} جست‌وجو.", { n: overview.badAnswersOneIn });
  const wait = overview.averageFirstViewMs === null
    ? ""
    : t(" میانگین زمان تا دیدن معنی: {n} ثانیه.", { n: figure((overview.averageFirstViewMs / 1000).toFixed(1)) });
  byId("quality").textContent = bad + wait;
}

/** The models the Model row shows now, to draw it again only when they changed. @type {string | null} */
let modelsShown = null;

/**
 * The Model row's buttons: Claude's three, then each model added from another company, with
 * its company's name. With added models the row puts its buttons under its words, on as many
 * lines as they need.
 */
function showModels() {
  if (!settings || JSON.stringify(settings.models) === modelsShown) return;
  modelsShown = JSON.stringify(settings.models);
  const added = settings.models.some(model => model.company !== CLAUDE_COMPANY);
  byId("model-row").classList.toggle("stacked", added);
  const choices = byId("model-choices");
  choices.className = added ? "picks" : "seg";
  choices.replaceChildren(...settings.models.map(model => {
    const button = element("button", "", model.name);
    button.dataset.choice = "model";
    button.dataset.value = model.id;
    button.lang = "en";
    if (model.company !== CLAUDE_COMPANY) button.append(" ", element("small", "", model.company));
    return button;
  }));
}

/** The list of sites the page shows now, to draw it again only when it changed: the keyboard stays on its ✕. @type {string | null} */
let sitesShown = null;

/** The sites turned off, each with its ✕ that turns it back on. */
function showSitesOff() {
  if (!settings || settings.sitesOff.join(" ") === sitesShown) return;
  sitesShown = settings.sitesOff.join(" ");
  byId("sites-list").replaceChildren(...settings.sitesOff.map(site => {
    const row = document.createElement("div");
    row.className = "site-row";
    const name = document.createElement("bdi");
    name.textContent = site;
    const turnOn = document.createElement("button");
    turnOn.type = "button";
    turnOn.dataset.turnOn = site;
    turnOn.textContent = "✕";
    turnOn.title = t("روشن کردن دوباره");
    turnOn.setAttribute("aria-label", t("روشن کردن دوباره: {site}", { site }));
    row.append(name, turnOn);
    return row;
  }));
  byId("sites-empty").hidden = settings.sitesOff.length > 0;
}

/** The reading apps the page shows now, to draw them again only when they changed: the keyboard stays on its switch. @type {string | null} */
let appsShown = null;

/**
 * The reading apps, each with its switch: the tried ones, the untried ones, then the programs
 * the reader added, each of those with its ✕ that takes it off the list. Above them, what to
 * do when Windows can't read English text.
 */
function showReadingApps() {
  if (!settings) return;
  byId("no-english").hidden = settings.readsEnglish;
  const apps = settings.readingApps;
  if (JSON.stringify(apps) === appsShown) return;
  appsShown = JSON.stringify(apps);
  const groups = [
    { group: "tried", title: t("امتحان‌شده"), hint: "" },
    { group: "not-tried", title: t("امتحان‌نشده"), hint: t("دیکشنری در این‌ها هنوز آزموده نشده است. اگر در یکی درست کار نکرد، خاموشش کنید.") },
    { group: "added", title: t("افزوده‌ی شما"), hint: "" },
  ];
  byId("apps-list").replaceChildren(...groups.flatMap(({ group, title, hint }) => {
    const inGroup = apps.filter(app => app.group === group);
    if (inGroup.length === 0) return [];
    return [element("h3", "", title), ...(hint ? [element("p", "hint", hint)] : []), ...inGroup.map(readingAppRow)];
  }));
}

/** A reading app's row: its name and program files, its switch, and for a program the reader added, its ✕. */
function readingAppRow(/** @type {ListedReadingApp} */ app) {
  const row = element("div", "row app-row");
  const label = element("div", "lbl");
  const name = element("b");
  name.append(element("bdi", "", app.name));
  const files = element("p", "hint");
  files.append(element("bdi", "", app.programs.join(" · ")));
  label.append(name, files);
  const control = element("div", "ctl");
  const turn = element("button", app.on ? "sw on" : "sw");
  turn.append(element("i"));
  turn.dataset.app = app.programs[0];
  turn.dataset.on = String(app.on);
  turn.setAttribute("role", "switch");
  turn.setAttribute("aria-checked", String(app.on));
  turn.setAttribute("aria-label", app.name);
  control.append(turn);
  if (app.group === "added") {
    const remove = element("button", "remove", "✕");
    remove.setAttribute("type", "button");
    remove.dataset.remove = app.programs[0];
    remove.title = t("برداشتن از فهرست");
    remove.setAttribute("aria-label", t("برداشتن از فهرست: {app}", { app: app.name }));
    control.append(remove);
  }
  row.append(label, control);
  return row;
}

/** "Add a program": the programs with a window open now, each a button that adds it. */
async function openPrograms() {
  /** @type {{ programFile: string, name: string }[]} */
  let programs;
  try {
    ({ programs } = await ask("api/reading-apps/open"));
  } catch {
    flash(t("برنامه‌ی دیکشنری جواب نداد."));
    return;
  }
  const picks = element("div", "picks");
  picks.append(...programs.map(program => {
    const pick = element("button");
    pick.setAttribute("type", "button");
    pick.dataset.add = program.programFile;
    pick.append(element("bdi", "", program.name), " ", element("small", "", program.programFile));
    return pick;
  }));
  const cancel = element("button", "btn", t("انصراف"));
  cancel.setAttribute("type", "button");
  cancel.dataset.closePrograms = "";
  const buttons = element("div", "buttons");
  buttons.append(cancel);
  const box = byId("programs");
  box.replaceChildren(
    element("h3", "", t("کدام برنامه؟")),
    element("p", "hint", programs.length > 0
      ? t("برنامه‌هایی که الان پنجره‌ای باز دارند. اگر برنامه‌ای که می‌خواهید اینجا نیست، اول بازش کنید.")
      : t("هیچ برنامه‌ی دیگری الان پنجره‌ای باز ندارد. اول برنامه را باز کنید، بعد دوباره «افزودن برنامه» را بزنید.")),
    picks,
    buttons);
  box.hidden = false;
  byId("add-program").hidden = true;
  box.focus();
}

/** Closes the box of "Add a program", and the keyboard goes back to its button. */
function closePrograms() {
  const box = byId("programs");
  box.hidden = true;
  box.replaceChildren();
  byId("add-program").hidden = false;
  byId("add-program").focus();
}

/** Sends a change of the reading apps, and shows the list it gives back. */
async function changeReadingApps(/** @type {string} */ path, /** @type {object} */ change) {
  try {
    settings = await ask(path, change);
    render();
    return true;
  } catch {
    flash(t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
    return false;
  }
}

function render() {
  for (const id of SECTIONS) byId(id).hidden = id !== section;
  for (const item of document.querySelectorAll("nav .item"))
    item.classList.toggle("on", /** @type {HTMLElement} */ (item).dataset.go === section);
  renderOverview();
  if (!settings) return;

  const problem = keyProblem();
  byId("key-problem").hidden = !problem || section === "key";
  if (problem) {
    byId("key-problem-title").textContent = problem.title;
    byId("key-problem-text").textContent = problem.text;
  }

  showSwitches(settings);
  showModels();
  showChoices(settings);
  modelsSection.render(settings);
  showSitesOff();
  showReadingApps();
  // Only a panel that was dragged can be put back.
  /** @type {HTMLButtonElement} */ (byId("panel-back")).disabled = !settings.panelMoved;

  const startup = byId("startup");
  const { on, available } = settings.startWithWindows;
  // A copy that can't start with Windows still shows the choice, greyed out.
  startup.classList.toggle("on", on);
  startup.setAttribute("aria-checked", String(on));
  /** @type {HTMLButtonElement} */ (startup).disabled = !available;
  byId("startup-hint").textContent = available
    ? t("برنامه بی‌صدا کنار ساعت می‌نشیند.")
    : t("این نسخه‌ی آزمایشی نمی‌تواند خودش همراه ویندوز روشن شود. نسخه‌ی نصب‌شده می‌تواند.");

  byId("key-welcome").hidden = settings.key.entered;
  byId("key-cancel").hidden = !settings.key.entered;
}

/** Settings the app sent back after a change, shown at once. */
function showSettings(/** @type {Settings} */ next) {
  settings = next;
  render();
}

let flashTimer = 0;
function flash(text) {
  const bar = byId("flash");
  bar.textContent = text;
  bar.hidden = false;
  clearTimeout(flashTimer);
  flashTimer = setTimeout(() => { bar.hidden = true; }, 3200);
}

async function load() {
  try {
    [settings, overview] = await Promise.all([ask("api/settings"), ask("api/overview")]);
  } catch {
    flash(t("برنامه‌ی دیکشنری جواب نداد."));
    return;
  }
  // The language was changed: the page comes again in the new one, on the same section.
  if (inOtherLanguage(settings)) return location.reload();
  render();
}

document.addEventListener("click", async event => {
  const target = /** @type {HTMLElement} */ (event.target);
  const go = /** @type {HTMLElement | null} */ (target.closest("[data-go]"));
  if (go?.dataset.go) return show(go.dataset.go);

  const toggle = /** @type {HTMLElement | null} */ (target.closest("[data-switch]"));
  const choice = /** @type {HTMLElement | null} */ (target.closest("[data-choice]"));
  const turnOn = /** @type {HTMLElement | null} */ (target.closest("[data-turn-on]"));
  const retry = /** @type {HTMLButtonElement | null} */ (target.closest("[data-retry]"));
  const readingApp = /** @type {HTMLElement | null} */ (target.closest("[data-app]"));
  const remove = /** @type {HTMLElement | null} */ (target.closest("[data-remove]"));
  const add = /** @type {HTMLElement | null} */ (target.closest("[data-add]"));
  if (readingApp) {
    const programFile = readingApp.dataset.app;
    // The list is drawn again: the keyboard stays on the same switch.
    if (await changeReadingApps("api/reading-apps/switch", { programFile, on: readingApp.dataset.on !== "true" }))
      /** @type {HTMLElement | null} */ (document.querySelector(`[data-app="${CSS.escape(programFile ?? "")}"]`))?.focus();
  } else if (remove) {
    if (await changeReadingApps("api/reading-apps/remove", { programFile: remove.dataset.remove })) byId("add-program").focus();
  } else if (add) {
    if (await changeReadingApps("api/reading-apps/add", { programFile: add.dataset.add })) closePrograms();
  } else if (target.closest("#add-program")) {
    await openPrograms();
  } else if (target.closest("[data-close-programs]")) {
    closePrograms();
  } else if (turnOn) {
    // Where the ✕ stood, for the keyboard to stay there: the next site's ✕, or the box.
    const at = [...document.querySelectorAll("[data-turn-on]")].indexOf(turnOn);
    try {
      settings = await ask("api/sites/on", { site: turnOn.dataset.turnOn });
      byId("site-error").hidden = true;
      render();
      const crosses = document.querySelectorAll("[data-turn-on]");
      /** @type {HTMLElement} */ (crosses[Math.min(at, crosses.length - 1)] ?? byId("site-input")).focus();
    } catch {
      flash(t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
    }
  } else if (target.closest("#panel-back") && settings?.panelMoved) {
    try {
      settings = await ask("api/panel/back", {});
      render();
      flash(t("پنل به جای اول برگشت."));
    } catch {
      flash(t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
    }
  } else if (retry) {
    retry.disabled = true;
    try {
      overview = await tryConnectionAgain();
      render();
      flash(overview.notice === "offline" ? t("هنوز به اینترنت وصل نیست.") : t("وصل شد."));
    } catch {
      flash(t("برنامه‌ی دیکشنری جواب نداد."));
    } finally {
      retry.disabled = false;
    }
  } else if (target.closest("#startup") && settings?.startWithWindows.available) {
    try {
      settings = await ask("api/settings", { startWithWindows: !settings.startWithWindows.on });
      render();
    } catch {
      flash(t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
    }
  } else if (toggle || choice) {
    try {
      await (toggle ? flipSwitch(toggle) : makeChoice(/** @type {HTMLElement} */ (choice)));
    } catch {
      flash(t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
    }
    // Pause also changes the status, and the language every word.
    load();
  } else if (target.closest("#key-cancel")) {
    /** @type {HTMLInputElement} */ (byId("key-input")).value = "";
    byId("key-error").hidden = true;
    show(backFromKey);
  } else if (target.closest("#exit")) {
    try {
      await ask("api/exit", {});
    } catch {
      flash(t("برنامه بسته نشد. از منوی کنار ساعت «خروج» را بزنید."));
    }
  }
});

byId("key-form").addEventListener("submit", async event => {
  event.preventDefault();
  const input = /** @type {HTMLInputElement} */ (byId("key-input"));
  const error = byId("key-error");
  if (!input.value.trim()) {
    error.textContent = t("کلید خالی است. آن را اینجا بچسبانید.");
    error.hidden = false;
    return;
  }
  const button = /** @type {HTMLButtonElement} */ (document.querySelector("#key-form .primary"));
  button.disabled = true;
  try {
    settings = await ask("api/key", { key: input.value });
    input.value = "";
    error.hidden = true;
    show(backFromKey);
    flash(t("کلید ذخیره شد."));
  } catch {
    error.textContent = t("کلید ذخیره نشد. دوباره امتحان کنید.");
    error.hidden = false;
  } finally {
    button.disabled = false;
  }
});

// A site typed in the box is turned off: by its address, with or without "https://" or "www.".
byId("site-form").addEventListener("submit", async event => {
  event.preventDefault();
  const input = /** @type {HTMLInputElement} */ (byId("site-input"));
  const error = byId("site-error");
  const say = (/** @type {string} */ text) => {
    error.textContent = text;
    error.hidden = false;
  };
  if (!input.value.trim()) return say(t("نشانی سایت را بنویسید."));
  try {
    settings = await ask("api/sites/off", { site: input.value });
    input.value = "";
    error.hidden = true;
    render();
  } catch (failure) {
    // The app says 400 when the text names no site.
    say(String(/** @type {Error} */ (failure).message) === "400"
      ? t("این نشانی یک سایت نیست.")
      : t("تنظیم ذخیره نشد. دوباره امتحان کنید."));
  }
});

// Lookups made, or the key found refused, while the window was in the background.
window.addEventListener("focus", () => {
  load();
  if (section === "notebook") notebookSection.shown();
});

// A setting was changed elsewhere: in the tray menu, the small window, or on a page (Ctrl
// twice, "Turn off on this site").
/** @type {any} */ (window).chrome?.webview?.addEventListener("message", load);

// The small window by the clock opens this window on a section.
window.addEventListener("hashchange", () => {
  const asked = askedSection();
  if (asked && asked !== section) show(asked);
});

/**
 * The section the window opens on: the one the address asks for; on the first start, before
 * a key is entered for Claude's model, the page that asks for it.
 */
function firstSection() {
  return askedSection() ?? (settings && claudeIsChosen(settings) && !settings.key.entered ? "key" : "overview");
}

(async () => {
  await load();
  show(firstSection());
})();
