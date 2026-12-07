// @ts-check
// The panel of the Windows reading apps: the tray app's page that runs this extension's own
// panel script in the tray app's panel window. Here it runs in a plain browser (no extension),
// served as the tray app serves it, with the same content policy; the test plays the tray
// app's side of the web view's message channel.
import { test, expect } from '@playwright/test';
import http from 'node:http';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { TURNED_DOWN, TURNED_DOWN_ID, TURNED_DOWN_MORE } from './support/fake-tray.js';

const here = path.dirname(fileURLToPath(import.meta.url));
const PAGES = path.resolve(here, '../../tray/src/RealtimeDictionary/Pages');
const CONTENT = path.resolve(here, '../src/content');
const PERSIAN_FONT = 'Realtime Dictionary Vazirmatn';

/** The tray app's pages' content policy (PagePolicy in WindowApi.cs). */
const PAGE_POLICY =
  "default-src 'none'; script-src 'self'; style-src 'self'; font-src 'self'; connect-src 'self'; img-src 'self' data:; " +
  "frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

/**
 * What the tray app serves under /app/ for the panel, and from where (WindowApi.Files and the app's project file).
 * @type {Record<string, [string, string]>}
 */
const FILES = {
  panel: [path.join(PAGES, 'panel.html'), 'text/html; charset=utf-8'],
  'windows-panel.js': [path.join(PAGES, 'windows-panel.js'), 'text/javascript; charset=utf-8'],
  'panel.js': [path.join(CONTENT, 'panel.js'), 'text/javascript; charset=utf-8'],
  'panel-position.js': [path.join(CONTENT, 'panel-position.js'), 'text/javascript; charset=utf-8'],
  'page-highlight.js': [path.join(CONTENT, 'page-highlight.js'), 'text/javascript; charset=utf-8'],
  'fonts/Vazirmatn-Variable.woff2': [path.resolve(here, '../src/fonts/Vazirmatn-Variable.woff2'), 'font/woff2'],
};

/** @type {http.Server} */
let server;
let panelAddress = '';

test.beforeAll(async () => {
  server = http.createServer(async (request, response) => {
    const name = new URL(request.url ?? '/', 'http://localhost').pathname.replace(/^\/app\//, '');
    const served = FILES[name];
    if (!served) return response.writeHead(404).end();
    response.writeHead(200, { 'Content-Type': served[1], 'Content-Security-Policy': PAGE_POLICY }).end(await readFile(served[0]));
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve(undefined)));
  const { port } = /** @type {import('node:net').AddressInfo} */ (server.address());
  panelAddress = `http://127.0.0.1:${port}/app/panel`;
});

test.afterAll(() => {
  server.closeAllConnections();
  server.close();
});

test.beforeEach(async ({ page }) => {
  // The web view's channel: what the page posts is kept for the test; what the test sends arrives as the tray app's messages.
  await page.addInitScript(() => {
    /** @type {((event: { data: unknown }) => void)[]} */
    const listeners = [];
    /** @type {any} */ (window).sentToTray = [];
    /** @type {any} */ (window).chrome = Object.assign(/** @type {any} */ (window).chrome ?? {}, {
      webview: {
        postMessage: (/** @type {unknown} */ message) => /** @type {any} */ (window).sentToTray.push(message),
        addEventListener: (/** @type {string} */ type, /** @type {(event: { data: unknown }) => void} */ listener) => {
          if (type === 'message') listeners.push(listener);
        },
      },
    });
    /** @type {any} */ (window).fromTray = (/** @type {unknown} */ data) => listeners.forEach((listener) => listener({ data }));
  });
  await page.goto(panelAddress);
});

/** @param {import('@playwright/test').Page} page @param {object[]} messages */
async function fromTray(page, ...messages) {
  for (const message of messages) await page.evaluate((m) => /** @type {any} */ (window).fromTray(m), message);
}

/** @param {import('@playwright/test').Page} page @returns {Promise<any[]>} */
function sentToTray(page) {
  return page.evaluate(() => /** @type {any} */ (window).sentToTray);
}

/** @param {import('@playwright/test').Page} page */
function panel(page) {
  return page.locator('#realtime-dictionary-panel .panel');
}

const OPEN = { type: 'open', id: 1, word: 'down', language: 'Persian', textSize: 'medium', look: 'light', sinceClickMs: 600 };
const reply = (/** @type {object} */ event) => ({ type: 'reply', id: 1, event });

test('a Lookup opens with the pointed word and streams its Explanation, right to left in the panel\'s Persian font', async ({ page }) => {
  await fromTray(page, OPEN);
  await expect(panel(page)).toContainText('down');

  await fromTray(page, ...TURNED_DOWN.map(reply));

  const meaning = panel(page).locator('[data-field="meaning"]');
  await expect(meaning).toHaveText('پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).');
  await expect(meaning).toHaveAttribute('dir', 'rtl');
  expect(await meaning.evaluate((element) => getComputedStyle(element).fontFamily)).toContain(PERSIAN_FONT);
  // The font file comes from the tray app's own address, past its content policy.
  await expect.poll(() => page.evaluate(
    (family) => [...document.fonts].some((face) => face.family.includes(family) && face.status === 'loaded'), PERSIAN_FONT)).toBe(true);
  await expect(panel(page).locator('[data-field="saved"]')).not.toBeEmpty();
});

test('the page tells the tray app how big the panel is, as it grows', async ({ page }) => {
  await fromTray(page, OPEN);
  await expect.poll(async () => (await sentToTray(page)).filter((m) => m.type === 'size').length).toBeGreaterThan(0);
  const [first] = (await sentToTray(page)).filter((m) => m.type === 'size');

  await fromTray(page, ...TURNED_DOWN.map(reply));

  await expect.poll(async () => (await sentToTray(page)).filter((m) => m.type === 'size').at(-1).height).toBeGreaterThan(first.height + 100);
  const last = (await sentToTray(page)).filter((m) => m.type === 'size').at(-1);
  expect(last).toMatchObject({ id: 1, width: 350 });
});

test('the end of a saved Lookup sends its timing, counted from the click', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await expect.poll(async () => (await sentToTray(page)).find((m) => m.type === 'timing')).toMatchObject({
    id: 1, lookupId: TURNED_DOWN_ID,
  });
  const timing = (await sentToTray(page)).find((m) => m.type === 'timing');
  expect(timing.firstWordsMs).toBeGreaterThanOrEqual(600);
  expect(timing.firstViewMs).toBeGreaterThanOrEqual(timing.firstWordsMs);
});

test('the ✕ asks the tray app to close the panel', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="close"]').click();

  expect(await sentToTray(page)).toContainEqual({ type: 'close', id: 1 });
});

test('More is asked of the tray app, and its reply shows under the meaning', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="more"]').click();
  expect(await sentToTray(page)).toContainEqual({ type: 'more', id: 1, lookupId: TURNED_DOWN_ID });
  await fromTray(page, ...TURNED_DOWN_MORE.map((event) => ({ type: 'link-reply', id: 1, what: 'more', event })));

  await expect(panel(page).locator('[data-field="example"]')).toContainText('the bank turned her down both times');
});

test('what the tray app sends about another Lookup is not shown', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.slice(0, 1).map(reply));

  await fromTray(page, ...TURNED_DOWN.map((event) => ({ type: 'reply', id: 2, event })));

  await expect(panel(page).locator('[data-field="meaning"]')).toBeEmpty();
});

test('the panel in a reading app never offers to turn off a site, after an answer, a NO EXPLANATION or a notice', async ({ page }) => {
  const turnOff = panel(page).locator('[data-action="turn-off-site"]');
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));
  await expect(panel(page).locator('[data-field="saved"]')).not.toBeEmpty();
  await expect(turnOff).toBeHidden();

  await fromTray(page, { ...OPEN, id: 2 }, ...[
    { type: 'start', repeat: false, language: 'Persian' },
    { type: 'line', label: 'NO EXPLANATION', text: 'این واژه در انگلیسی وجود ندارد.' },
    { type: 'end', saved: false },
  ].map((event) => ({ type: 'reply', id: 2, event })));
  await expect(panel(page).locator('[data-field="notice"]')).toHaveText('این واژه در انگلیسی وجود ندارد.');
  await expect(turnOff).toBeHidden();

  await fromTray(page, { ...OPEN, id: 3 }, { type: 'reply', id: 3, event: { type: 'notice', kind: 'failed' } });
  await expect(panel(page).locator('[data-field="notice"]')).not.toBeEmpty();
  await expect(turnOff).toBeHidden();
});

test('the tray app closes the panel', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await fromTray(page, { type: 'close' });

  await expect(page.locator('#realtime-dictionary-panel')).toHaveCount(0);
});

