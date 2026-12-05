# 01: First Lookup, end to end

**What to build:** the reader Ctrl+clicks a word in an ordinary paragraph of a web page in Chrome, and a plain panel at the right edge of the window streams the Persian Explanation of that word in that sentence. This is the thinnest path through everything: the tray app in its simplest form (it runs, listens on the local address, and answers Explain by asking Claude with the approved prompt and the tested model setup), and the extension in its simplest form (the page script finds the word and its sentence, the background script relays the stream, the panel shows the labelled lines as they arrive). Saving, the highlight and the rest come in later tickets. Spec: [Milestone 1](../spec.md), sections "The two programs", "The local API" (Explain) and "The Meaning Engine".

**Blocked by:** None (can start immediately). `STEP-BY-STEP.md` step D3 (.NET and the app's Anthropic workspace) must be done first.

**Status:** resolved

- [x] Ctrl+click on a word in a paragraph opens a panel that shows, as they arrive: the pronunciation, the Expression and its kind, the meaning, the Persian equivalents and the sentence in Persian.
- [x] The first words appear before the answer is complete (the answer streams from Claude through the tray app to the page).
- [x] The tray app asks for the Anthropic API key once, in a simple box, stores it encrypted for the Windows user, and never sends it to the extension.
- [x] The request to Claude matches the tested setup (model, effort, the cached instructions block, the Explanation Language in the second system block and in the user turn), with the model and effort set in one place.
- [x] The tray app listens only on `127.0.0.1`, on the first free port of a short fixed list, and accepts only requests whose `Origin` is the extension's id and whose `Host` is exactly that address. The extension has a fixed id and finds the port with a health check.
- [x] Test seam 1 exists: a test starts the tray app's server in memory, replaces only the call to Claude with a fake that plays back a recorded stream, and checks the streamed Explanation.
- [x] Test seam 2 exists: a test loads the unpacked extension into a real browser, opens a fixture page, Ctrl+clicks a word, and checks what is sent to a fake tray app and what the panel shows.
- [x] Measured on a real page and written into this ticket: the time from the click to the first words, how long a sleeping background script takes to wake, and whether Edge gives the extension the same id.

## Comments

**2026-12-05, built.** Commits `151ed8b` (the build) and `4e74765` (fixes from the review). The tray app is in `tray/`, the extension in `extension/`; how to run and test both is in `CLAUDE.md`. Tests: 33 in the tray app (seam 1), 14 in a real browser (seam 2).

### Measured on a real page

The real tray app, the real Claude, the unpacked extension in Chromium 159, on `en.wikipedia.org/wiki/Lighthouse`. Times are from the Ctrl+click, taken by the page script itself (`data-relay-ms`, `data-first-words-ms` and `data-all-ms` on the panel).

| | First words | Whole answer |
|---|---|---|
| A usual Lookup (11 of them) | 1.1–1.5 s | 2.7–3.4 s |
| The first Lookup after the instructions' cache has run out (one seen) | 5.9 s | 8.0 s |

- **Almost all of the wait is Claude.** From the click to the background script having the request: 1–6 ms when it is awake.
- **A sleeping background script takes about 65 ms to wake** (65, 66 and 67 ms in three tries). The first Lookup after the browser starts also looks for the tray app's port: 13–33 ms in all. Neither is worth working on.
- The browser never put the background script to sleep while the test tool was attached (it stayed running through three 75-second waits), so for this measurement it was stopped through the browser's developer interface (`ServiceWorker.stopAllWorkers`) and the next Ctrl+click woke it.
- **Edge gives the extension the same id:** `kloojoojffigcbojihlednpkajhpodkk` in Edge 158 and in Chromium 159, loaded unpacked from `extension/src`. The id comes from the `key` in the manifest.
- Chrome itself (158) no longer loads an extension from the command line, so the tests and these measurements use Chromium. In Chrome the extension is loaded by hand ("Load unpacked").

### Found while building

- **A background script's GET carries no `Origin`; its POST does.** The tray app only answers the extension's origin, so the health check is `POST /health`.
- **An open channel does not keep the background script awake** (Chrome 114 and later); only messages on it do. The channel between the page and the background script therefore closes about 30 seconds after an answer ends. The page treats that as a failure only when the answer had not ended.
- The Anthropic C# SDK sends the key as `Authorization: Bearer`, not `x-api-key`, and posts to `/v1/messages` with the beta named in a header.
- One real call through the tray app's server confirmed the request shape before the browser was involved: first line after 1.6 s, all after 3.0 s, on a cold cache.
- The recorded answer the tests play back is round `r8-another` of the re-test, word for word.

### Review (two reviewers, standards and spec)

No documented standard broken; the request to Claude and the embedded instructions match the tested setup exactly. Fixed: a notice overwritten when the background script slept; a stale port when another program answers on it; a null word or sentence gave a server error; an unreadable key file counted as a key; only "address in use" moved on to the next port; a duplicated loop in the Engine.

Left as they are, on purpose:

- **Small things that later tickets own came along**, because the thin path needed them to be usable or testable: one-line notices and the ✕ (03), one copy of the app, an Exit menu item and the key notices (07), words with an apostrophe or hyphen and the text around the sentence (05), unlabelled lines dropped (02). Those tickets still own the full behaviour and its wording.
- **Abbreviations are joined back** ("Mr. Carter said…" is one sentence) on top of the browser's sentence segmenter, which splits after "Mr.". A single capital with a full stop is treated as an initial, so "Plan B. Then…" becomes one sentence; too much context is the safer mistake.
- **A word cut by markup** (a drop cap, `<b>un</b>believable`) sends only the part under the pointer. For ticket 05.
- The label names (`MEANING`, `EQUIVALENTS`, …) are known to both programs: the tray app sends each line with its label and the panel decides where it goes.

### Tried by the user in Chrome (2026-12-05)

Loaded unpacked in Chrome 158 and tried on the same Wikipedia page with the real tray app. The panel opened and the Explanations were right. On speed the user's words: not very fast, but not slow either, and the same from one Lookup to the next. That matches the numbers above (first words after about 1.2 s, nearly all of it Claude's own time). Speed is tuned in `STEP-BY-STEP.md` step D6; a repeated Lookup becomes instant with ticket 02.

