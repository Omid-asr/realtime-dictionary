// @ts-check
// Starts a Lookup when the reader holds Ctrl and clicks a word, shows the answer in the
// panel as the background script passes it on, lights up the Expression in the page, and
// closes all of it again on Esc, a click outside, or the panel's ✕.

/** The Lookup on screen, if any. @type {{ panel: ReturnType<typeof openPanel>, port: chrome.runtime.Port | null } | null} */
let current = null;

document.addEventListener('click', (event) => {
  if (!event.ctrlKey || event.button !== 0 || event.shiftKey || event.altKey || event.metaKey) return;
  const target = event.target;
  if (target instanceof Element && (target.id === PANEL_ID || isWrittenIn(target))) return;

  const pointed = findPointedWord(event.clientX, event.clientY);
  if (!pointed) return; // not on a word: the click is the browser's

  event.preventDefault();
  event.stopPropagation();
  startLookup(pointed);
}, true);

// Esc closes the panel. That Esc is the panel's: the page doesn't get it, so it doesn't
// also close something of its own.
window.addEventListener('keydown', (event) => {
  if (!current || event.key !== 'Escape' || event.isComposing) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  endLookup();
}, true);

// A press of the mouse anywhere outside the panel closes it. The press itself goes on to the page.
window.addEventListener('mousedown', (event) => {
  if (!current || event.target === current.panel.host || isOnWindowScrollbar(event)) return;
  endLookup();
}, true);

// A press inside an embedded frame (a video, a comment box) never reaches this script.
// What does reach it: this window loses the focus to a frame the pointer is over. The
// Tab key walking into a frame, or another window or program taking the focus, is not a
// click in the page, and leaves the panel open.
window.addEventListener('blur', () => {
  setTimeout(() => {
    const focused = document.activeElement;
    if (current && focused instanceof HTMLIFrameElement && focused.matches(':hover')) endLookup();
  });
});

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
  // The part of the window the page is drawn in. A page without a doctype measures it on its body.
  const drawn = document.scrollingElement ?? document.documentElement;
  return event.clientX >= drawn.clientWidth || event.clientY >= drawn.clientHeight;
}

/** @param {PointedWord} pointed */
function startLookup(pointed) {
  endLookup();
  const clickedAt = performance.now();
  const look = lookAround(pointed.block);
  const panel = openPanel({
    word: pointed.word,
    sentence: pointed.sentence,
    look,
    onClosed: endLookup,
    onRetry: () => startLookup(pointed),
  });
  current = { panel, port: null };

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
  current.port = port;

  const since = () => Math.round(performance.now() - clickedAt);
  let answered = false;
  let repeat = false;
  /** When the first words were put on screen. @type {number | null} */
  let firstWordsMs = null;
  port.onMessage.addListener((event) => {
    if (current?.port !== port) return;
    if (event.type === 'received') {
      panel.host.dataset.relayMs = String(since());
    } else if (event.type === 'start') {
      repeat = event.repeat === true;
    } else if (event.type === 'line') {
      firstWordsMs ??= since();
      panel.host.dataset.firstWordsMs = String(firstWordsMs);
      panel.addLine(event.label, event.text, event.shown);
      if (event.label === 'HIGHLIGHT') lightUp(spansIn(event.spans, pointed.sentence));
    } else if (event.type === 'restart') {
      // The model wrote its answer a second time; the later one is the one that counts.
      panel.startOver();
      clearPageHighlight();
    } else if (event.type === 'end') {
      answered = true;
      const firstViewMs = since();
      panel.host.dataset.allMs = String(firstViewMs);
      if (event.saved) panel.showSaved();
      // Only this script saw both the click and the words on screen. A repeat was no wait
      // for Claude, so it says nothing about speed.
      if (event.saved && event.lookupId && !repeat && firstWordsMs !== null) {
        port.postMessage({ type: 'timing', lookupId: event.lookupId, firstWordsMs, firstViewMs });
      }
    } else if (event.type === 'notice') {
      answered = true;
      noAnswer(event.kind);
    }
  });
  port.onDisconnect.addListener(() => {
    // Only a background script that went away mid-answer is a failure.
    if (current?.port === port && !answered) noAnswer('failed');
  });

  /**
   * Lights up the Expression's words, in the page and in the sentence the panel repeats.
   *
   * @param {[number, number][]} spans
   */
  function lightUp(spans) {
    panel.markSentence(spans);
    const places = spans.map(([start, length]) => pointed.placeOf(start, length));
    showPageHighlight(places.filter((place) => place !== null), look);
  }

  /** @param {string} kind */
  function noAnswer(kind) {
    clearPageHighlight();
    panel.showNotice(kind);
  }

  // Only what the tray app asks for goes on; where the word is in the page stays here.
  const { word, wordStart, sentence, before, after } = pointed;
  port.postMessage({
    type: 'explain',
    request: {
      word, wordStart, sentence, before, after,
      pageTitle: document.title,
      pageUrl: location.href,
      site: location.hostname,
      trigger: 'ctrl-click',
    },
  });
}

/**
 * The places the tray app named in the sentence, as [start, length] in the order they
 * stand, without any that can't be a stretch of this sentence.
 *
 * @param {unknown} given
 * @param {string} sentence
 * @returns {[number, number][]}
 */
function spansIn(given, sentence) {
  if (!Array.isArray(given)) return [];
  /** @type {[number, number][]} */
  const spans = [];
  for (const span of given) {
    if (!Array.isArray(span)) continue;
    const [start, length] = span;
    if (Number.isInteger(start) && Number.isInteger(length) && start >= 0 && length > 0 && start + length <= sentence.length) {
      spans.push([start, length]);
    }
  }
  return spans.sort((a, b) => a[0] - b[0]);
}

function endLookup() {
  if (!current) return;
  const { panel, port } = current;
  current = null;
  port?.disconnect();
  panel.close();
  clearPageHighlight();
}
