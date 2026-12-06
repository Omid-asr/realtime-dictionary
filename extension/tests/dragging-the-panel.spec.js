// @ts-check
import { test, expect, ctrlClick, highlightedIn, panelOn } from './support/browser.js';
import { TURNED_DOWN_MORE } from './support/fake-tray.js';

/** @typedef {import('@playwright/test').Page} Page */
/** @typedef {import('@playwright/test').Locator} Locator */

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

/** The part of the window the page is drawn in, without its scrollbars. */
function windowOf(/** @type {Page} */ page) {
  return page.evaluate(() => ({ width: document.documentElement.clientWidth, height: document.documentElement.clientHeight }));
}

/**
 * Presses the mouse on the middle of a part of the panel, moves it, and lets go.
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

test.describe('dragging the panel', () => {
  test('the reader drags it by its top strip, and it stays where it was dropped', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const before = await placeOf(panel.box);
    await expect(panel.top).toHaveCSS('cursor', 'move');

    await drag(page, panel.top, { dx: -400, dy: 150 });

    const after = await placeOf(panel.box);
    expect(after.x).toBeCloseTo(before.x - 400, 0);
    expect(after.y).toBeCloseTo(before.y + 150, 0);
    expect(after.width).toBe(before.width);
    await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
  });

  test('any part of it that is not a button can be the grip', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const before = await placeOf(panel.box);

    await drag(page, panel.meaning, { dx: -250, dy: 90 });

    const after = await placeOf(panel.box);
    expect(after.x).toBeCloseTo(before.x - 250, 0);
    expect(after.y).toBeCloseTo(before.y + 90, 0);
  });

  test('dragging it over the page selects nothing there, keeps the focus there, and closes nothing', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const note = page.locator('#note');
    await note.focus();
    await page.keyboard.type('ab');

    // Across the paragraph that is being read, and back to the right.
    const before = await placeOf(panel.box);
    await drag(page, panel.top, { dx: -700, dy: 120 });
    await drag(page, panel.top, { dx: 300, dy: 60 });
    await page.keyboard.type('cd');

    expect((await placeOf(panel.box)).x).toBeCloseTo(before.x - 400, 0);

    expect(await page.evaluate(() => String(getSelection()))).toBe('');
    await expect(note).toBeFocused();
    await expect(note).toHaveValue('abcd');
    await expect(panel.box).toBeVisible();
    await expect(panel.meaning).not.toBeEmpty();
    expect(await highlightedIn(page)).toEqual(['turned', 'down']);
  });

  test('what the reader had selected in the page stays selected through a drag', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const before = await placeOf(panel.box);
    await page.evaluate(() => getSelection()?.selectAllChildren(/** @type {Element} */ (document.querySelector('h1'))));

    await drag(page, panel.top, { dx: -700, dy: 120 });

    expect((await placeOf(panel.box)).x).toBeCloseTo(before.x - 700, 0);
    expect(await page.evaluate(() => String(getSelection()))).toBe('A job offer');
  });

  test('a click on it without moving the mouse leaves it where it is', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const before = await placeOf(panel.box);

    await panel.top.click();
    await drag(page, panel.top, { dx: 2, dy: 1 });   // a hand that shook a little

    expect(await placeOf(panel.box)).toEqual(before);
  });

  test('a press on the link is a click, not the start of a drag', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const before = await placeOf(panel.box);

    await drag(page, panel.moreLink, { dx: -200, dy: 0 });

    expect(await placeOf(panel.box)).toEqual(before);
  });

  test('it cannot be dragged out of the window', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const drawn = await windowOf(page);

    await drag(page, panel.top, { dx: 300, dy: 2000 });
    const low = await placeOf(panel.box);
    expect(low.x + low.width).toBeLessThanOrEqual(drawn.width);
    expect(low.y + low.height).toBeLessThanOrEqual(drawn.height);
    expect(low.y + low.height).toBeGreaterThan(drawn.height - 20);   // as far down as it goes

    await drag(page, panel.top, { dx: -3000, dy: -3000 });
    const high = await placeOf(panel.box);
    expect(high.x).toBeGreaterThanOrEqual(0);
    expect(high.x).toBeLessThan(20);
    expect(high.y).toBeGreaterThanOrEqual(0);
    expect(high.y).toBeLessThan(20);
  });
});

test.describe('in a browser that draws scrollbars', () => {
  test.use({ scrollbars: true });

  test('the scrollbar of a tall panel is not a grip: it scrolls the panel and moves nothing', async ({ page, tray, site }) => {
    await page.setViewportSize({ width: 1280, height: 260 });
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const scrollbarWidth = await panel.box.evaluate((box) => /** @type {HTMLElement} */ (box).offsetWidth - box.clientWidth - 2);   // less its two borders
    expect(scrollbarWidth).toBeGreaterThan(5);
    const before = await placeOf(panel.box);

    const onScrollbar = { x: before.x + before.width - 1 - scrollbarWidth / 2, y: before.y + before.height / 3 };
    await page.mouse.move(onScrollbar.x, onScrollbar.y);
    await page.mouse.down();
    await page.mouse.move(onScrollbar.x - 20, onScrollbar.y + 60, { steps: 6 });   // a thumb pulled far to the side springs back
    await page.mouse.up();

    expect(await placeOf(panel.box)).toEqual(before);
    expect(await panel.box.evaluate((box) => box.scrollTop)).toBeGreaterThan(0);
  });

  test('the panel is still dragged by its top strip, and stays clear of the scrollbar of the window', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const before = await placeOf(panel.box);

    await drag(page, panel.top, { dx: -300, dy: 100 });
    const moved = await placeOf(panel.box);
    expect(moved.x).toBeCloseTo(before.x - 300, 0);

    await drag(page, panel.top, { dx: 3000, dy: 0 });
    const drawn = await windowOf(page);
    const atTheEdge = await placeOf(panel.box);
    expect(drawn.width).toBeLessThan(1280);   // the window's scrollbar takes its share
    expect(atTheEdge.x + atTheEdge.width).toBeCloseTo(drawn.width, 0);
  });
});

test.describe('where the next panel opens', () => {
  test('where the last one was left: on this page, after a reload, and on a page that was already open', async ({ page, tray, site, context }) => {
    const other = await context.newPage();
    await other.goto(site.url('dark.html'));
    await page.goto(site.url('article.html'));
    await page.bringToFront();
    const panel = await lookUpTurnedDown(page);
    const first = await placeOf(panel.box);
    await drag(page, panel.top, { dx: -500, dy: 200 });
    const leftAt = await placeOf(panel.box);
    expect(leftAt.x).toBeCloseTo(first.x - 500, 0);
    expect(leftAt.y).toBeCloseTo(first.y + 200, 0);

    await page.keyboard.press('Escape');
    await expect(panel.box).toBeHidden();
    await lookUpTurnedDown(page);
    expect(await placeOf(panel.box)).toEqual(leftAt);

    await page.reload();
    await lookUpTurnedDown(page);
    expect(await placeOf(panel.box)).toEqual(leftAt);

    await other.bringToFront();
    await ctrlClick(other, 'p', 'down');
    const there = panelOn(other);
    await expect(there.saved).not.toBeEmpty();
    const elsewhere = await placeOf(there.box);
    expect(elsewhere.x).toBeCloseTo(leftAt.x, 0);
    expect(elsewhere.y).toBeCloseTo(leftAt.y, 0);
  });

  test('a panel left by the right edge stays as far from it in a wider window', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const first = await placeOf(panel.box);
    await drag(page, panel.top, { dx: -120, dy: 80 });
    const narrow = await windowOf(page);
    const leftAt = await placeOf(panel.box);
    expect(leftAt.x).toBeCloseTo(first.x - 120, 0);
    await page.keyboard.press('Escape');

    await page.setViewportSize({ width: 1700, height: 720 });
    await lookUpTurnedDown(page);

    const wide = await windowOf(page);
    const now = await placeOf(panel.box);
    expect(wide.width - (now.x + now.width)).toBeCloseTo(narrow.width - (leftAt.x + leftAt.width), 0);
    expect(now.y).toBeCloseTo(leftAt.y, 0);
  });

  test('a panel left by the left edge stays as far from it in a wider window', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    await drag(page, panel.top, { dx: -800, dy: 80 });
    const leftAt = await placeOf(panel.box);
    await page.keyboard.press('Escape');

    await page.setViewportSize({ width: 1700, height: 720 });
    await lookUpTurnedDown(page);

    const now = await placeOf(panel.box);
    expect(now.x).toBeCloseTo(leftAt.x, 0);
    expect(now.y).toBeCloseTo(leftAt.y, 0);
  });
});

test.describe('the panel stays whole inside the window', () => {
  test('when the window is made smaller, and goes back when it is made larger again', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const first = await placeOf(panel.box);
    await drag(page, panel.top, { dx: -200, dy: 380 });
    const leftAt = await placeOf(panel.box);
    expect(leftAt.y).toBeCloseTo(first.y + 380, 0);

    await page.setViewportSize({ width: 700, height: 420 });

    await expect.poll(async () => {
      const drawn = await windowOf(page);
      const now = await placeOf(panel.box);
      return now.x >= 0 && now.y >= 0 && now.x + now.width <= drawn.width && now.y + now.height <= drawn.height;
    }).toBe(true);

    await page.setViewportSize({ width: 1280, height: 720 });
    await expect.poll(async () => (await placeOf(panel.box)).y).toBeCloseTo(leftAt.y, 0);
    expect((await placeOf(panel.box)).x).toBeCloseTo(leftAt.x, 0);
  });

  test('when it opens in a window smaller than the one it was left in', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    const first = await placeOf(panel.box);
    await drag(page, panel.top, { dx: -60, dy: 380 });
    expect((await placeOf(panel.box)).y).toBeCloseTo(first.y + 380, 0);
    await page.keyboard.press('Escape');

    await page.setViewportSize({ width: 700, height: 420 });
    await lookUpTurnedDown(page);

    // It moves before the browser next draws the page, which a test can measure ahead of.
    const drawn = await windowOf(page);
    await expect.poll(async () => {
      const now = await placeOf(panel.box);
      return now.x >= 0 && now.y >= 0 && now.x + now.width <= drawn.width && now.y + now.height <= drawn.height;
    }).toBe(true);
  });

  test('when More makes it taller', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await lookUpTurnedDown(page);
    await drag(page, panel.top, { dx: -300, dy: 2000 });   // as far down as it goes
    const low = await placeOf(panel.box);
    expect(low.y + low.height).toBeGreaterThan((await windowOf(page)).height - 20);
    tray.replyMore([
      ...TURNED_DOWN_MORE.slice(0, -1),
      { type: 'line', label: 'WATCH OUT', text: 'با turn down به معنی «کم کردن صدا» اشتباه نشود.' },
      ...TURNED_DOWN_MORE.slice(-1),
    ]);

    await panel.moreLink.click();
    await expect(panel.watchOut).not.toBeEmpty();

    const drawn = await windowOf(page);
    await expect.poll(async () => {
      const now = await placeOf(panel.box);
      return now.y + now.height;
    }).toBeLessThanOrEqual(drawn.height);
    expect((await placeOf(panel.box)).y).toBeGreaterThanOrEqual(0);
  });
});
