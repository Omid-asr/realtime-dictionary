// @ts-check
// The panel at the right edge of the window, as approved in the popup design. It lives
// in its own isolated container, so the page's styles can't change it and it can't
// change the page. It never takes the keyboard focus.

const PANEL_ID = 'realtime-dictionary-panel';

/** The Persian font, under a name no page uses. The file comes with the extension. */
const PERSIAN_FONT = 'Realtime Dictionary Vazirmatn';
const PERSIAN_FONT_FILE = 'fonts/Vazirmatn-Variable.woff2';

/** Which part of the panel each labelled line of an Explanation fills. */
const FIELD_OF_LABEL = /** @type {const} */ ({
  PRONUNCIATION: 'pronunciation',
  EXPRESSION: 'expression',
  KIND: 'kind',
  MEANING: 'meaning',
  EQUIVALENTS: 'equivalents',
  'IN THIS SENTENCE': 'in-this-sentence',
});

/** The one line shown when no Explanation came, by the kind of notice. */
const NOTICE_LINES = /** @type {Record<string, string>} */ ({
  'app-not-running': 'برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.',
  'key-missing': 'کلید Anthropic در برنامه‌ی دیکشنری وارد نشده است.',
  'key-rejected': 'Anthropic کلید وارد‌شده را قبول نکرد.',
  failed: 'نشد این را توضیح بدهم. برای امتحان دوباره کلیک کنید.',
});

/** Shown beside the pointed word until the first line of the answer arrives. */
const LOOKING_UP_LINE = 'در حال یافتن معنی…';

/** The quiet line under an Explanation that was saved. */
const SAVED_LINE = 'در دفترچه ذخیره شد';

const PERSIAN_LETTER = /\p{Script=Arabic}/u;

/** A run of English inside a Persian line: words in Latin letters, with the spaces between them. */
const LATIN_RUN = /\p{Script=Latin}[\p{Script=Latin}\p{N}'’-]*(?:\s+[\p{Script=Latin}\p{N}][\p{Script=Latin}\p{N}'’-]*)*/gu;

const PANEL_STYLES = `
  .panel {
    --bg: #ffffff; --fg: #1c1c1c; --border: #e2ded4; --muted: #6f6b63;
    --lit: ${HIGHLIGHT_COLOURS.light}; --chip-bg: #edf2fc; --chip-fg: #2c4d8f;
    --shadow: 0 10px 30px rgba(0, 0, 0, .13), 0 2px 6px rgba(0, 0, 0, .07);
    --persian: "${PERSIAN_FONT}", Tahoma, sans-serif;
    color-scheme: light;

    box-sizing: border-box; width: 350px; max-height: calc(100vh - 32px);
    overflow: auto;
    padding: 12px 18px 14px; background: var(--bg); color: var(--fg);
    border: 1px solid var(--border); border-radius: 12px; box-shadow: var(--shadow);
    font: 14.5px/1.55 "Segoe UI", system-ui, sans-serif;
    direction: ltr; text-align: left; cursor: default;
  }
  .panel[data-look="dark"] {
    --bg: #25272b; --fg: #eeeae2; --border: #3a3d43; --muted: #a29e95;
    --lit: ${HIGHLIGHT_COLOURS.dark}; --chip-bg: #2e3850; --chip-fg: #c1d3ff;
    --shadow: 0 10px 30px rgba(0, 0, 0, .5), 0 2px 6px rgba(0, 0, 0, .3);
    color-scheme: dark;
  }
  [data-field]:empty, .looking-up:empty { display: none; }
  [dir="ltr"] { direction: ltr; text-align: left; }
  [dir="rtl"] { direction: rtl; text-align: right; font-family: var(--persian); }
  bdi[dir="ltr"] { font-family: "Segoe UI", system-ui, sans-serif; }

  .top {
    display: flex; justify-content: space-between; align-items: center; margin-bottom: 8px;
    color: var(--muted); font-size: 11.5px; letter-spacing: .08em; text-transform: uppercase;
  }
  [data-action="close"] {
    margin: 0; padding: 2px 6px; border: 0; border-radius: 4px; background: none;
    color: var(--muted); font: inherit; font-size: 14px; line-height: 1.3; letter-spacing: 0; cursor: pointer;
  }
  [data-action="close"]:hover { background: var(--chip-bg); }

  [data-field="pronunciation"] { color: var(--muted); font-size: 13.5px; }
  .head { display: flex; flex-wrap: wrap; align-items: baseline; gap: 8px; margin-bottom: 6px; }
  .head:not(:has(:not(:empty))) { display: none; }
  [data-field="expression"] { font-size: 21px; font-weight: 650; line-height: 1.3; }
  [data-field="expression"].pointed { opacity: .7; }
  [data-field="kind"] {
    padding: 1px 8px; border-radius: 99px; background: var(--chip-bg); color: var(--chip-fg);
    font-size: 12px; white-space: nowrap;
  }
  .looking-up { color: var(--muted); font-size: 12.5px; animation: pulse 1s infinite alternate; }
  @keyframes pulse { from { opacity: .45; } to { opacity: 1; } }

  [data-field="sentence"] {
    margin: 6px 0 12px; padding: 6px 0 6px 12px; border-left: 3px solid var(--border);
    color: var(--muted); font: 15.5px/1.55 Georgia, "Times New Roman", serif;
  }
  [data-field="sentence"] mark { background: var(--lit); color: var(--fg); border-radius: 2px; }

  [data-field="meaning"], [data-field="equivalents"], [data-field="in-this-sentence"], [data-field="notice"] {
    margin: 0 0 7px; font-size: 15.5px; line-height: 1.9;
  }
  [data-field="equivalents"] { font-weight: 600; }
  [data-field="notice"] { margin: 0; }
  [data-field="notice"][data-action="retry"] { cursor: pointer; }
  [data-field="notice"][data-action="retry"]:hover { text-decoration: underline; }

  .foot {
    margin-top: 6px; padding-top: 7px; border-top: 1px solid var(--border);
    color: var(--muted); font-size: 12.5px;
  }
  .foot:not(:has(:not(:empty))) { display: none; }
  [data-field="saved"]::before { content: "✓ "; }

  @media (prefers-reduced-motion: reduce) { .looking-up { animation: none; } }
`;

/** The loading of the Persian font, started when the first panel opens. @type {Promise<void> | null} */
let persianFont = null;

/**
 * Gives the page's fonts the Persian font from the extension's own files. A font named
 * inside the panel's isolated styles is not loaded by the browser, so it is added here,
 * read as bytes: a page that allows no fonts from outside still gets it. Until it is
 * there, and if it can't be read, Persian shows in Tahoma.
 */
function loadPersianFont() {
  persianFont ??= (async () => {
    const file = await fetch(chrome.runtime.getURL(PERSIAN_FONT_FILE));
    if (!file.ok) throw new Error('The font file is missing.');
    const font = new FontFace(PERSIAN_FONT, await file.arrayBuffer(), { weight: '100 900' });
    document.fonts.add(await font.load());
  })().catch(() => {
    persianFont = null;   // tried again with the next panel
  });
}

/**
 * Opens the panel, replacing one that is already open. Until the answer arrives it shows
 * the pointed word and the reader's sentence.
 *
 * @param {object} lookup
 * @param {string} lookup.word        The pointed word.
 * @param {string} lookup.sentence    The reader's sentence.
 * @param {Look} lookup.look          The look of the page around the word.
 * @param {() => void} lookup.onClosed  Called when the reader clicks the ✕; the caller then closes the panel.
 * @param {() => void} lookup.onRetry   Called when the reader clicks "couldn't explain this".
 */
function openPanel({ word, sentence, look, onClosed, onRetry }) {
  document.getElementById(PANEL_ID)?.remove();
  loadPersianFont();

  const host = document.createElement('div');
  host.id = PANEL_ID;
  // Set on the element itself and marked important, so no rule of the page can move or hide it.
  host.style.cssText = 'all: initial !important; position: fixed !important; top: 16px !important;'
    + ' right: 16px !important; z-index: 2147483647 !important; display: block !important;';
  const root = host.attachShadow({ mode: 'open' });
  const styles = new CSSStyleSheet();
  styles.replaceSync(PANEL_STYLES);
  root.adoptedStyleSheets = [styles];

  const panel = document.createElement('div');
  panel.className = 'panel';
  panel.lang = 'fa';
  panel.dataset.look = look;
  // A click in the panel is not a click in the page: the focus and the page's selection stay.
  panel.addEventListener('mousedown', (event) => event.preventDefault());

  /** @type {Record<string, HTMLElement>} */
  const fields = {};
  /**
   * @param {string} name
   * @param {'ltr' | 'rtl'} direction
   * @param {string} [tag]
   */
  const field = (name, direction, tag = 'div') => {
    const element = document.createElement(tag);
    element.dataset.field = name;
    element.dir = direction;
    element.lang = direction === 'ltr' ? 'en' : 'fa';
    return fields[name] = element;
  };
  /**
   * @param {string} className
   * @param {(Node | string)[]} children
   */
  const group = (className, ...children) => {
    const element = document.createElement('div');
    element.className = className;
    element.append(...children);
    return element;
  };

  const close = document.createElement('button');
  close.type = 'button';
  close.dataset.action = 'close';
  close.tabIndex = -1;   // the Tab key stays in the page
  close.textContent = '✕';
  close.setAttribute('aria-label', 'بستن');
  close.addEventListener('click', onClosed);

  const lookingUp = document.createElement('span');
  lookingUp.className = 'looking-up';
  lookingUp.dir = 'rtl';
  lookingUp.lang = 'fa';

  panel.append(
    group('top', 'Realtime Dictionary', close),
    field('pronunciation', 'ltr'),
    group('head', field('expression', 'ltr', 'span'), field('kind', 'rtl', 'span'), lookingUp),
    field('sentence', 'ltr'),
    field('meaning', 'rtl'),
    field('equivalents', 'rtl'),
    field('in-this-sentence', 'rtl'),
    field('notice', 'rtl'),
    group('foot', field('saved', 'rtl')),
  );
  fields.notice.addEventListener('click', () => {
    if (fields.notice.dataset.action === 'retry') onRetry();
  });

  // What the reader sees while waiting.
  fields.expression.textContent = word;
  fields.expression.classList.add('pointed');
  lookingUp.textContent = LOOKING_UP_LINE;
  fields.sentence.textContent = sentence;

  root.append(panel);
  document.documentElement.append(host);

  /** The text received so far under each label. @type {Record<string, string>} */
  let received = {};

  /** Takes away the pointed word and the waiting line, once anything else has to show. */
  const stopWaiting = () => {
    if (!fields.expression.classList.contains('pointed')) return;
    fields.expression.classList.remove('pointed');
    fields.expression.textContent = '';
    lookingUp.textContent = '';
  };

  return {
    host,
    /**
     * Adds text that arrived under a label to what is already shown.
     *
     * @param {string} label
     * @param {string} text
     * @param {string} [shown]  For KIND: the kind in the Explanation Language.
     */
    addLine(label, text, shown) {
      const name = FIELD_OF_LABEL[/** @type {keyof typeof FIELD_OF_LABEL} */ (label)];
      if (!name) return;
      stopWaiting();
      received[label] = (received[label] ?? '') + (label === 'KIND' ? shown ?? text : text);
      // A kind that came without its Persian reads left-to-right, like the English it is.
      if (label === 'KIND') fields[name].dir = PERSIAN_LETTER.test(received[label]) ? 'rtl' : 'ltr';
      if (label === 'EXPRESSION') {
        // The line reads "as in the sentence — dictionary form"; the panel shows the dictionary form.
        fields[name].textContent = received[label].split(' — ').at(-1) ?? '';
      } else if (fields[name].dir === 'rtl') {
        showPersian(fields[name], received[label]);
      } else {
        fields[name].textContent = received[label];
      }
    },
    /**
     * Lights up the Expression's words in the reader's sentence.
     *
     * @param {[number, number][]} spans  Where the words are, as [start, length], in order.
     */
    markSentence(spans) {
      /** @type {(Node | string)[]} */
      const pieces = [];
      let from = 0;
      for (const [start, length] of spans) {
        if (start < from || start + length > sentence.length) continue;
        const mark = document.createElement('mark');
        mark.textContent = sentence.slice(start, start + length);
        pieces.push(sentence.slice(from, start), mark);
        from = start + length;
      }
      fields.sentence.replaceChildren(...pieces, sentence.slice(from));
    },
    /** Empties the answer for one that starts again from its first line. The sentence stays. */
    startOver() {
      received = {};
      for (const [name, element] of Object.entries(fields)) {
        if (name !== 'sentence') element.textContent = '';
      }
      fields.sentence.textContent = sentence;
    },
    /** Shows the quiet line that tells the reader the Lookup is in the Notebook. */
    showSaved() {
      fields.saved.textContent = SAVED_LINE;
    },
    /**
     * Shows one line in place of an Explanation. "Couldn't explain this" can be clicked
     * to try again.
     *
     * @param {string} kind
     */
    showNotice(kind) {
      stopWaiting();
      for (const element of Object.values(fields)) element.textContent = '';
      const known = kind in NOTICE_LINES ? kind : 'failed';
      fields.notice.textContent = NOTICE_LINES[known];
      if (known === 'failed') fields.notice.dataset.action = 'retry';
      else delete fields.notice.dataset.action;
    },
    close() {
      host.remove();
    },
  };
}

/**
 * Puts a Persian line into an element, with each run of English inside it kept
 * left-to-right as one piece.
 *
 * @param {HTMLElement} element
 * @param {string} text
 */
function showPersian(element, text) {
  /** @type {(Node | string)[]} */
  const pieces = [];
  let from = 0;
  for (const run of text.matchAll(LATIN_RUN)) {
    const english = document.createElement('bdi');
    english.dir = 'ltr';
    english.lang = 'en';
    english.textContent = run[0];
    pieces.push(text.slice(from, run.index), english);
    from = run.index + run[0].length;
  }
  element.replaceChildren(...pieces, text.slice(from));
}
