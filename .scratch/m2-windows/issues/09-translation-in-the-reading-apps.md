# 09: Translation in the reading apps

**What to build:** the reader selects text the usual way in a reading app, then Ctrl+clicks on the selection, and the panel streams its Persian Translation, as on web pages. Ctrl+click on a word outside the selection is a Lookup and leaves the selection alone; a selection of one word is a Lookup of that word. Word's selection comes from Word itself. Elsewhere the app looks for a selection colour under the click and a sign that the reader made a selection, then takes the text as a copy would, and puts the clipboard back as it was. Spec: [Milestone 2](../spec.md), "What a Ctrl+click means" and "Copies and the clipboard", stories 58–66; the decisions, section 2; [ticket 19 of Milestone 1](../../m1-web/issues/19-translate-selected-text.md) and its Comments.

**Blocked by:** 08 Word.

**Status:** ready-for-agent

- [ ] **Word:** a Ctrl+click inside a selection of more than one word is a Translation of the selection's text from UI Automation, with no copy. Inside a one-word selection, or outside the selection, it is a Lookup, and the selection stays.
- [ ] **Elsewhere:** the click is on a selection colour (unlike the page's own background around it) **and** the hook saw the reader make a selection in that window since their last plain click (a drag, a double- or triple-click, Shift with a click, Shift with the arrow keys). Then the app copies: more than one word is a Translation of the copied text; one word is a Lookup of the word under the point. Without both signs it is a Lookup, and nothing is copied.
- [ ] **The reader's own highlights** in the Kindle app and Acrobat are not taken for a selection: a Ctrl+click on a highlighted word is a Lookup. What each tried app needed is written into this ticket.
- [ ] **The copy:** a simulated Ctrl+C into the reading app once the reader's Ctrl is accounted for. A reading app that isn't in front is brought to the front first.
- [ ] **The clipboard:** everything on it is saved before the copy and put back after it, whatever came, marked so that the putting back stays out of the Win+V history and the cloud clipboard. Nothing came is judged by the clipboard's sequence number within a short wait, or by no text in what came.
- [ ] **The Kindle app's citation line** is taken off the copied text before translating.
- [ ] **A copy with no text** starts nothing for now; ticket 10 gives it its line in the panel.
- [ ] **The Translation** follows every rule of a Translation on a web page: the panel's Translation mode, the 1,500-word and 15,000-character limit with its line, not saved, its cost in the ledger, the $10 notice and the $20 stop, "Couldn't translate this, click to try again". The title goes to the model in place of the page's title.
- [ ] **Seam 1:** tests of Word's selection (inside, outside, one word); the colour with and without a selection seen; a copy of several words, of one word, of nothing, of a picture; the clipboard put back each time, marked; the Kindle citation line taken off; a reading app not in front brought forward; a Translation's call in the ledger and nothing saved; too long.

## Hand checklist

For the agent, on the real programs, with Win+V history on:

- [ ] A paragraph selected and translated in Acrobat, Foxit, Thorium, Word and the Kindle app (one copy only in the Kindle app, to spare the book's copy limit).
- [ ] Something copied before: still on the clipboard after each Translation, and only the reading app's copy in the Win+V history.
- [ ] A Ctrl+click on one of the reader's own highlights in the Kindle app and in Acrobat is a Lookup.
- [ ] A Ctrl+click on a word outside the selection is a Lookup and the selection stays.
