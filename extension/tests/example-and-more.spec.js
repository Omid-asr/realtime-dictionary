// @ts-check
import { test, expect, backgroundScriptSleeps, backgroundScriptStartedAfresh, ctrlClick, highlightedIn, panelOn } from './support/browser.js';
import { EXTENSION_ORIGIN, TURNED_DOWN, TURNED_DOWN_ID, TURNED_DOWN_MORE } from './support/fake-tray.js';

const MORE_LINK = 'مثال و توضیح بیشتر';
const FINDING_EXAMPLE = 'در حال یافتن مثال…';
const EXAMPLE = 'She applied for the loan twice, but the bank turned her down both times.';
const EXAMPLE_IN_PERSIAN = '«دو بار درخواست وام داد، ولی بانک هر دو بار درخواستش را رد کرد.»';
const THE_END = TURNED_DOWN.length - 1;

/** Opens the panel for "turned it down" and waits until its link is there. */
async function lookUpTurnedDown(/** @type {import('@playwright/test').Page} */ page, /** @type {{ url: (page: string) => string }} */ site) {
  await page.goto(site.url('article.html'));
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.moreLink).toBeVisible();
  return panel;
}

test.describe('the link', () => {
  test('it stands under the equivalents once the Lookup is saved, not before', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const sendTheEnd = tray.replyAndHold(TURNED_DOWN, THE_END);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.equivalents).not.toBeEmpty();
    await expect(panel.moreLink).toBeHidden();

    sendTheEnd();
    await expect(panel.moreLink).toBeVisible();
    await expect(panel.moreLink).toHaveText(MORE_LINK);
    await expect(panel.moreLink).toHaveCSS('direction', 'rtl');
    await expect(panel.moreLink).toHaveCSS('cursor', 'pointer');
    const equivalents = await panel.equivalents.boundingBox();
    const link = await panel.moreLink.boundingBox();
    const saved = await panel.saved.boundingBox();
    if (!equivalents || !link || !saved) throw new Error('The panel is not on screen.');
    expect(link.y).toBeGreaterThanOrEqual(equivalents.y + equivalents.height);
    expect(saved.y).toBeGreaterThanOrEqual(link.y + link.height);
    expect(tray.mores).toHaveLength(0);   // nothing is asked for until the reader clicks
  });

  test('a Lookup that could not be saved has no link', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([...TURNED_DOWN.slice(0, THE_END), { type: 'end', saved: false }]);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.panel).toHaveAttribute('data-all-ms');   // the end has arrived
    await expect(panel.moreLink).toBeHidden();
  });
});

test.describe('a click on the link', () => {
  test('asks the tray app for More of this Lookup and shows the Example with its Persian version', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);

    await panel.moreLink.click();

    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.exampleInPersian).toHaveText(EXAMPLE_IN_PERSIAN);
    await expect(panel.moreLink).toBeHidden();
    expect(tray.mores).toHaveLength(1);
    expect(tray.mores[0].body).toEqual({ lookupId: TURNED_DOWN_ID, site: 'localhost' });
    expect(tray.mores[0].headers.origin).toBe(EXTENSION_ORIGIN);
    expect(tray.mores[0].headers['content-type']).toBe('application/json');
    expect(tray.explains).toHaveLength(1);

    // The Explanation stays as it was, and the saved line stays last.
    await expect(panel.expression).toHaveText('turn (something) down');
    await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
    const tops = [];
    for (const part of [panel.equivalents, panel.example, panel.exampleInPersian, panel.saved]) {
      const box = await part.boundingBox();
      if (!box) throw new Error('A part of the panel is not on screen.');
      tops.push(box.y);
    }
    expect(tops).toEqual([...tops].sort((a, b) => a - b));
    expect(new Set(tops).size).toBe(tops.length);
  });

  test('the Example is English, left-to-right, with the Expression lit up; its Persian version is right-to-left', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);

    await panel.moreLink.click();

    await expect(panel.exampleMarks).toHaveText(['turned', 'down']);
    await expect(panel.exampleMarks.first()).toHaveCSS('background-color', 'rgb(255, 230, 143)');
    await expect(panel.example).toHaveCSS('direction', 'ltr');
    await expect(panel.example).toHaveCSS('text-align', 'left');
    await expect(panel.example).not.toHaveCSS('font-family', /Vazirmatn/);
    await expect(panel.exampleInPersian).toHaveCSS('direction', 'rtl');
    await expect(panel.exampleInPersian).toHaveCSS('text-align', 'right');
    await expect(panel.exampleInPersian).toHaveCSS('font-family', /^"?Realtime Dictionary Vazirmatn/);
  });

  test('while the Example is on its way the panel says so', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const sendTheExample = tray.replyMoreAndHold(TURNED_DOWN_MORE, 0);

    await panel.moreLink.click();

    await expect(panel.moreStatus).toHaveText(FINDING_EXAMPLE);
    await expect(panel.moreLink).toBeHidden();
    await expect(panel.example).toBeHidden();

    sendTheExample();
    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.moreStatus).toBeHidden();
  });

  test('Details show only when the tray app sends them', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await panel.moreLink.click();
    await expect(panel.exampleInPersian).toHaveText(EXAMPLE_IN_PERSIAN);
    await expect(panel.difference).toBeHidden();
    await expect(panel.watchOut).toBeHidden();

    // The same Lookup again, now with both Details.
    tray.replyMore([
      ...TURNED_DOWN_MORE.slice(0, -1),
      { type: 'line', label: 'DIFFERENCE', text: '«دست رد به سینه‌ی کسی زدن» تندتر است.' },
      { type: 'line', label: 'WATCH OUT', text: 'با turn down به معنی «کم کردن صدا» اشتباه نشود.' },
      ...TURNED_DOWN_MORE.slice(-1),
    ]);
    await ctrlClick(page, '#offer', 'down');
    await expect(panel.moreLink).toBeVisible();
    await panel.moreLink.click();

    await expect(panel.difference).toHaveText('«دست رد به سینه‌ی کسی زدن» تندتر است.');
    await expect(panel.watchOut).toHaveText('با turn down به معنی «کم کردن صدا» اشتباه نشود.');
    for (const detail of [panel.difference, panel.watchOut]) {
      await expect(detail).toHaveCSS('direction', 'rtl');
      await expect(detail).toHaveCSS('text-align', 'right');
    }
    await expect(panel.watchOut.locator('bdi')).toHaveText(['turn down']);
    await expect(panel.watchOut.locator('bdi')).toHaveCSS('direction', 'ltr');
  });

  test('leaves the focus in the page, the panel open and the highlight on', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const note = page.locator('#note');
    await note.focus();
    await page.keyboard.type('ab');

    await panel.moreLink.click();
    await expect(panel.example).toHaveText(EXAMPLE);
    await panel.example.click();
    await page.keyboard.type('cd');

    await expect(note).toBeFocused();
    await expect(note).toHaveValue('abcd');
    await expect(panel.box).toBeVisible();
    expect(await highlightedIn(page)).toEqual(['turned', 'down']);
  });

  test('works after the background script has gone to sleep', async ({ page, tray, site, context }) => {
    const panel = await lookUpTurnedDown(page, site);
    await backgroundScriptSleeps(context);

    await panel.moreLink.click();

    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.exampleInPersian).toHaveText(EXAMPLE_IN_PERSIAN);
    expect(await backgroundScriptStartedAfresh(context)).toBe(true);
  });

  test('when the answer starts over, only the new one shows', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    tray.replyMore([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXAMPLE', text: 'First example.', spans: [] },
      { type: 'line', label: 'TRANSLATION', text: '«نوشته‌ی اول»' },
      { type: 'line', label: 'WATCH OUT', text: 'هشدار اول' },
      { type: 'restart' },
      { type: 'line', label: 'EXAMPLE', text: 'The council turned down the plan.', spans: [[12, 11]] },
      { type: 'line', label: 'TRANSLATION', text: '«شورا طرح را رد کرد.»' },
      { type: 'end', saved: true, lookupId: TURNED_DOWN_ID },
    ]);

    await panel.moreLink.click();

    await expect(panel.exampleInPersian).toHaveText('«شورا طرح را رد کرد.»');
    await expect(panel.example).toHaveText('The council turned down the plan.');
    await expect(panel.exampleMarks).toHaveText(['turned down']);
    await expect(panel.watchOut).toBeHidden();
  });
});

test.describe('when no Example came', () => {
  const NO_EXAMPLE = 'نشد مثال بیاورم. دوباره امتحان کنید.';

  test('the panel says so, keeps the Explanation, and the link is there to try again', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    tray.replyMore([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXAMPLE', text: 'Half an answer', spans: [] },
      { type: 'notice', kind: 'failed' },
    ]);

    await panel.moreLink.click();

    await expect(panel.moreStatus).toHaveText(NO_EXAMPLE);
    await expect(panel.example).toBeHidden();
    await expect(panel.moreLink).toBeVisible();
    await expect(panel.meaning).not.toBeEmpty();
    await expect(panel.saved).not.toBeEmpty();
    expect(await highlightedIn(page)).toEqual(['turned', 'down']);

    tray.replyMore(TURNED_DOWN_MORE);
    await panel.moreLink.click();

    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.moreStatus).toBeHidden();
    await expect(panel.moreLink).toBeHidden();
    expect(tray.mores).toHaveLength(2);
  });

  test('the panel says so when the tray app was closed in between', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    await tray.close();

    await panel.moreLink.click();

    await expect(panel.moreStatus).toHaveText('برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.');
    await expect(panel.moreLink).toBeVisible();
    await expect(panel.meaning).not.toBeEmpty();
  });
});

test.describe('More and other Lookups', () => {
  test('a repeat that carries its saved More shows it at once, with no link and no request', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([
      { type: 'start', repeat: true },
      ...TURNED_DOWN.slice(1, THE_END),
      ...TURNED_DOWN_MORE.slice(1, -1),
      TURNED_DOWN[THE_END],
    ]);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.example).toHaveText(EXAMPLE);
    await expect(panel.exampleMarks).toHaveText(['turned', 'down']);
    await expect(panel.exampleInPersian).toHaveText(EXAMPLE_IN_PERSIAN);
    await expect(panel.moreLink).toBeHidden();
    expect(tray.mores).toHaveLength(0);
  });

  test('an Example still on its way does not land in the next Lookup\'s panel', async ({ page, tray, site }) => {
    const panel = await lookUpTurnedDown(page, site);
    const sendTheExample = tray.replyMoreAndHold(TURNED_DOWN_MORE, 1);
    await panel.moreLink.click();
    await expect(panel.moreStatus).toHaveText(FINDING_EXAMPLE);

    tray.reply([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'waited — wait' },
      { type: 'end', saved: false },
    ]);
    await ctrlClick(page, '#offer', 'waited');
    await expect(panel.expression).toHaveText('wait');
    sendTheExample();
    await page.waitForTimeout(400);

    await expect(panel.example).toBeHidden();
    await expect(panel.moreStatus).toBeHidden();
  });
});
