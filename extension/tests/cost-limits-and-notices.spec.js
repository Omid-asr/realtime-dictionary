// @ts-check
// When the tray app can't ask Claude: the month's cost reached the stop ($20), Anthropic's
// own spend limit is reached, or there is no internet. The panel says so in one line in
// place of the Explanation, in the Explanation Language; with no internet, a click on the
// line tries again. A saved Lookup is still answered, from the Notebook.
import { test, expect, ctrlClick, panelOn, settingsKept } from './support/browser.js';
import { TURNED_DOWN } from './support/fake-tray.js';

const MONTH_LIMIT = 'جست‌وجو تا اول ماه بعد متوقف است (سقف ۲۰ دلار در ماه).';
const SPEND_LIMIT = 'جست‌وجو تا اول ماه بعد متوقف است.';
const OFFLINE = 'به اینترنت وصل نیست. کمی بعد دوباره امتحان کنید.';

test.describe('one line in place of the Explanation', () => {
  for (const [kind, line] of [['month-limit', MONTH_LIMIT], ['spend-limit', SPEND_LIMIT], ['offline', OFFLINE]]) {
    test(`for ${kind}`, async ({ page, tray, site }) => {
      await page.goto(site.url('article.html'));
      tray.reply([{ type: 'notice', kind }]);

      await ctrlClick(page, '#offer', 'down');

      const panel = panelOn(page);
      await expect(panel.notice).toHaveText(line);
      await expect(panel.meaning).toBeEmpty();
    });
  }

  test('the stop\'s line can\'t be clicked: trying again changes nothing until the next month', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([{ type: 'notice', kind: 'month-limit' }]);
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.notice).toHaveText(MONTH_LIMIT);

    await panel.notice.click();

    // Nothing to click: the line stays, and nothing more was asked.
    await expect(panel.notice).not.toHaveAttribute('data-action');
    await expect(panel.notice).toHaveText(MONTH_LIMIT);
    expect(tray.explains).toHaveLength(1);
  });

  test('with no internet, a click on the line tries again', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    tray.reply([{ type: 'notice', kind: 'offline' }]);
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.notice).toHaveText(OFFLINE);

    tray.reply(TURNED_DOWN);
    await panel.notice.click();

    await expect(panel.saved).not.toBeEmpty();
    await expect(panel.notice).toBeEmpty();
    expect(tray.explains).toHaveLength(2);
  });

  test('"Example and more" says the stop in its own line, and the Explanation stays', async ({ page, tray, site }) => {
    await page.goto(site.url('article.html'));
    await ctrlClick(page, '#offer', 'down');
    const panel = panelOn(page);
    await expect(panel.saved).not.toBeEmpty();
    tray.replyMore([{ type: 'notice', kind: 'month-limit' }]);

    await panel.moreLink.click();

    await expect(panel.moreStatus).toHaveText(MONTH_LIMIT);
    await expect(panel.meaning).not.toBeEmpty();
  });
});

test.describe('with English chosen', () => {
  test.beforeEach(async ({ page, context, tray, site }) => {
    tray.setSettings({ explanationLanguage: 'English' });
    await page.goto(site.url('article.html'));
    await settingsKept(context, { explanationLanguage: 'English' });
  });

  for (const [kind, line] of [
    ['month-limit', 'Lookups are stopped until next month (the $20 a month limit).'],
    ['spend-limit', 'Lookups are stopped until next month.'],
    ['offline', 'Not connected to the internet. Try again in a moment.'],
  ]) {
    test(`the line for ${kind} is in English`, async ({ page, tray }) => {
      tray.reply([{ type: 'notice', kind }]);

      await ctrlClick(page, '#offer', 'down');

      await expect(panelOn(page).notice).toHaveText(line);
      await expect(panelOn(page).notice).toHaveCSS('direction', 'ltr');
    });
  }
});
