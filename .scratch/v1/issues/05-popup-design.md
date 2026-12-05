# Popup design

Type: prototype
Status: resolved
Blocked by: 03
Map: [Realtime Dictionary v1](../map.md)

## Question

What should the popup look like and how should it behave? Build a few rough designs side by side (a throwaway HTML page is enough), filled with real content from `notes/hard-sentences.md` in both English and Persian, and let the user pick and adjust.

Each design is checked against:

- Readable at a glance, without moving the eyes far from the text.
- Only Persian text is right-to-left and right-aligned. English (the word, English sentences, examples) stays left-to-right and left-aligned, even inside a Persian explanation.
- The meaning comes first; the **Examples** link sits at the end of the meaning.
- Clicking Examples expands the same popup; it never opens a new one.
- Closes with Esc or a click outside.

Also settle: how a multi-word Expression is shown (for example, highlighting "turned ... down" in the sentence), where the popup sits relative to the word pointed at, and the Persian font. (How a lookup starts is its own ticket: "How a lookup starts on the PC".) Use the "copy this / avoid this" list from the prior-art ticket.

## Answer

Tested with the throwaway page [prototypes/popup-design.prototype.html](../prototypes/popup-design.prototype.html). It has four designs (A: a card below the word, B: a sentence strip under the line, C: a small bubble above the word, D: a side panel), each in English and Persian, on light and dark pages. The user compared them one pair at a time, using real sentences.

**Chosen: D, a side panel.**

- **Where:** at the right edge of the window, in the same place every time. The user picked it because it never covers the text being read, and accepted that the eyes move away from the word.
- **The Expression is highlighted twice:** in the page text itself while the panel is open, including split Expressions ("turned … down"), and in the reader's sentence, repeated at the top of the panel. Keep both.
- **Order in the panel:** the Expression and its kind, the sentence, then the meaning. The **Examples** link sits at the end of the meaning, with a quiet "Saved to Notebook" and "Not this meaning?" line below. The exact parts of the meaning belong to "Explanation contract".
- **Examples** open inside the same panel, below the meaning. Approved in Persian too: each English example stays left-to-right and left-aligned, and its Persian version is right-to-left.
- **Closing:** Esc or a click anywhere outside closes the panel, and the highlight goes with it. Nothing stays on screen; the panel appears only for a Lookup. On Windows, Esc doesn't reach the panel, so "Windows capture test" settles how it closes there.
- **Dropped:** the "Earlier on this page" list.
- **Persian font: Vazirmatn.** Its licence (SIL Open Font License) allows a paid app. Persian text is right-to-left and right-aligned, and English words inside it stay left-to-right. When the Explanation Language is Persian, the panel's own labels are Persian too (مثال‌ها, در دفترچه ذخیره شد).
- Not tested, kept from prior art: the panel follows the page's light or dark look.

**What this means for later work**

- **Windows readers (part 2):** we can't change how Acrobat, Foxit, Kindle or Thorium draw their text. So the highlight most likely has to be drawn by a transparent window that clicks pass through, placed over the word boxes that OCR returns. The panel itself is a window at the screen's right edge that doesn't take focus. Both checks are added to "Windows capture test", including whether the panel covers the page when a reader fills the screen.
- **Phone (part 3):** a panel at the right edge doesn't fit a phone screen. Its phone form is in the map's fog.

The prototype stays in `.scratch/v1/prototypes/` on `master`, like the research files, not on a throwaway branch.

## Comments

**2026-12-05, from [Windows capture test](08-windows-capture-test.md):** in a wide Kindle window the right-edge panel **did** cover the paragraph being read. The placement that worked on Windows:

1. The right edge, if it misses the clicked paragraph's column.
2. Otherwise the left edge.
3. Otherwise (the reader is maximized, with text across the screen) a card just above or below the sentence.

The user also asked that **the panel can be dragged anywhere**, with later panels opening where it was left. This was tried and confirmed. The request was general, not Windows-only, so the part 1 spec should carry it for web pages too.

**2026-12-05, from [Main window and settings](20-main-window-and-settings.md):** the quiet line at the bottom of the panel gains one more link, «در این سایت خاموش شود» ("Turn off on this site"). The site is turned back on from the main window.
