// @ts-check
// The extension's id is fixed by the key in its manifest, so every browser it is loaded in gives
// it the same one, whatever the profile, and a reload keeps it. The tray app answers that id only
// (TrayServer.AllowedOrigins; a tray test checks that the key and that list agree). Each test
// starts the browser afresh, with a new profile. Run in Edge with RTD_TEST_BROWSER=msedge.
// A reload from the browser's extensions page is checked by hand: in the test browser, an
// unpacked extension that reloads itself doesn't come back.
import { test, expect } from './support/browser.js';
import { EXTENSION_ORIGIN } from './support/fake-tray.js';

test('the extension has the id the tray app answers', async ({ context }) => {
  await expect.poll(() => context.serviceWorkers().map((worker) => worker.url())).toEqual([`${EXTENSION_ORIGIN}/background.js`]);
});
