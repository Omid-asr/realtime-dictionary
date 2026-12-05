# Realtime Dictionary

Project plan: BUILD-GUIDE.md (overview) and STEP-BY-STEP.md (runbook with a progress checklist).

## .NET on this PC

This PC has no administrator rights. The .NET 10 SDK is installed for the user only, in `%LOCALAPPDATA%\Microsoft\dotnet`. The `dotnet` on the system PATH (`C:\Program Files\dotnet`) is an older install with no SDK and no .NET 10 runtime.

- In agent shells, call `& "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe"`, or put that folder first on `PATH` for the command.
- VS Code terminals in this folder already use it (`.vscode/settings.json`).
- A built `.exe` started outside `dotnet run` finds no .NET 10 runtime unless `DOTNET_ROOT` points at that folder, or the app is published self-contained.

## The two programs

- `tray/`: the tray app (.NET 10, Windows). Run it with `dotnet run --project tray/src/RealtimeDictionary`. Tests: `dotnet test tray`. One test calls the real Claude and costs money; it is skipped unless `RTD_REAL_CLAUDE=1`.
- `extension/`: the Chrome and Edge extension. Plain JavaScript, no build step: the folder to load unpacked is `extension/src`. In `extension/`: `npm run typecheck`, and `npm test` (Playwright, a real browser with the extension loaded). Exit the tray app before `npm test`; the tests put a fake tray app on its ports and refuse to start while the real one answers.
- The Notebook is one SQLite file, `notebook.db`, in the tray app's data folder (`%LOCALAPPDATA%\RealtimeDictionary`), beside the encrypted key. Only the tray app opens it. Its tables are a lasting format; the tray tests check what was saved by reading the file.
- The extension's id is fixed by the `key` in its manifest. The tray app only answers that id (`TrayServer.AllowedOrigins`), and both carry the same list of ports. A test in `tray/` checks that the two still agree.

## API keys

Both keys are in `.env` (ignored by git). Never print a key or put one in a committed file.

- `APP_ANTHROPIC_API_KEY`: the app's own key, in the **Realtime Dictionary** workspace ($20 monthly limit). The value is in single quotes. To get it into the tray app, copy it to the clipboard for the user to paste.
- `ANTHROPIC_API_KEY`: the older key, in another workspace, used by the prototypes.

## Agent skills

### Issue tracker

Issues and specs live as local markdown files under `.scratch/`. See `docs/agents/issue-tracker.md`.

### Triage labels

The five standard labels: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the project root. See `docs/agents/domain.md`.
