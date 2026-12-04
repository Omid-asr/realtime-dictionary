# Part 1 architecture: where the Meaning Engine and the Notebook run

Type: research
Status: open
Blocked by: 13
Map: [Realtime Dictionary v1](../map.md)

## Question

In part 1 (web pages in Chrome and Edge), what runs where on the PC, and how do the pieces talk to each other? Recommend one setup, with the fewest moving parts for a user who isn't a coder to install and keep running.

- **The Meaning Engine and the API key.** The key stays on a backend, never inside an app (map Notes). Compare a small local program on the PC (the tray app, which part 2 needs anyway, and whose main window the user already described) with a small hosted backend from day one. What each means for part 3 (the phone must reach the same engine and the same Notebook) and for selling later. Hosting details for parts 2 and 3 stay out of scope; only the part 1 choice and its door to them matter here.
- **How the Chrome and Edge extension reaches it:** native messaging, a local web address, or the hosted backend. Each must stream the answer so the first words arrive within ~1.5 s ([Quality bar](12-quality-bar.md)).
- **Where the Notebook data lives on the PC,** and how both the extension and the Notebook window (opened from the tray's main window) reach it. The record shape is settled in [Notebook model](13-notebook-model.md): device-made ids, created and changed times, a deleted mark, an empty owner field.
- **Repeats:** the same Expression in the same sentence returns the saved answer with no model call ([Notebook model](13-notebook-model.md)). Is that enough caching, or is a separate cache needed?
- **Sync in part 3:** how sync can be added later without converting old Lookups.
- **Cost:** where the cost of each Lookup is counted, and where the $10 notice and the $20 stop are enforced.

Background: [research/windows-capture.md](../research/windows-capture.md) (the tray app, the popup on Windows), [research/meaning-engine-options.md](../research/meaning-engine-options.md) (calls, caching, cost), [Explanation contract](11-explanation-contract.md) (the three engine operations). Anything about Claude models, prompts or cost also calls the `claude-api` skill.
