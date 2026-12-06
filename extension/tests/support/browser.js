// @ts-check
import { test as base, chromium, expect } from '@playwright/test';
import http from 'node:http';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { startFakeTray } from './fake-tray.js';

const here = path.dirname(fileURLToPath(import.meta.url));
const EXTENSION = path.resolve(here, '../../src');
const FIXTURES = path.resolve(here, '../fixtures');

/**
 * @typedef {Awaited<ReturnType<typeof startFakeTray>>} FakeTray
 * @typedef {{ url: (page: string) => string }} Site
 */

/**
 * Tests run in a real browser with the unpacked extension loaded, against fixture
 * pages served from this PC and a fake tray app. The test browser draws no scrollbars;
 * a test that needs them asks with `test.use({ scrollbars: true })`. The browser is
 * Playwright's own Chromium, or the browser `RTD_TEST_BROWSER` names (`msedge` for Edge).
 *
 * @type {import('@playwright/test').TestType<
 *   import('@playwright/test').PlaywrightTestArgs & import('@playwright/test').PlaywrightTestOptions & { tray: FakeTray, scrollbars: boolean },
 *   import('@playwright/test').PlaywrightWorkerArgs & import('@playwright/test').PlaywrightWorkerOptions & { site: Site }>}
 */
export const test = base.extend({
  scrollbars: [false, { option: true }],

  context: async ({ scrollbars }, use) => {
    const context = await chromium.launchPersistentContext('', {
      channel: process.env.RTD_TEST_BROWSER || 'chromium',
      args: [`--disable-extensions-except=${EXTENSION}`, `--load-extension=${EXTENSION}`],
      ignoreDefaultArgs: scrollbars ? ['--hide-scrollbars'] : undefined,
    });
    await use(context);
    await context.close();
  },

  tray: async ({}, use) => {
    const tray = await startFakeTray();
    await use(tray);
    await tray.close();
  },

  site: [async ({}, /** @type {(site: Site) => Promise<void>} */ use) => {
    const server = http.createServer(async (request, response) => {
      try {
        const name = path.basename(new URL(request.url ?? '/', 'http://localhost').pathname);
        const html = await readFile(path.join(FIXTURES, name));
        response.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }).end(html);
      } catch {
        response.writeHead(404).end();
      }
    });
    await new Promise((resolve) => server.listen(0, 'localhost', () => resolve(undefined)));
    const { port } = /** @type {import('node:net').AddressInfo} */ (server.address());
    await use({ url: (/** @type {string} */ page) => `http://localhost:${port}/${page}` });
    server.closeAllConnections();
    await new Promise((resolve) => server.close(() => resolve(undefined)));
  }, { scope: 'worker' }],
});

export { expect };

/** The name the extension gives the browser the tests run in, as it sends it to the tray app. */
export const BROWSER_NAME = process.env.RTD_TEST_BROWSER === 'msedge' ? 'Edge' : 'Chrome';

/**
 * Where a stretch of text is drawn on the screen: the box of its first occurrence inside an element.
 *
 * @param {import('@playwright/test').Page} page
 * @param {string} selector
 * @param {string} text
 */
export async function boxOf(page, selector, text) {
  return page.evaluate(([selector, text]) => {
    const root = document.querySelector(selector);
    if (!root) throw new Error(`Nothing matches ${selector}`);
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      const at = (node.textContent ?? '').indexOf(text);
      if (at < 0) continue;
      const range = document.createRange();
      range.setStart(node, at);
      range.setEnd(node, at + text.length);
      const { left, right, top, bottom } = range.getBoundingClientRect();
      return { left, right, top, bottom };
    }
    throw new Error(`"${text}" is not in ${selector}`);
  }, [selector, text]);
}

/**
 * Where a word sits on the screen: the middle of its first occurrence inside an element.
 *
 * @param {import('@playwright/test').Page} page
 * @param {string} selector
 * @param {string} word
 */
export async function middleOf(page, selector, word) {
  const { left, right, top, bottom } = await boxOf(page, selector, word);
  return { x: (left + right) / 2, y: (top + bottom) / 2 };
}

/**
 * Selects, as a script of the page can, from where some text starts in one element to
 * where some text ends in the same or another element, and gives back the selected text
 * as the page has it.
 *
 * @param {import('@playwright/test').Page} page
 * @param {[string, string]} from  An element, and text in it.
 * @param {[string, string]} [to]  The same, for the end; the end of `from` when not given.
 */
export function select(page, from, to = from) {
  return page.evaluate(([from, to]) => {
    /** @param {[string, string]} where */
    const find = ([selector, text]) => {
      const walker = document.createTreeWalker(/** @type {Element} */ (document.querySelector(selector)), NodeFilter.SHOW_TEXT);
      for (let node = walker.nextNode(); node; node = walker.nextNode()) {
        const at = (node.textContent ?? '').indexOf(text);
        if (at >= 0) return { node, at };
      }
      throw new Error(`"${text}" is not in ${selector}`);
    };
    const start = find(from);
    const end = find(to);
    getSelection()?.setBaseAndExtent(start.node, start.at, end.node, end.at + to[1].length);
    return String(getSelection());
  }, [from, to]);
}

/**
 * What the reader has selected in the page.
 *
 * @param {import('@playwright/test').Page} page
 */
export function selectedIn(page) {
  return page.evaluate(() => String(getSelection()));
}

/**
 * Holds Ctrl and clicks the middle of a word, as the reader does.
 *
 * @param {import('@playwright/test').Page} page
 * @param {string} selector
 * @param {string} word
 */
export async function ctrlClick(page, selector, word) {
  await ctrlClickAt(page, await middleOf(page, selector, word));
}

/**
 * Holds Ctrl and clicks a point of the page.
 *
 * @param {import('@playwright/test').Page} page
 * @param {{ x: number, y: number }} point
 */
export async function ctrlClickAt(page, { x, y }) {
  await page.keyboard.down('Control');
  await page.mouse.click(x, y);
  await page.keyboard.up('Control');
}

/**
 * Moves the pointer onto a point of the page, as a hand does, and leaves it there for a
 * second: longer than Dictionary Mode waits.
 *
 * @param {import('@playwright/test').Page} page
 * @param {{ x: number, y: number }} point
 */
export async function restOn(page, { x, y }) {
  await page.mouse.move(x - 30, y + 2, { steps: 2 });
  await page.mouse.move(x, y, { steps: 4 });
  await page.waitForTimeout(1000);
}

/**
 * Taps Ctrl, alone and briefly, as many times as asked, a moment apart.
 *
 * @param {import('@playwright/test').Page} page
 * @param {number} [times]
 */
export async function tapCtrl(page, times = 2) {
  for (let tap = 0; tap < times; tap++) {
    if (tap > 0) await page.waitForTimeout(120);
    await page.keyboard.press('Control');
  }
}

/**
 * Waits until the background script keeps these settings for every page, as it read them
 * from the tray app, and gives the pages a moment to hear of them. Settings not named
 * may be anything.
 *
 * @param {import('@playwright/test').BrowserContext} context
 * @param {{
 *   paused?: boolean, doubleClick?: boolean, dictionaryMode?: boolean, explanationLanguage?: string, textSize?: string, sitesOff?: string[],
 *   panelPosition?: { side: string, inset: number, top: number } | null,
 * }} expected
 */
export async function settingsKept(context, expected) {
  const background = context.serviceWorkers()[0] ?? await context.waitForEvent('serviceworker');
  await expect.poll(() => background.evaluate(
    () => chrome.storage.local.get('settings').then((kept) => kept.settings ?? null))).toEqual(expect.objectContaining(expected));
  await new Promise((resolve) => setTimeout(resolve, 150));
}

/**
 * The short notice the extension shows at the top of the page.
 *
 * @param {import('@playwright/test').Page} page
 */
export function pageNoticeOn(page) {
  return page.locator('#realtime-dictionary-notice .notice');
}

/**
 * The panel the extension draws in the page.
 *
 * @param {import('@playwright/test').Page} page
 */
export function panelOn(page) {
  const panel = page.locator('#realtime-dictionary-panel');
  return {
    panel,
    /** The box the reader sees. */
    box: panel.locator('.panel'),
    /** The strip along its top, with its name and the close button. */
    top: panel.locator('.top'),
    pronunciation: panel.locator('[data-field="pronunciation"]'),
    expression: panel.locator('[data-field="expression"]'),
    kind: panel.locator('[data-field="kind"]'),
    meaning: panel.locator('[data-field="meaning"]'),
    equivalents: panel.locator('[data-field="equivalents"]'),
    /** «مثال و توضیح بیشتر», and what a click on it brings. */
    moreLink: panel.locator('[data-action="more"]'),
    example: panel.locator('[data-field="example"]'),
    exampleMarks: panel.locator('[data-field="example"] mark'),
    exampleInPersian: panel.locator('[data-field="example-in-persian"]'),
    difference: panel.locator('[data-field="difference"]'),
    watchOut: panel.locator('[data-field="watch-out"]'),
    moreStatus: panel.locator('[data-field="more-status"]'),
    /** «این معنی نیست؟» in the bottom line, and the one line that can stand under it. */
    notThisMeaningLink: panel.locator('[data-action="not-this-meaning"]'),
    /** «در این سایت خاموش شود», at the end of the bottom line. */
    turnOffLink: panel.locator('[data-action="turn-off-site"]'),
    anotherMeaningStatus: panel.locator('[data-field="another-meaning-status"]'),
    notice: panel.locator('[data-field="notice"]'),
    saved: panel.locator('[data-field="saved"]'),
    /** The Persian of the selected text, in a Translation. */
    translation: panel.locator('[data-field="translation"]'),
    /** The line shown until the answer arrives. */
    waiting: panel.locator('.waiting-line'),
    close: panel.locator('[data-action="close"]'),
  };
}

/**
 * The words lit up in the page itself, in the order they stand in it.
 *
 * @param {import('@playwright/test').Page} page
 */
export function highlightedIn(page) {
  return page.evaluate(() => {
    const highlight = CSS.highlights.get('realtime-dictionary');
    return highlight ? [...highlight].map((range) => range.toString()) : [];
  });
}

/**
 * Puts the extension's background script to sleep, as the browser does with an idle
 * one. The channels it had open to the page close with it; the extension stays loaded,
 * and a fresh background script starts when the page next reaches for it.
 *
 * @param {import('@playwright/test').BrowserContext} context
 */
export async function backgroundScriptSleeps(context) {
  const [background] = context.serviceWorkers();
  // Something only this run of the script has, to tell it from the one that starts later.
  await background.evaluate(() => Object.assign(globalThis, { awakeSinceBeforeTheSleep: true }));
  const devtools = await context.newCDPSession(context.pages()[0]);
  await devtools.send('ServiceWorker.enable');
  await devtools.send('ServiceWorker.stopAllWorkers');
  await devtools.detach();
  // The page hears of it a moment later.
  await new Promise((resolve) => setTimeout(resolve, 300));
}

/**
 * Whether the background script running now is one that started after
 * `backgroundScriptSleeps`, not the one that was put to sleep.
 *
 * @param {import('@playwright/test').BrowserContext} context
 */
export function backgroundScriptStartedAfresh(context) {
  const [background] = context.serviceWorkers();
  return background.evaluate(() => !('awakeSinceBeforeTheSleep' in globalThis));
}

/**
 * Ends the extension's background script for good, as a reload of the extension does:
 * this page's copy of the extension can no longer reach it. The channel it had open to
 * the page closes with it.
 *
 * @param {import('@playwright/test').BrowserContext} context
 */
export async function backgroundScriptGoesAway(context) {
  const [background] = context.serviceWorkers();
  const gone = new Promise((resolve) => background.once('close', resolve));
  await background.evaluate(() => chrome.runtime.reload()).catch(() => {});
  await gone;
  // The page hears of it a moment later.
  await new Promise((resolve) => setTimeout(resolve, 300));
}
