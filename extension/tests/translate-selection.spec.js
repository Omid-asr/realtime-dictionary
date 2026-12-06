// @ts-check
// Translation of selected text: the reader selects any stretch of a page, holds Ctrl and
// clicks on the selection, and the panel streams its Persian. A Ctrl+click off the
// selection, or on a selection of one word, is a Lookup as before. The selection stays as
// the reader made it. A Translation is never saved, and nothing of it starts where the
// reader types, while paused, or on a site turned off.
import {
  test, expect, BROWSER_NAME, boxOf, ctrlClick, ctrlClickAt, middleOf, panelOn, select, selectedIn, settingsKept,
} from './support/browser.js';
import { OFFER_IN_PERSIAN, TWO_PARAGRAPHS_IN_PERSIAN, TURNED_DOWN } from './support/fake-tray.js';

/** @typedef {import('@playwright/test').Page} Page */

/** The sentence selected in the fixture page. */
const SENTENCE = 'They offered him the job, but he turned it down.';

/** The Translation of that sentence, as its pieces join up. */
const SENTENCE_IN_PERSIAN = 'کار را به او پیشنهاد دادند، ولی او قبول نکرد.';

/** How far the panel keeps from the window's edges and from the text. */
const GAP = 16;

const PERSIAN_FONT = /^"?Realtime Dictionary Vazirmatn/;

/**
 * Selects with the mouse, as the reader does: presses at the first letter of `from` and
 * lets go at the last letter of `to`, both in an element's text.
 *
 * @param {Page} page
 * @param {string} selector
 * @param {string} from
 * @param {string} to
 */
async function dragToSelect(page, selector, from, to) {
  const start = await boxOf(page, selector, from);
  const end = await boxOf(page, selector, to);
  await page.mouse.move(start.left + 1, (start.top + start.bottom) / 2);
  await page.mouse.down();
  await page.mouse.move(end.right - 1, (end.top + end.bottom) / 2, { steps: 6 });
  await page.mouse.up();
}

/** Selects the sentence and Ctrl+clicks on it, and waits until the whole Translation is there. */
async function translateTheSentence(/** @type {Page} */ page) {
  await select(page, ['#offer', SENTENCE]);
  await ctrlClick(page, '#offer', 'job');
  const panel = panelOn(page);
  await expect(panel.turnOffLink).toBeVisible();
  return panel;
}

test.describe('what is sent', () => {
  test('Ctrl+click on text the reader selected sends exactly that text, with the page it is on; no Lookup, and the text stays selected', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await dragToSelect(page, '#offer', 'They', 'down.');
    expect(await selectedIn(page)).toBe(SENTENCE);

    await ctrlClick(page, '#offer', 'job');

    await expect(panelOn(page).translation).toHaveText(SENTENCE_IN_PERSIAN);
    expect(tray.translates.map((sent) => sent.body)).toEqual([{
      text: SENTENCE,
      pageTitle: 'A job offer | Example Stories',
      pageUrl: site.url('article.html'),
      site: 'localhost',
      browser: BROWSER_NAME,
    }]);
    expect(tray.explains).toHaveLength(0);
    expect(await selectedIn(page)).toBe(SENTENCE);
  });

  test('a selection over paragraphs is sent as the browser gives it, each paragraph on lines of its own', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const selected = await select(page, ['#offer', 'Daniel'], ['#wrapped', "She didn't agree."]);
    expect(selected).toContain('Nobody understood why.\n');

    await ctrlClick(page, '#wrapped', 'gamble');

    await expect.poll(() => tray.translates.length).toBe(1);
    expect(tray.translates[0].body.text).toBe(selected);
    expect(await selectedIn(page)).toBe(selected);
  });

  test('a Ctrl+click on the selection but not on a word, on its punctuation, translates it too', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await select(page, ['#offer', SENTENCE]);

    // The comma after "job": the first in the paragraph.
    await ctrlClickAt(page, await middleOf(page, '#offer', ','));

    await expect.poll(() => tray.translates.length).toBe(1);
    expect(tray.translates[0].body.text).toBe(SENTENCE);
  });
});

test.describe('what the panel shows', () => {
  test('until the first words, a line that says the Translation is coming; then the Persian as it arrives, right to left, in the panel\'s Persian font', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const release = tray.replyTranslationAndHold(OFFER_IN_PERSIAN, 1);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    const panel = panelOn(page);
    await expect(panel.waiting).toHaveText('در حال ترجمه…');
    await expect(panel.waiting).toHaveCSS('direction', 'rtl');
    await expect(panel.expression).toBeEmpty();
    release();
    await expect(panel.translation).toHaveText(SENTENCE_IN_PERSIAN);
    await expect(panel.waiting).toBeEmpty();
    await expect(panel.translation).toHaveCSS('direction', 'rtl');
    await expect(panel.translation).toHaveCSS('text-align', 'right');
    await expect(panel.translation).toHaveCSS('font-family', PERSIAN_FONT);
    await expect(panel.translation).toHaveCSS('font-size', '15.5px');
  });

  test('the paragraphs of the Translation stay apart', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.replyTranslation(TWO_PARAGRAPHS_IN_PERSIAN);
    await select(page, ['#offer', 'Daniel'], ['#wrapped', "She didn't agree."]);

    await ctrlClick(page, '#wrapped', 'gamble');

    const panel = panelOn(page);
    await expect(panel.turnOffLink).toBeVisible();
    const whole = TWO_PARAGRAPHS_IN_PERSIAN.flatMap((event) => (event.type === 'line' ? [event.text] : [])).join('');
    expect(await panel.translation.evaluate((element) => /** @type {HTMLElement} */ (element).innerText)).toBe(whole);
  });

  test('nothing of a Lookup: no pronunciation, kind, equivalents, More, «این معنی نیست؟» or saved line; «در این سایت خاموش شود» once it has ended', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const release = tray.replyTranslationAndHold(OFFER_IN_PERSIAN, OFFER_IN_PERSIAN.length - 1);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    const panel = panelOn(page);
    await expect(panel.translation).toHaveText(SENTENCE_IN_PERSIAN);
    await expect(panel.turnOffLink).toBeHidden();
    release();
    await expect(panel.turnOffLink).toHaveText('در این سایت خاموش شود');
    await expect(panel.turnOffLink).toBeVisible();
    for (const part of [panel.pronunciation, panel.expression, panel.kind, panel.meaning, panel.equivalents, panel.saved, panel.notice]) {
      await expect(part).toBeEmpty();
    }
    await expect(panel.moreLink).toBeHidden();
    await expect(panel.notThisMeaningLink).toBeHidden();
    expect(await page.evaluate(() => CSS.highlights.get('realtime-dictionary')?.size ?? 0)).toBe(0);
  });

  test('at the reader\'s text size', async ({ page, context, tray, site }) => {
    tray.setSettings({ textSize: 'large' });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { textSize: 'large' });

    const panel = await translateTheSentence(page);

    const px = await panel.translation.evaluate((element) => parseFloat(getComputedStyle(element).fontSize));
    expect(px).toBeCloseTo(15.5 * 1.15, 1);
  });

  test('with English chosen, the panel\'s own words are English, and the Translation is still Persian, right to left', async ({ page, context, tray, site }) => {
    tray.setSettings({ explanationLanguage: 'English' });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { explanationLanguage: 'English' });
    const release = tray.replyTranslationAndHold([{ ...OFFER_IN_PERSIAN[0], language: 'English' }, ...OFFER_IN_PERSIAN.slice(1)], 1);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    const panel = panelOn(page);
    await expect(panel.waiting).toHaveText('Translating…');
    release();
    await expect(panel.translation).toHaveText(SENTENCE_IN_PERSIAN);
    await expect(panel.translation).toHaveCSS('direction', 'rtl');
    await expect(panel.translation).toHaveCSS('font-family', PERSIAN_FONT);
    await expect(panel.turnOffLink).toHaveText('Turn off on this site');
    await expect(panel.box).toHaveAttribute('lang', 'en');
  });

  test('a text too long to translate at once gets one line, and nothing to click', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.replyTranslation([{ type: 'notice', kind: 'too-long' }]);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    const panel = panelOn(page);
    await expect(panel.notice).toHaveText('این متن برای یک‌بار ترجمه بلند است. بخش کوتاه‌تری را انتخاب کنید.');
    await expect(panel.notice).not.toHaveAttribute('data-action');
    await expect(panel.translation).toBeEmpty();
    await panel.notice.click();
    await page.waitForTimeout(300);
    expect(tray.translates).toHaveLength(1);
  });

  test('in English, the line for a text too long is English', async ({ page, context, tray, site }) => {
    tray.setSettings({ explanationLanguage: 'English' });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { explanationLanguage: 'English' });
    tray.replyTranslation([{ type: 'notice', kind: 'too-long' }]);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    await expect(panelOn(page).notice).toHaveText('This text is too long to translate at once. Select a shorter part.');
  });

  test('when it fails, its own line says so, and a click on it asks again for the same text', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.replyTranslation([{ type: 'notice', kind: 'failed' }]);
    await select(page, ['#offer', SENTENCE]);
    await ctrlClick(page, '#offer', 'job');
    const panel = panelOn(page);
    await expect(panel.notice).toHaveText('نشد این را ترجمه کنم. برای امتحان دوباره کلیک کنید.');
    await page.evaluate(() => getSelection()?.removeAllRanges());

    tray.replyTranslation(OFFER_IN_PERSIAN);
    await panel.notice.click();

    await expect(panel.translation).toHaveText(SENTENCE_IN_PERSIAN);
    await expect(panel.notice).toBeEmpty();
    expect(tray.translates.map((sent) => sent.body.text)).toEqual([SENTENCE, SENTENCE]);
  });

  test('cut short by the most the model may write, the Translation gives way to the line for a text too long', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.replyTranslation([...OFFER_IN_PERSIAN.slice(0, -1), { type: 'notice', kind: 'too-long' }]);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    const panel = panelOn(page);
    await expect(panel.notice).toHaveText('این متن برای یک‌بار ترجمه بلند است. بخش کوتاه‌تری را انتخاب کنید.');
    await expect(panel.translation).toBeEmpty();
    await expect(panel.turnOffLink).toBeVisible();
  });

  test('the $20 stop has the same line as for a Lookup', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.replyTranslation([{ type: 'notice', kind: 'month-limit' }]);
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    await expect(panelOn(page).notice).toHaveText('جست‌وجو تا اول ماه بعد متوقف است (سقف ۲۰ دلار در ماه).');
  });
});

test.describe('closing it, and what takes its place', () => {
  test('it closes on Esc, on a click outside it, and on its ✕', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await translateTheSentence(page);
    await page.keyboard.press('Escape');
    await expect(panel.panel).toHaveCount(0);

    await translateTheSentence(page);
    await page.mouse.click(5, 300);
    await expect(panel.panel).toHaveCount(0);

    await translateTheSentence(page);
    await panel.close.click();
    await expect(panel.panel).toHaveCount(0);
  });

  test('closed while it arrives, it is no longer waited for', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.replyTranslationAndHold(OFFER_IN_PERSIAN, 2);
    await select(page, ['#offer', SENTENCE]);
    await ctrlClick(page, '#offer', 'job');
    const panel = panelOn(page);
    await expect(panel.translation).not.toBeEmpty();

    await page.keyboard.press('Escape');

    await expect(panel.panel).toHaveCount(0);
    await expect.poll(() => tray.repliesCutShort).toEqual(['/translate']);
  });

  test('a Lookup takes its place, and a Translation takes the place of a Lookup', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const panel = await translateTheSentence(page);

    await ctrlClick(page, '#wrapped', 'gamble');
    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.translation).toBeEmpty();
    await expect(panel.panel).toHaveCount(1);

    await select(page, ['#offer', SENTENCE]);
    await ctrlClick(page, '#offer', 'job');
    await expect(panel.translation).toHaveText(SENTENCE_IN_PERSIAN);
    await expect(panel.meaning).toBeEmpty();
    await expect(panel.saved).toBeEmpty();
    await expect(panel.panel).toHaveCount(1);
  });
});

test.describe('what is no Translation', () => {
  test('a Ctrl+click on a word outside the selection is a Lookup, and the selection is left alone', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#wrapped', 'gamble');

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'gamble' });
    expect(tray.translates).toHaveLength(0);
    await expect(panelOn(page).saved).not.toBeEmpty();
    expect(await selectedIn(page)).toBe(SENTENCE);
  });

  test('a selection of one word is a Lookup of that word, in its sentence', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await dragToSelect(page, '#offer', 'turned', 'turned');
    expect(await selectedIn(page)).toBe('turned');

    await ctrlClick(page, '#offer', 'turned');

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'turned', sentence: SENTENCE });
    expect(tray.translates).toHaveLength(0);
    expect(await selectedIn(page)).toBe('turned');
  });

  test('nothing happens for a selection in a text box or an editable area', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#editable').scrollIntoViewIfNeeded();

    await select(page, ['#editable', 'Words the reader edits']);
    await ctrlClick(page, '#editable', 'reader');
    const area = page.locator('#area');
    await area.evaluate((element) => {
      const box = /** @type {HTMLTextAreaElement} */ (element);
      box.focus();
      box.setSelectionRange(0, 15);
    });
    const { x, y, width, height } = /** @type {{ x: number, y: number, width: number, height: number }} */ (await area.boundingBox());
    await ctrlClickAt(page, { x: x + width / 4, y: y + height / 4 });
    await page.waitForTimeout(300);

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(tray.translates).toHaveLength(0);
    expect(tray.explains).toHaveLength(0);
  });

  test('a selection that begins where the reader types is never translated: a Ctrl+click on a word past it is a Lookup, and the selection stays', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#editable').scrollIntoViewIfNeeded();
    await select(page, ['#editable', 'Words'], ['#note', 'by noon.']);
    const range = () => page.evaluate(() => {
      const { startContainer, startOffset, endContainer, endOffset } = getSelection()?.getRangeAt(0) ?? new Range();
      return [startContainer.textContent, startOffset, endContainer.textContent, endOffset];
    });
    const before = await range();

    await ctrlClick(page, '#note', 'cleared');

    await expect(panelOn(page).saved).not.toBeEmpty();
    expect(tray.explains.map((request) => request.body.word)).toEqual(['cleared']);
    expect(tray.translates).toHaveLength(0);
    expect(await range()).toEqual(before);
  });

  for (const [why, setting] of /** @type {[string, { paused?: boolean, sitesOff?: string[] }][]} */ ([
    ['while paused', { paused: true }],
    ['on a site turned off', { sitesOff: ['localhost'] }],
  ])) {
    test(`nothing happens ${why}`, async ({ page, context, tray, site }) => {
      tray.setSettings(setting);
      await page.goto(site.url('article.html'));
      await settingsKept(context, setting);
      await select(page, ['#offer', SENTENCE]);

      await ctrlClick(page, '#offer', 'job');
      await page.waitForTimeout(300);

      await expect(panelOn(page).panel).toHaveCount(0);
      expect(tray.translates).toHaveLength(0);
    });
  }

  test('paused in the app since this page heard: the panel closes, and the page reads the settings again', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, { paused: false });
    tray.setSettings({ paused: true });
    tray.replyTranslation([{ type: 'notice', kind: 'paused' }]);
    const readsBefore = tray.settingsReads.length;
    await select(page, ['#offer', SENTENCE]);

    await ctrlClick(page, '#offer', 'job');

    await expect.poll(() => tray.translates.length).toBe(1);
    await expect(panelOn(page).panel).toHaveCount(0);
    await expect.poll(() => tray.settingsReads.length).toBeGreaterThan(readsBefore);
    await settingsKept(context, { paused: true });
  });

  test('a click made by the page\'s own script translates nothing', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await select(page, ['#offer', SENTENCE]);
    const at = await middleOf(page, '#offer', 'job');

    await page.evaluate(({ x, y }) => {
      document.elementFromPoint(x, y)?.dispatchEvent(
        new MouseEvent('click', { clientX: x, clientY: y, ctrlKey: true, button: 0, bubbles: true }));
    }, at);
    await page.waitForTimeout(300);

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(tray.translates).toHaveLength(0);
  });
});

test.describe('where the panel opens', () => {
  test('by the right edge of the window, when that misses the column of the selected text', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    const panel = await translateTheSentence(page);

    const place = /** @type {{ x: number, y: number }} */ (await panel.box.boundingBox());
    const column = /** @type {{ x: number, width: number }} */ (await page.locator('#offer').boundingBox());
    expect(place.x).toBeGreaterThan(column.x + column.width);
    expect(place.y).toBeCloseTo(GAP, 0);
  });

  test('as a card that keeps clear of all of the selected text when the text runs across the window', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await page.addStyleTag({ content: 'body { max-width: none !important; margin: 20px !important; }' });
    tray.replyTranslation(TWO_PARAGRAPHS_IN_PERSIAN);
    await select(page, ['#offer', 'Daniel'], ['#wrapped', "She didn't agree."]);

    // On the first paragraph: the card keeps clear of the second one too.
    await ctrlClick(page, '#offer', 'job');

    const panel = panelOn(page);
    await expect(panel.turnOffLink).toBeVisible();
    const place = /** @type {{ y: number }} */ (await panel.box.boundingBox());
    const end = await boxOf(page, '#wrapped', "She didn't agree.");
    expect(place.y).toBeCloseTo(end.bottom + GAP, 0);
  });
});
