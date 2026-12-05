// @ts-check
// The panel at the right edge of the window. It lives in its own isolated container,
// so the page's styles can't change it and it can't change the page.

const PANEL_ID = 'realtime-dictionary-panel';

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
  failed: 'نشد این را توضیح بدهم. دوباره امتحان کنید.',
});

/** The quiet line under an Explanation that was saved. */
const SAVED_LINE = 'در دفترچه ذخیره شد';

const PANEL_STYLES = `
  .panel {
    box-sizing: border-box; width: 340px; max-height: calc(100vh - 32px); overflow: auto;
    padding: 14px 16px 16px; background: #fff; color: #1b1b1b;
    border: 1px solid #d5d5d5; border-radius: 10px; box-shadow: 0 6px 24px rgba(0, 0, 0, .18);
    font: 15px/1.7 "Segoe UI", Tahoma, sans-serif;
  }
  [data-field]:empty { display: none; }
  [dir="ltr"] { direction: ltr; text-align: left; }
  [dir="rtl"] { direction: rtl; text-align: right; }
  [data-action="close"] {
    float: right; margin: -6px -8px 0 8px; padding: 2px 8px; border: 0; background: none;
    color: #666; font: inherit; cursor: pointer;
  }
  [data-field="pronunciation"] { color: #555; }
  [data-field="expression"] { display: inline; font-weight: 600; font-size: 17px; }
  [data-field="kind"] { display: inline; margin-left: 8px; color: #666; font-size: 13px; }
  [data-field="meaning"] { margin-top: 8px; }
  [data-field="equivalents"] { margin-top: 6px; font-weight: 600; }
  [data-field="in-this-sentence"] { margin-top: 8px; color: #333; }
  [data-field="notice"] { margin-top: 4px; }
  [data-field="saved"] { margin-top: 10px; color: #777; font-size: 12px; }
`;

/**
 * Opens the panel, empty, replacing one that is already open.
 *
 * @param {() => void} onClosed  Called when the reader closes the panel.
 */
function openPanel(onClosed) {
  document.getElementById(PANEL_ID)?.remove();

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

  const close = document.createElement('button');
  close.dataset.action = 'close';
  close.textContent = '✕';
  close.setAttribute('aria-label', 'بستن');
  // Keeps the keyboard focus in the page.
  close.addEventListener('mousedown', (event) => event.preventDefault());
  close.addEventListener('click', () => {
    host.remove();
    onClosed();
  });
  panel.append(close);

  /** @type {Record<string, HTMLElement>} */
  const fields = {};
  for (const [name, direction] of /** @type {const} */ ([
    ['pronunciation', 'ltr'], ['expression', 'ltr'], ['kind', 'ltr'],
    ['meaning', 'rtl'], ['equivalents', 'rtl'], ['in-this-sentence', 'rtl'], ['notice', 'rtl'], ['saved', 'rtl'],
  ])) {
    const field = document.createElement('div');
    field.dataset.field = name;
    field.dir = direction;
    if (direction === 'ltr') field.lang = 'en';
    fields[name] = field;
    panel.append(field);
  }
  root.append(panel);
  document.documentElement.append(host);

  /** The text received so far under each label. @type {Record<string, string>} */
  let received = {};

  return {
    host,
    /**
     * Adds text that arrived under a label to what is already shown.
     *
     * @param {string} label
     * @param {string} text
     */
    addLine(label, text) {
      const field = FIELD_OF_LABEL[/** @type {keyof typeof FIELD_OF_LABEL} */ (label)];
      if (!field) return;
      received[label] = (received[label] ?? '') + text;
      // EXPRESSION reads "as in the sentence — dictionary form"; the panel shows the dictionary form.
      fields[field].textContent = label === 'EXPRESSION'
        ? received[label].split(' — ').at(-1) ?? ''
        : received[label];
    },
    /** Empties the panel for an answer that starts again from its first line. */
    startOver() {
      received = {};
      for (const field of Object.values(fields)) field.textContent = '';
    },
    /** Shows the quiet line that tells the reader the Lookup is in the Notebook. */
    showSaved() {
      fields.saved.textContent = SAVED_LINE;
    },
    /**
     * Shows one line in place of an Explanation.
     *
     * @param {string} kind
     */
    showNotice(kind) {
      for (const field of Object.values(fields)) field.textContent = '';
      fields.notice.textContent = NOTICE_LINES[kind] ?? NOTICE_LINES.failed;
    },
    close() {
      host.remove();
    },
  };
}
