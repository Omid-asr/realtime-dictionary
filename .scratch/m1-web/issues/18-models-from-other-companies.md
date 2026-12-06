# 18: Models from other companies

**What to build:** the reader can add models from other companies (OpenAI's ChatGPT models, Google's Gemini, DeepSeek, a gateway such as OpenRouter, or any other company with the same style of API) in the app's settings, and choose any of them as the Meaning Engine's model. Claude's Sonnet stays the default. Every model's cost counts toward the one monthly budget. Spec: [Milestone 1](../spec.md), section "Models from other companies".

**Blocked by:** 13 Explanation Language, model and text size; 16 Cost limits and notices.

**Status:** ready-for-agent

**From 13:** the Model row is built from `models` in `GET /app/api/settings` (`MeaningEngineSetup.Models`). The choice is the setting "model", which holds the model's id (`AppChoices.cs`); an id no longer offered counts as Sonnet 5.5. Each `ModelSetup` carries its tested setup (effort, thinking, refusal fallback), and `Engine.RequestFor` builds Claude's request from it. The ledger already records the model that answered and prices it by that model (`Prices.cs`). New words of the windows need their English in `ENGLISH` (`Pages/language.js`).

**From 16:** the $10 notification and the $20 stop are in `ClaudeAccess` (`ClaudeAccess.cs`). They add up `Notebook.CostOfMonth`, every call in the ledger whatever its model, so another company's calls count once they are in the ledger with their cost. The rest of it is Claude's own: Anthropic's spend limit (`Engine.IsSpendLimit` reads Anthropic's error) and "try again" with no internet, which asks Anthropic's address. A model from another company needs its own reading of its errors: a refused key or no credit is "couldn't explain this" for it, not the stop. No internet (`Engine.IsUnreachable`) is about the connection, not the company, and fits every model.

**From 17:** a library added to the tray app (another company's SDK, say) goes into `THIRD-PARTY-NOTICES.md` with its licence and version, and its licence text into `tray/licenses/` when the licence asks for it to ship; `ThirdPartyNoticesTests` fails until it is. The installed app is one program that carries its own .NET (`tray/install.ps1`), so a library that needs a file of its own beside the program fails only there: try a real build as a trial copy (`tray/install.ps1 -TrialDataFolder <a temporary folder>`, which installs and starts one that runs beside the reader's own copy, out of the extension's reach, and never touches their Notebook or shortcuts). The other companies' keys belong with Anthropic's, encrypted for the Windows user in the data folder, not in the program's folder, so a new install keeps them.

- [ ] The main window's side list has a "Models" section between Lookup and Panel, with each company's key, the models added, and "Add a model". The Anthropic key row lives here instead of the App section.
- [ ] Adding a model: choose a company (OpenAI, Google, DeepSeek, OpenRouter, Other), paste its key once, and pick a model from the list that company's API returns. "Other" asks for a name, an address and a key.
- [ ] After a model is picked, the app runs a one-sentence trial Lookup and shows its answer, its time and its cost; a failed trial says why in plain words (wrong key, no credit, model not found) and the model is not added.
- [ ] The Model row in the Lookup settings lists Claude's three models and every added model; the choice applies from the next model call; Sonnet 5.5 is the default.
- [ ] An Explain, a More and a "Not this meaning?" through an added model stream to the panel, pass the same guards, and are saved with the company and the model that wrote them.
- [ ] An answer without the Explain lines shows "Couldn't explain this, click to try again", saves nothing, and still adds its cost to the ledger.
- [ ] Every call is in the ledger with its company, model, token counts and cost: the cost the reply reports when there is one, otherwise computed from the model's prices.
- [ ] A model with no known price asks the reader for its two prices; without them it can't be chosen.
- [ ] The $10 notice and the $20 stop count all companies together.
- [ ] Every key is stored encrypted for the Windows user, outside the Notebook file, and is never returned by any operation or sent to the extension.
- [ ] The Models section shows, in one line each: that the instructions were checked on Sonnet only; that looked-up sentences are sent to the company whose model is chosen; and a reminder to set a spending limit in each other company's own account.
- [ ] A model, or a company's key with its models, can be removed; if the model in use is removed, the app goes back to Sonnet.
- [ ] The current API documentation of each built-in company was read before building, and anything that differs from the spec is noted in this ticket.
- [ ] Hand check written into this ticket: one real Lookup through at least one other company's model.
