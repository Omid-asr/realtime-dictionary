# 05: Clicks on unusual places

**What to build:** Ctrl+click behaves sensibly everywhere on a page, not only on a word in a paragraph. On something that isn't a word, nothing happens and the click is left to the browser. A word in a link, a button, a heading, a caption, a list item or a table cell is looked up. Boxes the reader types in are left alone. Spec: [Milestone 1](../spec.md), "The extension on the page"; decisions: [Lookups on text that isn't an English word](../../v1/issues/21-not-an-english-word.md).

**Blocked by:** 03 The full panel.

**Status:** resolved

- [x] Ctrl+click on empty space, a number, a date, a symbol, a web or email address, or a word in another script (Persian, Arabic, Chinese) sends nothing and opens no panel, and the browser handles the click as usual (a picture link still opens in a new tab).
- [x] Words with an apostrophe or a hyphen inside ("don't", "well-known") and letters mixed with digits ("1990s", "B2B") are treated as one word.
- [x] Ctrl+click on a word inside a link looks it up and the link doesn't open; on a word in a button, the button isn't pressed.
- [x] A word in a heading, a caption, a list item or a table cell is looked up, with that block's text standing in for the sentence.
- [x] A little text before and after the sentence goes along as context.
- [x] Nothing happens in text fields and editable areas.
- [x] Text the reader had selected is left selected. Ctrl+click on a word outside the selection looks that word up. (Ctrl+click on the selection itself is [19 Translate selected text](19-translate-selected-text.md); until that is built, it looks up the word under the pointer.)

## Comments

**2026-12-05, from the review of [First Lookup, end to end](01-first-lookup-end-to-end.md):** a word cut by markup (a drop cap, `<b>un</b>believable`) sends only the part under the pointer, because `find-word.js` takes the word from one text node. Its place in the sentence is still right. Join the parts here.

**2026-12-06, built.** Only the extension changed; the tray app is not touched. Tests: 121 in a real browser (seam 2; 21 new in `clicks-on-unusual-places.spec.js`, on a new fixture page `places.html`). Several boxes were already met by ticket 01 and are now held by tests of their own.

### How it works

- **The word is found in the text of its whole block,** not in one piece of the page's markup. A word the markup cuts in two (`<b>un</b>believable`, a drop cap) is one word, and it lights up whole.
- **What only stands side by side is not one word.** Two pieces of text with no space between them in the page's source (menu items, an icon and its label) are one word only when they are drawn on one line, closer than a space is wide (a fifth of the size of their letters). Otherwise the sentence that is sent has a space between them: "Home Stories Contact", not "HomeStoriesContact". Two exceptions: a drop cap (one floated letter) is drawn apart from the rest of its word and still belongs to it; a footnote number raised beside a word (`<sup>`, `<sub>`) touches it and is not part of it.
- **A web or email address is not looked up.** The word under the pointer is skipped when what stands between the spaces around it has the shape of an address: a scheme (`https://`), `www.`, an `@` before a dot, a name with a dot and a path after it (`shop.example.ca/sale`), or a name ending in one of a short list of endings (com, org, net, edu, gov, io, co, ir, uk, de, fr, info, app, dev, ai), with a country after it or not (`com.au`). The click is then the browser's.
- **A button and a label are read alone** when the word is in them: their text stands in for the sentence. For a word beside them, they are part of its sentence like any other stretch of the line ("Press Save to keep your changes."). A heading, a caption, a list item and a table cell already were blocks.
- **Context from next door.** `before` and `after` are the sentence before and the one after in the same block. When the sentence is the first or the last of its block (always so for a heading, a caption, a cell), the nearest sentence of the text before or after the block goes along, cut to 300 characters. Only as much of that text as the context can hold is read, so a heading in a very long page costs no more than one in a short one.
- **Text the page keeps from the reader is left out,** of the sentence and of the context: what is not drawn at all (`display: none`, `hidden`) and what is hidden in its place (`visibility: hidden`). The context also leaves out text drawn off the page's left or top edge or in a box a pixel wide (a "skip to content" link, text for screen readers).
- **The reader's selection stays.** The press of the mouse that begins a Lookup would unselect it; the extension stops that, only when there is a selection and the press is a Ctrl+click on a word. A Ctrl+click that is not on a word is left alone, as before.

### Decisions made while building

- **"Drawn close together" decides, not the markup.** A rule by tags would have joined an icon to its label and split a word that a script had put into several pieces.
- **A bare name with a dot and no path is an address only with a common ending,** so that a full stop with no space after it ("the end.Then") does not hide two words from the reader. An address with a rarer ending and no `www.`, scheme or path is looked up word by word. The price: "ASP.NET" and "Socket.IO" have the shape of an address and are not looked up.
- **The words of a menu are one block:** a click on "Stories" sends "Home Stories Contact" as the sentence. The menu's items are stretches of one line; nothing in the page says where one ends but the room between them.
- **Ctrl+click on a word inside the reader's selection looks that word up,** until ticket 19 makes it a Translation.
- **`<input type="button">` and `<input type="submit">` are left to the browser:** their label is not in the page's text, so there is no word to find, and a Ctrl+click presses them as it always did. A `<button>` is handled.
- **The tray app does not pass `before` and `after` on to Claude yet:** the tested request holds the sentence only. They travel with every Explain for when they are used.

### Review

Two reviewers read the work (standards and bugs; the spec). Fixed, each with a test that failed first:

- A footnote number was joined to its word ("cleared1"); any floated label was taken for a drop cap ("NewInbox").
- A button inside a sentence cut that sentence in two for the words around it.
- A label of a form was not read alone, though the spec lists it with the blocks.
- A piece of a word with a little padding of its own (`<mark>`) was split from the rest: the 2-pixel rule became "closer than a space".
- Addresses with a path, with a country after the ending, with "'s" or a dash after them were looked up.
- Hidden text was in the sentence, and a "skip to content" link was the context of the page's first heading.
- Looking for the context could read the whole page (when the text next to a block sat loose in a page-wide wrapper), and its limit of 60 pieces limited nothing. It now gathers only the nearest pieces, and the limit counts every piece of text looked at.
- The press of the mouse did the whole work of a Lookup (sentence and context) for a yes or no: it now only finds the word.

### Left on purpose

- With text selected, a Ctrl+press on a word that turns into a drag selects nothing. Without a selection it selects as before.
- A word of the page that wraps onto a new line between two pieces of markup (`well-<em>known</em>` broken after the hyphen) is sent as two words.
- "x<sup>2</sup>" and "1<sup>st</sup>" are read as two pieces, like a footnote number.
- Not tested: a page that redraws itself between the press and the click; a numbered link; scripts other than Persian (first-lookup tests Persian).
