// @ts-check
import { test, expect, ctrlClick, panelOn } from './support/browser.js';
import { EXTENSION_ORIGIN, TURNED_DOWN, TURNED_DOWN_ID } from './support/fake-tray.js';

const SAVED = 'در دفترچه ذخیره شد';
const THE_END = TURNED_DOWN.length - 1;

test('the panel says the Lookup is in the Notebook once it is saved, not before', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const sendTheEnd = tray.replyAndHold(TURNED_DOWN, THE_END);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.inThisSentence).toHaveText('«شغل را به او پیشنهاد دادند، ولی او قبول نکرد.»');
  await expect(panel.saved).toBeEmpty();

  sendTheEnd();
  await expect(panel.saved).toHaveText(SAVED);
});

test('the panel does not say so when the Lookup could not be saved', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  tray.reply([...TURNED_DOWN.slice(0, THE_END), { type: 'end', saved: false }]);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.panel).toHaveAttribute('data-all-ms');   // the end has arrived
  await expect(panel.inThisSentence).not.toBeEmpty();
  await expect(panel.saved).toBeEmpty();
});

test('a notice in place of an Explanation has no saved line', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const panel = panelOn(page);
  await ctrlClick(page, '#offer', 'down');
  await expect(panel.saved).toHaveText(SAVED);

  tray.reply([{ type: 'notice', kind: 'failed' }]);
  await ctrlClick(page, '#offer', 'waited');

  await expect(panel.notice).not.toBeEmpty();
  await expect(panel.saved).toBeEmpty();
});

test('the extension reports how long the first words and the whole first view took', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const secondPieceOfTheMeaning = 6;
  const sendTheRest = tray.replyAndHold(TURNED_DOWN, secondPieceOfTheMeaning);

  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.meaning).not.toBeEmpty();
  expect(tray.timings).toHaveLength(0);   // nothing to report until the whole first view is there
  await page.waitForTimeout(400);
  sendTheRest();

  await expect.poll(() => tray.timings.length).toBe(1);
  const { headers, body } = tray.timings[0];
  expect(headers.origin).toBe(EXTENSION_ORIGIN);
  expect(headers['content-type']).toBe('application/json');
  expect(Object.keys(body).sort()).toEqual(['firstViewMs', 'firstWordsMs', 'lookupId']);
  expect(body.lookupId).toBe(TURNED_DOWN_ID);
  expect(Number.isInteger(body.firstWordsMs)).toBe(true);
  expect(Number.isInteger(body.firstViewMs)).toBe(true);
  expect(body.firstWordsMs).toBeGreaterThanOrEqual(0);
  // The rest came 400 ms after the first words were on screen.
  expect(body.firstViewMs - body.firstWordsMs).toBeGreaterThanOrEqual(350);
  expect(body.firstViewMs).toBeLessThan(30_000);
});

test('a repeat shows the saved answer and its saved line, and reports no times', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const panel = panelOn(page);
  tray.reply([{ type: 'start', repeat: true }, ...TURNED_DOWN.slice(1)]);

  await ctrlClick(page, '#offer', 'down');

  await expect(panel.expression).toHaveText('turn (something) down');
  await expect(panel.inThisSentence).toHaveText('«شغل را به او پیشنهاد دادند، ولی او قبول نکرد.»');
  await expect(panel.saved).toHaveText(SAVED);

  // A new Lookup after it proves the repeat sent no report: the one report is the new Lookup's.
  const waitedId = '01a2474f-a000-7b3c-8d4e-5f6071829305';
  tray.reply([
    { type: 'start', repeat: false },
    { type: 'line', label: 'EXPRESSION', text: 'waited — wait' },
    { type: 'end', saved: true, lookupId: waitedId },
  ]);
  await ctrlClick(page, '#offer', 'waited');
  await expect.poll(() => tray.timings.length).toBe(1);
  await page.waitForTimeout(300);
  expect(tray.timings.map((timing) => timing.body.lookupId)).toEqual([waitedId]);
});

test('no times are reported for a Lookup that was not saved', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const panel = panelOn(page);
  tray.reply([...TURNED_DOWN.slice(0, THE_END), { type: 'end', saved: false }]);
  await ctrlClick(page, '#offer', 'down');
  await expect(panel.panel).toHaveAttribute('data-all-ms');

  tray.reply(TURNED_DOWN);
  await ctrlClick(page, '#offer', 'turned');
  await expect.poll(() => tray.timings.length).toBe(1);
  await page.waitForTimeout(300);
  expect(tray.timings).toHaveLength(1);
});

test('when the answer starts over, the panel shows only the new answer', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  tray.reply([
    { type: 'start', repeat: false },
    { type: 'line', label: 'EXPRESSION', text: 'turned it down — turn (something) down' },
    { type: 'line', label: 'KIND', text: 'phrasal verb' },
    { type: 'line', label: 'MEANING', text: 'نوشته‌ی اول' },
    { type: 'line', label: 'EQUIVALENTS', text: '«رد کردن»' },
    { type: 'restart' },
    { type: 'line', label: 'EXPRESSION', text: 'turned it down — turn down' },
    { type: 'line', label: 'MEANING', text: 'نوشته‌ی دوم' },
    { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
  ]);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.saved).toHaveText(SAVED);
  await expect(panel.expression).toHaveText('turn down');
  await expect(panel.meaning).toHaveText('نوشته‌ی دوم');
  await expect(panel.kind).toBeEmpty();
  await expect(panel.equivalents).toBeEmpty();
});
