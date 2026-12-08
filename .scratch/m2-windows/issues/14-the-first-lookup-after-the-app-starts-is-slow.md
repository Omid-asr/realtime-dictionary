# 14: The first Lookup after the app starts is slow

**What to build:** to be settled in triage. The first Lookup after the tray app starts takes far longer to its first words than the ones after it. Ticket 08's hand checks found it again, with no screen read to blame. Spec: [Milestone 2](../spec.md), story 26: "the first words of the answer within about 1.5 s plus the time to read the screen".

**Blocked by:** none.

**Status:** needs-triage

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
