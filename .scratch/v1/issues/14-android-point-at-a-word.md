# Android: point at a word without selecting

Type: research
Status: open
Map: [Realtime Dictionary v1](../map.md)

## Question

The user wants to **point at a word, not select text**. On the phone they don't want to select a whole sentence (the approach the Android capture research found). They want to point at a word, phrasal verb or idiom in any reading app, and have our app work out the word, the text around it and the Expression by itself, then show the popup over the reader.

On a Samsung Galaxy S23 (One UI, recent Android; a personal, sideloaded app), what are the realistic ways to do that in **Kindle, ReadEra and Chrome**? Look at:

- **Accessibility service:** can it read the text on screen, and the text node under a touch point, in each of these apps? Does Kindle expose book text to accessibility (TalkBack support)? What about Android's "restricted settings" for sideloaded apps that use accessibility, and battery or privacy costs?
- **Screen capture + OCR:** a floating button or bubble of our app. The user taps it, then taps the word; our app reads the screen (MediaProjection consent rules in Android 14–16, or an accessibility screenshot) and runs on-device OCR (ML Kit text recognition) to find the word under the finger and the lines around it. Does Kindle block screen capture (FLAG_SECURE)?
- **Samsung and Google built-ins** worth knowing about (Circle to Search, Bixby Vision / text extraction, Google Lens): can our app hook into them, or only learn from them?
- What each approach costs the user per lookup (taps), how fast it is, and how reliable it would be.

Deliver a per-approach × per-app table (word under the finger / surrounding text / title / taps per lookup / confidence), a recommendation, and a short plain-language checklist the user can follow on the phone to confirm the key facts. For example: does Kindle allow screenshots; does TalkBack read Kindle's book text.
