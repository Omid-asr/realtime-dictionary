// Only the Windows panel's page tests: they serve the page themselves and use no tray app ports.
export default {
  testDir: 'C:/Omid/Personal/AIs/Realtime dictionary/extension/tests',
  testMatch: 'windows-panel.spec.js',
  workers: 1,
  timeout: 60_000,
  reporter: [['list']],
};
