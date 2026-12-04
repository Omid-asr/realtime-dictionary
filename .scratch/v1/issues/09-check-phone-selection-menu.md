# Check the phone: selection menu, Share and pointing

Type: task
Status: resolved
Blocked by: 02, 14
Map: [Realtime Dictionary v1](../map.md)

## Question

Before the Android approach is trusted, check on the user's Samsung Galaxy S23 what the Android capture research could only read about. Follow the 7-part checklist in [research/android-capture.md](../research/android-capture.md), which uses Wikipedia and Google Translate as stand-ins for our app: in Kindle, ReadEra and Chrome, select a word and see whether entries from other apps (such as Google Translate's "Translate") appear in the selection menu, and where. Also check what Kindle's Share sends (does it include the book title?), and run the checklist from "Android: point at a word without selecting" (for example, whether Kindle allows screenshots and whether TalkBack reads its book text).

HITL: Claude gives the checklist one step at a time; the user reports what they see. Record the results per app.

## Comments

Results from the phone check, recorded as they come in (session of 2026-12-04):

- **Kindle allows screenshots.** A normal screenshot (side button + volume down) of a book page saved a real picture of the page: no black image, no warning. So Kindle doesn't block screen capture, and the OCR route can work for Kindle.
- **Kindle lets the user copy text** (user report): selecting text in a book offers Copy. Useful as a fallback, but it needs a selection ("point, don't select"), and since Android 10 a background app can't read the clipboard unless it is the keyboard app or has focus ([research/android-capture.md](../research/android-capture.md), S7). Publisher copy limits may also apply.
- **Kindle's selection menu (checklist B2–B7):** Highlight, Note, Copy, Pin, Share, Report. No ⋮ or More was reported. Kindle's own dictionary card also slides up from the bottom. **No entries from other apps:** "Search Wikipedia" doesn't appear even with Wikipedia installed. This confirms the research's guess: our app can't put a button in Kindle's selection menu, so Share is the only selection-based route into Kindle.
- **Kindle's own dictionary card** (slides up from the bottom when a word is selected) also has Wikipedia and translation panes (user report). These are most likely Kindle's own built-in panes, which have been there for years, not hooks from the installed Wikipedia or Google Translate apps. Other apps can't add a pane there, so this isn't a way in for our app.
- **Kindle's Share (checklist B9–B13):** Share first opens Kindle's own share card (Email, Facebook, Twitter ...). Its **⋮** opens Android's system share sheet ("Sharing text"), the list where other apps normally appear as share targets. The text preview starts: *"I thought of you when I read this quote from "<book title>" ..."*. So **Kindle's Share includes the book title.** (The test book was *Agentic AI Engineering*.)
- **Kindle limits who it shares with.** Android's share sheet from Kindle lists only **Chrome, Gemini and Bluetooth** (under "No recommended people to share with"). Its ⋮ shows the same three and nothing else. Samsung Notes, Gmail and other ordinary text targets don't appear. So Kindle either picks its share targets itself or sends an unusual kind of data. **It is not certain that our app would appear in Kindle's Share list.** This weakens Share as the backup route for Kindle. The probe app in part 3 would settle it.
- **The full text Kindle shares** (seen by sharing to Gemini without sending): *I thought of you when I read this quote from "<full book title, with subtitle>" by <author> … "<selected text>" Start reading this book for free: https://a.co/…*. So it carries the **full book title, the author, the selected text, and a short Amazon link to the book**. The link identifies the exact book, which is useful as the Source in the Notebook.
- **Universal Copy installed from the Play Store; its accessibility switch turned on with no "restricted settings" message** (point-at-a-word checklist C1–C7). This is expected for a Play Store install. A USB-installed app may still get the message (not tested).
- **Kindle hides its book text from accessibility services** (point-at-a-word checklist D1–D8). Universal Copy in Normal mode (which reads the accessibility text tree, like our app would) drew one box around the whole page. Tapping it said *"No text found here by normal mode, switch to scanner mode"*. So **route A (reading Kindle's text tree) doesn't work for a non-TalkBack app.** For Kindle the word and sentence must come from a **window screenshot + OCR** (route B), which works because Kindle allows screenshots. Kindle's text may still reach TalkBack itself (an `isAccessibilityTool` service); that wasn't tested and wouldn't help an app sold on Google Play.
- **OCR works on Kindle's page** (checklist D10–D14): Universal Copy's Scanner mode, which reads the text from a picture of the screen, found the book's text. Together with the screenshot result, this confirms **route B (screenshot + OCR) for Kindle**.
- **Chrome gives its text to accessibility services** (checklist F1–F4): Universal Copy's Normal mode first drew one box around the whole page, but tapping any part highlighted **that paragraph**. So Chrome exposes text per paragraph, and **route A (text tree) works for Chrome**, as the research expected.
- **ReadEra installed; it found an English PDF already on the phone.** Its selection menu (checklist C3–C4, C11–C12): **Copy, Quote, Translate, Dictionary, ⋮**. The ⋮ holds **Note, Web search, Share, Customize**. "Search Wikipedia" doesn't appear directly in the menu, so ReadEra doesn't show other apps' Process Text entries there.
- **ReadEra's Dictionary button lists other apps** (checklist C5–C7): a small sheet "Look up by" offers **Oxford Dictionary, Wikipedia and Chrome**. Wikipedia appeared once it was installed, so ReadEra builds this list from apps on the phone, most likely those that handle Process Text and/or search. **Our app could appear in ReadEra's "Look up by" list the same way.** This is a working selection-based backup for ReadEra.
- **ReadEra hides PDF text from accessibility services** (checklist E4–E6): Universal Copy's Normal mode gave "No text found", just like Kindle. So route A doesn't work in ReadEra, as the research expected.
- **OCR works in ReadEra** (checklist E7–E9): Universal Copy's Scanner mode found the PDF's text, and tapping picks out each paragraph separately. So ReadEra allows screen capture, and **route B (screenshot + OCR) works for ReadEra**, as the research recommended.
- **Phone version** (checklist G): **One UI 9, Android 17.** The S23 has already received the update. The research read the Android 17 sources (`android-17.0.0_r2`), so its platform findings apply as they are.
- **Navigation bar: Buttons** (three buttons at the bottom of the screen), not swipe gestures.
- **Auto Blocker: off.** It won't block installing our test app over a USB cable.
- **Universal Copy uninstalled.** Wikipedia and ReadEra stay on the phone.

## Answer

Checked on the user's Galaxy S23 (One UI 9, Android 17) on 2026-12-04, one step at a time. Universal Copy stood in for our app's accessibility service and Wikipedia stood in for its menu entry. The step-by-step results are in the Comments above.

**The main route works in all three apps.** "Android: point at a word without selecting" planned to read the accessibility text first and fall back to a screenshot plus OCR. On the phone:

| App | Accessibility text (route A) | Screenshot + OCR (route B) | Route to build | Backup that needs a selection |
|---|---|---|---|---|
| **Chrome** | **Yes**: tapping highlights one paragraph | not needed | A | Chrome's menu (well documented; not re-checked) |
| **Kindle** | **No**: "No text found" (hidden from non-TalkBack services) | **Yes**: screenshots allowed, OCR found the text | **B** | **Weak**: Share lists only Chrome, Gemini and Bluetooth, so our app may not appear; no menu entries from other apps |
| **ReadEra** | **No**: "No text found" | **Yes**: OCR found the text and split it into paragraphs | **B** | **Good**: its Dictionary button opens a "Look up by" list built from apps on the phone (Oxford Dictionary, Wikipedia, Chrome), so our app can appear there |

**Kindle's Share text** (seen in Gemini, not sent): *I thought of you when I read this quote from "<full title, with subtitle>" by <author> … "<selected text>" Start reading this book for free: https://a.co/…*. It carries the full title, the author and a link to the exact book. But the OCR route brings no title, so on the phone the **Active Source** the user picks still stands for Kindle and ReadEra.

**Kindle's selection menu:** Highlight, Note, Copy, Pin, Share, Report, plus Kindle's own dictionary card (with its own Wikipedia and translation panes). Nothing from other apps. Copy works, but Android 10+ lets only the focused app or the keyboard read the clipboard.

**Phone settings:** navigation bar uses **Buttons**; **Auto Blocker is off** (a USB install won't be blocked); a Play Store app's accessibility switch turned on **without a "restricted settings" message**.

**Effect on the plan:** Kindle on the phone moves from "Medium, depends on the phone check" to **confirmed via OCR**. OCR quality and speed on small text are still to be measured, in part 3. Kindle drops out of route A for good, so Kindle's word is always found by OCR, and there is no need for Kindle's character positions.

**Not checked, and why:**
- Circle to Search in Kindle: the direct screenshot test answered the same question.
- Sharing a whole sentence: the share text already includes whatever is selected.
- Chrome's selection menu and Share; Samsung's selection-menu app list; Samsung's own PDF viewer; Google Translate as a second stand-in: Chrome already works by route A, and Wikipedia was enough as a stand-in.
- Left for the part 3 probe app: whether our app really appears in Kindle's Share list; whether a USB-installed app gets "restricted settings"; OCR speed and accuracy on the S23; tap-then-tap compared with dragging the bubble.

**Personal-first flag:** none new. OCR of what Kindle allows on screen isn't circumvention (see the Google Play notes in "Android: point at a word without selecting").
