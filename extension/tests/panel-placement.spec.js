// @ts-check
// Where the panel opens until the reader drags it, and again after "Put the panel back" in
// the app: by the right edge of the window when that misses the column of the paragraph
// clicked in, otherwise by the left edge, otherwise (text across the whole window) as a
// card just below or above the sentence. Once dragged, the tray app keeps where it was
// left, and every page opens the next panel there.
import { test, expect, ctrlClick, panelOn, settingsKept } from './support/browser.js';
import { TURNED_DOWN, TURNED_DOWN_MORE, startFakeTray } from './support/fake-tray.js';

/** @typedef {import('@playwright/test').Page} Page */
/** @typedef {import('@playwright/test').Locator} Locator */

/** The sentence clicked in, in the fixture page. */
const SENTENCE = 'They offered him the job, but he turned it down.';

/** How far the panel keeps from the window's edges and from the text. */
const GAP = 16;

/** Opens the panel for "turned it down" and waits until the whole answer is there. */
async function lookUpTurnedDown(/** @type {Page} */ page) {
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.saved).not.toBeEmpty();
  return panel;
}

/** Where the panel's box is in the window. */
async function placeOf(/** @type {Locator} */ box) {
  const place = await box.boundingBox();
  if (!place) throw new Error('The panel is not on screen.');
  return place;
}

/** The part of the window the page is drawn in. */
function windowOf(/** @type {Page} */ page) {
  return page.evaluate(() => ({ width: document.documentElement.clientWidth, height: document.documentElement.clientHeight }));
}

/**
 * Where some text of the paragraph is in the window, and the paragraph's column.
 *
 * @param {Page} page
 * @param {string} text
 */
function whereIs(page, text) {
  return page.evaluate((text) => {
    const paragraph = /** @type {Element} */ (document.querySelector('#offer'));
    const node = /** @type {Text} */ (paragraph.firstChild);
    const at = (node.textContent ?? '').indexOf(text);
    const range = document.createRange();
    range.setStart(node, at);
    range.setEnd(node, at + text.length);
    const { left, right, top, bottom } = range.getBoundingClientRect();
    const column = paragraph.getBoundingClientRect();
    return { left, right, top, bottom, column: { left: column.left, right: column.right } };
  }, text);
}

/**
 * Presses the mouse on the middle of the panel's top strip, moves it, and lets go.
 *
 * @param {Page} page
 * @param {Locator} grip
 * @param {{ dx: number, dy: number }} by
 */
async function drag(page, grip, { dx, dy }) {
  const { x, y, width, height } = await placeOf(grip);
  await page.mouse.move(x + width / 2, y + height / 2);
  await page.mouse.down();
  await page.mouse.move(x + width / 2 + dx, y + height / 2 + dy, { steps: 8 });
  await page.mouse.up();
}

/** The text of the page across the whole window, as on a page with no column of its own. */
const TEXT_ACROSS_THE_WINDOW = 'body { max-width: none !important; margin: 20px !important; }';

test.describe('where the panel finds its own place', () => {
  test('by the right edge of the window, when that misses the paragraph\'s column', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    const panel = await lookUpTurnedDown(page);

    const drawn = await windowOf(page);
    const now = await placeOf(panel.box);
    const { column } = await whereIs(page, SENTENCE);
    expect(now.x + now.width).toBeCloseTo(drawn.width - GAP, 0);
    expect(now.y).toBeCloseTo(GAP, 0);
    expect(now.x).toBeGreaterThan(column.right);
  });

  test('by the left edge, when the right edge would cover the paragraph and the left one does not', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: 'body { margin: 40px 40px 40px auto !important; }' });

    const panel = await lookUpTurnedDown(page);

    const now = await placeOf(panel.box);
    const { column } = await whereIs(page, SENTENCE);
    expect(now.x).toBeCloseTo(GAP, 0);
    expect(now.y).toBeCloseTo(GAP, 0);
    expect(now.x + now.width).toBeLessThan(column.left);
  });

  test('as a card just below the sentence, under the word, when the text runs across the whole window', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: TEXT_ACROSS_THE_WINDOW });

    const panel = await lookUpTurnedDown(page);

    const now = await placeOf(panel.box);
    const sentence = await whereIs(page, SENTENCE);
    const word = await whereIs(page, 'down');
    expect(now.y).toBeCloseTo(sentence.bottom + GAP, 0);
    expect(now.x + now.width / 2).toBeCloseTo((word.left + word.right) / 2, 0);
    expect(now.y + now.height).toBeLessThanOrEqual((await windowOf(page)).height);
  });

  test('as a card just above the sentence when there is more room there; it grows up as the answer arrives, and never covers the sentence', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: `${TEXT_ACROSS_THE_WINDOW} body { padding-top: 470px !important; }` });
    // Nothing of the answer yet: the panel shows the pointed word, and waits.
    const release = tray.replyAndHold(TURNED_DOWN, 1);

    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.expression).toHaveText('down');
    await expect.poll(() => tray.explains.length).toBe(1);
    const sentence = await whereIs(page, SENTENCE);
    await expect.poll(async () => {
      const { y, height } = await placeOf(panel.box);
      return y + height;
    }).toBeCloseTo(sentence.top - GAP, 0);
    const waiting = await placeOf(panel.box);

    release();
    await expect(panel.saved).not.toBeEmpty();
    // It moves before the browser next draws the page, which a test can measure ahead of.
    await expect.poll(async () => {
      const { y, height } = await placeOf(panel.box);
      return y + height;
    }).toBeCloseTo(sentence.top - GAP, 0);
    const whole = await placeOf(panel.box);
    expect(whole.height).toBeGreaterThan(waiting.height + 50);
    expect(whole.y).toBeGreaterThanOrEqual(0);
  });

  test('a card with little room keeps to it: More makes it scroll, not cover the sentence', async ({ page, tray, site }) => {
    await page.setViewportSize({ width: 1280, height: 400 });
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: TEXT_ACROSS_THE_WINDOW });
    const panel = await lookUpTurnedDown(page);
    tray.replyMore([
      ...TURNED_DOWN_MORE.slice(0, -1),
      { type: 'line', label: 'WATCH OUT', text: 'با turn down به معنی «کم کردن صدا» اشتباه نشود.' },
      ...TURNED_DOWN_MORE.slice(-1),
    ]);

    await panel.moreLink.click();
    await expect(panel.watchOut).not.toBeEmpty();

    const sentence = await whereIs(page, SENTENCE);
    const now = await placeOf(panel.box);
    expect(now.y).toBeCloseTo(sentence.bottom + GAP, 0);
    expect(now.y + now.height).toBeLessThanOrEqual((await windowOf(page)).height);
    expect(await panel.box.evaluate((box) => box.scrollHeight > box.clientHeight)).toBe(true);
  });

  test('in a narrow window the paragraph leaves no room at either edge, and the panel is a card', async ({ page, tray, site }) => {
    await page.setViewportSize({ width: 700, height: 720 });
    await page.goto(site.url('article.html'));

    const panel = await lookUpTurnedDown(page);

    const sentence = await whereIs(page, SENTENCE);
    expect((await placeOf(panel.box)).y).toBeCloseTo(sentence.bottom + GAP, 0);
  });

  test('the panel is measured as drawn: at the large text size, where the right edge has room only for a medium one, it is a card', async ({ page, tray, site }) => {
    await page.setViewportSize({ width: 1000, height: 720 });
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const medium = await placeOf(panel.box);
    const drawn = await windowOf(page);
    expect(medium.x + medium.width).toBeCloseTo(drawn.width - GAP, 0);
    await page.keyboard.press('Escape');

    tray.setSettings({ textSize: 'large' });
    await page.evaluate(() => window.dispatchEvent(new Event('focus')));
    await settingsKept(page.context(), { textSize: 'large' });
    await lookUpTurnedDown(page);

    const large = await placeOf(panel.box);
    const sentence = await whereIs(page, SENTENCE);
    expect(large.width).toBeGreaterThan(medium.width);
    expect(large.y).toBeCloseTo(sentence.bottom + GAP, 0);
  });

  test('a sentence almost as tall as the window leaves no room for a card: it keeps clear of the clicked word\'s line', async ({ page, tray, site }) => {
    await page.setViewportSize({ width: 1280, height: 360 });
    await page.goto(site.url('article.html'));
    await page.addStyleTag({
      content: `${TEXT_ACROSS_THE_WINDOW} h1 { display: none !important; } #offer { font-size: 64px !important; line-height: 1.25 !important; }`,
    });
    const sentence = await whereIs(page, SENTENCE);
    const drawn = await windowOf(page);
    // Less room than a card needs, above it and below it.
    expect(sentence.top - 2 * GAP).toBeLessThan(160);
    expect(drawn.height - sentence.bottom - 2 * GAP).toBeLessThan(160);

    const panel = await lookUpTurnedDown(page);

    // Over the word or under it, 16 px clear of it, and whole inside the window.
    const word = await whereIs(page, 'down');
    await expect.poll(async () => {
      const now = await placeOf(panel.box);
      const overWord = Math.abs(now.y + now.height - (word.top - GAP)) < 1;
      const underWord = Math.abs(now.y - (word.bottom + GAP)) < 1;
      return { clearOfTheWord: overWord || underWord, inside: now.y >= 0 && now.y + now.height <= drawn.height };
    }).toEqual({ clearOfTheWord: true, inside: true });
  });

  test('a card follows its sentence when the page scrolls, until the reader drags it', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: TEXT_ACROSS_THE_WINDOW });
    const panel = await lookUpTurnedDown(page);
    const first = await placeOf(panel.box);

    await page.evaluate(() => window.scrollBy(0, 60));

    const sentence = await whereIs(page, SENTENCE);
    await expect.poll(async () => (await placeOf(panel.box)).y).toBeCloseTo(sentence.bottom + GAP, 0);
    expect((await placeOf(panel.box)).y).toBeCloseTo(first.y - 60, 0);

    await drag(page, panel.top, { dx: 0, dy: 100 });
    const leftAt = await placeOf(panel.box);
    await page.evaluate(() => window.scrollBy(0, 40));
    await page.waitForTimeout(200);
    expect(await placeOf(panel.box)).toEqual(leftAt);
  });

  test('a panel by the right edge that finds its own place becomes a card when the window is made too narrow for it', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const drawn = await windowOf(page);
    expect((await placeOf(panel.box)).x + 350).toBeCloseTo(drawn.width - GAP, 0);

    await page.setViewportSize({ width: 700, height: 720 });

    const sentence = await whereIs(page, SENTENCE);
    await expect.poll(async () => (await placeOf(panel.box)).y).toBeCloseTo(sentence.bottom + GAP, 0);
  });

  test('a card dragged away is a panel like any other: it may grow as tall as the window lets it', async ({ page, tray, site }) => {
    await page.setViewportSize({ width: 1280, height: 400 });
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: TEXT_ACROSS_THE_WINDOW });
    const panel = await lookUpTurnedDown(page);
    expect(await panel.box.evaluate((box) => /** @type {HTMLElement} */ (box).style.maxHeight)).not.toBe('');

    await drag(page, panel.top, { dx: 0, dy: -150 });

    expect(await panel.box.evaluate((box) => /** @type {HTMLElement} */ (box).style.maxHeight)).toBe('');
  });
});

test.describe('the place where the reader left the panel', () => {
  test('is kept by the tray app: a drag tells it, and the next panel opens there', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, { panelPosition: null });
    const panel = await lookUpTurnedDown(page);
    const first = await placeOf(panel.box);

    await drag(page, panel.top, { dx: -300, dy: 120 });

    const leftAt = await placeOf(panel.box);
    expect(leftAt.x).toBeCloseTo(first.x - 300, 0);
    await expect.poll(() => tray.settingsChanges.length).toBe(1);
    const told = tray.settingsChanges[0].body;
    expect(Object.keys(told)).toEqual(['panelPosition']);
    // By the right edge, which it is nearer to.
    expect(told.panelPosition.side).toBe('right');
    expect(told.panelPosition.inset).toBeCloseTo((await windowOf(page)).width - (leftAt.x + leftAt.width), 0);
    expect(told.panelPosition.top).toBeCloseTo(leftAt.y, 0);
    expect(tray.settings.panelPosition).toEqual(told.panelPosition);
    await settingsKept(context, { panelPosition: told.panelPosition });

    await page.keyboard.press('Escape');
    await lookUpTurnedDown(page);
    expect(await placeOf(panel.box)).toEqual(leftAt);
  });

  test('a place the app has, left in another browser, is where the panel opens', async ({ page, context, tray, site }) => {
    tray.setSettings({ panelPosition: { side: 'left', inset: 100, top: 200 } });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { panelPosition: { side: 'left', inset: 100, top: 200 } });

    const panel = await lookUpTurnedDown(page);

    const now = await placeOf(panel.box);
    expect(now.x).toBeCloseTo(100, 0);
    expect(now.y).toBeCloseTo(200, 0);
  });

  test('"Put the panel back" in the app reaches an open page when its tab next gains focus: the panel finds its own place again', async ({ page, context, tray, site }) => {
    tray.setSettings({ panelPosition: { side: 'left', inset: 100, top: 200 } });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { panelPosition: { side: 'left', inset: 100, top: 200 } });
    const panel = await lookUpTurnedDown(page);
    expect((await placeOf(panel.box)).x).toBeCloseTo(100, 0);
    await page.keyboard.press('Escape');

    tray.setSettings({ panelPosition: null });
    await page.evaluate(() => window.dispatchEvent(new Event('focus')));
    await settingsKept(context, { panelPosition: null });
    await lookUpTurnedDown(page);

    const now = await placeOf(panel.box);
    expect(now.x + now.width).toBeCloseTo((await windowOf(page)).width - GAP, 0);
    expect(now.y).toBeCloseTo(GAP, 0);
  });

  test('while the tray app isn\'t running, a drag is kept all the same, and the app hears of it when it next answers', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, { panelPosition: null });
    await tray.close();
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.notice).not.toBeEmpty();

    await drag(page, panel.top, { dx: -700, dy: 100 });
    const leftAt = await placeOf(panel.box);
    await page.keyboard.press('Escape');
    await ctrlClick(page, '#offer', 'down');
    await expect(panel.notice).not.toBeEmpty();
    expect(await placeOf(panel.box)).toEqual(leftAt);

    const again = await startFakeTray({ port: tray.port });
    try {
      await page.evaluate(() => window.dispatchEvent(new Event('focus')));
      await expect.poll(() => again.settingsChanges.length).toBe(1);
      expect(again.settings.panelPosition).toMatchObject({ side: 'left' });
      expect(again.settings.panelPosition?.inset).toBeCloseTo(leftAt.x, 0);
      expect(again.settings.panelPosition?.top).toBeCloseTo(leftAt.y, 0);
    } finally {
      await again.close();
    }
  });

  test('a place the browser kept before the app kept it is handed to the app once, and the browser forgets it', async ({ page, context, tray, site }) => {
    const background = context.serviceWorkers()[0] ?? await context.waitForEvent('serviceworker');
    await background.evaluate(() => chrome.storage.local.set({ panelPosition: { side: 'left', inset: 120, top: 150 } }));

    await page.goto(site.url('article.html'));

    await expect.poll(() => tray.settingsChanges.map((change) => change.body))
      .toEqual([{ panelPosition: { side: 'left', inset: 120, top: 150 } }]);
    await settingsKept(context, { panelPosition: { side: 'left', inset: 120, top: 150 } });
    await expect.poll(() => background.evaluate(() => chrome.storage.local.get('panelPosition'))).toEqual({});
    const panel = await lookUpTurnedDown(page);
    expect((await placeOf(panel.box)).x).toBeCloseTo(120, 0);
  });

  test('when the app already has a place, the one the browser kept before is let go', async ({ page, context, tray, site }) => {
    tray.setSettings({ panelPosition: { side: 'left', inset: 100, top: 200 } });
    const background = context.serviceWorkers()[0] ?? await context.waitForEvent('serviceworker');
    await background.evaluate(() => chrome.storage.local.set({ panelPosition: { side: 'left', inset: 120, top: 150 } }));

    await page.goto(site.url('article.html'));

    await settingsKept(context, { panelPosition: { side: 'left', inset: 100, top: 200 } });
    await expect.poll(() => background.evaluate(() => chrome.storage.local.get('panelPosition'))).toEqual({});
    expect(tray.settingsChanges).toHaveLength(0);
  });
});
