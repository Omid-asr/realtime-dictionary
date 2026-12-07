# 07: Double-click, Dictionary Mode and Ctrl twice in the reading apps

**What to build:** the two opt-in triggers work in the Windows reading apps as they do on web pages, and Ctrl twice flips Dictionary Mode while a reading app is in front, with a short notice by the pointer. Spec: [Milestone 2](../spec.md), "The hooks", and stories 21–24.

**Blocked by:** 01 First Lookup in a PDF reader.

**Status:** ready-for-agent

- [ ] **Double-click** (when the reader turned it on): a double-click on a word in a reading app starts a Lookup of that word, and the reading app still gets both clicks and selects the word. The app grabs the window at the first click and reads it only if a second click follows within the system's double-click time and distance, so the selection colour never spoils the reading.
- [ ] **Dictionary Mode** (when on): after the pointer moves and then rests about 0.7 s on a word over a reading app that is on (in front or not), a Lookup starts. Nothing on empty space, not again on the same word, never while the pointer is over the panel.
- [ ] **Ctrl twice** (two presses and releases of Ctrl alone within the system's double-click time, nothing else in between) flips Dictionary Mode while a reading app that is on is in front. Ctrl with another key, with a button or with the wheel never flips it, and always reaches the reading app.
- [ ] **The notice by the pointer:** a small topmost window that never takes focus shows, for a moment, the same wording as the page's notice, in the Explanation Language.
- [ ] Both triggers follow Pause and the reading apps turned off; each Lookup records its trigger.
- [ ] **Seam 1:** tests with the test's clock: a double-click grabbed at the first click and read only after the second; the 0.7 s rest, empty space, the same word, over the panel; Ctrl twice, and Ctrl+C, Ctrl+wheel and a slow second Ctrl that don't flip it; the notice's place and wording.

## Hand checklist

For the agent, on the real programs:

- [ ] Double-click in Foxit on blue-selected text: the right word (the capture test's 8 of 8 after the first-click grab).
- [ ] Dictionary Mode in Thorium: a rest on a word opens the panel; a rest on the margin doesn't.
- [ ] Ctrl twice in Acrobat: the notice by the pointer, and Dictionary Mode flipped in the small window too.
