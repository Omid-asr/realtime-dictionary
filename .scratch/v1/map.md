# Realtime Dictionary v1: map

Label: wayfinder:map

## Destination

A clear way to the **part 1 spec** (web pages in Chrome and Edge, plus the Meaning Engine and the Notebook), ready for `/to-spec`. The choices that shape all three parts must already be made: what the popup shows, the quality bar for Persian, how lookups are saved, and whether capture actually works in the Windows readers (Acrobat, Foxit, Kindle for PC, an EPUB reader) and on Android.

## Notes

- **The user is not a coder.** In every session: one simple action per reply, in plain words. Claude does the technical work itself and asks for a simple go-ahead.
- **Skills:** grilling tickets call `grilling` + `domain-modeling`; prototype tickets call `prototype`; research tickets call `research`. Anything about Claude models, prompts or cost also calls `claude-api`.
- **Settled while charting** (these shape the destination):
  - Personal use only: no accounts, no app stores, no other users.
  - Platform order: (1) web pages in Chrome and Edge, (2) PDF, EPUB and Kindle on Windows, (3) Android (Samsung Galaxy S23). No iPhone.
  - Windows readers to support: Adobe Acrobat (64-bit), Foxit PDF Reader, **Kindle for PC**, and one EPUB reader (to be picked).
  - Phone readers: Kindle, Chrome, and one PDF app (to be picked).
  - API budget: up to **$20 a month**.
  - **One shared Notebook** across PC and phone. Syncing is built in part 3, but the part 1 Notebook must be designed for it.
  - **No bilingual reviewer.** The user's own review is the Persian quality bar. The Persian rules learned so far are in `notes/hard-sentences.md`.
  - Right-to-left applies only to Persian text. English always stays left-to-right and left-aligned.
- **Background:** `BUILD-GUIDE.md`, `notes/my-readers.md`, `notes/hard-sentences.md`, `GLOSSARY.md`.
- **Research findings** live on local `research/<name>` branches (the repo has no remote). Each research ticket's Answer summarises them and says where the full file is.

## Decisions so far

<!-- one line per closed ticket: [title](issues/NN-slug.md): gist -->

## Not yet specified

- Where the Notebook data lives on the PC in part 1, and how it will sync with the phone in part 3. Clears after the Notebook model.
- Where the Meaning Engine runs during part 1 (on the PC), how the browser extension reaches it, and how repeated lookups are cached.
- If Kindle for PC can't be read directly: whether reading the screen (OCR) is good enough, or Kindle on PC drops out. Clears after the Windows capture test.
- If the phone's selection menu doesn't offer our entry in Kindle: what the Android fallback is. Clears after checking the phone's selection menu.
- Settings: choosing the Explanation Language, turning the dictionary off on some sites, the keyboard shortcut.
- What happens with non-English text, very long selections, or a whole sentence selected.

## Out of scope

- Languages other than English. Only English words, explained in English or Persian.
- iPhone / iOS.
- Mac and Linux.
- Going public: user accounts, app-store listings, other users.
- Built-in flashcards (export to Anki instead), pronunciation audio, sharing the Notebook with others.
- Detailed plans for part 2 (Windows) and part 3 (Android), including where the backend is hosted online. These are written later, at steps E2 and F3 of `STEP-BY-STEP.md`.
