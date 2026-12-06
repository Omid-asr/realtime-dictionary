// @ts-check
import http from 'node:http';
import { TRAY_PORTS, asPanelPosition } from '../../src/tray-client.js';

/** The extension's fixed id, set by the key in its manifest. */
export const EXTENSION_ORIGIN = 'chrome-extension://kloojoojffigcbojihlednpkajhpodkk';

/** The id the tray app gives the saved Lookup of the reply below. */
export const TURNED_DOWN_ID = '01a2474f-9f8a-7b3c-8d4e-5f6071829304';

/**
 * The reply the tray app streams for "They offered him the job, but he turned it down."
 * (pointed word: "down"), as recorded in the Meaning quality test. Long lines come in pieces.
 * The tray app adds where the HIGHLIGHT words are in the sentence, and the kind in Persian.
 */
export const TURNED_DOWN = [
  { type: 'start', repeat: false, language: 'Persian' },
  { type: 'line', label: 'EXPRESSION', text: 'turned it down — turn (something) down' },
  { type: 'line', label: 'HIGHLIGHT', text: 'turned | down', spans: [[33, 6], [43, 4]] },
  { type: 'line', label: 'PRONUNCIATION', text: '/ˌtɜːn ˈdaʊn/' },
  { type: 'line', label: 'KIND', text: 'phrasal verb', shown: 'فعل عبارتی' },
  { type: 'line', label: 'MEANING', text: 'پیشنهاد یا درخواستی را قبول نکردن' },
  { type: 'line', label: 'MEANING', text: ' و رد کردن (معمولاً مؤدبانه ولی قاطع).' },
  { type: 'line', label: 'EQUIVALENTS', text: '«رد کردن»، «قبول نکردن»' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/**
 * The reply the tray app streams to More for that Lookup: one Example, where the
 * Expression's words are in it, and its Persian version.
 */
export const TURNED_DOWN_MORE = [
  { type: 'start', repeat: false, language: 'Persian' },
  { type: 'line', label: 'EXAMPLE', text: 'She applied for the loan twice, but the bank turned her down both times.', spans: [[45, 6], [56, 4]] },
  { type: 'line', label: 'TRANSLATION', text: '«دو بار درخواست وام داد، ولی بانک' },
  { type: 'line', label: 'TRANSLATION', text: ' هر دو بار درخواستش را رد کرد.»' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/**
 * The reply the tray app streams to Another meaning for that Lookup: the next most
 * likely reading, "down" by itself. The Lookup keeps its id.
 */
export const DOWN_ALONE = [
  { type: 'start', repeat: false, language: 'Persian' },
  { type: 'line', label: 'EXPRESSION', text: 'down — down' },
  { type: 'line', label: 'HIGHLIGHT', text: 'down', spans: [[43, 4]] },
  { type: 'line', label: 'PRONUNCIATION', text: '/daʊn/' },
  { type: 'line', label: 'KIND', text: 'word', shown: 'کلمه' },
  { type: 'line', label: 'MEANING', text: 'به سمتِ' },
  { type: 'line', label: 'MEANING', text: ' پایین.' },
  { type: 'line', label: 'EQUIVALENTS', text: '«پایین»' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/** The reply the tray app streams to Another meaning when the sentence allows no other reading. */
export const NO_OTHER_READING = [
  { type: 'start', repeat: false, language: 'Persian' },
  { type: 'line', label: 'NO OTHER READING', text: 'در این جمله فقط همین معنی ممکن است.' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/**
 * The reply the tray app streams for the same Lookup with English chosen as the
 * Explanation Language: no Persian equivalents, and the kind as it is written.
 */
export const TURNED_DOWN_IN_ENGLISH = [
  { type: 'start', repeat: false, language: 'English' },
  { type: 'line', label: 'EXPRESSION', text: 'turned it down — turn (something) down' },
  { type: 'line', label: 'HIGHLIGHT', text: 'turned | down', spans: [[33, 6], [43, 4]] },
  { type: 'line', label: 'PRONUNCIATION', text: '/ˌtɜːn ˈdaʊn/' },
  { type: 'line', label: 'KIND', text: 'phrasal verb', shown: 'phrasal verb' },
  { type: 'line', label: 'MEANING', text: 'To refuse an offer or request, often politely' },
  { type: 'line', label: 'MEANING', text: ' but firmly.' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/** The reply the tray app streams to More for the English Lookup: the Example, and a warning that matters. */
export const TURNED_DOWN_IN_ENGLISH_MORE = [
  { type: 'start', repeat: false, language: 'English' },
  { type: 'line', label: 'EXAMPLE', text: 'She applied for the loan twice, but the bank turned her down both times.', spans: [[45, 6], [56, 4]] },
  { type: 'line', label: 'WATCH OUT', text: 'Used of people and offers, not of a volume: "turn the music down" is another sense.' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/**
 * The reply the tray app streams to Translate for "They offered him the job, but he turned
 * it down.": the Persian as the next pieces of one line, and an end that is not saved.
 */
export const OFFER_IN_PERSIAN = [
  { type: 'start', repeat: false, language: 'Persian' },
  { type: 'line', label: 'IN PERSIAN', text: 'کار را به او پیشنهاد دادند،' },
  { type: 'line', label: 'IN PERSIAN', text: ' ولی او قبول نکرد.' },
  { type: 'end', saved: false },
];

/** The reply to Translate for two paragraphs: an empty line between them, in the middle of a piece. */
export const TWO_PARAGRAPHS_IN_PERSIAN = [
  { type: 'start', repeat: false, language: 'Persian' },
  { type: 'line', label: 'IN PERSIAN', text: 'دنیل ماه‌ها منتظر آن تماس مانده بود. کار را به او پیشنهاد دادند،' },
  { type: 'line', label: 'IN PERSIAN', text: ' ولی او قبول نکرد. هیچ‌کس نفهمید چرا.\n\nآقای کارتر گفت این نقشه' },
  { type: 'line', label: 'IN PERSIAN', text: ' بعید است بگیرد، یعنی قمار است. آن زن موافق نبود.' },
  { type: 'end', saved: false },
];

/**
 * A reply to play back: its events, the one before which it waits to be released, and
 * whether the connection breaks after the last one in place of a proper end.
 * @typedef {{ events: object[], holdBefore: number, released: Promise<void>, breaksOff?: boolean }} Script
 */

/** @returns {Script} */
const whole = (/** @type {object[]} */ events) => ({ events, holdBefore: -1, released: Promise.resolve() });

/** How long the fake waits for its last event to reach the browser before it breaks the connection. */
const BREAK_OFF_AFTER_MS = 200;

/**
 * @param {object[]} events
 * @param {number} holdBefore
 * @returns {[Script, () => void]}  The script, and the function that releases what it holds back.
 */
function held(events, holdBefore) {
  /** @type {() => void} */
  let release = () => {};
  const released = new Promise((resolve) => { release = () => resolve(undefined); });
  return [{ events, holdBefore, released }, release];
}

/**
 * A small stand-in for the tray app. It answers the health check with the app's name,
 * records what the extension sends, plays back a scripted reply to Explain, to More, to
 * Another meaning and to Translate, and keeps the settings that the pages follow. The
 * replies are as the tray app sends them: a saved Lookup ends with its id.
 *
 * @param {{ port?: number }} [options]
 */
export async function startFakeTray({ port = TRAY_PORTS[1] } = {}) {
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const explains = [];
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const translates = [];
  /** @type {string[]} */
  const repliesCutShort = [];
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const mores = [];
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const anothers = [];
  /** @type {http.IncomingHttpHeaders[]} */
  const healthChecks = [];
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const timings = [];
  /** @type {http.IncomingHttpHeaders[]} */
  const settingsReads = [];
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const settingsChanges = [];
  /**
   * The settings the pages follow, as the app keeps them: the switches all off at first, a
   * Persian panel at the medium text size, no site turned off, and no place where the reader
   * left the panel.
   * @type {{
   *   paused: boolean, doubleClick: boolean, dictionaryMode: boolean, explanationLanguage: string, textSize: string, sitesOff: string[],
   *   panelPosition: { side: string, inset: number, top: number } | null,
   * }}
   */
  const settings = {
    paused: false, doubleClick: false, dictionaryMode: false, explanationLanguage: 'Persian', textSize: 'medium', sitesOff: [],
    panelPosition: null,
  };
  let explainScript = whole(TURNED_DOWN);
  let moreScript = whole(TURNED_DOWN_MORE);
  let anotherScript = whole(DOWN_ALONE);
  let translateScript = whole(OFFER_IN_PERSIAN);

  /** Reads the request, notes it, and plays the script back as the reply. */
  const play = async (
    /** @type {http.IncomingMessage} */ request, /** @type {http.ServerResponse} */ response,
    /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */ received, /** @type {Script} */ script) => {
    let text = '';
    for await (const chunk of request) text += chunk;
    received.push({ headers: request.headers, body: JSON.parse(text) });
    response.on('close', () => {
      if (!response.writableEnded) repliesCutShort.push(request.url ?? '');
    });
    const { events, holdBefore, released, breaksOff } = script;
    response.writeHead(200, { 'Content-Type': 'application/x-ndjson; charset=utf-8' });
    for (let i = 0; i < events.length; i++) {
      if (i === holdBefore) await released;
      if (response.destroyed) return;   // the extension stopped listening while the reply was held
      response.write(JSON.stringify(events[i]) + '\n');
    }
    if (!breaksOff) return response.end();
    await new Promise((resolve) => setTimeout(resolve, BREAK_OFF_AFTER_MS));
    response.destroy();
  };

  const server = http.createServer(async (request, response) => {
    if (request.method === 'POST' && request.url === '/health') {
      healthChecks.push(request.headers);
      response.writeHead(200, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ app: 'RealtimeDictionary' }));
      return;
    }
    if (request.method === 'POST' && request.url === '/explain') return play(request, response, explains, explainScript);
    if (request.method === 'POST' && request.url === '/more') return play(request, response, mores, moreScript);
    if (request.method === 'POST' && request.url === '/another-meaning') return play(request, response, anothers, anotherScript);
    if (request.method === 'POST' && request.url === '/translate') return play(request, response, translates, translateScript);
    if (request.method === 'POST' && request.url === '/timing') {
      let text = '';
      for await (const chunk of request) text += chunk;
      timings.push({ headers: request.headers, body: JSON.parse(text) });
      response.writeHead(204).end();
      return;
    }
    if (request.method === 'POST' && request.url === '/settings') {
      settingsReads.push(request.headers);
      response.writeHead(200, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify(settings));
      return;
    }
    if (request.method === 'POST' && request.url === '/settings/change') {
      let text = '';
      for await (const chunk of request) text += chunk;
      const body = JSON.parse(text);
      settingsChanges.push({ headers: request.headers, body });
      // As the app: a page can change only Dictionary Mode, turn sites off, named without
      // "www." when what follows is still a website's name ("www.com" stays), and leave the
      // panel somewhere; a place that is no place in a window is let go.
      const sites = Array.isArray(body.turnOffSites) ? body.turnOffSites : [];
      if (typeof body.dictionaryMode !== 'boolean' && sites.length === 0 && !body.panelPosition) return response.writeHead(400).end();
      if (typeof body.dictionaryMode === 'boolean') settings.dictionaryMode = body.dictionaryMode;
      // The app checks a place as the extension does (PanelPosition.IsPlace).
      const place = asPanelPosition(body.panelPosition);
      if (place) settings.panelPosition = place;
      for (const host of sites) {
        const site = String(host).replace(/^www\.(?=.*\.)/, '');
        if (!settings.sitesOff.includes(site)) settings.sitesOff = [...settings.sitesOff, site].sort();
      }
      response.writeHead(200, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify(settings));
      return;
    }
    response.writeHead(404).end();
  });
  await new Promise((resolve, reject) => {
    server.once('error', reject);
    server.listen(port, '127.0.0.1', () => resolve(undefined));
  });

  return {
    port,
    /** Every Explain the extension sent, in order. */
    explains,
    /** Every More the extension sent, in order. */
    mores,
    /** Every Another meaning the extension sent, in order. */
    anothers,
    /** Every Translate the extension sent, in order. */
    translates,
    /**
     * The paths of the replies whose connection closed before their end, in order: the
     * extension stopped listening (the panel closed), or the reply broke off as scripted.
     */
    repliesCutShort,
    healthChecks,
    /** Every timing report the extension sent, in order. */
    timings,
    /** Every time the extension read the settings, in order. */
    settingsReads,
    /** Every change of the settings the extension sent, in order. */
    settingsChanges,
    /** The settings as the app keeps them now. */
    settings,
    /** Changes the settings as the reader does in the app's windows or the tray menu. */
    setSettings(/** @type {Partial<typeof settings>} */ change) {
      Object.assign(settings, change);
    },
    /** Sets the reply to the next Explain. */
    reply(/** @type {object[]} */ events) {
      explainScript = whole(events);
    },
    /**
     * Sets the reply to the next Explain, but holds back the event at `holdBefore`
     * and everything after it until the returned function is called.
     */
    replyAndHold(/** @type {object[]} */ events, /** @type {number} */ holdBefore) {
      const [script, release] = held(events, holdBefore);
      explainScript = script;
      return release;
    },
    /**
     * Sets the reply to the next Explain; after its last event the connection breaks,
     * as when the tray app is closed at that moment.
     */
    replyAndBreakOff(/** @type {object[]} */ events) {
      explainScript = { ...whole(events), breaksOff: true };
    },
    /** Sets the reply to the next More. */
    replyMore(/** @type {object[]} */ events) {
      moreScript = whole(events);
    },
    /** Sets the reply to the next More, held back like `replyAndHold`. */
    replyMoreAndHold(/** @type {object[]} */ events, /** @type {number} */ holdBefore) {
      const [script, release] = held(events, holdBefore);
      moreScript = script;
      return release;
    },
    /** Sets the reply to the next Another meaning. */
    replyAnother(/** @type {object[]} */ events) {
      anotherScript = whole(events);
    },
    /** Sets the reply to the next Another meaning, held back like `replyAndHold`. */
    replyAnotherAndHold(/** @type {object[]} */ events, /** @type {number} */ holdBefore) {
      const [script, release] = held(events, holdBefore);
      anotherScript = script;
      return release;
    },
    /** Sets the reply to the next Translate. */
    replyTranslation(/** @type {object[]} */ events) {
      translateScript = whole(events);
    },
    /** Sets the reply to the next Translate, held back like `replyAndHold`. */
    replyTranslationAndHold(/** @type {object[]} */ events, /** @type {number} */ holdBefore) {
      const [script, release] = held(events, holdBefore);
      translateScript = script;
      return release;
    },
    async close() {
      server.closeAllConnections();
      await new Promise((resolve) => server.close(() => resolve(undefined)));
    },
  };
}

/** True when something on this PC answers the tray app's health check on one of its ports. */
export async function realTrayAppIsRunning() {
  const checks = TRAY_PORTS.map(async (port) => {
    try {
      const reply = await fetch(`http://127.0.0.1:${port}/health`, {
        method: 'POST',
        headers: { Origin: EXTENSION_ORIGIN },
        signal: AbortSignal.timeout(1500),
      });
      return reply.ok;
    } catch {
      return false;
    }
  });
  return (await Promise.all(checks)).some(Boolean);
}
