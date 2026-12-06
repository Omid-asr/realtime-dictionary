// @ts-check
import { test, expect, ctrlClick, ctrlClickAt, highlightedIn, middleOf, panelOn, selectedIn } from './support/browser.js';

/** The middle of an element on the screen. */
async function middleOfBox(/** @type {import('@playwright/test').Page} */ page, /** @type {string} */ selector) {
  const box = await page.locator(selector).boundingBox();
  if (!box) throw new Error(`${selector} is not on screen.`);
  return { x: box.x + box.width / 2, y: box.y + box.height / 2 };
}

/**
 * Looks a word up and gives back what the extension sent for it: the latest Explain.
 *
 * @param {import('@playwright/test').Page} page
 * @param {import('./support/browser.js').FakeTray} tray
 * @param {string} selector
 * @param {string} word
 */
async function sentFor(page, tray, selector, word) {
  const before = tray.explains.length;
  await ctrlClick(page, selector, word);
  await expect.poll(() => tray.explains.length).toBe(before + 1);
  return tray.explains[before].body;
}

test.describe('what is not a word', () => {
  test('Ctrl+click on a date, a symbol, a web address or an email address sends nothing and opens no panel', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    for (const notAWord of ['12/03/2019', '40%', '→', 'https', 'example', 'deals', 'sales', 'example.com,', 'example.org']) {
      await ctrlClickAt(page, await middleOf(page, '#digits', notAWord));
    }
    await page.waitForTimeout(300);
    await expect(panelOn(page).panel).toHaveCount(0);

    // A real Lookup after them proves the earlier clicks sent nothing.
    expect((await sentFor(page, tray, '#digits', 'today')).word).toBe('today');
    expect(tray.explains).toHaveLength(1);
  });

  test('an address is known by its shape: with a path, a country after its ending, an \'s or a dash after it', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#addresses').scrollIntoViewIfNeeded();

    for (const notAWord of ['shop', 'sale', 'com.au', "com's"]) {
      await ctrlClickAt(page, await middleOf(page, '#addresses', notAWord));
    }
    await page.waitForTimeout(300);
    await expect(panelOn(page).panel).toHaveCount(0);

    expect((await sentFor(page, tray, '#addresses', 'page')).word).toBe('page');
    expect(tray.explains).toHaveLength(1);
  });

  test('the click is left to the browser: Ctrl+click on a picture link opens it in a new tab', async ({ page, tray, site, context }) => {
    await page.goto(site.url('places.html'));

    const opening = context.waitForEvent('page');
    await ctrlClickAt(page, await middleOfBox(page, '#picture-link img'));

    const opened = await opening;
    await opened.waitForURL(site.url('dark.html'));
    expect(page.url()).toBe(site.url('places.html'));
    expect(tray.explains).toHaveLength(0);
    await expect(panelOn(page).panel).toHaveCount(0);
  });
});

test.describe('what is one word', () => {
  test('letters mixed with digits', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    expect(await sentFor(page, tray, '#digits', 'B2B')).toMatchObject({ word: 'B2B', wordStart: 9 });
    expect(await sentFor(page, tray, '#digits', '1990s')).toMatchObject({ word: '1990s', wordStart: 27 });
  });

  test('a word that the page\'s markup cuts in two', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    const sentence = 'Once the roads had cleared, the journey felt almost unbelievable.';

    expect(await sentFor(page, tray, '#story', 'believable')).toMatchObject({ word: 'unbelievable', wordStart: 52, sentence });
    expect(await sentFor(page, tray, '#story b', 'un')).toMatchObject({ word: 'unbelievable', wordStart: 52, sentence });
    expect(await sentFor(page, tray, '#split', 'agree')).toMatchObject({ word: 'disagreement', wordStart: 2, sentence: 'A disagreement followed.' });
    // A piece with a little room of its own around it is still drawn closer than a space.
    await page.locator('#marked').scrollIntoViewIfNeeded();
    expect(await sentFor(page, tray, '#marked', 'ing')).toMatchObject({ word: 'walking', wordStart: 0, sentence: 'walking home' });
  });

  test('not a word and the footnote number raised beside it', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#note').scrollIntoViewIfNeeded();

    expect(await sentFor(page, tray, '#note', 'cleared')).toMatchObject({ word: 'cleared', sentence: 'The roads had cleared 1 by noon.' });
  });

  test('not a word and a floated label before it: only a floated single letter is a drop cap', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#badge').scrollIntoViewIfNeeded();

    expect(await sentFor(page, tray, '#badge', 'Inbox')).toMatchObject({ word: 'Inbox', wordStart: 0, sentence: 'Inbox' });
  });

  test('a word whose first letter is a drop cap, and it lights up whole', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    tray.reply([
      { type: 'start', repeat: false },
      { type: 'line', label: 'EXPRESSION', text: 'Once — once' },
      { type: 'line', label: 'HIGHLIGHT', text: 'Once', spans: [[0, 4]] },
      { type: 'end', saved: false },
    ]);
    const sentence = 'Once the roads had cleared, the journey felt almost unbelievable.';

    expect(await sentFor(page, tray, '#story', 'nce')).toMatchObject({ word: 'Once', wordStart: 0, sentence });
    await expect(panelOn(page).expression).toHaveText('once');
    expect(await highlightedIn(page)).toEqual(['Once']);

    expect(await sentFor(page, tray, '.dropcap', 'O')).toMatchObject({ word: 'Once', wordStart: 0, sentence });
  });

  test('not two words that only stand side by side: menu items, an icon before a label', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    expect(await sentFor(page, tray, '#menu', 'Stories')).toMatchObject({ word: 'Stories', wordStart: 5, sentence: 'Home Stories Contact' });
    await page.keyboard.press('Escape');
    expect(await sentFor(page, tray, '#press', 'Send')).toMatchObject({ word: 'Send', wordStart: 6, sentence: 'close Send feedback' });
  });
});

test.describe('a word in a link or a button', () => {
  test('in a link: it is looked up and the link does not open', async ({ page, tray, site, context }) => {
    await page.goto(site.url('places.html'));
    const tabsBefore = context.pages().length;

    expect(await sentFor(page, tray, '#link', 'report')).toMatchObject({ word: 'report', sentence: 'Read the full report or look at .' });

    await expect(panelOn(page).expression).toHaveText('turn (something) down');
    await page.waitForTimeout(300);
    expect(page.url()).toBe(site.url('places.html'));
    expect(context.pages()).toHaveLength(tabsBefore);
  });

  test('in a button: it is looked up with the button\'s text as the sentence, and the button is not pressed', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    expect(await sentFor(page, tray, '#press', 'feedback')).toMatchObject({ word: 'feedback', sentence: 'close Send feedback' });

    await expect(panelOn(page).expression).toHaveText('turn (something) down');
    await expect(page.locator('#pressed')).toHaveText('0');

    // Without Ctrl the button is the page's as ever.
    await page.keyboard.press('Escape');
    await page.locator('#press').click();
    await expect(page.locator('#pressed')).toHaveText('1');
  });

  test('a button inside a sentence: its text is the sentence only for a word in it', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#aside').scrollIntoViewIfNeeded();

    expect(await sentFor(page, tray, '#aside', 'keep')).toMatchObject({ word: 'keep', sentence: 'Press Save to keep your changes.' });
    expect(await sentFor(page, tray, '#save', 'Save')).toMatchObject({
      word: 'Save', sentence: 'Save', before: 'Press', after: 'to keep your changes.',
    });
  });
});

test.describe('a word outside a paragraph', () => {
  test('in a heading, a caption, a list item or a table cell: that block\'s text stands in for the sentence', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    expect(await sentFor(page, tray, '#heading', 'holiday')).toMatchObject({ word: 'holiday', wordStart: 5, sentence: 'Bank holiday getaway' });
    expect(await sentFor(page, tray, '#caption', 'ferry')).toMatchObject({ word: 'ferry', wordStart: 14, sentence: 'Queues at the ferry terminal' });
    expect(await sentFor(page, tray, '#item', 'light')).toMatchObject({ word: 'light', wordStart: 5, sentence: 'Pack light' });
    expect(await sentFor(page, tray, '#board', 'board')).toMatchObject({ word: 'board', wordStart: 10, sentence: 'Departure board' });
    expect(await sentFor(page, tray, '#cell', 'late')).toMatchObject({ word: 'late', wordStart: 8, sentence: 'Running late' });
  });

  test('in a label of a form: the label\'s text stands in for the sentence', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.locator('#form').scrollIntoViewIfNeeded();

    expect(await sentFor(page, tray, '#second', 'Surname')).toMatchObject({ word: 'Surname', wordStart: 0, sentence: 'Surname' });
  });

  test('text the page keeps from the reader is not part of the sentence, nor of the context', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    // A "skip to content" link drawn off the page, before the menu.
    expect(await sentFor(page, tray, '#menu', 'Stories')).toMatchObject({ sentence: 'Home Stories Contact', before: '' });

    await page.locator('#unseen').scrollIntoViewIfNeeded();
    expect(await sentFor(page, tray, '#unseen', 'fell')).toMatchObject({ word: 'fell', wordStart: 10, sentence: 'The price fell today.' });
  });

  test('a little of the text before and after it goes along as context', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    // A block that is one sentence: the context comes from the blocks next to it.
    expect(await sentFor(page, tray, '#heading', 'holiday')).toMatchObject({
      before: 'Home Stories Contact',
      after: 'Once the roads had cleared, the journey felt almost unbelievable.',
    });
    expect(await sentFor(page, tray, '#item', 'light')).toMatchObject({
      before: 'Queues at the ferry terminal',
      after: 'Leave early',
    });
    expect(await sentFor(page, tray, '#cell', 'late')).toMatchObject({
      before: 'Departure board',
      after: 'It was a B2B deal from the 1990s, signed on 12/03/2019 for 40% & more → see https://www.example.com/deals or write to sales@example.com, or visit example.org today.',
    });
    // The first and the last sentence of a paragraph: one side from the paragraph, the other from the next block.
    expect(await sentFor(page, tray, '#story', 'roads')).toMatchObject({ before: 'Bank holiday getaway', after: 'Everyone agreed.' });
    expect(await sentFor(page, tray, '#story', 'agreed')).toMatchObject({
      before: 'Once the roads had cleared, the journey felt almost unbelievable.',
      after: 'Queues at the ferry terminal',
    });
  });

  test('the context is cut to a little: about 300 characters on each side', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.evaluate(() => {
      const long = `${'word '.repeat(150)}end`;   // one "sentence" of 753 characters
      document.querySelector('#caption')?.replaceChildren(long);
      document.querySelector('#menu')?.replaceChildren(long);
      document.querySelector('#digits')?.replaceChildren(long);
    });

    const sent = await sentFor(page, tray, '#heading', 'holiday');

    expect(sent.before).toHaveLength(300);
    expect(sent.before.endsWith('word end')).toBe(true);

    await page.locator('#item').scrollIntoViewIfNeeded();
    const item = await sentFor(page, tray, '#item', 'light');
    expect(item.before).toHaveLength(300);

    await page.locator('#cell').scrollIntoViewIfNeeded();
    const cell = await sentFor(page, tray, '#cell', 'late');
    expect(cell.after).toHaveLength(300);
    expect(cell.after.startsWith('word word')).toBe(true);
  });
});

test.describe('where the reader types', () => {
  test('nothing happens in a text box or an editable area, and the click is the page\'s', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));

    await page.locator('#editable').scrollIntoViewIfNeeded();
    await ctrlClickAt(page, await middleOfBox(page, '#area'));
    await expect(page.locator('#area')).toBeFocused();
    await ctrlClickAt(page, await middleOfBox(page, '#field'));
    await expect(page.locator('#field')).toBeFocused();
    await ctrlClickAt(page, await middleOf(page, '#editable', 'reader'));
    await expect(page.locator('#editable')).toBeFocused();
    await page.waitForTimeout(300);

    await expect(panelOn(page).panel).toHaveCount(0);
    expect(tray.explains).toHaveLength(0);
  });
});

test.describe('text the reader had selected', () => {
  test('stays selected when a word outside it is looked up', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.evaluate(() => getSelection()?.selectAllChildren(/** @type {Element} */ (document.querySelector('#heading'))));

    expect(await sentFor(page, tray, '#story', 'roads')).toMatchObject({ word: 'roads' });

    expect(await selectedIn(page)).toBe('Bank holiday getaway');
  });

  // A Ctrl+click on a selection of more than one word is its Translation (translate-selection.spec.js).
  test('of one word stays selected when that word is looked up, in its sentence', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.evaluate(() => {
      const text = /** @type {Text} */ (document.querySelector('#heading')?.firstChild);
      getSelection()?.setBaseAndExtent(text, 5, text, 12);
    });
    expect(await selectedIn(page)).toBe('holiday');

    expect(await sentFor(page, tray, '#heading', 'holiday')).toMatchObject({ word: 'holiday', sentence: 'Bank holiday getaway' });

    expect(await selectedIn(page)).toBe('holiday');
    await expect(panelOn(page).expression).toHaveText('turn (something) down');
    expect(tray.translates).toHaveLength(0);
  });

  test('is the page\'s to change when the Ctrl+click is not on a word', async ({ page, tray, site }) => {
    await page.goto(site.url('places.html'));
    await page.evaluate(() => getSelection()?.selectAllChildren(/** @type {Element} */ (document.querySelector('#heading'))));

    await ctrlClickAt(page, await middleOf(page, '#digits', '12/03/2019'));

    expect(await selectedIn(page)).toBe('');
    expect(tray.explains).toHaveLength(0);
  });
});
