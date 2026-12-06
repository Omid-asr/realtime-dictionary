// The small window by the clock: whether the app is ready, and a box when it isn't (with
// "try again" when it isn't on the internet), the cost reminder, the Notebook button, this
// month's cost and figures, and the three switches of how a Lookup starts. Its buttons ask
// the app to open the main window. It tells the window it runs in how tall it is, and when
// the reader closes it.
"use strict";

/** The window this page runs in, when it runs in the app's own. */
const host = /** @type {any} */ (window).chrome?.webview;

const tell = message => host?.postMessage(message);

/** @type {Overview | null} */
let overview = null;

function render() {
  if (!overview) return;
  showStatus(byId("status"), overview);
  showNotice(byId("notice"), overview);
  showReminder(byId("reminder"), overview);
  byId("cost").textContent = t("{n} دلار", { n: dollars(overview.costNanoUsd) });
  showCost(byId("cost-bar"), overview.costNanoUsd);
  byId("nums").textContent = t("{lookups} جست‌وجو · {rejected} معنیِ ردشده · {flagged} «جواب خوب نبود»",
    { lookups: overview.lookups, rejected: overview.rejected, flagged: overview.flagged });
}

async function load() {
  let settings;
  try {
    [settings, overview] = await Promise.all([ask("api/settings"), ask("api/overview")]);
  } catch {
    return;
  }
  // The language was changed: the page comes again in the new one.
  if (inOtherLanguage(settings)) return location.reload();
  showSwitches(settings);
  render();
}

document.addEventListener("click", async event => {
  const target = /** @type {HTMLElement} */ (event.target);
  const open = /** @type {HTMLElement | null} */ (target.closest("[data-open]"));
  const toggle = /** @type {HTMLElement | null} */ (target.closest("[data-switch]"));
  const retry = /** @type {HTMLButtonElement | null} */ (target.closest("[data-retry]"));
  if (open) {
    // An empty section is the main window as it was left.
    await ask("api/open-main-window", { section: open.dataset.open || null }).catch(() => {});
  } else if (retry) {
    // Still not on the internet: the box stays as it is, which says so.
    retry.disabled = true;
    overview = await tryConnectionAgain().catch(() => overview);
    retry.disabled = false;
    render();
  } else if (toggle) {
    // Read again: Pause also changes the status. A switch the app couldn't change stays as
    // it was; this small window has no room for a message, and the app's server failing is
    // the only way that happens.
    await flipSwitch(toggle).catch(() => {});
    load();
  } else if (target.closest("#close")) {
    tell({ close: true });
  }
});

document.addEventListener("keydown", event => {
  if (event.key === "Escape") tell({ close: true });
});

new ResizeObserver(() => tell({ height: Math.ceil(document.body.getBoundingClientRect().height) })).observe(document.body);

// The app asks again each time it shows the window, and when a switch was changed elsewhere.
host?.addEventListener("message", load);
load();
