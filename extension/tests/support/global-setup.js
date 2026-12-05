// @ts-check
import { realTrayAppIsRunning } from './fake-tray.js';

/**
 * The tests put a fake tray app on the real app's ports. With the real app running,
 * the extension would find it instead and spend real money on fixture sentences.
 */
export default async function globalSetup() {
  if (await realTrayAppIsRunning()) {
    throw new Error('The Realtime Dictionary tray app is running. Exit it (tray icon, Exit) before running the extension tests.');
  }
}
