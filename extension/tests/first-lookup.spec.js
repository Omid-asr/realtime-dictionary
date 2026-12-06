// @ts-check
import { test, expect, backgroundScriptGoesAway, ctrlClick, middleOf, panelOn, BROWSER_NAME } from './support/browser.js';
import { EXTENSION_ORIGIN, TURNED_DOWN } from './support/fake-tray.js';

test('Ctrl+click on a word sends the word, its sentence and the page to the tray app', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));

  await ctrlClick(page, '#offer', 'down');

  await expect.poll(() => tray.explains.length).toBe(1);
  expect(tray.explains[0].body).toEqual({
    word: 'down',
    wordStart: 43,
    sentence: 'They offered him the job, but he turned it down.',
    before: 'Daniel had waited months for the call.',
    after: 'Nobody understood why.',
    pageTitle: 'A job offer | Example Stories',
    pageUrl: site.url('article.html'),
    site: 'localhost',
    browser: BROWSER_NAME,
    trigger: 'ctrl-click',
  });
});

test('the panel shows the Explanation the tray app streams', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  tray.reply(TURNED_DOWN);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.pronunciation).toHaveText('/ˌtɜːn ˈdaʊn/');
  await expect(panel.expression).toHaveText('turn (something) down');
  await expect(panel.kind).toHaveText('فعل عبارتی');
  await expect(panel.meaning).toHaveText('پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).');
  await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
  await expect(panel.panel).toBeInViewport();
});

test('the first words show before the answer is complete', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const secondPieceOfTheMeaning = 6;
  const sendTheRest = tray.replyAndHold(TURNED_DOWN, secondPieceOfTheMeaning);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.pronunciation).toHaveText('/ˌtɜːn ˈdaʊn/');
  await expect(panel.meaning).toHaveText('پیشنهاد یا درخواستی را قبول نکردن');
  await expect(panel.equivalents).toBeEmpty();

  sendTheRest();
  await expect(panel.meaning).toHaveText('پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).');
  await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
});

test('the extension has its fixed id and calls the tray app from its background script', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));

  await ctrlClick(page, '#offer', 'down');

  await expect.poll(() => tray.explains.length).toBe(1);
  expect(tray.explains[0].headers.origin).toBe(EXTENSION_ORIGIN);
  expect(tray.explains[0].headers.host).toBe(`127.0.0.1:${tray.port}`);
  expect(tray.explains[0].headers['content-type']).toBe('application/json');
  expect(tray.healthChecks.length).toBeGreaterThan(0);
  expect(tray.healthChecks[0].origin).toBe(EXTENSION_ORIGIN);
});

test('a sentence is found across line ends in the page source, markup and abbreviations', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));

  await ctrlClick(page, '#wrapped', 'shot');

  await expect.poll(() => tray.explains.length).toBe(1);
  expect(tray.explains[0].body).toMatchObject({
    word: 'shot',
    wordStart: 36,
    sentence: 'Mr. Carter said the plan was a long shot, e.g. a gamble.',
    before: 'Nobody understood why.',   // the last sentence of the paragraph before
    after: "She didn't agree.",
  });
});

test('a word with an apostrophe or a hyphen inside it is one word', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));

  await ctrlClick(page, '#wrapped', 'didn');
  await expect.poll(() => tray.explains.length).toBe(1);
  expect(tray.explains[0].body).toMatchObject({ word: "didn't", wordStart: 4, sentence: "She didn't agree." });

  await ctrlClick(page, '#mixed', 'front');
  await expect.poll(() => tray.explains.length).toBe(2);
  expect(tray.explains[1].body).toMatchObject({ word: 'up-front' });
});

test('nothing happens without Ctrl, on empty space, on a number or on a word in another script', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));

  const down = await middleOf(page, '#offer', 'down');
  await page.mouse.click(down.x, down.y);                 // no Ctrl

  await page.keyboard.down('Control');
  const gap = await page.locator('#gap').boundingBox();
  if (!gap) throw new Error('The fixture has no gap.');
  await page.mouse.click(gap.x + gap.width / 2, gap.y + gap.height / 2);
  const number = await middleOf(page, '#mixed', '1,250');
  await page.mouse.click(number.x, number.y);
  const persian = await middleOf(page, '#mixed', 'نیمی');
  await page.mouse.click(persian.x, persian.y);
  await page.keyboard.up('Control');

  // A real Lookup after them proves the earlier clicks sent nothing.
  await ctrlClick(page, '#offer', 'down');
  await expect.poll(() => tray.explains.length).toBe(1);
  expect(tray.explains[0].body.word).toBe('down');
});

test('a new Ctrl+click replaces the Explanation in the panel', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const panel = panelOn(page);
  await ctrlClick(page, '#offer', 'down');
  await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');

  tray.reply([
    { type: 'start', repeat: false },
    { type: 'line', label: 'EXPRESSION', text: 'waited — wait' },
    { type: 'line', label: 'KIND', text: 'word' },
    { type: 'end', saved: false },
  ]);
  await ctrlClick(page, '#offer', 'waited');

  await expect(panel.expression).toHaveText('wait');
  await expect(panel.kind).toHaveText('word');
  await expect(panel.meaning).toBeEmpty();
  await expect(panel.equivalents).toBeEmpty();
  await expect(page.locator('#realtime-dictionary-panel')).toHaveCount(1);
});

test('the ✕ closes the panel', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const panel = panelOn(page);
  await ctrlClick(page, '#offer', 'down');
  await expect(panel.meaning).not.toBeEmpty();

  await panel.close.click();

  await expect(panel.panel).toHaveCount(0);
});

test('the panel says so when the tray app has no API key', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  tray.reply([{ type: 'notice', kind: 'key-missing' }]);

  await ctrlClick(page, '#offer', 'down');

  await expect(panelOn(page).notice).toHaveText('کلید Anthropic وارد نشده است. آن را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.');
});

test('the panel says so when Anthropic refused the API key', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  tray.reply([{ type: 'notice', kind: 'key-rejected' }]);

  await ctrlClick(page, '#offer', 'down');

  await expect(panelOn(page).notice).toHaveText('Anthropic کلید واردشده را قبول نکرد. کلید درست را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.');
});

test('a notice stays in the panel after the background script has gone to sleep', async ({ page, tray, site, context }) => {
  await page.goto(site.url('article.html'));
  tray.reply([{ type: 'notice', kind: 'key-missing' }]);
  await ctrlClick(page, '#offer', 'down');
  const notice = panelOn(page).notice;
  await expect(notice).toHaveText('کلید Anthropic وارد نشده است. آن را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.');

  await backgroundScriptGoesAway(context);

  await expect(notice).toHaveText('کلید Anthropic وارد نشده است. آن را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.');
});

test('an Explanation that arrived whole stays when the connection to the tray app breaks right after it', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  tray.replyAndBreakOff(TURNED_DOWN);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.saved).not.toBeEmpty();
  await page.waitForTimeout(1000);   // the connection has broken by now
  await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
  await expect(panel.saved).not.toBeEmpty();
  await expect(panel.notice).toBeHidden();
});

test('the panel says so when the background script goes away in the middle of an answer', async ({ page, tray, site, context }) => {
  await page.goto(site.url('article.html'));
  const equivalents = 7;
  tray.replyAndHold(TURNED_DOWN, equivalents);
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.meaning).not.toBeEmpty();

  await backgroundScriptGoesAway(context);

  await expect(panel.notice).toHaveText('نشد این را توضیح بدهم. برای امتحان دوباره کلیک کنید.');
});
