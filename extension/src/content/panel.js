// @ts-check
// The panel, beside the paragraph being read and not over it (panel-position.js finds its
// place). For a Lookup it explains the Expression and nothing else: the reader's sentence
// stays in the page, where the Expression is lit up, and is not repeated or put into
// Persian here (that is a Translation, asked for by selecting text). For a Translation it
// shows the Persian of the selected text as it arrives, and nothing else: it is always
// Persian, right-to-left, with its paragraphs, whatever language the panel's own words
// are in. Under the meaning of a Lookup a link brings More:
// one Example (with its Persian version, in a Persian answer), and Details when there are
// any. In its bottom line a link asks for another meaning when this one is not it. It
// speaks the Explanation Language: in English it has English words and reads
// left-to-right throughout. Its text is drawn at the reader's text size. The reader can
// drag it anywhere in the window, and later panels open where it was left. It lives in its
// own isolated container, so the page's styles can't change it and it can't change the
// page. It never takes the keyboard focus.

const PANEL_ID = 'realtime-dictionary-panel';

/**
 * Where the panel is in the window: how far from the side edge it is nearer to, and how
 * far from the top. Kept by the nearer edge, so a panel left by the right edge is by the
 * right edge in a window of any width.
 * @typedef {{ side: 'left' | 'right', inset: number, top: number }} PanelPosition
 */

/** How far the mouse moves with its button down before that is a drag, not a click. */
const DRAG_STARTS_AFTER_PX = 4;

/** The Persian font, under a name no page uses. The file comes with the extension. */
const PERSIAN_FONT = 'Realtime Dictionary Vazirmatn';
const PERSIAN_FONT_FILE = 'fonts/Vazirmatn-Variable.woff2';

/** Which part of the panel each labelled line of an Explanation, and of More, fills. */
const FIELD_OF_LABEL = /** @type {const} */ ({
  PRONUNCIATION: 'pronunciation',
  EXPRESSION: 'expression',
  KIND: 'kind',
  MEANING: 'meaning',
  EQUIVALENTS: 'equivalents',
  EXAMPLE: 'example',
  TRANSLATION: 'example-in-persian',   // the label is the model's; a Translation is another thing
  DIFFERENCE: 'difference',
  DETAIL: 'detail',
  'WATCH OUT': 'watch-out',
});

/** The labels of More: the Example, its Persian version, and the Details. */
const MORE_LABELS = /** @type {const} */ (['EXAMPLE', 'TRANSLATION', 'DIFFERENCE', 'DETAIL', 'WATCH OUT']);

/**
 * The language of the answers, and of the panel's and the page notice's own words with them.
 * @typedef {'Persian' | 'English'} ExplanationLanguage
 */

/** @typedef {'small' | 'medium' | 'large'} TextSize */

/** Which way a part of the panel reads: right-to-left in Persian, left-to-right in English. @typedef {'rtl' | 'ltr'} Direction */

/**
 * The panel's own words, in the Explanation Language: the panel speaks the language of
 * the answer it shows.
 * @typedef {{
 *   more: string, findingExample: string, noExample: string,
 *   notThisMeaning: string, findingAnotherMeaning: string, noOtherMeaningCame: string,
 *   notices: Record<string, string>, lookingUp: string, notEnglish: string, saved: string, turnOffSite: string, turnOffProgram: string,
 *   translating: string, translationFailed: string, close: string,
 * }} PanelWords
 */

/** @type {Record<ExplanationLanguage, PanelWords>} */
const PANEL_WORDS = {
  Persian: {
    // The link under the meaning, and the line shown in its place until the Example arrives.
    more: 'مثال و توضیح بیشتر',
    findingExample: 'در حال یافتن مثال…',
    // The one line shown when the link brought nothing, where it differs from the notice of a Lookup.
    noExample: 'نشد مثال بیاورم. دوباره امتحان کنید.',
    // The link in the bottom line, the line shown under it until the other meaning
    // arrives, and the one line shown when it brought nothing.
    notThisMeaning: 'این معنی نیست؟',
    findingAnotherMeaning: 'در حال یافتن معنی دیگر…',
    noOtherMeaningCame: 'نشد معنی دیگری پیدا کنم. دوباره امتحان کنید.',
    // The one line shown when no Explanation or Translation came, by the kind of notice.
    notices: {
      'app-not-running': 'برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.',
      'key-missing': 'کلید Anthropic وارد نشده است. آن را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.',
      'key-rejected': 'Anthropic کلید واردشده را قبول نکرد. کلید درست را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.',
      failed: 'نشد این را توضیح بدهم. برای امتحان دوباره کلیک کنید.',
      paused: 'دیکشنری موقتاً خاموش است. آن را در برنامه‌ی دیکشنری دوباره روشن کنید.',
      // The amount is the app's own (ModelAccess.StopAtUsd); a tray test checks it, here and in English.
      'month-limit': 'جست‌وجو تا اول ماه بعد متوقف است (سقف ۲۰ دلار در ماه).',
      'spend-limit': 'جست‌وجو تا اول ماه بعد متوقف است.',
      // Like "Couldn't explain this", a click on it tries again.
      offline: 'به اینترنت وصل نیست. کمی بعد دوباره امتحان کنید.',
      // Only a Translation gets it; nothing was asked of the model.
      'too-long': 'این متن برای یک‌بار ترجمه بلند است. بخش کوتاه‌تری را انتخاب کنید.',
      // Only in a Windows reading app, with nothing asked of the model: the copy of the text
      // selected brought no text (a locked PDF, a scanned page), and a box the reader dragged held none.
      'cant-be-copied': 'این متن کپی نمی‌شود. کلید Ctrl را نگه دارید و دور آن کادری بکشید.',
      'no-text-in-box': 'در این کادر متنی پیدا نشد.',
    },
    // Shown beside the pointed word until the first line of the answer arrives.
    lookingUp: 'در حال یافتن معنی…',
    // Shown until the first words of a Translation arrive.
    translating: 'در حال ترجمه…',
    // A Translation's line in place of "Couldn't explain this"; a click on it tries again.
    translationFailed: 'نشد این را ترجمه کنم. برای امتحان دوباره کلیک کنید.',
    // The one line shown, with no model call, when the browser is sure the text isn't English.
    notEnglish: 'این متن انگلیسی نیست.',
    // The quiet line under an Explanation that was saved.
    saved: 'در دفترچه ذخیره شد',
    // The link at the end of the bottom line, there from the moment the panel opens.
    turnOffSite: 'در این سایت خاموش شود',
    turnOffProgram: 'در این برنامه خاموش شود',
    close: 'بستن',
  },
  English: {
    more: 'Example and more',
    findingExample: 'Finding an example…',
    noExample: "Couldn't find an example. Try again.",
    notThisMeaning: 'Not this meaning?',
    findingAnotherMeaning: 'Finding another meaning…',
    noOtherMeaningCame: "Couldn't find another meaning. Try again.",
    notices: {
      'app-not-running': "The dictionary app isn't running. Open it from the Start menu.",
      'key-missing': "The Anthropic API key isn't entered. Enter it in the dictionary app's main window.",
      'key-rejected': "Anthropic didn't accept the key. Enter the right key in the dictionary app's main window.",
      failed: "Couldn't explain this, click to try again.",
      paused: 'The dictionary is paused. Turn it back on in the dictionary app.',
      'month-limit': 'Lookups are stopped until next month (the $20 a month limit).',
      'spend-limit': 'Lookups are stopped until next month.',
      offline: 'Not connected to the internet. Try again in a moment.',
      'too-long': 'This text is too long to translate at once. Select a shorter part.',
      'cant-be-copied': "This text can't be copied. Hold Ctrl and drag a box around it.",
      'no-text-in-box': 'No text found in this box.',
    },
    lookingUp: 'Looking up…',
    translating: 'Translating…',
    translationFailed: "Couldn't translate this, click to try again.",
    notEnglish: "This text isn't English.",
    saved: 'Saved to Notebook',
    turnOffSite: 'Turn off on this site',
    turnOffProgram: 'Turn off in this program',
    close: 'Close',
  },
};

/** How much larger or smaller than the medium size each text size draws the panel. */
const TEXT_SCALE = /** @type {Record<TextSize, number>} */ ({ small: 0.9, medium: 1, large: 1.15 });

const PERSIAN_LETTER = /\p{Script=Arabic}/u;

/**
 * A run of English inside a Persian line: words in Latin letters, with the spaces between
 * them. A line end ends it: a Translation's lines are its paragraphs.
 */
const LATIN_RUN = /\p{Script=Latin}[\p{Script=Latin}\p{N}'’-]*(?:[^\S\n]+[\p{Script=Latin}\p{N}][\p{Script=Latin}\p{N}'’-]*)*/gu;

const PANEL_STYLES = `
  .panel {
    --bg: #ffffff; --fg: #1c1c1c; --border: #e2ded4; --muted: #6f6b63;
    --lit: ${HIGHLIGHT_COLOURS.light}; --chip-bg: #edf2fc; --chip-fg: #2c4d8f;
    --shadow: 0 10px 30px rgba(0, 0, 0, .13), 0 2px 6px rgba(0, 0, 0, .07);
    --persian: "${PERSIAN_FONT}", Tahoma, sans-serif;
    --english: "Segoe UI", system-ui, sans-serif;
    /* The text size: every size below, and the panel's width with them, is so many times the medium one. */
    --text-scale: 1;
    color-scheme: light;

    box-sizing: border-box; width: calc(350px * var(--text-scale)); max-height: calc(100vh - 32px);
    overflow: auto;
    padding: 12px 18px 14px; background: var(--bg); color: var(--fg);
    border: 1px solid var(--border); border-radius: 12px; box-shadow: var(--shadow);
    font: calc(14.5px * var(--text-scale))/1.55 var(--english);
    direction: ltr; text-align: left; cursor: default;
  }
  .panel[data-look="dark"] {
    --bg: #25272b; --fg: #eeeae2; --border: #3a3d43; --muted: #a29e95;
    --lit: ${HIGHLIGHT_COLOURS.dark}; --chip-bg: #2e3850; --chip-fg: #c1d3ff;
    --shadow: 0 10px 30px rgba(0, 0, 0, .5), 0 2px 6px rgba(0, 0, 0, .3);
    color-scheme: dark;
  }
  [data-field]:empty, .waiting-line:empty, [hidden] { display: none; }
  [dir="ltr"] { direction: ltr; text-align: left; }
  [dir="rtl"] { direction: rtl; text-align: right; font-family: var(--persian); }
  bdi[dir="ltr"] { font-family: var(--english); }
  .panel[data-size="small"] { --text-scale: ${TEXT_SCALE.small}; }
  .panel[data-size="large"] { --text-scale: ${TEXT_SCALE.large}; }

  .top {
    display: flex; justify-content: space-between; align-items: center; margin-bottom: 8px;
    cursor: move;
    color: var(--muted); font-size: calc(11.5px * var(--text-scale)); letter-spacing: .08em; text-transform: uppercase;
  }
  .panel.dragged, .panel.dragged * { cursor: move; }
  [data-action="close"] {
    margin: 0; padding: 2px 6px; border: 0; border-radius: 4px; background: none;
    color: var(--muted); font: inherit; font-size: calc(14px * var(--text-scale)); line-height: 1.3; letter-spacing: 0; cursor: pointer;
  }
  [data-action="close"]:hover { background: var(--chip-bg); }

  [data-field="pronunciation"] { color: var(--muted); font-size: calc(13.5px * var(--text-scale)); }
  .head { display: flex; flex-wrap: wrap; align-items: baseline; gap: 8px; margin-bottom: 10px; }
  .head:not(:has(:not(:empty))) { display: none; }
  [data-field="expression"] { font-size: calc(21px * var(--text-scale)); font-weight: 650; line-height: 1.3; }
  [data-field="expression"].pointed { opacity: .7; }
  [data-field="kind"] {
    padding: 1px 8px; border-radius: 99px; background: var(--chip-bg); color: var(--chip-fg);
    font-size: calc(12px * var(--text-scale)); white-space: nowrap;
  }
  .waiting-line { color: var(--muted); font-size: calc(12.5px * var(--text-scale)); animation: pulse 1s infinite alternate; }
  @keyframes pulse { from { opacity: .45; } to { opacity: 1; } }

  [data-field="meaning"], [data-field="equivalents"], [data-field="notice"], [data-field="translation"] {
    margin: 0 0 7px; font-size: calc(15.5px * var(--text-scale)); line-height: 1.9;
  }
  /* A Translation keeps the line ends of its paragraphs. */
  [data-field="translation"] { white-space: pre-line; }
  /* In Persian, the line that waits for a Translation stands where the Persian will start. */
  .panel[data-shows="translation"]:lang(fa) .head { direction: rtl; }
  /* English reads closer than Persian, which needs the room for its dots and marks. */
  [data-field="meaning"]:lang(en), [data-field="notice"]:lang(en) { line-height: 1.6; }
  [data-field="equivalents"] { font-weight: 600; }
  [data-field="notice"] { margin: 0; }
  [data-field="notice"][data-action="retry"] { cursor: pointer; }
  [data-field="notice"][data-action="retry"]:hover { text-decoration: underline; }

  .link {
    margin: 0; padding: 0; border: 0; background: none;
    color: var(--chip-fg); font: inherit; font-family: var(--persian); cursor: pointer;
  }
  .link:lang(en) {
    font-family: var(--english);
  }
  .link:hover { text-decoration: underline; }
  /* Quieter than the links about the answer: it is about the site, and seldom wanted. */
  [data-action="turn-off-site"], [data-action="turn-off-program"] { color: var(--muted); }
  [data-action="more"] { display: block; width: 100%; font-size: calc(13.5px * var(--text-scale)); line-height: 1.9; }
  [data-action="more"][hidden] { display: none; }
  [data-field="more-status"] { color: var(--muted); font-size: calc(13.5px * var(--text-scale)); line-height: 1.9; }
  .waiting { animation: pulse 1s infinite alternate; }
  .more { margin: 3px 0 7px; padding-top: 8px; border-top: 1px solid var(--border); }
  .more:not(:has(:not(:empty))) { display: none; }
  [data-field="example"] { font-size: calc(15px * var(--text-scale)); line-height: 1.6; }
  [data-field="example"] mark { background: var(--lit); color: var(--fg); border-radius: 2px; }
  [data-field="example-in-persian"] { margin-top: 2px; color: var(--muted); font-size: calc(14.5px * var(--text-scale)); line-height: 1.9; }
  [data-field="difference"], [data-field="detail"], [data-field="watch-out"] {
    margin-top: 6px; font-size: calc(14.5px * var(--text-scale)); line-height: 1.9;
  }
  [data-field="detail"], [data-field="watch-out"]:lang(en) { line-height: 1.6; }
  [data-field="difference"]::before, [data-field="watch-out"]::before { color: var(--muted); font-size: calc(12.5px * var(--text-scale)); }
  [data-field="difference"]::before { content: "تفاوت: "; }
  [data-field="watch-out"]::before { content: "دقت کنید: "; }
  [data-field="watch-out"]:lang(en)::before { content: "Watch out: "; }

  .foot {
    margin-top: 6px; padding-top: 7px; border-top: 1px solid var(--border);
    color: var(--muted); font-size: calc(12.5px * var(--text-scale));
  }
  .foot:not(:has([data-field]:not(:empty), button:not([hidden]))) { display: none; }
  .bottom-line { display: flex; justify-content: space-between; align-items: baseline; gap: 12px; direction: rtl; }
  .panel:lang(en) .bottom-line { direction: ltr; }
  /* The saved line at the start, the links one under the other at the end. */
  .links { display: flex; flex-direction: column; align-items: flex-end; margin-inline-start: auto; }
  [data-field="saved"]::before { content: "✓ "; }
  [data-field="another-meaning-status"] { line-height: 1.9; }

  @media (prefers-reduced-motion: reduce) {
    .waiting-line, .waiting { animation: none; }
  }
`;

/** The loading of the Persian font, started when the first panel opens. @type {Promise<void> | null} */
let persianFont = null;

/**
 * Gives the page's fonts the Persian font from the extension's own files. A font named
 * inside the panel's isolated styles is not loaded by the browser, so it is added here,
 * read as bytes: a page that allows no fonts from outside still gets it. Until it is
 * there, and if it can't be read, Persian shows in Tahoma. The tray app's panel window,
 * which runs this script outside the extension, serves the same file beside its page.
 */
function loadPersianFont() {
  persianFont ??= (async () => {
    const inExtension = typeof chrome !== 'undefined' && typeof chrome.runtime?.getURL === 'function';
    const file = await fetch(inExtension ? chrome.runtime.getURL(PERSIAN_FONT_FILE) : PERSIAN_FONT_FILE);
    if (!file.ok) throw new Error('The font file is missing.');
    const font = new FontFace(PERSIAN_FONT, await file.arrayBuffer(), { weight: '100 900' });
    document.fonts.add(await font.load());
  })().catch(() => {
    persianFont = null;   // tried again with the next panel
  });
}

/**
 * Opens the panel, replacing one that is already open. Until the answer arrives it shows
 * the pointed word, or for a Translation only a line that says it is coming.
 *
 * @param {object} opened  What the panel opens for: a Lookup, or a Translation.
 * @param {string} [opened.word]      The pointed word; none for a Translation.
 * @param {boolean} [opened.translation]  Whether the panel shows a Translation of selected text, not a Lookup.
 * @param {Look} opened.look          The look of the page around the word.
 * @param {PanelPosition | null} opened.position  Where the reader left the last panel; null when it finds its own place.
 * @param {() => ClickedPlace} opened.whereClicked  Where the word, its sentence and its paragraph are now: the panel's own place keeps clear of them.
 * @param {ExplanationLanguage} opened.language  The language the panel speaks until the answer says which it is in.
 * @param {TextSize} opened.textSize
 * @param {() => void} opened.onClosed  Called when the reader clicks the ✕; the caller then closes the panel.
 * @param {() => void} opened.onRetry   Called when the reader clicks "couldn't explain this" or "couldn't translate this".
 * @param {(position: PanelPosition) => void} opened.onMoved  Called when the reader has dragged the panel, with where it was left.
 * @param {() => void} opened.onTurnOff  Called when the reader clicks "Turn off on this site" (or "in this program"); the caller then closes the panel.
 * @param {'site' | 'program'} [opened.turnOffIn]  What the panel offers to turn off: the site, on a web page, or
 *   the program, in a Windows reading app.
 * @param {() => void} [opened.onDragStarts]  For a panel that fills a window of its own (the Windows reading
 *   apps'): called when the reader presses on it where it is no button, and the window's owner drags the window.
 *   The panel itself then never moves in the page.
 */
function openPanel({
  word = '', translation = false, look, position, whereClicked, language, textSize, onClosed, onRetry, onMoved, onTurnOff, turnOffIn = 'site',
  onDragStarts,
}) {
  document.getElementById(PANEL_ID)?.remove();
  loadPersianFont();

  const host = document.createElement('div');
  host.id = PANEL_ID;
  // Set on the element itself and marked important, so no rule of the page can move or hide it.
  host.style.cssText = 'all: initial !important; position: fixed !important;'
    + ' z-index: 2147483647 !important; display: block !important;';
  const root = host.attachShadow({ mode: 'open' });
  const styles = new CSSStyleSheet();
  styles.replaceSync(PANEL_STYLES);
  root.adoptedStyleSheets = [styles];

  const panel = document.createElement('div');
  panel.className = 'panel';
  panel.dataset.look = look;
  panel.dataset.size = textSize;
  panel.dataset.shows = translation ? 'translation' : 'lookup';
  // A click in the panel is not a click in the page: the focus and the page's selection stay.
  panel.addEventListener('mousedown', (event) => event.preventDefault());

  /** @type {Record<string, HTMLElement>} */
  const fields = {};
  /** Which way each part of the panel reads in a Persian answer. In an English one, all read left-to-right. @type {Record<string, Direction>} */
  const persianDirection = {};
  /**
   * @param {string} name
   * @param {Direction} direction  In a Persian answer.
   * @param {string} [tag]
   */
  const field = (name, direction, tag = 'div') => {
    const element = document.createElement(tag);
    element.dataset.field = name;
    persianDirection[name] = direction;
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
  close.addEventListener('click', onClosed);

  const waitingLine = document.createElement('span');
  waitingLine.className = 'waiting-line';

  /**
   * Calls what a click asks for when the reader's own hand clicked: the panel is in reach of
   * the page's scripts, which could click it too (see main.js).
   *
   * @param {HTMLElement} element
   * @param {() => void} then
   */
  const onReadersClick = (element, then) => element.addEventListener('click', (event) => {
    if (event.isTrusted) then();
  });

  /**
   * A link of the panel, hidden until what it asks for may be asked: More and «این معنی نیست؟»
   * once the Lookup is saved, as they ask by its id; «در این سایت خاموش شود» (or «در این برنامه خاموش شود»)
   * once the answer ends.
   *
   * @param {string} action
   */
  const link = (action) => {
    const element = document.createElement('button');
    element.type = 'button';
    element.className = 'link';
    element.dataset.action = action;
    element.tabIndex = -1;
    element.hidden = true;
    return element;
  };
  const moreLink = link('more');
  const notThisMeaningLink = link('not-this-meaning');
  // Not while the answer is on its way: a Lookup asked for before the site was turned off
  // would still be saved. Once shown, it stays.
  const offersProgram = turnOffIn === 'program';
  const turnOffLink = link(offersProgram ? 'turn-off-program' : 'turn-off-site');
  onReadersClick(turnOffLink, onTurnOff);
  const offerTurnOff = () => { turnOffLink.hidden = false; };

  panel.append(
    group('top', 'Realtime Dictionary', close),
    field('pronunciation', 'ltr'),
    group('head', field('expression', 'ltr', 'span'), field('kind', 'rtl', 'span'), waitingLine),
    field('translation', 'rtl'),
    field('meaning', 'rtl'),
    field('equivalents', 'rtl'),
    group('more',
      field('example', 'ltr'),
      field('example-in-persian', 'rtl'),
      field('difference', 'rtl'),
      field('detail', 'ltr'),
      field('watch-out', 'rtl')),
    field('more-status', 'rtl'),
    moreLink,
    field('notice', 'rtl'),
    group('foot',
      group('bottom-line', field('saved', 'rtl', 'span'), group('links', notThisMeaningLink, turnOffLink)),
      field('another-meaning-status', 'rtl')),
  );
  onReadersClick(fields.notice, () => {
    if (fields.notice.dataset.action === 'retry') onRetry();
  });

  /** The panel's own words, in the language it speaks now. */
  let words = PANEL_WORDS[language];

  /** Which of the panel's words make the line shown until the answer arrives. */
  const waitingWords = translation ? 'translating' : 'lookingUp';

  /**
   * Speaks a language: the panel's own words are in it, and every part of the panel reads
   * the way an answer in it does. An English answer reads left-to-right throughout; a
   * Translation is Persian in either.
   *
   * @param {ExplanationLanguage} spoken
   */
  const speak = (spoken) => {
    words = PANEL_WORDS[spoken];
    const inEnglish = spoken === 'English';
    panel.lang = inEnglish ? 'en' : 'fa';
    for (const [name, element] of Object.entries(fields)) {
      readsAs(element, inEnglish && name !== 'translation' ? 'ltr' : persianDirection[name]);
    }
    for (const element of [waitingLine, moreLink, notThisMeaningLink, turnOffLink]) readsAs(element, inEnglish ? 'ltr' : 'rtl');
    close.setAttribute('aria-label', words.close);
    moreLink.textContent = words.more;
    notThisMeaningLink.textContent = words.notThisMeaning;
    turnOffLink.textContent = offersProgram ? words.turnOffProgram : words.turnOffSite;
    if (waitingLine.textContent) waitingLine.textContent = words[waitingWords];
  };
  speak(language);

  /** What a click on the link does. @type {() => void} */
  let askForMore = () => {};
  onReadersClick(moreLink, () => {
    moreLink.hidden = true;
    showStatus('more-status', words.findingExample, { waiting: true });
    askForMore();
  });

  /** What a click on the link in the bottom line does. @type {() => void} */
  let askForAnotherMeaning = () => {};
  onReadersClick(notThisMeaningLink, () => {
    notThisMeaningLink.hidden = true;
    // No Example is asked for while the answer may be on its way out: its link goes, and what it last said.
    moreLink.hidden = true;
    showStatus('more-status', '');
    showStatus('another-meaning-status', words.findingAnotherMeaning, { waiting: true });
    askForAnotherMeaning();
  });

  // What the reader sees while waiting: the pointed word, if any, and the waiting line.
  fields.expression.textContent = word;
  fields.expression.classList.add('pointed');
  waitingLine.textContent = words[waitingWords];

  root.append(panel);
  document.documentElement.append(host);

  /**
   * The panel's own place, by where the clicked word and its sentence are now, measured
   * with the panel's width as drawn. A card by the sentence grows no taller than the room
   * beside it; past that, it scrolls.
   */
  const ownPlace = () => {
    const place = placePanel(host.getBoundingClientRect().width, whereClicked(), drawnWindow());
    panel.style.maxHeight = 'room' in place ? `${place.room}px` : '';
    return place;
  };

  /**
   * Where the panel is wanted: where the reader left the last one, or its own place. What
   * is drawn may differ, to keep the panel whole inside the window.
   * @type {PanelPosition | CardPlace}
   */
  let wanted = position ?? ownPlace();

  /** Whether the panel keeps to its own place: it was left nowhere, and is not dragged yet. */
  let keepsToOwnPlace = position === null;

  /**
   * Draws the panel where it is wanted, moved as little as it takes to keep all of it
   * inside the window. In a window too small for it, its top and its right end (where
   * the close button is) are the parts that stay in sight.
   */
  const keepInWindow = () => {
    const { left, top } = drawnAt(wanted, host.getBoundingClientRect(), drawnWindow());
    host.style.setProperty('left', `${left}px`, 'important');
    host.style.setProperty('top', `${top}px`, 'important');
  };
  keepInWindow();
  // The panel grows as the answer arrives.
  const whenPanelGrows = new ResizeObserver(keepInWindow);
  whenPanelGrows.observe(host);

  // The page scrolls, or the window changes its size: a panel that keeps to its own place
  // finds it again, so a card follows its sentence; any panel stays whole inside the window.
  // Once each time the page is drawn, however many scrolls came before it.
  let lookingAgain = false;
  const lookAgain = () => {
    if (lookingAgain) return;
    lookingAgain = true;
    requestAnimationFrame(() => {
      lookingAgain = false;
      if (keepsToOwnPlace) wanted = ownPlace();
      keepInWindow();
    });
  };
  window.addEventListener('resize', lookAgain);
  // Also a part of the page that scrolls on its own: its scroll is heard on the way down.
  document.addEventListener('scroll', lookAgain, { capture: true, passive: true });

  // The reader drags the panel by any part of it that is not a button. A press on the
  // panel's own scrollbar never becomes a drag: the browser keeps the moves that follow
  // it, and scrolls the panel.
  // The mouse is the panel's until its button is let go: its moves come here, wherever
  // in the window it is, and not to what is under it in the page.
  panel.addEventListener('pointerdown', (press) => {
    if (press.button !== 0 || !(press.target instanceof Element) || press.target.closest('button, [data-action]')) return;
    if (onDragStarts) {
      // The window the panel fills is what moves, and its owner moves it: unless the press
      // is on the panel's scrollbar or its edge, outside what it shows.
      const box = panel.getBoundingClientRect();
      const [x, y] = [press.clientX - box.left, press.clientY - box.top];
      const inside = x >= panel.clientLeft && x < panel.clientLeft + panel.clientWidth
        && y >= panel.clientTop && y < panel.clientTop + panel.clientHeight;
      if (inside) onDragStarts();
      return;
    }
    const from = host.getBoundingClientRect();
    const drag = new AbortController();
    let moved = false;
    panel.setPointerCapture(press.pointerId);

    panel.addEventListener('pointermove', (move) => {
      if (move.pointerId !== press.pointerId) return;
      const dx = move.clientX - press.clientX;
      const dy = move.clientY - press.clientY;
      if (!moved && Math.hypot(dx, dy) < DRAG_STARTS_AFTER_PX) return;
      moved = true;
      keepsToOwnPlace = false;
      panel.classList.add('dragged');
      // A card dragged away from the sentence may be as tall as any panel.
      panel.style.removeProperty('max-height');
      // Where the mouse has taken it so far, counted from the left edge until it is let go.
      wanted = { side: 'left', inset: from.left + dx, top: from.top + dy };
      keepInWindow();
    }, { signal: drag.signal });

    const letGo = () => {
      drag.abort();
      panel.classList.remove('dragged');
      if (!moved) return;
      // Where it is drawn now is where it was left: inside the window, by its nearer side edge.
      const now = host.getBoundingClientRect();
      const fromLeft = Math.max(0, now.left);
      const fromRight = Math.max(0, drawnWindow().width - now.right);
      wanted = fromLeft <= fromRight
        ? { side: 'left', inset: fromLeft, top: now.top }
        : { side: 'right', inset: fromRight, top: now.top };
      onMoved(wanted);
    };
    // The button is let go, or the mouse is taken away from the panel some other way
    // (the reader switches to another window in the middle of a drag).
    for (const ending of ['pointerup', 'pointercancel', 'lostpointercapture']) {
      panel.addEventListener(ending, letGo, { signal: drag.signal });
    }
  });

  /** The text received so far under each label. @type {Record<string, string>} */
  let received = {};

  /** Takes away the pointed word and the waiting line, once anything else has to show. */
  const stopWaiting = () => {
    if (!fields.expression.classList.contains('pointed')) return;
    fields.expression.classList.remove('pointed');
    fields.expression.textContent = '';
    waitingLine.textContent = '';
  };

  /**
   * Shows the one line that goes with a link: the wait for what it asked for, or why
   * nothing came.
   *
   * @param {'more-status' | 'another-meaning-status'} name
   * @param {string} line
   * @param {{ waiting?: boolean }} [how]
   */
  const showStatus = (name, line, { waiting = false } = {}) => {
    fields[name].textContent = line;
    fields[name].classList.toggle('waiting', waiting);
  };

  /**
   * The line that says why a link brought nothing: the notice's own line, or the link's
   * line for a plain failure.
   *
   * @param {string} kind
   * @param {string} failedLine
   */
  const lineFor = (kind, failedLine) => kind in words.notices && kind !== 'failed' ? words.notices[kind] : failedLine;

  /**
   * Shows one line in place of an Explanation that won't come: the text can't be
   * explained. Unlike "Couldn't explain this", a click on it does nothing.
   *
   * @param {string} line  In the Explanation Language.
   */
  const showNoExplanation = (line) => {
    stopWaiting();
    emptyAll();
    showText(fields.notice, line);
    delete fields.notice.dataset.action;
    offerTurnOff();
  };

  /** Takes away what More has brought so far. */
  const emptyMore = () => {
    for (const label of MORE_LABELS) {
      delete received[label];
      fields[FIELD_OF_LABEL[label]].textContent = '';
    }
  };

  /** Whether More may be asked of the answer on show: it is saved. */
  let moreOffered = false;

  /** Shows the link «مثال و توضیح بیشتر» (Example and more) when More may be asked of the answer on show and is not here. */
  const showMoreLink = () => {
    moreLink.hidden = !moreOffered || MORE_LABELS.some((label) => received[label]);
  };

  /** Empties every part of the panel. */
  const emptyAll = () => {
    received = {};
    for (const element of Object.values(fields)) element.textContent = '';
    moreOffered = false;
    moreLink.hidden = true;
    notThisMeaningLink.hidden = true;
  };

  /**
   * The answer the reader asked another meaning for, while the new one is arriving in
   * its place: what each part of the panel held. Null while that answer is on show.
   * @type {{ received: Record<string, string>, kindDirection: Direction, moreOffered: boolean, parts: [HTMLElement, Node[]][] } | null}
   */
  let setAside = null;

  /**
   * The answer the reader asked another meaning for is the one on show after all: puts
   * it back if it was set aside, and its link for More.
   */
  const backToTheAnswerAskedAbout = () => {
    if (setAside) {
      received = setAside.received;
      readsAs(fields.kind, setAside.kindDirection);
      moreOffered = setAside.moreOffered;
      for (const [part, held] of setAside.parts) part.replaceChildren(...held);
      setAside = null;
    }
    showMoreLink();
  };

  return {
    host,
    /**
     * Speaks the language the answer says it is in. The page's copy of the settings, which
     * the panel opened with, can be a moment behind a change of the Explanation Language.
     *
     * @param {ExplanationLanguage} spoken
     */
    speak,
    /**
     * Adds text that arrived under a label to what is already shown.
     *
     * @param {string} label
     * @param {string} text
     * @param {object} [also]
     * @param {string} [also.shown]  For KIND: the kind in the Explanation Language.
     * @param {[number, number][]} [also.marks]  For EXAMPLE: where the Expression's words are in it, as [start, length].
     */
    addLine(label, text, { shown, marks = [] } = {}) {
      const name = FIELD_OF_LABEL[/** @type {keyof typeof FIELD_OF_LABEL} */ (label)];
      if (!name) return;
      stopWaiting();
      if (MORE_LABELS.some((more) => more === label)) {
        // More is here, asked for just now or saved with a Lookup that is repeated: nothing is left to ask for.
        showStatus('more-status', '');
        moreLink.hidden = true;
      }
      received[label] = (received[label] ?? '') + (label === 'KIND' ? shown ?? text : text);
      // A kind that came without its Persian reads left-to-right, like the English it is.
      if (label === 'KIND') readsAs(fields[name], PERSIAN_LETTER.test(received[label]) ? 'rtl' : 'ltr');
      if (label === 'EXPRESSION') {
        // The line reads "as in the sentence — dictionary form"; the panel shows the dictionary form.
        fields[name].textContent = received[label].split(' — ').at(-1) ?? '';
      } else if (label === 'EXAMPLE') {
        showMarked(fields[name], received[label], marks);
      } else {
        showText(fields[name], received[label]);
      }
    },
    /**
     * Adds the next piece of a Translation to what is already shown.
     *
     * @param {string} piece
     */
    addTranslation(piece) {
      stopWaiting();
      received.translation = (received.translation ?? '') + piece;
      showText(fields.translation, received.translation);
    },
    /** Empties the answer for one that starts again from its first line. */
    startOver() {
      emptyAll();
    },
    /** Shows the quiet line that tells the reader the Lookup is in the Notebook. */
    showSaved() {
      fields.saved.textContent = words.saved;
    },
    /**
     * Shows one line in place of an Explanation or a Translation. "Couldn't explain this"
     * ("Couldn't translate this") and "Not connected to the internet" can be clicked to try again.
     *
     * @param {string} kind
     */
    showNotice(kind) {
      stopWaiting();
      emptyAll();
      const known = kind in words.notices ? kind : 'failed';
      fields.notice.textContent = known === 'failed' && translation ? words.translationFailed : words.notices[known];
      if (known === 'failed' || known === 'offline') fields.notice.dataset.action = 'retry';
      else delete fields.notice.dataset.action;
      offerTurnOff();
    },
    /** Puts the link «در این سایت خاموش شود» (Turn off on this site, or in this program) at the end of the bottom line: the answer has ended. */
    offerTurnOff,
    /**
     * Shows the model's one line saying why it does not explain this text: it isn't
     * English, or is no language at all.
     *
     * @param {string} line  The model's line, in the Explanation Language.
     */
    noExplanation(line) {
      showNoExplanation(line);
    },
    /** Says in one line that the text isn't English: the browser is sure of it, so the model wasn't asked. */
    notEnglish() {
      showNoExplanation(words.notEnglish);
    },
    /**
     * Puts the link «مثال و توضیح بیشتر» (Example and more) under the meaning. A Lookup that came with its
     * More already shows it, and gets no link.
     *
     * @param {() => void} onAsked  Called when the reader clicks the link.
     */
    offerMore(onAsked) {
      askForMore = onAsked;
      moreOffered = true;
      showMoreLink();
    },
    /** Empties More for one that starts again from its first line; the reader is waiting again. */
    moreStartsOver() {
      emptyMore();
      showStatus('more-status', words.findingExample, { waiting: true });
    },
    /** Takes away what has arrived of a More the reader no longer waits for. */
    dropMore() {
      emptyMore();
    },
    /**
     * Says in one line that no Example came, and puts the link back to try again. The
     * Explanation stays.
     *
     * @param {string} kind
     */
    moreFailed(kind) {
      emptyMore();
      showStatus('more-status', lineFor(kind, words.noExample));
      moreLink.hidden = false;
    },
    /**
     * Puts the link «این معنی نیست؟» (Not this meaning?) in the bottom line, beside the saved line.
     *
     * @param {() => void} onAsked  Called when the reader clicks the link.
     */
    offerAnotherMeaning(onAsked) {
      askForAnotherMeaning = onAsked;
      notThisMeaningLink.hidden = false;
    },
    /**
     * Empties the panel for the other meaning, whose first line is here. The answer that
     * was on show is kept aside until the new one is whole.
     */
    anotherMeaningStarts() {
      showStatus('another-meaning-status', '');
      setAside = {
        received,
        kindDirection: fields.kind.dir === 'rtl' ? 'rtl' : 'ltr',
        moreOffered,
        parts: Object.values(fields).map((part) => [part, [...part.childNodes]]),
      };
      emptyAll();
    },
    /** The other meaning is whole and is the answer on show now; the one it replaced is let go. */
    anotherMeaningIsWhole() {
      setAside = null;
    },
    /**
     * Says in one line that the sentence allows no other reading. The answer the reader
     * asked about is on show, and there is no link to ask again.
     *
     * @param {string} line  The model's line, in the Explanation Language.
     */
    noOtherMeaning(line) {
      backToTheAnswerAskedAbout();
      showStatus('another-meaning-status', '');
      showText(fields['another-meaning-status'], line);
    },
    /**
     * Says in one line that no other meaning came, and puts the link back to try again.
     * The answer the reader asked about is on show.
     *
     * @param {string} kind
     */
    anotherMeaningFailed(kind) {
      backToTheAnswerAskedAbout();
      showStatus('another-meaning-status', lineFor(kind, words.noOtherMeaningCame));
      notThisMeaningLink.hidden = false;
    },
    close() {
      window.removeEventListener('resize', lookAgain);
      document.removeEventListener('scroll', lookAgain, { capture: true });
      whenPanelGrows.disconnect();
      host.remove();
    },
  };
}

/**
 * The part of the window the page is drawn in, without the window's scrollbars. A page
 * without a doctype measures it on its body.
 */
function drawnWindow() {
  const drawn = document.scrollingElement ?? document.documentElement;
  return { width: drawn.clientWidth, height: drawn.clientHeight };
}

/**
 * Puts an English line into an element with some stretches of it lit up.
 *
 * @param {HTMLElement} element
 * @param {string} text
 * @param {[number, number][]} marks  The stretches as [start, length], in the order they stand.
 */
function showMarked(element, text, marks) {
  /** @type {(Node | string)[]} */
  const pieces = [];
  let from = 0;
  for (const [start, length] of marks) {
    if (start < from) continue;   // inside the stretch before it
    const mark = document.createElement('mark');
    mark.textContent = text.slice(start, start + length);
    pieces.push(text.slice(from, start), mark);
    from = start + length;
  }
  element.replaceChildren(...pieces, text.slice(from));
}

/**
 * Makes a part of the panel read one way: right-to-left in Persian, or left-to-right in English.
 *
 * @param {HTMLElement} element
 * @param {Direction} direction
 */
function readsAs(element, direction) {
  element.dir = direction;
  element.lang = direction === 'rtl' ? 'fa' : 'en';
}

/**
 * Puts a line into a part of the panel, as the way it reads asks: a Persian one with its
 * runs of English kept whole.
 *
 * @param {HTMLElement} element
 * @param {string} text
 */
function showText(element, text) {
  if (element.dir === 'rtl') showPersian(element, text);
  else element.textContent = text;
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
