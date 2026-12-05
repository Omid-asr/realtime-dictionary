# 05: Clicks on unusual places

**What to build:** Ctrl+click behaves sensibly everywhere on a page, not only on a word in a paragraph. On something that isn't a word, nothing happens and the click is left to the browser. A word in a link, a button, a heading, a caption, a list item or a table cell is looked up. Boxes the reader types in are left alone. Spec: [Milestone 1](../spec.md), "The extension on the page"; decisions: [Lookups on text that isn't an English word](../../v1/issues/21-not-an-english-word.md).

**Blocked by:** 03 The full panel.

**Status:** ready-for-agent

- [ ] Ctrl+click on empty space, a number, a date, a symbol, a web or email address, or a word in another script (Persian, Arabic, Chinese) sends nothing and opens no panel, and the browser handles the click as usual (a picture link still opens in a new tab).
- [ ] Words with an apostrophe or a hyphen inside ("don't", "well-known") and letters mixed with digits ("1990s", "B2B") are treated as one word.
- [ ] Ctrl+click on a word inside a link looks it up and the link doesn't open; on a word in a button, the button isn't pressed.
- [ ] A word in a heading, a caption, a list item or a table cell is looked up, with that block's text standing in for the sentence.
- [ ] A little text before and after the sentence goes along as context.
- [ ] Nothing happens in text fields and editable areas.
- [ ] Text the reader had selected is left selected. Ctrl+click on a word outside the selection looks that word up. (Ctrl+click on the selection itself is [19 Translate selected text](19-translate-selected-text.md); until that is built, it looks up the word under the pointer.)

## Comments

**2026-12-05, from the review of [First Lookup, end to end](01-first-lookup-end-to-end.md):** a word cut by markup (a drop cap, `<b>un</b>believable`) sends only the part under the pointer, because `find-word.js` takes the word from one text node. Its place in the sentence is still right. Join the parts here.
