# 08: Word

**What to build:** Lookups in Word take the word and the sentence from Word's own text, so they are exact, with no misread letters. A Ctrl+click on a word in a link looks the word up and the link does not open; the reader opens links with a right-click. Where Word gives no text at the point, the app reads the screen as in any other reading app. Word was not in the capture test, so this ticket also finds out what Word gives. Spec: [Milestone 2](../spec.md), "Word", and stories 17, 25 and 64; the decisions, section 3.

**Blocked by:** 01 First Lookup in a PDF reader; 03 The highlight over the reading app.

**Status:** ready-for-agent

- [ ] **Word's text through UI Automation's text pattern:** the range at the point, expanded to the word, and to the paragraph, split into sentences with the extension's rules. The Lookup's sentence is Word's text, not OCR's.
- [ ] **Links:** Ctrl+click on a word in a link looks the word up and the link does not open. Word's own Ctrl+click (selecting a sentence) is swallowed too.
- [ ] **OCR where Word gives no text** at the point (a picture, a text box Word doesn't expose), as in any reading app.
- [ ] **The highlight** in Word is drawn over the boxes of Word's text ranges for the HIGHLIGHT words.
- [ ] Asking Word for its text never takes the focus, shows no dialog and doesn't slow Word down; written into this ticket from the real Word.
- [ ] **Word's selection** can be read through UI Automation (its text, and whether a point is inside it), ready for ticket 09.
- [ ] **Seam 1:** tests with the fake desktop's UI Automation for Word: the word and the sentence from Word's text, a link, a point with no text falling back to OCR, the highlight's boxes from text ranges, the selection read.

## Hand checklist

For the agent, on the real Word with a document that has links, a picture and a footnote:

- [ ] Lookups in an ordinary paragraph, in a heading, in a table cell and in a link (which doesn't open).
- [ ] A right-click on the link still offers to open it.
- [ ] A Lookup on a word in a picture falls back to OCR.
- [ ] What Word's UI Automation gave, and anything surprising, written into this ticket.
