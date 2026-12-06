# Milestone 1: Lookups on web pages (tray app + browser extension)

Status: ready-for-agent
Map: [Realtime Dictionary v1](../v1/map.md) (every decision below comes from its resolved tickets; each section links the ticket that holds the detail)

## Problem Statement

The reader is an advanced learner of English whose first language is Persian. While reading English web pages they meet words, phrasal verbs, idioms and sarcasm they don't fully understand. Today they have to leave the page, type the word into a dictionary or a chat, and get either a list of every meaning or a Persian translation that misses the nuance. An idiom split across a sentence ("turned it down") can't be looked up at all without knowing where it starts and ends. Nothing is kept, so the same Expression is looked up again a week later, and there is no list to learn from.

## Solution

Two pieces that work together on the reader's Windows PC:

- **A browser extension for Chrome and Edge.** The reader holds Ctrl and clicks a word. The extension finds the word and its sentence by itself, and a panel opens beside the text with the meaning of the Expression **in that sentence**: pronunciation, the Expression and its kind, the meaning and one to three natural Persian equivalents. The Expression lights up in the page; the panel does not repeat the sentence or put it into Persian ([ADR 0004](../../docs/adr/0004-a-lookup-explains-the-expression-only.md)). Nothing has to be selected, and the page never loses its place.
- **A tray app** (an icon by the clock) that is the backend for part 1. It holds the Meaning Engine (which asks Claude), the API key, the Notebook, the cost counter and the settings. It also has the app's windows: a small window by the clock, a tray menu, and a main window with the Notebook and the settings.

Every Lookup that gets an Explanation is saved in the Notebook automatically, under the web page it was read on, so the reader can review, search, mark as Known, Flag a poor answer, and export to Anki.

## User Stories

**Starting a Lookup** ([How a lookup starts on the PC](../v1/issues/15-how-a-lookup-starts.md))

1. As a reader, I want to Ctrl+click a word on a web page and see its meaning in that sentence, so that I understand it without leaving the page.
2. As a reader, I want the app to find the word and its sentence by itself, so that I never have to select anything.
3. As a reader, I want pointing at text alone to do nothing, so that the panel never opens while I am just reading.
4. As a reader, I want Ctrl+click on a word inside a link to look the word up without opening the link, so that I can look up words in linked text.
5. As a reader, I want Ctrl+click on a word in a button to look it up without pressing the button, so that words in buttons work like words in links.
6. As a reader, I want Ctrl+click to always work, whatever the other settings say, so that there is one way I can rely on.
7. As a reader, I want to switch on double-click as an extra way to start a Lookup, so that I can use one hand when I prefer.
8. As a reader, I want double-click Lookups to be off unless I turn them on, so that selecting a word to copy doesn't cost me a Lookup.
9. As a reader, I want a double-click to still select the word as usual when double-click Lookups are on, so that the browser behaves as I expect.
10. As a reader, I want to switch on Dictionary Mode, so that resting the pointer on a word for a moment starts a Lookup without a click.
11. As a reader, I want to press Ctrl twice to turn Dictionary Mode on or off, so that I can switch it without leaving the page.
12. As a reader, I want a short notice on the page each time Dictionary Mode turns on or off, so that I always know whether resting on a word will cost a Lookup.
13. As a reader, I want Ctrl+C, Ctrl+V, Ctrl+scroll and typing in a text box never to switch Dictionary Mode, so that normal shortcuts don't flip it by accident.
14. As a reader, I want Dictionary Mode to be off until I turn it on, so that I never pay for Lookups I didn't ask for.
15. As a reader, I want double-click and Dictionary Mode to be independent switches, so that I can have both on at once.

**The panel** ([Popup design](../v1/issues/05-popup-design.md), [Explanation contract](../v1/issues/11-explanation-contract.md))

16. As a reader, I want the panel at the right edge of the window, so that it doesn't cover the text I am reading.
17. As a reader, I want the panel to move to the left edge, or become a card by the sentence, when the right edge would cover the paragraph I clicked in, so that the paragraph stays readable.
18. As a reader, I want to drag the panel anywhere, and have later panels open where I left it, so that it sits where it suits me.
19. As a reader, I want a "put the panel back" button in the settings, so that I can undo my dragging.
20. As a reader, I want the Expression highlighted in the page while the panel is open, also when other words split it ("turned … down"), so that I can see exactly what is being explained.
21. As a reader, I want my sentence repeated at the top of the panel with the Expression highlighted, so that I can read the meaning against the sentence.
22. As a reader, I want the first words of the answer within about 1.5 seconds and the whole first view within about 3 seconds, so that looking up doesn't break my reading.
23. As a reader, I want the answer to appear as it is written, so that I can start reading before it is finished.
24. As a reader, I want the first view to show only the essentials (British pronunciation, the Expression and its kind, the meaning, and one to three Persian equivalents), so that the panel stays short.
25. As a reader, I want Persian equivalents that a native speaker would really use, ordered from neutral to informal, so that I get the same understanding a native English speaker has.
26. As a reader, I want the meaning to name the tone (sarcasm, doubt, warmth, criticism), so that I don't miss what the writer implies.
27. As a reader, I want words used in their ordinary meaning explained as such, so that I am not told about an idiom that only looks similar.
28. As a reader, I want a plain single word explained in the same panel, with the kind "word", so that everything works the same way.
29. As a reader, I want a link «مثال و توضیح بیشتر» at the end of the meaning, so that I can ask for more only when I need it.
30. As a reader, I want that link to add one Example with its Persian version, in the same panel below the meaning, so that I see the Expression used once more in the same Sense.
31. As a reader, I want Details (how the closest Persian idiom differs, a warning about a misreading, a second reading) only when they really matter, so that I am not given padding.
32. As a reader, I want a "Not this meaning?" link, so that I can ask for the next most likely Sense when the first answer is wrong.
33. As a reader, I want to be told in one line when the sentence allows no other reading, so that I know asking again won't help.
34. As a reader, I want a quiet "Saved to Notebook" line in the panel, so that I know the Lookup was kept.
35. As a reader, I want Esc, a click outside the panel, or the panel's ✕ to close it and clear the highlight, so that nothing stays on screen after a Lookup.
36. As a reader, I want the panel never to take the keyboard focus from the page, so that scrolling and typing keep working.
37. As a reader, I want Persian text right-to-left and right-aligned, and English text (the Expression, my sentence, the Example) always left-to-right and left-aligned, so that both read naturally.
38. As a reader, I want Persian text in the Vazirmatn font, so that it is easy to read.
39. As a reader, I want the panel to follow the page's light or dark look, so that it doesn't glare.
40. As a reader, I want to choose the panel's text size (small, medium, large), so that it suits my eyes.
41. As a reader, I want the panel's own labels in the Explanation Language, so that a Persian panel is Persian throughout.

**Explanation Language**

42. As a reader, I want one setting for the Explanation Language, Persian by default, so that I never choose a language while reading.
43. As a reader, I want that same setting to set the language of the windows, the tray menu and the notifications, so that the whole app speaks one language.
44. As a reader, I want an English panel to show the pronunciation, the Expression and its kind, and the meaning, so that I can read explanations in English when I choose.

**Text that isn't an ordinary English word** ([Lookups on text that isn't an English word](../v1/issues/21-not-an-english-word.md))

45. As a reader, I want a Ctrl+click on empty space, a number, a date, a web or email address, a symbol or a word in another script to do nothing and cost nothing, so that stray clicks are harmless.
46. As a reader, I want such a click left to the browser, so that Ctrl+click on a picture link or a numbered link still opens it in a new tab.
47. As a reader, I want a foreign word or phrase inside an English sentence ("déjà vu") explained and saved like any Expression, with its language named in the kind, so that French or Latin in an English book doesn't stop me.
48. As a reader, I want one line saying "This text isn't English" when the text is in another language, so that I know the app isn't broken.
49. As a reader, I want a short panel for a plain name (pronunciation, the kind "name", one line on what it names, and its Persian spelling), so that I can tell a name from a word I ought to know.
50. As a reader, I want names never saved to the Notebook, so that the Notebook holds only Expressions to learn.
51. As a reader, I want a name's panel never to guess facts about it, so that I am not told something false about a person or a place.
52. As a reader, I want a name used with a meaning of its own ("a Trojan horse") explained and saved as an ordinary Expression, so that I learn it.
53. As a reader, I want "Not this meaning?" on a name's panel too, so that I can get the word's meaning when a capital letter fooled the app.
54. As a reader, I want abbreviations ("NATO", "e.g.") explained and saved, so that they are treated as the Expressions they are.
55. As a reader, I want text I had selected before a Ctrl+click to be ignored, so that the app behaves the same everywhere.
56. As a reader, I want Lookups to work in headings, captions, list items and table cells, so that words outside ordinary sentences are explained too.
57. As a reader, I want no Lookup in a box I am typing in, so that the app stays out of my writing.
58. As a reader, I want a very long sentence cut in the panel to about 40 words around the Expression, with "…" at the cut ends, so that the panel stays short and the answer fast.
59. As a reader, I want the app to still read the whole long sentence, so that the meaning is right.
60. As a reader, I want one line instead of an Explanation for garbled text or a piece of code, so that I am not given nonsense.

**Saving and repeats** ([Notebook model](../v1/issues/13-notebook-model.md))

61. As a reader, I want every Lookup that gets an Explanation saved automatically, so that I never have to press Save.
62. As a reader, I want each Lookup saved under the web page I read it on, named by the page's title, with its website beside it, so that I can see what I looked up where.
63. As a reader, I want the same Expression in the same sentence again to show the saved answer at once, free, so that looking twice costs nothing.
64. As a reader, I want that repeat counted ("seen 3 times"), so that I can see which Expressions I keep returning to.
65. As a reader, I want the same Expression in another sentence saved as a new Lookup, grouped under that Expression, so that I see it in each context.
66. As a reader, I want a Lookup still saved if I close the panel before the answer finishes, so that money already spent isn't wasted.
67. As a reader, I want a failed Lookup not saved, so that the Notebook holds no broken entries.
68. As a reader, I want a rejected answer kept and marked rejected, so that bad answers can be reviewed when quality is checked.

**The Notebook** ([Notebook model](../v1/issues/13-notebook-model.md), [Quality bar](../v1/issues/12-quality-bar.md))

69. As a reader, I want the Notebook as a section of the main window, labelled «دفترچه‌ی کلمه‌ها», so that I find my looked-up words where I expect them.
70. As a reader, I want a list of all Lookups, newest first, each row showing the Expression, its sentence with the Expression in bold, and the short Persian meaning, so that I can review at a glance.
71. As a reader, I want to click a row and see the full Explanation as the panel showed it, plus More if I opened it, so that I can re-read it.
72. As a reader, I want to order the Notebook by Reading Source and by Expression A–Z, so that I can review one article's words or find a word by its spelling.
73. As a reader, I want all the pages of one website shown together, so that I can review what I read on one site.
74. As a reader, I want one search box over the Expression, the sentence and the Persian, so that I can find a Lookup from any part I remember.
75. As a reader, I want filters for Flagged, rejected, General and Known, so that I can narrow the list.
76. As a reader, I want to mark an Expression as Known («بلدم») with one click, so that it leaves the main list without being deleted.
77. As a reader, I want a new Lookup of a Known Expression to clear the mark, so that an Expression I forgot comes back.
78. As a reader, I want to Flag a saved Lookup as «جواب خوب نبود», with an optional short note, so that weak Persian is collected for the next quality check.
79. As a reader, I want to rename a Reading Source and move Lookups between sources, so that I can tidy the Notebook.
80. As a reader, I want to delete one Lookup, several selected ones, or a whole Reading Source, after one confirmation, so that I can remove what I don't want.
81. As a reader, I want the cost of deleted Lookups to stay in the month's total, so that the cost shown is the money really spent.
82. As a reader, I want no link back to the page and no page numbers in the Notebook, so that it stays a list of Expressions to learn.
83. As a reader, I want an Anki file with one card per Lookup (front: the sentence with the Expression in bold; back: pronunciation, the Expression, the meaning, the Persian equivalents and the Reading Source), so that I can study in Anki.
84. As a reader, I want each Anki export to hold only Lookups not sent before, so that no card is made twice.
85. As a reader, I want a full backup in one file that opens in Excel, so that my data is never locked in.

**Turning it off**

86. As a reader, I want a link at the bottom of the panel, «در این سایت خاموش شود», so that I can turn the dictionary off on a site with one click.
87. As a reader, I want nothing to start a Lookup and nothing saved on a site that is off, so that private reading stays private.
88. As a reader, I want to turn a site back on from the main window's "Sites turned off" list, and to add a site there by its address, so that I control the list in one place.
89. As a reader, I want a Pause switch, so that I can stop all Lookups for a while.

**The tray app and its windows** ([Main window and settings](../v1/issues/20-main-window-and-settings.md))

90. As a reader, I want the app to start silently with Windows and sit by the clock, so that Lookups work without my starting anything.
91. As a reader, I want a click on the tray icon to open a small window by the clock, so that I can check and switch things quickly.
92. As a reader, I want the small window to show whether the app is ready, a Notebook button, this month's cost on a bar marked at $10 and $20, the month's Lookups, rejected and Flagged answers, and switches for Pause, Dictionary Mode and double-click, so that the everyday things are one click away.
93. As a reader, I want the small window to close with a click anywhere else, its ✕, or another click on the icon, so that it never lingers.
94. As a reader, I want a right-click on the tray icon to open a menu (open the main window, Dictionary Mode, double-click on a word, Pause, Exit), so that I can switch things without opening a window.
95. As a reader, I want the main window to open from the tray menu, from the small window's last row, or by starting the app from the Start menu or the desktop icon, so that I can always find it.
96. As a reader, I want starting the app a second time to show the same main window, so that I never have two copies running.
97. As a reader, I want to drag the main window and have it reopen where I left it, so that it behaves like an ordinary window.
98. As a reader, I want the main window to close only with its own ✕ or Exit, and the app to keep running by the clock after it closes, so that Lookups keep working.
99. As a reader, I want the main window's side list to be Overview, Notebook, Lookup, Panel, Sites turned off and App, so that every setting has an obvious place.
100. As a reader, I want Overview to show the month's Lookups, rejected and Flagged answers, the cost on the $10/$20 bar, the share of bad answers ("about 1 in 41") and the average time to the first view, so that I can see how the app is doing.
101. As a reader, I want a line in the Lookup settings saying that Ctrl+click is always on, so that I don't look for a switch that doesn't exist.
102. As a reader, I want a "Start with Windows" switch, on by default, so that I can change how the app starts.
103. As a reader, I want Exit to close everything and remove the tray icon, so that I can stop the app completely.
104. As a reader, I want one line in the panel when the tray app isn't running ("The dictionary app isn't running. Open it from the Start menu."), so that I know what to do.

**Cost and limits** ([Quality bar](../v1/issues/12-quality-bar.md), [Part 1 setup: the tray app as the backend](../v1/issues/19-part-1-setup-decisions.md))

105. As the owner, I want the cost of every model call recorded, so that I always know what the app costs.
106. As the owner, I want one Windows notification when the month's cost passes $10, and a yellow box in both windows until the month ends, so that I notice when something is wrong (normal use is about $5.40 a month).
107. As the owner, I want Lookups to stop at $20 in a month, with one Windows notification, a red box in both windows, one line in the panel and a grey tray icon, so that the budget can never be exceeded.
108. As the owner, I want the same stop shown when Anthropic's own workspace limit is reached, so that the safety net looks no different from the app's limit.
109. As a reader, I want saved Lookups to keep showing their saved answer after the stop, and the Notebook to keep opening, so that I can still review.
110. As a reader, I want one line in the panel, a yellow box with a "try again" button in the windows and a grey tray icon when there is no internet, so that I know why no answer came.
111. As a reader, I want "Couldn't explain this, click to try again" when an answer fails, so that I can retry with one click.

**The API key** ([ADR 0003](../../docs/adr/0003-tray-app-is-the-part-1-backend.md))

112. As the owner, I want to paste my Anthropic API key into the app once, on first start, so that the app can ask Claude.
113. As the owner, I want the key stored encrypted for my Windows user and never sent to the browser, so that a web page can't read it.
114. As the owner, I want the App settings to show that a key is entered (its last four characters only) with a button to change it, so that I can replace it.
115. As the owner, I want a clear message when the key is missing or rejected, so that I know why Lookups fail.

**Quality and the future**

116. As the owner, I want each saved answer to record the model, the effort, the prompt version and the exact text sent, so that a Flagged or rejected Lookup can join the Test Set unchanged.
117. As the owner, I want the time to the first words and to the whole first view recorded for every Lookup, so that slowness shows up in numbers.
118. As the owner, I want a quality check I can ask Claude to run on the Test Set, showing me only answers with a wrong meaning, so that I never rate dozens of answers by hand again.
119. As the owner, I want every Lookup, Reading Source and Known mark to carry a unique id made on the device, its times, its device and an empty owner field, so that syncing with the phone and user accounts can be added later without converting old data.
120. As the owner, I want only libraries, fonts and data whose licences allow a paid app, so that selling the app later stays possible.
121. As the owner, I want to choose the Meaning Engine's model in the settings (Haiku, Sonnet or Opus), with Sonnet as the default, so that I can try a cheaper or a stronger model whenever I like.
122. As the owner, I want to add models from other companies (OpenAI's ChatGPT models, Google's Gemini, DeepSeek, and others) in the same settings, so that I am not tied to one company's models.
123. As the owner, I want to add a model by choosing its company, pasting that company's key and picking the model from a list, so that I never have to type technical details for the well-known companies.
124. As the owner, I want an "Other" choice that takes a name, an address and a key, so that I can add a model from a company the app doesn't list.
125. As the owner, I want a one-sentence trial when I add a model, showing its answer and what it cost, so that I know it works before I rely on it.
126. As the owner, I want the $10 notice and the $20 stop to count every model from every company together, so that I have one budget.
127. As the owner, I want every saved answer to show which company's model wrote it, so that I can compare them in the Notebook.
128. As the owner, I want to be told plainly that the sentences I look up are sent to the company whose model I chose, so that I decide knowingly.
129. As the owner, I want to remove a model or a company's key, so that I can stop using it.

**Translation** (added 2026-12-05 at the user's request; ticket [19](issues/19-translate-selected-text.md))

130. As a reader, I want to select any stretch of text on a page, hold Ctrl and click on it, so that the panel shows its Persian Translation.
131. As a reader, I want Ctrl+click on a word outside my selection to stay a Lookup, so that selecting text never gets in the way of looking a word up.
132. As a reader, I want a Translation to stream into the same panel and close the same ways, so that there is one panel behaviour to learn.
133. As the owner, I want Translations left out of the Notebook but counted in the month's cost and limits, so that the Notebook stays a list of Expressions to learn and the budget stays one budget.

## Implementation Decisions

### The two programs

- **Tray app:** one Windows program on .NET 10, a single instance per user. It contains the local API, the Meaning Engine, the Notebook, the cost ledger, the settings and the windows. Starting it a second time shows the running copy's main window. It starts with Windows (a per-user startup entry, on by default) with no window.
- **Extension:** one Manifest V3 package that works in both Chrome and Edge, loaded unpacked (no store). It has a content script in every ordinary web page (top frame only) and a background script (service worker). The manifest carries a fixed key, so the extension's id never changes when it is reloaded.
- **How they talk:** the extension's background script calls the tray app at `http://127.0.0.1:<port>` and reads the reply as it arrives. The content script talks to the background script over a long-lived message channel, kept open while the panel is open so the background script doesn't go to sleep mid-answer. The content script never calls the tray app directly.
- **The port:** the tray app listens on the first free port of a short fixed list of unusual ports. The extension tries the same list and remembers the one where the tray app answered a health check with its own name.
- **Who may call:** the tray app listens only on `127.0.0.1`. It accepts a request only when its `Host` is exactly `127.0.0.1:<port>` and its `Origin` is the extension's id in Chrome or in Edge, or the app's own windows. The app's own windows also send a secret made fresh at each start. No request that changes or reveals anything works as a plain link. Other programs on the PC could still call the port; that is accepted for personal use (flagged below).
- **The app's windows are web pages inside the tray app.** The small window and the main window are native window frames that each show a web view (WebView2, which Windows 11 includes). Their pages are served by the tray app and use the same local API as the extension. This keeps the approved prototype's look, gives Persian the same right-to-left rendering and font as the panel, and lets one test seam cover everything the windows do. The tray icon, the tray menu and the notifications are native.

### The local API (contract, by operation)

All Notebook and settings operations are plain request and reply. The three Meaning Engine operations stream.

- **Explain.** In: the pointed word and where it sits in the sentence; the whole sentence; a little text before and after; the page's title, address and website; the browser (Chrome or Edge); what started it (Ctrl+click, double-click, Dictionary Mode). Out, as a stream of events: a start event (saying whether this is a repeat), then each labelled line of the Explanation as it arrives (the long line, the meaning, arrives in pieces; short lines such as HIGHLIGHT arrive whole, after the guards below), then an end event with the Lookup's id and whether it was saved (a name's end is not saved, and carries the id "Not this meaning?" asks by); when the model says the text isn't English or is no language, the one line `NO EXPLANATION` and an end that is not saved; or a single notice event (nothing to explain, paused, site off, $20 stop, workspace limit, no internet, key missing or rejected, failed).
- **Translate.** In: the selected text; the page's title, address and website; the browser. Out, as a stream: a start event, the Translation in pieces, then an end event or a notice. Nothing is saved; the cost is recorded. A selection above about 1,500 words is refused with a notice and no model call.
- **More.** In: the Lookup's id. Out: the Example and any Details, streamed the same way. A saved More is replayed free.
- **Another meaning.** In: the Lookup's id. Out: a new Explanation, streamed; the answer it replaces is marked rejected. Always a new model call.
- **Timing report.** In: the Lookup's id, and the times from the click to the first words and to the whole first view, measured by the extension (only it sees both ends).
- **Settings for the extension.** Out: Pause, the two opt-in triggers, the list of sites turned off, the Explanation Language, the panel's text size and its saved position. In: a change made on the page (Ctrl twice, "Turn off on this site", the panel dragged). The content script asks again whenever its tab gains focus, so a change made from the tray reaches the page without a standing connection.
- **Notebook.** List Lookups (order: newest, by Reading Source, A–Z; filters: Flagged, rejected, General, Known; search text; pages of results); one Lookup in full; set or clear Known on an Expression; set or clear the Flag and its note; delete Lookups or a Reading Source; rename a Reading Source; move Lookups to another Reading Source; make the Anki file; make the full backup.
- **Overview.** The month's Lookups, rejected and Flagged counts, cost, share of bad answers, average time to the first view, and the current notice (none, $10 passed, $20 reached, workspace limit, no internet, paused).
- **App settings.** Read and change every setting listed in [Main window and settings](../v1/issues/20-main-window-and-settings.md), plus the model; enter or replace the API key (the key is write-only: only "entered, ends in ….1234" is ever returned).

### The Meaning Engine

- **Model setup, as tested:** Sonnet 5.5, effort low, adaptive thinking, with the server-side refusal fallback. The fixed instructions are one system block cached for one hour; the Explanation Language is a second, uncached system block and is repeated in the user turn. The request shape that was tested is in the prototype's re-test script (`.scratch/v1/prototypes/meaning-quality-test.prototype/`); use the official C# SDK and load the `claude-api` skill before writing this code. The model and effort are set in one place, not scattered.
- **The reader can change the model** (the user's request, 2026-12-05): a row in the Lookup settings offers Haiku 5.5, Sonnet 5.5 and Opus 5.5, with **Sonnet as the default**. Each choice carries its own tested setup (Sonnet and Opus: effort low with adaptive thinking; Haiku: thinking off, as in the [Meaning quality test](../v1/issues/10-meaning-quality-test.md)) and its own row in the price table. The change applies from the next model call. A saved Lookup is still replayed free whatever model wrote it; "Not this meaning?" and More use the model chosen now. The row shows one line of guidance from the user's own test: Haiku is far cheaper but about half of its Persian answers were native-quality; Opus is about as good as Sonnet at about twice the cost. The prompt was checked on Sonnet only, so a quality check on another model is something Claude suggests when the user switches for good, not something that runs by itself.
- **Prompt:** start from the approved `system-prompt-v2.txt` in the same prototype folder. The More request ends with the one-line reminder from the re-test; Explain gets none.
- **Prompt additions from [Lookups on text that isn't an English word](../v1/issues/21-not-an-english-word.md):** the KIND labels `name` and `abbreviation`; a language tag for foreign words (`word, French`); the short `name` answer (never guesses facts); the line `NO EXPLANATION: <why>` in place of the Explain lines when the sentence isn't English or the text is no language. How the text before and after the sentence is marked in the request is settled when the prompt is updated, and checked in the same run (see Testing Decisions).
- **Output:** plain labelled lines, saved as received. The app shows KIND labels in the reader's language from a fixed table (phrasal verb, idiom, proverb, fixed phrase, compound word, slang, sarcasm, understatement, word, literal, name, abbreviation; informal, formal, British, American; language names).
- **Guards for rare format slips** ([Re-test the minimal Explanation](../v1/issues/17-retest-minimal-explanation.md)): strip `[[ ]]` from HIGHLIGHT; drop a Persian equivalent that contains Latin letters; ignore unlabelled lines; if the model repeats itself, keep the last complete answer. The guards run in the tray app, so what is shown and what is saved are the same.
- **Each answer records** the prompt (contract) version, the model that served it and the effort.
- **Translation** uses the model the reader chose for Lookups, with its own short instructions (natural Persian, the whole text, nothing but the Translation). It was not part of the Meaning quality test and, by the user's decision, gets no quality test of its own.
- **No dictionary data** in part 1.

### Models from other companies

Asked for by the user on 2026-12-05, after the spec's first draft. Built last (ticket 18), so the tested Claude path works first.

- **Two kinds of connection.** Claude models keep the native Anthropic connection described above (it is the tested setup, with its prompt caching). Every other model uses one shared "OpenAI-style" connection: a base address, a key and a model name, with a streamed reply. OpenAI's own API, Google's Gemini API and DeepSeek's API all offer this style, and so do gateways such as OpenRouter that give many companies' models through one account and one key. Check each company's current documentation when building; none of this was tested in the map.
- **A new "Models" section** in the main window's side list, between Lookup and Panel. It holds each company's key, the models the reader has added, and "Add a model". The Anthropic key row moves here from the App section, so all keys sit in one place. Every key is stored like the Anthropic key: encrypted for the Windows user, outside the Notebook file, write-only.
- **Adding a model:** choose a company from a built-in list (OpenAI, Google, DeepSeek, OpenRouter, Other), paste its key once, pick a model from the list the company's API returns, and the app runs a one-sentence trial Lookup and shows the answer, the time and the cost. "Other" asks for a name, an address and a key.
- **Choosing the model in use:** the Model row in the Lookup settings lists Claude's three models and every added model. Sonnet 5.5 stays the default.
- **The request to another company's model** carries the same instructions and the same user turn as Claude's, asks for a streamed reply, and uses the model's lowest reasoning setting unless the reader changes it. Anthropic-only request features (the cache marks, the refusal fallback) are left out.
- **The answer** goes through the same labelled lines and the same guards. An answer without the Explain lines counts as failed: "Couldn't explain this", nothing saved, the call's cost still in the ledger.
- **Cost.** Every call from every company goes in the same ledger, with the company and the model. The cost is the amount the reply reports when the company or gateway reports one; otherwise it is computed from the token counts and a price per model. Prices for well-known models come from a price list the app carries and can refresh; for a model with no known price the reader types its two prices (input and output, per million tokens). **A model without a price can't be used**, so the $20 stop always holds.
- **One budget.** The $10 notice and the $20 stop count all companies together. The Anthropic workspace limit protects only Claude calls, so the Models section reminds the reader to set a spending limit in each other company's own account.
- **Quality is unknown for other models.** The instructions were written and checked on Sonnet only. The Models section says so in one line. On request, Claude runs the Test Set on an added model and shows the user only answers with a different meaning. The speed targets are for the default model.
- **Privacy line** in the Models section: the sentences looked up are sent to the company whose model is chosen.
- **Saved Lookups** are replayed free whatever model wrote them; each answer records its company and model.
- **Personal use only (flagged):** these keys sit on the PC like the Anthropic key ([ADR 0003](../../docs/adr/0003-tray-app-is-the-part-1-backend.md)) and move to the hosted backend before selling.

### Repeats (the Notebook is the cache)

- Before a model call, a Lookup is a **repeat** when a saved, not deleted Lookup has the same sentence (after trimming spaces and making quotes and apostrophes uniform), the same Explanation Language, and the pointed word is one of its HIGHLIGHT words. The saved answer (the last one not marked rejected; when the reader rejected every one and no other came, the last one) and any saved More stream back at once with no model call, and a repeat is recorded.
- After a model call, if the Expression returned is already saved for that sentence, it counts as a repeat of that Lookup instead of a duplicate; the call's cost still goes in the ledger.
- Another meaning is never served from the cache.
- If the same request is already streaming, a second trigger joins it instead of starting a second call.
- Answers that are not saved (names, `NO EXPLANATION`) are remembered until the tray app closes, so pointing at the same thing again is free. A saved Lookup comes first: a `NO EXPLANATION` remembered for its sentence later does not hide it.
- When "Not this meaning?" on a saved Lookup brings a name, the name is kept as the Lookup's answer (the Lookup keeps every answer it got) but is shown as a name: not saved, no More. The Notebook window and the Anki file leave out a Lookup whose answer on show is a name.
- If the panel closes mid-answer, the tray app finishes the call and saves the Lookup.

### The Notebook's data

- **One SQLite file** in the user's local app-data folder (not in Documents or a synced folder), in write-ahead mode, opened only by the tray app.
- **Records:** Reading Source; Lookup; Answer (one row per answer a Lookup got, in order, with its rejected mark); More; Repeat (one row per repeat); Model call (the cost ledger); Known (per Expression, by its dictionary form); settings; sites turned off.
- **A Lookup holds** what [Notebook model](../v1/issues/13-notebook-model.md) lists: the pointed word; the Expression as in the sentence and in its dictionary form; the HIGHLIGHT words; the whole sentence and, for a long one, the shown part; the exact text sent to the Meaning Engine; its Reading Source and the reading app (Chrome or Edge); the Explanation Language; the Flag and its note; the sent-to-Anki mark; created and changed times; the device.
- **A web page's Reading Source** is named by the page title, shows its website, and is identified by the page's address without the part after `#` and without tracking parameters. The address is never shown as a link.
- **General** exists from the start with one fixed, well-known id (the same on every future device). Part 1 never puts a web Lookup there (a page without a title is named by its address), but the filter and the record exist for part 2.
- **Ready for sync and accounts:** every record has a time-ordered unique id made on the device (UUIDv7), created and changed times, its device, a deleted mark (deleted rows are hidden, not removed) and an empty owner field. Counted things (repeats, model calls, answers) are new rows, never edits. Every table has a declared primary key.
- **Known** clears when a new Lookup of that Expression is saved. A Known Expression's Lookups leave the main list and come back with the Known filter.
- **Anki file:** a tab-separated text file with Anki's header lines, which Anki imports directly, one note per Lookup with a stable id so re-importing never duplicates. Exporting marks the Lookups as sent.
- **Full backup:** one Excel workbook with a sheet each for Lookups, Answers, Reading Sources and Known Expressions.

### Cost and limits

- **The ledger:** one row per model call, whatever its outcome: time (UTC), operation, model and effort, token counts by kind, cost, time to first words and to the end, outcome (done, refused, error, cancelled), the Lookup's id if one was saved, the device.
- **Cost** is computed from the token counts Claude returns, with a price table per model; when the fallback ran, each attempt is priced at its own model's rate. Prices at the time of writing are in [Part 1 architecture](../v1/research/part-1-architecture.md); confirm them with the `claude-api` skill when building.
- **The month** is a calendar month in UTC.
- **Before every model call** the tray app checks the month's total: at **$10**, one Windows notification per month and a yellow box in both windows, nothing in the panel; at **$20**, no more model calls until the next month, with a Windows notification (once), a red box, one line in the panel and a grey tray icon. Repeats stay free and keep working. The same stop is shown when the API reports the workspace's spend limit.
- **Other states:** no internet (one line in the panel, a yellow box with "try again", grey icon, no notification); paused (no panel, grey box, grey icon).

### The extension on the page

- **Finding the word:** from the click point to the text position under it, then out to the word's edges. A word must hold at least one Latin letter; apostrophes and hyphens inside it belong to it; letters mixed with digits count ("1990s", "B2B"); web and email addresses are recognised by their shape and skipped. When there is no word, the extension does nothing and lets the click through.
- **Finding the sentence:** the text of the block the word sits in (paragraph, heading, caption, list item, table cell, label), split into sentences with the browser's own sentence segmenter. A little text before and after goes along as context.
- **Long sentences:** the whole sentence is sent, and the panel shows none of it. For display in the Notebook, above about 40 words the shown part is cut at clause punctuation on both sides of the pointed word; if HIGHLIGHT names words outside it, the shown part widens to include them. If no sentence end is found within about 300 words, about 150 words on each side are sent.
- **Not English:** before calling, the extension may ask the browser's built-in language detector about the paragraph and show "This text isn't English" without a call when it is sure. Otherwise the model decides.
- **No Lookup** in text fields and editable areas, on sites turned off, or while paused.
- **Selected text:** Ctrl+click on the reader's selection asks for its Translation; a one-word selection is a Lookup. Ctrl+click anywhere else is a Lookup and leaves the selection alone.
- **Ctrl+click** on a word stops the browser's own action (opening a link, pressing a button). **Double-click** (when on) leaves the browser's word selection alone. **Dictionary Mode** (when on) starts a Lookup after the pointer rests about 0.7 s on a word, not again on the same word, and never while the pointer is over the panel. **Ctrl twice** flips Dictionary Mode and shows a short notice on the page; it ignores Ctrl used with another key, with the mouse wheel, or while typing in a text box.
- **The panel** is drawn inside the page in its own isolated container, so the page's styles can't change it and it can't change the page. It carries the Vazirmatn font inside the extension (SIL Open Font License). It never takes focus. Placement: the right edge when that misses the clicked paragraph's column; otherwise the left edge; otherwise a card just above or below the sentence. Once the reader drags it, later panels open where it was left, until "Put the panel back".
- **The highlight** is drawn over the page's text without changing the page's structure (the browser's custom highlight feature), over every HIGHLIGHT word, so a split Expression lights up in parts. It stays while the page scrolls and goes when the panel closes.
- **The panel's bottom line:** "Saved to Notebook" (not shown for a name), "Not this meaning?", "Turn off on this site".
- **When the tray app can't be reached,** the panel shows the one line from story 104. The extension never starts the tray app.

### Wording

- Persian wording comes from the approved prototypes in `.scratch/v1/prototypes/` (the popup design, the lookup trigger and the main window). English wording follows the ticket text: "Example and more", "Not this meaning?", "Saved to Notebook", "Turn off on this site", "This text isn't English", "Couldn't explain this, click to try again", "The dictionary app isn't running. Open it from the Start menu."
- The main window's side list in English: Overview, Notebook, Lookup, Panel, Sites turned off, App.

### Installing (personal use)

- The tray app is published as one self-contained program with a small install step that puts it in the user's programs folder and makes the Start menu and desktop shortcuts. No installer package and no code signing.
- The extension is loaded unpacked in Chrome and in Edge.
- On first start the main window opens on a page that asks for the API key. The key is encrypted with Windows' per-user data protection and kept outside the Notebook file, so a backup never contains it.

### Personal-use flags

- The API key lives on the reader's PC ([ADR 0003](../../docs/adr/0003-tray-app-is-the-part-1-backend.md)). Before selling, the Meaning Engine moves to a hosted backend that the tray app calls; the extension doesn't change.
- Any program on the PC can call the local port. Before selling, add a per-install secret.
- The extension is loaded unpacked, and the tray app is unsigned.

## Testing Decisions

A good test here checks what the reader would see or what ends up saved, through a public door of the program, never how the inside is arranged. There are no tests in the repo yet, so both seams are new; they sit at the highest point of each program.

**Seam 1: the tray app's local API.** The tests start the tray app's server in memory with a temporary Notebook file and a clock the test controls, and replace only the outermost edge, the call to Claude, with a fake that plays back recorded streams (including slow, broken, refused and badly formatted ones). Everything else is real. Through this door the tests cover:

- Explain: the labelled lines stream in order; the Lookup is saved with every field; the ledger row and cost are right.
- More and Another meaning: saved, replayed, the rejected mark, `NO OTHER READING`.
- The cases from "text that isn't an English word": a name (short answer, not saved, free the second time), a foreign word (saved, language in the kind), `NO EXPLANATION` (not saved), a long sentence (shown part, widening).
- Repeats: the same sentence and a HIGHLIGHT word is free and counted; a different word in the sentence is a new call; the after-call duplicate rule; double triggers join.
- Guards: `[[ ]]` in HIGHLIGHT, a Latin-letter equivalent, unlabelled lines, a repeated answer.
- Limits and states: the $10 notice once per month, the $20 stop (repeats still served), the month rolling over in UTC, the workspace-limit error, no internet, a missing or rejected key, paused, a site turned off.
- The Notebook: the three orders, search, each filter, Known set and cleared by a new Lookup, the Flag and note, rename, move, the three kinds of delete (cost stays), the Anki file (only unsent Lookups, stable ids), the backup workbook.
- Who may call: a wrong `Origin` or `Host` is refused; the key is never returned.
- Models from other companies: the second outer edge, the OpenAI-style call, is replaced by a fake in the same way. Adding a model, the trial Lookup, an Explain through it, its ledger row and cost (reported and computed), a model without a price being refused, one budget across companies, and an answer without the Explain lines counting as failed.

**Seam 2: the extension in a real browser.** The tests load the unpacked extension into a browser driven by a test tool, open fixture pages, and point the extension at a small fake tray app that plays back recorded streams. They cover:

- Ctrl+click finds the right word, sentence and context on ordinary paragraphs, headings, captions, list items and table cells, and sends them.
- Ctrl+click on a link or a button looks the word up and doesn't follow or press it; on a number, an address, empty space or a Persian word nothing is sent and the click goes through; nothing happens in a text field.
- The panel: streaming text appears, the Expression is highlighted in the page (including a split one), the sentence is not repeated in the panel, Persian is right-to-left and English left-to-right, the page keeps focus, Esc, a click outside and ✕ close it and clear the highlight.
- Placement (right, left, card), dragging, and the remembered position.
- Double-click (off by default; when on, the word is still selected), Dictionary Mode (the 0.7 s rest, Ctrl twice, the shortcuts it must ignore), Pause, a site turned off.
- The one-line states: tray app not running, the $20 stop, no internet, not English, failed with "try again".
- The long-sentence cut.

**Not automated:** the tray icon, the tray menu, where the small window sits by the clock, Windows notifications and starting with Windows. These get a short hand checklist in the ticket that builds them.

**The quality check (real model, on request only).** A script re-runs the Test Set (the 54 reviewed sentences plus about ten new ones for names, foreign words, long sentences and non-English text) against the real model after the prompt additions above. It follows [Quality bar](../v1/issues/12-quality-bar.md) and [Re-test the minimal Explanation](../v1/issues/17-retest-minimal-explanation.md): Claude suggests the run with a one-line reason and its cost, the user says yes, a checker model compares the Persian with the approved answers, and the user sees only answers with a different meaning. The model stays Sonnet 5.5. Test Set sentences never go into the prompt's worked examples.

**Prior art:** the Python scripts in `.scratch/v1/prototypes/meaning-quality-test.prototype/` (the run, re-test, check and judge scripts and their recorded results) are the model for the quality check and a source of recorded answers for the fake. The HTML prototypes are the model for the fixture pages.

## Out of Scope

- Lookups in the Windows readers (Acrobat, Foxit, the Kindle app, Thorium): Milestone 2. This includes OCR, the low-level mouse hook, and the panel and highlight as windows over another program. Decided on 2026-12-05 for that milestone: Word and the other Office programs join the list, and Translation works there too (see ticket [19](issues/19-translate-selected-text.md), Comments).
- The phone, syncing the Notebook, a hosted backend, user accounts, payments, app stores: later milestones. Part 1 only keeps those doors open.
- Browsers other than Chrome and Edge.
- PDFs opened in the browser's built-in viewer, the browser's own pages (settings, the extension store), and text drawn as a picture (scanned pages, some online editors): the extension can't read their text. PDFs are handled in Milestone 2.
- Text inside embedded frames (a page shown inside another page). Top-level page text only; frames can be added later.
- Languages other than English as the text being read; Explanation Languages other than Persian and English.
- Testing the quality of other companies' models: the app lets the reader add them, but only Sonnet 5.5 was checked.
- Dictionary data, pronunciation audio, built-in flashcards, tags or learning stages, sharing the Notebook.
- A way back from the Notebook to the text read (links, page numbers).
- Restoring the Notebook from a backup file. The backup is for safekeeping and for reading in Excel.
- Using selected text as a hint for the Expression.
- Starting the tray app from the extension.
- An installer package, code signing and automatic updates.

## Further Notes

**Choices made while writing this spec** (not settled in a ticket; each is easy to change):

- Ctrl twice always flips Dictionary Mode, even before it was ever switched on from the app, and a short notice on the page says so each time. (Left open in [Main window and settings](../v1/issues/20-main-window-and-settings.md).)
- The main window opens at about 900 × 620, can be resized, and remembers its size and place. (Left open there.)
- The API key is pasted on a first-start page and replaced from the App settings; only its last four characters are ever shown. (Left open there.)
- A "Not this meaning?" click that ends in "no other reading" still marks the first answer rejected: the click is the reader's judgement, and the Lookup joins the Test Set for the next check.
- The panel has a ✕, and uses the same right / left / card placement rule that the Windows test settled, because the user asked for one panel behaviour everywhere.
- The app's windows are web pages inside the tray app (see "The two programs").
- Text inside embedded frames is left out of this milestone.
- Models from other companies get their own "Models" section in the side list, and the Anthropic key row moves there (the approved side list had six items; this makes seven).
- The full backup is an Excel workbook with several sheets rather than one flat table, so that it can hold every answer a Lookup got.

**To verify in the first build** (from [Part 1 architecture](../v1/issues/18-part-1-architecture.md)): how long a sleeping background script takes to wake and whether that eats into the 1.5 s; whether Edge gives the extension the same id from the same key; the real time to first words on a web page.

**Expected numbers:** about $0.0032 per first view and $0.0026 per More, about $5.40 a month at 900 Lookups; first words in about 0.8 s and the first view in about 2.8 s (measured in the re-test, without the local hop).

**Before the first build:** install .NET and make the app's own Anthropic workspace with its $20 limit and $10 email (`STEP-BY-STEP.md`, step D3).
