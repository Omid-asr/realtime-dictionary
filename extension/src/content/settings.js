// @ts-check
// This page's copy of the tray app's settings that change how a Lookup starts and how its
// panel speaks: Pause, the two extra ways in (double-click and Dictionary Mode), the
// Explanation Language, the text size, and the websites the reader turned the dictionary
// off on. The background script keeps the copy for every page in the browser's storage for
// the extension; this script asks it to read the settings from the tray app again whenever
// this tab gains focus, so a setting changed in the app reaches the page then. Pressing
// Ctrl twice changes Dictionary Mode, and "Turn off on this site" turns this page's website
// off, here at once and in the app.

const SETTINGS_KEY = 'settings';

/**
 * The tray app's settings that the pages follow (ExplanationLanguage and TextSize are in panel.js).
 * @typedef {{
 *   paused: boolean, doubleClick: boolean, dictionaryMode: boolean,
 *   explanationLanguage: ExplanationLanguage, textSize: TextSize, sitesOff: string[],
 * }} PageSettings
 */

/** The settings as this page knows them; as the app has them at first until it has said otherwise. @type {PageSettings} */
let settings = {
  paused: false, doubleClick: false, dictionaryMode: false, explanationLanguage: 'Persian', textSize: 'medium', sitesOff: [],
};

/** Called with the settings after each change of the copy. @type {((settings: PageSettings) => void)[]} */
const settingsListeners = [];

/**
 * What was kept or answered, if it is the settings.
 *
 * @param {unknown} given
 * @returns {PageSettings | null}
 */
function asSettings(given) {
  if (!given || typeof given !== 'object') return null;
  const { paused, doubleClick, dictionaryMode, explanationLanguage, textSize, sitesOff } = /** @type {Record<string, unknown>} */ (given);
  if (typeof paused !== 'boolean' || typeof doubleClick !== 'boolean' || typeof dictionaryMode !== 'boolean') return null;
  return {
    paused, doubleClick, dictionaryMode,
    // A copy kept before these were settings has none of them: the app's first choices.
    explanationLanguage: explanationLanguage === 'English' ? 'English' : 'Persian',
    textSize: textSize === 'small' || textSize === 'large' ? textSize : 'medium',
    sitesOff: Array.isArray(sitesOff) ? sitesOff.filter((site) => typeof site === 'string') : [],
  };
}

/** @param {unknown} given */
function takeSettings(given) {
  const next = asSettings(given);
  if (!next || (next.paused === settings.paused && next.doubleClick === settings.doubleClick
    && next.dictionaryMode === settings.dictionaryMode && next.explanationLanguage === settings.explanationLanguage
    && next.textSize === settings.textSize && next.sitesOff.join(' ') === settings.sitesOff.join(' '))) return;
  settings = next;
  for (const listener of settingsListeners) listener(settings);
}

/**
 * Whether the reader turned the dictionary off on this page's website: its host is one of
 * the sites turned off, or is under one ("example.com" covers "www.example.com" and
 * "news.example.com"). The tray app compares them the same way (SitesOff.cs).
 */
function isSiteOff() {
  const host = thisHost();
  return settings.sitesOff.some((site) => host === site || host.endsWith(`.${site}`));
}

/** This page's host as the sites turned off are compared with it: in lower case, without a dot at its end. */
function thisHost() {
  return location.hostname.toLowerCase().replace(/\.$/, '');
}

/**
 * The site this page is on, as the tray app names it (SitesOff.SiteOf): its host without
 * "www." when what follows is still a website's name ("www.com" stays). The background
 * script names it the same way (siteOf in background.js).
 */
function thisSite() {
  const host = thisHost();
  return host.startsWith('www.') && host.indexOf('.', 4) > 0 ? host.slice(4) : host;
}

/**
 * Whether this page's copy of the extension's script was cut off from the extension: it
 * was reloaded or removed while the page stayed open. Its storage then tells of no change,
 * and nothing it asks can be answered, so double-click and Dictionary Mode start nothing
 * until the page is loaded again.
 */
function isCutOff() {
  return !chrome.runtime?.id;
}

/**
 * Asks the background script to read the settings from the tray app again. What the app
 * answers comes back through the storage, to every page. When the app isn't running, the
 * copy stays as it was.
 */
function refreshSettings() {
  tellBackground({ type: 'settings' });
}

/**
 * Sends a message to the background script, which answers through the storage. False when
 * this page was cut off from the extension: there is no one to tell.
 *
 * @param {object} message
 */
function tellBackground(message) {
  try {
    chrome.runtime.sendMessage(message).catch(() => {});
    return true;
  } catch {
    return false;
  }
}

/**
 * Turns Dictionary Mode on or off: on this page at once, and through the background
 * script on every other page and in the app. False when this page was cut off from the
 * extension, and nothing changed.
 *
 * @param {boolean} on
 */
function changeDictionaryMode(on) {
  if (!tellBackground({ type: 'change-settings', change: { dictionaryMode: on } })) return false;
  takeSettings({ ...settings, dictionaryMode: on });
  return true;
}

/**
 * Turns the dictionary off on this page's website: on this page at once, and through the
 * background script on every other page of it and in the app. When this page was cut off
 * from the extension, only this page stops.
 */
function turnOffThisSite() {
  tellBackground({ type: 'turn-off-site' });
  takeSettings({ ...settings, sitesOff: [...settings.sitesOff, thisSite()] });
}

chrome.storage.local.get(SETTINGS_KEY).then((kept) => takeSettings(kept[SETTINGS_KEY])).catch(() => {});

// A change the background script kept: read from the app, or made on another page.
chrome.storage.onChanged.addListener((changes, area) => {
  if (area === 'local' && SETTINGS_KEY in changes) takeSettings(changes[SETTINGS_KEY].newValue);
});

refreshSettings();
window.addEventListener('focus', refreshSettings);
document.addEventListener('visibilitychange', () => {
  if (document.visibilityState === 'visible') refreshSettings();
});
