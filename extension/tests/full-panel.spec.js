// @ts-check
import { test, expect, ctrlClick, highlightedIn, middleOf, panelOn } from './support/browser.js';
import { TURNED_DOWN } from './support/fake-tray.js';

const PERSIAN_FONT = 'Realtime Dictionary Vazirmatn';
const HIGHLIGHT_LINE = 2;

/** The lines of TURNED_DOWN with one of them replaced. */
function turnedDownWith(/** @type {string} */ label, /** @type {object} */ line) {
  const first = TURNED_DOWN.findIndex((event) => 'label' in event && event.label === label);
  return [
    ...TURNED_DOWN.slice(0, first),
    { type: 'line', label, ...line },
    ...TURNED_DOWN.slice(first + 1).filter((event) => !('label' in event) || event.label !== label),
  ];
}

/** Whether the Persian font the extension carries is loaded in the page. */
function persianFontIsLoaded(/** @type {import('@playwright/test').Page} */ page) {
  return page.evaluate(
    (family) => [...document.fonts].some((face) => face.family.includes(family) && face.status === 'loaded'),
    PERSIAN_FONT);
}

test.describe('the highlight in the page', () => {
  test('every word of the Expression is lit up, also when other words split it', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    await ctrlClick(page, '#offer', 'down');

    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
  });

  test('the page itself is not changed', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const pageAsItWas = await page.evaluate(() => document.head.innerHTML + document.body.innerHTML);

    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    expect(await page.evaluate(() => document.head.innerHTML + document.body.innerHTML)).toBe(pageAsItWas);
  });

  test('it follows the words through markup and the line ends of the page source', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    // "Mr. Carter said the plan was a long shot, e.g. a gamble."
    tray.reply([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'a long shot — a long shot' },
      { type: 'line', label: 'HIGHLIGHT', text: 'a long shot', spans: [[29, 11]] },
      { type: 'end', saved: true, lookupId: '01a2474f-b000-7b3c-8d4e-5f6071829306' },
    ]);

    await ctrlClick(page, '#wrapped', 'shot');

    await expect.poll(() => highlightedIn(page)).toEqual(['a long shot']);
  });

  test('nothing is lit up until the tray app has said which words', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const sendTheRest = tray.replyAndHold(TURNED_DOWN, HIGHLIGHT_LINE);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.expression).toHaveText('turn (something) down');
    expect(await highlightedIn(page)).toEqual([]);

    sendTheRest();
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
  });

  test('it stays, with the panel, while the page scrolls', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    await page.mouse.move(200, 300);
    await page.mouse.wheel(0, 600);
    await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(300);

    expect(await highlightedIn(page)).toEqual(['turned', 'down']);
    await expect(panelOn(page).box).toBeInViewport();
  });

  test('the reader can see it: the word looks different while it is lit up, and as before once it is not', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const down = await middleOf(page, '#offer', 'down');
    const theWord = { x: down.x - 12, y: down.y - 8, width: 24, height: 16 };
    const before = await page.screenshot({ clip: theWord });

    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
    await expect.poll(async () => before.equals(await page.screenshot({ clip: theWord }))).toBe(false);

    await page.keyboard.press('Escape');
    await expect.poll(async () => before.equals(await page.screenshot({ clip: theWord }))).toBe(true);
  });

  test('a new answer for the same sentence moves it', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    tray.reply([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'offered — offer' },
      { type: 'line', label: 'HIGHLIGHT', text: 'offered', spans: [[5, 7]] },
      { type: 'end', saved: false },
    ]);
    await ctrlClick(page, '#offer', 'offered');

    await expect.poll(() => highlightedIn(page)).toEqual(['offered']);
  });
});

test.describe('the first view', () => {
  test('the panel explains the Expression only: the sentence is not repeated in it, and not put into Persian', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    // An answer saved before this was decided still carries the sentence in Persian.
    tray.reply([
      ...TURNED_DOWN.slice(0, -1),
      { type: 'line', label: 'IN THIS SENTENCE', text: '«شغل را به او پیشنهاد دادند، ولی او قبول نکرد.»' },
      ...TURNED_DOWN.slice(-1),
    ]);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
    await expect(panel.box).not.toContainText('offered him the job');
    await expect(panel.box).not.toContainText('پیشنهاد دادند');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
  });

  test('while the answer is on its way the panel shows the pointed word', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const sendTheAnswer = tray.replyAndHold(TURNED_DOWN, 0);

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.expression).toHaveText('down');
    await expect(panel.box).toContainText('در حال یافتن معنی…');
    await expect(panel.box).not.toContainText('offered him the job');

    sendTheAnswer();
    await expect(panel.expression).toHaveText('turn (something) down');
    await expect(panel.box).not.toContainText('در حال یافتن معنی…');
  });

  test('its parts come in the agreed order, and the kind is in Persian', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.kind).toHaveText('فعل عبارتی');

    const boxOf = async (/** @type {import('@playwright/test').Locator} */ part) => {
      const box = await part.boundingBox();
      if (!box) throw new Error('A part of the first view is not on screen.');
      return box;
    };
    const order = [panel.pronunciation, panel.expression, panel.meaning, panel.equivalents, panel.saved];
    const tops = [];
    for (const part of order) tops.push((await boxOf(part)).y);
    expect(tops).toEqual([...tops].sort((a, b) => a - b));
    expect(new Set(tops).size).toBe(tops.length);

    // The kind sits beside the Expression, not on a line of its own.
    const expression = await boxOf(panel.expression);
    const kind = await boxOf(panel.kind);
    expect(kind.y).toBeLessThan(expression.y + expression.height);
    expect(kind.y + kind.height).toBeGreaterThan(expression.y);
  });

  test('a kind that comes without its Persian is shown as the model wrote it', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply(turnedDownWith('KIND', { text: 'phrasal verb, informal' }));

    await ctrlClick(page, '#offer', 'down');

    const kind = panelOn(page).kind;
    await expect(kind).toHaveText('phrasal verb, informal');
    await expect(kind).toHaveCSS('direction', 'ltr');
  });
});

test.describe('Persian and English', () => {
  test('Persian reads right-to-left and English left-to-right, inside the same panel', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    for (const persian of [panel.meaning, panel.equivalents, panel.saved]) {
      await expect(persian).toHaveCSS('direction', 'rtl');
      await expect(persian).toHaveCSS('text-align', 'right');
    }
    for (const english of [panel.pronunciation, panel.expression]) {
      await expect(english).toHaveCSS('direction', 'ltr');
      await expect(english).toHaveCSS('text-align', 'left');
    }
    // Right-aligned Persian ends at the panel's right side; left-aligned English starts at its left.
    const meaning = await panel.meaning.boundingBox();
    const expression = await panel.expression.boundingBox();
    const box = await panel.box.boundingBox();
    if (!meaning || !expression || !box) throw new Error('The panel is not on screen.');
    expect(meaning.x + meaning.width).toBeGreaterThan(box.x + box.width - 30);
    expect(expression.x).toBeLessThan(box.x + 30);
  });

  test('Persian is set in Vazirmatn, which comes with the extension', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    for (const persian of [panel.meaning, panel.equivalents, panel.saved, panel.kind]) {
      await expect(persian).toHaveCSS('font-family', new RegExp(`^"?${PERSIAN_FONT}`));
    }
    await expect(panel.expression).not.toHaveCSS('font-family', new RegExp(PERSIAN_FONT));
    await expect.poll(() => persianFontIsLoaded(page)).toBe(true);
  });

  test('an English word inside a Persian line stays left-to-right', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const meaning = 'با overlook به معنی «نادیده گرفتن» فرق دارد.';
    tray.reply(turnedDownWith('MEANING', { text: meaning }));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.meaning).toHaveText(meaning);
    const english = panel.meaning.locator('bdi');
    await expect(english).toHaveText(['overlook']);
    await expect(english).toHaveCSS('direction', 'ltr');
  });

  test('a dash between the English and the Persian belongs to neither', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply(turnedDownWith('MEANING', { text: 'turn down - رد کردن' }));

    await ctrlClick(page, '#offer', 'down');

    await expect(panelOn(page).meaning.locator('bdi')).toHaveText(['turn down']);
  });
});

test.describe('the look', () => {
  test('on a light page the panel is light', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.box).toHaveCSS('background-color', 'rgb(255, 255, 255)');
    await expect(panel.meaning).toHaveCSS('color', 'rgb(28, 28, 28)');
  });

  test('on a dark page the panel is dark', async ({ page, tray, site }) => {
    await page.goto(site.url('dark.html'));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.box).toHaveCSS('background-color', 'rgb(37, 39, 43)');
    await expect(panel.meaning).toHaveCSS('color', 'rgb(238, 234, 226)');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
  });

  test('the page\'s styles cannot change the panel, and a page closed to the outside still gets all of it', async ({ page, tray, site }) => {
    await page.goto(site.url('hostile.html'));

    await ctrlClick(page, '#offer', 'down');

    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.box).toBeInViewport();
    const box = await panel.box.boundingBox();
    const paragraph = await page.locator('#offer').boundingBox();
    if (!box || !paragraph) throw new Error('The panel is not on screen.');
    // The page's "rtl" puts its text by the right edge, so the panel keeps clear of it by the left one.
    expect(box.y).toBeLessThan(40);                                   // at the top
    expect(box.x).toBeLessThan(60);                                   // at the left edge
    expect(box.x + box.width).toBeLessThan(paragraph.x);
    expect(box.width).toBe(350);

    await expect(panel.meaning).toHaveCSS('color', 'rgb(28, 28, 28)');
    await expect(panel.meaning).toHaveCSS('font-size', '15.5px');
    await expect(panel.meaning).toHaveCSS('letter-spacing', 'normal');
    await expect(panel.expression).toHaveCSS('direction', 'ltr');
    await expect(panel.close).toHaveCSS('background-color', 'rgba(0, 0, 0, 0)');
    await expect(panel.close).toHaveCSS('float', 'none');

    await expect.poll(() => persianFontIsLoaded(page)).toBe(true);
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
  });
});

test.describe('the keyboard stays with the page', () => {
  test('a click in the panel leaves the focus where it was, and typing goes on', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.meaning).not.toBeEmpty();
    const note = page.locator('#note');
    await note.focus();
    await page.keyboard.type('ab');

    await panel.meaning.click();
    await panel.expression.click();
    await page.keyboard.type('cd');

    await expect(note).toBeFocused();
    await expect(note).toHaveValue('abcd');
    await expect(panel.box).toBeVisible();
  });

  test('the keyboard scrolls the page while the panel is open', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.meaning).not.toBeEmpty();
    await panel.meaning.click();

    await page.keyboard.press('PageDown');

    await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(100);
    await expect(panel.box).toBeVisible();
  });

  test('the mouse wheel scrolls the page also when the pointer rests on the panel', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    const box = await panel.box.boundingBox();
    if (!box) throw new Error('The panel is not on screen.');

    await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
    await page.mouse.wheel(0, 500);

    await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(200);
    await expect(panel.box).toBeVisible();
  });

  test('the Tab key never lands in the panel', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect(panelOn(page).meaning).not.toBeEmpty();

    for (let presses = 0; presses < 4; presses++) {
      await page.keyboard.press('Tab');
      expect(await page.evaluate(() => document.activeElement?.id)).not.toBe('realtime-dictionary-panel');
    }
    await expect(panelOn(page).panel).toHaveCount(1);
  });
});

test.describe('closing', () => {
  test('Esc closes the panel and clears the highlight, and the page does not hear that Esc', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    await page.keyboard.press('Escape');

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(await highlightedIn(page)).toEqual([]);
    const keysHeard = () => page.evaluate(() => /** @type {any} */ (window).keysHeard.filter((/** @type {string} */ key) => key === 'Escape').length);
    expect(await keysHeard()).toBe(0);

    // With no panel open, Esc is the page's own again.
    await page.keyboard.press('Escape');
    expect(await keysHeard()).toBe(1);
  });

  test('a click outside the panel closes it and clears the highlight', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    const outside = await middleOf(page, '#wrapped', 'gamble');
    await page.mouse.click(outside.x, outside.y);

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(await highlightedIn(page)).toEqual([]);
  });

  test('the ✕ closes the panel and clears the highlight', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    await panelOn(page).close.click();

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(await highlightedIn(page)).toEqual([]);
  });

  test('a click inside a frame embedded in the page closes it too', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    await page.locator('#embedded').click();

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(await highlightedIn(page)).toEqual([]);
  });

  test('a click on the empty part of a short, old page closes it', async ({ page, tray, site }) => {
    await page.goto(site.url('no-doctype.html'));
    await ctrlClick(page, '#offer', 'down');
    await expect(panelOn(page).meaning).not.toBeEmpty();
    const viewport = page.viewportSize();
    if (!viewport) throw new Error('The window has no size.');

    await page.mouse.click(200, viewport.height - 40);   // far below the page's one paragraph

    await expect(panelOn(page).panel).toHaveCount(0);
  });

  test('a click in the panel does not close it', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();

    await panel.equivalents.click();
    await panel.saved.click();

    await expect(panel.box).toBeVisible();
    expect(await highlightedIn(page)).toEqual(['turned', 'down']);
  });
});

test.describe('when no answer came', () => {
  const COULD_NOT = 'نشد این را توضیح بدهم. برای امتحان دوباره کلیک کنید.';

  test('the panel says so in one line, and a click tries again', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([{ type: 'notice', kind: 'failed' }]);
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.notice).toHaveText(COULD_NOT);
    await expect(panel.expression).toBeEmpty();

    tray.reply(TURNED_DOWN);
    await panel.notice.click();

    await expect(panel.equivalents).toHaveText('«رد کردن»، «قبول نکردن»');
    await expect(panel.notice).toBeEmpty();
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);
    expect(tray.explains).toHaveLength(2);
    expect(tray.explains[1].body).toEqual(tray.explains[0].body);
  });

  test('a line about the tray app is not a button: a click on it sends nothing', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([{ type: 'notice', kind: 'key-missing' }]);
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.notice).not.toBeEmpty();

    await panel.notice.click();
    await page.waitForTimeout(300);

    expect(tray.explains).toHaveLength(1);
    await expect(panel.notice).not.toBeEmpty();
  });

  test('a line in place of an answer leaves nothing lit up in the page', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    const brokenAfterTheHighlight = [...TURNED_DOWN.slice(0, HIGHLIGHT_LINE + 1), { type: 'notice', kind: 'failed' }];
    const sendTheNotice = tray.replyAndHold(brokenAfterTheHighlight, HIGHLIGHT_LINE + 1);
    await ctrlClick(page, '#offer', 'down');
    await expect.poll(() => highlightedIn(page)).toEqual(['turned', 'down']);

    sendTheNotice();

    await expect(panelOn(page).notice).toHaveText(COULD_NOT);
    expect(await highlightedIn(page)).toEqual([]);
  });
});
