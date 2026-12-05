# In part 1 the tray app is the backend, and the API key sits encrypted on the PC

The map's rule is that the API key stays on a backend, never inside an app. In part 1 (web pages in Chrome and Edge) that backend is the Windows tray app, not a hosted service: it holds the Meaning Engine, the API key (encrypted for the Windows user), the Notebook in one SQLite file, the cost counter and the settings, and the browser extension streams answers from it at `http://127.0.0.1:<port>`. Part 2 needs the tray app anyway, so part 1 adds one program instead of a program plus a hosting account, deploys, a stored secret and a login. The key never reaches the browser, but it does sit on the user's PC, so this only works for personal use.

## Considered options

- **A hosted backend from day one.** Follows the key rule to the letter, but means more to set up and keep running before the phone needs it (part 3).
- **Native messaging** between the extension and the tray app. Needs registry entries for both browsers and starts a second copy of the helper.
- **Calling Claude from the extension.** Puts the key in the browser; ruled out.

## Consequences

- Before selling, the Meaning Engine moves to a hosted backend and the tray app calls it; the extension doesn't change, because it only ever talks to the tray app.
- The extension works only while the tray app is running. When it isn't, the panel says so in one line; the extension doesn't start it.
- A dedicated Anthropic workspace with a $20 monthly limit (email at $10) caps the damage if the key on the PC ever leaks.
