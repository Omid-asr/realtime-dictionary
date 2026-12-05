// @ts-check
// Starts a Lookup when the reader holds Ctrl and clicks a word, and shows the answer
// in the panel as the background script passes it on.

/** The Lookup on screen, if any. @type {{ panel: ReturnType<typeof openPanel>, port: chrome.runtime.Port } | null} */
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

/**
 * Whether the reader types in this element.
 *
 * @param {Element} element
 */
function isWrittenIn(element) {
  return element instanceof HTMLElement && (element.isContentEditable || element.matches('input, textarea, select'));
}

/** @param {PointedWord} pointed */
function startLookup(pointed) {
  endLookup();
  const clickedAt = performance.now();
  const panel = openPanel(endLookup);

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
  current = { panel, port };

  const since = () => String(Math.round(performance.now() - clickedAt));
  let answered = false;
  port.onMessage.addListener((event) => {
    if (current?.port !== port) return;
    if (event.type === 'received') {
      panel.host.dataset.relayMs = since();
    } else if (event.type === 'line') {
      panel.host.dataset.firstWordsMs ??= since();
      panel.addLine(event.label, event.text);
    } else if (event.type === 'end') {
      answered = true;
      panel.host.dataset.allMs = since();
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
    type: 'explain',
    request: {
      ...pointed,
      pageTitle: document.title,
      pageUrl: location.href,
      site: location.hostname,
      trigger: 'ctrl-click',
    },
  });
}

function endLookup() {
  if (!current) return;
  const { panel, port } = current;
  current = null;
  port.disconnect();
  panel.close();
}
