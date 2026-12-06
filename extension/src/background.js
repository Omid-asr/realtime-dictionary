// @ts-check
// The background script: relays a Lookup, and a request for More or for another meaning
// of one, from the page to the tray app, and the answer back to the page piece by piece.
// It also passes on how long the reader waited, and keeps every page's copy of the tray
// app's settings that the pages follow.

import { anotherMeaning, changeSettings, explain, more, readSettings, reportTiming } from './tray-client.js';

/** What the page can ask of a saved Lookup, by the name of its channel and the type of its message. */
const ASKED_OF_SAVED_LOOKUP = /** @type {const} */ ({ more, 'another-meaning': anotherMeaning });

/** Where every page finds its copy of the settings (see content/settings.js). */
const SETTINGS_KEY = 'settings';

/** Where a change made on a page waits while the tray app isn't running, to be sent when it next answers. */
const PENDING_KEY = 'settingsPending';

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

/** The settings work in the order it was asked for, so that an older answer never overwrites a newer change. */
let settingsWork = Promise.resolve();

// A page asks for the settings again (its tab gained focus), or changes Dictionary Mode (Ctrl twice).
chrome.runtime.onMessage.addListener((message) => {
  if (message?.type === 'settings') {
    settingsWork = settingsWork.then(keepSettingsFromTray).catch(() => {});
  } else if (message?.type === 'change-settings' && typeof message.change?.dictionaryMode === 'boolean') {
    // Only Dictionary Mode can be changed from a page.
    const change = { dictionaryMode: message.change.dictionaryMode };
    settingsWork = settingsWork.then(() => keepChange(change)).catch(() => {});
  }
  return false;
});

/**
 * Reads the settings from the tray app and keeps them for every page. A change made on a
 * page while the app wasn't running is sent first, so that the app's older settings don't
 * undo it. When the app isn't running, the copy stays as it was.
 */
async function keepSettingsFromTray() {
  const { [PENDING_KEY]: pending } = /** @type {{ [PENDING_KEY]?: { dictionaryMode?: unknown } }} */ (
    await chrome.storage.local.get(PENDING_KEY));
  if (typeof pending?.dictionaryMode === 'boolean') {
    await sendChange({ dictionaryMode: pending.dictionaryMode });
    return;
  }
  const read = await readSettings();
  if (read) await keepSettings(read);
}

/**
 * Keeps a change made on a page for every page at once, then tells the tray app, and keeps
 * what the app answers. When the app isn't running, the change waits to be sent when the
 * app next answers.
 *
 * @param {{ dictionaryMode: boolean }} change
 */
async function keepChange(change) {
  const { [SETTINGS_KEY]: kept } = await chrome.storage.local.get(SETTINGS_KEY);
  // Nothing kept yet: the app's first settings.
  await keepSettings({
    paused: false, doubleClick: false, explanationLanguage: 'Persian', textSize: 'medium', ...(kept ?? {}), ...change,
  });
  await chrome.storage.local.set({ [PENDING_KEY]: change });
  await sendChange(change);
}

/**
 * Tells the tray app of a change made on a page. Once the app has it, the change no longer
 * waits, and what the app answers is kept.
 *
 * @param {{ dictionaryMode: boolean }} change
 */
async function sendChange(change) {
  const answered = await changeSettings(change);
  if (!answered) return;
  await chrome.storage.local.remove(PENDING_KEY);
  await keepSettings(answered);
}

/** @param {import('./tray-client.js').PageSettings} settings */
async function keepSettings({ paused, doubleClick, dictionaryMode, explanationLanguage, textSize }) {
  await chrome.storage.local.set({ [SETTINGS_KEY]: { paused, doubleClick, dictionaryMode, explanationLanguage, textSize } });
}

/** Chrome or Edge: saved with each Lookup as the app it was read in. */
function browserName() {
  /** @type {{ brands?: { brand: string }[] } | undefined} */
  const data = /** @type {any} */ (navigator).userAgentData;
  return data?.brands?.some((entry) => entry.brand === 'Microsoft Edge') ? 'Edge' : 'Chrome';
}
