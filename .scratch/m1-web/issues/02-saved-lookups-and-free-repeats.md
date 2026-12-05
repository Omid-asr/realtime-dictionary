# 02: Lookups are saved, and repeats are free

**What to build:** every Lookup that gets an Explanation is saved in the Notebook under the web page it was read on, its cost is recorded, and looking up the same Expression in the same sentence again shows the saved answer at once without asking Claude. The panel gains a quiet "Saved to Notebook" line. Spec: [Milestone 1](../spec.md), sections "Repeats", "The Notebook's data" and "Cost and limits" (the ledger only).

**Blocked by:** 01 First Lookup, end to end.

**Status:** ready-for-agent

- [ ] A completed Explain saves a Lookup with every field the spec lists, including the exact text sent to the Meaning Engine, the model, the effort and the prompt version.
- [ ] The Lookup belongs to a Reading Source named by the page title, with its website, identified by the page's address without the part after `#` and without tracking parameters. A second Lookup on the same page joins the same Reading Source.
- [ ] Every model call adds one ledger row (time, operation, model, token counts, cost, outcome), also when the call fails.
- [ ] The format guards run before the answer is shown or saved: `[[ ]]` stripped from HIGHLIGHT, an equivalent with Latin letters dropped, unlabelled lines ignored, the last complete answer kept if the model repeats itself.
- [ ] Pointing again at any HIGHLIGHT word of a saved Lookup in the same sentence (same Explanation Language) streams the saved answer with no model call and records a repeat; pointing at another word in that sentence makes a new call.
- [ ] If a new call returns an Expression already saved for that sentence, it is counted as a repeat of that Lookup, not a duplicate; the call's cost stays in the ledger.
- [ ] A second trigger for a request that is still streaming joins it instead of starting a second call.
- [ ] Closing the panel before the answer finishes still saves the Lookup; a failed Lookup is not saved.
- [ ] The extension reports the times to the first words and to the whole first view, and they are stored with the Lookup.
- [ ] Every record has a time-ordered unique id made on the device, created and changed times, its device, a deleted mark and an empty owner field; General exists with its fixed id.
- [ ] The panel shows "Saved to Notebook" once the Lookup is saved.
