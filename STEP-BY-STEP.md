# Realtime Dictionary: Step-by-Step Runbook

Follow this from top to bottom. Each step tells you **where** to work, **what to type**, **how to answer** the questions Claude will ask, and **how to know you're done**.

- For *why* things are done this way, see [BUILD-GUIDE.md](BUILD-GUIDE.md).
- `Type:` blocks are what you paste into the Claude Code chat panel in VS Code.
- `<...>` means "replace with your own value".
- **Never paste API keys or passwords into the Claude chat.**

---

## Progress checklist

Change `[ ]` to `[x]` as you finish each step.

**Part A: Machine setup**
- [x] A1 Check your tools

**Part B: Project setup** (1 session)
- [x] B1 Start the git repository
- [x] B2 Configure the skills
- [x] B3 Get an Anthropic API key
- [x] B4 Write your input notes

**Part C: Planning with wayfinder** (many short sessions)
- [x] C1 Chart the map
- [x] C2 Resolve tickets one by one (repeat)
- [x] C3 Map finished

**Part D: Milestone 1, browser extension + Meaning Engine + Notebook**
- [x] D1 Write the spec
- [x] D2 Split into tickets
- [x] D3 Install .NET and make the app's own workspace
- [x] D4 Build tickets one by one (repeat)
- [x] D5 Build the quality test (eval): done in planning, as the Test Set (.scratch/v1, tickets 10, 12 and 17)
- [x] D6 Tune quality, speed and cost: done in planning (Sonnet 5.5 at low effort; checks only on request)
- [ ] D7 Use it for a week and fix what bothers you (goes on beside Part E, started 2026-12-07)
- [ ] D8 Retro

**Part E: Milestone 2, the tray app in the Windows reading apps (PDF, EPUB, Kindle, Word)**
- [x] E1 Settle the remaining decisions (2026-12-07: `.scratch/m2-windows/decisions.md`)
- [x] E2 Spec + tickets (2026-12-07: `.scratch/m2-windows/spec.md`, 11 tickets in `.scratch/m2-windows/issues/`)
- [x] E3 Build tickets (finished 2026-12-09: 01, 04 and 02 on 2026-12-07; 03, 05, 12, 06, 07 and 08 on 2026-12-08; 09, 10 and 15 on 2026-12-09. 13 and 11 (PDFs in Chrome and Edge) won't be built: the reader said they aren't needed. 14 (the slow first Lookup) moves to Part G)
- [x] E4 Test in every reader (2026-12-09: done ticket by ticket, in the hand checks of Acrobat, Foxit, the Kindle app, Thorium and Word; the table wasn't filled in separately)
- [x] E5 Install it for daily use (2026-12-09: `tray/install.ps1` puts it in the user's programs folder, outside the source, with Start menu and desktop shortcuts, and Windows starts it at sign-in)
- [x] E6 Retro (2026-12-09: the Windows part took a week, longer than the reader wanted. Next time: give the finish date before starting, and drop what isn't needed early instead of building it to the end)

**Part F: Milestone 3, mobile + sync**
- [ ] F1 Prepare the phone and tools
- [ ] F2 Put the backend online (needed for phone and sync)
- [ ] F3 Settle decisions, spec + tickets
- [ ] F4 Build tickets
- [ ] F5 Test on the phone
- [ ] F6 Retro

**Part G: Milestone 4, polish**
- [ ] G1 Polish loop (waiting: ticket 14, the slow first Lookup after the app starts; ticket 13 if the Kindle app's card bothers the reader)

---

## Part A: Machine setup

### A1: Check your tools

Already on your PC: Git 2.56, Node.js 26, npm, Python 3.12, Chrome, Edge, GitHub CLI.

Missing (installed later, when needed):
- **.NET SDK**: step D3
- **Android Studio**: step F1

**Done when:** nothing to do now. Go to Part B.

---

## Part B: Project setup (one session, about 30 minutes)

### B1: Start the git repository

**Where:** VS Code, folder `c:\Omid\Personal\AIs\Realtime dictionary`, Claude Code panel.

**Type:**
```
Run git init in this folder. Create a .gitignore that ignores .env files, node_modules, and build output for Node, .NET and Android projects. Then make a first commit containing BUILD-GUIDE.md, STEP-BY-STEP.md and .gitignore.
```

If git says it doesn't know who you are, run these in the VS Code terminal (Ctrl+`), then ask Claude to retry the commit:
```
git config --global user.name "<your name>"
git config --global user.email "<your email>"
```

**Done when:** `git log` shows one commit.

### B2: Configure the skills

**Type:**
```
/setup-matt-pocock-skills
```

Claude looks at the folder and then asks questions one section at a time. Answer like this:

| It asks about | Answer | Why |
|---|---|---|
| Issue tracker | `Local markdown` | Tickets become files under `.scratch/`. No GitHub login needed. (If you'd rather use GitHub Issues: run `gh auth login`, create a repo, push, and answer `GitHub`.) |
| Keep the default triage labels? | `yes` | |
| Which file to create, CLAUDE.md or AGENTS.md | `CLAUDE.md` | |
| The drafts it shows you | `Looks good, write them` | |

**Done when:** these files exist: `CLAUDE.md` (with an `## Agent skills` section), `docs/agents/issue-tracker.md`, `docs/agents/domain.md`, `docs/agents/triage-labels.md`.

**Then type:** `Commit this setup.` After that, type `/clear`.

### B3: Get an Anthropic API key

**Where:** web browser, then VS Code. Not in the Claude chat.

1. Sign in to the Anthropic Console (console.anthropic.com).
2. In billing, add a small amount of credit (for example $10–20).
3. Set a **monthly spend limit** so a bug can never run up a bill.
4. Create an API key named `realtime-dictionary-dev` and copy it.
5. In VS Code, create a file named `.env` in the project folder with one line:
   ```
   ANTHROPIC_API_KEY=<paste your key here>
   ```
6. In the VS Code terminal, run `git status`. `.env` must **not** appear in the list. If it does, stop and ask Claude to fix `.gitignore`.

**Done when:** `.env` exists and git ignores it.

### B4: Write your input notes

These notes make the planning interviews much faster. Create a folder `notes/` with two files.

**`notes/my-readers.md`** lists what you actually read with:
```
Windows PDF reader(s): <e.g. Adobe Acrobat Reader, SumatraPDF, Edge>
Windows EPUB reader(s): <e.g. Calibre viewer, Thorium, Kindle for PC>
Browser(s): <Chrome / Edge>
Phone: <model>, <Android or iOS>
Phone reading apps: <e.g. Kindle, Google Play Books, Moon+ Reader, Chrome>
```

**`notes/hard-sentences.md`** collects real sentences from your reading that contained a word or expression you didn't fully understand. Start with **10–20**; you'll grow it to 50 during Part C.
```
## 1
Sentence: She finally came around to the idea after a week of arguing.
I would tap: came
Expression (if you know it): come around (to something)
Where I read it: <book / site title>

## 2
...
```
Include different kinds: idioms, phrasal verbs, words with several meanings, slang, sarcasm, cultural references.

**Done when:** both files exist. Type `Commit the notes folder.`, then `/clear`.

---

## Part C: Planning with wayfinder

Wayfinder builds a **map** of open decisions (`.scratch/<name>/map.md`), with one ticket file per decision (`.scratch/<name>/issues/NN-....md`). It resolves **one ticket per session**.

### C1: Chart the map (one session)

**Type** (one message):
```
/mattpocock-skills:wayfinder I want to build "Realtime Dictionary". While I read web pages, PDFs and EPUBs on Windows and on my phone, I select or double-click a word and a small popup shows its meaning in context, in English or Persian (my choice), without leaving the reader. It detects idioms, phrasal verbs and other multi-word expressions, not only single words. Examples are optional: the popup ends with an "Examples" link, and clicking it expands the popup with examples of the same meaning. Every lookup is saved automatically under the title of the book, website or article, and I can review them later. Persian explanations must give me the same understanding a native English speaker has.

Background: BUILD-GUIDE.md (overview and suggested milestones), notes/my-readers.md, notes/hard-sentences.md.

Suggested destination: a v1 spec ready for /to-spec, covering which platforms come first, how capture works on each, the Meaning Engine's explanation contract and quality bar, and the Notebook model.
```

**What happens and how to answer:**
1. **Destination questions.** Claude asks numbered questions (Q1, Q2, …), each with a recommended answer (➡️). Reply in one message, for example:
   `Q1 yes. Q2 no: Android only, I have a Samsung. Q3 yes.`
   "yes" accepts the recommendation.
2. **Wider rounds.** More questions across the whole project. Answer the same way. If you don't know an answer, say `I don't know, recommend one` or `make it a ticket`.
3. **Map creation.** Claude writes `map.md` and the ticket files.
4. **Research.** Claude starts background agents for the research tickets. Wait until it reports they've finished. This can take a while; you don't need to type anything.

If a question confuses you, type `/wait-what`.

**Done when:** `.scratch/<name>/map.md` exists, the `issues/` folder has tickets, and the research tickets show `Status: resolved`.

**Then:** open `map.md` and read it (five minutes). Type `/clear`.

### C2: Resolve tickets, one per session (repeat until none are left)

**Type** (every time):
```
/mattpocock-skills:wayfinder .scratch/v1/map.md
```
Claude picks the next ticket it can work on, tells you its title, and handles it according to its type:

| Ticket type | What you do |
|---|---|
| **Grilling** | Answer the question rounds until Claude says you've reached a shared understanding, then confirm. Claude records the answer, updates `GLOSSARY.md` and possibly writes an ADR in `docs/adr/`. |
| **Prototype** | Claude builds a throwaway program and gives you **one command** to run (or a file to double-click). Try it, then reply with your verdict, for example `Variant B, but larger font and the Examples link on its own line`. |
| **Task** | Claude gives you a checklist of things only you can do. Do them, even if it takes days. When you're done, start a new session with `/mattpocock-skills:wayfinder .scratch/v1/map.md <ticket file>` and type what you did and what you found. |
| **Research** | Usually already resolved in C1. If not, Claude runs it in the background. |

After each ticket is resolved, type `/clear` and start the next.

**Tickets you will likely meet, and how to handle them:**

**① Scope of v1 (grilling).** Have these answers ready: Android, iOS or both; personal use only or public later; monthly API budget. Suggested answers: Windows first (browser extension, then the Windows helper), then your phone; personal use.

**② Popup design (prototype).** Check each variant against this list:
- [ ] Readable at a glance, without moving your eyes far from the text
- [ ] Only Persian text is right-to-left and right-aligned. English text (the word itself, English sentences and examples) stays left-to-right and left-aligned, even inside a Persian explanation.
- [ ] The meaning comes first, and the **Examples** link sits at the end of the meaning
- [ ] Clicking Examples expands the same popup and doesn't open a new one
- [ ] Closes with Esc or a click outside

**③ Windows capture test (prototype or task).** Claude builds a small test app. Try it in each reader from `notes/my-readers.md` and fill in this table (Claude will ask for it):

| Reader | Selected word captured? | Whole sentence captured? | Title correct? | Reader kept focus (scrolling still works)? |
|---|---|---|---|---|
| <reader 1> | | | | |
| <reader 2> | | | | |

This test may live in its own folder. If Claude asks to move there, it will use `/handoff`. Follow what it says.

**④ Meaning quality test (prototype).** Claude runs your hard sentences through the model in English and Persian modes. Rate each answer: **3** = what a native speaker understands, **2** = close but loses nuance, **1** = wrong. Tell Claude your ratings and what was missing.

**⑤ Bilingual reviewer (task).** In that ticket's session, type `/to-questionnaire`. Answer its two questions:
- *Who is it going to?* `A bilingual friend, native Persian, fluent English (describe their background).`
- *What do you need back?* `For each sentence in notes/hard-sentences.md: what the expression means here, the best natural Persian equivalent, and any nuance the Persian loses.`

Claude writes `to-questionnaire-<name>.md`. Email it to your reviewer. When it comes back, save it as `notes/reviewer-answers.md` and tell wayfinder the task is done. **Keep working on other tickets while you wait.**

**⑥ Explanation contract (grilling).** Decides exactly what the popup shows when it opens, and what Examples adds. **⑦ Notebook model (grilling).** Decides what a Reading Source is, what each saved lookup contains, how you review and export. For both: answer the rounds. These are the most important product decisions, so take your time.

### C3: Map finished

**Signs:** wayfinder reports no open tickets, and `map.md`'s **Decisions so far** covers the whole destination.

**Don't `/clear` yet.** Go straight to D1 in the same session.

---

## Part D: Milestone 1: browser extension + Meaning Engine + Notebook

### D1: Write the spec

**Type** (in the same session as C3):
```
/to-spec Milestone 1 only: the tray app (the backend near the clock that holds the Meaning Engine, the Notebook and the main window) and the browser extension for Chrome and Edge. Use the decisions in .scratch/<name>/map.md and its resolved tickets. Lookups in the Windows readers (PDF, EPUB, Kindle) and mobile are out of scope for this spec.
```

Claude first proposes **test seams** (the places where automated tests check behaviour). Accept them if they look like this:
- Meaning Engine: *sentence + selected word + language → Explanation*, and *the chosen meaning → Examples*
- Notebook: *save a lookup → list lookups by Reading Source*

Reply `yes`. Claude writes `.scratch/m1-web/spec.md`.

**Then:** read the spec (about 10 minutes), mainly the **User Stories** list. Anything missing or wrong? Say so in chat and Claude edits it.

**Done when:** you agree with the spec.

### D2: Split into tickets

**Type** (same session):
```
/to-tickets
```
Claude shows a numbered list of tickets. Check:
- [ ] Ticket 01 works **end to end** and is small, for example "Double-click a word on a web page and see its meaning in English".
- [ ] Each ticket is a feature you could try, not a technical layer such as "database".
- [ ] "Blocked by" makes sense.

Ask for changes if needed, then say `Approved, publish them`.

**Done when:** `.scratch/m1-web/issues/01-....md`, `02-....md` … exist. Type `/clear`.

### D3: Install .NET and make the app's own workspace

The tray app (the icon near the clock) is the part 1 backend: it holds the Meaning Engine, the API key and the Notebook (decided in `.scratch/v1/issues/19-part-1-setup-decisions.md`). It is written in .NET, so .NET is installed before the first build.

**1. Install the .NET SDK.** Done on 2026-12-05: SDK 10.0.404.

This PC has no administrator rights, so `winget install Microsoft.DotNet.SDK.10` is refused. The SDK was installed for this user only, with Microsoft's `dotnet-install.ps1` script, into `%LOCALAPPDATA%\Microsoft\dotnet`. `.vscode/settings.json` makes VS Code terminals in this folder use it. Open a new terminal and check `dotnet --list-sdks` shows a 10.x version.

**2. Make the app's own Anthropic workspace.** Done on 2026-12-05 with a one-time `/wizard` script.

- The workspace is called **Realtime Dictionary**, in the Claude Console (`platform.claude.com`). Its $20 monthly limit and $10 email are on the Console's **Spend limits** page, under **Workspace limits**.
- Its key is called `realtime-dictionary-app`. It is saved on this PC in `.env` as `APP_ANTHROPIC_API_KEY` (git ignores that file). A free test call confirmed that the key works and sits in a different workspace from the older `ANTHROPIC_API_KEY`, which the prototypes use.
- When the tray app first asks for the key (ticket 01), ask Claude to copy `APP_ANTHROPIC_API_KEY` to the clipboard, then paste it into the app. Never paste the key into the chat.

**Done when:** `dotnet --list-sdks` shows 10.x, and the workspace has its $20 limit, its $10 email and its own key. Type `/clear`.

### D4: Build tickets, one per session (repeat)

**Type:**
```
/implement .scratch/m1-web/issues/01-<name>.md
```
1. The first time, Claude asks you to confirm the test seams. Reply `yes`.
2. Claude writes the tests and code, runs a code review on its own work, and commits.
3. **You try it.** Claude tells you how. For the browser extension it is usually:
   - In the VS Code terminal: `npm install` then `npm run build` (the exact commands come from Claude).
   - Start the tray app in a second terminal (Claude gives the command, often `dotnet run --project <folder>`). Its icon appears near the clock.
   - In Chrome, open `chrome://extensions` (in Edge, `edge://extensions`), turn on **Developer mode**, click **Load unpacked**, and choose the build folder Claude names.
   - Open a real article and try the ticket's feature.
4. Open the ticket file and check every acceptance criterion against what you saw. If something is wrong, say so **in the same session** so Claude fixes it with full context.

**Done when:** all criteria work. Type `/clear`, then do the next ticket: the lowest number whose "Blocked by" tickets are all done.

> Once you trust the flow, you can build all the remaining tickets in one go with `/implement-spec .scratch/m1-web/spec.md`.

### D5: Build the quality test (eval)

**When:** as soon as a ticket makes the Meaning Engine answer real lookups (usually ticket 01 or 02).

**Type** (fresh session):
```
/claude-api build-eval Build an eval for the Meaning Engine. Inputs: the sentences in notes/hard-sentences.md, with notes/reviewer-answers.md as reference answers. Test both English and Persian explanation modes, and the Examples request.
```
Claude asks you to approve three things: the test inputs, how answers are graded, and the cost of one run. Read each one and approve.

**Done when:** there is one command that runs the eval and prints a score. Write down the first score (the **baseline**). Type `/clear`.

### D6: Tune quality, speed and cost

Run each in its own session, with `/clear` between them:
```
/claude-api hillclimb Improve the Meaning Engine prompt against the eval. Persian explanations matter most.
```
When it asks for a budget and stopping point, give a money limit (for example `$5`) and `stop when the score stops improving`.
```
/claude-api latency-optimize The meaning should start appearing in the popup as fast as possible.
```
```
/claude-api cost-optimize
```
Each one tells you its plan and asks before spending money. A cheaper model is only adopted if the eval shows the quality holds.

**Done when:** the eval score is where you want it and the popup feels fast.

### D7: Use it for a week and fix what bothers you

Read normally with the extension on. Keep `notes/m1-feedback.md` with one line per problem.

- **Something broken** (for example "on Wikipedia the popup appears off-screen"): new session, type
  `/diagnosing-bugs <what you did, what you expected, what happened, which site>`
- **Small change** (for example "make the font bigger"): new session, just ask for it.
- **Bigger new idea**: `/grill-with-docs <idea>`, then `/to-spec`, then `/to-tickets` in the same session.

### D8: Retro

In the last session of the milestone, before `/clear`:
```
/retro
```
Accept the improvements you agree with. Then type `Commit everything.` and `/clear`.

**Milestone 1 is done.**

---

## Part E: Milestone 2: the tray app in the Windows reading apps (PDF, EPUB, Kindle, Word)

### E1: Settle the remaining decisions

**Type:**
```
/grill-with-docs Milestone 2: the tray app from Milestone 1 gives the same panel in my PDF and EPUB readers and the Kindle app. Start from the Windows capture test results in .scratch/<name>/ and the Milestone 1 code. Only ask about what is still undecided.
```
Answer the rounds until Claude confirms shared understanding.

Already decided on 2026-12-05 (details in `.scratch/m1-web/issues/19-translate-selected-text.md`, Comments), so the session should start from these:
- **Word and the other Office programs** (PowerPoint, Excel, Outlook) are supported too. They were not in the Windows capture test and need the same hands-on test.
- **Translation of selected text** works in every supported program, the Kindle app included. The reader selects text the usual way and sends it; the app takes it as a copy would. A box drawn over the text is only the fallback where copying is blocked.

**Settled on 2026-12-07** in this step, written down in `.scratch/m2-windows/decisions.md`: the dictionary works only in reading apps (five tried by hand: Acrobat, Foxit, the Kindle app, Thorium, Word; other known PDF and ebook readers on a ready list, untried; the reader can turn one off or add one; PowerPoint, Excel and Outlook only if the reader adds them); Translation is Ctrl+click on the selection, as on web pages; in Word, Ctrl+click on a link looks the word up; text that can't be copied gets a line in the panel telling the reader to hold Ctrl and drag a box around it; PDFs inside Chrome and Edge are the milestone's last ticket.

### E2: Spec + tickets (same session)

```
/mattpocock-skills:to-spec Milestone 2 only: Lookups and Translations in the Windows reading apps, added to the tray app. Start from .scratch/m2-windows/decisions.md and what it links to. It reuses the Meaning Engine and Notebook from Milestone 1.
```
Review the spec, then:
```
/to-tickets
```
Approve the tickets, then `/clear`.

### E3: Build tickets

Same loop as D4: `/implement <ticket file>`, try it, check criteria, `/clear`.

To try the app, Claude gives you a command, usually `dotnet run --project <folder>`. A tray icon appears near the clock.

### E4: Test in every reader

When all tickets are done, fill in this table for every reader you use:

| Reading app | Ctrl+click shows the panel | Correct word/expression | Sentence used (meaning fits context) | Reader kept focus | Saved under correct title | "Example and more" works | Translation of a selection | "Draw a box" line and the box |
|---|---|---|---|---|---|---|---|---|
| Acrobat | | | | | | | | |
| Foxit | | | | | | | | |
| Kindle app | | | | | | | | |
| Thorium | | | | | | | | |
| Word | | | | | | | | |
| A PDF in Chrome or Edge | | | | | | | | |

For every failing cell: new session, `/diagnosing-bugs <reader name>: <what failed>`.

### E5: Install it for daily use

**Type:**
```
Make sure the tray app starts automatically when I sign in, and give me an installer or a published folder I can keep outside the source code.
```
Follow Claude's instructions. Windows may warn about an unknown publisher. That's expected for an unsigned personal app: click **More info → Run anyway**.

### E6: Retro

Same as D8: `/retro`, then `Commit everything.` and `/clear`.

---

## Part F: Milestone 3: mobile + sync

### F1: Prepare the phone and tools

**If Android:**
1. VS Code terminal: `winget install Google.AndroidStudio`
2. Open Android Studio once and let it finish downloading the Android SDK (accept the defaults).
3. On the phone: **Settings → About phone → Software information → tap "Build number" 7 times** (the path differs slightly between brands). Then go to **Settings → Developer options → turn on USB debugging**.
4. Connect the phone with a USB cable and tap **Allow** on the phone's prompt.

**If iOS:**
1. You need a **Mac with Xcode** (from the Mac App Store) and an Apple ID. With a free Apple ID, apps you install expire after 7 days. The paid Apple Developer Program ($99/year) removes that limit.
2. Push this repo somewhere the Mac can reach (GitHub is easiest: `gh auth login`, then ask Claude to create a private repo and push).
3. In your Windows Claude session, type `/handoff Building the iOS app for Milestone 3 on a Mac`. Copy the file it writes to the Mac, clone the repo there, open Claude Code, and start with: `Read <handoff file> and continue from it.`

### F2: Put the backend online (needed for the phone and for sync)

So far the backend has run on your PC. The phone needs it on the internet.

**Type:**
```
/wizard Deploy the Meaning Engine backend to the hosting service we chose, store the Anthropic API key there as a secret, and give the apps the backend address.
```
If no hosting service was chosen yet, Claude asks first. Then it writes a script that walks you through each website step by step. Run it as it tells you.

**Done when:** a browser can reach the backend's health-check address, and the browser extension still works when pointed at the online backend.

### F3: Settle decisions, spec + tickets (one session)

```
/grill-with-docs Milestone 3: the <Android / iOS> app and syncing the Notebook between PC and phone. Use the mobile research and decisions in .scratch/<name>/map.md.
```
Then in the same session: `/to-spec Milestone 3 only: ...`, then `/to-tickets`. Approve, then `/clear`.

### F4: Build tickets

Same loop as D4. Claude tells you how to install the app on your phone (Android: usually a run command with the phone connected by USB).

### F5: Test on the phone

For each reading app on your phone:
- [ ] Select a word → **Define** (or your app's name) appears in the selection menu. It may be under **⋮** or "More". On iOS it is under **Share**.
- [ ] The popup appears over the reader, and the reader stays where you were
- [ ] The meaning fits the sentence; Examples expands the popup
- [ ] The lookup is saved under the right book, or under **General** if the app doesn't send the title (Kindle, ReadEra).
- [ ] The same lookup appears in the Notebook on your PC after sync

Failures go to `/diagnosing-bugs`.

### F6: Retro

`/retro`, then `Commit everything.` and `/clear`.

---

## Part G: Milestone 4: polish

### G1: Polish loop

Pick what daily use showed you need. Typical items: an offline dictionary for when there's no internet, export to Anki/CSV, a review screen.

Already chosen as a later development opportunity (2026-12-07): **more Explanation Languages.** English text explained in about ten languages: Persian, English, Arabic, French, German, Spanish, Brazilian Portuguese, Norwegian, Swedish and Chinese. The text read stays English (reading other languages was considered and dropped). The work is the model's instructions per language, the Translation into the chosen language, and the app's own wording (or a separate setting for the app's language). Only Persian's quality has been checked.

For each item:
```
/grill-with-docs <the feature>
```
then `/to-spec`, then `/to-tickets` (same session), `/clear`, then `/implement` each ticket, then `/retro`.

---

## Quick reference

| Situation | Do this |
|---|---|
| Starting a work session | Open VS Code in the project folder, open Claude Code, look at the progress checklist at the top of this file |
| Claude's message didn't make sense | `/wait-what` |
| Claude says the conversation is getting long | Finish the current step, then `/compact <what comes next>` |
| Something is broken | New session: `/diagnosing-bugs <what happened>` |
| Want to understand a technology yourself | `/teach <topic>`, in a separate folder such as `c:\Omid\Personal\AIs\learning` |
| Finished a step | `Commit this.` (`/implement` commits by itself) |
| Need to type a key or password | Put it in `.env` yourself, or let `/wizard` ask for it. Never paste it in chat. |
| Lost track of where you are | `Read STEP-BY-STEP.md and the files in .scratch/ and tell me which step I'm on.` |
