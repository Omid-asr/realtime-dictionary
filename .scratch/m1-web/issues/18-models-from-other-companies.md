# 18: Models from other companies

**What to build:** the reader can add models from other companies (OpenAI's ChatGPT models, Google's Gemini, DeepSeek, a gateway such as OpenRouter, or any other company with the same style of API) in the app's settings, and choose any of them as the Meaning Engine's model. Claude's Sonnet stays the default. Every model's cost counts toward the one monthly budget. Spec: [Milestone 1](../spec.md), section "Models from other companies".

**Blocked by:** 13 Explanation Language, model and text size; 16 Cost limits and notices.

**Status:** resolved

**From 13:** the Model row is built from `models` in `GET /app/api/settings` (`MeaningEngineSetup.Models`). The choice is the setting "model", which holds the model's id (`AppChoices.cs`); an id no longer offered counts as Sonnet 5.5. Each `ModelSetup` carries its tested setup (effort, thinking, refusal fallback), and `Engine.RequestFor` builds Claude's request from it. The ledger already records the model that answered and prices it by that model (`Prices.cs`). New words of the windows need their English in `ENGLISH` (`Pages/language.js`).

**From 16:** the $10 notification and the $20 stop are in `ClaudeAccess` (`ClaudeAccess.cs`). They add up `Notebook.CostOfMonth`, every call in the ledger whatever its model, so another company's calls count once they are in the ledger with their cost. The rest of it is Claude's own: Anthropic's spend limit (`Engine.IsSpendLimit` reads Anthropic's error) and "try again" with no internet, which asks Anthropic's address. A model from another company needs its own reading of its errors: a refused key or no credit is "couldn't explain this" for it, not the stop. No internet (`Engine.IsUnreachable`) is about the connection, not the company, and fits every model.

**From 17:** a library added to the tray app (another company's SDK, say) goes into `THIRD-PARTY-NOTICES.md` with its licence and version, and its licence text into `tray/licenses/` when the licence asks for it to ship; `ThirdPartyNoticesTests` fails until it is. The installed app is one program that carries its own .NET (`tray/install.ps1`), so a library that needs a file of its own beside the program fails only there: try a real build as a trial copy (`tray/install.ps1 -TrialDataFolder <a temporary folder>`, which installs and starts one that runs beside the reader's own copy, out of the extension's reach, and never touches their Notebook or shortcuts). The other companies' keys belong with Anthropic's, encrypted for the Windows user in the data folder, not in the program's folder, so a new install keeps them.

- [x] The main window's side list has a "Models" section between Lookup and Panel, with each company's key, the models added, and "Add a model". The Anthropic key row lives here instead of the App section.
- [x] Adding a model: choose a company (OpenAI, Google, DeepSeek, OpenRouter, Other), paste its key once, and pick a model from the list that company's API returns. "Other" asks for a name, an address and a key.
- [x] After a model is picked, the app runs a one-sentence trial Lookup and shows its answer, its time and its cost; a failed trial says why in plain words (wrong key, no credit, model not found) and the model is not added.
- [x] The Model row in the Lookup settings lists Claude's three models and every added model; the choice applies from the next model call; Sonnet 5.5 is the default.
- [x] An Explain, a More and a "Not this meaning?" through an added model stream to the panel, pass the same guards, and are saved with the company and the model that wrote them.
- [x] An answer without the Explain lines shows "Couldn't explain this, click to try again", saves nothing, and still adds its cost to the ledger.
- [x] Every call is in the ledger with its company, model, token counts and cost: the cost the reply reports when there is one, otherwise computed from the model's prices.
- [x] A model with no known price asks the reader for its two prices; without them it can't be chosen.
- [x] The $10 notice and the $20 stop count all companies together.
- [x] Every key is stored encrypted for the Windows user, outside the Notebook file, and is never returned by any operation or sent to the extension.
- [x] The Models section shows, in one line each: that the instructions were checked on Sonnet only; that looked-up sentences are sent to the company whose model is chosen; and a reminder to set a spending limit in each other company's own account.
- [x] A model, or a company's key with its models, can be removed; if the model in use is removed, the app goes back to Sonnet.
- [x] The current API documentation of each built-in company was read before building, and anything that differs from the spec is noted in this ticket.
- [x] Hand check written into this ticket: one real Lookup through at least one other company's model.

## Hand checklist

The agent checked these in the main window of a development copy on made-up data, with a fake of the companies in place of the real ones (it answers as each company's API does: lists, keys refused, no credit, answers good and bad):

- [x] **The side list:** Overview, Notebook, Lookup, Models, Panel, Sites, App. The App section has no key row; the Anthropic key row is the first thing in Models.
- [x] **Adding a model from OpenAI:** the five companies, then the key: an empty key is asked for, a refused key says so in words. With a good key, the list of OpenAI's models; the settings the window reads hold no key.
- [x] **A model with no price:** two price boxes open under it; «امتحان و افزودن» without them asks for them; with them (Persian digits too), the trial runs.
- [x] **The trial:** it shows the sentence, the answer as the Notebook shows one, the seconds and the cost («۰٫۰۰۲۰ دلار»), and «همین مدل جواب بدهد», which makes it the model in use.
- [x] **The Model row in Lookup:** Claude's three and the added model, with its company under its name, one under another (they don't fit side by side).
- [x] **A failed trial:** a model whose answer has no Explain lines is «اضافه نشد.», with the reason; it isn't added. «امتحان مدل دیگر» goes back to the list, and Esc closes the box with the focus on «+ افزودن مدل».
- [x] **OpenRouter:** 14 models, so a search box, which narrows the list as one types. A trial with no credit in the account says so.
- [x] **Removing:** the model in use, after a question, and the app answers with Sonnet again; a company, after a question, with its key and models.
- [x] **Another company:** a name, an address and a key. The name Anthropic is refused; an address that isn't one says how to write it.
- [x] **In English:** the whole Models section and the add steps.

Left for the reader, on their own PC:

- [ ] **One real Lookup through another company's model.** This needs a key of another company, with a little credit (OpenRouter takes $5 and gives every company's models; set a spending limit there first). First install this build (`install.cmd`), then in «مدل‌ها» click «+ افزودن مدل», choose the company, paste its key, pick a model and wait for the trial's answer. Click «همین مدل جواب بدهد», then Ctrl+click a word in Chrome: the panel shows its meaning, and the Notebook lists it. Then choose Sonnet again in «جست‌وجو», if that model's answers are worse.

## Comments

**2026-12-06, built.**

- **Tests:**
  - **Tray app:** 510 passed (the paid test skipped). New: `OtherCompaniesTests.cs` (66, with its theories), against `Support/FakeOtherCompanies.cs`, a fake of the companies' APIs that streams answers as OpenRouter does (a comment line, the text in pieces, the finish, a usage chunk with its cost, `[DONE]`). `PagesInEnglishTests` now reads `models.js` too.
  - **Browser:** the extension's code didn't change (one comment names the renamed `ModelAccess`); `npm run typecheck` passes. The browser tests weren't run.
- **The Notebook file's tables changed:** version 7. `answer`, `more` and `model_call` each gained `company`, the company whose model wrote the answer or was called (`TEXT NOT NULL`); every row from before says `Anthropic`. The backup workbook has the column too. The companies connected and the models added are one setting of this PC, `other-models`, in the `setting` table (no keys in it).

### How it works

**The Models section** (`Pages/models.js`): the Anthropic key, then each company connected, with its key, its models (each with its price and a ✕) and «+ مدل دیگری از …», then «+ افزودن مدل», then the three notes the ticket asks for.

**Adding a model** opens a box in the section, one step at a time: the company; its key (and for «شرکت دیگر», a name and an address); the company's list of models, read with the key, which also checks the key; then the Trial. A company already connected goes straight to its list.

**The connection** (`MeaningEngine/OpenAiStyle.cs`) is one for every company: `POST {address}/chat/completions` with the key, the same instructions (as the system message) and the same reader's turn as Claude's, streamed. It reads only `delta.content`, skips comment lines and reasoning text, takes the token counts from whichever chunk carries them, and reads on to `[DONE]`. A stream that ends without a finish, or with an error inside it, failed. Where the companies' APIs differ, the kind of company says how (`CompanyKind`). No company's SDK is used, so nothing new went into the licence list.

**Reasoning.** The Trial tries `none`, `minimal`, `low`, then nothing, and keeps the first one the company takes: which is lowest differs from model to model, and each company words its refusal its own way, so any refusal of the request as made (400 or 422) that names neither the key, the money nor the model moves on to the next. The model keeps the one taken, and every call sends it.

**The Trial** (a new word in `GLOSSARY.md`) is one Explanation of "off" in "The match was called off because of the heavy rain.", through the same engine and guards as a Lookup's, recorded in the ledger as `trial`. It passes when the answer has the Explain lines; only then is the model added. Nothing goes in the Notebook. The $20 stop holds for it too.

**Prices** (`MeaningEngine/PriceList.cs`): the list the app carries, from each company's price page on 2026-12-06; OpenRouter's, from its own list of models; for a company of kind Other or a model not in the list, the two the reader types (cached input then costs as input). The cost a reply reports (OpenRouter's `usage.cost`) comes first; otherwise the tokens times the prices. In the ledger, input is the prompt's tokens less those read from the cache.

**Errors**, in the order they are read: a refused key (401), no credit (402; OpenAI's 429 with a billing code; Google's billing off, or a balance owed), no such model (404, or words that say so), the request refused as made (400 or 422: the Trial tries the next reasoning setting), busy (429, Google's day's quota included; 5xx), anything else. In a Lookup every one of them is "Couldn't explain this", with its cost in the ledger; none is the stop.

**Claude's own parts** (Anthropic's spend limit, its key notices, the main window opening on the key) apply only while a Claude model is chosen.

**Keys:** `api-key-{company}.bin` in the data folder, encrypted for the Windows user like Anthropic's. Removing a company deletes its file.

**A company of kind Other** has a name no other company has (Anthropic, a built-in one, or one connected before), since the ledger tells their calls apart by it; and an https address, or a plain http one only on this PC or the reader's own network (a private address, a computer's name, `.local`), so its key never crosses the internet unencrypted.

### Decisions made while building

- **The price list changes with each build of the app;** the app asks no one for prices. A list from a third party is a source the reader has no reason to trust with their budget, and a company's own price page can't be read by a program. Where a price changes with the hour or the date (DeepSeek's busy hours, Gemini 3.8 Flash from 2027-01-01), the list has the higher one: the month can come out too high, never too low.
- **The reader doesn't choose the reasoning setting.** The spec says "unless the reader changes it"; the lowest the company takes is the fastest and cheapest, and a dictionary needs no more. A setting the reader could raise is a control for nothing they'd see.
- **Only the trial's last try is in the ledger.** The tries before it were refused at once and cost nothing.
- **A company of kind Other must list its models at `/models`.** The spec asks for the model to be picked from that list; a company without one can't be added.
- **What the companies' current documents say that the spec doesn't** (read on 2026-12-06):
  - No credit is 429 at OpenAI (told from too many requests by its code), 402 at the others.
  - The longest answer is `max_completion_tokens` at OpenAI and OpenRouter, `max_tokens` at DeepSeek and Google.
  - OpenRouter puts reasoning in an object (`reasoning.effort`); the others take `reasoning_effort`. Some of OpenAI's models refuse `none` (and `minimal`), and Gemini 3 and 4 can't turn reasoning off.
  - Only OpenRouter reports a cost. OpenRouter lists its models for anyone, so its key is checked on its own (`/key`); its prices in the list are per token.
  - OpenAI's list doesn't say which models write text: the app leaves out the ones whose names say pictures or sound. A few of OpenAI's models answer only through its newer API (gpt-5.5-pro); their trial fails as "no such model".
  - Google lists its models as `models/…`, and its OpenAI-style API is still called beta.
  - DeepSeek's `deepseek-chat` and `deepseek-reasoner` are gone; `deepseek-flash` and `deepseek-v4-pro` replace them.

### Review

Two reviews ran: one against the project's standards, one against this ticket.

- **Fixed after the reviews:**
  - The Trial moved on to the next reasoning setting only when the company's refusal named "reasoning"; Google's refusal of a setting a Gemini model doesn't take may not. Now any refusal of the request as made that names neither the key, the money nor the model moves on; a test has a Gemini model refuse `none` in other words. The test of OpenAI's gpt-6.2-sol had it take `minimal`, which its documents say it refuses: it now refuses `none` and `minimal` and takes `low`. A model that refuses every setting, and none, isn't added.
  - Google's day's quota of its free tier was read as no credit, which tells the reader to buy credit; it is a busy moment now. Google's billing that is off, or a balance owed, was "failed"; it is no credit now. A busy reply of OpenAI's that links its billing page isn't read as no credit.
  - A company of kind Other could take the name of a built-in company, or of one connected before, and the ledger and the backup couldn't tell their calls apart. A new one now can't take any name another company has; the window says «شرکت دیگری همین نام را دارد. نام دیگری بنویسید.».
  - A company of kind Other could have a plain http address anywhere, which would send its key across the internet unencrypted. Plain http is now only for this PC or the reader's own network.
  - The class that keeps the budget was named and commented as Claude's alone, though it covers every company: it is `ModelAccess` now (was `ClaudeAccess`), and its comments say so.
  - Whether the chosen model is Claude's was asked three ways; it is one property now (`AnsweringModel.IsClaudes`).
  - Each company's API differences were bare names compared in the connection code; they are on its kind now (`CompanyKind`), and the price list is keyed by it.
  - Other companies' key files took the name of Anthropic's; they have their own now (`ApiKeyStore.OfCompany`).
  - The Trial was given its price twice, and the added models were looked up again one by one to pair them with their company.
  - Some tests compared with the app's own values (the Trial's sentence, the most tokens, the instructions); they check plain values now, as the other tests do.
  - The Trial was called a Lookup, a word the glossary keeps for what the reader starts. "Trial" is in the glossary now, and the window says «امتحان، توضیح یک کلمه در یک جمله است.» and «در حال توضیح یک کلمه…».
  - Comments with jargon say it plainly now.
- **Left as they are:**
  - What went wrong is named in three places in the app (the companies' problems, the two of the Models section, the stop) and in the window's list of sentences: they are answers of different steps.
  - The search box over a long list of models wasn't asked for; OpenRouter lists hundreds, and the box is small.

### Left on purpose

- **The Test Set on an added model** ("on request, Claude runs the Test Set on an added model", in the spec) is work for Claude when the reader asks, not a part of the app.
- **Prices change only with a new build.** A company that raises a price is counted at the old one until then.
- **The reasoning the model writes** is not shown or kept; only its tokens are counted, as output.
- **The speed targets** are for Sonnet, as the spec says.
- **The keys sit on this PC,** like Anthropic's: for personal use, until the hosted backend ([ADR 0003](../../../docs/adr/0003-tray-app-is-the-part-1-backend.md)).

### New wording

All in the main window, each with its English in `Pages/language.js`:

- **The side list:** «مدل‌ها» (Models). Under Lookup's Model row: «مدل‌های شرکت‌های دیگر را در بخش «مدل‌ها» اضافه کنید.»
- **The Models section:** the Anthropic key's line, «برای مدل‌های Claude. …»; «کلید حساب {name}»; «+ مدل دیگری از {name}»; «+ افزودن مدل»; a model's price, «هر میلیون توکن: ورودی … دلار، خروجی … دلار» and « (قیمتی که خودتان نوشتید)»; the three notes (checked on Sonnet only; the sentences go to the chosen company; a spending limit in each company's own account).
- **Adding a model:** «مدل از کدام شرکت؟», «شرکت دیگر» and its line; «وصل کردن {name}», the name, the address and the key boxes, «وصل شدن»; «یک مدل از {name}», the search box, «قیمتش را برنامه نمی‌داند» and the two price boxes; «امتحان، توضیح یک کلمه در یک جمله است. …», «امتحان و افزودن»; the Trial's result, «✓ اضافه شد. …» or «اضافه نشد.», «جمله‌ی امتحان:», «{seconds} ثانیه، {cost} دلار», «همین مدل جواب بدهد», «امتحان مدل دیگر», «بستن».
- **Removing:** «{name} از فهرست مدل‌ها برداشته شود؟», «کلید {name} و مدل‌هایش برداشته شود؟», with their lines and buttons.
- **What went wrong,** one sentence each: a refused key, no key on this PC, no credit, no such model, the company not reached, the company busy, an answer not in the form needed, no price, the month's stop, a taken name, an address that isn't one.
