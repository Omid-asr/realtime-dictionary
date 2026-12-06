// @ts-check
// This page's copy of the tray app's settings that change how a Lookup starts: Pause, and
// the two extra ways in, double-click and Dictionary Mode. The background script keeps the
// copy for every page in the browser's storage for the extension; this script asks it to
// read the settings from the tray app again whenever this tab gains focus, so a switch
// changed in the app reaches the page then. Pressing Ctrl twice changes Dictionary Mode
// here at once, and in the app.

const SETTINGS_KEY = 'settings';

/** @typedef {{ paused: boolean, doubleClick: boolean, dictionaryMode: boolean }} LookupSettings */

/** The settings as this page knows them; all off until the app has said otherwise. @type {LookupSettings} */
let settings = { paused: false, doubleClick: false, dictionaryMode: false };

/** Called with the settings after each change of the copy. @type {((settings: LookupSettings) => void)[]} */
const settingsListeners = [];

/**
 * What was kept or answered, if it is the settings.
 *
 * @param {unknown} given
 * @returns {LookupSettings | null}
 */
function asSettings(given) {
  if (!given || typeof given !== 'object') return null;
  const { paused, doubleClick, dictionaryMode } = /** @type {Record<string, unknown>} */ (given);
  if (typeof paused !== 'boolean' || typeof doubleClick !== 'boolean' || typeof dictionaryMode !== 'boolean') return null;
  return { paused, doubleClick, dictionaryMode };
}

/** @param {unknown} given */
function takeSettings(given) {
  const next = asSettings(given);
  if (!next || (next.paused === settings.paused && next.doubleClick === settings.doubleClick
    && next.dictionaryMode === settings.dictionaryMode)) return;
  settings = next;
  for (const listener of settingsListeners) listener(settings);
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
  try {
    chrome.runtime.sendMessage({ type: 'settings' }).catch(() => {});
  } catch {
    // Cut off from the extension: there is no one to ask.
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
  try {
    chrome.runtime.sendMessage({ type: 'change-settings', change: { dictionaryMode: on } }).catch(() => {});
  } catch {
    return false;
  }
  takeSettings({ ...settings, dictionaryMode: on });
  return true;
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
