# Popup design

Type: prototype
Status: open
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

Also settle: how a multi-word Expression is shown (for example, highlighting "turned ... down" in the sentence), where the popup sits relative to the selected word, the Persian font, and how the popup is called up on a web page (double-click, or select and press a key) without popping up by accident. Use the "copy this / avoid this" list from the prior-art ticket.
