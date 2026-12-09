# 14: The first Lookup after the app starts is slow

**What to build:** the first Lookup after the tray app starts gets its first words about as fast as the ones after it, in the reading apps and in the browser. The first Lookup after the tray app starts takes far longer to its first words than the ones after it; ticket 08's hand checks found it again, with no screen read to blame. First measure where the time goes, then make it ready while the app starts. Spec: [Milestone 2](../spec.md), story 26: "the first words of the answer within about 1.5 s plus the time to read the screen".

**Blocked by:** none.

**Status:** ready-for-agent

- [ ] **Measured:** with `RTD_READING_LOG=1`, the log gives the time of each step of a Lookup from the click's release: the word read (screen or document), the panel shown, the API key read, the call sent, the model's first words, and the panel's first words. A Lookup from the browser gives the same steps from the request's arrival. The log never gives the key or the book's text.
- [ ] **Ready at the start:** what the measures show is slow the first time is done once while the app starts, in the background: for example the panel's web view made and kept hidden, the key read, a connection to the model's servers opened, a small picture read by text recognition. No paid call, nothing shown, and the tray icon and the extension's port come up no later than now.
- [ ] If the log shows the same wait after a long pause (a connection dropped while idle), the connection is kept ready then too, still with no paid call.
- [ ] **Seam 1:** the start makes no model call (the fake Claude gets nothing until a Lookup), and a Lookup asked while the start's work is still going is answered, not held up or made twice.

## Hand checklist

For the agent, on the real programs (a trial copy, `RTD_READING_LOG=1`):

- [ ] A trial copy just started: the first Lookup in a reading app gets its first words within about 0.5 s of the later ones, and the log shows where the time went before and after.
- [ ] The same for the first Lookup from the browser after a start.

## What was seen

Each in a trial copy just started, with `RTD_READING_LOG=1`, on this PC. "First words" is the panel's own time from the click's release.

- **Ticket 03's hand checks:** the first Lookup took 6684 ms to read the screen and 8.6 s to its first words. The later ones took 1.0–2.6 s.
- **Ticket 04's:** Thorium's first Lookup took 4.6 s to its first words. This was put down to the text recognition engine loading.
- **Ticket 08's (2026-12-08):** in Word, from Word's own text, so with no screen read.
  - The first Lookup took 10.4 s to its first words, though the model's first words came 1.6 s after its call.
  - The later ones took 0.9–2.0 s.
  - So about 8.8 s went somewhere else, and the engine loading doesn't explain it.
- **The reader's Notebook:** it has slow Lookups in Chrome too, at the start of several sittings: 5.9, 7.0, 9.7 and 19.3 s, against 1–2 s after. Whether those followed a start of the app isn't known.

## Where the time may go

None of this is measured yet:
- the panel's web view, made for the first time;
- the first connection to the model's servers;
- the API key, read and decrypted.

A log line at each step of the first Lookup would tell.

## To decide

- Whether to measure it first, with the log lines above.
- Whether to warm these up when the app starts, as ticket 04 suggested for the text recognition engine (reading a small picture once at start).

## Comments

**2026-12-09, triaged: ready for the agent.** Both of "To decide": measure first, then warm up at the start. A slow first Lookup is met every time the PC starts, so it matters for daily use. The warm-up must cost nothing: the model is never called for it.

**2026-12-09, later, in Part G.** The reader asked to finish the Windows app today. The slow first Lookup doesn't stop daily use (one slow Lookup after each start), so this waits for Part G (polish). It stays ready for the agent as written above.
