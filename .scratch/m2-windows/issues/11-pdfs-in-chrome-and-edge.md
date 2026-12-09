# 11: PDFs in Chrome and Edge

**What to build:** a PDF opened in Chrome's or Edge's own viewer (for example by clicking a link to a paper) is a reading place like any other: Ctrl+click looks a word up, a selection is translated, and the "can't be copied" line and the box work. The extension can't run in the viewer, so it tells the tray app which browser windows show a PDF, and the tray app reads such a window as it reads a reading app. Lookups are saved under the PDF's title with its website beside it, like a web page. Everything else in the browser stays with the extension. Spec: [Milestone 2](../spec.md), "PDFs in Chrome and Edge", stories 74–78; the decisions, section 5.

**Blocked by:** 02, 03, 04, 05, 06, 07, 08, 09, 10 (the decisions make it the milestone's last ticket, after the five reading apps work).

**Status:** wontfix

- [ ] **The extension's report:** through a new local API operation, for each browser window whose active tab shows a PDF in the browser's own viewer: the window's place on the screen, the tab's title and the PDF's address. Sent again whenever that changes (a tab switched, a window moved or resized, the PDF closed), and "none" when no window shows one. The tray app accepts it only from the extension, as its other operations.
- [ ] **The tray app** treats a browser window as a reading app only while it matches a report. There Ctrl+click, double-click, Dictionary Mode, Ctrl twice, Translation, the "can't be copied" line and the box all work. Without a report, everything in the browser is let through, as before.
- [ ] **Where it was read** is a web page: the PDF's address, the tab's title, its website and the browser. Lookups are saved under the PDF's title with its website beside it, identified by the address.
- [ ] **Sites turned off and Pause** decide. The panel's last line is «در این سایت خاموش شود» / "Turn off on this site", which turns the PDF's site off. The Windows reading-app switches don't apply to the browsers.
- [ ] A black picture of the browser window is replaced by a grab of the screen.
- [ ] **Seam 1:** tests of a browser window that matches a report (a Lookup saved by address under the PDF's title, the site turned off respected) and one that doesn't (let through), and of the report's operation (accepted from the extension only).
- [ ] **Seam 2:** a PDF fixture opened in the browser's viewer sends its window's place, title and address to the fake tray app; switching to a web page tab, moving the window and closing the PDF send the change. Every existing extension test still passes in Chromium and Edge.

## Hand checklist

For the agent, in a test copy of Chromium with the extension loaded and the real tray app:

- [ ] A Lookup and a Translation in a PDF opened from a link.
- [ ] A Lookup on an ordinary web page in the next tab is the extension's, as before.
- [ ] The PDF's site turned off from the panel: Ctrl+click in the PDF then does nothing.

Left for the reader at step E4: the same in their own Chrome or Edge.

## Comments

**2026-12-09, won't be built.** The reader said a PDF opened inside Chrome or Edge isn't needed; a PDF is read in Foxit or Acrobat. The spec's section stays, marked not built.
