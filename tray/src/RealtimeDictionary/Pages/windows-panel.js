// @ts-check
// The panel of the Windows reading apps: the extension's own panel (panel.js, with its look,
// its wording in both languages and its font) in a window of the tray app's that never takes
// the focus from the reading app. The tray app's reading side reads the word off the screen,
// or gets the text the reader selected, and asks the Meaning Engine itself; it sends this page
// what to show, as messages, and this page shows it as a page of the extension does (a Lookup
// as explanation.js shows it, a Translation as the content script does), and sends back what
// the reader clicked, how big its window should be and where it goes, and what of the sentence
// to light up over the reading app, as a page lights up its own text.
//
// Where it goes is the browser's rule (placePanel, in panel-position.js), in the reading app's
// window as if it were the browser's: by its right edge when that misses the paragraph clicked
// in, else by its left edge, else as a card by the sentence. Once the reader has dragged it,
// it goes where they left it; the tray app keeps that place, on the screen.
//
// From the tray app:
//   { type: 'open', id, translation, word, sentence, language, textSize, look, sinceClickMs, around, tallest }
//                                                   a Lookup starts, or with translation true, a Translation; also
//                                                   for one line in its place (text that can't be copied, a box
//                                                   with no text), which its reply's one notice brings
//       word, sentence: the word pointed at, and the sentence read off the screen, which the places to light
//         up are counted in; null for a Translation, which lights nothing up.
//       around: for the panel's own place, the part of the reading app's window on its monitor
//         (width, height) and where the clicked column, sentence and word are in it (boxes), all
//         in CSS pixels from its top left; null when the panel opens where the reader left one.
//       tallest: how tall, in CSS pixels, a panel the reader has placed may grow.
//   { type: 'reply', id, event }                    an event of its Explain or Translate reply, as the local API streams it
//   { type: 'link-reply', id, what, event }         an event of the reply to More or Another meaning
//   { type: 'placed', id }                          the reader dragged the panel, and left it where it is
//   { type: 'close', id }                           the panel is closed
// To the tray app:
//   { type: 'size', id, width, height, left, top }  the panel's size as drawn, and while it keeps to its own
//                                                   place, where it goes in the reading app's window; CSS pixels
//   { type: 'drag', id }                            the reader pressed on the panel where it is no button
//   { type: 'close', id }                           the reader clicked ✕
//   { type: 'retry', id }                           the reader clicked "couldn't explain this" ("couldn't translate this")
//   { type: 'turn-off', id }                        the reader clicked "Turn off in this program"
//   { type: 'more' | 'another-meaning', id, lookupId }
//   { type: 'timing', id, lookupId, firstWordsMs, firstViewMs }   a Lookup's only
//   { type: 'light-up', id, spans }                 light up these places of the sentence, [start, length] each,
//                                                   over the reading app, in place of what was lit; none: nothing

/**
 * What the window adds to the extension's panel: it fills the window, which is as big as
 * the panel, so the panel's own frame, rounded corners and shadow go; the window has its own.
 * Past the height the window is given, the panel scrolls.
 */
const WINDOW_PANEL_STYLES = `
  .panel { max-height: 100vh; border-radius: 0; box-shadow: none; }
`;

/**
 * Where the clicked text is in the reading app's window, as the tray app tells it.
 * @typedef {ClickedPlace & { width: number, height: number }} AroundClick
 */

/**
 * The Lookup or Translation on show: its panel, its id from the tray app, what reads its
 * reply and what its links asked for, and how it finds its place.
 * @typedef {{
 *   id: number, panel: ReturnType<typeof openPanel>, read: (event: any) => void,
 *   asked: Partial<Record<'more' | 'another-meaning', LinkReplyView>>,
 *   around: AroundClick | null, tallest: number,
 * }} WindowsLookup
 */

/** @type {WindowsLookup | null} */
let windowsCurrent = null;

/** @param {object} message */
function toTrayApp(message) {
  // @ts-ignore: the web view's own channel to the window that holds it.
  window.chrome.webview.postMessage(message);
}

// @ts-ignore: the web view's own channel to the window that holds it.
window.chrome.webview.addEventListener('message', (/** @type {MessageEvent} */ { data }) => {
  if (!data || typeof data !== 'object') return;
  if (data.type === 'open') {
    openShown(data);
  } else {
    const shown = windowsCurrent;
    // What is sent about a Lookup or Translation no longer on show is not shown.
    if (!shown || shown.id !== data.id) return;
    if (data.type === 'close') closeShown();
    else if (data.type === 'reply') {
      shown.read(data.event);
      // As on a web page, once the answer has ended (a notice offers it of itself).
      if (data.event?.type === 'end') shown.panel.offerTurnOff();
    }
    else if (data.type === 'link-reply') readLinkEvent(shown, data.what, data.event);
    else if (data.type === 'placed') shown.around = null;
  }
  reportSize();
});

/**
 * Opens the panel for a Lookup or a Translation, as the extension's content script does: the
 * pointed word, or "translating", until the answer comes.
 *
 * @param {{ id: number, translation: unknown, word: string | null, sentence: unknown, language: ExplanationLanguage,
 *           textSize: TextSize, look: Look, sinceClickMs: number, around: unknown, tallest: unknown }} opened
 */
function openShown({ id, translation, word, sentence, language, textSize, look, sinceClickMs, around, tallest }) {
  closeShown();
  const translating = translation === true;
  const panel = openPanel({
    word: translating ? '' : word ?? '',
    translation: translating,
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
    // A reading app is no site: the panel offers to turn off the program, and the tray app closes it.
    onTurnOff: () => toTrayApp({ type: 'turn-off', id }),
    turnOffIn: 'program',
    onDragStarts: () => toTrayApp({ type: 'drag', id }),
  });
  const styles = new CSSStyleSheet();
  styles.replaceSync(WINDOW_PANEL_STYLES);
  const root = /** @type {ShadowRoot} */ (panel.host.shadowRoot);
  root.adoptedStyleSheets = [...root.adoptedStyleSheets, styles];
  new ResizeObserver(reportSize).observe(panel.host);

  const openedAt = performance.now();
  const clickedBefore = typeof sinceClickMs === 'number' && Number.isFinite(sinceClickMs) ? sinceClickMs : 0;
  /** @type {WindowsLookup['asked']} */
  const asked = {};
  /** What of the sentence was asked to be lit up last. @type {[number, number][]} */
  let lit = [];
  windowsCurrent = {
    id,
    panel,
    asked,
    around: isAroundClick(around) ? around : null,
    tallest: typeof tallest === 'number' && Number.isFinite(tallest) && tallest > 0 ? tallest : screen.availHeight - 2 * PANEL_GAP_PX,
    read: translating ? translationIn(panel) : explanationIn(panel, {
      // By the tray app's clock until the panel opened, and this page's since.
      since: () => Math.round(clickedBefore + performance.now() - openedAt),
      speak: (spoken) => {
        if (spoken === 'Persian' || spoken === 'English') panel.speak(spoken);
      },
      // The reading app's text is a picture: the tray app lights it up from above, over the words it read.
      sentence: typeof sentence === 'string' ? {
        text: sentence,
        lightUp: (spans) => {
          lit = spans;
          toTrayApp({ type: 'light-up', id, spans });
        },
        lit: () => lit,
      } : null,
      ask: (what, lookupId, view) => {
        asked[what] = view;
        toTrayApp({ type: what, id, lookupId });
      },
      stopAsking: (what) => {
        const wasAsked = asked[what] !== undefined;
        delete asked[what];
        return wasAsked;
      },
      sendTiming: (timing) => toTrayApp({ type: 'timing', id, ...timing }),
    }),
  };
}

function closeShown() {
  windowsCurrent?.panel.close();
  windowsCurrent = null;
}

/**
 * What reads the reply to a Translation into its panel, as the extension's content script
 * does: the panel's words in the language the reply starts in, the Persian as it comes, or
 * the one line in its place. Its end is the message handler's, as a Lookup's is.
 *
 * @param {ReturnType<typeof openPanel>} panel
 * @returns {(event: any) => void}
 */
function translationIn(panel) {
  return (event) => {
    if (!event || typeof event !== 'object') return;
    if (event.type === 'start') {
      if (event.language === 'Persian' || event.language === 'English') panel.speak(event.language);
    } else if (event.type === 'line' && event.label === 'IN PERSIAN' && typeof event.text === 'string') {
      panel.addTranslation(event.text);
    } else if (event.type === 'notice') {
      panel.showNotice(typeof event.kind === 'string' ? event.kind : 'failed');
    }
  };
}

/**
 * Passes an event of the reply to More or to Another meaning to what shows it, as long as
 * the reader's ask is still waited for.
 *
 * @param {WindowsLookup} lookup
 * @param {unknown} what
 * @param {any} event
 */
function readLinkEvent(lookup, what, event) {
  if ((what !== 'more' && what !== 'another-meaning') || !event || typeof event !== 'object') return;
  const view = lookup.asked[what];
  if (!view) return;
  if (event.type === 'end' || event.type === 'notice') delete lookup.asked[what];
  if (event.type === 'notice') view.onNoAnswer(typeof event.kind === 'string' ? event.kind : 'failed');
  else view.onEvent(event);
}

/**
 * Whether the tray app said where the clicked text is: a window part with room, and three boxes in it.
 *
 * @param {unknown} around
 * @returns {around is AroundClick}
 */
function isAroundClick(around) {
  if (!around || typeof around !== 'object') return false;
  const given = /** @type {Record<string, any>} */ (around);
  /** @param {any} box */
  const isBox = (box) => !!box && typeof box === 'object'
    && ['left', 'right', 'top', 'bottom'].every((edge) => typeof box[edge] === 'number' && Number.isFinite(box[edge]));
  return [given.width, given.height].every((side) => typeof side === 'number' && Number.isFinite(side) && side > 0)
    && isBox(given.column) && isBox(given.sentence) && isBox(given.word);
}

/** The size and place last sent, so the same is not sent again. */
let sentSize = '';

/** Whether a measuring is already waiting to run. */
let measuring = false;

/**
 * Sends the tray app the panel's size as it is to be drawn, and, while it keeps to its own
 * place, where it goes in the reading app's window. It is as tall as all it holds, up to
 * the room it has: a card the room beside the sentence; a panel by an edge the reading
 * app's window less the gaps above and below; a panel the reader placed, its monitor's.
 * Past that, it scrolls. Measured as soon as the current message is handled, not at the next
 * frame: a hidden window draws no frames, and it is shown only once its size is known.
 */
function reportSize() {
  if (measuring) return;
  measuring = true;
  queueMicrotask(() => {
    measuring = false;
    const shown = windowsCurrent;
    if (!shown) return;
    const host = shown.panel.host;
    const panel = host.shadowRoot?.querySelector('.panel');
    if (!(panel instanceof HTMLElement)) return;
    const { around } = shown;
    const width = Math.ceil(host.getBoundingClientRect().width);
    const place = around ? placePanel(width, around, around) : null;
    const room = !around || !place ? shown.tallest : 'room' in place ? place.room : around.height - 2 * PANEL_GAP_PX;
    const style = getComputedStyle(panel);
    const whole = Math.ceil(panel.scrollHeight + parseFloat(style.borderTopWidth) + parseFloat(style.borderBottomWidth));
    const height = Math.max(1, Math.min(whole, Math.floor(room)));
    const at = around && place ? drawnAt(place, { width, height }, around) : null;
    const size = at ? { width, height, left: Math.round(at.left), top: Math.round(at.top) } : { width, height };
    const said = JSON.stringify([shown.id, size]);
    if (said === sentSize) return;
    sentSize = said;
    toTrayApp({ type: 'size', id: shown.id, ...size });
  });
}

document.fonts.addEventListener('loadingdone', reportSize);
