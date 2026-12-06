// The Notebook section of the main window («دفترچه‌ی کلمه‌ها»): every saved Lookup, newest
// first, by Reading Source or A–Z, with one search box and one filter at a time. The tray
// app sends the list a page at a time; the next page comes when the end of the list scrolls
// into view. A click on a row opens its Explanation as the panel showed it. Nothing here
// links back to the page that was read: a website's name is plain text.
//
// The reader also acts on what is saved: «بلدم» on a row takes its Expression off the main
// list, «جواب خوب نبود» Flags its answer with a short note, and Lookups can be moved to
// another Reading Source or deleted, one, several chosen, or a whole Reading Source, after
// one confirmation. A Reading Source is renamed from its heading in «بر اساس منبع».
//
// And the reader takes their Lookups out: a file for Anki with the ones not sent before, and
// a full backup that opens in Excel. The tray app asks where to save each.
"use strict";

/**
 * @typedef {{ id: string, name: string, website: string | null, general: boolean }} SourceShown
 * @typedef {{ id: string, expression: string, sentence: string, bold: [number, number][], short: string,
 *   source: SourceShown, createdAt: string, seen: number, form: string, known: boolean, flagged: boolean,
 *   flagNote: string | null, group: string | null }} NotebookRow
 * @typedef {NotebookRow & { language: string, answer: Record<string, string>, kind: string,
 *   more: { lines: Record<string, string>, exampleMarks: [number, number][] } | null }} LookupInFull
 * @typedef {SourceShown & { lookups: number }} SourceOffered
 */

const notebookSection = (() => {
  /** How long the search waits after the last key before it asks. */
  const SEARCH_PAUSE_MS = 250;

  /** A line with Persian letters in it reads right to left. */
  const PERSIAN_LETTER = /\p{Script=Arabic}/u;

  /** A run of English inside a Persian line: words in Latin letters, with the spaces between them (as in the panel). */
  const LATIN_RUN = /\p{Script=Latin}[\p{Script=Latin}\p{N}'’-]*(?:\s+[\p{Script=Latin}\p{N}][\p{Script=Latin}\p{N}'’-]*)*/gu;

  const EMPTY_NOTEBOOK = t("هنوز کلمه‌ای در دفترچه نیست. معنی هر کلمه‌ای که در مرورگر ببینید، اینجا ذخیره می‌شود.");
  const NOTHING_FOUND = t("چیزی پیدا نشد.");
  const NOT_DONE = t("انجام نشد. دوباره امتحان کنید.");
  const GENERAL = t("عمومی");

  /** The longest note a Flag takes, and the longest name of a Reading Source, as the tray app allows. */
  const FLAG_NOTE_LENGTH = 500;
  const SOURCE_NAME_LENGTH = 300;

  const search = /** @type {HTMLInputElement} */ (byId("nb-search"));
  const list = byId("nb-list");
  const next = /** @type {HTMLButtonElement} */ (byId("nb-next"));
  const bar = byId("nb-bar");

  let order = "newest";
  let filter = "";
  /** Each list asked for gets a number, and a reply for an older one is dropped. */
  let generation = 0;
  /** How many Lookups the list on show has in all (-1 before the first), and where its next page starts. */
  let total = -1;
  let nextFrom = 0;
  /** The list's first page as it came, to tell whether anything in it changed while the window was away. */
  let firstPage = "";
  /** The rows on show, in their order, by Lookup id: a page asked for after a new Lookup was saved repeats one. */
  let rows = /** @type {Map<string, NotebookRow>} */ (new Map());
  /** The website and the group of the last row on show, for the headings of the next page. */
  let lastSite = /** @type {string | null} */ (null);
  let lastGroup = /** @type {string | null} */ (null);
  /** The next page while it is on its way. */
  let nextPage = /** @type {Promise<void> | null} */ (null);
  let searchTimer = 0;
  /** Whether a click on a row chooses it, for moving or deleting several at once; and the rows chosen. */
  let choosing = false;
  const chosen = /** @type {Set<string>} */ (new Set());

  /** The address of a page of the list as it is now ordered, filtered and searched. */
  function pageAddress(/** @type {number} */ from) {
    const query = new URLSearchParams({ order, from: String(from) });
    if (filter) query.set("filter", filter);
    if (search.value.trim()) query.set("search", search.value.trim());
    return `api/notebook?${query}`;
  }

  /** @returns {Promise<{ total: number, lookups: NotebookRow[] } | null>} */
  async function askPage(/** @type {number} */ from) {
    try {
      return await ask(pageAddress(from));
    } catch {
      flash(t("دفترچه باز نشد. دوباره امتحان کنید."));
      return null;
    }
  }

  /** Shows the list's first page in place of what was on show. */
  async function reload() {
    const mine = ++generation;
    nextPage = null;
    const page = await askPage(0);
    if (!page || mine !== generation) return;
    nextFrom = 0;
    firstPage = JSON.stringify(page);
    rows = new Map();
    chosen.clear();
    updateBar();
    lastSite = lastGroup = null;
    list.replaceChildren();
    showPage(page);
  }

  /** Adds the next page to the list; asked again while it is on its way, it waits for the same one. */
  function loadNextPage() {
    if (nextPage) return nextPage;
    if (nextFrom >= total) return Promise.resolve();
    const mine = generation;
    nextPage = (async () => {
      const page = await askPage(nextFrom);
      if (mine !== generation) return;
      nextPage = null;
      if (page) showPage(page);
    })();
    return nextPage;
  }

  /**
   * Brings the list up to date if anything in its first page changed while it was away: a
   * Lookup saved, seen again, or given another meaning. The list on show stays as it is,
   * scrolled and opened, when nothing did.
   */
  async function refresh() {
    if (total < 0) return reload();
    const mine = generation;
    let page;
    try {
      page = await ask(pageAddress(0));
    } catch {
      return;
    }
    if (mine === generation && JSON.stringify(page) !== firstPage) reload();
  }

  /**
   * After a change made here, which the list on show already shows: takes the list's count
   * and first page as the tray app now has them, so that coming back to the window doesn't
   * redraw it. When the change emptied what was on show, the next Lookups come.
   */
  async function settle() {
    const mine = generation;
    let page;
    try {
      page = await ask(pageAddress(0));
    } catch {
      return;
    }
    if (mine !== generation) return;
    firstPage = JSON.stringify(page);
    total = page.total;
    if (rows.size === 0 && total > 0) return reload();
    showCount();
  }

  function showPage(/** @type {{ total: number, lookups: NotebookRow[] }} */ page) {
    total = page.total;
    nextFrom += page.lookups.length;
    for (const row of page.lookups) {
      if (rows.has(row.id)) continue;
      rows.set(row.id, row);
      list.append(...headingsBefore(row), rowElement(row));
    }
    showCount();
    // The end of the list may still be in view after this page: the observer looks again.
    endInView.unobserve(next);
    endInView.observe(next);
  }

  function showCount() {
    byId("nb-count").textContent = total <= 0 ? ""
      : rows.size < total ? t("{shown} تا از {n} کلمه", { shown: rows.size, n: total }) : t("{n} کلمه", { n: total });
    const empty = byId("nb-empty");
    empty.hidden = total > 0;
    empty.textContent = search.value.trim() || filter ? NOTHING_FOUND : EMPTY_NOTEBOOK;
    next.hidden = nextFrom >= total;
  }

  /**
   * Which website heading a row stands under, by Reading Source: its website's, General's,
   * or, for a Reading Source with no website (a book the reader named), its own.
   */
  function siteOf(/** @type {NotebookRow | undefined} */ row) {
    if (!row) return null;
    return row.source.general ? "general" : row.source.website ? `site:${row.source.website}` : `own:${row.source.id}`;
  }

  /**
   * The headings a row starts under. By Reading Source: the website, then the page; General
   * and a Reading Source with no website have one heading of their own. A–Z: the Expression,
   * which the rows under it then leave out. A Reading Source's heading has its actions.
   */
  function headingsBefore(/** @type {NotebookRow} */ row) {
    const headings = [];
    const { source } = row;
    if (order === "source") {
      const site = siteOf(row);
      if (site !== lastSite) {
        if (source.general) headings.push(heading("nb-site", GENERAL, source, false));
        else if (source.website) headings.push(heading("nb-site", bidi(source.website)));
        else headings.push(heading("nb-site", bidi(source.name), source, true));
      }
      if (row.group !== lastGroup && source.website && !source.general)
        headings.push(heading("nb-page", bidi(source.name), source, true));
      lastSite = site;
    } else if (order === "az" && row.group !== lastGroup) {
      const word = element("div", "nb-word", row.expression);
      word.dir = "ltr";
      word.lang = "en";
      headings.push(word);
    }
    lastGroup = row.group;
    return headings;
  }

  /** A heading of the list; a Reading Source's has a way to rename it and to delete it whole. */
  function heading(/** @type {string} */ className, /** @type {Node | string} */ name,
    /** @type {SourceShown | null} */ source = null, canRename = false) {
    const made = element("div", className);
    const shown = element("span", "nb-hname");
    shown.append(name);
    made.append(shown);
    if (source) {
      made.dataset.source = source.id;
      const acts = element("span", "nb-hacts");
      if (canRename) acts.append(actButton("nb-link", "rename-source", t("تغییر نام")));
      acts.append(actButton("nb-link", "delete-source", t("پاک کردن همه")));
      made.append(acts);
    }
    return made;
  }

  /**
   * A row of the list: the Expression, its sentence with the Expression in bold, the short
   * meaning; under them where and when, the Flag, and the buttons «بلدم» and «جواب خوب نبود».
   */
  function rowElement(/** @type {NotebookRow} */ row) {
    const item = element("div", "nb-row");
    item.dataset.id = row.id;
    const top = element("div", "nb-top");

    // Shown only while choosing several rows.
    const pick = /** @type {HTMLInputElement} */ (element("input", "nb-pick"));
    pick.type = "checkbox";
    pick.checked = chosen.has(row.id);
    pick.setAttribute("aria-label", t("انتخاب {word}", { word: row.expression }));

    const head = element("button", "nb-head");
    head.setAttribute("aria-expanded", "false");
    const english = element("span", "en");
    english.dir = "ltr";
    english.lang = "en";
    if (order !== "az") english.append(element("span", "x", row.expression));
    const sentence = element("span", "snt");
    marked(sentence, row.sentence, row.bold, "b");
    english.append(sentence);
    const meaning = element("span", "fa");
    showLine(meaning, row.short);
    head.append(english, meaning);

    const line = element("div", "nb-line");
    const meta = element("span", "meta");
    /** @type {(Node | string)[]} */
    const parts = [];
    if (order !== "source") parts.push(...sourceParts(row.source));
    parts.push(when(row.createdAt));
    if (row.seen > 1) parts.push(t("{n} بار دیده‌شده", { n: row.seen }));
    parts.forEach((part, at) => meta.append(...(at ? [" · ", part] : [part])));
    if (row.flagged) {
      const flag = element("span", "nb-flagnote", t("جواب خوب نبود"));
      if (row.flagNote) flag.append(": ", bidi(row.flagNote));
      meta.append(flag);
    }

    const acts = element("span", "nb-acts");
    const known = actButton("nb-act", "known", row.known ? t("✓ بلدم") : t("بلدم"));
    known.classList.toggle("on", row.known);
    known.setAttribute("aria-pressed", String(row.known));
    known.title = row.known ? t("برگرداندن به فهرست اصلی") : t("این کلمه را بلدم: از فهرست اصلی برود");
    const flagged = actButton("nb-act flag", "flag", t("جواب خوب نبود"));
    flagged.classList.toggle("on", row.flagged);
    flagged.setAttribute("aria-pressed", String(row.flagged));
    flagged.title = row.flagged ? t("یادداشت یا برداشتن علامت") : t("علامت بزنید تا برای بررسی کیفیت جمع شود");
    acts.append(known, flagged);
    line.append(meta, acts);

    top.append(pick, head, line);
    item.append(top);
    return item;
  }

  function actButton(/** @type {string} */ className, /** @type {string} */ act, /** @type {string} */ text) {
    const button = /** @type {HTMLButtonElement} */ (element("button", className, text));
    button.type = "button";
    button.dataset.act = act;
    return button;
  }

  /** The Reading Source as the row names it: «عمومی», or the page's name and its website, as plain text. */
  function sourceParts(/** @type {SourceShown} */ source) {
    if (source.general) return [GENERAL];
    const parts = [bidi(source.name)];
    if (source.website && source.website !== source.name) parts.push(bidi(source.website));
    return parts;
  }

  /** When a Lookup was saved: «امروز», «دیروز», «۳ روز پیش», «هفته‌ی پیش», or the date. */
  function when(/** @type {string} */ createdAt) {
    const saved = new Date(createdAt);
    const days = Math.round((startOfDay(new Date()) - startOfDay(saved)) / 86_400_000);
    if (days <= 0) return t("امروز");
    if (days === 1) return t("دیروز");
    if (days < 7) return t("{n} روز پیش", { n: days });
    if (days < 14) return t("هفته‌ی پیش");
    return dateText(saved);
  }

  const startOfDay = (/** @type {Date} */ date) => new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();

  /** The row of a Lookup on show, or null. */
  function rowItem(/** @type {string} */ id) {
    return /** @type {HTMLElement | null} */ (list.querySelector(`.nb-row[data-id="${CSS.escape(id)}"]`));
  }

  /** Draws a row again after a change, keeping it open if it was, and the focus where it was. */
  function redraw(/** @type {string} */ id) {
    const item = rowItem(id);
    const row = rows.get(id);
    if (!item || !row) return;
    const fresh = rowElement(row);
    const open = item.querySelector(".nb-full");
    if (open) {
      fresh.append(open);
      fresh.querySelector(".nb-head")?.setAttribute("aria-expanded", "true");
    }
    const focused = /** @type {HTMLElement | null} */ (item.contains(document.activeElement) ? document.activeElement : null);
    item.replaceWith(fresh);
    if (focused?.dataset.act) /** @type {HTMLElement | null} */ (fresh.querySelector(`[data-act="${focused.dataset.act}"]`))?.focus();
  }

  /** Takes rows off the list on show, with any heading left with nothing under it. */
  function removeRows(/** @type {string[]} */ ids) {
    let removed = 0;
    for (const id of ids) {
      if (!rows.delete(id)) continue;
      removed++;
      chosen.delete(id);
      rowItem(id)?.remove();
    }
    nextFrom = Math.max(0, nextFrom - removed);
    total = Math.max(0, total - removed);
    tidyHeadings();
    // The next page's headings follow the last row still on show.
    const last = [...rows.values()].at(-1);
    lastSite = order === "source" ? siteOf(last) : null;
    lastGroup = last?.group ?? null;
    showCount();
    updateBar();
  }

  /** Takes away the headings that have no row under them any more. */
  function tidyHeadings() {
    let rowUnder = { site: false, page: false, word: false };
    for (const child of [...list.children].reverse()) {
      if (child.classList.contains("nb-row")) {
        rowUnder = { site: true, page: true, word: true };
      } else if (child.classList.contains("nb-page")) {
        if (!rowUnder.page) child.remove();
        rowUnder.page = false;
      } else if (child.classList.contains("nb-site")) {
        if (!rowUnder.site) child.remove();
        rowUnder = { ...rowUnder, site: false, page: false };
      } else if (child.classList.contains("nb-word")) {
        if (!rowUnder.word) child.remove();
        rowUnder.word = false;
      }
    }
  }

  /** Opens a row's Explanation in full under it, or closes it. */
  async function toggle(/** @type {HTMLElement} */ item) {
    const head = /** @type {HTMLElement} */ (item.querySelector(".nb-head"));
    const open = item.querySelector(".nb-full");
    if (open) {
      open.remove();
      head.setAttribute("aria-expanded", "false");
      return;
    }
    if (item.dataset.opening) return;
    item.dataset.opening = "yes";
    /** @type {LookupInFull} */
    let lookup;
    try {
      lookup = await ask(`api/notebook/${item.dataset.id}`);
    } catch {
      flash(t("این کلمه باز نشد. دوباره امتحان کنید."));
      return;
    } finally {
      delete item.dataset.opening;
    }
    // The row may have been drawn again meanwhile: the card goes under the row now on show.
    const now = rowItem(lookup.id);
    if (!now || now.querySelector(".nb-full")) return;
    now.append(fullExplanation(lookup));
    now.querySelector(".nb-head")?.setAttribute("aria-expanded", "true");
  }

  /**
   * The Explanation as the panel showed it, with More if it was opened, how many times it
   * was seen, and the ways to move it to another Reading Source or delete it.
   */
  function fullExplanation(/** @type {LookupInFull} */ lookup) {
    const { answer } = lookup;
    const card = element("div", "nb-full");
    // The labels of its lines in the language it was saved in, as the panel showed them.
    card.lang = lookup.language === "English" ? "en" : "fa";

    const pronunciation = element("div", "pronunciation", answer.PRONUNCIATION ?? "");
    pronunciation.dir = "ltr";
    const expression = element("span", "expression", lookup.expression);
    expression.dir = "ltr";
    expression.lang = "en";
    // As in the panel: the Expression on the left under its pronunciation, its kind beside it.
    const head = element("div", "head");
    head.dir = "ltr";
    head.append(expression, line("span", "kind", lookup.kind));
    card.append(pronunciation, head, line("div", "meaning", answer.MEANING), line("div", "equivalents", answer.EQUIVALENTS));

    if (lookup.more) {
      const { lines, exampleMarks } = lookup.more;
      const example = element("div", "example");
      example.dir = "ltr";
      example.lang = "en";
      marked(example, lines.EXAMPLE ?? "", exampleMarks, "mark");
      const part = element("div", "more");
      part.append(
        example,
        line("div", "example-in-persian", lines.TRANSLATION),
        line("div", "difference", lines.DIFFERENCE),
        line("div", "detail", lines.DETAIL),
        line("div", "watch-out", lines["WATCH OUT"]));
      card.append(part);
    }

    const foot = element("div", "seen");
    const acts = element("span", "nb-full-acts");
    acts.append(actButton("nb-link", "move-one", t("انتقال به منبع دیگر…")), actButton("nb-link danger-text", "delete-one", t("پاک کردن")));
    foot.append(element("span", "", lookup.seen === 1 ? t("یک بار دیده‌شده") : t("{n} بار دیده‌شده", { n: lookup.seen })), acts);
    card.append(foot);
    return card;
  }

  /** A line of an answer, right to left when it is Persian, with any English in it kept as one piece. */
  function line(/** @type {string} */ tag, /** @type {string} */ field, /** @type {string | undefined} */ text) {
    const shown = element(tag, field);
    showLine(shown, text ?? "");
    return shown;
  }

  /** Puts a line of an answer in: an English one left-to-right, a Persian one marked Persian, which matters in the English window. */
  function showLine(/** @type {HTMLElement} */ shown, /** @type {string} */ text) {
    if (!PERSIAN_LETTER.test(text)) {
      shown.dir = "ltr";
      shown.lang = "en";
      shown.textContent = text;
      return;
    }
    shown.dir = "rtl";
    shown.lang = "fa";
    /** @type {(Node | string)[]} */
    const pieces = [];
    let from = 0;
    for (const run of text.matchAll(LATIN_RUN)) {
      const english = document.createElement("bdi");
      english.dir = "ltr";
      english.lang = "en";
      english.textContent = run[0];
      pieces.push(text.slice(from, run.index), english);
      from = run.index + run[0].length;
    }
    shown.replaceChildren(...pieces, text.slice(from));
  }

  /** Puts English text into an element with some stretches of it, given as [start, length], in a tag of their own. */
  function marked(/** @type {HTMLElement} */ shown, /** @type {string} */ text, /** @type {[number, number][]} */ stretches, /** @type {string} */ tag) {
    /** @type {(Node | string)[]} */
    const pieces = [];
    let from = 0;
    for (const [start, length] of [...stretches].sort((a, b) => a[0] - b[0])) {
      if (start < from) continue;   // inside the stretch before it
      pieces.push(text.slice(from, start), element(tag, "", text.slice(start, start + length)));
      from = start + length;
    }
    shown.replaceChildren(...pieces, text.slice(from));
  }

  function element(/** @type {string} */ tag, /** @type {string} */ className, text = "") {
    const made = document.createElement(tag);
    if (className) made.className = className;
    if (text) made.textContent = text;
    return made;
  }

  /** Text that may be in either direction, such as a page's name, kept as one piece. */
  function bidi(/** @type {string} */ text) {
    return element("bdi", "", text);
  }

  /** Marks which of a set of buttons is on. */
  function pressed(/** @type {string} */ selector, /** @type {(button: HTMLElement) => boolean} */ on) {
    for (const button of /** @type {NodeListOf<HTMLElement>} */ (document.querySelectorAll(selector))) {
      button.classList.toggle("on", on(button));
      button.setAttribute("aria-pressed", String(on(button)));
    }
  }

  // What the reader does with saved Lookups

  /**
   * «بلدم»: marks the row's Expression Known, or takes the mark off. Every row of the same
   * Expression goes with it: off the main list, or out of the Known filter.
   */
  async function setKnown(/** @type {NotebookRow} */ row) {
    const known = !row.known;
    try {
      await ask("api/notebook/known", { lookupId: row.id, known });
    } catch {
      return flash(NOT_DONE);
    }
    const same = [...rows.values()].filter(other => other.form === row.form);
    if (known ? filter === "" : filter === "known") {
      removeRows(same.map(other => other.id));
    } else {
      for (const other of same) {
        other.known = known;
        redraw(other.id);
      }
    }
    flash(known ? t("به «بلدم» رفت. با «بلدم» در بالای دفترچه پیدا می‌شود.") : t("از «بلدم» درآمد و به فهرست برگشت."));
    settle();
  }

  /** «جواب خوب نبود»: Flags the row's answer, with an optional short note, or takes the Flag off. */
  function askFlag(/** @type {NotebookRow} */ row) {
    const note = /** @type {HTMLInputElement} */ (element("input", ""));
    note.type = "text";
    note.maxLength = FLAG_NOTE_LENGTH;
    note.value = row.flagNote ?? "";
    note.placeholder = t("مثلاً: معادل‌ها طبیعی نیستند");
    note.setAttribute("aria-label", t("یادداشت کوتاه"));
    const label = element("p", "hint", t("چه چیزی خوب نبود؟ یک یادداشت کوتاه، اگر بخواهید. جواب‌های علامت‌خورده برای بررسی کیفیت جمع می‌شوند."));

    /** @param {boolean} flagged */
    const save = flagged => async () => {
      try {
        await ask("api/notebook/flag", { lookupId: row.id, flagged, note: flagged ? note.value : null });
      } catch {
        flash(NOT_DONE);
        return false;
      }
      // The list may have come again while the window was open: the row on show now takes the change.
      const now = rows.get(row.id);
      if (now) {
        now.flagged = flagged;
        now.flagNote = flagged && note.value.trim() ? note.value.trim() : null;
        if (!flagged && filter === "flagged") removeRows([row.id]);
        else redraw(row.id);
      }
      flash(flagged ? t("علامت «جواب خوب نبود» خورد.") : t("علامت «جواب خوب نبود» برداشته شد."));
      settle();
      return true;
    };
    const buttons = [{ text: t("ثبت"), kind: "primary small", work: save(true) }];
    if (row.flagged) buttons.push({ text: t("برداشتن علامت"), kind: "btn", work: save(false) });
    dialog(t("جواب خوب نبود"), [label, note], buttons);
  }

  /** Asks where to move these Lookups: to a Reading Source there is, or to a new one the reader names. */
  async function askMove(/** @type {string[]} */ ids) {
    /** @type {SourceOffered[]} */
    let sources;
    try {
      ({ sources } = await ask("api/notebook/sources"));
    } catch {
      return flash(NOT_DONE);
    }
    const here = new Set(ids.map(id => rows.get(id)?.source.id));
    const choices = element("div", "nb-choices");
    choices.setAttribute("role", "radiogroup");
    choices.setAttribute("aria-label", t("منبع"));
    /** @type {HTMLInputElement | null} */
    let first = null;
    for (const source of sources) {
      const choice = /** @type {HTMLInputElement} */ (element("input", ""));
      choice.type = "radio";
      choice.name = "nb-move-to";
      choice.value = source.id;
      // The name, and under it in small letters the website and how many words it holds.
      const label = element("label", "nb-choice");
      const named = element("span", "nb-choice-name");
      named.append(source.general ? GENERAL : bidi(source.name));
      const about = element("span", "hint");
      if (source.website && !source.general) about.append(bidi(source.website), " · ");
      about.append(t("{n} کلمه", { n: source.lookups }));
      if (here.size === 1 && here.has(source.id)) {
        // Where the Lookups are already.
        choice.disabled = true;
        about.append(t(" · همین‌جاست"));
      } else {
        first ??= choice;
      }
      named.append(about);
      label.append(choice, named);
      choices.append(label);
    }
    const fresh = /** @type {HTMLInputElement} */ (element("input", ""));
    fresh.type = "radio";
    fresh.name = "nb-move-to";
    fresh.value = "";
    const freshName = /** @type {HTMLInputElement} */ (element("input", ""));
    freshName.type = "text";
    freshName.maxLength = SOURCE_NAME_LENGTH;
    freshName.placeholder = t("منبع تازه، مثلاً نام یک کتاب");
    freshName.setAttribute("aria-label", t("نام منبع تازه"));
    freshName.addEventListener("focus", () => { fresh.checked = true; });
    const freshLabel = element("label", "nb-choice nb-fresh");
    freshLabel.append(fresh, freshName);
    choices.append(freshLabel);
    const start = first ?? fresh;
    start.checked = true;

    const what = ids.length === 1 ? t("این کلمه به کدام منبع برود؟") : t("این {n} کلمه به کدام منبع بروند؟", { n: ids.length });
    dialog(t("انتقال به منبع دیگر"), [element("p", "", what), choices], [{
      text: t("انتقال"), kind: "primary small", work: async () => {
        const picked = /** @type {HTMLInputElement | null} */ (choices.querySelector("input[type=radio]:checked"));
        const request = picked?.value
          ? { lookupIds: ids, sourceId: picked.value }
          : { lookupIds: ids, newSourceName: freshName.value.trim() };
        if (!picked?.value && !freshName.value.trim()) {
          freshName.focus();
          flash(t("نام منبع تازه را بنویسید."));
          return false;
        }
        try {
          await ask("api/notebook/move", request);
        } catch {
          flash(NOT_DONE);
          return false;
        }
        setChoosing(false);
        flash(ids.length === 1 ? t("منتقل شد.") : t("{n} کلمه منتقل شد.", { n: ids.length }));
        await reload();
        return true;
      },
    }], start === fresh ? freshName : start);
  }

  /** Asks once, then deletes these Lookups. */
  function askDelete(/** @type {string[]} */ ids) {
    const row = ids.length === 1 ? rows.get(ids[0]) : undefined;
    const question = element("p", "");
    if (row) question.append(...withName("{name} در این جمله از دفترچه پاک شود؟", row.expression));
    else question.append(t("{n} کلمه از دفترچه پاک شود؟", { n: ids.length }));
    confirmDelete(question, async () => {
      await ask("api/notebook/delete", { lookupIds: ids });
      removeRows(ids);
      setChoosing(false);
      flash(ids.length === 1 ? t("پاک شد.") : t("{n} کلمه پاک شد.", { n: ids.length }));
      settle();
    });
  }

  /** Asks once, then deletes a whole Reading Source with its Lookups. */
  async function askDeleteSource(/** @type {string} */ sourceId) {
    /** @type {SourceOffered | undefined} */
    let source;
    try {
      source = (/** @type {{ sources: SourceOffered[] }} */ (await ask("api/notebook/sources"))).sources.find(s => s.id === sourceId);
    } catch {
      return flash(NOT_DONE);
    }
    if (!source) return reload();
    const question = element("p", "");
    question.append(...withName("همه‌ی {n} کلمه‌ی «{name}» از دفترچه پاک شود؟", source.general ? GENERAL : source.name, { n: source.lookups }));
    confirmDelete(question, async () => {
      await ask("api/notebook/delete", { sourceId });
      setChoosing(false);
      flash(t("پاک شد."));
      await reload();
    });
  }

  /** The one confirmation before anything is deleted. It opens on «انصراف», so a key held down deletes nothing. */
  function confirmDelete(/** @type {HTMLElement} */ question, /** @type {() => Promise<void>} */ remove) {
    const cost = element("p", "hint", t("هزینه‌ی این جست‌وجوها در حساب هزینه‌ها می‌ماند."));
    dialog(t("پاک کردن از دفترچه"), [question, cost], [{
      text: t("پاک شود"), kind: "primary small danger", work: async () => {
        try {
          await remove();
          return true;
        } catch {
          flash(NOT_DONE);
          return false;
        }
      },
    }], "cancel");
  }

  /** Asks for a Reading Source's new name, and gives it. */
  function askRename(/** @type {string} */ sourceId) {
    const source = [...rows.values()].find(row => row.source.id === sourceId)?.source;
    if (!source) return;
    const name = /** @type {HTMLInputElement} */ (element("input", ""));
    name.type = "text";
    name.maxLength = SOURCE_NAME_LENGTH;
    name.value = source.name;
    name.dir = "auto";
    name.setAttribute("aria-label", t("نام تازه"));
    dialog(t("تغییر نام منبع"), [name], [{
      text: t("ذخیره"), kind: "primary small", work: async () => {
        if (!name.value.trim()) {
          name.focus();
          return false;
        }
        try {
          await ask("api/notebook/rename-source", { sourceId, name: name.value.trim() });
        } catch {
          flash(NOT_DONE);
          return false;
        }
        flash(t("نام منبع عوض شد."));
        await reload();
        return true;
      },
    }]);
    name.select();
  }

  /**
   * A small window over the Notebook that asks one thing, with its buttons and «انصراف».
   * A button's work says whether the window may close; Esc and «انصراف» close it. While it
   * is open nothing behind it can be reached, with the mouse or with Tab, and a click beside
   * it does nothing: the second click of a double-click must not close it as it opens. When
   * it closes, the focus goes back where it was, or to what stands there now.
   * @param {string} title
   * @param {HTMLElement[]} content
   * @param {{ text: string, kind: string, work: () => Promise<boolean> }[]} buttons
   * @param {HTMLElement | "cancel" | null} focusOn Where the focus goes first: by default the first text box, or the first button.
   */
  function dialog(title, content, buttons, focusOn = null) {
    const before = /** @type {HTMLElement | null} */ (document.activeElement);
    const place = placeOf(before);
    const behind = /** @type {HTMLElement} */ (document.querySelector(".cols"));
    const shade = element("div", "nb-shade");
    const box = element("div", "nb-dialog");
    box.setAttribute("role", "dialog");
    box.setAttribute("aria-modal", "true");
    const titled = element("h3", "", title);
    titled.id = "nb-dialog-title";
    box.setAttribute("aria-labelledby", titled.id);
    const row = element("div", "buttons");
    const all = () => /** @type {HTMLButtonElement[]} */ ([...row.querySelectorAll("button")]);
    const close = () => {
      shade.remove();
      behind.inert = false;
      document.removeEventListener("keydown", onKey, true);
      focusBack(before, place);
    };
    for (const { text, kind, work } of buttons) {
      const button = /** @type {HTMLButtonElement} */ (element("button", kind, text));
      button.type = "button";
      button.addEventListener("click", async () => {
        for (const each of all()) each.disabled = true;
        const done = await work();
        if (done) close();
        else for (const each of all()) each.disabled = false;
      });
      row.append(button);
    }
    const cancel = /** @type {HTMLButtonElement} */ (element("button", "btn", t("انصراف")));
    cancel.type = "button";
    cancel.addEventListener("click", close);
    row.append(cancel);
    box.append(titled, ...content, row);
    shade.append(box);
    /** @param {KeyboardEvent} event */
    function onKey(event) {
      if (event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        close();
      } else if (event.key === "Enter" && event.target instanceof HTMLInputElement && event.target.type === "text") {
        event.preventDefault();
        all()[0]?.click();
      } else if (event.key === "Tab") {
        // Round and round inside the window; a group of choices is one stop, at the one chosen.
        const stops = /** @type {(HTMLInputElement | HTMLButtonElement)[]} */ ([...box.querySelectorAll("input, button")])
          .filter(stop => !stop.disabled && (stop.type !== "radio" || /** @type {HTMLInputElement} */ (stop).checked));
        const at = stops.indexOf(/** @type {HTMLInputElement} */ (document.activeElement));
        const to = event.shiftKey ? (at <= 0 ? stops.length - 1 : at - 1) : (at + 1) % stops.length;
        event.preventDefault();
        stops[to]?.focus();
      }
    }
    document.addEventListener("keydown", onKey, true);
    behind.inert = true;
    document.body.append(shade);
    (focusOn === "cancel" ? cancel : focusOn ?? /** @type {HTMLElement | null} */ (box.querySelector("input[type=text]")) ?? all()[0]).focus();
  }

  /**
   * @typedef {{ act: string | null, id: string | null, source: string | null, around: string[], inBar: boolean }} Place
   * Where a button stands: the row or the Reading Source heading it is on and what it does;
   * the rows after its row, then those before it, nearest first; or the bar of chosen rows.
   */

  /** @returns {Place} */
  function placeOf(/** @type {HTMLElement | null} */ control) {
    const id = /** @type {HTMLElement | null} */ (control?.closest(".nb-row") ?? null)?.dataset.id ?? null;
    const ids = [...rows.keys()];
    const at = id ? ids.indexOf(id) : -1;
    return {
      act: control?.dataset.act ?? null,
      id,
      source: /** @type {HTMLElement | null} */ (control?.closest("[data-source]") ?? null)?.dataset.source ?? null,
      around: at < 0 ? [] : [...ids.slice(at + 1), ...ids.slice(0, at).reverse()],
      inBar: !!control && bar.contains(control),
    };
  }

  /**
   * Puts the focus back on the button a window was opened from; when that is gone (its row
   * deleted, the list drawn again) or hidden, on the same button where it stands now, its
   * row, the nearest row left, or what the reader started from.
   */
  function focusBack(/** @type {HTMLElement | null} */ before, /** @type {Place} */ place) {
    if (before?.isConnected && before.getClientRects().length > 0) return before.focus();
    const same = place.act ? `[data-act="${place.act}"]` : ".nb-head";
    const item = place.id ? rowItem(place.id) : null;
    const heading = place.source ? list.querySelector(`[data-source="${CSS.escape(place.source)}"]`) : null;
    const standIn = /** @type {HTMLElement | null} */ (item?.querySelector(same) ?? item?.querySelector(".nb-head")
      ?? heading?.querySelector(same) ?? place.around.map(id => rowItem(id)?.querySelector(".nb-head")).find(Boolean) ?? null);
    (standIn ?? (place.inBar ? byId("nb-choose") : search)).focus();
  }

  // Choosing several rows

  function setChoosing(/** @type {boolean} */ on) {
    choosing = on;
    if (!on) chosen.clear();
    list.classList.toggle("choosing", on);
    for (const pick of /** @type {NodeListOf<HTMLInputElement>} */ (list.querySelectorAll(".nb-pick")))
      pick.checked = chosen.has(/** @type {HTMLElement} */ (pick.closest(".nb-row")).dataset.id ?? "");
    const button = byId("nb-choose");
    button.classList.toggle("on", on);
    button.setAttribute("aria-pressed", String(on));
    updateBar();
  }

  function choose(/** @type {string} */ id, /** @type {boolean} */ on) {
    if (on) chosen.add(id);
    else chosen.delete(id);
    const pick = /** @type {HTMLInputElement | null} */ (rowItem(id)?.querySelector(".nb-pick") ?? null);
    if (pick) pick.checked = on;
    updateBar();
  }

  /** «انتخاب همه»: every Lookup of the list as it is filtered and searched, the ones further down too. */
  async function chooseAll() {
    const mine = generation;
    while (nextFrom < total && mine === generation && choosing) {
      const from = nextFrom;
      await loadNextPage();
      if (nextFrom === from) break;   // the page didn't come
    }
    if (mine !== generation || !choosing) return;
    for (const id of rows.keys()) choose(id, true);
  }

  function updateBar() {
    bar.hidden = !choosing;
    byId("nb-chosen").textContent = chosen.size
      ? t("{n} کلمه انتخاب شده", { n: chosen.size })
      : t("روی کلمه‌ها بزنید تا انتخاب شوند.");
    for (const button of /** @type {NodeListOf<HTMLButtonElement>} */ (bar.querySelectorAll("[data-act=move-chosen], [data-act=delete-chosen]")))
      button.disabled = chosen.size === 0;
  }

  // The next page comes when the end of the list scrolls into view; the button does the same by hand.
  const endInView = new IntersectionObserver(entries => {
    if (entries.some(entry => entry.isIntersecting)) loadNextPage();
  });
  next.addEventListener("click", loadNextPage);

  list.addEventListener("click", event => {
    const target = /** @type {HTMLElement} */ (event.target);
    const act = /** @type {HTMLElement | null} */ (target.closest("[data-act]"));
    if (act) {
      const id = /** @type {HTMLElement | null} */ (act.closest(".nb-row"))?.dataset.id;
      const row = id ? rows.get(id) : undefined;
      const source = /** @type {HTMLElement | null} */ (act.closest("[data-source]"))?.dataset.source;
      switch (act.dataset.act) {
        case "known": if (row) setKnown(row); break;
        case "flag": if (row) askFlag(row); break;
        case "move-one": if (row) askMove([row.id]); break;
        case "delete-one": if (row) askDelete([row.id]); break;
        case "rename-source": if (source) askRename(source); break;
        case "delete-source": if (source) askDeleteSource(source); break;
      }
      return;
    }
    const top = /** @type {HTMLElement | null} */ (target.closest(".nb-top"));
    const item = /** @type {HTMLElement | null} */ (top?.parentElement ?? null);
    if (!item?.dataset.id) return;
    if (choosing) {
      // The box itself has already changed by the click; anywhere else on the row changes it.
      const pick = /** @type {HTMLInputElement} */ (item.querySelector(".nb-pick"));
      choose(item.dataset.id, target === pick ? pick.checked : !chosen.has(item.dataset.id));
    } else if (!target.closest(".nb-pick")) {
      toggle(item);
    }
  });

  bar.addEventListener("click", event => {
    const act = /** @type {HTMLElement | null} */ (/** @type {HTMLElement} */ (event.target).closest("[data-act]"));
    switch (act?.dataset.act) {
      case "choose-all": chooseAll(); break;
      case "move-chosen": if (chosen.size) askMove([...chosen]); break;
      case "delete-chosen": if (chosen.size) askDelete([...chosen]); break;
      case "end-choosing": setChoosing(false); break;
    }
  });

  // Taking the Lookups out

  /**
   * «خروجی برای Anki» and «پشتیبان کامل»: the tray app asks where to save, then writes the
   * file. While it works the button can't be pressed again; nothing is said when the reader
   * cancels. The Anki file marks its Lookups sent, so they won't come in the next one.
   */
  const outButtons = /** @type {HTMLButtonElement[]} */ ([...document.querySelectorAll("[data-out]")]);

  async function takeOut(/** @type {HTMLButtonElement} */ button) {
    const anki = button.dataset.out === "anki";
    // One file at a time: the second button would open a second Save window over the first.
    for (const each of outButtons) each.disabled = true;
    try {
      const done = await ask(anki ? "api/notebook/anki" : "api/notebook/backup", {});
      if (done.cancelled) return;
      if (!anki) flash(t("پشتیبان ذخیره شد."));
      else if (done.cards === 0) flash(t("کلمه‌ی تازه‌ای برای Anki نیست."));
      else flash(t("{n} کارت در فایل ذخیره شد. در Anki با Import واردش کنید.", { n: done.cards }));
    } catch {
      flash(t("فایل ذخیره نشد. دوباره یا در جای دیگری امتحان کنید."));
    } finally {
      for (const each of outButtons) each.disabled = false;
    }
  }

  for (const button of outButtons) button.addEventListener("click", () => takeOut(button));

  byId("nb-choose").addEventListener("click", () => setChoosing(!choosing));

  document.addEventListener("keydown", event => {
    if (event.key === "Escape" && choosing && !byId("notebook").hidden && !document.querySelector(".nb-shade")) setChoosing(false);
  });

  byId("nb-orders").addEventListener("click", event => {
    const button = /** @type {HTMLElement | null} */ (/** @type {HTMLElement} */ (event.target).closest("[data-order]"));
    if (!button?.dataset.order || button.dataset.order === order) return;
    order = button.dataset.order;
    pressed("[data-order]", other => other === button);
    reload();
  });

  byId("nb-filters").addEventListener("click", event => {
    const button = /** @type {HTMLElement | null} */ (/** @type {HTMLElement} */ (event.target).closest("[data-filter]"));
    if (!button?.dataset.filter) return;
    // One filter at a time; the one that is on goes off with a second click.
    filter = button.dataset.filter === filter ? "" : button.dataset.filter;
    pressed("[data-filter]", other => other.dataset.filter === filter);
    reload();
  });

  search.addEventListener("input", () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(reload, SEARCH_PAUSE_MS);
  });

  return {
    /** Called each time the Notebook comes on show, and when the window comes back with it on show. */
    shown: refresh,
  };
})();
