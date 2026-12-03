# Prior art: what existing pop-up dictionaries teach us

Type: research
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

What do existing pop-up and in-context dictionaries do well and badly? Look at GoldenDict / GoldenDict-ng scan popup, Lingoes, ABBYY Lingvo, Yomitan, Readlang, Language Reactor, LingQ, Kindle's built-in dictionary and Vocabulary Builder, Google Translate's tap-to-translate on Android, Mate Translate, DeepL's desktop app, and any close equivalents.

For each, cover: how a lookup is triggered and how accidental popups are avoided; how the popup is laid out and closed; whether multi-word expressions (idioms, phrasal verbs) are detected; how lookups are saved and reviewed later; and what users complain about.

Deliver a short "copy this / avoid this" list for three areas: the popup, capture (triggers), and the Notebook (saving and reviewing).

## Answer

Full findings, with sources: [research/prior-art.md](../research/prior-art.md).

**Popup.** *Copy:* a small frameless card next to the selection that stays on top and never takes focus. It closes with Esc, a click outside, or shortly after the mouse leaves, and a pin keeps it open. Highlight the words treated as the Expression. Show the best-guess Sense with a way to say "not this meaning". Make Save ignore a quick second click. *Avoid:* taking focus, a bubble that won't go away, and giving the literal meaning of an idiom or listing every meaning when one fits.

**Capture.** *Copy:* select first, then press one shortcut. Double-click is opt-in, because double-click also selects words. If Ctrl+C+C is used, let the first Ctrl+C through untouched and act only on a second C within about 500 ms. Have a "never on this site" switch and a global on/off. Never trigger inside text boxes. Always capture the sentence, title and URL, with a length cap. Handle phrasal verbs split by other words ("turned it down"). Offer a right-click fallback for Chrome's built-in PDF viewer. *Avoid:* hovering with Shift, popping up on every clipboard change (Android 10+ blocks background clipboard reads anyway), per-app hooks on Windows, and registering Ctrl+C as a global hotkey.

**Notebook.** *Copy:* save every Lookup automatically, with one switch to pause saving. Keep one Expression with many Lookups, each with its sentence, source title or URL, and time. Store the Explanation that was shown. Browse by source as well as by word. Mark where the Expression sits in the sentence. Add a learning / known / skipped status, tags, and a full Anki or CSV export. *Avoid:* bulk changes made without asking, no bulk delete, slowing down as the Notebook grows, data that can't be exported, and saving a word without its sentence.

Complaints come from forums, reviews and issue trackers, and the research file labels them as user reports.
