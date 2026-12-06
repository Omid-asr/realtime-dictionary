# Installing Realtime Dictionary

Realtime Dictionary has two parts: the app, which sits by the clock and asks Claude, and the browser extension, which shows the meaning on the page. Both are installed for your Windows user only. No administrator rights are needed.

(Persian: [INSTALL.fa.md](INSTALL.fa.md).)

## What you need

- Windows 10 or 11, and Chrome or Edge.
- The .NET 10 SDK, which builds the app: https://dot.net.
- An Anthropic API key, from the Claude Console (https://platform.claude.com, "API keys"). Set a monthly spend limit there too.

## 1. Install the app

1. Open the project's folder.
2. Double-click `install.cmd`.
   - If Windows says it protected your PC, click **More info**, then **Run anyway**.
3. Wait until the black window says **Installed**. The first time, building the app takes a few minutes.
4. Press any key. The black window closes.
5. The app's main window is open. The first time, it asks for your API key: paste the key into the box.
6. Click **Save the key**.

The app is now in the Start menu and on the desktop as **Realtime Dictionary**, and Windows starts it when you sign in. Its icon is by the clock.

## 2. Add the extension to Chrome

1. Open Chrome.
2. Type `chrome://extensions` in the address bar and press Enter.
3. Turn on **Developer mode**, at the top of the page.
4. Click **Load unpacked**.
5. Choose the folder `extension\src` in the project's folder.
6. Click **Select Folder**.

**Realtime Dictionary** is now in the list. Hold Ctrl and click a word on any web page.

## 3. Add the extension to Edge

1. Open Edge.
2. Type `edge://extensions` in the address bar and press Enter.
3. Turn on **Developer mode**, in the column at the side of the page.
4. Click **Load unpacked**.
5. Choose the same `extension\src` folder.
6. Click **Select Folder**.

Leave the project's folder where it is: both browsers load the extension from it.

## Updating

- **The app:** double-click `install.cmd` again. It closes the running app, puts the new build in its place and starts it. Your Notebook, settings and API key stay as they are.
- **The extension:** on `chrome://extensions` or `edge://extensions`, click the round arrow on **Realtime Dictionary**, then reload the pages you have open.

## Removing

1. In the app's main window, under **App**, turn off **Start with Windows**.
2. Right-click the icon by the clock and click **Exit**.
3. Delete the folder `%LOCALAPPDATA%\Programs\Realtime Dictionary`, and the two **Realtime Dictionary** shortcuts.
4. Remove the extension on `chrome://extensions` and `edge://extensions`.

Your Notebook and your key stay in `%LOCALAPPDATA%\RealtimeDictionary`. Delete that folder too to remove them.
