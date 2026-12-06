// @ts-check
// Double-click on a word and Dictionary Mode, the two extra ways to start a Lookup, both off
// until the reader turns them on in the app; Ctrl twice, which turns Dictionary Mode over
// from the page; and Pause, which stops every Lookup. The page keeps a copy of the app's
// switches and asks for it again whenever its tab gains focus.
import {
  test, expect, ctrlClick, middleOf, pageNoticeOn, panelOn, restOn, settingsKept, tapCtrl,
} from './support/browser.js';
import { TURNED_DOWN, startFakeTray } from './support/fake-tray.js';

const ALL_OFF = { paused: false, doubleClick: false, dictionaryMode: false };

/** The text the browser has selected in the page. */
const selected = (/** @type {import('@playwright/test').Page} */ page) => page.evaluate(() => getSelection()?.toString());

test.describe('double-click on a word', () => {
  test('is off until the reader turns it on: the browser only selects the word', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);

    const { x, y } = await middleOf(page, '#offer', 'down');
    await page.mouse.dblclick(x, y);

    await page.waitForTimeout(600);
    expect(tray.explains).toHaveLength(0);
    await expect(panelOn(page).panel).toHaveCount(0);
    expect(await selected(page)).toBe('down');
  });

  test('turned on, starts a Lookup of the word and the browser still selects it', async ({ page, context, tray, site }) => {
    tray.setSettings({ doubleClick: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, doubleClick: true });

    const { x, y } = await middleOf(page, '#offer', 'down');
    await page.mouse.dblclick(x, y);

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'down', wordStart: 43, trigger: 'double-click' });
    await expect(panelOn(page).expression).toHaveText('turn (something) down');
    expect(await selected(page)).toBe('down');
  });

  test('turned on, a double-click in a text box only selects there', async ({ page, context, tray, site }) => {
    tray.setSettings({ doubleClick: true });
    await page.goto(site.url('places.html'));
    await settingsKept(context, { ...ALL_OFF, doubleClick: true });

    await page.locator('#field').dblclick();

    await page.waitForTimeout(600);
    expect(tray.explains).toHaveLength(0);
  });
});

test.describe('Dictionary Mode', () => {
  test('is off until the reader turns it on: resting on a word does nothing', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);

    await restOn(page, await middleOf(page, '#offer', 'offered'));

    expect(tray.explains).toHaveLength(0);
  });

  test('turned on, the pointer resting on a word starts its Lookup', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });

    // Passing over a word on the way is no rest.
    const daniel = await middleOf(page, '#offer', 'Daniel');
    await page.mouse.move(daniel.x, daniel.y, { steps: 3 });
    await page.waitForTimeout(300);
    await restOn(page, await middleOf(page, '#offer', 'down'));

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'down', trigger: 'dictionary-mode' });
    await expect(panelOn(page).expression).toHaveText('turn (something) down');
  });

  test('a rest of less than about 0.7 s starts nothing', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });

    const { x, y } = await middleOf(page, '#offer', 'offered');
    const gap = await page.locator('#gap').boundingBox();
    await page.mouse.move(x, y, { steps: 3 });
    await page.waitForTimeout(400);
    await page.mouse.move((gap?.x ?? 0) + 100, (gap?.y ?? 0) + 100, { steps: 3 });   // on to empty space

    await page.waitForTimeout(900);
    expect(tray.explains).toHaveLength(0);
  });

  test('resting on a number or on empty space does nothing and costs nothing', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });

    await restOn(page, await middleOf(page, '#mixed', '1,250'));
    await restOn(page, await middleOf(page, '#mixed', '2019'));
    const gap = await page.locator('#gap').boundingBox();
    await restOn(page, { x: (gap?.x ?? 0) + 100, y: (gap?.y ?? 0) + 100 });

    expect(tray.explains).toHaveLength(0);
  });

  test('not again on the same word, even after its panel was closed, until the pointer rested elsewhere', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });
    const offered = await middleOf(page, '#offer', 'offered');
    await restOn(page, offered);
    await expect.poll(() => tray.explains.length).toBe(1);

    // Along the same word, and back on it after Esc closed the panel.
    await page.mouse.move(offered.x + 12, offered.y, { steps: 3 });
    await page.waitForTimeout(1000);
    await page.keyboard.press('Escape');
    await expect(panelOn(page).panel).toHaveCount(0);
    await page.mouse.move(offered.x - 8, offered.y, { steps: 3 });
    await page.waitForTimeout(1000);
    expect(tray.explains).toHaveLength(1);

    // A rest somewhere else, then on the word again.
    const gap = await page.locator('#gap').boundingBox();
    await restOn(page, { x: (gap?.x ?? 0) + 100, y: (gap?.y ?? 0) + 100 });
    await restOn(page, offered);
    await expect.poll(() => tray.explains.length).toBe(2);
    expect(tray.explains[1].body).toMatchObject({ word: 'offered', trigger: 'dictionary-mode' });
  });

  test('resting on the panel starts nothing', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    tray.reply(TURNED_DOWN);
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });
    await restOn(page, await middleOf(page, '#offer', 'down'));
    const panel = panelOn(page);
    await expect(panel.expression).toHaveText('turn (something) down');

    const box = await panel.expression.boundingBox();
    await restOn(page, { x: (box?.x ?? 0) + 20, y: (box?.y ?? 0) + (box?.height ?? 0) / 2 });

    expect(tray.explains).toHaveLength(1);
    await expect(panel.expression).toHaveText('turn (something) down');
  });

  test('a key, a press of the mouse or scrolling during the wait starts nothing', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });

    const during = [
      { word: 'offered', interrupt: () => page.keyboard.press('Shift') },
      { word: 'job', interrupt: async () => { await page.mouse.down(); await page.mouse.up(); } },
      { word: 'waited', interrupt: () => page.mouse.wheel(0, 40) },
    ];
    for (const { word, interrupt } of during) {
      const { x, y } = await middleOf(page, '#offer', word);
      await page.mouse.move(x, y, { steps: 3 });
      await page.waitForTimeout(300);
      await interrupt();
      await page.waitForTimeout(900);
    }

    expect(tray.explains).toHaveLength(0);
  });
});

test.describe('Ctrl twice', () => {
  test('turns Dictionary Mode on and off, says so on the page each time, and tells the app', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);

    await tapCtrl(page);

    await expect(pageNoticeOn(page)).toHaveText('حالت دیکشنری روشن شد');
    await expect.poll(() => tray.settings.dictionaryMode).toBe(true);
    expect(tray.settingsChanges.map((change) => change.body)).toEqual([{ dictionaryMode: true }]);
    // On at once: a rest on a word starts its Lookup.
    await restOn(page, await middleOf(page, '#offer', 'job'));
    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'job', trigger: 'dictionary-mode' });

    await page.waitForTimeout(500);
    await tapCtrl(page);

    await expect(pageNoticeOn(page)).toHaveText('حالت دیکشنری خاموش شد');
    await expect.poll(() => tray.settings.dictionaryMode).toBe(false);
    await restOn(page, await middleOf(page, '#offer', 'waited'));
    expect(tray.explains).toHaveLength(1);
    // The notice goes away by itself.
    await expect(pageNoticeOn(page)).toHaveCount(0, { timeout: 4000 });
  });

  test('turning it off closes the panel on the page', async ({ page, context, tray, site }) => {
    tray.setSettings({ dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });
    await restOn(page, await middleOf(page, '#offer', 'down'));
    await expect(panelOn(page).expression).toHaveText('turn (something) down');

    await tapCtrl(page);

    await expect(pageNoticeOn(page)).toHaveText('حالت دیکشنری خاموش شد');
    await expect(panelOn(page).panel).toHaveCount(0);
  });

  test('the notice takes no focus and lets clicks through to the page', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    await page.evaluate(() => {
      const heard = /** @type {string[]} */ ([]);
      Object.assign(window, { clicksHeard: heard });
      document.addEventListener('click', (event) => heard.push(/** @type {Element} */ (event.target).id || /** @type {Element} */ (event.target).tagName));
    });

    await tapCtrl(page);
    await expect(pageNoticeOn(page)).toBeVisible();
    expect(await page.evaluate(() => document.activeElement === document.body)).toBe(true);
    const notice = await pageNoticeOn(page).boundingBox();
    await page.mouse.click((notice?.x ?? 0) + (notice?.width ?? 0) / 2, (notice?.y ?? 0) + (notice?.height ?? 0) / 2);

    const clicksHeard = await page.evaluate(() => /** @type {any} */ (window).clicksHeard);
    expect(clicksHeard).toHaveLength(1);
    expect(clicksHeard[0]).not.toBe('realtime-dictionary-notice');
    await expect.poll(() => tray.settingsChanges.length).toBe(1);
  });

  test('Ctrl with another key, held long, with a click, too slow, or while typing never turns it over', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    const ctrlWith = async (/** @type {string} */ key) => {
      await page.keyboard.down('Control');
      await page.keyboard.press(key);
      await page.keyboard.up('Control');
    };

    // Ctrl+C and Ctrl+V, twice over.
    await ctrlWith('c');
    await ctrlWith('v');
    await page.waitForTimeout(500);
    // A tap, then Ctrl+C.
    await tapCtrl(page, 1);
    await ctrlWith('c');
    await page.waitForTimeout(500);
    // Ctrl held down for a while, twice.
    for (let held = 0; held < 2; held++) {
      await page.keyboard.down('Control');
      await page.waitForTimeout(500);
      await page.keyboard.up('Control');
    }
    await page.waitForTimeout(500);
    // Two taps too far apart.
    await tapCtrl(page, 1);
    await page.waitForTimeout(700);
    await tapCtrl(page, 1);
    await page.waitForTimeout(500);
    // A tap, then Ctrl+click on empty space.
    await tapCtrl(page, 1);
    const gap = await page.locator('#gap').boundingBox();
    await page.keyboard.down('Control');
    await page.mouse.click((gap?.x ?? 0) + 50, (gap?.y ?? 0) + 50);
    await page.keyboard.up('Control');
    await page.waitForTimeout(500);
    // Two taps while typing in a text box.
    await page.locator('#note').focus();
    await tapCtrl(page);

    await page.waitForTimeout(600);
    await expect(pageNoticeOn(page)).toHaveCount(0);
    expect(tray.settingsChanges).toHaveLength(0);
    expect(tray.settings.dictionaryMode).toBe(false);
  });

  test('Ctrl with the mouse wheel never turns it over', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    const { x, y } = await middleOf(page, '#offer', 'job');
    await page.mouse.move(x, y);

    await tapCtrl(page, 1);
    await page.keyboard.down('Control');
    await page.mouse.wheel(0, -100);
    await page.keyboard.up('Control');

    await page.waitForTimeout(600);
    await expect(pageNoticeOn(page)).toHaveCount(0);
    expect(tray.settingsChanges).toHaveLength(0);
  });

  test('while the tray app isn\'t running, the page turns it over all the same, and the app hears of it when it next answers', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    await tray.close();

    await tapCtrl(page);

    await expect(pageNoticeOn(page)).toHaveText('حالت دیکشنری روشن شد');
    await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });

    // The app starts again, with Dictionary Mode off as it last knew it, and the tab gains focus.
    const again = await startFakeTray({ port: tray.port });
    try {
      await page.evaluate(() => window.dispatchEvent(new Event('focus')));
      await expect.poll(() => again.settingsChanges.map((change) => change.body)).toEqual([{ dictionaryMode: true }]);
      await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });
      // Sent once: the next time the tab gains focus, the settings are only read.
      await page.evaluate(() => window.dispatchEvent(new Event('focus')));
      await expect.poll(() => again.settingsReads.length).toBeGreaterThan(0);
      expect(again.settingsChanges).toHaveLength(1);
      await settingsKept(context, { ...ALL_OFF, dictionaryMode: true });
    } finally {
      await again.close();
    }
  });
});

test('made-up clicks and key presses from the page\'s own script start nothing and turn nothing over', async ({ page, context, tray, site }) => {
  tray.setSettings({ doubleClick: true, dictionaryMode: true });
  await page.goto(site.url('article.html'));
  await settingsKept(context, { ...ALL_OFF, doubleClick: true, dictionaryMode: true });

  await page.evaluate(({ x, y }) => {
    const word = document.elementFromPoint(x, y);
    const at = { clientX: x, clientY: y, bubbles: true, cancelable: true, composed: true, view: window };
    word?.dispatchEvent(new MouseEvent('click', { ...at, ctrlKey: true, button: 0 }));
    word?.dispatchEvent(new MouseEvent('dblclick', { ...at, button: 0, detail: 2 }));
    word?.dispatchEvent(new MouseEvent('mousemove', at));
    for (let tap = 0; tap < 2; tap++) {
      window.dispatchEvent(new KeyboardEvent('keydown', { key: 'Control', ctrlKey: true }));
      window.dispatchEvent(new KeyboardEvent('keyup', { key: 'Control' }));
    }
  }, await middleOf(page, '#offer', 'down'));

  await page.waitForTimeout(1000);
  expect(tray.explains).toHaveLength(0);
  await expect(panelOn(page).panel).toHaveCount(0);
  await expect(pageNoticeOn(page)).toHaveCount(0);
  expect(tray.settingsChanges).toHaveLength(0);
});

test.describe('Pause', () => {
  test('stops every way in: Ctrl+click, double-click and a rest', async ({ page, context, tray, site }) => {
    tray.setSettings({ paused: true, doubleClick: true, dictionaryMode: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { paused: true, doubleClick: true, dictionaryMode: true });

    await ctrlClick(page, '#offer', 'down');
    const offered = await middleOf(page, '#offer', 'offered');
    await page.mouse.dblclick(offered.x, offered.y);
    await restOn(page, await middleOf(page, '#offer', 'job'));

    await page.waitForTimeout(600);
    expect(tray.explains).toHaveLength(0);
    await expect(panelOn(page).panel).toHaveCount(0);
  });

  test('Ctrl twice still turns Dictionary Mode over, and its notice says the dictionary is paused', async ({ page, context, tray, site }) => {
    tray.setSettings({ paused: true });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { ...ALL_OFF, paused: true });

    await tapCtrl(page);

    await expect(pageNoticeOn(page)).toHaveText('حالت دیکشنری روشن شد، ولی دیکشنری موقتاً خاموش است');
    await expect.poll(() => tray.settings.dictionaryMode).toBe(true);
    await restOn(page, await middleOf(page, '#offer', 'job'));
    expect(tray.explains).toHaveLength(0);
    await expect(panelOn(page).panel).toHaveCount(0);
  });

  test('leaves Ctrl+click on a link to the browser, which opens it in a new tab', async ({ page, context, tray, site }) => {
    tray.setSettings({ paused: true });
    await page.goto(site.url('places.html'));
    await settingsKept(context, { ...ALL_OFF, paused: true });

    const opened = context.waitForEvent('page');
    await ctrlClick(page, '#links', 'report');

    expect((await opened).url()).toContain('dark.html');
    expect(tray.explains).toHaveLength(0);
  });

  test('turned on in the app, reaches an open page when its tab next gains focus, and closes its panel', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    await ctrlClick(page, '#offer', 'down');
    await expect(panelOn(page).expression).toHaveText('turn (something) down');

    tray.setSettings({ paused: true });
    const other = await context.newPage();
    await other.goto(site.url('places.html'));
    await page.bringToFront();
    await page.evaluate(() => window.dispatchEvent(new Event('focus')));

    await expect(panelOn(page).panel).toHaveCount(0);
    await ctrlClick(page, '#offer', 'job');
    await page.waitForTimeout(500);
    expect(tray.explains).toHaveLength(1);
  });

  test('a page that missed the Pause gets the app\'s notice: no panel stays, and the page learns of it', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    tray.setSettings({ paused: true });
    tray.reply([{ type: 'notice', kind: 'paused' }]);

    await ctrlClick(page, '#offer', 'down');

    await expect.poll(() => tray.explains.length).toBe(1);
    await expect(panelOn(page).panel).toHaveCount(0);
    await settingsKept(context, { ...ALL_OFF, paused: true });
    await ctrlClick(page, '#offer', 'job');
    await page.waitForTimeout(500);
    expect(tray.explains).toHaveLength(1);
  });

  test('More asked of a panel left open says the dictionary is paused', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, ALL_OFF);
    tray.reply(TURNED_DOWN);
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.moreLink).toBeVisible();
    tray.replyMore([{ type: 'notice', kind: 'paused' }]);

    await panel.moreLink.click();

    await expect(panel.moreStatus).toHaveText('دیکشنری موقتاً خاموش است. آن را در برنامه‌ی دیکشنری دوباره روشن کنید.');
  });
});

test('a switch turned on in the app reaches the page when its tab next gains focus', async ({ page, context, tray, site }) => {
  await page.goto(site.url('article.html'));
  await settingsKept(context, ALL_OFF);
  const readsBefore = tray.settingsReads.length;

  tray.setSettings({ doubleClick: true });
  const other = await context.newPage();
  await other.goto(site.url('places.html'));
  await page.bringToFront();
  await page.evaluate(() => window.dispatchEvent(new Event('focus')));

  await expect.poll(() => tray.settingsReads.length).toBeGreaterThan(readsBefore);
  await settingsKept(context, { ...ALL_OFF, doubleClick: true });
  const { x, y } = await middleOf(page, '#offer', 'down');
  await page.mouse.dblclick(x, y);
  await expect.poll(() => tray.explains.length).toBe(1);
});
