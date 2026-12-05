// @ts-check
import http from 'node:http';
import { test, expect, ctrlClick, panelOn } from './support/browser.js';
import { startFakeTray } from './support/fake-tray.js';
import { TRAY_PORTS } from '../src/tray-client.js';

test('the panel says so in one line when the tray app is not running', async ({ page, site }) => {
  await page.goto(site.url('article.html'));

  await ctrlClick(page, '#offer', 'down');

  await expect(panelOn(page).notice).toHaveText('برنامه‌ی دیکشنری در حال اجرا نیست. آن را از منوی استارت باز کنید.');
});

test('the tray app is found again after another program has taken its old port', async ({ page, tray, site }) => {
  await page.goto(site.url('article.html'));
  const panel = panelOn(page);
  await ctrlClick(page, '#offer', 'down');
  await expect(panel.inThisSentence).not.toBeEmpty();

  await tray.close();
  const otherProgram = http.createServer((_, response) => response.writeHead(404).end());
  await new Promise((resolve) => otherProgram.listen(tray.port, '127.0.0.1', () => resolve(undefined)));
  const movedTray = await startFakeTray({ port: TRAY_PORTS[2] });
  try {
    await ctrlClick(page, '#offer', 'waited');

    await expect.poll(() => movedTray.explains.length).toBe(1);
    await expect(panel.inThisSentence).not.toBeEmpty();
  } finally {
    await movedTray.close();
    otherProgram.closeAllConnections();
    await new Promise((resolve) => otherProgram.close(() => resolve(undefined)));
  }
});
