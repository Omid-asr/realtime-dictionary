// @ts-check
// Talks to the tray app on this PC: finds its port, sends Explain, Translate, More and
// Another meaning, reads the reply as it arrives, reports how long the reader waited, and reads
// and changes the settings that the pages follow. Only the background script
// uses this; a page never calls the tray app.

/** The ports the tray app may listen on. It takes the first free one. */
export const TRAY_PORTS = [47613, 47631, 47659, 48213, 48227];
const APP_NAME = 'RealtimeDictionary';
const HEALTH_TIMEOUT_MS = 1000;
const REPORT_TIMEOUT_MS = 5000;

/** Farther than any screen reaches, in pixels: no place in a window is farther from its edges. */
const FARTHEST_PX = 100_000;

/** The port where the tray app answered, while this background script lives. @type {number | null} */
let trayPort = null;

/**
 * A reply event: a start, a labelled line (or the next piece of one), a restart (the
 * answer begins again from its first line), an end, or a notice.
 * @typedef {{ type: string, label?: string, text?: string, shown?: string, spans?: [number, number][], kind?: string, repeat?: boolean, language?: string, saved?: boolean, lookupId?: string }} ReplyEvent
 */

/**
 * Sends Explain to the tray app and hands over each event of the reply as it arrives.
 * When no Explanation can come, the one event is a notice saying why.
 *
 * @param {object} request
 * @param {(event: ReplyEvent) => void} onEvent
 * @param {AbortSignal} signal  Aborted when the panel closes.
 */
export function explain(request, onEvent, signal) {
  return ask('/explain', request, onEvent, signal);
}

/**
 * Sends Translate to the tray app: the text the reader selected, and where it was read.
 * The reply arrives like that of Explain: a start, the Translation in pieces as the next
 * pieces of its one line, and an end that is never saved; or one notice, `too-long` among
 * them for a text longer than one Translation takes.
 *
 * @param {{ text: unknown, pageTitle: unknown, pageUrl: unknown, site: unknown, browser: string }} request
 * @param {(event: ReplyEvent) => void} onEvent
 * @param {AbortSignal} signal  Aborted when the panel closes; the tray app still lets the call finish.
 */
export function translate(request, onEvent, signal) {
  return ask('/translate', request, onEvent, signal);
}

/**
 * What the page asks of a saved Lookup: which Lookup, and the host of the page the panel
 * is on, where the reader may have turned the dictionary off since.
 * @typedef {{ lookupId: string, site: string }} SavedLookupRequest
 */

/**
 * Asks the tray app for More of a saved Lookup: one Example, and Details when there are
 * any. The reply arrives like that of Explain.
 *
 * @param {SavedLookupRequest} request
 * @param {(event: ReplyEvent) => void} onEvent
 * @param {AbortSignal} signal  Aborted when the panel closes.
 */
export function more(request, onEvent, signal) {
  return ask('/more', request, onEvent, signal);
}

/**
 * Asks the tray app for another meaning of a saved Lookup: the reader rejected the answer
 * it shows. The reply arrives like that of Explain, and is a new Explanation, or one
 * line under the label NO OTHER READING.
 *
 * @param {SavedLookupRequest} request
 * @param {(event: ReplyEvent) => void} onEvent
 * @param {AbortSignal} signal  Aborted when the panel closes.
 */
export function anotherMeaning(request, onEvent, signal) {
  return ask('/another-meaning', request, onEvent, signal);
}

/**
 * Posts a request to the tray app and hands over each event of the reply as it arrives.
 * When no answer can come, the one event is a notice saying why.
 *
 * @param {'/explain' | '/translate' | '/more' | '/another-meaning'} path
 * @param {object} request
 * @param {(event: ReplyEvent) => void} onEvent
 * @param {AbortSignal} signal
 */
async function ask(path, request, onEvent, signal) {
  // Once the reply has said how it ends, nothing that goes wrong after it changes the answer.
  let finished = false;
  try {
    const reply = await send(path, request, signal);
    if (!reply) return onEvent({ type: 'notice', kind: 'app-not-running' });
    if (!reply.ok || !reply.body) return onEvent({ type: 'notice', kind: 'failed' });

    let unread = '';
    const reader = reply.body.pipeThrough(new TextDecoderStream()).getReader();
    for (;;) {
      const { done, value } = await reader.read();
      if (done) break;
      unread += value;
      const lines = unread.split('\n');
      unread = lines.pop() ?? '';
      for (const line of lines) {
        if (!line.trim()) continue;
        /** @type {ReplyEvent} */
        const event = JSON.parse(line);
        finished ||= event.type === 'end' || event.type === 'notice';
        onEvent(event);
      }
    }
    if (!finished) onEvent({ type: 'notice', kind: 'failed' });
  } catch {
    if (!signal.aborted && !finished) onEvent({ type: 'notice', kind: 'failed' });
  }
}

/**
 * The tray app's settings that the pages follow: those that change how a Lookup starts,
 * the language and text size of the panel, the websites the reader turned the dictionary
 * off on, and where the reader left the panel (null: it finds its own place).
 * @typedef {{
 *   paused: boolean, doubleClick: boolean, dictionaryMode: boolean,
 *   explanationLanguage: 'Persian' | 'English', textSize: 'small' | 'medium' | 'large',
 *   sitesOff: string[], panelPosition: PanelPosition | null,
 * }} PageSettings
 */

/**
 * Where the reader left the panel in the window: by the side edge it was nearer to, how far
 * from that edge and from the top.
 * @typedef {{ side: 'left' | 'right', inset: number, top: number }} PanelPosition
 */

/**
 * A change made on the pages: Dictionary Mode turned on or off (Ctrl twice), the sites of
 * the pages where the reader clicked "Turn off on this site", and where the reader last left
 * the panel.
 * @typedef {{ dictionaryMode?: boolean, turnOffSites?: string[], panelPosition?: PanelPosition }} PageSettingsChange
 */

/**
 * The tray app's settings that the pages follow, or null when the app can't be reached or
 * answers with something else.
 *
 * @returns {Promise<PageSettings | null>}
 */
export function readSettings() {
  return askForSettings('/settings', {});
}

/**
 * Tells the tray app of a change made on the pages, and gives back its settings after; null
 * when the app can't be reached.
 *
 * @param {PageSettingsChange} change
 */
export function changeSettings(change) {
  return askForSettings('/settings/change', change);
}

/**
 * @param {string} path
 * @param {object} request
 * @returns {Promise<PageSettings | null>}
 */
async function askForSettings(path, request) {
  try {
    const reply = await send(path, request, AbortSignal.timeout(REPORT_TIMEOUT_MS));
    if (!reply?.ok) return null;
    const { paused, doubleClick, dictionaryMode, explanationLanguage, textSize, sitesOff, panelPosition } = await reply.json();
    if (typeof paused !== 'boolean' || typeof doubleClick !== 'boolean' || typeof dictionaryMode !== 'boolean') return null;
    return {
      paused, doubleClick, dictionaryMode,
      explanationLanguage: explanationLanguage === 'English' ? 'English' : 'Persian',
      textSize: textSize === 'small' || textSize === 'large' ? textSize : 'medium',
      sitesOff: Array.isArray(sitesOff) ? sitesOff.filter((site) => typeof site === 'string') : [],
      panelPosition: asPanelPosition(panelPosition),
    };
  } catch {
    return null;
  }
}

/**
 * What was given, if it is a place in a window: a side, and two distances a window can
 * have. Null otherwise. The pages and the tray app check it the same way (asPanelPosition
 * in content/panel-position.js, PanelPosition.IsPlace).
 *
 * @param {unknown} given
 * @returns {PanelPosition | null}
 */
export function asPanelPosition(given) {
  if (!given || typeof given !== 'object') return null;
  const { side, inset, top } = /** @type {Record<string, unknown>} */ (given);
  /** @param {unknown} pixels */
  const isDistance = (pixels) => typeof pixels === 'number' && Number.isFinite(pixels) && pixels >= 0 && pixels <= FARTHEST_PX;
  if ((side !== 'left' && side !== 'right') || !isDistance(inset) || !isDistance(top)) return null;
  return { side, inset: /** @type {number} */ (inset), top: /** @type {number} */ (top) };
}

/**
 * Tells the tray app how long the reader waited for a saved Lookup. Nothing the reader
 * sees depends on it, so a report that can't be delivered is dropped.
 *
 * @param {{ lookupId: string, firstWordsMs: number, firstViewMs: number }} report
 */
export async function reportTiming(report) {
  try {
    const port = trayPort ?? await findTray();
    if (port === null) return;
    await fetch(`http://127.0.0.1:${port}/timing`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(report),
      signal: AbortSignal.timeout(REPORT_TIMEOUT_MS),
    });
  } catch {
    // The tray app was closed just now. The Lookup is saved; only its times are missing.
  }
}

/**
 * Posts a request to the tray app, looking for it again once if it is no longer where
 * it was: nothing answers there, or another program does. Returns null when the tray
 * app can't be found.
 *
 * @param {string} path
 * @param {object} request
 * @param {AbortSignal} signal
 */
async function send(path, request, signal) {
  for (const lookAgain of [false, true]) {
    if (lookAgain) trayPort = null;
    const port = trayPort ?? await findTray();
    if (port === null) return null;
    try {
      const reply = await fetch(`http://127.0.0.1:${port}${path}`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(request),
        signal,
      });
      if (reply.ok || lookAgain) return reply;
    } catch (error) {
      if (signal.aborted) throw error;
      // Nothing answered there any more: the tray app was closed, or restarted on another port.
    }
  }
  return null;
}

/** Finds the port where the tray app answers its health check with its own name. */
async function findTray() {
  const { trayPort: remembered } = await chrome.storage.local.get('trayPort');
  if (typeof remembered === 'number' && await isTray(remembered)) return trayPort = remembered;
  try {
    // All ports at once: a port where nothing listens can take a second to say so.
    trayPort = await Promise.any(TRAY_PORTS.map(async (port) => {
      if (!await isTray(port)) throw new Error('not the tray app');
      return port;
    }));
  } catch {
    return null;
  }
  await chrome.storage.local.set({ trayPort });
  return trayPort;
}

/** @param {number} port */
async function isTray(port) {
  try {
    // A POST, so that the browser names the extension as the origin; it doesn't on a GET.
    const reply = await fetch(`http://127.0.0.1:${port}/health`, { method: 'POST', signal: AbortSignal.timeout(HEALTH_TIMEOUT_MS) });
    return reply.ok && (await reply.json()).app === APP_NAME;
  } catch {
    return false;
  }
}
