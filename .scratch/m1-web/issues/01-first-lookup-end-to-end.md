# 01: First Lookup, end to end

**What to build:** the reader Ctrl+clicks a word in an ordinary paragraph of a web page in Chrome, and a plain panel at the right edge of the window streams the Persian Explanation of that word in that sentence. This is the thinnest path through everything: the tray app in its simplest form (it runs, listens on the local address, and answers Explain by asking Claude with the approved prompt and the tested model setup), and the extension in its simplest form (the page script finds the word and its sentence, the background script relays the stream, the panel shows the labelled lines as they arrive). Saving, the highlight and the rest come in later tickets. Spec: [Milestone 1](../spec.md), sections "The two programs", "The local API" (Explain) and "The Meaning Engine".

**Blocked by:** None (can start immediately). `STEP-BY-STEP.md` step D3 (.NET and the app's Anthropic workspace) must be done first.

**Status:** ready-for-agent

- [ ] Ctrl+click on a word in a paragraph opens a panel that shows, as they arrive: the pronunciation, the Expression and its kind, the meaning, the Persian equivalents and the sentence in Persian.
- [ ] The first words appear before the answer is complete (the answer streams from Claude through the tray app to the page).
- [ ] The tray app asks for the Anthropic API key once, in a simple box, stores it encrypted for the Windows user, and never sends it to the extension.
- [ ] The request to Claude matches the tested setup (model, effort, the cached instructions block, the Explanation Language in the second system block and in the user turn), with the model and effort set in one place.
- [ ] The tray app listens only on `127.0.0.1`, on the first free port of a short fixed list, and accepts only requests whose `Origin` is the extension's id and whose `Host` is exactly that address. The extension has a fixed id and finds the port with a health check.
- [ ] Test seam 1 exists: a test starts the tray app's server in memory, replaces only the call to Claude with a fake that plays back a recorded stream, and checks the streamed Explanation.
- [ ] Test seam 2 exists: a test loads the unpacked extension into a real browser, opens a fixture page, Ctrl+clicks a word, and checks what is sent to a fake tray app and what the panel shows.
- [ ] Measured on a real page and written into this ticket: the time from the click to the first words, how long a sleeping background script takes to wake, and whether Edge gives the extension the same id.
