// @ts-check
// The panel of the Windows reading apps: the tray app's page that runs this extension's own
// panel script in the tray app's panel window. Here it runs in a plain browser (no extension),
// served as the tray app serves it, with the same content policy; the test plays the tray
// app's side of the web view's message channel.
import { test, expect } from '@playwright/test';
import http from 'node:http';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { DOWN_ALONE, TURNED_DOWN, TURNED_DOWN_ID, TURNED_DOWN_IN_ENGLISH, TURNED_DOWN_MORE } from './support/fake-tray.js';

const here = path.dirname(fileURLToPath(import.meta.url));
const PAGES = path.resolve(here, '../../tray/src/RealtimeDictionary/Pages');
const CONTENT = path.resolve(here, '../src/content');
const PERSIAN_FONT = 'Realtime Dictionary Vazirmatn';

/** The tray app's pages' content policy (PagePolicy in WindowApi.cs). */
const PAGE_POLICY =
  "default-src 'none'; script-src 'self'; style-src 'self'; font-src 'self'; connect-src 'self'; img-src 'self' data:; " +
  "frame-ancestors 'none'; base-uri 'none'; form-action 'none'";

/**
 * What the tray app serves under /app/ for the panel, and from where (WindowApi.Files and the app's project file).
 * @type {Record<string, [string, string]>}
 */
const FILES = {
  panel: [path.join(PAGES, 'panel.html'), 'text/html; charset=utf-8'],
  'windows-panel.js': [path.join(PAGES, 'windows-panel.js'), 'text/javascript; charset=utf-8'],
  'panel.js': [path.join(CONTENT, 'panel.js'), 'text/javascript; charset=utf-8'],
  'panel-position.js': [path.join(CONTENT, 'panel-position.js'), 'text/javascript; charset=utf-8'],
  'page-highlight.js': [path.join(CONTENT, 'page-highlight.js'), 'text/javascript; charset=utf-8'],
  'explanation.js': [path.join(CONTENT, 'explanation.js'), 'text/javascript; charset=utf-8'],
  'fonts/Vazirmatn-Variable.woff2': [path.resolve(here, '../src/fonts/Vazirmatn-Variable.woff2'), 'font/woff2'],
};

/** @type {http.Server} */
let server;
let panelAddress = '';

test.beforeAll(async () => {
  server = http.createServer(async (request, response) => {
    const name = new URL(request.url ?? '/', 'http://localhost').pathname.replace(/^\/app\//, '');
    const served = FILES[name];
    if (!served) return response.writeHead(404).end();
    response.writeHead(200, { 'Content-Type': served[1], 'Content-Security-Policy': PAGE_POLICY }).end(await readFile(served[0]));
  });
  await new Promise((resolve) => server.listen(0, '127.0.0.1', () => resolve(undefined)));
  const { port } = /** @type {import('node:net').AddressInfo} */ (server.address());
  panelAddress = `http://127.0.0.1:${port}/app/panel`;
});

test.afterAll(() => {
  server.closeAllConnections();
  server.close();
});

test.beforeEach(async ({ page }) => {
  // The web view's channel: what the page posts is kept for the test; what the test sends arrives as the tray app's messages.
  await page.addInitScript(() => {
    /** @type {((event: { data: unknown }) => void)[]} */
    const listeners = [];
    /** @type {any} */ (window).sentToTray = [];
    /** @type {any} */ (window).chrome = Object.assign(/** @type {any} */ (window).chrome ?? {}, {
      webview: {
        postMessage: (/** @type {unknown} */ message) => /** @type {any} */ (window).sentToTray.push(message),
        addEventListener: (/** @type {string} */ type, /** @type {(event: { data: unknown }) => void} */ listener) => {
          if (type === 'message') listeners.push(listener);
        },
      },
    });
    /** @type {any} */ (window).fromTray = (/** @type {unknown} */ data) => listeners.forEach((listener) => listener({ data }));
  });
  await page.goto(panelAddress);
});

/** @param {import('@playwright/test').Page} page @param {object[]} messages */
async function fromTray(page, ...messages) {
  for (const message of messages) await page.evaluate((m) => /** @type {any} */ (window).fromTray(m), message);
}

/** @param {import('@playwright/test').Page} page @returns {Promise<any[]>} */
function sentToTray(page) {
  return page.evaluate(() => /** @type {any} */ (window).sentToTray);
}

/** @param {import('@playwright/test').Page} page */
function panel(page) {
  return page.locator('#realtime-dictionary-panel .panel');
}

const OPEN = { type: 'open', id: 1, word: 'down', language: 'Persian', textSize: 'medium', look: 'light', sinceClickMs: 600 };
const reply = (/** @type {object} */ event) => ({ type: 'reply', id: 1, event });

test('a Lookup opens with the pointed word and streams its Explanation, right to left in the panel\'s Persian font', async ({ page }) => {
  await fromTray(page, OPEN);
  await expect(panel(page)).toContainText('down');

  await fromTray(page, ...TURNED_DOWN.map(reply));

  const meaning = panel(page).locator('[data-field="meaning"]');
  await expect(meaning).toHaveText('پیشنهاد یا درخواستی را قبول نکردن و رد کردن (معمولاً مؤدبانه ولی قاطع).');
  await expect(meaning).toHaveAttribute('dir', 'rtl');
  expect(await meaning.evaluate((element) => getComputedStyle(element).fontFamily)).toContain(PERSIAN_FONT);
  // The font file comes from the tray app's own address, past its content policy.
  await expect.poll(() => page.evaluate(
    (family) => [...document.fonts].some((face) => face.family.includes(family) && face.status === 'loaded'), PERSIAN_FONT)).toBe(true);
  await expect(panel(page).locator('[data-field="saved"]')).not.toBeEmpty();
});

test('the page tells the tray app how big the panel is, as it grows', async ({ page }) => {
  await fromTray(page, OPEN);
  await expect.poll(async () => (await sentToTray(page)).filter((m) => m.type === 'size').length).toBeGreaterThan(0);
  const [first] = (await sentToTray(page)).filter((m) => m.type === 'size');

  await fromTray(page, ...TURNED_DOWN.map(reply));

  await expect.poll(async () => (await sentToTray(page)).filter((m) => m.type === 'size').at(-1).height).toBeGreaterThan(first.height + 100);
  const last = (await sentToTray(page)).filter((m) => m.type === 'size').at(-1);
  expect(last).toMatchObject({ id: 1, width: 350 });
});

test('the end of a saved Lookup sends its timing, counted from the click', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await expect.poll(async () => (await sentToTray(page)).find((m) => m.type === 'timing')).toMatchObject({
    id: 1, lookupId: TURNED_DOWN_ID,
  });
  const timing = (await sentToTray(page)).find((m) => m.type === 'timing');
  expect(timing.firstWordsMs).toBeGreaterThanOrEqual(600);
  expect(timing.firstViewMs).toBeGreaterThanOrEqual(timing.firstWordsMs);
});

test('the ✕ asks the tray app to close the panel', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="close"]').click();

  expect(await sentToTray(page)).toContainEqual({ type: 'close', id: 1 });
});

test('More is asked of the tray app, and its reply shows under the meaning', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="more"]').click();
  expect(await sentToTray(page)).toContainEqual({ type: 'more', id: 1, lookupId: TURNED_DOWN_ID });
  await fromTray(page, ...TURNED_DOWN_MORE.map((event) => ({ type: 'link-reply', id: 1, what: 'more', event })));

  await expect(panel(page).locator('[data-field="example"]')).toContainText('the bank turned her down both times');
});

test('what the tray app sends about another Lookup is not shown', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.slice(0, 1).map(reply));

  await fromTray(page, ...TURNED_DOWN.map((event) => ({ type: 'reply', id: 2, event })));

  await expect(panel(page).locator('[data-field="meaning"]')).toBeEmpty();
});

test('the panel in a reading app offers to turn it off once an answer, a NO EXPLANATION or a notice is shown, and never a site', async ({ page }) => {
  const turnOff = panel(page).locator('[data-action="turn-off-program"]');
  await fromTray(page, OPEN, reply(TURNED_DOWN[0]));
  // Not while the answer is on its way.
  await expect(turnOff).toBeHidden();
  await fromTray(page, ...TURNED_DOWN.slice(1).map(reply));
  await expect(turnOff).toHaveText('در این برنامه خاموش شود');
  await expect(turnOff).toBeVisible();

  await fromTray(page, { ...OPEN, id: 2 }, ...[
    { type: 'start', repeat: false, language: 'Persian' },
    { type: 'line', label: 'NO EXPLANATION', text: 'این واژه در انگلیسی وجود ندارد.' },
    { type: 'end', saved: false },
  ].map((event) => ({ type: 'reply', id: 2, event })));
  await expect(panel(page).locator('[data-field="notice"]')).toHaveText('این واژه در انگلیسی وجود ندارد.');
  await expect(turnOff).toBeVisible();

  await fromTray(page, { ...OPEN, id: 3 }, { type: 'reply', id: 3, event: { type: 'notice', kind: 'failed' } });
  await expect(panel(page).locator('[data-field="notice"]')).not.toBeEmpty();
  await expect(turnOff).toBeVisible();
  await expect(panel(page).locator('[data-action="turn-off-site"]')).toHaveCount(0);
});

test('"Turn off in this program" asks the tray app to turn the reading app off', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="turn-off-program"]').click();

  expect(await sentToTray(page)).toContainEqual({ type: 'turn-off', id: 1 });
});

test('the tray app closes the panel, and only the Lookup it names', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await fromTray(page, { type: 'close', id: 7 });
  await expect(panel(page)).toBeVisible();
  await fromTray(page, { type: 'close', id: 1 });

  await expect(page.locator('#realtime-dictionary-panel')).toHaveCount(0);
});

/**
 * The reading app's window as the tray app describes it for the panel's own place: 1938 by
 * 1038 CSS pixels, with the clicked column, sentence and word where they are in it.
 * @param {{ left: number, right: number }} column
 */
function around(column) {
  return {
    width: 1938, height: 1038,
    column: { ...column, top: 100, bottom: 950 },
    sentence: { left: 40, right: 1900, top: 715, bottom: 790 },
    word: { left: 460, right: 540, top: 715, bottom: 740 },
  };
}

/** @param {import('@playwright/test').Page} page */
async function lastSize(page) {
  return (await sentToTray(page)).filter((m) => m.type === 'size').at(-1);
}

test.describe('where the panel goes in the reading app\'s window, by the browser\'s rule', () => {
  test('by the right edge when that misses the paragraph clicked in', async ({ page }) => {
    await fromTray(page, { ...OPEN, around: around({ left: 300, right: 1400 }), tallest: 1368 }, ...TURNED_DOWN.map(reply));

    await expect.poll(() => lastSize(page)).toMatchObject({ id: 1, width: 350, left: 1938 - 16 - 350, top: 16 });
  });

  test('by the left edge when the right edge would cover it', async ({ page }) => {
    await fromTray(page, { ...OPEN, around: around({ left: 600, right: 1800 }), tallest: 1368 }, ...TURNED_DOWN.map(reply));

    await expect.poll(() => lastSize(page)).toMatchObject({ id: 1, width: 350, left: 16, top: 16 });
  });

  test('as a card by the sentence when the text runs across the window: above it here, where there is more room', async ({ page }) => {
    await fromTray(page, { ...OPEN, around: around({ left: 20, right: 1910 }), tallest: 1368 }, ...TURNED_DOWN.map(reply));

    // Under the word, as far as it can be: the word's middle is at 500.
    await expect.poll(async () => (await lastSize(page))?.left).toBe(500 - 175);
    const card = await lastSize(page);
    // Above the sentence, which starts at 715, with the gap: it grows up from there.
    expect(card.top + card.height).toBe(715 - 16);
  });

  test('a panel by an edge is no taller than the reading app\'s window, less the gaps: past that, it scrolls', async ({ page }) => {
    const short = { ...around({ left: 300, right: 1400 }), height: 300 };
    await fromTray(page, { ...OPEN, around: short, tallest: 1368 }, ...TURNED_DOWN.map(reply));
    await panel(page).locator('[data-action="more"]').click();
    await fromTray(page, ...TURNED_DOWN_MORE.map((event) => ({ type: 'link-reply', id: 1, what: 'more', event })));

    await expect.poll(async () => (await lastSize(page))?.height).toBe(300 - 32);
  });

  test('a panel the reader left somewhere is told no place, and says only its size, up to the tallest it may be', async ({ page }) => {
    await fromTray(page, { ...OPEN, around: null, tallest: 200 }, ...TURNED_DOWN.map(reply));

    await expect.poll(() => lastSize(page)).toEqual({ type: 'size', id: 1, width: 350, height: 200 });
  });

  test('once the reader has dragged a card, it says only its size, and may grow past the room it had by the sentence', async ({ page }) => {
    const narrow = { ...around({ left: 20, right: 1910 }), sentence: { left: 40, right: 1900, top: 130, bottom: 160 }, word: { left: 460, right: 540, top: 130, bottom: 150 } };
    // Room below the sentence, little above: a card below it, as tall as the room there.
    await fromTray(page, { ...OPEN, around: { ...narrow, height: 400 }, tallest: 1368 }, ...TURNED_DOWN.map(reply));
    await panel(page).locator('[data-action="more"]').click();
    await fromTray(page, ...TURNED_DOWN_MORE.map((event) => ({ type: 'link-reply', id: 1, what: 'more', event })));
    await expect.poll(async () => (await lastSize(page))?.height).toBe(400 - 16 - (160 + 16));

    await fromTray(page, { type: 'placed', id: 1 });

    await expect.poll(async () => (await lastSize(page))?.height).toBeGreaterThan(400 - 16 - (160 + 16));
    expect(await lastSize(page)).not.toHaveProperty('left');
  });
});

test('a press on the panel where it is no button asks the tray app to drag it, and the panel never moves in its window', async ({ page }) => {
  await fromTray(page, { ...OPEN, around: around({ left: 300, right: 1400 }), tallest: 1368 }, ...TURNED_DOWN.map(reply));

  const meaning = panel(page).locator('[data-field="meaning"]');
  const box = /** @type {{ x: number, y: number, width: number, height: number }} */ (await meaning.boundingBox());
  await page.mouse.move(box.x + 20, box.y + 5);
  await page.mouse.down();
  await page.mouse.move(box.x + 220, box.y + 105, { steps: 5 });
  await page.mouse.up();

  expect((await sentToTray(page)).filter((m) => m.type === 'drag')).toEqual([{ type: 'drag', id: 1 }]);
  const host = /** @type {{ x: number, y: number }} */ (await page.locator('#realtime-dictionary-panel').boundingBox());
  expect([host.x, host.y]).toEqual([0, 0]);
});

test('a click on the ✕ or a link is no drag', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="more"]').click();
  await panel(page).locator('[data-action="close"]').click();

  expect((await sentToTray(page)).filter((m) => m.type === 'drag')).toEqual([]);
});

test('Another meaning is asked of the tray app, and its reply takes the place of the answer', async ({ page }) => {
  await fromTray(page, OPEN, ...TURNED_DOWN.map(reply));

  await panel(page).locator('[data-action="not-this-meaning"]').click();
  expect(await sentToTray(page)).toContainEqual({ type: 'another-meaning', id: 1, lookupId: TURNED_DOWN_ID });
  await fromTray(page, ...DOWN_ALONE.map((event) => ({ type: 'link-reply', id: 1, what: 'another-meaning', event })));

  await expect(panel(page).locator('[data-field="meaning"]')).toHaveText('به سمتِ پایین.');
  await expect(panel(page).locator('[data-field="saved"]')).not.toBeEmpty();
});

test.describe('the Expression lit up over the reading app', () => {
  const lightUps = async (/** @type {import('@playwright/test').Page} */ page) =>
    (await sentToTray(page)).filter((m) => m.type === 'light-up');
  const WITH_SENTENCE = { ...OPEN, sentence: 'They offered him the job, but he turned it down.' };

  test('the HIGHLIGHT line\'s places in the sentence are sent to the tray app to light up', async ({ page }) => {
    await fromTray(page, WITH_SENTENCE, ...TURNED_DOWN.map(reply));

    await expect.poll(() => lightUps(page)).toEqual([{ type: 'light-up', id: 1, spans: [[33, 6], [43, 4]] }]);
  });

  test('another meaning lights up its own Expression in place of the one before', async ({ page }) => {
    await fromTray(page, WITH_SENTENCE, ...TURNED_DOWN.map(reply));

    await panel(page).locator('[data-action="not-this-meaning"]').click();
    await fromTray(page, ...DOWN_ALONE.map((event) => ({ type: 'link-reply', id: 1, what: 'another-meaning', event })));

    await expect.poll(async () => (await lightUps(page)).map((m) => m.spans)).toEqual([[[33, 6], [43, 4]], [], [[43, 4]]]);
  });

  test('a notice in place of the answer lights nothing up', async ({ page }) => {
    await fromTray(page, WITH_SENTENCE, reply({ type: 'notice', kind: 'failed' }));

    await expect(panel(page).locator('[data-field="notice"]')).toBeVisible();
    expect((await lightUps(page)).map((m) => m.spans)).toEqual([[]]);
  });
});

test('"Couldn\'t explain this" asks the tray app to try again', async ({ page }) => {
  await fromTray(page, OPEN, reply({ type: 'notice', kind: 'failed' }));

  await panel(page).locator('[data-field="notice"]').click();

  expect(await sentToTray(page)).toContainEqual({ type: 'retry', id: 1 });
});

test('with no internet, the line can be clicked to try again too', async ({ page }) => {
  await fromTray(page, OPEN, reply({ type: 'notice', kind: 'offline' }));

  await panel(page).locator('[data-field="notice"]').click();

  expect(await sentToTray(page)).toContainEqual({ type: 'retry', id: 1 });
});

test.describe('a Translation of text selected in a reading app', () => {
  const OPEN_TRANSLATION = { ...OPEN, translation: true, word: null, sentence: null };
  const TRANSLATED = [
    { type: 'start', repeat: false, language: 'Persian' },
    { type: 'line', label: 'IN PERSIAN', text: 'نوارهای پهنی از پوست قره‌کل' },
    { type: 'line', label: 'IN PERSIAN', text: ' روی آستین‌ها و جلوی کتش دوخته شده بود.' },
    { type: 'end', saved: false },
  ];

  test('opens "translating", and streams its Persian into the panel, right to left', async ({ page }) => {
    await fromTray(page, OPEN_TRANSLATION);
    await expect(panel(page)).toHaveAttribute('data-shows', 'translation');
    await expect(panel(page)).toContainText('در حال ترجمه…');

    await fromTray(page, ...TRANSLATED.slice(0, 2).map(reply));
    const translation = panel(page).locator('[data-field="translation"]');
    await expect(translation).toHaveText('نوارهای پهنی از پوست قره‌کل');
    await expect(panel(page).locator('[data-action="turn-off-program"]')).toBeHidden();

    await fromTray(page, ...TRANSLATED.slice(2).map(reply));
    await expect(translation).toHaveText('نوارهای پهنی از پوست قره‌کل روی آستین‌ها و جلوی کتش دوخته شده بود.');
    await expect(translation).toHaveAttribute('dir', 'rtl');
    // Its end offers to turn the program off, as a Lookup's does.
    await expect(panel(page).locator('[data-action="turn-off-program"]')).toBeVisible();
  });

  test('nothing is lit up over the reading app, and no timing is sent', async ({ page }) => {
    await fromTray(page, OPEN_TRANSLATION, ...TRANSLATED.map(reply));
    await expect(panel(page).locator('[data-field="translation"]')).not.toBeEmpty();

    const sent = await sentToTray(page);
    expect(sent.filter((m) => m.type === 'light-up' || m.type === 'timing')).toEqual([]);
  });

  test('"Couldn\'t translate this" asks the tray app to try again', async ({ page }) => {
    await fromTray(page, OPEN_TRANSLATION, reply({ type: 'notice', kind: 'failed' }));
    const notice = panel(page).locator('[data-field="notice"]');
    await expect(notice).toHaveText('نشد این را ترجمه کنم. برای امتحان دوباره کلیک کنید.');

    await notice.click();

    expect(await sentToTray(page)).toContainEqual({ type: 'retry', id: 1 });
  });

  test('a selection too long to translate at once gets its line, in the panel\'s language', async ({ page }) => {
    await fromTray(page, { ...OPEN_TRANSLATION, language: 'English' }, reply({ type: 'notice', kind: 'too-long' }));

    await expect(panel(page).locator('[data-field="notice"]')).toHaveText('This text is too long to translate at once. Select a shorter part.');
  });

  /** The lines of text that can't be copied, and of a box with none, as the reader reads them in each language. */
  const BOX_LINES = {
    Persian: {
      'cant-be-copied': 'این متن کپی نمی‌شود. کلید Ctrl را نگه دارید و دور آن کادری بکشید.',
      'no-text-in-box': 'در این کادر متنی پیدا نشد.',
    },
    English: {
      'cant-be-copied': "This text can't be copied. Hold Ctrl and drag a box around it.",
      'no-text-in-box': 'No text found in this box.',
    },
  };

  for (const [language, lines] of Object.entries(BOX_LINES)) {
    for (const [kind, line] of Object.entries(lines)) {
      test(`the ${kind} line in ${language}, in place of a Translation, with nothing to click`, async ({ page }) => {
        await fromTray(page, { ...OPEN_TRANSLATION, language }, reply({ type: 'notice', kind }));

        const notice = panel(page).locator('[data-field="notice"]');
        await expect(notice).toHaveText(line);
        await expect(notice).toHaveCSS('direction', language === 'English' ? 'ltr' : 'rtl');
        await expect(notice).not.toHaveAttribute('data-action', 'retry');
        await expect(panel(page).locator('[data-field="translation"]')).toBeEmpty();
      });
    }
  }

  test('a Lookup after it opens as a Lookup again', async ({ page }) => {
    await fromTray(page, OPEN_TRANSLATION, ...TRANSLATED.map(reply));

    await fromTray(page, { ...OPEN, id: 2 }, ...TURNED_DOWN.map((event) => ({ type: 'reply', id: 2, event })));

    await expect(panel(page)).toHaveAttribute('data-shows', 'lookup');
    await expect(panel(page).locator('[data-field="meaning"]')).not.toBeEmpty();
  });
});

/** Each notice the panel shows in place of an answer in the reading apps, as the reader reads it in each language. */
const NOTICES = {
  Persian: {
    'month-limit': 'جست‌وجو تا اول ماه بعد متوقف است (سقف ۲۰ دلار در ماه).',
    'spend-limit': 'جست‌وجو تا اول ماه بعد متوقف است.',
    offline: 'به اینترنت وصل نیست. کمی بعد دوباره امتحان کنید.',
    'key-missing': 'کلید Anthropic وارد نشده است. آن را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.',
    'key-rejected': 'Anthropic کلید واردشده را قبول نکرد. کلید درست را در پنجره‌ی اصلی برنامه‌ی دیکشنری وارد کنید.',
    failed: 'نشد این را توضیح بدهم. برای امتحان دوباره کلیک کنید.',
  },
  English: {
    'month-limit': 'Lookups are stopped until next month (the $20 a month limit).',
    'spend-limit': 'Lookups are stopped until next month.',
    offline: 'Not connected to the internet. Try again in a moment.',
    'key-missing': "The Anthropic API key isn't entered. Enter it in the dictionary app's main window.",
    'key-rejected': "Anthropic didn't accept the key. Enter the right key in the dictionary app's main window.",
    failed: "Couldn't explain this, click to try again.",
  },
};

for (const [language, lines] of Object.entries(NOTICES)) {
  for (const [kind, line] of Object.entries(lines)) {
    test(`the ${kind} notice in ${language}`, async ({ page }) => {
      await fromTray(page, { ...OPEN, language }, reply({ type: 'notice', kind }));

      await expect(panel(page).locator('[data-field="notice"]')).toHaveText(line);
      await expect(panel(page).locator('[data-field="notice"]')).toHaveCSS('direction', language === 'English' ? 'ltr' : 'rtl');
    });
  }
}

test('in English, the panel\'s own words are English, and its bottom line has "Saved to Notebook", "Not this meaning?" and "Turn off in this program"', async ({ page }) => {
  await fromTray(page, { ...OPEN, language: 'English' });
  await expect(panel(page)).toContainText('Looking up…');

  await fromTray(page, ...TURNED_DOWN_IN_ENGLISH.map(reply));

  await expect(panel(page).locator('[data-field="saved"]')).toHaveText('Saved to Notebook');
  await expect(panel(page).locator('[data-action="not-this-meaning"]')).toHaveText('Not this meaning?');
  await expect(panel(page).locator('[data-action="turn-off-program"]')).toHaveText('Turn off in this program');
  await expect(panel(page).locator('[data-action="turn-off-site"]')).toHaveCount(0);
  await expect(panel(page).locator('[data-action="close"]')).toHaveAttribute('aria-label', 'Close');
});

test('the panel takes the reader\'s text size: larger text, a wider panel', async ({ page }) => {
  await fromTray(page, { ...OPEN, textSize: 'large' });

  await expect.poll(async () => (await lastSize(page))?.width).toBe(Math.ceil(350 * 1.15));
});

test('the panel takes Windows\' dark look', async ({ page }) => {
  await fromTray(page, { ...OPEN, look: 'dark' });

  await expect(panel(page)).toHaveAttribute('data-look', 'dark');
});

