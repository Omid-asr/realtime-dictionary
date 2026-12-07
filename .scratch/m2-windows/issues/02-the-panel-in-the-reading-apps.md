# 02: The panel in the reading apps

**What to build:** the panel in a Windows reading app does everything the panel does on a web page, and stays out of the reader's way. It opens at the right edge, the left edge or as a card by the sentence, whichever doesn't cover the clicked paragraph; the reader can drag it, and later panels open where it was left; it closes the ways a reader expects; and its links (More, Another meaning, try again) and one-line notices work. Spec: [Milestone 2](../spec.md), "The panel window", and stories 31–46 and 80–81.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [ ] **Placement,** with the browser's own rule in screen terms: a full-height panel at the right edge of the reading app's window when that misses the clicked paragraph's column (from the OCR boxes); otherwise at the left edge; otherwise a card just above or below the sentence. A card stays where it opened when the reader scrolls.
- [ ] **Dragging:** the reader can drag the panel anywhere. Later panels in the reading apps open where it was left, also after the app restarts. The place is a setting of this PC, in screen pixels, kept apart from the browser's place; dragging in one never moves the other.
- [ ] A saved place that no monitor shows any more is ignored, and the panel finds its own place.
- [ ] "Put the panel back" in the Panel settings puts back both places.
- [ ] **Closing:** Esc closes the panel and is swallowed, only while a panel is open; with none open, Esc reaches the reading app. A plain click outside the panel closes it and reaches the window clicked. ✕ closes it. A new Lookup replaces it. It closes when its reading app's window closes or is minimized, and when another program comes to the front.
- [ ] **Links:** "Example and more" brings More, "Not this meaning?" brings Another meaning, both streamed into the same panel; "Couldn't explain this, click to try again" asks again. The panel's links never activate it.
- [ ] **One-line notices** as on web pages: the $20 stop, Anthropic's limit, no internet (clickable), a missing or rejected key, failed. Saved Lookups keep showing their saved answer after the stop.
- [ ] The panel's own words follow the Explanation Language, its size the reader's text size, and its look Windows' light or dark setting for apps.
- [ ] The bottom line has "Saved to Notebook" and "Not this meaning?" as on a web page, and no "Turn off on this site" (ticket 06 adds "Turn off in this program").
- [ ] **Seam 1:** tests of the messages: the placement asked for (right, left, card) from fixture layouts; a dragged place kept and used, ignored when off every monitor; "Put the panel back"; closing by Esc (swallowed only with a panel open), by a click outside (let through), by another program in front; More and Another meaning from the page's messages.
- [ ] **Seam 2:** the panel's page sends the right message for each link, ✕ and a drag (its new place in screen pixels), and shows each notice in Persian and English.

## Hand checklist

For the agent, on the real programs:

- [ ] The panel by the right edge in Acrobat, as a card in a maximized Foxit with text across the screen, and clear of the right column on a wide two-column Kindle page.
- [ ] Dragged, then a new Lookup opens where it was left; "Put the panel back" returns it.
- [ ] Esc closes the panel and the reading app doesn't react; Esc with no panel leaves full screen in Thorium as usual.
- [ ] Alt+Tab to another program closes the panel.

## Comments

**2026-12-07, from ticket 01's build.** Some of this ticket is already there; check it rather than build it again:
- **Links:** the panel's page sends `more`, `another-meaning` and `retry`, and the reading side streams the replies back (`link-reply`), with Pause checked first. Tested in seam 1 (More while paused) and seam 2 (More and its Example). Not done: the hand check, and seam 2 for Another meaning and try again.
- **Look:** the panel takes Windows' light or dark setting for apps (`IDesktop.AppsAreDark`). Its own words and size already follow the Explanation Language and the text size.
- **To do here:** `Pages/windows-panel.js` repeats `main.js`'s handling of a reply's events (the NO EXPLANATION and NO OTHER READING lines, the end with its links, the Another meaning states). The code review of ticket 01 flagged it against the spec's "not built twice". When the notices are added here, share that handling with `main.js` (one script both pages load) instead of adding to the copy.
