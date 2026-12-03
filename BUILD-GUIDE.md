# Realtime Dictionary: Build Guide

The overview: what is built, why, and which skills are involved. **For the exact actions to follow, use [STEP-BY-STEP.md](STEP-BY-STEP.md).** Steps marked **(you type)** are slash commands only you can start. Claude can't launch them on its own.

---

## 1. The shape of the problem

The app does three separate jobs. Each one has a different main risk:

| Part | What it does | Main risk |
|---|---|---|
| **Capture** | Gets the word you pointed at, the sentence around it, and the title of what you're reading out of *someone else's* app, then shows a popup without taking focus away from that app. | **Feasibility.** Every platform and reader app behaves differently. |
| **Meaning Engine** | Finds the whole expression around the word (idiom, phrasal verb, collocation), picks the sense that fits this sentence, and explains it in English or Persian. Examples are optional: the Card ends with an **Examples** link, and clicking it expands the Card with examples of that same sense. | **Quality.** Getting native-speaker-level understanding in Persian is the hardest part. |
| **Notebook** | Saves every lookup under its Reading Source (book, site, article) and lets you review and export it. | Low risk, but it needs a clean data model. |

**The key architecture decision:** build the Meaning Engine **once**, as a small backend service, and keep every client thin. The browser extension, Windows app, and phone app then only capture text and display results. All of them share one prompt, one quality test suite, and one cache, and the API key never ships inside an app.

```
 Browser extension ──┐
 Windows helper app ─┼──►  Meaning Engine (your small backend)  ──►  Claude API
 Android / iOS app ──┘            └── cache of past explanations
        │
        └──►  Notebook (local database, grouped by Reading Source)  ⇄  optional sync
```

### What capture looks like on each platform

Treat this table as a starting hypothesis. The research step (Phase 1) confirms or corrects it.

| Where you read | How capture can work | How the title is found | Friction |
|---|---|---|---|
| **Web pages** (Chrome / Edge) | Browser extension: double-click a word, or select it and press a shortcut. The popup appears inside the page. | Page title and URL, exactly | Lowest |
| **PDF / EPUB in Windows readers** (Acrobat, SumatraPDF, Kindle for PC, Calibre, Thorium, the browser's PDF viewer) | Small tray app with a global hotkey. It reads the selection through UI Automation, falls back to a simulated Ctrl+C (then restores your clipboard), and as a last resort runs Windows' built-in OCR on the area around the cursor. The popup is an always-on-top window that doesn't take focus. | Window title of the reader app, cleaned up (for example, " - Adobe Acrobat" removed) | Medium, and varies by reader |
| **Android**, any app | A "Process Text" entry (for example, "Define") in the text-selection menu opens a floating card over the reader. Many Android e-readers also support external dictionary apps through intents. | Android doesn't pass the title along. Use an **Active Source** that you pick once per reading session. | Low |
| **iOS** (Apple Books, Kindle, Safari) | Third-party apps can't add items to other apps' selection menus. Use a Safari web extension for web pages and a Share/Action extension elsewhere ("Share → Define"). | Safari gives the page title. Apple Books may attach "Excerpt From <title>" to shared text (needs checking). | Higher, because of extra taps |

Two facts that affect the plan:
- **iOS builds need a Mac with Xcode**, or a cloud macOS build service. You're on Windows, so decide early whether iOS is in v1.
- **Context matters as much as the word.** Spotting idioms and choosing the right sense needs the *sentence*, not just the selected word. Every capture method has to deliver the surrounding text. OCR around the cursor is the fallback that always provides it.

---

## 2. Skills you'll need

### A. Claude Code skills, in the order you'll use them

| Skill | What it does | Where it fits in this project |
|---|---|---|
| `/setup-matt-pocock-skills` **(you type)** | One-time setup: chooses where issues live (GitHub or local markdown files) and where the glossary and decision records (ADRs) go. | Phase 0. The other skills read this configuration. |
| `/wayfinder` **(you type)** | For large, unclear efforts. It builds a **map** of decision tickets on your issue tracker and resolves them one per session until the path is clear. It produces decisions, not code. | Phase 1. This project is a textbook case: greenfield, several platforms, real unknowns. |
| `/grilling` + `/domain-modeling` | A structured interview: every round lists the open questions, each with a recommended answer. Domain modeling records the terms you agree on in `GLOSSARY.md` and hard-to-reverse choices as ADRs. | Inside every wayfinder "grilling" ticket. Use `/grill-with-docs` **(you type)** when you want the interview on its own. |
| `/research` | A background agent reads primary sources (official docs, specs) and writes a cited markdown file. | Wayfinder "research" tickets: reader compatibility, mobile hooks, prior art. |
| `/prototype` | Throwaway code that answers one design question: either "what should this look like" (several UI variants) or "does this logic feel right". | The popup card's design. Kept on a `prototype/...` branch, out of `main`. |
| `/to-questionnaire` **(you type)** | Turns a question you can't answer alone into a document for someone else to fill in. | Getting a **bilingual native speaker** to write or check reference Persian explanations. |
| `/claude-api build-eval` **(you type)** | Builds a runnable evaluation set for a Claude-powered feature. | Turns "native-speaker-equivalent Persian" into a measurable test. |
| `/claude-api hillclimb` **(you type)** | Improves prompts step by step against that evaluation set. | Tuning the Meaning Engine. Also `latency-optimize` and `cost-optimize`. |
| `/to-spec` **(you type)** | Turns the conversation (or a finished wayfinder map) into a spec on the issue tracker. | Phase 2, once per milestone. |
| `/to-tickets` **(you type)** | Splits the spec into **tracer-bullet** tickets (thin end-to-end slices) with blocking edges. | Phase 2. |
| `/implement` **(you type)** | Builds one ticket. Runs `/tdd` and `/code-review`, then commits. | Phase 3: one ticket per session, with `/clear` in between. |
| `/implement-spec` **(you type)** | Builds the whole spec in one run, with parallel subagents merging into one integration branch. | Phase 3 alternative, once you trust the flow. |
| `/tdd` | Red-green test-first loop at **seams** (test boundaries) agreed in advance. | Used inside `/implement`. |
| `/code-review` | Reviews a diff on two axes: coding standards, and whether it matches the spec. | Used inside `/implement`, or on its own. |
| `/pr` | Shapes pull-request descriptions. | Only if you push to GitHub. |
| `/wizard` | Writes an interactive script for steps only a human can do: API keys, signing keys, store accounts. | Phase 4 (shipping), and whenever you hit a credentials wall. |
| `/handoff` **(you type)** | Writes a portable summary file so a session can continue somewhere else. | Moving to a Mac for iOS builds, or into a prototype folder. |
| `/diagnosing-bugs` | A strict debugging loop: first build a command that reproduces the bug, then fix it. | For example, when capture fails in one particular reader. |
| `/retro` **(you type)** | Looks back at a session and improves the environment: checks, standards, pointers. | After each milestone, before `/clear`. |
| `/teach` **(you type)** | Multi-session lessons in a workspace folder. | If you want to learn an area yourself, such as Android or C#. |
| `/wait-what` **(you type)** | Asks Claude to re-explain its last message in plain English. | Any time something doesn't land. |

### B. Technical areas the build touches

You don't need to master all of these, since Claude writes the code. They are the areas the research and grilling will cover, and where `/teach` helps if you want to understand them yourself.

1. **Browser extensions** (Manifest V3, TypeScript): content scripts, reading the selection and its sentence, injecting the popup, keyboard shortcuts. Note: extensions can't inject into Chrome's or Edge's built-in PDF viewer.
2. **Windows desktop** (C#/.NET with WinUI 3 or WPF is the pragmatic choice): global hotkeys, UI Automation, clipboard handling, Windows OCR, popup windows that don't take focus, tray app, installer.
3. **Android** (Kotlin): Process Text intents, dialog-style activities that float over another app, external-dictionary intents used by e-reader apps.
4. **iOS** (Swift): Action/Share extensions, Safari web extensions, App Groups for sharing data between the extension and the app.
5. **LLM engineering**: prompt design for spotting expressions and explaining them, structured output, streaming, prompt caching, evaluation sets.
6. **Persian text on screen**: a good Persian font such as Vazirmatn, and correct handling of mixed Persian/English text. **Rule: right-to-left applies only to Persian.** Every English sentence, word or example stays left-to-right and left-aligned, even inside a Persian explanation. The Persian setting must never flip English text.
7. **Data**: SQLite schema for the Notebook, export to CSV or Anki, optional sync.
8. **A small backend** that holds the API key, enforces rate limits, and caches results.
9. **Distribution**: loading the extension unpacked or publishing it to a store, Android APK signing, Apple developer account, Windows code signing.

---

## 3. The route, step by step

### Phase 0: Set up the workspace

**Step 0.1: Make this folder a git repository.**
Run `git init`. If you want GitHub Issues as your tracker, create a GitHub repo and push to it.

**Step 0.2: `/setup-matt-pocock-skills`**
- Tracker: **GitHub** if the repo is on GitHub. **Local markdown** (`.scratch/` folder) is fine for a solo project.
- Domain docs: single context (one `GLOSSARY.md` plus `docs/adr/`).
- When asked, choose `CLAUDE.md` as the agent instructions file.

---

### Phase 1: Chart the way (`/wayfinder`)

**Step 1.1: `/wayfinder` with your idea (charting session).**
Paste in your original description. In this one session, wayfinder:
1. **Names the destination.** Suggested: *"A v1 spec ready for `/to-spec`: which platforms come first, how capture works on each, how the Meaning Engine reaches native-quality explanations, and how the Notebook is organised."*
2. Asks a broad round of questions to find the open decisions.
3. Creates the **map** and the tickets it can already state, linked by blocking edges.
4. Starts **research tickets in parallel** as background agents.

Charting doesn't resolve anything else. It stops there.

**Step 1.2: Work the map, one ticket per session.**
Run `/wayfinder <map>`. It takes the next ticket you can act on, resolves it with you, records the answer, and opens new tickets as things become clear. **Run `/clear` between tickets.** The map holds the state, so nothing is lost.

Tickets you should expect on the map (wayfinder will word them its own way):

| Type | Ticket | Why it matters |
|---|---|---|
| Grilling | **Scope v1.** Android, iOS, or both? Personal use or a public product someday? Monthly budget for API calls? | Decides the shape of everything else. Recommendation: start with Windows and whichever phone you own. Android is much easier for this feature. |
| Research | **Windows reader compatibility.** For each reader you actually use, does it expose selected text and its sentence through UI Automation, or does it need clipboard or OCR? | The riskiest unknown. It decides whether the Windows app is easy or hard. |
| Research | **Mobile hooks.** Which reader apps show Process Text or support external-dictionary intents on Android? What do iOS Action/Share extensions and Safari extensions receive (text, title, URL)? | Decides the mobile approach. |
| Research | **Prior art.** GoldenDict's scan popup, Lingoes, ABBYY Lingvo, Readlang, Language Reactor, Kindle Vocabulary Builder, Google's tap-to-translate. | Copy what works and avoid known dead ends. |
| Research | **Meaning Engine options.** Model choice, latency, cost; open dictionary data (Wiktionary/kaikki, WordNet, idiom lists) for an offline fallback. | Grounds the quality and cost decisions. |
| Task | **Collect 50 real sentences.** Sentences from your own reading with words or expressions that confused you, including idioms, phrasal verbs, sarcasm, and cultural references. | Becomes the golden set for testing quality. |
| Task | **Find a bilingual reviewer**, then run `/to-questionnaire` to get reference Persian explanations for those sentences. | This is how "the same understanding as a native speaker" becomes checkable. |
| Prototype | **The popup card.** `/prototype` (UI branch): several card designs (English or Persian; only Persian text right-to-left, English always left-aligned) to compare side by side. Each one shows the meaning first and ends with an **Examples** link that expands the card. | "What should it look like" is easier to judge on screen than on paper. |
| Prototype | **Capture spike on Windows.** A throwaway tray app: hotkey → popup near the cursor without taking focus, tried in your top three readers. | Proves the "never interrupt my reading" promise before you commit. Keep it in its own folder; use `/handoff` to move between it and the main session. |
| Grilling | **The Explanation contract.** Exactly which fields the card shows when it opens, in which language, and how a Persian explanation handles idioms (a natural Persian equivalent if one exists, plus the nuance it loses). Also what the Examples expansion adds (how many examples, and whether each one gets a Persian translation), and whether examples are fetched only when you click or prefetched in the background so the card expands instantly. | The core product decision. |
| Grilling | **The Notebook model.** What a Reading Source is (book? chapter? site? article?), duplicate handling, what each lookup stores (the sentence and position, and any examples you opened), review screen, export, sync. | Hard to change once data exists. Record it as an ADR. |

Terms worth fixing early in `GLOSSARY.md` (domain modeling does this as you go): **Lookup**, **Expression** (word / phrasal verb / idiom / collocation), **Sense**, **Explanation**, **Explanation Language**, **Reading Source**, **Active Source**, **Notebook**, **Card**.

**Step 1.3: The map is clear.** When no tickets are left, wayfinder hands off. Don't jump straight to building. Go to Phase 2.

---

### Phase 2: Spec and tickets, one milestone at a time

Split the build into milestones so that each spec fits one session. Suggested order:

| Milestone | Tracer bullet: the first thing that works end to end | Why this order |
|---|---|---|
| **M1: Meaning Engine + browser extension + Notebook** | Double-click a word on a web page → card with an explanation in your chosen language → saved under the page title → visible in the Notebook. | Quickest way to start using it while reading. Full sentence context and exact titles. Tests explanation quality early. |
| **M2: Windows helper for PDF/EPUB readers** | Select text in your main PDF reader, press the hotkey → same card → saved under the book title. | Reuses the engine and Notebook. Only capture is new. |
| **M3: Mobile** (Android and/or iOS) + sync | Select text in a phone reader → Define → card → appears in the Notebook on both devices. | Needs the sync decision from Phase 1. |
| **M4: Polish** | Offline fallback dictionary, export to Anki/CSV, review mode. | Only after daily use shows what's missing. |

For each milestone:

**Step 2.1: `/to-spec`.** Run it in the same session as the last related grilling (or straight after wayfinder for M1), so it builds on the reasoning directly rather than on a summary. It proposes **test seams**. Good seams for this project:
- **Meaning Engine interface:** two operations. (sentence, selection, language) → Explanation, and (the Sense that lookup chose) → Examples. The second takes its Sense from the first, so the examples always illustrate the meaning on screen rather than another sense of the word. Tested with recorded responses for speed, plus the eval set for quality.
- **Notebook interface:** record a Lookup → list Lookups by Reading Source.
- **Capture:** hard to unit-test. Use a short manual checklist per reader instead.

**Step 2.2: `/to-tickets`.** Check the granularity and blocking edges before it publishes. Don't run `/triage` on these tickets: they're already ready for an agent.

Keep wayfinder's end → `/to-spec` → `/to-tickets` in **one context window**. If the session gets long (past about 150k tokens), run `/compact` at a phase boundary rather than pushing on.

---

### Phase 3: Build

**Step 3.1: Build the eval set as soon as the Meaning Engine answers its first real lookup (M1 only).** Run `/claude-api build-eval` with your 50 sentences and the reviewer's reference answers. This is the Meaning Engine's test suite. Without it, "is the Persian good enough?" stays a matter of opinion.

**Step 3.2: Build tickets.** Either:
- `/implement <ticket>` once per ticket, with `/clear` between tickets. Each ticket contains everything a session needs. **or**
- `/implement-spec` to build the whole milestone with parallel subagents.

Both drive `/tdd` and finish with `/code-review`. Use `/pr` if you're on GitHub.

**Step 3.3: Tune the Meaning Engine.** Run `/claude-api hillclimb` against the eval set, then `latency-optimize` (the first line of the card should appear almost instantly; streaming does this) and `cost-optimize`.
- **Model:** start with Claude Opus 5.5 (`claude-opus-5-5`) at low effort. It gives the best handle on nuance, which matters most for Persian. Whether a cheaper model (Sonnet 5.5, or Haiku 5.5 at roughly 1/40 the price) still meets the Persian quality bar is something **the eval decides**, not a guess.
- **Rough cost:** on Opus 5.5 with a cached system prompt, a lookup is on the order of a cent. Measure your real numbers.
- **Examples on demand** keep the first call short. The meaning appears sooner, and you only pay for examples on the lookups where you click the link.
- **Cache** repeated lookups so the same expression in the same sentence never costs twice. Cache fetched examples too.

**Step 3.4: When something breaks,** run `/diagnosing-bugs`. For example: "the hotkey does nothing in SumatraPDF". It won't start guessing at causes until it has a command that reproduces the problem.

---

### Phase 4: Get it onto your devices

**Step 4.1: `/wizard`** for every human-only step: the Anthropic API key, backend deployment secrets, loading the extension unpacked (or Chrome Web Store / Edge Add-ons accounts), the Android signing key, the Apple developer account, Windows code signing (optional for personal use).

**Step 4.2: iOS (if in scope).** Build on a Mac. Use `/handoff` to carry the context over to the Mac session.

---

### Phase 5: Close each milestone

**Step 5.1: `/retro`** in the session that just finished, before `/clear`. It turns mistakes into automatic checks and standards, so the next milestone starts from a better setup.

**Step 5.2 (occasionally): `/improve-codebase-architecture`** **(you type)**. It looks for places where the code would be easier to change and test if reorganised. Anything you pick becomes a new idea to take through `/grill-with-docs`.

Then start the next milestone at Phase 2.

---

## 4. Context rules of thumb

| Moment | Do this |
|---|---|
| Between wayfinder tickets | `/clear`. The map holds the state. |
| Final grilling → `/to-spec` → `/to-tickets` | Stay in one session. |
| Between `/implement` tickets | `/clear`. |
| Moving into a prototype folder, or to a Mac | `/handoff`. |
| End of a milestone | `/retro`, then `/clear`. |
| Session getting long in the middle of planning | `/compact` at the next phase boundary, with a note on what comes next. |

---

## 5. Suggested out-of-scope list for v1

Agreeing on this early keeps the map focused. Change it freely during grilling.

- Languages other than English → English/Persian explanations
- macOS and Linux desktop apps
- Spaced-repetition flashcards (export to Anki instead)
- Pronunciation audio
- Sharing Notebooks with other people
