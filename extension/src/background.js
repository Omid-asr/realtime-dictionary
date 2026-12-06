// @ts-check
// The background script: relays a Lookup, a request for More or for another meaning of
// one, and a Translation, from the page to the tray app, and the answer back to the page
// piece by piece.
// It also passes on how long the reader waited, and keeps every page's copy of the tray
// app's settings that the pages follow.

import { anotherMeaning, asPanelPosition, changeSettings, explain, more, readSettings, reportTiming, translate } from './tray-client.js';

/** @typedef {import('./tray-client.js').PageSettings} PageSettings */
/** @typedef {import('./tray-client.js').PageSettingsChange} PageSettingsChange */

/** What the page can ask of a saved Lookup, by the name of its channel and the type of its message. */
const ASKED_OF_SAVED_LOOKUP = /** @type {const} */ ({ more, 'another-meaning': anotherMeaning });

/** Where every page finds its copy of the settings (see content/settings.js). */
const SETTINGS_KEY = 'settings';

/** Where a change made on a page waits while the tray app isn't running, to be sent when it next answers. */
const PENDING_KEY = 'settingsPending';

/**
 * Where the pages kept the place the reader left the panel, before the tray app kept it.
 * What is found there is handed to the app once, and the key is removed.
 */
const POSITION_KEPT_BEFORE_KEY = 'panelPosition';

/** The settings as the tray app has them at first, before it has said otherwise. @type {PageSettings} */
const FIRST_SETTINGS = {
  paused: false, doubleClick: false, dictionaryMode: false, explanationLanguage: 'Persian', textSize: 'medium', sitesOff: [],
  panelPosition: null,
};

chrome.runtime.onConnect.addListener((port) => {
  if (port.name !== 'lookup' && port.name !== 'translate' && !Object.hasOwn(ASKED_OF_SAVED_LOOKUP, port.name)) return;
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
      // The page's host, as the browser names it, lets the app check that the site isn't off since.
      if (typeof message.lookupId === 'string') ask({ lookupId: message.lookupId, site: hostOf(port.sender) }, pass, panelClosed.signal);
      return;
    }
    if (message?.type === 'translate' && message.request && typeof message.request === 'object') {
      // The page around the content script isn't trusted: only the known fields go on.
      const { text, pageTitle, pageUrl, site } = message.request;
      translate({ text, pageTitle, pageUrl, site, browser: browserName() }, pass, panelClosed.signal);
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

// A page asks for the settings again (its tab gained focus), changes Dictionary Mode (Ctrl
// twice), leaves the panel somewhere with the mouse, or turns the dictionary off on its own
// website ("Turn off on this site").
chrome.runtime.onMessage.addListener((message, sender) => {
  /** @type {PageSettingsChange | null} */
  let change = null;
  if (message?.type === 'settings') {
    settingsWork = settingsWork.then(keepSettingsFromTray).catch(() => {});
  } else if (message?.type === 'change-settings') {
    // The page around the content script isn't trusted: only a known change goes on.
    const dictionaryMode = message.change?.dictionaryMode;
    const panelPosition = asPanelPosition(message.change?.panelPosition);
    if (typeof dictionaryMode === 'boolean') change = { dictionaryMode };
    if (panelPosition) change = { ...change, panelPosition };
  } else if (message?.type === 'turn-off-site' && hostOf(sender)) {
    // The page's own site, as the browser names the sender: a page can turn off no other.
    change = { turnOffSites: [siteOf(hostOf(sender))] };
  }
  if (change) {
    const asked = change;
    settingsWork = settingsWork.then(() => keepChange(asked)).catch(() => {});
  }
  return false;
});

/**
 * Reads the settings from the tray app and keeps them for every page. A change made on a
 * page while the app wasn't running is sent first, so that the app's older settings don't
 * undo it. When the app isn't running, the copy stays as it was.
 */
async function keepSettingsFromTray() {
  const { [PENDING_KEY]: pending } = await chrome.storage.local.get(PENDING_KEY);
  if (isChange(pending)) {
    await sendChange(pending);
    return;
  }
  const read = await readSettings();
  if (!read) return;
  // A place the pages kept themselves, from before the app kept it, goes to the app once,
  // unless the app has one already.
  const { [POSITION_KEPT_BEFORE_KEY]: keptBefore } = await chrome.storage.local.get(POSITION_KEPT_BEFORE_KEY);
  const leftBefore = read.panelPosition ? null : asPanelPosition(keptBefore);
  if (leftBefore) await keepChange({ panelPosition: leftBefore });
  else await keepSettings(read);
  if (keptBefore !== undefined) await chrome.storage.local.remove(POSITION_KEPT_BEFORE_KEY);
}

/**
 * Keeps a change made on a page for every page at once, then tells the tray app, and keeps
 * what the app answers. When the app isn't running, the change waits, with any made before
 * it that waits too, to be sent when the app next answers.
 *
 * @param {PageSettingsChange} change
 */
async function keepChange(change) {
  const { [SETTINGS_KEY]: kept, [PENDING_KEY]: pending } = await chrome.storage.local.get([SETTINGS_KEY, PENDING_KEY]);
  // Nothing kept yet, or kept before there were sites turned off or a place for the panel:
  // the app's first settings.
  /** @type {PageSettings} */
  const before = { ...FIRST_SETTINGS, ...(kept ?? {}) };
  await keepSettings({
    ...before,
    dictionaryMode: change.dictionaryMode ?? before.dictionaryMode,
    sitesOff: [...before.sitesOff, ...(change.turnOffSites ?? [])],
    panelPosition: change.panelPosition ?? before.panelPosition,
  });
  const waiting = isChange(pending) ? together(pending, change) : change;
  await chrome.storage.local.set({ [PENDING_KEY]: waiting });
  await sendChange(waiting);
}

/**
 * Tells the tray app of a change made on a page. Once the app has it, the change no longer
 * waits, and what the app answers is kept.
 *
 * @param {PageSettingsChange} change
 */
async function sendChange(change) {
  const answered = await changeSettings(change);
  if (!answered) return;
  await chrome.storage.local.remove(PENDING_KEY);
  await keepSettings(answered);
}

/**
 * Whether what waits in the storage is a change made on a page.
 *
 * @param {unknown} kept
 * @returns {kept is PageSettingsChange}
 */
function isChange(kept) {
  if (!kept || typeof kept !== 'object') return false;
  const { dictionaryMode, turnOffSites, panelPosition } = /** @type {Record<string, unknown>} */ (kept);
  return typeof dictionaryMode === 'boolean'
    || (Array.isArray(turnOffSites) && turnOffSites.length > 0 && turnOffSites.every((site) => typeof site === 'string'))
    || asPanelPosition(panelPosition) !== null;
}

/**
 * Two changes made on pages as one: the later Dictionary Mode, the sites of both, and the
 * place the panel was left last.
 *
 * @param {PageSettingsChange} earlier
 * @param {PageSettingsChange} later
 * @returns {PageSettingsChange}
 */
function together(earlier, later) {
  const dictionaryMode = later.dictionaryMode ?? earlier.dictionaryMode;
  const turnOffSites = [...(earlier.turnOffSites ?? []), ...(later.turnOffSites ?? [])];
  const panelPosition = later.panelPosition ?? earlier.panelPosition;
  return {
    ...(dictionaryMode === undefined ? {} : { dictionaryMode }),
    ...(turnOffSites.length > 0 ? { turnOffSites } : {}),
    ...(panelPosition === undefined ? {} : { panelPosition }),
  };
}

/** @param {PageSettings} settings */
async function keepSettings({ paused, doubleClick, dictionaryMode, explanationLanguage, textSize, sitesOff, panelPosition }) {
  await chrome.storage.local.set({
    [SETTINGS_KEY]: { paused, doubleClick, dictionaryMode, explanationLanguage, textSize, sitesOff, panelPosition },
  });
}

/**
 * The host of the page a message or a channel came from, as the browser names it, without
 * a dot at its end; '' when there is none.
 *
 * @param {chrome.runtime.MessageSender | undefined} sender
 */
function hostOf(sender) {
  try {
    return sender?.url ? new URL(sender.url).hostname.replace(/\.$/, '') : '';
  } catch {
    return '';
  }
}

/**
 * The site a host is on, as the tray app names it (SitesOff.SiteOf): without "www." when
 * what follows is still a website's name ("www.com" stays). A page names it the same way
 * (thisSite in content/settings.js).
 *
 * @param {string} host  In lower case, as the browser gives it.
 */
function siteOf(host) {
  return host.startsWith('www.') && host.indexOf('.', 4) > 0 ? host.slice(4) : host;
}

/** Chrome or Edge: saved with each Lookup as the app it was read in. */
function browserName() {
  /** @type {{ brands?: { brand: string }[] } | undefined} */
  const data = /** @type {any} */ (navigator).userAgentData;
  return data?.brands?.some((entry) => entry.brand === 'Microsoft Edge') ? 'Edge' : 'Chrome';
}
