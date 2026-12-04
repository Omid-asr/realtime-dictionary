# Install the Windows test readers

Type: task
Status: resolved
Blocked by: 01
Map: [Realtime Dictionary v1](../map.md)

## Question

Before the Windows capture test can run, the readers must be on the PC with something open in each:

- Thorium Reader 3.5.1 (the EPUB reader the Windows capture research recommends), with one DRM-free EPUB book;
- the Kindle app ("Amazon Kindle: Reading App" from the Microsoft Store; it replaced Kindle for PC), signed in, with one book downloaded;
- Adobe Acrobat and Foxit PDF Reader, each with one PDF.

HITL where it needs the user (installs and sign-ins); Claude checks what's already installed itself. Record which versions are installed. Also check whether Windows clipboard history (Win+V) is turned on, because the research found every Ctrl+C lookup would land there.

## Comments

- 2026-12-04, checked on this PC: Adobe Acrobat (64-bit) 26.003.22182 and Foxit PDF Reader 2024.2.3.25184 (32-bit) are installed. Thorium and the Kindle app are not. Both can be installed: Thorium 3.5.1 through winget (`EDRLab.Thorium`), the Kindle app from the Microsoft Store (id `9P8JQ0JJSTLL`). Windows clipboard history (Win+V) is **on** (`EnableClipboardHistory = 1`); cloud clipboard isn't set. The only PDFs on the PC are work documents, so test files will come from public-domain books.
- 2026-12-04: **Thorium Reader 3.5.1** installed through winget (installer hash verified). Test book: *The Adventures of Sherlock Holmes* (public domain), saved in `test-books/` at the project root (ignored by git): the EPUB 3 from Project Gutenberg (through the `gutenberg.pglaf.org` mirror; `www.gutenberg.org` didn't connect from this PC, and Standard Ebooks only serves a "download started" page to scripts), and a PDF printed from the same book's Gutenberg web page with headless Edge (selectable text, 1.8 MB). The same book in both formats lets the capture test compare readers on the same sentences.
- 2026-12-04: **Kindle app** ("Amazon Kindle: Reading App") installed from the Microsoft Store through winget: package `AMZNKindle.AmazonKindleReadingApp`, version **1.2.4426.0**, x64. It installed without a Microsoft account sign-in. Waiting on the user to sign in to Amazon and download one book.
- 2026-12-04: the user signed in to the Kindle app and downloaded *Agentic AI Engineering: Building Systems That Reason and Act Autonomously* (its content folder is `LocalState\Classic\Content\B0GSNX6H12_EBOK`). The app's package folder holds an `EBWebView` profile, so **the new Kindle app is built on WebView2 (Chromium)**. With the app open, its window title was just `Kindle`.

## Answer

All four Windows test readers are on the PC and ready for the Windows capture test.

| Reader | Version | Test material |
|---|---|---|
| Adobe Acrobat (64-bit) | 26.003.22182 (already installed) | `test-books/The Adventures of Sherlock Holmes.pdf` |
| Foxit PDF Reader (32-bit) | 2024.2.3.25184 (already installed) | the same PDF |
| Thorium Reader | 3.5.1 (installed through winget) | `test-books/The Adventures of Sherlock Holmes.epub` (DRM-free, Project Gutenberg) |
| Kindle app ("Amazon Kindle: Reading App") | 1.2.4426.0, x64 (installed from the Microsoft Store through winget) | *Agentic AI Engineering: Building Systems That Reason and Act Autonomously*, signed in and downloaded |

- **One book in three formats:** the PDF and the EPUB are the same public-domain book, so Acrobat, Foxit and Thorium can be compared on the same sentences. `test-books/` sits at the project root and is ignored by git.
- **Clipboard history (Win+V) is on** on this PC. Cloud clipboard isn't set. So every Ctrl+C lookup in Acrobat and Foxit will land in Win+V history, as the research warned. The capture test should check this and decide whether it's acceptable.
- **New fact: the Kindle app is built on WebView2 (Chromium).** The Windows capture research assumed OCR only for Kindle, because nothing was known about the new app. Chromium supports UI Automation by default, so the capture test should also try UIA in the Kindle app (if the book is drawn as a picture, UIA will find nothing and OCR stays the method).
- **Title:** with the Kindle app open, the window title was just `Kindle`. Whether it shows the book's title once a book is open is a capture-test item.
