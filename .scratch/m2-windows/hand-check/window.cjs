// Drives a trial copy's own windows (main window, panel) for hand checks, without the mouse,
// through the web view's debugging port. Start the trial copy, and only a trial copy, with this
// in its environment (never the reader's own copy: the port lets any program on the PC in):
//   WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS=--remote-debugging-port=9339
// Then, from bash (PowerShell mangles the quotes in the script):
//   node window.cjs list
//   node window.cjs eval "#" 'document.querySelector("#add-program").click(); "clicked"'
//   node window.cjs shot "#" <file.png> [height]
// The second argument is a part of the page's address: "#" is the main window, "panel" the panel.
// "shot" renders the page tall for the picture (default 1800 px), so a section that scrolls is
// seen whole, then puts the page back as it was. Never closes the app's web view.
const path = require("path");
const { chromium } = require(path.join(__dirname, "../../../extension/node_modules/@playwright/test"));

(async () => {
  const [command, urlPart, scriptOrFile, height] = process.argv.slice(2);
  if (!["list", "eval", "shot"].includes(command) || (command !== "list" && (!urlPart || !scriptOrFile)))
    throw new Error("use: list | eval <page> <script> | shot <page> <file.png> [height]");
  const browser = await chromium.connectOverCDP("http://127.0.0.1:9339");
  const pages = browser.contexts().flatMap(c => c.pages());
  if (command === "list") {
    for (const p of pages) console.log(p.url(), "|", await p.title());
    return;
  }
  const page = pages.find(p => p.url().includes(urlPart));
  if (!page) throw new Error("no page with " + urlPart + ": " + pages.map(p => p.url()).join(", "));
  if (command === "eval") {
    const result = await page.evaluate(scriptOrFile);
    console.log(typeof result === "string" ? result : JSON.stringify(result, null, 1));
  } else {
    const session = await page.context().newCDPSession(page);
    const width = await page.evaluate("innerWidth");
    await session.send("Emulation.setDeviceMetricsOverride", { width, height: Number(height || 1800), deviceScaleFactor: 1, mobile: false });
    await page.waitForTimeout(400);
    await page.screenshot({ path: scriptOrFile });
    await session.send("Emulation.clearDeviceMetricsOverride");
    console.log("saved " + scriptOrFile);
  }
})()
  .catch(e => { console.error(e.message); process.exitCode = 1; })
  // Never browser.close(): only this process ends, and the app's web view runs on.
  .finally(() => process.exit());
