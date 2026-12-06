// @ts-check
import { test, expect, ctrlClick, highlightedIn, panelOn } from './support/browser.js';

/** The id the tray app remembers the name by: a name is not saved. */
const DANIEL_ID = '01a2474f-9f8a-7b3c-8d4e-5f60718293da';

/** The reply for a plain name: the short answer, not saved, with the id that "Not this meaning?" asks by. */
const DANIEL_IS_A_NAME = [
  { type: 'start', repeat: false },
  { type: 'line', label: 'EXPRESSION', text: 'Daniel — Daniel' },
  { type: 'line', label: 'HIGHLIGHT', text: 'Daniel', spans: [[0, 6]] },
  { type: 'line', label: 'PRONUNCIATION', text: '/ˈdænjəl/' },
  { type: 'line', label: 'KIND', text: 'name', shown: 'نام' },
  { type: 'line', label: 'MEANING', text: 'نامِ کوچکِ مردانه؛ اینجا نامِ کسی است که دست تکان می‌دهد.' },
  { type: 'line', label: 'EQUIVALENTS', text: '«دنیل»' },
  { type: 'end', saved: false, lookupId: DANIEL_ID },
];

/** The id of the Lookup saved when "Not this meaning?" on the name brought an Explanation. */
const SAVED_ID = '01a2474f-9f8a-7b3c-8d4e-5f60718293ee';

/** Another reading of "Daniel": a real Explanation, saved now. */
const DANIEL_AS_A_WORD = [
  { type: 'start', repeat: false },
  { type: 'line', label: 'EXPRESSION', text: 'Daniel — a Daniel' },
  { type: 'line', label: 'HIGHLIGHT', text: 'Daniel', spans: [[0, 6]] },
  { type: 'line', label: 'PRONUNCIATION', text: '/ˈdænjəl/' },
  { type: 'line', label: 'KIND', text: 'word', shown: 'کلمه' },
  { type: 'line', label: 'MEANING', text: 'داورِ دانا و درستکار.' },
  { type: 'line', label: 'EQUIVALENTS', text: '«داورِ دانا»' },
  { type: 'end', saved: true, lookupId: SAVED_ID },
];

const THE_MODEL_SAYS_NOT_ENGLISH = 'این جمله انگلیسی نیست.';

/** The reply when the model does not explain the text: one line, not saved. */
const NO_EXPLANATION = [
  { type: 'start', repeat: false },
  { type: 'line', label: 'NO EXPLANATION', text: THE_MODEL_SAYS_NOT_ENGLISH },
  { type: 'end', saved: false },
];

/** The line the extension shows itself when the browser is sure the text isn't English. */
const NOT_ENGLISH = 'این متن انگلیسی نیست.';

test.describe('a plain name', () => {
  test('gets a short panel: no saved line and no «مثال و توضیح بیشتر», but «این معنی نیست؟»', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    tray.reply(DANIEL_IS_A_NAME);

    await ctrlClick(page, '#waved', 'Daniel');

    const panel = panelOn(page);
    await expect(panel.notThisMeaningLink).toBeVisible();
    await expect(panel.expression).toHaveText('Daniel');
    await expect(panel.pronunciation).toHaveText('/ˈdænjəl/');
    await expect(panel.kind).toHaveText('نام');
    await expect(panel.meaning).toHaveText('نامِ کوچکِ مردانه؛ اینجا نامِ کسی است که دست تکان می‌دهد.');
    await expect(panel.equivalents).toHaveText('«دنیل»');
    await expect(panel.saved).toBeEmpty();
    await expect(panel.moreLink).toBeHidden();
    expect(await highlightedIn(page)).toEqual(['Daniel']);
  });

  test('«این معنی نیست؟» asks by the id the name is remembered by, and a real Explanation it brings is saved', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    tray.reply(DANIEL_IS_A_NAME);
    tray.replyAnother(DANIEL_AS_A_WORD);
    await ctrlClick(page, '#waved', 'Daniel');
    const panel = panelOn(page);

    await panel.notThisMeaningLink.click();

    await expect(panel.kind).toHaveText('کلمه');
    expect(tray.anothers.map((asked) => asked.body)).toEqual([{ lookupId: DANIEL_ID, site: 'localhost' }]);
    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.moreLink).toBeVisible();
    await expect(panel.notThisMeaningLink).toBeVisible();

    // What the links ask from now on, they ask by the saved Lookup.
    await panel.notThisMeaningLink.click();
    await expect.poll(() => tray.anothers.length).toBe(2);
    expect(tray.anothers[1].body).toEqual({ lookupId: SAVED_ID, site: 'localhost' });
  });

  test('a saved word that «این معنی نیست؟» turns into a name gets the short panel of a name', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    tray.reply(DANIEL_AS_A_WORD);
    tray.replyAnother([...DANIEL_IS_A_NAME.slice(1, -1), { type: 'end', saved: false, lookupId: SAVED_ID }]);
    await ctrlClick(page, '#waved', 'Daniel');
    const panel = panelOn(page);
    await expect(panel.moreLink).toBeVisible();

    await panel.notThisMeaningLink.click();

    await expect(panel.kind).toHaveText('نام');
    await expect(panel.notThisMeaningLink).toBeVisible();
    await expect(panel.saved).toBeEmpty();
    await expect(panel.moreLink).toBeHidden();
    expect(tray.anothers.map((asked) => asked.body)).toEqual([{ lookupId: SAVED_ID, site: 'localhost' }]);
  });
});

test.describe('a text the model does not explain', () => {
  test('the panel shows its one line, with no link and nothing lit up', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    tray.reply(NO_EXPLANATION);

    await ctrlClick(page, '#waved', 'stairs');

    const panel = panelOn(page);
    await expect(panel.notice).toHaveText(THE_MODEL_SAYS_NOT_ENGLISH);
    await expect(panel.notice).toHaveCSS('direction', 'rtl');
    await expect(panel.expression).toBeEmpty();
    await expect(panel.saved).toBeEmpty();
    await expect(panel.moreLink).toBeHidden();
    await expect(panel.notThisMeaningLink).toBeHidden();
    expect(await highlightedIn(page)).toEqual([]);

    // The line is not "Couldn't explain this": a click on it does not try again.
    await panel.notice.click();
    await page.waitForTimeout(300);
    expect(tray.explains).toHaveLength(1);
  });

  test('lines the model wrote after that line are not shown', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    tray.reply([...NO_EXPLANATION.slice(0, 2), ...DANIEL_IS_A_NAME.slice(1)]);

    await ctrlClick(page, '#waved', 'stairs');

    const panel = panelOn(page);
    await expect(panel.notThisMeaningLink).toBeHidden();
    await page.waitForTimeout(300);
    await expect(panel.notice).toHaveText(THE_MODEL_SAYS_NOT_ENGLISH);
    await expect(panel.expression).toBeEmpty();
    await expect(panel.meaning).toBeEmpty();
    expect(await highlightedIn(page)).toEqual([]);
  });
});

test.describe('a text that isn\'t English', () => {
  test('when the browser is sure, the panel says so and nothing is asked of the tray app', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));

    await ctrlClick(page, '#german', 'Bahnhof');

    const panel = panelOn(page);
    await expect(panel.notice).toHaveText(NOT_ENGLISH);
    await expect(panel.expression).toBeEmpty();
    await page.waitForTimeout(300);
    expect(tray.explains).toHaveLength(0);
    expect(await highlightedIn(page)).toEqual([]);
  });

  test('a foreign phrase inside an English text is looked up', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));

    await ctrlClick(page, '#phrase', 'vu');

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'vu' });
  });
});

test.describe('a very long sentence', () => {
  const ENGLISH = 'the old man walked slowly along the quiet road and looked at the fields while the wind kept blowing over the hills'.split(' ');

  /**
   * Fills the empty paragraph with English words and no sentence end, with "harbour" as
   * the word at `pointed` and nowhere else; gives back the words.
   */
  async function fillWithWords(/** @type {import('@playwright/test').Page} */ page, /** @type {number} */ count, /** @type {number} */ pointed) {
    const words = Array.from({ length: count }, (_, i) => (i === pointed ? 'harbour' : ENGLISH[i % ENGLISH.length]));
    await page.evaluate((text) => { /** @type {Element} */ (document.querySelector('#long')).textContent = text; }, words.join(' '));
    await page.locator('#long').scrollIntoViewIfNeeded();
    return words;
  }

  test('is sent whole up to about 300 words', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    const words = await fillWithWords(page, 250, 100);

    await ctrlClick(page, '#long', 'harbour');

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'harbour', sentence: words.join(' ') });
  });

  test('beyond that, about 150 words on each side of the pointed word are sent, and the Expression lights up in its place', async ({ page, tray, site }) => {
    await page.goto(site.url('other-texts.html'));
    const words = await fillWithWords(page, 400, 200);
    const sent = words.slice(50, 351).join(' ');
    const wordStart = sent.indexOf('harbour');
    tray.reply([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'harbour — harbour' },
      { type: 'line', label: 'HIGHLIGHT', text: 'harbour', spans: [[wordStart, 7]] },
      { type: 'end', saved: false },
    ]);

    await ctrlClick(page, '#long', 'harbour');

    await expect.poll(() => tray.explains.length).toBe(1);
    expect(tray.explains[0].body).toMatchObject({ word: 'harbour', wordStart, sentence: sent });
    expect(sent.split(' ')).toHaveLength(301);
    await expect(panelOn(page).expression).toHaveText('harbour');
    expect(await highlightedIn(page)).toEqual(['harbour']);
  });
});
