// @ts-check
// The background script: relays a Lookup, and a request for More or for another meaning
// of one, from the page to the tray app, and the answer back to the page piece by piece.
// It also passes on how long the reader waited.

import { anotherMeaning, explain, more, reportTiming } from './tray-client.js';

/** What the page can ask of a saved Lookup, by the name of its channel and the type of its message. */
const ASKED_OF_SAVED_LOOKUP = /** @type {const} */ ({ more, 'another-meaning': anotherMeaning });

chrome.runtime.onConnect.addListener((port) => {
  if (port.name !== 'lookup' && !Object.hasOwn(ASKED_OF_SAVED_LOOKUP, port.name)) return;
  const panelClosed = new AbortController();
  let open = true;
  port.onDisconnect.addListener(() => {
    open = false;
    panelClosed.abort();
  });
  /** @param {object} event */
  const pass = (event) => {
    if (open) port.postMessage(event);
  };

  port.onMessage.addListener((message) => {
    if (message?.type === 'timing') {
      const { lookupId, firstWordsMs, firstViewMs } = message;
      if (typeof lookupId === 'string' && Number.isInteger(firstWordsMs) && Number.isInteger(firstViewMs)) {
        reportTiming({ lookupId, firstWordsMs, firstViewMs });
      }
      return;
    }
    if (typeof message?.type === 'string' && Object.hasOwn(ASKED_OF_SAVED_LOOKUP, message.type)) {
      const ask = ASKED_OF_SAVED_LOOKUP[/** @type {keyof typeof ASKED_OF_SAVED_LOOKUP} */ (message.type)];
      if (typeof message.lookupId === 'string') ask(message.lookupId, pass, panelClosed.signal);
      return;
    }
    if (message?.type !== 'explain' || !message.request || typeof message.request !== 'object') return;
    pass({ type: 'received' });
    // The page around the content script isn't trusted: only the known fields go on.
    const { word, wordStart, sentence, before, after, pageTitle, pageUrl, site, trigger } = message.request;
    const request = { word, wordStart, sentence, before, after, pageTitle, pageUrl, site, browser: browserName(), trigger };
    explain(request, pass, panelClosed.signal);
  });
});

/** Chrome or Edge: saved with each Lookup as the app it was read in. */
function browserName() {
  /** @type {{ brands?: { brand: string }[] } | undefined} */
  const data = /** @type {any} */ (navigator).userAgentData;
  return data?.brands?.some((entry) => entry.brand === 'Microsoft Edge') ? 'Edge' : 'Chrome';
}
