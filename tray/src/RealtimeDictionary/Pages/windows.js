// What the app's two windows share: talking to the tray app, what stops new Lookups, the
// switches and the choices, and this month's cost on the bar marked at $10 and $20. Loaded
// after language.js and before each window's own script.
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

/** Dollars, with two decimals, as the windows write a number. */
const dollars = costNanoUsd => figure((costNanoUsd / 1e9).toFixed(2));

/**
 * The month's cost, in dollars, at which the app reminds the reader, and at which Lookups stop.
 * The app's own are `ClaudeAccess.ReminderAtUsd` and `StopAtUsd`; a tray test checks that these agree.
 */
const REMINDER_AT = 10;
const STOP_AT = 20;

/**
 * What stops new Lookups, by the name the app gives it: the box's words, its colour (red
 * for a problem, yellow for one that may pass in a moment, grey for the reader's own Pause),
 * whether it offers to enter the key or to try again, and the status pill's word.
 */
const NOTICES = {
  "key-missing": {
    title: t("کلید حساب Anthropic وارد نشده است"),
    text: t("تا کلید را وارد نکنید، معنی کلمه‌های تازه نمی‌آید."),
    look: "stop",
    key: true,
    retry: false,
    pill: t("متوقف"),
  },
  "key-rejected": {
    title: t("Anthropic کلید واردشده را قبول نکرد"),
    text: t("کلید ممکن است باطل یا اشتباه باشد. کلید درست را از کنسول Anthropic بردارید و دوباره وارد کنید."),
    look: "stop",
    key: true,
    retry: false,
    pill: t("متوقف"),
  },
  "month-limit": {
    title: t("جست‌وجو تا اول ماه بعد متوقف است"),
    text: t("هزینه‌ی این ماه به {stop} دلار رسید. دفترچه و کلمه‌هایی که قبلاً دیده‌اید مثل همیشه کار می‌کنند.", { stop: STOP_AT }),
    look: "stop",
    key: false,
    retry: false,
    pill: t("متوقف"),
  },
  "spend-limit": {
    title: t("جست‌وجو تا اول ماه بعد متوقف است"),
    text: t("سقف ماهانه‌ی حساب Anthropic پر شده است، هرچند شمارنده‌ی این برنامه کمتر نشان می‌دهد. دفترچه مثل همیشه کار می‌کند."),
    look: "stop",
    key: false,
    retry: false,
    pill: t("متوقف"),
  },
  paused: {
    title: t("دیکشنری موقتاً خاموش است"),
    text: t("تا دوباره روشنش نکنید، هیچ جست‌وجویی انجام نمی‌شود."),
    look: "off",
    key: false,
    retry: false,
    pill: t("موقتاً خاموش"),
  },
  offline: {
    title: t("به اینترنت وصل نیست"),
    text: t("معنی کلمه‌های تازه نمی‌آید. دفترچه و کلمه‌هایی که قبلاً دیده‌اید بدون اینترنت کار می‌کنند."),
    look: "warn",
    key: false,
    retry: true,
    pill: t("بدون اینترنت"),
  },
};

/** The yellow box, until the month ends, once its cost passed the reminder. */
const COST_REMINDER = {
  title: t("هزینه‌ی این ماه از {reminder} دلار گذشت", { reminder: REMINDER_AT }),
  text: t("مصرف عادی حدود ۵ دلار در ماه است. در {stop} دلار، جست‌وجو تا آخر ماه متوقف می‌شود.", { stop: STOP_AT }),
};

/**
 * @typedef {{ month: string, lookups: number, rejected: number, flagged: number, costNanoUsd: number,
 *   badAnswersOneIn: number | null, averageFirstViewMs: number | null, notice: string, costReminder: boolean }} Overview
 */

/** The pill that says whether the app is ready, stopped, paused, or without internet. */
function showStatus(/** @type {HTMLElement} */ pill, /** @type {Overview} */ overview) {
  const notice = NOTICES[overview.notice];
  pill.textContent = notice ? notice.pill : overview.notice === "none" ? t("آماده") : t("متوقف");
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
  const retry = box.querySelector(".notice-retry");
  if (retry) /** @type {HTMLElement} */ (retry).hidden = !notice.retry;
}

/** Shows the yellow reminder box while the month's cost is past the reminder, or hides it. */
function showReminder(/** @type {HTMLElement} */ box, /** @type {Overview} */ overview) {
  box.hidden = !overview.costReminder;
  /** @type {HTMLElement} */ (box.querySelector(".notice-title")).textContent = COST_REMINDER.title;
  /** @type {HTMLElement} */ (box.querySelector(".notice-text")).textContent = COST_REMINDER.text;
}

/**
 * "Try again" in the box that says the app isn't on the internet: the app looks whether
 * Anthropic can be reached now, and gives back the Overview as it then is. Throws when the
 * app didn't answer.
 * @returns {Promise<Overview>}
 */
function tryConnectionAgain() {
  return ask("api/connection/check", {});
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

/**
 * Marks, among the buttons of each choice (explanationLanguage, model, textSize), the one
 * whose data-value is the value chosen.
 */
function showChoices(/** @type {Record<string, unknown>} */ settings) {
  for (const button of /** @type {NodeListOf<HTMLElement>} */ (document.querySelectorAll("[data-choice]"))) {
    const on = settings[button.dataset.choice ?? ""] === button.dataset.value;
    button.classList.toggle("on", on);
    button.setAttribute("aria-pressed", String(on));
  }
}

/** Makes a choice in the app; throws when it wasn't made. */
function makeChoice(/** @type {HTMLElement} */ button) {
  return ask("api/settings", { [button.dataset.choice ?? ""]: button.dataset.value });
}

/**
 * Fills a cost bar to this month's cost: green, yellow from the reminder, red at the stop.
 * The bar runs to the stop; its two marks are made the first time.
 */
function showCost(/** @type {HTMLElement} */ bar, /** @type {number} */ costNanoUsd) {
  if (!bar.firstChild) {
    const fill = document.createElement("div");
    fill.className = "fill";
    bar.append(fill, ...costMark(REMINDER_AT, t("یادآوری")), ...costMark(STOP_AT, t("توقف")));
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
  words.textContent = t("{n} دلار: {what}", { n: dollarsAt, what });
  if (dollarsAt >= STOP_AT) {
    tick.style.insetInlineEnd = words.style.insetInlineEnd = "0";
  } else {
    tick.style.insetInlineStart = words.style.insetInlineStart = `${dollarsAt / STOP_AT * 100}%`;
    words.classList.add("centred");
  }
  return [tick, words];
}
