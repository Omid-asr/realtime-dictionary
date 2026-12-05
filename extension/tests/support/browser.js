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
 * pages served from this PC and a fake tray app.
 *
 * @type {import('@playwright/test').TestType<
 *   import('@playwright/test').PlaywrightTestArgs & import('@playwright/test').PlaywrightTestOptions & { tray: FakeTray },
 *   import('@playwright/test').PlaywrightWorkerArgs & import('@playwright/test').PlaywrightWorkerOptions & { site: Site }>}
 */
export const test = base.extend({
  context: async ({}, use) => {
    const context = await chromium.launchPersistentContext('', {
      channel: 'chromium',
      args: [`--disable-extensions-except=${EXTENSION}`, `--load-extension=${EXTENSION}`],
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

/**
 * Where a word sits on the screen: the middle of its nth occurrence inside an element.
 *
 * @param {import('@playwright/test').Page} page
 * @param {string} selector
 * @param {string} word
 * @param {number} [nth]
 */
export async function middleOf(page, selector, word, nth = 0) {
  const point = await page.evaluate(([selector, word, nth]) => {
    const root = document.querySelector(/** @type {string} */ (selector));
    if (!root) throw new Error(`Nothing matches ${selector}`);
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT);
    let seen = 0;
    for (let node = walker.nextNode(); node; node = walker.nextNode()) {
      const text = node.textContent ?? '';
      for (let at = text.indexOf(/** @type {string} */ (word)); at >= 0; at = text.indexOf(/** @type {string} */ (word), at + 1)) {
        if (seen++ !== nth) continue;
        const range = document.createRange();
        range.setStart(node, at);
        range.setEnd(node, at + /** @type {string} */ (word).length);
        const box = range.getBoundingClientRect();
        return { x: box.left + box.width / 2, y: box.top + box.height / 2 };
      }
    }
    throw new Error(`"${word}" is not in ${selector}`);
  }, [selector, word, nth]);
  return point;
}

/**
 * Holds Ctrl and clicks the middle of a word, as the reader does.
 *
 * @param {import('@playwright/test').Page} page
 * @param {string} selector
 * @param {string} word
 * @param {number} [nth]
 */
export async function ctrlClick(page, selector, word, nth = 0) {
  const { x, y } = await middleOf(page, selector, word, nth);
  await page.keyboard.down('Control');
  await page.mouse.click(x, y);
  await page.keyboard.up('Control');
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
    pronunciation: panel.locator('[data-field="pronunciation"]'),
    expression: panel.locator('[data-field="expression"]'),
    kind: panel.locator('[data-field="kind"]'),
    meaning: panel.locator('[data-field="meaning"]'),
    equivalents: panel.locator('[data-field="equivalents"]'),
    inThisSentence: panel.locator('[data-field="in-this-sentence"]'),
    notice: panel.locator('[data-field="notice"]'),
    close: panel.locator('[data-action="close"]'),
  };
}
