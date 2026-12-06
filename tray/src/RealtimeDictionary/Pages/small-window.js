// The small window by the clock: whether the app is ready, the Notebook button, and this
// month's cost and figures. Its buttons ask the app to open the main window. It tells the
// window it runs in how tall it is, and when the reader closes it.
"use strict";

/** The window this page runs in, when it runs in the app's own. */
const host = /** @type {any} */ (window).chrome?.webview;

const tell = message => host?.postMessage(message);

/** @type {Overview | null} */
let overview = null;

function render() {
  if (!overview) return;
  showStatus(byId("status"), overview);
  const notice = NOTICES[overview.notice];
  byId("notice").hidden = !notice;
  if (notice) {
    byId("notice-title").textContent = notice.title;
    byId("notice-text").textContent = notice.text;
  }
  byId("cost").textContent = `${dollars(overview.costNanoUsd)} دلار`;
  showCost(byId("cost-bar"), overview.costNanoUsd);
  byId("nums").textContent =
    `${fa(overview.lookups)} جست‌وجو · ${fa(overview.rejected)} معنیِ ردشده · ${fa(overview.flagged)} «جواب خوب نبود»`;
}

async function load() {
  try {
    overview = await ask("api/overview");
  } catch {
    return;
  }
  render();
}

document.addEventListener("click", async event => {
  const target = /** @type {HTMLElement} */ (event.target);
  const open = /** @type {HTMLElement | null} */ (target.closest("[data-open]"));
  if (open) {
    // An empty section is the main window as it was left.
    await ask("api/open-main-window", { section: open.dataset.open || null }).catch(() => {});
  } else if (target.closest("#close")) {
    tell({ close: true });
  }
});

document.addEventListener("keydown", event => {
  if (event.key === "Escape") tell({ close: true });
});

new ResizeObserver(() => tell({ height: Math.ceil(document.body.getBoundingClientRect().height) })).observe(document.body);

// The app asks again each time it shows the window.
host?.addEventListener("message", load);
load();
