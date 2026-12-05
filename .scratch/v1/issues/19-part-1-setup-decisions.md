# Part 1 setup: the tray app as the backend

Type: grilling
Status: resolved
Blocked by: 18
Map: [Realtime Dictionary v1](../map.md)

## Question

"Part 1 architecture" ([18](18-part-1-architecture.md), [research](../research/part-1-architecture.md)) recommends that the Windows tray app be the backend in part 1: it holds the Meaning Engine, the API key, the Notebook and the cost counter, and the Chrome and Edge extension talks to it through a local address. Three things need the user's decision:

1. **The key on the PC.** Accept the tray app as the part 1 backend, with the API key stored encrypted on the PC? This only works for personal use (flagged); before selling, the engine moves to a hosted backend and the extension doesn't change. The other choice is a hosted backend from day one: more to set up and keep running now, but it follows the map's key rule to the letter.
2. **A spending safety net.** Set up a separate Anthropic workspace for the app, with a $20 monthly limit and an email at $10, on top of the app's own $10 notice and $20 stop?
3. **When the tray app isn't running** (or hasn't started yet after sign-in): is a one-line message in the panel enough, or should the extension be able to start it (this needs native messaging's registry entries)?

The answers decide whether `STEP-BY-STEP.md` moves the .NET install (E1) before the first backend step (D3).

## Comments

**2026-12-05, from [Windows capture test](08-windows-capture-test.md):** the two cheap checks.

- **Listening on `127.0.0.1` raises no Windows Firewall prompt.** A brand-new program that had no firewall rules was tested; it raised no prompt and no rule was added.
- **A single `.exe` starting at sign-in was not tried by hand.** It's the standard per-user Run key or Startup folder (no admin needed), to be checked once part 1 has a real `.exe`.

The test's throwaway tray app also showed that low-level mouse and keyboard hooks, a panel that never takes focus and a status server can live in one tray program.

## Answer

Decided with the user on 2026-12-05 (grilling). The user accepted all three recommendations.

1. **The tray app is the part 1 backend.** It holds the Meaning Engine, the API key (encrypted for the Windows user, on the PC), the Notebook, the cost counter and the settings. The Chrome and Edge extension reaches it at `http://127.0.0.1:<port>`, as [Part 1 architecture](18-part-1-architecture.md) recommends. **Personal use only (flagged):** before selling, the engine moves to a hosted backend that the tray app calls, and the extension doesn't change. A hosted backend from day one was rejected: more to set up and keep running now, for no gain in part 1. Recorded in [ADR 0003](../../../docs/adr/0003-tray-app-is-the-part-1-backend.md).
2. **A spending safety net: yes.** A separate Anthropic workspace just for the app, with a $20 monthly spend limit and an email at $10, on top of the app's own $10 notice and $20 stop. The app's API key is made inside that workspace. Nothing to do now: it is set up with `/wizard` in `STEP-BY-STEP.md` step D3, before the first build. When the workspace limit is hit, the API's error is shown as the same one-line stop as the app's own $20 stop.
3. **When the tray app isn't running, one line in the panel is enough**, in the Explanation Language, for example "The dictionary app isn't running. Open it from the Start menu." The extension does not start the tray app: no native messaging, no registry entries. If this turns out to happen often, starting it from the extension can be added later without changing anything else.

**Effects elsewhere:**

- `STEP-BY-STEP.md`: installing .NET moves into part D as a new step **D3**, together with making the workspace, before the first build. Later steps are renumbered (D3–D7 became D4–D8, E2–E7 became E1–E6). The milestone 1 spec now includes the tray app; milestone 2 adds the Windows readers to it. Trying a build starts the tray app instead of a Node backend.
- [How a lookup starts on the PC](15-how-a-lookup-starts.md): the trigger settings live in the tray app, and the extension keeps a copy.
- Fog graduated: "Settings and where the app lives" became [Main window and settings](20-main-window-and-settings.md). The other open patch (non-English text, selections) was already sharp once Ctrl+click was decided, and became [Lookups on text that isn't an English word](21-not-an-english-word.md).
