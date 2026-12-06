// The Notebook section of the main window («دفترچه‌ی کلمه‌ها»): every saved Lookup, newest
// first, by Reading Source or A–Z, with one search box and one filter at a time. The tray
// app sends the list a page at a time; the next page comes when the end of the list scrolls
// into view. A click on a row opens its Explanation as the panel showed it. Nothing here
// links back to the page that was read: a website's name is plain text.
"use strict";

/**
 * @typedef {{ id: string, expression: string, sentence: string, bold: [number, number][], short: string,
 *   source: { name: string, website: string | null, general: boolean }, createdAt: string, seen: number,
 *   group: string | null }} NotebookRow
 * @typedef {NotebookRow & { language: string, answer: Record<string, string>, kind: string,
 *   more: { lines: Record<string, string>, exampleMarks: [number, number][] } | null }} LookupInFull
 */

const notebookSection = (() => {
  /** How long the search waits after the last key before it asks. */
  const SEARCH_PAUSE_MS = 250;

  /** A line with Persian letters in it reads right to left. */
  const PERSIAN_LETTER = /\p{Script=Arabic}/u;

  /** A run of English inside a Persian line: words in Latin letters, with the spaces between them (as in the panel). */
  const LATIN_RUN = /\p{Script=Latin}[\p{Script=Latin}\p{N}'’-]*(?:\s+[\p{Script=Latin}\p{N}][\p{Script=Latin}\p{N}'’-]*)*/gu;

  const EMPTY_NOTEBOOK = "هنوز کلمه‌ای در دفترچه نیست. معنی هر کلمه‌ای که در مرورگر ببینید، اینجا ذخیره می‌شود.";
  const NOTHING_FOUND = "چیزی پیدا نشد.";

  const search = /** @type {HTMLInputElement} */ (byId("nb-search"));
  const list = byId("nb-list");
  const next = /** @type {HTMLButtonElement} */ (byId("nb-next"));

  let order = "newest";
  let filter = "";
  /** Each list asked for gets a number, and a reply for an older one is dropped. */
  let generation = 0;
  /** How many Lookups the list on show has in all (-1 before the first), and where its next page starts. */
  let total = -1;
  let nextFrom = 0;
  /** The list's first page as it came, to tell whether anything in it changed while the window was away. */
  let firstPage = "";
  /** The Lookups on show: a page asked for after a new Lookup was saved repeats one. */
  let onShow = new Set();
  /** The website and the group of the last row on show, for the headings of the next page. */
  let lastSite = /** @type {string | null} */ (null);
  let lastGroup = /** @type {string | null} */ (null);
  let loadingNext = false;
  let searchTimer = 0;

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
      flash("دفترچه باز نشد. دوباره امتحان کنید.");
      return null;
    }
  }

  /** Shows the list's first page in place of what was on show. */
  async function reload() {
    const mine = ++generation;
    loadingNext = false;
    const page = await askPage(0);
    if (!page || mine !== generation) return;
    nextFrom = 0;
    firstPage = JSON.stringify(page);
    onShow = new Set();
    lastSite = lastGroup = null;
    list.replaceChildren();
    showPage(page);
  }

  /** Adds the next page to the list. */
  async function loadNextPage() {
    if (loadingNext || nextFrom >= total) return;
    loadingNext = true;
    const mine = generation;
    const page = await askPage(nextFrom);
    if (mine !== generation) return;
    loadingNext = false;
    if (page) showPage(page);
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

  function showPage(/** @type {{ total: number, lookups: NotebookRow[] }} */ page) {
    total = page.total;
    nextFrom += page.lookups.length;
    for (const row of page.lookups) {
      if (onShow.has(row.id)) continue;
      onShow.add(row.id);
      list.append(...headingsBefore(row), rowElement(row));
    }
    byId("nb-count").textContent = total <= 0 ? ""
      : onShow.size < total ? `${fa(onShow.size)} تا از ${fa(total)} کلمه` : `${fa(total)} کلمه`;
    const empty = byId("nb-empty");
    empty.hidden = total > 0;
    empty.textContent = search.value.trim() || filter ? NOTHING_FOUND : EMPTY_NOTEBOOK;
    next.hidden = nextFrom >= total;
    // The end of the list may still be in view after this page: the observer looks again.
    endInView.unobserve(next);
    endInView.observe(next);
  }

  /**
   * The headings a row starts under. By Reading Source: the website, then the page (General
   * has no pages). A–Z: the Expression, which the rows under it then leave out.
   */
  function headingsBefore(/** @type {NotebookRow} */ row) {
    const headings = [];
    if (order === "source") {
      const site = row.source.general ? "" : row.source.website ?? "";
      if (site !== lastSite) {
        const heading = element("div", "nb-site");
        heading.append(row.source.general ? "عمومی" : bidi(site));
        if (row.source.general || site) headings.push(heading);
      }
      if (row.group !== lastGroup && !row.source.general) {
        const heading = element("div", "nb-page");
        heading.append(bidi(row.source.name));
        headings.push(heading);
      }
      lastSite = site;
    } else if (order === "az" && row.group !== lastGroup) {
      const heading = element("div", "nb-word", row.expression);
      heading.dir = "ltr";
      heading.lang = "en";
      headings.push(heading);
    }
    lastGroup = row.group;
    return headings;
  }

  /** A row of the list: the Expression, its sentence with the Expression in bold, the short meaning, and where and when. */
  function rowElement(/** @type {NotebookRow} */ row) {
    const item = element("div", "nb-row");
    const head = element("button", "nb-head");
    head.dataset.id = row.id;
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

    const meta = element("span", "meta");
    /** @type {(Node | string)[]} */
    const parts = [];
    if (order !== "source") parts.push(...sourceParts(row.source));
    parts.push(when(row.createdAt));
    if (row.seen > 1) parts.push(`${fa(row.seen)} بار دیده‌شده`);
    parts.forEach((part, at) => meta.append(...(at ? [" · ", part] : [part])));

    head.append(english, meaning, meta);
    item.append(head);
    return item;
  }

  /** The Reading Source as the row names it: «عمومی», or the page's name and its website, as plain text. */
  function sourceParts(/** @type {NotebookRow["source"]} */ source) {
    if (source.general) return ["عمومی"];
    const parts = [bidi(source.name)];
    if (source.website && source.website !== source.name) parts.push(bidi(source.website));
    return parts;
  }

  /** When a Lookup was saved: «امروز», «دیروز», «۳ روز پیش», «هفته‌ی پیش», or the date. */
  function when(/** @type {string} */ createdAt) {
    const saved = new Date(createdAt);
    const days = Math.round((startOfDay(new Date()) - startOfDay(saved)) / 86_400_000);
    if (days <= 0) return "امروز";
    if (days === 1) return "دیروز";
    if (days < 7) return `${fa(days)} روز پیش`;
    if (days < 14) return "هفته‌ی پیش";
    return saved.toLocaleDateString("fa-IR", { day: "numeric", month: "long", year: "numeric" });
  }

  const startOfDay = (/** @type {Date} */ date) => new Date(date.getFullYear(), date.getMonth(), date.getDate()).getTime();

  /** Opens a row's Explanation in full under it, or closes it. */
  async function toggle(/** @type {HTMLElement} */ head) {
    const item = /** @type {HTMLElement} */ (head.parentElement);
    const open = item.querySelector(".nb-full");
    if (open) {
      open.remove();
      head.setAttribute("aria-expanded", "false");
      return;
    }
    if (head.dataset.opening) return;
    head.dataset.opening = "yes";
    /** @type {LookupInFull} */
    let lookup;
    try {
      lookup = await ask(`api/notebook/${head.dataset.id}`);
    } catch {
      flash("این کلمه باز نشد. دوباره امتحان کنید.");
      return;
    } finally {
      delete head.dataset.opening;
    }
    if (!head.isConnected || item.querySelector(".nb-full")) return;
    item.append(fullExplanation(lookup));
    head.setAttribute("aria-expanded", "true");
  }

  /** The Explanation as the panel showed it, with More if it was opened, and how many times it was seen. */
  function fullExplanation(/** @type {LookupInFull} */ lookup) {
    const { answer } = lookup;
    const card = element("div", "nb-full");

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

    card.append(element("div", "seen", lookup.seen === 1 ? "یک بار دیده‌شده" : `${fa(lookup.seen)} بار دیده‌شده`));
    return card;
  }

  /** A line of an answer, right to left when it is Persian, with any English in it kept as one piece. */
  function line(/** @type {string} */ tag, /** @type {string} */ field, /** @type {string | undefined} */ text) {
    const shown = element(tag, field);
    showLine(shown, text ?? "");
    return shown;
  }

  function showLine(/** @type {HTMLElement} */ shown, /** @type {string} */ text) {
    if (!PERSIAN_LETTER.test(text)) {
      shown.dir = "ltr";
      shown.textContent = text;
      return;
    }
    shown.dir = "rtl";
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

  // The next page comes when the end of the list scrolls into view; the button does the same by hand.
  const endInView = new IntersectionObserver(entries => {
    if (entries.some(entry => entry.isIntersecting)) loadNextPage();
  });
  next.addEventListener("click", loadNextPage);

  list.addEventListener("click", event => {
    const head = /** @type {HTMLElement | null} */ (/** @type {HTMLElement} */ (event.target).closest(".nb-head"));
    if (head) toggle(head);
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
