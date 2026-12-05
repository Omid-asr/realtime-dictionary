# 13: Explanation Language, model and text size

**What to build:** one setting chooses the Explanation Language, Persian or English, and the same setting sets the language of the windows, the tray menu and the notifications. A second setting chooses the Meaning Engine's model (Haiku, Sonnet or Opus; Sonnet by default). A third chooses the panel's text size. Decisions: [Explanation contract](../../v1/issues/11-explanation-contract.md), [Main window and settings](../../v1/issues/20-main-window-and-settings.md).

**Blocked by:** 03 The full panel; 08 Overview and the small window.

**Status:** ready-for-agent

- [ ] The Lookup settings have the Explanation Language, Persian by default. There is no language switch on the panel.
- [ ] With English chosen, the panel shows the pronunciation, the Expression and its kind, the sentence, the meaning in English and the sentence in plain English, with no Persian equivalents, all left-to-right, with English labels ("Example and more", "Not this meaning?", "Saved to Notebook").
- [ ] With English chosen, "Example and more" gives the Example and, only when they matter, the nuance line and the warning.
- [ ] The windows, the tray menu and the notifications follow the same setting; in English they are left-to-right.
- [ ] A Lookup saved in one language is not served as a repeat for the other language.
- [ ] The Lookup settings have the model: Haiku 5.5, Sonnet 5.5 or Opus 5.5, with Sonnet as the default and one line of guidance on cost and quality (see the spec, "The Meaning Engine").
- [ ] After a change of model, the next Explain, More and "Not this meaning?" calls use the chosen model with its own tested setup; the saved answer and the ledger row record the model that served them, and the cost uses that model's prices.
- [ ] A saved Lookup is replayed free whatever model wrote it.
- [ ] The Panel settings have the text size (small, medium, large); the choice shows in the next panel.
