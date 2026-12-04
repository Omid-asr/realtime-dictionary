# Part 1 architecture: where the Meaning Engine and the Notebook run

Type: research
Status: resolved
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

## Answer

Full findings, with sources, comparison tables and risks: [research/part-1-architecture.md](../research/part-1-architecture.md). Research only; nothing was built or measured.

**Recommendation: one program on the PC, the tray app, does everything in part 1.** A single Windows program starts when the user signs in and waits in the tray. It holds the Meaning Engine, the API key (encrypted for the Windows user), the Notebook, the cost counter, the settings and the main window. Part 2 needs this program anyway, so part 1 adds one program, not two. A hosted backend waits for part 3, when the phone needs it.

- **Extension to engine:** a local web address (`http://127.0.0.1:<port>`), called from the extension's background script, and the answer streams. The local hop costs milliseconds; most of the ~1.5 s goes on the model. Chrome's and Edge's "Local Network Access" prompt doesn't apply to an extension's own background script (High). The tray app listens only on this PC and accepts only the extension.
- **Not chosen:** native messaging (registry entries for both browsers, and it starts a second copy of the helper), a hosted backend now (hosting, deploys, a secret store and a login to set up and keep running), and calling Claude from the extension (puts the key in the browser).
- **Notebook:** one SQLite file in the user's local app-data folder. Only the tray app opens it; the Notebook window is part of the same program, and the extension never touches the file.
- **Caching:** the Notebook is the cache. Before the model answers, only the pointed word is known, not the Expression, so a repeat is: the same sentence, the same Explanation Language, and the pointed word is one of the saved Lookup's HIGHLIGHT words. Anthropic's prompt caching stays on for the fixed instructions.
- **Sync door (part 3):** keep ticket 13's ids, times and deleted mark. Counted things (repeats, each call's cost) are new rows, never edits; **General** gets one fixed id on every device; Reading Sources and Known marks merge by natural keys. Part 3 then only adds columns, so nothing is converted.
- **Cost:** counted in the tray app, once per model call, from the token numbers Claude returns. The tray app checks the month's total before every call: a notice at $10, no more calls at $20 (repeats stay free). Safety net: a separate Anthropic workspace with a $20 monthly limit and an email at $10.

**Personal-use flag:** the key sits on the user's PC inside the tray app. The tray app acts as the backend and the key never reaches the browser, but this only works for personal use. Before selling, the engine moves to a hosted backend and the tray app calls it; the extension doesn't change.

**Needs the user's decision:** whether to accept the tray app as the part 1 backend, the separate workspace, and what happens when the tray app isn't running. Moved to a new ticket, [Part 1 setup: the tray app as the backend](19-part-1-setup-decisions.md).

**Effects elsewhere (if ticket 19 accepts the recommendation):**
- [How a lookup starts on the PC](15-how-a-lookup-starts.md): the trigger is a tray-app setting that the extension keeps a copy of. On web pages the panel is inside the page, so Esc and clicks work there.
- [Windows capture test](08-windows-capture-test.md): its throwaway tray app is the same kind of program; two cheap extra checks (comment added there).
- [Notebook model](13-notebook-model.md) and [Quality bar](12-quality-bar.md): technical additions only (the sync rules above; the extension reports "time to first words" to the tray app). No change to what the user decided.
- `STEP-BY-STEP.md`: the plan assumed a Node backend in step D3. With a .NET tray app as the backend, installing .NET (E1) moves before D3.

**Not verified, left for the first build:** how long a sleeping extension background script takes to wake (it may eat into the 1.5 s), whether listening on `127.0.0.1` raises a firewall prompt, whether Edge gives the extension the same id, and the real time to first words.
