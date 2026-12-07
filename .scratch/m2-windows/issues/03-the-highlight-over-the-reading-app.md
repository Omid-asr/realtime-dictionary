# 03: The highlight over the reading app

**What to build:** while the panel is open, the Expression's words light up over the reading app, as they do in a web page, also when other words split it ("turned … down"). The highlight is a transparent, click-through window over the words' boxes, and it goes away as soon as the text under it moves. Spec: [Milestone 2](../spec.md), "The highlight", and stories 39–40.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [ ] Each HIGHLIGHT word is lit over the reading app, over its OCR box, so a split Expression lights up in parts.
- [ ] The highlight window is topmost, transparent, click-through and never takes focus: clicks and the wheel reach the reading app through it.
- [ ] It is cleared by the wheel, by the arrows, Page Up, Page Down, Home, End and Space while the reading app is in front, by the reading app's window moving or changing size, by the panel closing and by a new Lookup. The panel stays open when the reader scrolls.
- [ ] It sits on the right words at any display scaling (the app is aware of each monitor's scaling).
- [ ] **Seam 1:** tests of the boxes for a split Expression on a fixture picture, and of each event that clears them.

## Hand checklist

For the agent, on the real programs:

- [ ] The highlight sits on the right words in Acrobat, Foxit, the Kindle app and Thorium, including a split Expression.
- [ ] Scrolling or turning the page clears it, and the panel stays.
