// The main window's page. It talks to the tray app with the same local API as the
// extension; the window it runs in adds the secret of this start to every request. The
// section on show is in the address after "#", so the app can open the window on one.
"use strict";

const SECTIONS = ["overview", "notebook", "lookup", "models", "panel", "sites", "app", "key"];

/**
 * @typedef {ModelSettings & { startWithWindows: { on: boolean, available: boolean },
 *   paused: boolean, doubleClick: boolean, dictionaryMode: boolean,
 *   explanationLanguage: string, textSize: string, sitesOff: string[], panelMoved: boolean }} Settings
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
  if (turnOn) {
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
