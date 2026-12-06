// The main window's page. It talks to the tray app with the same local API as the
// extension; the window it runs in adds the secret of this start to every request. The
// section on show is in the address after "#", so the app can open the window on one.
"use strict";

const SECTIONS = ["overview", "notebook", "lookup", "panel", "sites", "app", "key"];

/**
 * @type {{ key: { entered: boolean, endsWith: string | null, rejected: boolean },
 *   startWithWindows: { on: boolean, available: boolean },
 *   paused: boolean, doubleClick: boolean, dictionaryMode: boolean } | null}
 */
let settings = null;
/** @type {Overview | null} */
let overview = null;
let section = "overview";
/** The section the key page goes back to after the key is saved, or when it is left with Cancel. */
let backFromKey = "overview";

function keyProblem() {
  if (!settings) return null;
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
  const pausedBox = byId("paused-box");
  if (overview.notice === "paused") showNotice(pausedBox, overview);
  else pausedBox.hidden = true;
  byId("lookups").textContent = fa(overview.lookups);
  byId("rejected").textContent = fa(overview.rejected);
  byId("flagged").textContent = fa(overview.flagged);
  byId("cost").textContent = dollars(overview.costNanoUsd);
  showCost(byId("cost-bar"), overview.costNanoUsd);
  const bad = overview.badAnswersOneIn === null
    ? "جواب‌های بد: این ماه هیچ."
    : `جواب‌های بد: حدود ۱ از هر ${fa(overview.badAnswersOneIn)} جست‌وجو.`;
  const wait = overview.averageFirstViewMs === null
    ? ""
    : ` میانگین زمان تا دیدن معنی: ${fa((overview.averageFirstViewMs / 1000).toFixed(1))} ثانیه.`;
  byId("quality").textContent = bad + wait;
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

  const startup = byId("startup");
  const { on, available } = settings.startWithWindows;
  // A copy that can't start with Windows still shows the choice, greyed out.
  startup.classList.toggle("on", on);
  startup.setAttribute("aria-checked", String(on));
  /** @type {HTMLButtonElement} */ (startup).disabled = !available;
  byId("startup-hint").textContent = available
    ? "برنامه بی‌صدا کنار ساعت می‌نشیند."
    : "این نسخه‌ی آزمایشی نمی‌تواند خودش همراه ویندوز روشن شود. نسخه‌ی نصب‌شده می‌تواند.";

  const keyState = byId("key-state");
  const { entered, endsWith, rejected } = settings.key;
  keyState.textContent = !entered ? "وارد نشده" : rejected ? "✕ پذیرفته نشد" : "✓ وارد شده، پایانش ";
  keyState.classList.toggle("bad", !entered || rejected);
  if (entered) {
    const end = document.createElement("bdi");
    end.textContent = `…${endsWith}`;
    keyState.append(rejected ? " " : "", end);
  }
  byId("key-change").textContent = entered ? "تغییر" : "وارد کردن";

  byId("key-welcome").hidden = entered;
  byId("key-cancel").hidden = !entered;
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
    flash("برنامه‌ی دیکشنری جواب نداد.");
    return;
  }
  render();
}

document.addEventListener("click", async event => {
  const target = /** @type {HTMLElement} */ (event.target);
  const go = /** @type {HTMLElement | null} */ (target.closest("[data-go]"));
  if (go?.dataset.go) return show(go.dataset.go);

  const toggle = /** @type {HTMLElement | null} */ (target.closest("[data-switch]"));
  if (target.closest("#startup") && settings?.startWithWindows.available) {
    try {
      settings = await ask("api/settings", { startWithWindows: !settings.startWithWindows.on });
      render();
    } catch {
      flash("تنظیم ذخیره نشد. دوباره امتحان کنید.");
    }
  } else if (toggle) {
    try {
      await flipSwitch(toggle);
    } catch {
      flash("تنظیم ذخیره نشد. دوباره امتحان کنید.");
    }
    // Pause also changes the status.
    load();
  } else if (target.closest("#key-cancel")) {
    /** @type {HTMLInputElement} */ (byId("key-input")).value = "";
    byId("key-error").hidden = true;
    show(backFromKey);
  } else if (target.closest("#exit")) {
    try {
      await ask("api/exit", {});
    } catch {
      flash("برنامه بسته نشد. از منوی کنار ساعت «خروج» را بزنید.");
    }
  }
});

byId("key-form").addEventListener("submit", async event => {
  event.preventDefault();
  const input = /** @type {HTMLInputElement} */ (byId("key-input"));
  const error = byId("key-error");
  if (!input.value.trim()) {
    error.textContent = "کلید خالی است. آن را اینجا بچسبانید.";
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
    flash("کلید ذخیره شد.");
  } catch {
    error.textContent = "کلید ذخیره نشد. دوباره امتحان کنید.";
    error.hidden = false;
  } finally {
    button.disabled = false;
  }
});

// Lookups made, or the key found refused, while the window was in the background.
window.addEventListener("focus", () => {
  load();
  if (section === "notebook") notebookSection.shown();
});

// A switch was changed elsewhere: in the tray menu, the small window, or on a page (Ctrl twice).
/** @type {any} */ (window).chrome?.webview?.addEventListener("message", load);

// The small window by the clock opens this window on a section.
window.addEventListener("hashchange", () => {
  const asked = askedSection();
  if (asked && asked !== section) show(asked);
});

/** The section the window opens on: the one the address asks for; on the first start, before a key is entered, the page that asks for it. */
function firstSection() {
  return askedSection() ?? (settings && !settings.key.entered ? "key" : "overview");
}

(async () => {
  await load();
  show(firstSection());
})();
