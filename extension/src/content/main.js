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
    // The channel stays open while the panel is open, so the background script stays awake.
    port = chrome.runtime.connect({ name: 'lookup' });
  } catch {
    // The extension was reloaded or removed; this page's copy can no longer reach it.
    panel.showNotice('failed');
    return;
  }
  current = { panel, port };

  const since = () => String(Math.round(performance.now() - clickedAt));
  port.onMessage.addListener((event) => {
    if (current?.port !== port) return;
    if (event.type === 'received') {
      panel.host.dataset.relayMs = since();
    } else if (event.type === 'line') {
      panel.host.dataset.firstWordsMs ??= since();
      panel.addLine(event.label, event.text);
    } else if (event.type === 'end') {
      panel.host.dataset.allMs = since();
    } else if (event.type === 'notice') {
      panel.showNotice(event.kind);
    }
  });
  port.onDisconnect.addListener(() => {
    // The background script went away before the answer ended.
    if (current?.port === port && !panel.host.dataset.allMs) panel.showNotice('failed');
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
