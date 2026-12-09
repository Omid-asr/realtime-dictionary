# Realtime Dictionary

A dictionary for reading English on Windows. Hold Ctrl and click a word, and a small panel by the text explains it in English or Persian, in the meaning it has in that sentence. It recognises idioms, phrasal verbs and other multi-word expressions, not only single words. Select a passage and Ctrl+click it to get its translation.

Every lookup is saved in a Notebook on your PC, under the title of the book or web page, to review later.

## Where it works

- **Web pages** in Chrome and Edge, through the browser extension.
- **Windows reading apps:** Adobe Acrobat, Foxit PDF Reader, Thorium (EPUB), the Kindle app and Microsoft Word.
- **Text that can't be copied** (a locked PDF, a scanned page, a picture): hold Ctrl and drag a box around it, and the text in the box is read off the screen and translated. In the Kindle app, this is how a passage is translated.

## What you need

- Windows 10 or 11.
- Your own Anthropic API key. The explanations come from Claude, and you pay Anthropic for what you use; set a monthly spend limit in the Claude Console. The key stays on your PC, encrypted for your Windows user.
- The .NET 10 SDK, to build the app.

## Install

See [INSTALL.md](INSTALL.md) (Persian: [INSTALL.fa.md](INSTALL.fa.md)). No administrator rights are needed.

## Use

A guide to everyday use, in Persian: [USAGE.fa.md](USAGE.fa.md).

## The project

- `tray/`: the Windows app (.NET 10) that sits by the clock, asks Claude, and keeps the Notebook.
- `extension/`: the Chrome and Edge extension (plain JavaScript).
- `BUILD-GUIDE.md`, `STEP-BY-STEP.md`, `.scratch/`: how it was planned and built, ticket by ticket.

## Licence

MIT: see [LICENSE](LICENSE). The parts it is made of, and their licences, are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

This is a personal project. It has been used and tested on one PC; the app isn't signed, so Windows warns about an unknown publisher when it is installed.
