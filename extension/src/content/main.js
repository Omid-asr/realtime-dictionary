// @ts-check
// Starts a Lookup when the reader holds Ctrl and clicks a word; also, when the reader has
// turned them on, on a double-click on a word, and in Dictionary Mode when the pointer
// rests on a word. The same Ctrl+click on text the reader has selected, of more than one
// word, starts its Translation instead. Pressing Ctrl twice turns Dictionary Mode on or
// off. While the reader has paused the app, nothing starts a Lookup or a Translation; on a
// website the reader turned off, nothing of the dictionary happens at all. It shows the
// answer in the panel as the background script passes it on, lights up the Expression in
// the page, asks for More or for another meaning when the reader clicks their links, and
// closes all of it again on Esc, a click outside, or the panel's ✕.
//
// Only what the reader's own hand did counts (`isTrusted`): a script of the page could
// otherwise make up clicks and key presses that start paid Lookups, or turn Dictionary
// Mode on for every page.

/** The label of a Translation's one line, which arrives in pieces. */
const IN_PERSIAN = 'IN PERSIAN';

/** How long the pointer rests on a word, in Dictionary Mode, before its Lookup starts. */
const REST_MS = 700;

/** How far the pointer may drift, in pixels, and still be resting. */
const REST_DRIFT_PX = 4;

/** The longest a press of Ctrl may last and still be a tap. */
const CTRL_TAP_MS = 350;

/** The longest time between two taps of Ctrl that makes them one "Ctrl twice". */
const CTRL_TWICE_MS = 450;

/** The notice that says what Ctrl twice did, in the Explanation Language. */
const DICTIONARY_MODE_NOTICES = /** @type {Record<ExplanationLanguage, { on: string, onButPaused: string, off: string }>} */ ({
  Persian: {
    on: 'حالت دیکشنری روشن شد',
    onButPaused: 'حالت دیکشنری روشن شد، ولی دیکشنری موقتاً خاموش است',
    off: 'حالت دیکشنری خاموش شد',
  },
  English: {
    on: 'Dictionary Mode is on',
    onButPaused: 'Dictionary Mode is on, but the dictionary is paused',
    off: 'Dictionary Mode is off',
  },
});

/**
 * What started a Lookup, as the tray app saves it.
 * @typedef {'ctrl-click' | 'double-click' | 'dictionary-mode'} Trigger
 */

/**
 * A Lookup on screen: its panel, the word the reader pointed at and the look of the page
 * around it, what started it, the channel its Explanation arrives on, the channels for
 * what the reader asked of it once it was saved, and where the page is lit up now
 * (stretches of the reader's sentence, as [start, length]).
 * @typedef {{
 *   panel: ReturnType<typeof openPanel>, pointed: PointedWord, look: Look, trigger: Trigger,
 *   port: chrome.runtime.Port | null,
 *   asked: { more: chrome.runtime.Port | null, 'another-meaning': chrome.runtime.Port | null },
 *   lit: [number, number][],
 * }} LookupOnScreen
 */

/**
 * A Translation on screen: its panel, and the channel it arrives on.
 * @typedef {{ panel: ReturnType<typeof openPanel>, port: chrome.runtime.Port | null }} TranslationOnScreen
 */

/** The Lookup or the Translation on screen, if any. @type {LookupOnScreen | TranslationOnScreen | null} */
let current = null;

/**
 * The word the last Lookup was of. A rest on it in Dictionary Mode starts nothing, also
 * after its panel was closed, until the pointer has rested somewhere else.
 * @type {PointedWord | null}
 */
let lookedUpLast = null;

document.addEventListener('click', (event) => {
  const selected = selectionClickedOn(event);
  const pointed = selected ? null : wordToLookUp(event);
  if (!selected && !pointed) return; // neither a Translation nor a Lookup: the click is the browser's

  // The link under the click doesn't open, and the button under it isn't pressed.
  event.preventDefault();
  event.stopPropagation();
  if (selected) startTranslation(selected);
  else if (pointed) startLookup(pointed, 'ctrl-click');
}, true);

// A double-click on a word, when the reader has turned that on. The browser still selects
// the word, as it always does.
document.addEventListener('dblclick', (event) => {
  if (!event.isTrusted || !settings.doubleClick || nothingStarts() || isCutOff()) return;
  if (event.button !== 0 || event.ctrlKey || event.shiftKey || event.altKey || event.metaKey) return;
  if (isOffLimits(event.target)) return;
  const pointed = findPointedWord(event.clientX, event.clientY);
  if (pointed) startLookup(pointed, 'double-click');
}, true);

// Dictionary Mode: the pointer resting on a word starts its Lookup.

/** The wait for the pointer to rest, and where it is waiting. */
let rest = { timer: 0, x: -1, y: -1 };

document.addEventListener('mousemove', (event) => {
  if (!event.isTrusted || !settings.dictionaryMode || nothingStarts() || isCutOff()) return;
  // A button held down: the reader is selecting or dragging.
  if (event.buttons !== 0) {
    stopResting();
    return;
  }
  if (Math.abs(event.clientX - rest.x) <= REST_DRIFT_PX && Math.abs(event.clientY - rest.y) <= REST_DRIFT_PX) return;
  clearTimeout(rest.timer);
  const { clientX: x, clientY: y } = event;
  rest = { timer: window.setTimeout(() => restedAt(x, y), REST_MS), x, y };
}, true);

// What moves the page under a still pointer, or is the reader doing something else, ends the wait.
window.addEventListener('wheel', stopResting, { capture: true, passive: true });
window.addEventListener('scroll', stopResting, { capture: true, passive: true });
window.addEventListener('mousedown', stopResting, true);
window.addEventListener('blur', stopResting);
document.documentElement.addEventListener('mouseleave', stopResting);

function stopResting() {
  clearTimeout(rest.timer);
  rest = { timer: 0, x: -1, y: -1 };
}

/**
 * The pointer has rested at this point of the window. On a word, that word's Lookup
 * starts; not on the panel, where the reader types, or on the word of the last Lookup.
 *
 * @param {number} x
 * @param {number} y
 */
function restedAt(x, y) {
  rest.timer = 0;
  if (!settings.dictionaryMode || nothingStarts() || isCutOff()) return;
  if (isOffLimits(document.elementFromPoint(x, y))) return;
  const pointed = findPointedWord(x, y);
  if (pointed && lookedUpLast && isSameWord(pointed, lookedUpLast)) return;
  // A rest on empty space, a number or another word: the last word may be looked up again after it.
  lookedUpLast = null;
  if (pointed) startLookup(pointed, 'dictionary-mode');
}

/**
 * Whether two pointed words are the same word in the same place of the page.
 *
 * @param {PointedWord} one
 * @param {PointedWord} other
 */
function isSameWord(one, other) {
  return one.block === other.block && one.sentence === other.sentence && one.wordStart === other.wordStart;
}

// Ctrl twice: two taps of Ctrl alone, each short, close together. Ctrl held for another key
// (Ctrl+C, Ctrl+V), for the mouse wheel or a click, and Ctrl tapped where the reader types,
// are no tap.

/** When Ctrl went down, whether it is still alone, and when the last tap ended (0: none). */
let ctrlTap = { downAt: 0, alone: false, lastAt: 0 };

/** Forgets the taps so far: what came between them makes them no "Ctrl twice". */
function forgetCtrlTaps() {
  ctrlTap = { downAt: 0, alone: false, lastAt: 0 };
}

window.addEventListener('keydown', (event) => {
  if (!event.isTrusted) return;
  stopResting();
  if (event.key !== 'Control') forgetCtrlTaps();
  else if (!event.repeat) ctrlTap = { ...ctrlTap, downAt: event.timeStamp, alone: true };
}, true);

window.addEventListener('keyup', (event) => {
  if (!event.isTrusted || event.key !== 'Control') return;
  const tapped = ctrlTap.alone && event.timeStamp - ctrlTap.downAt <= CTRL_TAP_MS && !isWrittenIn(focusedElement());
  const twice = tapped && ctrlTap.lastAt > 0 && event.timeStamp - ctrlTap.lastAt <= CTRL_TWICE_MS;
  forgetCtrlTaps();
  if (twice) flipDictionaryMode();
  else if (tapped) ctrlTap.lastAt = event.timeStamp;
}, true);

window.addEventListener('wheel', (event) => {
  if (event.ctrlKey) forgetCtrlTaps();
}, { capture: true, passive: true });
window.addEventListener('mousedown', forgetCtrlTaps, true);

/** The element that has the keyboard's focus, inside a component's own shadow too. */
function focusedElement() {
  let focused = document.activeElement;
  while (focused?.shadowRoot?.activeElement) focused = focused.shadowRoot.activeElement;
  return focused ?? document.body;
}

/**
 * Turns Dictionary Mode over, and says so on the page. While paused it is turned over
 * all the same, for when the reader turns Pause off, and the notice says that nothing
 * starts a Lookup until then. Turned off, it also closes the panel on this page, as the
 * prototype does. On a website the reader turned off, Ctrl twice is the page's own.
 */
function flipDictionaryMode() {
  if (isSiteOff()) return;
  const on = !settings.dictionaryMode;
  if (!changeDictionaryMode(on)) return;
  if (!on) closePanel();
  const notices = DICTIONARY_MODE_NOTICES[settings.explanationLanguage];
  showPageNotice(!on ? notices.off : settings.paused ? notices.onButPaused : notices.on, settings.explanationLanguage);
}

// The settings changed: in the app, or on another page.
settingsListeners.push(({ dictionaryMode }) => {
  if (!dictionaryMode || nothingStarts()) stopResting();
  // Paused, or this site turned off: the dictionary steps out of the way, its panel too.
  if (nothingStarts()) closePanel();
});

/** Whether nothing starts a Lookup on this page now: the reader paused the app, or turned this website off. */
function nothingStarts() {
  return settings.paused || isSiteOff();
}

/** "Turn off on this site" in the panel: the dictionary steps out of this website's pages, this panel first. */
function turnOffHere() {
  turnOffThisSite();
  closePanel();
}

// The press that begins such a click, on a word or on the selection, would unselect what
// the reader had selected in the page. It is not a click in the text, so the selection stays.
document.addEventListener('mousedown', (event) => {
  if (getSelection()?.isCollapsed !== false) return;
  const startsSomething = selectionClickedOn(event) !== null
    || (isDictionaryClick(event) && isOnWordToLookUp(event.clientX, event.clientY));
  if (startsSomething) event.preventDefault();
}, true);

// Esc closes the panel. That Esc is the panel's: the page doesn't get it, so it doesn't
// also close something of its own.
window.addEventListener('keydown', (event) => {
  if (!current || event.key !== 'Escape' || event.isComposing) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  closePanel();
}, true);

// A press of the mouse anywhere outside the panel closes it. The press itself goes on to the page.
window.addEventListener('mousedown', (event) => {
  if (!current || event.target === current.panel.host || isOnWindowScrollbar(event)) return;
  closePanel();
}, true);

// A press inside an embedded frame (a video, a comment box) never reaches this script.
// What does reach it: this window loses the focus to a frame the pointer is over. The
// Tab key walking into a frame, or another window or program taking the focus, is not a
// click in the page, and leaves the panel open.
window.addEventListener('blur', () => {
  setTimeout(() => {
    const focused = document.activeElement;
    if (current && focused instanceof HTMLIFrameElement && focused.matches(':hover')) closePanel();
  });
});

/**
 * The word a click would look up, or null when the click does not start a Lookup: it
 * is not one for a Lookup, or it is not on a word.
 *
 * @param {MouseEvent} event
 */
function wordToLookUp(event) {
  return isDictionaryClick(event) ? findPointedWord(event.clientX, event.clientY) : null;
}

/**
 * The selected text a click is on, when it is more than one word and the click is one the
 * dictionary answers: that asks for its Translation. Null otherwise: a Ctrl+click on a
 * selection of one word is a Lookup of that word, and so is one on a word of a selection
 * that reaches where the reader types.
 *
 * @param {MouseEvent} event
 */
function selectionClickedOn(event) {
  if (!isDictionaryClick(event)) return null;
  const selected = selectionAt(event.clientX, event.clientY);
  if (!selected || isPartlyTypedIn(selected)) return null;
  return selected.text.trim().split(/\s+/).length > 1 ? selected : null;
}

/**
 * Whether selected text begins or ends where the reader types. It is never translated:
 * that text is the reader's own. The browser shows and copies only the part on one side
 * of the edge of a text box or an editable area, so a click on the rest is not on what
 * the reader sees selected.
 *
 * @param {SelectedText} selected
 */
function isPartlyTypedIn({ range }) {
  const isTypedIn = (/** @type {Node} */ edge) => isOffLimits(edge instanceof Element ? edge : edge.parentElement);
  return isTypedIn(range.startContainer) || isTypedIn(range.endContainer);
}

/**
 * Whether a click or a press of the mouse is one the dictionary answers, with a Lookup or
 * with the Translation of the selection it is on: the reader's own, Ctrl with the left button alone,
 * not on the panel and not where the reader types, while the app isn't paused and the site
 * isn't off. Paused, or on a site turned off, the click is the browser's: a link under it
 * opens in a new tab.
 *
 * @param {MouseEvent} event
 */
function isDictionaryClick(event) {
  if (!event.isTrusted || nothingStarts()) return false;
  if (!event.ctrlKey || event.button !== 0 || event.shiftKey || event.altKey || event.metaKey) return false;
  return !isOffLimits(event.target);
}

/**
 * Whether this is the panel, or a place where the reader types: nothing there starts a Lookup.
 *
 * @param {EventTarget | null} target
 */
function isOffLimits(target) {
  return target instanceof Element && (target.id === PANEL_ID || isWrittenIn(target));
}

/**
 * Whether the reader types in this element.
 *
 * @param {Element} element
 */
function isWrittenIn(element) {
  return element instanceof HTMLElement && (element.isContentEditable || element.matches('input, textarea, select'));
}

/**
 * Whether the mouse is on the window's own scrollbar: dragging it is scrolling, not a click in the page.
 *
 * @param {MouseEvent} event
 */
function isOnWindowScrollbar(event) {
  const drawn = drawnWindow();
  return event.clientX >= drawn.width || event.clientY >= drawn.height;
}

/**
 * @param {PointedWord} pointed
 * @param {Trigger} trigger
 */
function startLookup(pointed, trigger) {
  closePanel();
  lookedUpLast = pointed;
  const clickedAt = performance.now();
  const look = lookAround(pointed.block);
  const panel = openPanel({
    word: pointed.word,
    look,
    position: settings.panelPosition,
    whereClicked: () => clickedPlace(pointed),
    language: settings.explanationLanguage,
    textSize: settings.textSize,
    onClosed: closePanel,
    onRetry: () => startLookup(pointed, trigger),
    onMoved: rememberPanelPosition,
    onTurnOff: turnOffHere,
  });
  /** @type {LookupOnScreen} */
  const lookup = { panel, pointed, look, trigger, port: null, asked: { more: null, 'another-meaning': null }, lit: [] };
  current = lookup;

  // A text the browser is sure isn't English costs no model call: the panel says so itself.
  // Only the paragraph tells: the text beside it may be in another language.
  isSurelyNotEnglish(pointed.paragraph).then((notEnglish) => {
    if (current !== lookup) return;
    if (notEnglish) panel.notEnglish();
    else askToExplain(lookup, clickedAt);
  });
}

/**
 * Whether the browser's own language detector is sure that a text isn't English. When it
 * isn't sure, or can't tell, the model decides.
 *
 * @param {string} text
 */
async function isSurelyNotEnglish(text) {
  try {
    const { isReliable, languages } = await chrome.i18n.detectLanguage(text);
    return isReliable && languages.length > 0 && !languages.some((found) => found.language === 'en');
  } catch {
    return false;
  }
}

/**
 * Asks the tray app to explain the Lookup on screen, and shows the answer as it arrives.
 *
 * @param {LookupOnScreen} lookup
 * @param {number} clickedAt  When the reader clicked, on the page's clock.
 */
function askToExplain(lookup, clickedAt) {
  const { panel, pointed } = lookup;
  /** @type {chrome.runtime.Port} */
  let port;
  try {
    // One channel per Lookup. The messages on it keep the background script awake while
    // the answer arrives; after that the browser may put it to sleep, which closes the channel.
    port = chrome.runtime.connect({ name: 'lookup' });
  } catch {
    // The extension was reloaded or removed; this page's copy can no longer reach it.
    panel.showNotice('failed');
    return;
  }
  lookup.port = port;

  const since = () => Math.round(performance.now() - clickedAt);
  const explanation = explanationIn(panel, {
    since,
    speak: (language) => speakAsAnswered(panel, language),
    sentence: { text: pointed.sentence, lightUp: (spans) => lightUp(lookup, spans), lit: () => lookup.lit },
    ask: (what, lookupId, reader) => askByLink(lookup, what, lookupId, reader),
    stopAsking: (what) => {
      const asked = lookup.asked[what];
      if (!asked) return false;
      asked.disconnect();
      lookup.asked[what] = null;
      return true;
    },
    // Only this script saw both the click and the words on screen.
    sendTiming: (timing) => port.postMessage({ type: 'timing', ...timing }),
  });
  let answered = false;
  port.onMessage.addListener((event) => {
    if (current?.port !== port) return;
    if (event.type === 'received') {
      panel.host.dataset.relayMs = String(since());
    } else if (event.type === 'notice' && (event.kind === 'paused' || event.kind === 'site-off')) {
      // This page's copy of the settings was older than the reader's Pause, or than the site
      // turned off: no panel, as if the copy had been right, and the copy is read again.
      answered = true;
      closePanel();
      refreshSettings();
    } else {
      if (event.type === 'end' || event.type === 'notice') answered = true;
      explanation(event);
      if (event.type === 'end') panel.offerTurnOff();
    }
  });
  port.onDisconnect.addListener(() => {
    // Only a background script that went away mid-answer is a failure.
    if (current?.port === port && !answered) explanation({ type: 'notice', kind: 'failed' });
  });

  // Only what the tray app asks for goes on; where the word is in the page stays here.
  const { word, wordStart, sentence, before, after } = pointed;
  port.postMessage({
    type: 'explain',
    request: {
      word, wordStart, sentence, before, after,
      pageTitle: document.title,
      pageUrl: location.href,
      site: location.hostname,
      trigger: lookup.trigger,
    },
  });
}

/**
 * Speaks the Explanation Language the start of a reply gives: the one the app has now, which
 * an Explanation is in, and the panel's own words beside a Translation. This page's copy of
 * the settings may not have heard of a change yet, so it is read again.
 *
 * @param {ReturnType<typeof openPanel>} panel
 * @param {unknown} language  As the start of the reply gives it.
 */
function speakAsAnswered(panel, language) {
  if (language !== 'Persian' && language !== 'English') return;
  panel.speak(language);
  if (language !== settings.explanationLanguage) refreshSettings();
}

/**
 * Opens the panel for the Translation of the selected text, and asks the tray app for it.
 * The selection stays as the reader made it, and nothing is lit up in the page.
 *
 * @param {SelectedText} selected
 */
function startTranslation(selected) {
  closePanel();
  const panel = openPanel({
    translation: true,
    look: lookAround(blockOf(selected.clicked.startContainer)),
    position: settings.panelPosition,
    whereClicked: () => selectedPlace(selected),
    language: settings.explanationLanguage,
    textSize: settings.textSize,
    onClosed: closePanel,
    onRetry: () => startTranslation(selected),
    onMoved: rememberPanelPosition,
    onTurnOff: turnOffHere,
  });
  /** @type {TranslationOnScreen} */
  const translation = { panel, port: null };
  current = translation;
  askToTranslate(translation, selected.text);
}

/**
 * Asks the tray app to translate a text, and shows the Translation as it arrives. Closing
 * the panel closes the channel; the tray app lets the call finish, so its whole cost is
 * counted, and keeps nothing of it.
 *
 * @param {TranslationOnScreen} translation
 * @param {string} text
 */
function askToTranslate(translation, text) {
  const { panel } = translation;
  /** @type {chrome.runtime.Port} */
  let port;
  try {
    port = chrome.runtime.connect({ name: 'translate' });
  } catch {
    // The extension was reloaded or removed; this page's copy can no longer reach it.
    panel.showNotice('failed');
    return;
  }
  translation.port = port;

  let answered = false;
  port.onMessage.addListener((event) => {
    if (current?.port !== port) return;
    if (event.type === 'start') {
      speakAsAnswered(panel, event.language);
    } else if (event.type === 'line' && event.label === IN_PERSIAN && typeof event.text === 'string') {
      panel.addTranslation(event.text);
    } else if (event.type === 'end') {
      answered = true;
      panel.offerTurnOff();
    } else if (event.type === 'notice' && (event.kind === 'paused' || event.kind === 'site-off')) {
      // As for a Lookup: this page's copy of the settings was behind; no panel, and the copy is read again.
      answered = true;
      closePanel();
      refreshSettings();
    } else if (event.type === 'notice') {
      answered = true;
      panel.showNotice(event.kind);
    }
  });
  port.onDisconnect.addListener(() => {
    // Only a background script that went away mid-answer is a failure.
    if (current?.port === port && !answered) panel.showNotice('failed');
  });

  port.postMessage({
    type: 'translate',
    request: { text, pageTitle: document.title, pageUrl: location.href, site: location.hostname },
  });
}

/**
 * Lights up these stretches of the reader's sentence in the page, in place of what was
 * lit up before. None of them: the page is as it was.
 *
 * @param {LookupOnScreen} lookup
 * @param {[number, number][]} spans
 */
function lightUp(lookup, spans) {
  lookup.lit = spans;
  const places = spans.map(([start, length]) => lookup.pointed.placeOf(start, length));
  showPageHighlight(places.filter((place) => place !== null), lookup.look);
}

/**
 * Asks what one of the links under the answer on screen asks for, by the id the answer's
 * end gave, over a channel of its own: the one the Explanation came on may be closed by
 * now, with the background script asleep.
 *
 * @param {LookupOnScreen} lookup
 * @param {'more' | 'another-meaning'} what
 * @param {string} lookupId
 * @param {LinkReplyView} view  What shows the reply.
 */
function askByLink(lookup, what, lookupId, { onEvent, onNoAnswer }) {
  /** @type {chrome.runtime.Port} */
  let port;
  try {
    port = chrome.runtime.connect({ name: what });
  } catch {
    // The extension was reloaded or removed; this page's copy can no longer reach it.
    onNoAnswer('failed');
    return;
  }
  lookup.asked[what] = port;

  port.onMessage.addListener((event) => {
    if (lookup.asked[what] !== port) return;
    const isLast = event.type === 'end' || event.type === 'notice';
    if (isLast) {
      lookup.asked[what] = null;
      port.disconnect();
    }
    if (event.type === 'notice' && event.kind === 'site-off') {
      // The site was turned off since the panel opened, and this page hasn't heard yet.
      closePanel();
      refreshSettings();
    } else if (event.type === 'notice') {
      onNoAnswer(event.kind);
    } else {
      onEvent(event);
    }
  });
  port.onDisconnect.addListener(() => {
    // The background script went away before the answer was whole.
    if (lookup.asked[what] !== port) return;
    lookup.asked[what] = null;
    onNoAnswer('failed');
  });
  port.postMessage({ type: what, lookupId });
}

/** Closes the panel, with the Lookup or the Translation it shows: what is on its way for it is no longer waited for. */
function closePanel() {
  if (!current) return;
  const shown = current;
  current = null;
  shown.port?.disconnect();
  if ('asked' in shown) for (const channel of Object.values(shown.asked)) channel?.disconnect();
  shown.panel.close();
  clearPageHighlight();
}
