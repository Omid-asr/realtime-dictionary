// The main window's page. It talks to the tray app with the same local API as the
// extension; the window it runs in adds the secret of this start to every request.
"use strict";

const SECTIONS = ["overview", "notebook", "lookup", "panel", "sites", "app", "key"];

const KEY_PROBLEMS = {
  missing: {
    title: "کلید حساب Anthropic وارد نشده است",
    text: "تا کلید را وارد نکنید، معنی کلمه‌های تازه نمی‌آید.",
  },
  rejected: {
    title: "Anthropic کلید واردشده را قبول نکرد",
    text: "کلید ممکن است باطل یا اشتباه باشد. کلید درست را از کنسول Anthropic بردارید و دوباره وارد کنید.",
  },
};

/** @type {{ key: { entered: boolean, endsWith: string | null, rejected: boolean }, startWithWindows: { on: boolean, available: boolean } } | null} */
let settings = null;
let section = "overview";
/** The section the key page goes back to after the key is saved, or when it is left with Cancel. */
let backFromKey = "overview";

const byId = id => /** @type {HTMLElement} */ (document.getElementById(id));

/** Asks the tray app; a body makes it a POST. Returns the reply's JSON, or null when there is none. */
async function ask(path, body) {
  const reply = await fetch(path, body === undefined
    ? { cache: "no-store" }
    : { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) });
  if (!reply.ok) throw new Error(String(reply.status));
  return reply.status === 204 ? null : reply.json();
}

function keyProblem() {
  if (!settings) return null;
  if (!settings.key.entered) return KEY_PROBLEMS.missing;
  return settings.key.rejected ? KEY_PROBLEMS.rejected : null;
}

function show(next) {
  if (next === "key" && section !== "key") backFromKey = section;
  section = next;
  render();
  if (next === "key") byId("key-input").focus();
}

function render() {
  for (const id of SECTIONS) byId(id).hidden = id !== section;
  for (const item of document.querySelectorAll("nav .item"))
    item.classList.toggle("on", /** @type {HTMLElement} */ (item).dataset.go === section);
  if (!settings) return;

  const problem = keyProblem();
  byId("key-problem").hidden = !problem || section === "key";
  if (problem) {
    byId("key-problem-title").textContent = problem.title;
    byId("key-problem-text").textContent = problem.text;
  }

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
    settings = await ask("api/settings");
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

  if (target.closest("#startup") && settings?.startWithWindows.available) {
    try {
      settings = await ask("api/settings", { startWithWindows: !settings.startWithWindows.on });
      render();
    } catch {
      flash("تنظیم ذخیره نشد. دوباره امتحان کنید.");
    }
  } else if (target.closest("#key-cancel")) {
    byId("key-input").value = "";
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

// A Lookup may have found the key refused while the window was in the background.
window.addEventListener("focus", load);

// On the first start, before a key is entered, the window opens on the page that asks for it.
(async () => {
  await load();
  show(settings && !settings.key.entered ? "key" : "overview");
})();
