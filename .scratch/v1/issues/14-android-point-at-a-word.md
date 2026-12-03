# Android: point at a word without selecting

Type: research
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

The user wants to **point at a word, not select text**. On the phone they don't want to select a whole sentence (the approach the Android capture research found). They want to point at a word, phrasal verb or idiom in any reading app, and have our app work out the word, the text around it and the Expression by itself, then show the popup over the reader.

On a Samsung Galaxy S23 (One UI, recent Android; a personal, sideloaded app), what are the realistic ways to do that in **Kindle, ReadEra and Chrome**? Look at:

- **Accessibility service:** can it read the text on screen, and the text node under a touch point, in each of these apps? Does Kindle expose book text to accessibility (TalkBack support)? What about Android's "restricted settings" for sideloaded apps that use accessibility, and battery or privacy costs?
- **Screen capture + OCR:** a floating button or bubble of our app. The user taps it, then taps the word; our app reads the screen (MediaProjection consent rules in Android 14–16, or an accessibility screenshot) and runs on-device OCR (ML Kit text recognition) to find the word under the finger and the lines around it. Does Kindle block screen capture (FLAG_SECURE)?
- **Samsung and Google built-ins** worth knowing about (Circle to Search, Bixby Vision / text extraction, Google Lens): can our app hook into them, or only learn from them?
- What each approach costs the user per lookup (taps), how fast it is, and how reliable it would be.

Deliver a per-approach × per-app table (word under the finger / surrounding text / title / taps per lookup / confidence), a recommendation, and a short plain-language checklist the user can follow on the phone to confirm the key facts. For example: does Kindle allow screenshots; does TalkBack read Kindle's book text.

## Answer

Full findings, with sources, a Google Play column and a step-by-step phone checklist: [research/android-point-at-a-word.md](../research/android-point-at-a-word.md). Nothing was tested on the phone yet, so the Kindle answers are still open.

**Recommendation: one accessibility service, two taps.** Tap a floating button, then tap the word. A see-through layer catches the tap, so Kindle doesn't turn the page. The app first reads the text under the finger from the screen's accessibility text. If that doesn't pin down the word, it screenshots the reader's window and runs on-device OCR (ML Kit). No per-session consent and no "Display over other apps" permission are needed. Screen capture through MediaProjection is worse for personal use: since Android 15 it stops whenever the phone locks, so the user must agree again after every unlock.

| App | Approach | Taps | Confidence |
|---|---|---|---|
| Chrome | Accessibility text: the exact word and the whole paragraph (character positions are in Chromium's source) | 2 | High |
| Kindle | Accessibility text for the paragraph, plus OCR for the word. If both are blocked, fall back to Share (ticket 02). | 2 (3 if the word must be tapped again in our card) | Medium |
| ReadEra | OCR | 2 | Medium |

**Kindle:**
- **Screen capture:** no primary source either way; only one unsupported 2026 blog claims Kindle blocks it. Circle to Search refuses apps that block capture, so trying it in Kindle is a quick phone test.
- **Accessibility:** Amazon documents TalkBack reading book text by paragraph, word, line and character (High). Print-replica and comic books have no readable text. Whether our own service also gets the text is Medium, because Kindle may expose it to screen readers only.

**Built-ins:** Circle to Search and Chrome's Touch to Search can't be hooked; Circle to Search's API is system-only. We can only copy how they feel.

**Google Play (if sold later):**
- **Accessibility route:** allowed only with an in-app disclosure and consent, a Play Console declaration and a video. A dictionary can't use the "accessibility tool" flag. Play forbids getting around another app's screenshot block.
- **MediaProjection route:** allowed with a foreground-service declaration, so it is the safer design for a store version.
- **Kindle's terms:** personal, non-commercial use, and no circumventing content protection. Reading text that Kindle gives to accessibility, or OCR it allows, isn't circumvention. That is the researcher's reading, not legal advice.

**Top risks:** Kindle hides its text or blocks capture; Kindle gives no character positions; sideloading friction ("Allow restricted settings", or Samsung switching the service off); missed taps on small text; Play review if the app is sold.
