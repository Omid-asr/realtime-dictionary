// @ts-check
import http from 'node:http';
import { TRAY_PORTS } from '../../src/tray-client.js';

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
  { type: 'start', repeat: false },
  { type: 'line', label: 'EXPRESSION', text: 'turned it down — turn (something) down' },
  { type: 'line', label: 'HIGHLIGHT', text: 'turned | down', spans: [[33, 6], [43, 4]] },
  { type: 'line', label: 'PRONUNCIATION', text: '/ˌtɜːn ˈdaʊn/' },
  { type: 'line', label: 'KIND', text: 'phrasal verb', shown: 'فعل عبارتی' },
  { type: 'line', label: 'MEANING', text: 'پیشنهاد یا درخواستی را قبول نکردن' },
  { type: 'line', label: 'MEANING', text: ' و رد کردن (معمولاً مؤدبانه ولی قاطع).' },
  { type: 'line', label: 'EQUIVALENTS', text: '«رد کردن»، «قبول نکردن»' },
  { type: 'line', label: 'IN THIS SENTENCE', text: '«شغل را به او پیشنهاد دادند،' },
  { type: 'line', label: 'IN THIS SENTENCE', text: ' ولی او قبول نکرد.»' },
  { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
];

/**
 * A small stand-in for the tray app. It answers the health check with the app's name,
 * records what the extension sends, and plays back a scripted reply to Explain. The
 * reply is as the tray app sends it: a saved Lookup ends with its id.
 *
 * @param {{ port?: number }} [options]
 */
export async function startFakeTray({ port = TRAY_PORTS[1] } = {}) {
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const explains = [];
  /** @type {http.IncomingHttpHeaders[]} */
  const healthChecks = [];
  /** @type {{ headers: http.IncomingHttpHeaders, body: any }[]} */
  const timings = [];
  /** @type {{ events: object[], holdBefore: number, released: Promise<void> }} */
  let script = { events: TURNED_DOWN, holdBefore: -1, released: Promise.resolve() };

  const server = http.createServer(async (request, response) => {
    if (request.method === 'POST' && request.url === '/health') {
      healthChecks.push(request.headers);
      response.writeHead(200, { 'Content-Type': 'application/json' });
      response.end(JSON.stringify({ app: 'RealtimeDictionary' }));
      return;
    }
    if (request.method === 'POST' && request.url === '/explain') {
      let text = '';
      for await (const chunk of request) text += chunk;
      explains.push({ headers: request.headers, body: JSON.parse(text) });
      const { events, holdBefore, released } = script;
      response.writeHead(200, { 'Content-Type': 'application/x-ndjson; charset=utf-8' });
      for (let i = 0; i < events.length; i++) {
        if (i === holdBefore) await released;
        response.write(JSON.stringify(events[i]) + '\n');
      }
      response.end();
      return;
    }
    if (request.method === 'POST' && request.url === '/timing') {
      let text = '';
      for await (const chunk of request) text += chunk;
      timings.push({ headers: request.headers, body: JSON.parse(text) });
      response.writeHead(204).end();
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
    healthChecks,
    /** Every timing report the extension sent, in order. */
    timings,
    /** Sets the reply to the next Explain. */
    reply(/** @type {object[]} */ events) {
      script = { events, holdBefore: -1, released: Promise.resolve() };
    },
    /**
     * Sets the reply to the next Explain, but holds back the event at `holdBefore`
     * and everything after it until the returned function is called.
     */
    replyAndHold(/** @type {object[]} */ events, /** @type {number} */ holdBefore) {
      /** @type {() => void} */
      let release = () => {};
      const released = new Promise((resolve) => { release = () => resolve(undefined); });
      script = { events, holdBefore, released };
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
