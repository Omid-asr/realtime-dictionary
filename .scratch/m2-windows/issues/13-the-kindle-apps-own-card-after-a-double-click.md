# 13: The Kindle app's own card after a double-click

**What to build:** to be settled in triage. After a double-click on a word, the Kindle app shows its own menu (Highlight, Note, Copy, Share) and its Dictionary card by the word, and the panel opens too. Ticket 07's hand checks (2026-12-08) found two things that go wrong there. Spec: [Milestone 2](../spec.md), story 21 (double-click), and a question the [capture test](../../v1/issues/08-windows-capture-test.md) left untested: whether the panel covers the Kindle app's own menu after a double-click.

**Blocked by:** none.

**Status:** wontfix

## What was seen

The reader's own book in the Kindle app, in a window of 1700×1050 (not maximized) on a 3440×1440 screen at 150%, with no saved place for the panel.

1. **The panel can cover the Kindle app's menu and card.**
   - For "permissions", at the top of the right column, the Kindle app put its menu and card below the word. The panel opened by the sentence, over the lower half of the menu (its labels and half its icons) and most of the card.
   - For "capable", low on the page, the Kindle app put its card above the word and its menu below. There, the panel opened at the window's top right and covered neither.
   - A panel the reader has dragged keeps its place. In ticket 04, the panel at its saved place, the window's top right, did not cover the menu.
2. **A word partly under the card of the double-click before is read as the part showing.**
   - The picture is taken at the first click (ticket 07), before the Kindle app has closed the card of the previous double-click.
   - With the card still over "perm", "permissions" was read as "Issions". The Kindle app closed the card at that first click, and selected the whole word at the second, so the reader saw "permissions" selected.
   - The model said "Issions" is not an English word. Nothing was saved, but the call was paid for.
   - A double-click on the card itself read no word and started nothing, as it should.
   - Foxit's small toolbar over a selected word might do the same, if Foxit draws it in its own window. It wasn't seen in ticket 07's eleven double-clicks in Foxit.

## Ways to go, for triage

For 1:
- Leave it. The reader asked for the panel, and Esc or a click elsewhere closes it, which shows the menu again. A panel dragged out of the way opens there from then on.
- After a double-click in the Kindle app, open the panel by the sentence on the other side from the Kindle app's menu and card. Where the Kindle app put them is not known to the dictionary; it would be guessed from where the word is in the window.

For 2:
- Take the picture at the second press instead of the first. By then, the Kindle app has closed its card, and it selects the word only at the second click. Foxit's blue selection, the reason for the first click's picture, also comes at the second click, so that picture may be clean too. But the capture test read its picture 150 ms after the second press, and a picture at the second press itself was never tried. Both need checking in the real apps: how fast the Kindle app's card goes, and whether Foxit has drawn its selection by then.
- Leave it. It needs a word half under the Kindle app's card, which the reader can see is covered.

## Comments

**2026-12-08, from ticket 08's hand checks in Word.** A panel opened by the sentence can also cover the reader's next word. For "jezail", in a table cell, the panel opened as a card by its sentence, while the panels for the other words opened at the right edge. The card covered the paragraph above, with its link. The next Ctrl+click, on the link, landed on the panel and started nothing, as it should; with the panel closed, the link worked. Ticket 02's rule keeps the clicked paragraph clear, not the ones around it. Why the right edge wasn't taken for the table cell wasn't looked into.

**2026-12-09, triaged: won't fix for now.** The reader wants the Windows app finished before anything else, and none of this stops daily use:
- **The panel over the Kindle app's menu and card:** left. The reader asked for the panel; Esc or a click elsewhere closes it, and a panel dragged out of the way opens there from then on. Guessing where the Kindle app put its menu would be wrong some of the time, and move the panel where it covers something else.
- **A word half under the card of the double-click before:** left. The reader can see the word is covered, and the cost is one call that saves nothing. Taking the picture at the second press would put ticket 07's Foxit double-clicks at risk, and needs the real apps checked again.
- **The panel by a sentence in a Word table cell:** left, for the same reason as the first.

If daily use (step D7) shows any of these often, it comes back in Part G (polish).
