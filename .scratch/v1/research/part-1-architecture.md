# Part 1 architecture: where the Meaning Engine and the Notebook run

Research for ticket [18 Part 1 architecture](../issues/18-part-1-architecture.md). Written 2026-12-04. Part 1 is web pages in Chrome and Edge on the user's Windows PC. v1 is personal, and selling is a later effort that v1 must not block.

This builds on [meaning-engine-options.md](meaning-engine-options.md) (calls, caching, cost), [windows-capture.md](windows-capture.md) (the tray app), and the settled tickets [11 Explanation contract](../issues/11-explanation-contract.md), [12 Quality bar](../issues/12-quality-bar.md) and [13 Notebook model](../issues/13-notebook-model.md).

Every claim links to a source in the [Sources](#sources) list at the end, for example [S1].

- Chrome, Edge, Chromium source code, Anthropic, Microsoft, SQLite, IETF and MDN pages are **primary** sources.
- Blogs, forums and issue threads are marked **(user report)**. They are weaker evidence.
- Confidence levels:
  - **High** means read in source code or official docs.
  - **Medium** means indirect official evidence, or several consistent user reports.
  - **Low** means one user report, or my own inference or estimate.

---

## 1. Short answer

1. **One program on the PC does everything in part 1: the tray app.** It is a single Windows program that starts when the user signs in to Windows and waits in the system tray. It holds:
   - the **Meaning Engine** (the part that asks Claude and returns the Explanation);
   - the **API key**, stored encrypted for the Windows user;
   - the **Notebook** (one database file);
   - the **cost counter** and the **settings**;
   - the **main window**, which opens the Notebook and the settings.

   Part 2 needs this tray app anyway, and the user already described its main window. So part 1 adds one program, not two. A hosted backend (a small server on the internet) waits until part 3, when the phone needs it.
2. **The Chrome and Edge extension talks to the tray app through a local web address, `http://127.0.0.1:<port>`, and the answer streams.** The extension's background script (its "service worker") makes the request and passes each piece of the answer to the panel on the page as it arrives. The local hop adds milliseconds. Most of the ~1.5 s budget for the first words goes on the model's own ~0.7 s ([10 Meaning quality test](../issues/10-meaning-quality-test.md)). Chrome's and Edge's new "Local Network Access" prompt does not apply to requests from the extension's own background script [S9][S10] (High).
3. **The Notebook is one SQLite file** (a database in a single file that needs no server) in the user's local app-data folder. Only the tray app opens it. The Notebook window is part of the same program, so it reads the file directly. The extension never touches the file: it only asks the tray app for Explanations, and the tray app saves each Lookup itself.
4. **No separate cache is needed.** The Notebook is the cache for repeats. One adjustment: before the model answers, the app knows the sentence and the word pointed at, but not yet the Expression. So the repeat check is: the same sentence, the same Explanation Language, and the pointed word is one of the saved Lookup's highlighted words. Anthropic's prompt caching stays on as well. It is a different thing: it makes the fixed instructions cheap on every call.
5. **Sync door:** keep the ids, times, device and deleted mark from ticket 13. Add three small rules:
   - things that are counted (repeats, the cost of each call) are added as new rows, never edited in place;
   - **General** gets one fixed id on every device;
   - Reading Sources and Known marks merge by natural keys (the page address, the Expression's dictionary form).

   Part 3 then only adds columns and uploads the rows as they are. Nothing is converted.
6. **Cost is counted in the tray app, once per model call, from the token numbers Claude returns** [S15][S16]. The tray app checks the month's total before every call. At $10 it shows one notice. At $20 it makes no more calls, and the panel says so in one line. Repeats stay free and keep working. As a safety net, the app gets its own Anthropic **workspace** (a separate area of the Anthropic account with its own key and limits). That workspace gets a $20 monthly spend limit and an email alert at $10 [S18][S19].
7. **Personal-use flag:** the API key sits on the user's own PC, inside the tray app. Read strictly, the map rule says "the key stays on a backend, never inside an app". Here the tray app *is* the backend, and the key never reaches the browser or any web page. That only works for personal use. Before selling, the engine moves to a hosted backend, and the tray app switches to calling it. The extension doesn't change, because it only ever talks to the tray app.
8. **Not recommended for part 1:**
   - **Native messaging** (the browser starts a helper program and talks to it directly). It works and streams. But it needs registry entries for both browsers and a file listing the extension's id. It also starts a *second* copy of the helper, separate from the running tray app.
   - **A hosted backend from day one.** It means more things to set up and keep running now: a hosting account, deploys, a secret store, and a login so strangers can't spend the key.
   - **Calling Claude straight from the extension.** That puts the key in the browser.

---

## 2. The picture: what runs where

```
 Chrome or Edge (the extension)                Windows tray app (one .exe, starts at sign-in)
+----------------------------------+          +---------------------------------------------+
| Content script (inside the page) |          | Local API, 127.0.0.1:<port> only             |
|  - trigger, word, sentence, title|          |   Explain / More / Another meaning (stream)  |
|  - side panel and highlight      |          |   Settings (small JSON)                      |
|            |  Port messages      |          |                                              |
|            v                     |  fetch,  | Meaning Engine  --HTTPS, stream-->  Claude   |
| Service worker (background)      | streamed | Notebook (SQLite file)                       |
|  - one request per Lookup        |--------->| Cost ledger and $10 / $20 checks             |
|  - passes the stream to the page |          | Settings                                     |
+----------------------------------+          | Main window: Notebook, settings, month totals|
                                               +---------------------------------------------+
 Part 2 adds: the tray app's own capture (OCR, UI Automation) and its side panel, calling the
 same engine inside the same program.
 Part 3 adds: a hosted backend. The engine moves there, and the tray app and the phone call it.
```

---

## 3. Comparison of the options

### 3.1 Whole setups

| Setup | What the user installs and keeps running | Streams, first words by ~1.5 s? | Where the API key lives | How the Notebook window reaches the data | Door to part 3 (phone) | Door to selling | Personal use only? |
|---|---|---|---|---|---|---|---|
| **A. Tray app + local web address (recommended)** | The extension, plus one tray app that starts by itself | Yes. Local hop is milliseconds (Low, estimate); service-worker wake-up not measured | The PC, encrypted for the Windows user [S31] | Same program, direct | Engine moves online; tray app points at it; extension unchanged | Same move; the extension's request format already matches a web server's | **Yes**, until the engine moves online |
| B. Tray app + native messaging | The extension, the tray app, a host manifest file and registry keys for Chrome and Edge [S1][S2] | Yes, with `connectNative` [S1] | The PC | Same program, but the browser starts a second copy of the host, which needs a relay or becomes a second writer [S1] | Same as A, but the native link stays a PC-only part | Fine for store extensions; more installer work | Yes, until the engine moves online |
| C. Hosted backend from day one | The extension, the tray app (Notebook window, part 2), and a hosted service with a secret, deploys and a login | Yes. Adds an internet round trip at the start (Low, estimate) | The hosted service's secret store [S34] | Still needs the tray app or a hosted Notebook | Ready | Ready | No |
| D. Engine inside the extension | The extension only | Yes | **In the browser** [S20] | No tray app, so no Notebook window as designed | Nothing reusable | Breaks the key rule | Breaks the rule even for personal use |

### 3.2 Only the link from the extension to the engine

| | Local web address (127.0.0.1) | Native messaging | Hosted web address |
|---|---|---|---|
| Setup pieces | The tray app listens on one port | Host manifest with the exe's full path and allowed extension ids (no wildcards); registry keys; Edge also wants the ids from both stores [S1][S2] | A hosting account, a domain, a login token in the extension |
| Who runs the other end | The tray app already running | A new process the browser starts [S1] | The hosted service |
| Streams | Yes: `fetch()` and read the body as it arrives [S14] | Yes: many messages over one port [S1] | Yes, same as local |
| Browser rules | No CORS block and no Local Network Access prompt from the service worker [S4][S9][S10] | None. Not available in content scripts [S1] | Normal web request |
| Size limits | None that matter | 1 MB per message to the browser [S1] (an answer is a few kB) | None that matter |
| Works when the tray app is off? | No: the extension shows one line | Yes: the browser starts the host (it could even start the tray app) | Yes, for Explanations; but no Notebook on the PC |

---

## 4. Details, ticket bullet by bullet

### 4.1 The Meaning Engine and the API key

**Recommended: the tray app holds the engine and the key in part 1.**

- **The program.** One Windows program in C#/.NET, the language BUILD-GUIDE already picked for the Windows helper. .NET can publish it as a single self-contained `.exe` that needs no separate .NET install [S30] (High).
  - It starts at sign-in through the user's `Run` registry key [S33]. Windows may start programs in that key a little late after sign-in [S33] (High).
  - Nothing else needs installing for part 1: no Node server and no second terminal.
- **The engine.** The three operations from [11 Explanation contract](../issues/11-explanation-contract.md): **Explain**, **More** and **Another meaning**. Each one:
  - builds the prompt;
  - makes one streaming request to Claude;
  - reads the labelled lines as they arrive;
  - passes them on to the extension;
  - when the answer is complete, saves it in the Notebook and logs the cost.

  The official C# SDK supports streaming (`CreateStreaming`) [S22] (High).
- **Which credential.** A Developer API key from the Claude Console, made inside a **dedicated workspace** for this app (see 4.6).
  - Anthropic's own sign-in (`ant auth login`) is meant for working "on your own computer, as you work" [S20]. Its sign-in also expires after a while [S22]. That suits a developer at a terminal, not a program that runs in the tray for months.
  - A Developer API key is meant for "a tool that asks for a key" [S20] (High).
  - The user pastes the key once into the settings window. Claude can walk the user through it in a `/wizard` step.
- **Where the key is stored.** Encrypted with Windows' own data protection (DPAPI). Typically only the same Windows user on the same PC can decrypt it [S31] (High). Windows Credential Manager would do the same job [S32]. It is never written in plain text and never sent to the extension.
- **The map rule ("the key stays on a backend, never inside an app").** In part 1 the tray app plays the backend's role:
  - the key never reaches the browser, the extension or any web page;
  - it is encrypted for one Windows user;
  - the $20 workspace limit caps the damage if it ever leaks.

  This matches BUILD-GUIDE's plan for Milestone 1, where "the backend runs on your PC" until step F2. **Flag: personal use only.** A sold app can't put the key on customers' PCs.

**What it means for part 3 (the phone).** The phone can't reach the tray app reliably: the PC may be off or on another network. Android also has no Anthropic sign-in that proves "this is my genuine app" (App Attest exists only for iOS and macOS) [S20]. So part 3 needs a hosted backend anyway (STEP-BY-STEP F2). The move:
1. The engine's three operations become the hosted backend's endpoints, with the same request and the same streamed lines.
2. The tray app gets one setting, "engine address", and calls the hosted backend instead of Claude.
3. The key leaves the PC.
4. The extension doesn't change, because it only talks to the tray app.

If the hosting choice isn't .NET, the engine is small to rewrite: a prompt file, one request, a line reader and a price table (Low, estimate).

**What it means for selling.** A sold product needs the hosted backend, user accounts and a cost limit per user. That is a separate, later effort (map, Out of scope). This plan leaves two doors open:
- the tray app already talks to its engine through one address;
- the extension already speaks "HTTP request in, streamed lines out", which is exactly what a hosted backend speaks. A store version of the extension could point straight at a hosted address (with a login token) if a buyer has no tray app.

**Hosted from day one (option C), for comparison.**
- **For:**
  - It obeys the key rule literally.
  - The phone and selling are ready earlier.
  - Cost is not the obstacle. For example, Cloudflare Workers' free plan allows 100,000 requests a day, and time spent waiting for Claude doesn't count toward its CPU limit [S35] (High; one example only, since hosting is out of scope).
- **Against:**
  - There is more to set up and keep running now: an account, deploys, a stored secret [S34], and a login token so strangers can't spend the key.
  - Cost limits have to be enforced online.
  - Every Lookup gets an extra internet hop.
  - The tray app is still needed for the Notebook window and for part 2.

  For a user who isn't a coder, that is two systems to keep alive instead of one.

**Engine in the extension (option D): rejected.** Claude's API accepts calls from a browser only with a special "dangerous direct browser access" header. Anthropic's guidance is that the web front end calls your back end, and the back end holds the credential [S20] (High). The key would sit in the browser profile, and part 2 would get nothing reusable.

### 4.2 How the Chrome and Edge extension reaches the engine

**Recommended: a local web address, called from the extension's service worker, streamed.**

**How a Lookup flows**
1. The **content script** (the extension's code that runs inside the web page) sees the trigger. It reads the word, the sentence, a little context, the page title and the address, and opens the side panel.
2. It sends these to the **service worker** (the extension's background script) over a long-lived message channel, a "Port" [S5].
3. The service worker sends one `POST` to `http://127.0.0.1:<port>/explain` with `fetch()`, and reads the reply body piece by piece as it arrives [S14] (High).
   - The browser's built-in reader for streamed events, `EventSource`, can't send a request body [S13]. So the service worker reads the stream itself. That is a few lines of code.
4. Each labelled line goes back to the content script over the Port, and the panel shows it at once.

**Why the service worker, and not the page's own script**
- A content script's requests count as requests from the web page itself, even when the extension has permission for that address [S4] (High).
- From Chrome 142 and Edge 143, a public web page that reaches the user's own PC or local network triggers the new **Local Network Access** permission prompt [S7][S8][S10] (High). Chrome 145 split it into a "local network" and a "loopback" (this PC) permission [S7][S8].
- Extension pages and service workers with host permissions are not blocked by CORS (the browser's rule against cross-site requests) [S4] (High).
- Chromium's code classifies the extension's own address (`chrome-extension://…`) as "loopback" [S9]. Local Network Access checks a request only when it goes from a more public place to a more private one [S8][S11]. So a request from the service worker to `127.0.0.1` goes from loopback to loopback and is not checked (High, source code).
- Edge says: "We don't currently have plans to apply LNA restrictions to extensions. Currently, extensions that have the necessary host permissions are allowed to make local network requests." [S10] (High).
- An issue thread in another project reached the same reading of Chromium's code [S12] (user report).

**Streaming and speed**
- The tray app passes Claude's stream on as it comes. Claude's stream sends text in small pieces ("deltas") [S15] (High).
- The local hop (browser to tray app on the same PC) adds milliseconds (Low, estimate; not measured).
- The budget is ~1.5 s to the first words ([12 Quality bar](../issues/12-quality-bar.md)). The model's own first words took 0.7 s median and 1.2 s for the slowest tenth (ticket 10).
- **Not measured: waking a sleeping service worker.** Chrome stops an idle service worker after 30 s [S3]. The first Lookup after a pause has to wake it. Measure this in the first build.
- Lifetime rules that matter [S3] (High):
  - the service worker is stopped if a response takes more than 30 s to *start* arriving (ours starts in ~1 s);
  - messages sent over a Port keep it alive (Chrome 114+);
  - extension calls reset its idle timer (Chrome 110+).

**Security for the local address.** Any web page, and any program on the PC, can *try* to reach `127.0.0.1`. The Local Network Access spec names the two attacks to guard against [S11] (High):
- a web page making the browser send a request (cross-site request forgery);
- a web name that suddenly points at `127.0.0.1` (DNS rebinding).

The tray app should:
- listen on `127.0.0.1` only, never on the network;
- accept a request only if its `Origin` header is the extension's own (`chrome-extension://<id>`, one id for Chrome and one for Edge) and its `Host` is exactly `127.0.0.1:<port>`. This blocks both attacks;
- accept only JSON bodies, and send no "allow other sites" (CORS) headers. Then a web page's attempt fails in the browser before it is sent;
- offer only the narrow operations (Explain, More, Another meaning, settings). Never offer "send any prompt to Claude". Chrome's docs ask for the same narrowing [S4];
- check every message that comes from a content script before acting on it, because the page around it isn't trusted [S4].

The extension also needs a **fixed id**, so the `Origin` check doesn't break when the unpacked extension is reloaded. The manifest's `key` field fixes it [S6] (High). Whether Edge gives the same id from the same `key` is not stated (Medium, inference). The tray app can simply allow both ids.

Other programs on the same PC can still call the port. For personal use that is acceptable: such a program could already read the user's files, and the $20 limit caps the cost. For selling, add a per-install secret. This is a **personal-use note**.

**Windows Firewall.** A program that listens only on `127.0.0.1` is expected not to trigger a firewall prompt (Low; no Microsoft statement found). Check it in the first build.

**Native messaging (option B), for comparison** [S1][S2] (High)
- **How it works:** the browser starts a helper program and exchanges JSON messages with it over its standard input and output. Each message carries a 4-byte length in front. `connectNative` keeps one helper running for many messages, so it can stream. On Chrome 105+ it also keeps the service worker awake.
- **Setup:**
  - a manifest file with the helper's full path and the list of allowed extension ids (no wildcards);
  - a registry key per browser. Edge looks under its own key first, then under Chrome's [S2].
- **The real snag:** the browser starts its **own** copy of the helper [S1]. That copy is not the tray app the user already has running. So the helper must either:
  - forward every message to the running tray app through a second local channel (for example a named pipe, Windows' channel between programs on one PC); or
  - run the engine and write the Notebook itself, so two programs write one Notebook.

  Either way, there are more parts than with a local address.
- **One real plus:** the browser can start the helper even when the tray app isn't running. That could be added later just to *start* the tray app (open question 3).

**Hosted address straight from the extension.** It streams the same way. But the Notebook is on the PC, so the extension would need two links (hosted for Explanations, local for saving), or the Notebook would move online early. That is part 3's sync work done in part 1. Not recommended.

### 4.3 Where the Notebook lives, and how the extension and the Notebook window reach it

- **Format:** one SQLite file. SQLite is public domain, so it is fine in a paid app [S23] (High). The .NET library for it, Microsoft.Data.Sqlite, is MIT-licensed [S27] (High). BUILD-GUIDE already names SQLite for the Notebook.
- **Place:** `%LOCALAPPDATA%\RealtimeDictionary\notebook.db` (the user's local app-data folder).
  - Not in Documents, and not in a OneDrive or Dropbox folder. A sync tool that copies the file while it is being written can corrupt the copy [S25].
  - SQLite's write-ahead mode doesn't work on network folders [S24] (High).
- **One owner:** only the tray app opens the file.
  - **The Notebook window** is part of the same program, so it reads the database directly.
  - **Write-ahead mode (WAL)** lets the Notebook window read while the engine writes. There is only one writer at a time, and all users of the file must be on the same PC [S24] (High).
  - **The extension never opens the Notebook.** In part 1 it needs only two things: Explanations (the tray app checks for repeats and saves Lookups on its own) and the settings. Reviewing happens in the tray app's Notebook window.
- **Why not keep the Notebook inside the extension** (the browser's own storage):
  - the tray app's Notebook window couldn't read it;
  - Chrome and Edge would each have their own Notebook;
  - part 2's Lookups from Windows readers couldn't join it.
- **Saving is done by the engine, once, when an answer completes.** Closing the tab halfway then can't leave half a Lookup. Failed Lookups are not saved (ticket 11), but the cost of the failed call is logged (4.6).
- **Suggested default:** if the user closes the panel while an answer is still streaming, the tray app finishes the call and saves the Lookup anyway. The money is already spent, and the user may look again. The spec can change this.
- **Backups.** Copying a live database file can give a broken copy. Use SQLite's backup function or `VACUUM INTO` instead; both make a safe copy while the app runs [S25] (High). If the file is ever copied by hand, the `-wal` file next to it must go with it [S25]. The Excel-friendly full backup from ticket 13 is an export built on this.

### 4.4 Repeats: is "same Expression in the same sentence" enough caching?

**Yes. The Notebook is the cache, and no separate answer cache is needed. The rule needs one practical adjustment.**

- **The adjustment.** The Expression is only known *after* the model answers. Before the call, the app knows only the sentence and the word pointed at. So the check before a call is:
  - the same sentence (after trimming spaces and making quotes and apostrophes uniform);
  - the same Explanation Language;
  - the word pointed at is one of the saved Lookup's **HIGHLIGHT** words.

  Example: pointing at "down" in "She turned it down." after a saved Lookup of "turned … down" is a repeat. Pointing at "She" in the same sentence is not. It may be a different Expression, so it is a new call.
- **On a hit:**
  - the saved answer streams back at once, with no model call;
  - the answer shown is the last one not marked rejected;
  - the repeat count and time go up;
  - a saved **More** is shown free too.
- **No hit:** a normal call.
- **After the call:** if the model returns an Expression that is already saved for that same sentence, the app counts it as a repeat of that Lookup rather than making a duplicate. The new call's cost still goes in the ledger.
- **Never from the cache:**
  - **Another meaning** (it always asks again);
  - deleted Lookups;
  - failed calls.
- **Double triggers:** if the same request is already streaming (for example a double click), the second one joins it instead of making a second call.
- **Anthropic prompt caching stays on**, and it is a different thing. It keeps the long, fixed instructions ready on Anthropic's side:
  - cached instructions cost 0.1× on later calls [S16][S17] (High);
  - the minimum cacheable size for Sonnet 5.5 is 512 tokens [S17];
  - caches are kept per workspace [S17];
  - a 1-hour cache costs 2× normal input to write ($4 instead of $2 per million tokens) [S16]. It suits a reader who looks things up every few minutes ([meaning-engine-options.md](meaning-engine-options.md));
  - keep the effort setting fixed, because changing it can invalidate the cache [S17];
  - "warming" the cache with an empty call can't be combined with streaming [S17]. If warming is ever wanted, it is a separate tiny call when the app starts. It is optional.
- **In part 3**, the hosted backend makes one workspace's prompt cache serve both the PC and the phone.

### 4.5 Sync in part 3 without converting old Lookups

Ticket 13 already settled: device-made ids, created and changed times, the device, a deleted mark, and an empty owner field. To make "no conversion later" hold, part 1 also does this:

- **Ids:** UUIDv7, a random unique id that starts with the time. The standard tells implementations to use it instead of the older time-based kinds. It also keeps database indexes tidy [S28] (High). .NET makes one with `Guid.CreateVersion7()` (.NET 9 and later) [S29] (High). No running numbers (1, 2, 3 …) anywhere that will sync.
- **Counted things are new rows, never edited in place:**
  - one row per **repeat** (time, device);
  - one row per **model call** (the cost ledger, 4.6);
  - one row per **answer** of a Lookup, in order. The rejected mark is the only edit.

  Two devices adding rows can't overwrite each other. "Seen 3 times" and the month's cost are sums, so they merge exactly.
- **Editable things use "latest change wins", with the changed time and device on each:**
  - the Flag and its note;
  - Known;
  - a Reading Source's name;
  - which Reading Source a Lookup belongs to;
  - the deleted mark.
- **Shared things get fixed identities:**
  - **General** has one well-known id, the same on every device. The PC's General and the phone's General are then one record.
  - Other Reading Sources merge by a natural key: the page's address for a web page, and the title plus the reading app for a book.
  - **Known** belongs to the Expression's dictionary form (ticket 13), so it merges by that form.
- **Each answer records its Explanation contract version** (ticket 11), so a later contract never breaks old Lookups.
- **What part 3 adds:**
  - the owner field gets filled once accounts exist;
  - a "change number" from the server, so a device can ask "what changed since my last sync?".

  Adding columns is not converting rows. The first sync uploads every row as it is.
- **Optional tool for later:** SQLite's session extension records changes as "changesets" that can be applied to another database [S26] (High). It needs a declared primary key on every table, and it is off unless the SQLite build includes it [S26]. It isn't needed in part 1. Declaring primary keys keeps the option open.

### 4.6 Cost: where it is counted, and where the $10 notice and $20 stop are enforced

**Counted in the tray app's engine, once per model call.**
- **Where the numbers come from:**
  - in a stream, the last `message_delta` event carries the final token counts. Anthropic says they are "cumulative" [S15] (High);
  - the cache-write tokens are split into 5-minute and 1-hour kinds (`cache_creation.ephemeral_5m_input_tokens`, `ephemeral_1h_input_tokens`) [S17], because they cost different amounts.
- **Prices for Sonnet 5.5, per million tokens** [S16] (High):

  | Input | Cache write, 5 min | Cache write, 1 hour | Cache read | Output |
  |---|---|---|---|---|
  | $2 | $2.50 | $4 | $0.10 | $10 |

  Thinking tokens are billed as output ([meaning-engine-options.md](meaning-engine-options.md)).
- **Price table by model.** The app reads the model name from each response, so old costs stay right after a model change.
- **Fallbacks.** If Anthropic's server-side fallback to another model is ever turned on, the app must add up `usage.iterations`. Each attempt is billed at its own model's price, and the top-level numbers describe only the final attempt [S21] (High).
- **Refusals and errors can still cost money.** For example, a refusal mid-stream bills the input and the output already sent [S21]. So every call is logged, whatever its outcome.

**The cost ledger.** One row per model call:
- time (UTC);
- operation (Explain, More, Another meaning);
- model and effort;
- token counts and cost;
- time to first words and to the end;
- outcome (done, refused, error, cancelled);
- the Lookup's id (empty if no Lookup was saved);
- device.

Deleted Lookups keep their ledger rows (ticket 13: the money was spent). Failed calls keep their rows even though no Lookup is saved.

**The month.** A calendar month in UTC. Anthropic's monthly caps are counted the same way: when the tier's cap is reached, usage pauses "until 00:00 UTC on the first day of the next month" [S18] (High). Whether a workspace's own monthly limit uses the same UTC month is likely but not stated; its error message says when access resumes [S18] (Medium). The difference from the local month is only a few hours at the month's edge.

**Enforced in the tray app, before every call:**
- **At $10:** one notice per month. A tray pop-up appears, and a line shows in the main window.
- **At $20:** no more model calls until the 1st. The panel shows one line. Repeats from the Notebook still work, because they are free.
- **Overshoot** is at most the calls already running when the line is crossed. Each call costs at most a few cents: about 2.5 cents of output at 2,500 output tokens. A normal Lookup is about $0.0026 (ticket 12).

**Safety net on the Anthropic account.**
- Make a **dedicated workspace** for this app, with a **$20 monthly spend limit** and an **email notification at $10** [S19] (High).
- Anthropic warns that a limit on the default workspace might not catch all usage, which is another reason for a dedicated one [S19].
- When the workspace limit is reached, the API answers with an error (HTTP 400) that starts "You have reached your specified workspace API usage limits" and says when access resumes [S18] (High). The tray app should show the same one-line stop when it gets that error.
- The Console's numbers are the bill. The app's number is a close estimate.

**In part 3**, the same ledger and checks move to the hosted backend, which is then the single place that counts for both devices. For selling, the backend adds a limit per user.

---

## 5. Settings and the main window (the "Settings" fog)

This part 1 answer settles where settings live. Their content stays with the Settings fog.

- **Where they live:** in the tray app, edited in its main window. That includes:
  - the Explanation Language;
  - the trigger;
  - the "off on this site" list.
- **How the extension gets them:**
  - it fetches them from the tray app when it starts and when they change;
  - it keeps a copy in the browser's own extension storage, so the trigger and the "off on this site" list work on a fresh page at once.
- **The month's figures:** the main window shows the month's Lookups, rejected and Flagged answers, and cost from the ledger.
- **When the tray app isn't running:**
  - the panel says so in one line, for example "Realtime Dictionary isn't running";
  - the copy of the settings still lets the extension know when *not* to react.

---

## 6. What this changes in other tickets

- **[15 How a lookup starts on the PC](../issues/15-how-a-lookup-starts.md):**
  - the trigger the user picks is a tray-app setting, copied to the extension (section 5). The web prototype itself is unaffected;
  - on web pages the panel lives inside the page, so the extension can catch Esc and clicks itself. The "popup can't receive keys" problem is a Windows-reader problem (part 2);
  - add one case: a trigger while the tray app isn't running (or hasn't started yet after sign-in, since Windows may delay `Run` programs [S33]) shows a one-line message.
- **[08 Windows capture test](../issues/08-windows-capture-test.md):**
  - its throwaway tray app is the same kind of program as the part 1 tray app (C#/.NET, tray icon, a window that doesn't take focus). It stays throwaway, but what it teaches carries straight over;
  - in part 2, Windows capture calls the same engine inside the same program, so the Windows panel gets the same streamed lines;
  - optional, cheap extras for that test: confirm that a single `.exe` starts at sign-in, and that listening on `127.0.0.1` raises no firewall prompt.
- **[13 Notebook model](../issues/13-notebook-model.md)** (technical additions, no change to what the user decided):
  - General has a fixed id;
  - repeats, answers and model calls are added as rows, never edited in place;
  - the ledger keeps the cost of failed calls even though the Lookup isn't saved;
  - the repeat check matches the pointed word against HIGHLIGHT (4.4).
- **[12 Quality bar](../issues/12-quality-bar.md):**
  - "time to first words" runs from the click to the panel, and only the extension sees both ends. So the extension reports that number back to the tray app, which stores it with the Lookup;
  - the account safety net becomes "a dedicated workspace, $20 limit, email at $10".
- **Map "Not yet specified", the Settings fog:** partly answered by section 5.
- **STEP-BY-STEP.md** (for the parent session to weigh):
  - the plan assumed a Node backend in Milestone 1 (`npm run dev` in D3) and installs .NET only in Milestone 2 (E1). With this recommendation the backend *is* the .NET tray app, so E1 moves before D3. D3's "start the backend in a second terminal" becomes "start the tray app";
  - F2 ("put the backend online") stays as the part 3 door.

---

## 7. Top risks

1. **Waking the service worker may eat into the 1.5 s** (not measured).
   - Measure it in the first build.
   - If it is too slow, first keep the Port open while the panel is open [S3].
   - Then try making the request from a small extension page inside the panel (extension pages also skip CORS [S4]). Whether that page counts as "loopback" like the service worker is likely but unchecked (Medium).
2. **Browsers change the local-network rules.**
   - Today Chromium's code treats extensions as loopback [S9], and Edge says it has no plans to restrict extensions [S10].
   - If that changes, fall back to native messaging (option B). The extension already relays through its service worker, so only the transport inside it changes.
3. **The tray app isn't running** (not started yet after sign-in [S33], crashed, or closed by the user).
   - The panel shows one clear line.
   - Optionally, native messaging could start it (open question 3).
4. **The key is on the PC (personal use only).**
   - DPAPI protects against other Windows users, but not against a harmful program running as the same user [S31].
   - The dedicated workspace's $20 limit caps the damage [S19].
   - Selling requires the hosted backend first.
5. **The local port is taken by another program.**
   - Pick an unusual fixed port.
   - The tray app shows a clear message if the port is busy.
   - The port can be changed in settings, and the extension reads it from its stored copy.
6. **The app's cost count drifts from Anthropic's bill** (a price change, a new kind of token).
   - The price table is per model and dated.
   - Compare with the Console once a month.
   - The workspace limit catches any shortfall.
7. **The repeat check hits wrongly or misses** (for example, the same sentence with a typo fixed).
   - Keep the matching strict and simple.
   - A wrong repeat is one click away from **Another meaning**.
8. **Moving the engine online later is a rewrite if the host isn't .NET** (Low impact). The engine is small, and the request and stream format stays the same.

---

## 8. Not verified (left for the first build)

- How long a sleeping service worker takes to wake and send the request, on this PC.
- That a program listening only on `127.0.0.1` raises no Windows Firewall prompt.
- That Edge gives the unpacked extension the same id as Chrome from the same manifest `key`.
- The real time to first words through the tray app (target: about 0.7 s for the model plus a few milliseconds).
- That Edge's own build treats extension requests as loopback exactly as Chromium's code does. Edge's statement [S10] says so in effect, but its code wasn't read.
- Any latency figure for a hosted backend (option C was not tried).

---

## 9. Open questions for the user

1. **Accept the tray app as the "backend" for part 1, holding the API key encrypted on the PC (personal use only)?** The alternative is a hosted backend from day one (option C): more to set up and keep running now, but it obeys the key rule literally.
2. **Set up a dedicated Anthropic workspace for the app**, with a $20 monthly limit and an email at $10? This is a `/wizard` step, with no code.
3. **Optional, later:** if the tray app isn't running, should the extension be able to start it (this needs native messaging's registry entries), or is a one-line message enough?

---

## Sources

**Chrome and Edge (primary)**

- [S1] Chrome for Developers, "Native messaging": host manifest fields (`name`, `path`, `type: stdio`, `allowed_origins`, no wildcards), Windows registry key, `connectNative` keeps one host process per port, `sendNativeMessage` starts one per message, 32-bit length prefix, 1 MB host-to-browser limit, not available in content scripts, `connectNative` keeps the service worker alive from Chrome 105. https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging
- [S2] Microsoft Edge docs, "Native messaging": registry search order (Edge key first, then Chromium and Chrome keys, then HKLM), list extension ids from both stores. https://learn.microsoft.com/en-us/microsoft-edge/extensions/developer-guide/native-messaging
- [S3] Chrome for Developers, "The extension service worker lifecycle": stopped after 30 s idle, if one request takes over 5 min, or if a fetch response takes over 30 s to arrive; extension API calls reset the timer (Chrome 110); Port messages keep it alive (Chrome 114); WebSockets (Chrome 116). https://developer.chrome.com/docs/extensions/develop/concepts/service-workers/lifecycle
- [S4] Chrome for Developers, "Cross-origin network requests": extension pages and service workers with host permissions bypass CORS; "Cross-origin requests are always treated as such in content scripts, even if the extension has host permissions"; limit what message handlers will fetch; treat content scripts as less trustworthy. https://developer.chrome.com/docs/extensions/develop/concepts/network-requests
- [S5] Chrome for Developers, "Message passing": one-time messages and long-lived Ports; messages are JSON-serialized. https://developer.chrome.com/docs/extensions/develop/concepts/messaging
- [S6] Chrome for Developers, manifest `key`: keeps the extension id stable during development. https://developer.chrome.com/docs/extensions/reference/manifest/key
- [S7] Chrome for Developers blog, "New permission prompt for Local Network Access": prompt from Chrome 142; replaces Private Network Access, which was put on hold. https://developer.chrome.com/blog/local-network-access
- [S8] Chrome for Developers, "Local network access" guide: checks only from a less private to a more private address space; Chrome 145 split into local-network and loopback-network permissions. https://developer.chrome.com/docs/modern-web-guidance/guides/security/local-network-access
- [S9] Chromium source, `chrome/browser/chrome_content_browser_client.cc`, `ChromeContentBrowserClient::DetermineAddressSpaceFromURL`: returns `IPAddressSpace::kLoopback` for `extensions::kExtensionScheme`. https://chromium.googlesource.com/chromium/src/+/HEAD/chrome/browser/chrome_content_browser_client.cc
- [S10] Microsoft Edge docs, "Local Network Access" (last updated March 9, 2026): on by default from Edge 143; "We don't currently have plans to apply LNA restrictions to extensions. Currently, extensions that have the necessary host permissions are allowed to make local network requests." https://learn.microsoft.com/en-us/deployedge/ms-edge-local-network-access
- [S11] WICG, "Local Network Access" specification: threat model (requests from public websites to local devices, cross-site request forgery, DNS rebinding). https://wicg.github.io/local-network-access/
- [S12] (user report) rimlock issue #35, on Local Network Access and extensions: says Chrome treats `chrome-extension://` documents and workers as the loopback address space. https://github.com/maxdubmors/rimlock/issues/35

**Web platform (primary)**

- [S13] MDN, "EventSource": GET only, no custom request body or headers. https://developer.mozilla.org/en-US/docs/Web/API/EventSource
- [S14] MDN, "Using readable streams": reading `Response.body` with `getReader()` as data arrives. https://developer.mozilla.org/en-US/docs/Web/API/Streams_API/Using_readable_streams

**Anthropic (primary; read through the `claude-api` skill and the docs it links)**

- [S15] Claude API docs, "Streaming messages": event order (`message_start`, content block events, `message_delta`, `message_stop`, `ping`, `error`); "The token counts shown in the `usage` field of the `message_delta` event are *cumulative*." https://platform.claude.com/docs/en/build-with-claude/streaming
- [S16] Claude API docs, "Pricing": Sonnet 5.5 $2 input, $2.50 5-minute cache write, $4 1-hour cache write, $0.10 cache read, $10 output per million tokens. https://platform.claude.com/docs/en/about-claude/pricing
- [S17] Claude API docs, "Prompt caching": 512-token minimum for Sonnet 5.5; caches isolated per workspace; usage fields `cache_creation_input_tokens`, `cache_read_input_tokens`, `cache_creation.ephemeral_5m_input_tokens` / `ephemeral_1h_input_tokens`; pre-warming with `max_tokens: 0` rejected with `stream: true`; changing effort can invalidate the cache. https://platform.claude.com/docs/en/build-with-claude/prompt-caching
- [S18] Claude API docs, "Rate limits" (spend limits): at the tier's spend cap, usage "pauses until 00:00 UTC on the first day of the next month"; a limit you set returns HTTP 400 `invalid_request_error`, starting "You have reached your specified workspace API usage limits" for a workspace limit, and "states when access resumes". https://platform.claude.com/docs/en/api/rate-limits
- [S19] Claude API docs, "Workspaces": per-workspace spend limits and email notifications; a limit on the default workspace might not catch all usage. https://platform.claude.com/docs/en/manage-claude/workspaces
- [S20] Claude API docs, "Authentication": the CLI sign-in is for "On your own computer, as you work"; a Developer API key for a server or "a tool that asks for a key"; browser requests need `anthropic-dangerous-direct-browser-access: true`, and "Typically, your web front end calls your back end, which holds the credential and calls the Claude API"; App Attest for iOS and macOS apps. https://platform.claude.com/docs/en/manage-claude/authentication
- [S21] Claude API docs, "Refusals and fallback": refusals arrive as `stop_reason: "refusal"`; mid-stream refusals bill input and the output already streamed; "The `usage.iterations` array is the per-attempt record of what you're billed. The top-level `usage` counts describe only the attempt that produced the returned message." https://platform.claude.com/docs/en/build-with-claude/refusals-and-fallback
- [S22] The `claude-api` skill bundled with Claude Code 2.1.336: the C# SDK's streaming (`CreateStreaming`, `Aggregate`) and `shared/anthropic-cli.md` (the `ant auth login` sign-in and its expiry).

**Windows, .NET and SQLite (primary)**

- [S23] SQLite, "SQLite Is Public Domain". https://www.sqlite.org/copyright.html
- [S24] SQLite, "Write-Ahead Logging": readers and the writer at the same time, one writer at a time, all processes on the same host, not on network file systems. https://www.sqlite.org/wal.html
- [S25] SQLite, "How To Corrupt An SQLite Database File": copying a file mid-transaction; keep the `-wal` file; use the backup API or `VACUUM INTO`. https://www.sqlite.org/howtocorrupt.html
- [S26] SQLite, "The Session Extension": changesets and patchsets, needs declared primary keys, off by default. https://www.sqlite.org/sessionintro.html
- [S27] dotnet/efcore licence (MIT), which covers Microsoft.Data.Sqlite. https://github.com/dotnet/efcore/blob/main/LICENSE.txt
- [S28] IETF RFC 9562, "Universally Unique IDentifiers (UUIDs)": UUIDv7 is time-ordered; "Implementations SHOULD utilize UUIDv7 instead of UUIDv1 and UUIDv6"; better database index locality. https://www.rfc-editor.org/rfc/rfc9562.html
- [S29] .NET API, `Guid.CreateVersion7` (.NET 9 and later). https://learn.microsoft.com/en-us/dotnet/api/system.guid.createversion7
- [S30] .NET docs, "Single-file deployment": one self-contained executable; `IncludeNativeLibrariesForSelfExtract` for native libraries. https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview
- [S31] Win32 docs, `CryptProtectData` (DPAPI): typically only a user with the same logon credentials on the same computer can decrypt. https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata
- [S32] Win32 docs, `CredWriteW`: stores a credential in the user's credential set. https://learn.microsoft.com/en-us/windows/win32/api/wincred/nf-wincred-credwritew
- [S33] Win32 docs, "Run and RunOnce Registry Keys": `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` starts a program at sign-in; the system may delay them. https://learn.microsoft.com/en-us/windows/win32/setupapi/run-and-runonce-registry-keys

**Hosting example (primary; only to size option C, hosting is out of scope)**

- [S34] Cloudflare Workers docs, "Secrets": encrypted environment values. https://developers.cloudflare.com/workers/configuration/secrets/
- [S35] Cloudflare Workers docs, "Limits": free plan 100,000 requests a day and 10 ms CPU per request; waiting on the network doesn't count as CPU time. https://developers.cloudflare.com/workers/platform/limits/

**Project files**

- [BUILD-GUIDE.md](../../../BUILD-GUIDE.md) (one Meaning Engine backend, thin clients, SQLite Notebook, C#/.NET for Windows) and [STEP-BY-STEP.md](../../../STEP-BY-STEP.md) (D3 local backend, E1 .NET SDK, F2 backend online).
- Tickets [10](../issues/10-meaning-quality-test.md), [11](../issues/11-explanation-contract.md), [12](../issues/12-quality-bar.md), [13](../issues/13-notebook-model.md), [15](../issues/15-how-a-lookup-starts.md), [08](../issues/08-windows-capture-test.md); [map](../map.md).
