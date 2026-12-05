// @ts-check
// The background script: relays a Lookup, and a request for More of one, from the page
// to the tray app, and the answer back to the page piece by piece. It also passes on how
// long the reader waited.

import { explain, more, reportTiming } from './tray-client.js';

chrome.runtime.onConnect.addListener((port) => {
  if (port.name !== 'lookup' && port.name !== 'more') return;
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
    if (message?.type === 'more') {
      if (typeof message.lookupId === 'string') more(message.lookupId, pass, panelClosed.signal);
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
