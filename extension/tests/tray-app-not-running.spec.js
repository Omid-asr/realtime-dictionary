// @ts-check
import { test, expect, ctrlClick, panelOn } from './support/browser.js';

test('the panel says so in one line when the tray app is not running', async ({ page, site }) => {
  await page.goto(site.url('article.html'));

  await ctrlClick(page, '#offer', 'down');

  await expect(panelOn(page).notice).toHaveText('برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.');
});
