# 10: Text that can't be copied, and the box

**What to build:** when a Ctrl+click on a selection brings no text (a locked PDF, a Kindle book whose copy limit is used up, a scanned page, a picture in Word), the panel tells the reader at once, in one line, what to do: "This text can't be copied. Hold Ctrl and drag a box around it." The reader then holds Ctrl and drags a box around the text, sees the box while dragging, and on release the text in the box is read off the screen and translated. Spec: [Milestone 2](../spec.md), "What a Ctrl+click means" and "The box", stories 67–73; the decisions, section 4.

**Blocked by:** 09 Translation in the reading apps.

**Status:** ready-for-agent

- [ ] **The line:** a copy that is refused or brings only a picture opens the panel with the one line «این متن کپی نمی‌شود. کلید Ctrl را نگه دارید و دور آن کادری بکشید.» / "This text can't be copied. Hold Ctrl and drag a box around it.", in the Explanation Language, and nothing else. No model call.
- [ ] **The box:** Ctrl held, a press that moves more than a few pixels before its release is a box, not a click. A thin outline follows the pointer in a click-through, topmost window that never takes focus. Esc while dragging cancels it. A drag too small to be a box counts as a Ctrl+click.
- [ ] **On release,** the box's part of the window is read (the same picture and OCR, enlarged as the text height needs), its lines joined into sentences and paragraphs as printed (line-end hyphens joined), and a Translation of that text starts, with every rule of a Translation.
- [ ] **A box with no text** the app can read gets one line: «در این کادر متنی پیدا نشد.» / "No text found in this box."
- [ ] The box is only for Translation; it never starts a Lookup.
- [ ] Both new lines are in the panel's per-language tables.
- [ ] **Seam 1:** tests of the line for a refused copy and for a picture-only copy; the box's drag (swallowed, the outline's place, cancelled by Esc, too small counts as a click); the text read from a fixture picture of a box over two paragraphs; an empty box.
- [ ] **Seam 2:** the panel's page shows both lines in Persian and English.

## Hand checklist

For the agent, on the real programs:

- [ ] A PDF that forbids copying, in Acrobat and Foxit: the line, then a box around a paragraph, then its Translation.
- [ ] A scanned page: the line, then the box.
- [ ] A picture with text in Word: the line, then the box.
- [ ] A box over empty margin: the "no text" line.
