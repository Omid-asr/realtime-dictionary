// What the app's two windows share: talking to the tray app, Persian digits, what stops
// new Lookups, and this month's cost on the bar marked at $10 and $20. Loaded before each
// window's own script.
"use strict";

const byId = id => /** @type {HTMLElement} */ (document.getElementById(id));

/** Asks the tray app; a body makes it a POST. Returns the reply's JSON, or null when there is none. */
async function ask(path, body) {
  const reply = await fetch(path, body === undefined
    ? { cache: "no-store" }
    : { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
  if (!reply.ok) throw new Error(String(reply.status));
  return reply.status === 204 ? null : reply.json();
}

/** A number in Persian digits, with the Persian decimal point. */
const fa = value => String(value).replace(/\d/g, d => "۰۱۲۳۴۵۶۷۸۹"[Number(d)]).replace(/\./g, "٫");

/** Dollars, with two decimals, in Persian digits. */
const dollars = costNanoUsd => fa((costNanoUsd / 1e9).toFixed(2));

/**
 * What stops new Lookups, by the name the app gives it: the box's words, its colour (red
 * for a problem, grey for the reader's own Pause), whether it offers to enter the key, and
 * the status pill's word.
 */
const NOTICES = {
  "key-missing": {
    title: "کلید حساب Anthropic وارد نشده است",
    text: "تا کلید را وارد نکنید، معنی کلمه‌های تازه نمی‌آید.",
    look: "stop",
    key: true,
    pill: "متوقف",
  },
  "key-rejected": {
    title: "Anthropic کلید واردشده را قبول نکرد",
    text: "کلید ممکن است باطل یا اشتباه باشد. کلید درست را از کنسول Anthropic بردارید و دوباره وارد کنید.",
    look: "stop",
    key: true,
    pill: "متوقف",
  },
  paused: {
    title: "دیکشنری موقتاً خاموش است",
    text: "تا دوباره روشنش نکنید، هیچ جست‌وجویی انجام نمی‌شود.",
    look: "off",
    key: false,
    pill: "موقتاً خاموش",
  },
};

/**
 * @typedef {{ month: string, lookups: number, rejected: number, flagged: number, costNanoUsd: number,
 *   badAnswersOneIn: number | null, averageFirstViewMs: number | null, notice: string }} Overview
 */

/** The pill that says whether the app is ready, stopped, or paused. */
function showStatus(/** @type {HTMLElement} */ pill, /** @type {Overview} */ overview) {
  const notice = NOTICES[overview.notice];
  pill.textContent = notice ? notice.pill : overview.notice === "none" ? "آماده" : "متوقف";
  pill.className = `pill ${notice ? notice.look : overview.notice === "none" ? "ok" : "stop"}`;
}

/** Shows a box for what stops new Lookups, or hides it when nothing does. */
function showNotice(/** @type {HTMLElement} */ box, /** @type {Overview} */ overview) {
  const notice = NOTICES[overview.notice];
  box.hidden = !notice;
  if (!notice) return;
  box.className = `box ${notice.look}`;
  /** @type {HTMLElement} */ (box.querySelector(".notice-title")).textContent = notice.title;
  /** @type {HTMLElement} */ (box.querySelector(".notice-text")).textContent = notice.text;
  const enterKey = box.querySelector(".notice-key");
  if (enterKey) /** @type {HTMLElement} */ (enterKey).hidden = !notice.key;
}

/**
 * Puts the state of each switch of how a Lookup starts (paused, dictionaryMode,
 * doubleClick) on the button that shows it: the one whose data-switch names it.
 */
function showSwitches(/** @type {Record<string, unknown>} */ settings) {
  for (const button of document.querySelectorAll("[data-switch]")) {
    const on = settings[/** @type {HTMLElement} */ (button).dataset.switch ?? ""] === true;
    button.classList.toggle("on", on);
    button.setAttribute("aria-checked", String(on));
  }
}

/**
 * Turns a switch's button over in the app; throws when the change wasn't made. The button
 * itself shows the change once the window is read again (Pause changes the status too).
 */
function flipSwitch(/** @type {HTMLElement} */ button) {
  return ask("api/settings", { [button.dataset.switch ?? ""]: button.getAttribute("aria-checked") !== "true" });
}

/** The month's cost, in dollars, at which the app reminds the reader, and at which Lookups stop. */
const REMINDER_AT = 10;
const STOP_AT = 20;

/**
 * Fills a cost bar to this month's cost: green, yellow from the reminder, red at the stop.
 * The bar runs to the stop; its two marks are made the first time.
 */
function showCost(/** @type {HTMLElement} */ bar, /** @type {number} */ costNanoUsd) {
  if (!bar.firstChild) {
    const fill = document.createElement("div");
    fill.className = "fill";
    bar.append(fill, ...costMark(REMINDER_AT, "یادآوری"), ...costMark(STOP_AT, "توقف"));
  }
  const fill = /** @type {HTMLElement} */ (bar.firstChild);
  const spent = costNanoUsd / 1e9;
  fill.style.width = `${Math.min(100, spent / STOP_AT * 100)}%`;
  fill.classList.toggle("warn", spent >= REMINDER_AT && spent < STOP_AT);
  fill.classList.toggle("stop", spent >= STOP_AT);
}

/** A mark on the cost bar and its words, such as «۱۰ دلار: یادآوری». The mark at the bar's end keeps its words inside. */
function costMark(/** @type {number} */ dollarsAt, /** @type {string} */ what) {
  const tick = document.createElement("i");
  const words = document.createElement("span");
  tick.className = "tick";
  words.className = "tl";
  words.textContent = `${fa(dollarsAt)} دلار: ${what}`;
  if (dollarsAt >= STOP_AT) {
    tick.style.insetInlineEnd = words.style.insetInlineEnd = "0";
  } else {
    tick.style.insetInlineStart = words.style.insetInlineStart = `${dollarsAt / STOP_AT * 100}%`;
    words.classList.add("centred");
  }
  return [tick, words];
}
