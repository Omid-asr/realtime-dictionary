// @ts-check
// The Explanation Language and the text size, both chosen in the app's main window. With
// English chosen the panel speaks English and reads left-to-right throughout; it follows
// the language the answer says it is in, also when the page's copy of the settings is a
// moment behind. The text size shows in the next panel.
import { test, expect, ctrlClick, pageNoticeOn, panelOn, settingsKept, tapCtrl } from './support/browser.js';
import { TURNED_DOWN, TURNED_DOWN_IN_ENGLISH, TURNED_DOWN_IN_ENGLISH_MORE } from './support/fake-tray.js';

const MEANING_IN_ENGLISH = 'To refuse an offer or request, often politely but firmly.';

/** The font the panel draws a part of it in. */
const fontOf = (/** @type {import('@playwright/test').Locator} */ part) => part.evaluate((element) => getComputedStyle(element).fontFamily);

test.describe('with English chosen', () => {
  test.beforeEach(async ({ page, context, tray, site }) => {
    tray.setSettings({ explanationLanguage: 'English' });
    tray.reply(TURNED_DOWN_IN_ENGLISH);
    tray.replyMore(TURNED_DOWN_IN_ENGLISH_MORE);
    await page.goto(site.url('article.html'));
    await settingsKept(context, { explanationLanguage: 'English' });
  });

  test('the panel shows the meaning in English, left-to-right, with no Persian equivalents and English words', async ({ page }) => {
    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).toHaveText('Saved to Notebook');
    await expect(panel.pronunciation).toHaveText('/ˌtɜːn ˈdaʊn/');
    await expect(panel.expression).toHaveText('turn (something) down');
    await expect(panel.kind).toHaveText('phrasal verb');
    await expect(panel.meaning).toHaveText(MEANING_IN_ENGLISH);
    await expect(panel.equivalents).toBeEmpty();
    await expect(panel.moreLink).toHaveText('Example and more');
    await expect(panel.notThisMeaningLink).toHaveText('Not this meaning?');
    await expect(panel.close).toHaveAttribute('aria-label', 'Close');
    // Left-to-right throughout, in the English font: the saved line at the left, the link at the right.
    await expect(panel.box).toHaveAttribute('lang', 'en');
    for (const part of [panel.kind, panel.meaning, panel.moreLink, panel.notThisMeaningLink, panel.saved]) {
      await expect(part).toHaveCSS('direction', 'ltr');
      expect(await fontOf(part)).not.toContain('Vazirmatn');
    }
    const saved = await panel.saved.boundingBox();
    const link = await panel.notThisMeaningLink.boundingBox();
    if (!saved || !link) throw new Error('The bottom line is not on screen.');
    expect(saved.x).toBeLessThan(link.x);
  });

  test('"Example and more" brings the Example, and the warning that matters, in English', async ({ page }) => {
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await panel.moreLink.click();

    await expect(panel.example).toHaveText('She applied for the loan twice, but the bank turned her down both times.');
    await expect(panel.exampleInPersian).toBeEmpty();
    await expect(panel.watchOut).toContainText('Used of people and offers');
    await expect(panel.watchOut).toHaveCSS('direction', 'ltr');
    expect(await panel.watchOut.evaluate((element) => getComputedStyle(element, '::before').content)).toBe('"Watch out: "');
  });

  test('the waiting line, and a notice in place of the answer, are in English', async ({ page, tray }) => {
    const release = tray.replyAndHold([{ type: 'notice', kind: 'key-missing' }], 0);
    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.panel.locator('.looking-up')).toHaveText('Looking up…');
    release();
    await expect(panel.notice).toHaveText("The Anthropic API key isn't entered. Enter it in the dictionary app's main window.");
    await expect(panel.notice).toHaveCSS('direction', 'ltr');
  });

  test('Ctrl twice says in English what it did', async ({ page }) => {
    await tapCtrl(page);

    await expect(pageNoticeOn(page)).toHaveText('Dictionary Mode is on');
    await expect(pageNoticeOn(page)).toHaveCSS('direction', 'ltr');
  });
});

test.describe('the panel follows the language the answer is in', () => {
  test('the page still had Persian when English was chosen: the panel speaks English, and the page reads the settings again', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, { explanationLanguage: 'Persian' });
    // Chosen in the app just now; the page has not heard yet.
    tray.setSettings({ explanationLanguage: 'English' });
    const release = tray.replyAndHold(TURNED_DOWN_IN_ENGLISH, 1);
    const readsBefore = tray.settingsReads.length;

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.panel.locator('.looking-up')).toHaveText('Looking up…');   // the start said English
    release();
    await expect(panel.saved).toHaveText('Saved to Notebook');
    await expect(panel.meaning).toHaveCSS('direction', 'ltr');
    await expect(panel.moreLink).toHaveText('Example and more');
    await expect.poll(() => tray.settingsReads.length).toBeGreaterThan(readsBefore);
    await settingsKept(context, { explanationLanguage: 'English' });
  });

  test('back in Persian, the next panel is Persian again', async ({ page, context, tray, site }) => {
    tray.setSettings({ explanationLanguage: 'English' });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { explanationLanguage: 'English' });
    tray.setSettings({ explanationLanguage: 'Persian' });
    await page.evaluate(() => window.dispatchEvent(new Event('focus')));
    await settingsKept(context, { explanationLanguage: 'Persian' });
    tray.reply(TURNED_DOWN);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).toHaveText('در دفترچه ذخیره شد');
    await expect(panel.meaning).toHaveCSS('direction', 'rtl');
    await expect(panel.box).toHaveAttribute('lang', 'fa');
  });
});

test.describe('the text size', () => {
  for (const [size, scale] of /** @type {const} */ ([['small', 0.9], ['medium', 1], ['large', 1.15]])) {
    test(`${size}: the next panel draws its text, and its width with it, at that size`, async ({ page, context, tray, site }) => {
      tray.setSettings({ textSize: size });
      await page.goto(site.url('article.html'));
      await settingsKept(context, { textSize: size });

      await ctrlClick(page, '#offer', 'down');

      const panel = panelOn(page);
      await expect(panel.saved).not.toBeEmpty();
      const meaningPx = await panel.meaning.evaluate((element) => parseFloat(getComputedStyle(element).fontSize));
      const expressionPx = await panel.expression.evaluate((element) => parseFloat(getComputedStyle(element).fontSize));
      const widthPx = await panel.box.evaluate((element) => element.getBoundingClientRect().width);
      expect(meaningPx).toBeCloseTo(15.5 * scale, 1);
      expect(expressionPx).toBeCloseTo(21 * scale, 1);
      expect(widthPx).toBeCloseTo(350 * scale, 0);
    });
  }

  test('a size chosen while a panel is open shows in the next one', async ({ page, context, tray, site }) => {
    await page.goto(site.url('article.html'));
    await settingsKept(context, { textSize: 'medium' });
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();

    tray.setSettings({ textSize: 'large' });
    await page.evaluate(() => window.dispatchEvent(new Event('focus')));
    await settingsKept(context, { textSize: 'large' });
    await expect(panel.box).toHaveAttribute('data-size', 'medium');

    await ctrlClick(page, '#offer', 'job');
    await expect(panel.box).toHaveAttribute('data-size', 'large');
  });
});
