// @ts-check
// The panel of the Windows reading apps: the extension's own panel (panel.js, with its look,
// its wording in both languages and its font) in a window of the tray app's that never takes
// the focus from the reading app. The tray app's reading side reads the word off the screen
// and asks the Meaning Engine itself; it sends this page what to show, as messages, and this
// page sends back what the reader clicked, and how big its window should be.
//
// From the tray app:
//   { type: 'open', id, word, language, textSize, look, sinceClickMs }   a Lookup starts
//   { type: 'reply', id, event }                    an event of its Explain reply, as the local API streams it
//   { type: 'link-reply', id, what, event }         an event of the reply to More or Another meaning
//   { type: 'close' }                               the panel is closed
// To the tray app:
//   { type: 'size', id, width, height }             the panel's size as drawn, in CSS pixels
//   { type: 'close', id }                           the reader clicked ✕
//   { type: 'retry', id }                           the reader clicked "couldn't explain this"
//   { type: 'more' | 'another-meaning', id, lookupId }
//   { type: 'timing', id, lookupId, firstWordsMs, firstViewMs }

/** The answer's label for "this text can't be explained", as in main.js. */
const WINDOWS_NO_EXPLANATION = 'NO EXPLANATION';

/** The answer's label for "the sentence allows no other reading", as in main.js. */
const WINDOWS_NO_OTHER_READING = 'NO OTHER READING';

/**
 * What the window adds to the extension's panel: it fills the window, which is as big as
 * the panel, so the panel's own frame, rounded corners and shadow go; the window has its own.
 * A reading app is no site, so the panel never offers to turn one off (panel.js offers it
 * after every answer and notice).
 */
const WINDOW_PANEL_STYLES = `
  .panel { max-height: 100vh; border-radius: 0; box-shadow: none; }
  [data-action="turn-off-site"] { display: none !important; }
`;

/**
 * The Lookup on show: its panel, its id from the tray app, and what its links asked.
 * @type {{ id: number, panel: ReturnType<typeof openPanel>, asked: Record<'more' | 'another-meaning', boolean>,
 *          openedAt: number, sinceClickMs: number } | null}
 */
let windowsCurrent = null;

/** @param {object} message */
function toTrayApp(message) {
  // @ts-ignore: the web view's own channel to the window that holds it.
  window.chrome.webview.postMessage(message);
}

// @ts-ignore: the web view's own channel to the window that holds it.
window.chrome.webview.addEventListener('message', (/** @type {MessageEvent} */ { data }) => {
  if (!data || typeof data !== 'object') return;
  const shown = windowsCurrent;
  if (data.type === 'open') openLookup(data);
  else if (data.type === 'close') closeLookup();
  // What is sent about a Lookup no longer on show is not shown.
  else if (!shown || shown.id !== data.id) return;
  else if (data.type === 'reply') showReplyEvent(shown, data.event);
  else if (data.type === 'link-reply') showLinkEvent(shown, data.what, data.event);
  reportSize();
});

/**
 * Opens the panel for a Lookup, as the extension's content script does: the pointed word
 * until the answer comes.
 *
 * @param {{ id: number, word: string, language: ExplanationLanguage, textSize: TextSize, look: Look, sinceClickMs: number }} opened
 */
function openLookup({ id, word, language, textSize, look, sinceClickMs }) {
  closeLookup();
  const panel = openPanel({
    word,
    look,
    // The window is as big as the panel: the panel stands at its top left.
    position: { side: 'left', inset: 0, top: 0 },
    whereClicked: () => {
      const nowhere = { left: 0, right: 0, top: 0, bottom: 0 };
      return { column: nowhere, sentence: nowhere, word: nowhere };
    },
    language,
    textSize,
    onClosed: () => toTrayApp({ type: 'close', id }),
    onRetry: () => toTrayApp({ type: 'retry', id }),
    onMoved: () => {},
    onTurnOff: () => {},
  });
  const styles = new CSSStyleSheet();
  styles.replaceSync(WINDOW_PANEL_STYLES);
  const root = /** @type {ShadowRoot} */ (panel.host.shadowRoot);
  root.adoptedStyleSheets = [...root.adoptedStyleSheets, styles];
  new ResizeObserver(reportSize).observe(panel.host);
  windowsCurrent = {
    id, panel, asked: { more: false, 'another-meaning': false },
    openedAt: performance.now(), sinceClickMs: Number.isFinite(sinceClickMs) ? sinceClickMs : 0,
  };
}

function closeLookup() {
  windowsCurrent?.panel.close();
  windowsCurrent = null;
}

/** How long since the reader clicked, by the tray app's clock until the panel opened and this page's since. */
function sinceClick() {
  if (!windowsCurrent) return 0;
  return Math.round(windowsCurrent.sinceClickMs + performance.now() - windowsCurrent.openedAt);
}

/**
 * State of the Explain reply on show, as main.js keeps it per Lookup: whether it is a repeat,
 * whether it said the text can't be explained, and when its first words were shown.
 * @type {{ repeat: boolean, saidNoExplanation: boolean, firstWordsMs: number | null }}
 */
const explainState = { repeat: false, saidNoExplanation: false, firstWordsMs: null };

/**
 * Shows an event of the Explain reply, as the extension's content script does.
 *
 * @param {NonNullable<typeof windowsCurrent>} lookup
 * @param {any} event
 */
function showReplyEvent(lookup, event) {
  const { panel } = lookup;
  if (!event || typeof event !== 'object') return;
  if (event.type === 'start') {
    explainState.repeat = event.repeat === true;
    explainState.saidNoExplanation = false;
    explainState.firstWordsMs = null;
    if (event.language === 'Persian' || event.language === 'English') panel.speak(event.language);
  } else if (event.type === 'line') {
    explainState.firstWordsMs ??= sinceClick();
    panel.host.dataset.firstWordsMs = String(explainState.firstWordsMs);
    if (event.label === WINDOWS_NO_EXPLANATION) {
      explainState.saidNoExplanation = true;
      panel.noExplanation(event.text);
    } else if (!explainState.saidNoExplanation) {
      showWindowsLine(panel, event);
    }
  } else if (event.type === 'restart') {
    explainState.saidNoExplanation = false;
    panel.startOver();
  } else if (event.type === 'end') {
    const firstViewMs = sinceClick();
    panel.host.dataset.allMs = String(firstViewMs);
    if (!explainState.saidNoExplanation) showWindowsEnd(lookup, event);
    if (event.saved && typeof event.lookupId === 'string' && !explainState.repeat && explainState.firstWordsMs !== null) {
      toTrayApp({ type: 'timing', id: lookup.id, lookupId: event.lookupId, firstWordsMs: explainState.firstWordsMs, firstViewMs });
    }
  } else if (event.type === 'notice' && typeof event.kind === 'string') {
    panel.showNotice(event.kind);
  }
}

/**
 * Shows how an Explanation ended: the saved line and the two links, as main.js does.
 *
 * @param {NonNullable<typeof windowsCurrent>} lookup
 * @param {{ saved?: boolean, lookupId?: unknown }} end
 */
function showWindowsEnd(lookup, { saved, lookupId }) {
  const { panel } = lookup;
  if (saved) panel.showSaved();
  if (typeof lookupId !== 'string') return;
  if (saved) panel.offerMore(() => askTrayApp(lookup, 'more', lookupId));
  panel.offerAnotherMeaning(() => {
    // An Example still on its way is of the meaning the reader has just rejected.
    if (lookup.asked.more) {
      lookup.asked.more = false;
      panel.dropMore();
    }
    anotherMeaning.replaced = false;
    anotherMeaning.saidNoOtherReading = false;
    askTrayApp(lookup, 'another-meaning', lookupId);
  });
}

/**
 * Asks the tray app for what a link under the answer asks for.
 *
 * @param {NonNullable<typeof windowsCurrent>} lookup
 * @param {'more' | 'another-meaning'} what
 * @param {string} lookupId
 */
function askTrayApp(lookup, what, lookupId) {
  lookup.asked[what] = true;
  toTrayApp({ type: what, id: lookup.id, lookupId });
}

/** State of an Another meaning on its way, as main.js keeps it. */
const anotherMeaning = { replaced: false, saidNoOtherReading: false };

/**
 * Shows an event of the reply to More or to Another meaning, as main.js does.
 *
 * @param {NonNullable<typeof windowsCurrent>} lookup
 * @param {unknown} what
 * @param {any} event
 */
function showLinkEvent(lookup, what, event) {
  if ((what !== 'more' && what !== 'another-meaning') || !lookup.asked[what] || !event || typeof event !== 'object') return;
  const { panel } = lookup;
  const isLast = event.type === 'end' || event.type === 'notice';
  if (isLast) lookup.asked[what] = false;

  if (what === 'more') {
    if (event.type === 'line') showWindowsLine(panel, event);
    else if (event.type === 'restart') panel.moreStartsOver();
    else if (event.type === 'notice') panel.moreFailed(event.kind);
    return;
  }

  if (event.type === 'notice') {
    panel.anotherMeaningFailed(event.kind);
  } else if (event.type === 'line' && event.label === WINDOWS_NO_OTHER_READING) {
    anotherMeaning.saidNoOtherReading = true;
    panel.noOtherMeaning(event.text);
  } else if (event.type === 'line' && !anotherMeaning.saidNoOtherReading) {
    if (!anotherMeaning.replaced) {
      anotherMeaning.replaced = true;
      panel.anotherMeaningStarts();
    }
    showWindowsLine(panel, event);
  } else if (event.type === 'restart') {
    anotherMeaning.saidNoOtherReading = false;
    if (anotherMeaning.replaced) panel.startOver();
  } else if (event.type === 'end' && anotherMeaning.replaced) {
    panel.anotherMeaningIsWhole();
    showWindowsEnd(lookup, event);
  }
}

/**
 * Puts a labelled line of a reply into the panel, with the places an Example marks.
 *
 * @param {ReturnType<typeof openPanel>} panel
 * @param {{ label: string, text: string, shown?: string, spans?: unknown }} line
 */
function showWindowsLine(panel, { label, text, shown, spans }) {
  /** @type {[number, number][]} */
  const marks = [];
  if (label === 'EXAMPLE' && Array.isArray(spans)) {
    for (const span of spans) {
      if (!Array.isArray(span)) continue;
      const [start, length] = span;
      if (Number.isInteger(start) && Number.isInteger(length) && start >= 0 && length > 0 && start + length <= text.length) {
        marks.push([start, length]);
      }
    }
    marks.sort((a, b) => a[0] - b[0]);
  }
  panel.addLine(label, text, { shown, marks });
}

/** The size last sent, so the same size is not sent again. */
let sentSize = '';

/** Whether a measuring is already waiting to run. */
let measuring = false;

/**
 * Sends the tray app the panel's size as it would be drawn with room enough: its width, and
 * the height of all it holds. The window takes that size, as far as the screen has room;
 * past that, the panel scrolls. Measured as soon as the current message is handled, not at
 * the next frame: a hidden window draws no frames, and it is shown only once its size is known.
 */
function reportSize() {
  if (measuring) return;
  measuring = true;
  queueMicrotask(() => {
    measuring = false;
    if (!windowsCurrent) return;
    const host = windowsCurrent.panel.host;
    const panel = host.shadowRoot?.querySelector('.panel');
    if (!(panel instanceof HTMLElement)) return;
    const style = getComputedStyle(panel);
    const width = Math.ceil(host.getBoundingClientRect().width);
    const height = Math.ceil(panel.scrollHeight + parseFloat(style.borderTopWidth) + parseFloat(style.borderBottomWidth));
    const size = `${windowsCurrent.id}:${width}x${height}`;
    if (size === sentSize) return;
    sentSize = size;
    toTrayApp({ type: 'size', id: windowsCurrent.id, width, height });
  });
}

document.fonts.addEventListener('loadingdone', reportSize);
