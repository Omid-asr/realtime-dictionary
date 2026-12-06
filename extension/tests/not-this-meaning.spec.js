// @ts-check
import { test, expect, backgroundScriptSleeps, backgroundScriptStartedAfresh, ctrlClick, highlightedIn, panelOn } from './support/browser.js';
import { DOWN_ALONE, EXTENSION_ORIGIN, NO_OTHER_READING, TURNED_DOWN, TURNED_DOWN_ID, TURNED_DOWN_MORE } from './support/fake-tray.js';

const NOT_THIS_MEANING = 'این معنی نیست؟';
const FINDING_ANOTHER = 'در حال یافتن معنی دیگر…';
const NO_OTHER_MEANING_CAME = 'نشد معنی دیگری پیدا کنم. دوباره امتحان کنید.';
const ONLY_THIS_READING = 'در این جمله فقط همین معنی ممکن است.';
const EXAMPLE = 'She applied for the loan twice, but the bank turned her down both times.';
const THE_END = TURNED_DOWN.length - 1;
const THE_MEANING = DOWN_ALONE.findIndex((event) => 'label' in event && event.label === 'MEANING');

/** Opens the panel for "turned it down" and waits until its bottom line has the link. */
async function lookUpTurnedDown(/** @type {import('@playwright/test').Page} */ page, /** @type {{ url: (page: string) => string }} */ site) {
  await page.goto(site.url('article.html'));
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.notThisMeaningLink).toBeVisible();
  return panel;
}

/** What the panel shows of the first answer, "turn (something) down". */
async function expectTheFirstAnswer(/** @type {ReturnType<typeof panelOn>} */ panel, /** @type {import('@playwright/test').Page} */ page) {
  await expect(panel.expression).toHaveText('turn (something) down');
  await expect(panel.pronunciation).toHaveText('/ˌtɜːn ˈdaʊn/');
  await expect(panel.kind).toHaveText('فعل عبارتی');
  await expect(panel.meaning).toHaveText('پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).');
  await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
  await expect(panel.saved).toBeVisible();
  expect(await highlightedIn(page)).toEqual(['turned', 'down']);
}

/** What the panel shows of the other reading, "down" alone. */
async function expectTheOtherReading(/** @type {ReturnType<typeof panelOn>} */ panel, /** @type {import('@playwright/test').Page} */ page) {
  await expect(panel.equivalents).toHaveText('«پایین»');
  await expect(panel.expression).toHaveText('down');
  await expect(panel.pronunciation).toHaveText('/daʊn/');
  await expect(panel.kind).toHaveText('کلمه');
  await expect(panel.meaning).toHaveText('به سمتِ پایین.');
  expect(await highlightedIn(page)).toEqual(['down']);
}

test.describe('the link', () => {
  test('it stands in the bottom line beside the saved line once the Lookup is saved, not before', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const sendTheEnd = tray.replyAndHold(TURNED_DOWN, THE_END);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.equivalents).not.toBeEmpty();
    await expect(panel.notThisMeaningLink).toBeHidden();

    sendTheEnd();
    await expect(panel.notThisMeaningLink).toBeVisible();
    await expect(panel.notThisMeaningLink).toHaveText(NOT_THIS_MEANING);
    await expect(panel.notThisMeaningLink).toHaveCSS('direction', 'rtl');
    await expect(panel.notThisMeaningLink).toHaveCSS('cursor', 'pointer');
    await expect(panel.notThisMeaningLink).toHaveCSS('font-family', /^"?Realtime Dictionary Vazirmatn/);
    const more = await panel.moreLink.boundingBox();
    const saved = await panel.saved.boundingBox();
    const link = await panel.notThisMeaningLink.boundingBox();
    if (!more || !saved || !link) throw new Error('The panel is not on screen.');
    // One line, read right to left: the saved line first, the link at its other end.
    expect(Math.abs((link.y + link.height / 2) - (saved.y + saved.height / 2))).toBeLessThan(4);
    expect(link.x + link.width).toBeLessThanOrEqual(saved.x);
    expect(link.y).toBeGreaterThanOrEqual(more.y + more.height);
    expect(tray.anothers).toHaveLength(0);   // nothing is asked for until the reader clicks
  });

  test('a Lookup that could not be saved has no link', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([...TURNED_DOWN.slice(0, THE_END), { type: 'end', saved: false }]);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.panel).toHaveAttribute('data-all-ms');   // the end has arrived
    await expect(panel.notThisMeaningLink).toBeHidden();
  });

  test('a Lookup that is repeated from the Notebook has the link too', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([{ type: 'start', repeat: true }, ...TURNED_DOWN.slice(1)]);

    await ctrlClick(page, '#offer', 'down');

    await expect(panelOn(page).notThisMeaningLink).toBeVisible();
  });
});

test.describe('a click on the link', () => {
  test('asks the tray app for another meaning of this Lookup and shows the new Explanation in place of the first', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);

    await panel.notThisMeaningLink.click();

    await expectTheOtherReading(panel, page);
    expect(tray.anothers).toHaveLength(1);
    expect(tray.anothers[0].body).toEqual({ lookupId: TURNED_DOWN_ID, site: 'localhost' });
    expect(tray.anothers[0].headers.origin).toBe(EXTENSION_ORIGIN);
    expect(tray.anothers[0].headers['content-type']).toBe('application/json');
    expect(tray.explains).toHaveLength(1);

    // The new answer is a saved one like the first: the saved line and both links are under it.
    await expect(panel.saved).toBeVisible();
    await expect(panel.moreLink).toBeVisible();
    await expect(panel.notThisMeaningLink).toBeVisible();
    await expect(panel.anotherMeaningStatus).toBeHidden();
  });

  test('while the other meaning is on its way the first answer stays, and the panel says so', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const sendTheAnswer = tray.replyAnotherAndHold(DOWN_ALONE, 0);

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText(FINDING_ANOTHER);
    await expect(panel.anotherMeaningStatus).toHaveCSS('direction', 'rtl');
    await expect(panel.notThisMeaningLink).toBeHidden();
    await expect(panel.moreLink).toBeHidden();   // no Example of an answer that may be on its way out
    await expectTheFirstAnswer(panel, page);

    sendTheAnswer();
    await expectTheOtherReading(panel, page);
    await expect(panel.anotherMeaningStatus).toBeHidden();
  });

  test('the new Explanation takes the place of the first from its first line on', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const sendTheRest = tray.replyAnotherAndHold(DOWN_ALONE, THE_MEANING);

    await panel.notThisMeaningLink.click();

    await expect(panel.kind).toHaveText('کلمه');
    await expect(panel.expression).toHaveText('down');
    await expect(panel.meaning).toBeHidden();
    await expect(panel.equivalents).toBeHidden();
    await expect(panel.saved).toBeHidden();
    await expect(panel.moreLink).toBeHidden();
    await expect(panel.notThisMeaningLink).toBeHidden();
    await expect(panel.anotherMeaningStatus).toBeHidden();
    expect(await highlightedIn(page)).toEqual(['down']);

    sendTheRest();
    await expectTheOtherReading(panel, page);
    await expect(panel.saved).toBeVisible();
  });

  test('the Example of the first answer goes with it, and the new answer has its own', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await panel.moreLink.click();
    await expect(panel.example).toHaveText(EXAMPLE);

    await panel.notThisMeaningLink.click();

    await expectTheOtherReading(panel, page);
    await expect(panel.example).toBeHidden();
    await expect(panel.exampleInPersian).toBeHidden();
    await expect(panel.moreLink).toBeVisible();

    tray.replyMore([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXAMPLE', text: 'The cat climbed down.', spans: [[16, 4]] },
      { type: 'line', label: 'TRANSLATION', text: '«گربه پایین آمد.»' },
      { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
    ]);
    await panel.moreLink.click();

    await expect(panel.example).toHaveText('The cat climbed down.');
    await expect(panel.exampleMarks).toHaveText(['down']);
    expect(tray.mores).toHaveLength(2);
    await expect(panel.notThisMeaningLink).toBeVisible();
  });

  test('the reader can ask again on the new answer', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await panel.notThisMeaningLink.click();
    await expectTheOtherReading(panel, page);

    tray.replyAnother([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'turned — turn' },
      { type: 'line', label: 'HIGHLIGHT', text: 'turned', spans: [[33, 6]] },
      { type: 'line', label: 'KIND', text: 'word', shown: 'کلمه' },
      { type: 'line', label: 'MEANING', text: 'چرخیدن.' },
      { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
    ]);
    await panel.notThisMeaningLink.click();

    await expect(panel.meaning).toHaveText('چرخیدن.');
    await expect(panel.expression).toHaveText('turn');
    await expect(panel.equivalents).toBeHidden();   // the second answer's, not the third's
    expect(await highlightedIn(page)).toEqual(['turned']);
    expect(tray.anothers).toHaveLength(2);
    expect(tray.anothers[1].body).toEqual({ lookupId: TURNED_DOWN_ID, site: 'localhost' });
  });

  test('leaves the focus in the page and the panel open', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const note = page.locator('#note');
    await note.focus();
    await page.keyboard.type('ab');

    await panel.notThisMeaningLink.click();
    await expectTheOtherReading(panel, page);
    await panel.meaning.click();
    await page.keyboard.type('cd');

    await expect(note).toBeFocused();
    await expect(note).toHaveValue('abcd');
    await expect(panel.box).toBeVisible();
  });

  test('works after the background script has gone to sleep', async ({ page, tray, site, context }) => {
    const panel = await lookUpTurnedDown(page, site);
    await backgroundScriptSleeps(context);

    await panel.notThisMeaningLink.click();

    await expectTheOtherReading(panel, page);
    expect(await backgroundScriptStartedAfresh(context)).toBe(true);
  });

  test('when the answer starts over, only the new one shows', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    tray.replyAnother([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'it down — it down' },
      { type: 'line', label: 'HIGHLIGHT', text: 'it | down', spans: [[40, 2], [43, 4]] },
      { type: 'line', label: 'MEANING', text: 'نوشته‌ی اول' },
      { type: 'line', label: 'EQUIVALENTS', text: '«اولی»' },
      { type: 'restart' },
      ...DOWN_ALONE.slice(1),
    ]);

    await panel.notThisMeaningLink.click();

    await expectTheOtherReading(panel, page);
    await expect(panel.notThisMeaningLink).toBeVisible();
  });
});

test.describe('when the sentence allows no other reading', () => {
  test('the panel says so in one line, the first answer stays, and the link is gone', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    tray.replyAnother(NO_OTHER_READING);

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText(ONLY_THIS_READING);
    await expect(panel.anotherMeaningStatus).toHaveCSS('direction', 'rtl');
    await expect(panel.anotherMeaningStatus).toHaveCSS('animation-name', 'none');
    await expectTheFirstAnswer(panel, page);
    await expect(panel.notThisMeaningLink).toBeHidden();   // asking again won't help
    expect(tray.anothers).toHaveLength(1);

    // The answer stays, and its Example can still be asked for.
    await panel.moreLink.click();
    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.anotherMeaningStatus).toHaveText(ONLY_THIS_READING);
  });

  test('lines the model wrote after saying so are not shown', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    tray.replyAnother([...NO_OTHER_READING.slice(0, -1), ...DOWN_ALONE.slice(1)]);

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText(ONLY_THIS_READING);
    await page.waitForTimeout(300);
    await expectTheFirstAnswer(panel, page);
    await expect(panel.notThisMeaningLink).toBeHidden();
  });

  test('an Example the reader had opened stays with the first answer', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await panel.moreLink.click();
    await expect(panel.example).toHaveText(EXAMPLE);
    tray.replyAnother(NO_OTHER_READING);

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText(ONLY_THIS_READING);
    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.exampleMarks).toHaveText(['turned', 'down']);
  });

  test('the first answer comes back when the model had begun another Explanation and then said so', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await panel.moreLink.click();
    await expect(panel.example).toHaveText(EXAMPLE);
    tray.replyAnother([
      ...DOWN_ALONE.slice(0, THE_MEANING),
      { type: 'restart' },
      ...NO_OTHER_READING.slice(1),
    ]);

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText(ONLY_THIS_READING);
    await expectTheFirstAnswer(panel, page);
    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.notThisMeaningLink).toBeHidden();
  });
});

test.describe('when no other meaning came', () => {
  test('the panel says so, the first answer is back, and the link is there to try again', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    tray.replyAnother([...DOWN_ALONE.slice(0, THE_MEANING), { type: 'notice', kind: 'failed' }]);

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText(NO_OTHER_MEANING_CAME);
    await expect(panel.anotherMeaningStatus).toHaveCSS('animation-name', 'none');
    await expectTheFirstAnswer(panel, page);
    await expect(panel.notThisMeaningLink).toBeVisible();
    await expect(panel.moreLink).toBeVisible();

    tray.replyAnother(DOWN_ALONE);
    await panel.notThisMeaningLink.click();

    await expectTheOtherReading(panel, page);
    await expect(panel.anotherMeaningStatus).toBeHidden();
    await expect(panel.notThisMeaningLink).toBeVisible();
    expect(tray.anothers).toHaveLength(2);
  });

  test('the panel says so when the tray app was closed in between', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await tray.close();

    await panel.notThisMeaningLink.click();

    await expect(panel.anotherMeaningStatus).toHaveText('برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.');
    await expect(panel.notThisMeaningLink).toBeVisible();
    await expect(panel.moreLink).toBeVisible();
    await expectTheFirstAnswer(panel, page);
  });
});

test.describe('another meaning and what else is going on', () => {
  test('an answer still on its way does not land in the next Lookup\'s panel', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const sendTheAnswer = tray.replyAnotherAndHold(DOWN_ALONE, 1);
    await panel.notThisMeaningLink.click();
    await expect(panel.anotherMeaningStatus).toHaveText(FINDING_ANOTHER);

    tray.reply([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'waited — wait' },
      { type: 'end', saved: false },
    ]);
    await ctrlClick(page, '#offer', 'waited');
    await expect(panel.expression).toHaveText('wait');
    sendTheAnswer();
    await page.waitForTimeout(400);

    await expect(panel.expression).toHaveText('wait');
    await expect(panel.meaning).toBeHidden();
    await expect(panel.anotherMeaningStatus).toBeHidden();
    expect(await highlightedIn(page)).toEqual([]);
  });

  test('an Example that was still on its way at the click is dropped', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const sendTheExample = tray.replyMoreAndHold(TURNED_DOWN_MORE, 1);
    await panel.moreLink.click();
    await expect(panel.moreStatus).not.toBeEmpty();
    tray.replyAnother(NO_OTHER_READING);

    await panel.notThisMeaningLink.click();
    await expect(panel.anotherMeaningStatus).toHaveText(ONLY_THIS_READING);
    sendTheExample();
    await page.waitForTimeout(400);

    await expect(panel.example).toBeHidden();
    await expect(panel.moreStatus).toBeHidden();
    await expect(panel.moreLink).toBeVisible();   // it can be asked for again
  });
});
