// Only the Windows panel's page tests: they serve the page themselves and use no tray app ports.
import { fileURLToPath } from 'node:url';

export default {
  testDir: fileURLToPath(new URL('../../../extension/tests', import.meta.url)),
  testMatch: 'windows-panel.spec.js',
  workers: 1,
  timeout: 60_000,
  reporter: [['list']],
};
