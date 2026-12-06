// @ts-check
// Turning the dictionary off on a website: one click on «در این سایت خاموش شود» at the end
// of the panel's bottom line, or a site added in the app's main window. On every page of a
// site that is off, nothing of the dictionary happens. The page's copy of the settings has
// the list, and asks for it again whenever its tab gains focus.
import {
  test, expect, ctrlClick, middleOf, pageNoticeOn, panelOn, restOn, settingsKept, tapCtrl,
} from './support/browser.js';
import { TURNED_DOWN, TURNED_DOWN_IN_ENGLISH, startFakeTray } from './support/fake-tray.js';

const NONE_OFF = { paused: false, sitesOff: [] };
const THIS_SITE_OFF = { paused: false, sitesOff: ['localhost'] };

/** The same fixture page on another host of the same website: Chrome takes every name under "localhost" to this PC. */
const onNewsHost = (/** @type {string} */ address) => address.replace('//localhost:', '//news.localhost:');

test('the panel\'s bottom line has «در این سایت خاموش شود» once the answer has come, not while it is on its way', async ({ page, context, tray, site }) => {
  await page.goto(site.url('article.html'));
  await settingsKept(context, NONE_OFF);
  const release = tray.replyAndHold(TURNED_DOWN, TURNED_DOWN.length - 1);

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.equivalents).not.toBeEmpty();
  // A click now would turn the site off with this Lookup still to be saved.
  await expect(panel.turnOffLink).toBeHidden();
  release();
  await expect(panel.saved).toHaveText('در دفترچه ذخیره شد');
  await expect(panel.notThisMeaningLink).toBeVisible();
  await expect(panel.turnOffLink).toHaveText('در این سایت خاموش شود');
  await expect(panel.turnOffLink).toBeVisible();
  // The saved line at the start, right in Persian; the two links one under the other at the end.
  const [saved, notThisMeaning, turnOff] = await Promise.all(
    [panel.saved, panel.notThisMeaningLink, panel.turnOffLink].map((part) => part.boundingBox()));
  expect(saved?.x).toBeGreaterThan(notThisMeaning?.x ?? Infinity);
  expect(turnOff?.y).toBeGreaterThan(notThisMeaning?.y ?? Infinity);
});

test('in English the link says "Turn off on this site"', async ({ page, context, tray, site }) => {
  tray.setSettings({ explanationLanguage: 'English' });
  tray.reply(TURNED_DOWN_IN_ENGLISH);
  await page.goto(site.url('article.html'));
  await settingsKept(context, { ...NONE_OFF, explanationLanguage: 'English' });

  await ctrlClick(page, '#offer', 'down');

  const panel = panelOn(page);
  await expect(panel.saved).toHaveText('Saved to Notebook');
  await expect(panel.turnOffLink).toHaveText('Turn off on this site');
  await expect(panel.turnOffLink).toHaveCSS('direction', 'ltr');
});

test('one click turns the site off and closes the panel; on every page of the website nothing starts after it', async ({ page, context, tray, site }) => {
  tray.setSettings({ doubleClick: true, dictionaryMode: true });
  const otherTab = await context.newPage();
  await otherTab.goto(onNewsHost(site.url('places.html')));
  await page.goto(site.url('article.html'));
  await settingsKept(context, { ...NONE_OFF, doubleClick: true, dictionaryMode: true });
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.saved).toBeVisible();

  await panel.turnOffLink.click();

  await expect(panel.panel).toHaveCount(0);
  await expect.poll(() => tray.settingsChanges.map((change) => change.body)).toEqual([{ turnOffSites: ['localhost'] }]);
  await settingsKept(context, { ...THIS_SITE_OFF, doubleClick: true, dictionaryMode: true });

  // This page: Ctrl+click, double-click, a rest and Ctrl twice.
  await ctrlClick(page, '#offer', 'job');
  const offered = await middleOf(page, '#offer', 'offered');
  await page.mouse.dblclick(offered.x, offered.y);
  await restOn(page, await middleOf(page, '#offer', 'turned'));
  await tapCtrl(page);
  // Another tab of the website, open since before, on another host of it.
  await otherTab.bringToFront();
  await ctrlClick(otherTab, '#story', 'journey');
  await page.waitForTimeout(600);
  expect(tray.explains).toHaveLength(1);
  await expect(panelOn(page).panel).toHaveCount(0);
  await expect(panelOn(otherTab).panel).toHaveCount(0);
  await expect(pageNoticeOn(page)).toHaveCount(0);
  expect(tray.settingsChanges).toHaveLength(1);
});

test('turned off on a page of "www.", the site is the website\'s name without it, and its pages without "www." stop at once too', async ({ page, context, tray, site }) => {
  const otherTab = await context.newPage();
  await otherTab.goto(onNewsHost(site.url('places.html')));
  await page.goto(site.url('article.html').replace('//localhost:', '//www.news.localhost:'));
  await settingsKept(context, NONE_OFF);
  await tray.close();
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.notice).not.toBeEmpty();

  await panel.turnOffLink.click();

  // Not yet told to the app, which isn't running: the extension names the site as the app would.
  await settingsKept(context, { sitesOff: ['news.localhost'] });
  await otherTab.bringToFront();
  await ctrlClick(otherTab, '#story', 'journey');
  await otherTab.waitForTimeout(400);
  await expect(panelOn(otherTab).panel).toHaveCount(0);
  const { pending } = await (context.serviceWorkers()[0]).evaluate(
    () => chrome.storage.local.get('settingsPending').then((kept) => ({ pending: kept.settingsPending })));
  expect(pending).toEqual({ turnOffSites: ['news.localhost'] });
});

test('on a site that is off, Ctrl+click on a link is the browser\'s, which opens it in a new tab', async ({ page, context, tray, site }) => {
  tray.setSettings({ sitesOff: ['localhost'] });
  await page.goto(onNewsHost(site.url('places.html')));
  await settingsKept(context, THIS_SITE_OFF);

  const opened = context.waitForEvent('page');
  await ctrlClick(page, '#links', 'report');

  expect((await opened).url()).toContain('dark.html');
  expect(tray.explains).toHaveLength(0);
});

test('another website stays on', async ({ page, context, tray, site }) => {
  tray.setSettings({ sitesOff: ['example.com', 'news.localhost'] });
  await page.goto(site.url('article.html'));
  await settingsKept(context, { paused: false, sitesOff: ['example.com', 'news.localhost'] });

  await ctrlClick(page, '#offer', 'down');

  await expect(panelOn(page).expression).toHaveText('turn (something) down');
  expect(tray.explains).toHaveLength(1);
});

test('turned back on in the app, reaches an open page when its tab next gains focus', async ({ page, context, tray, site }) => {
  tray.setSettings({ sitesOff: ['localhost'] });
  await page.goto(site.url('article.html'));
  await settingsKept(context, THIS_SITE_OFF);
  await ctrlClick(page, '#offer', 'down');
  await page.waitForTimeout(400);
  expect(tray.explains).toHaveLength(0);

  tray.setSettings({ sitesOff: [] });
  const other = await context.newPage();
  await other.goto(site.url('places.html'));
  await page.bringToFront();
  await page.evaluate(() => window.dispatchEvent(new Event('focus')));

  await settingsKept(context, NONE_OFF);
  await ctrlClick(page, '#offer', 'down');
  await expect(panelOn(page).expression).toHaveText('turn (something) down');
  expect(tray.explains).toHaveLength(1);
});

test('a page that missed the turning off gets the app\'s notice: no panel stays, and the page learns of it', async ({ page, context, tray, site }) => {
  await page.goto(site.url('article.html'));
  await settingsKept(context, NONE_OFF);
  tray.setSettings({ sitesOff: ['localhost'] });
  tray.reply([{ type: 'notice', kind: 'site-off' }]);

  await ctrlClick(page, '#offer', 'down');

  await expect.poll(() => tray.explains.length).toBe(1);
  await expect(panelOn(page).panel).toHaveCount(0);
  await settingsKept(context, THIS_SITE_OFF);
  await ctrlClick(page, '#offer', 'job');
  await page.waitForTimeout(500);
  expect(tray.explains).toHaveLength(1);
});

test('More asked of a panel left open on a site turned off since closes the panel', async ({ page, context, tray, site }) => {
  await page.goto(site.url('article.html'));
  await settingsKept(context, NONE_OFF);
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.moreLink).toBeVisible();
  tray.setSettings({ sitesOff: ['localhost'] });
  tray.replyMore([{ type: 'notice', kind: 'site-off' }]);

  await panel.moreLink.click();

  await expect(panel.panel).toHaveCount(0);
  await settingsKept(context, THIS_SITE_OFF);
  // The tray app was told where the panel was, to check.
  expect(tray.mores[0].body).toMatchObject({ site: 'localhost' });
});

test('while the tray app isn\'t running, the site is turned off all the same, and the app hears of it when it next answers', async ({ page, context, tray, site }) => {
  await page.goto(site.url('article.html'));
  await settingsKept(context, NONE_OFF);
  await tray.close();
  await ctrlClick(page, '#offer', 'down');
  const panel = panelOn(page);
  await expect(panel.notice).toHaveText('برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.');

  await panel.turnOffLink.click();

  await expect(panel.panel).toHaveCount(0);
  await settingsKept(context, THIS_SITE_OFF);
  await ctrlClick(page, '#offer', 'job');
  await page.waitForTimeout(400);
  await expect(panel.panel).toHaveCount(0);

  // The app starts again, with no site off as it last knew it, and the tab gains focus.
  const again = await startFakeTray({ port: tray.port });
  try {
    await page.evaluate(() => window.dispatchEvent(new Event('focus')));
    await expect.poll(() => again.settingsChanges.map((change) => change.body)).toEqual([{ turnOffSites: ['localhost'] }]);
    await settingsKept(context, THIS_SITE_OFF);
    expect(again.settings.sitesOff).toEqual(['localhost']);
  } finally {
    await again.close();
  }
});
