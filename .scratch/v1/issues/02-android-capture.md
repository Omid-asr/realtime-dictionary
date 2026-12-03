# Android capture: Kindle, a PDF app and Chrome

Type: research
Status: resolved
Map: [Realtime Dictionary v1](../map.md)

## Question

On a Samsung Galaxy S23 (One UI, recent Android), for **Kindle**, **Chrome**, and common PDF apps (Samsung's own viewer, Google's PDF viewer, Adobe Acrobat Reader, Xodo, ReadEra, Moon+ Reader, Librera and similar):

- Does the text-selection menu show entries from other apps (Android "Process Text", e.g. Google Translate's "Translate")? Where in the menu (directly, under "⋮", under "More")?
- Does the app support external dictionary apps through intents (the ColorDict / GoldenDict style used by e-readers)?
- Can our app show a floating card over the reader, so the reader stays where it was?
- What arrives with the selection: only the selected text, or also the surrounding sentence? If only the word, what are the realistic ways to get the sentence?
- Does any title or source information arrive (book title, page URL, calling app)? If not, the plan is an **Active Source** the user picks once per reading session.

Then **recommend one PDF app** for the phone: the one that works best with this.

Deliver a per-app table, the PDF app recommendation, and an exact, plain-language checklist the user can follow on the phone for the "Check the phone's selection menu" task.

## Answer

Full findings, with sources, and the 7-part phone checklist for "Check the phone's selection menu": [research/android-capture.md](../research/android-capture.md).

Confidence: **High** means source code or official docs; **Medium** means indirect evidence or several user reports; **Low** means one report.

| App | Our entry in the selection menu (Process Text) | External dictionary apps | What arrives | Confidence |
|---|---|---|---|---|
| Kindle | Probably not: not directly, not under ⋮, not under More | No; Look Up is Amazon's own | Via **Share**: the quote plus "(from Title by Author)" and a link, so we get the selection, the title and the author. Copy works within publisher limits. | Medium (menu); Low–Medium (Share format, one Feb 2025 example) |
| Chrome | Yes, usually under ⋮ | – | Only the selection; the calling app is known (Chrome), but not the URL. Share adds a link to the highlight. | High |
| Samsung Notes (One UI 8.5's default PDF viewer) | Unknown | Unknown | – | Low |
| Google PDF viewer | No | No | – | Medium |
| Acrobat (Android) | No | No | – | Medium |
| Xodo | No (its own Define/Translate) | No | – | Low–Medium |
| ReadEra | Its own button offers "any dictionary or translator" installed | Probably (mechanism undocumented) | Selection | Medium |
| Moon+ Reader | – | Yes (ColorDict/GoldenDict style) | Selection | Medium |
| Librera | Yes | Yes (Process Text, Share, Search, ColorDict) | Only the selection | High |

- **No reader sends the sentence**, and none sends a book title through a dictionary intent. The Active Source plan stands. The card can pre-fill it from the calling app, and Kindle's Share fills it completely.
- **Floating card:** works wherever our entry or Share appears. A see-through dialog leaves the reader visible behind it.
- **PDF app for the phone: ReadEra.** Free, no ads, good with PDFs, and offers installed dictionary apps. Fallback: Librera, the only one confirmed in source code.
- **Getting the sentence:** the realistic way is to select the whole sentence, then tap the unknown word inside our card. In Kindle this goes through Share, which also brings the title. In Chrome, Share plus fetching the page also works. Accessibility services, OCR or our own PDF viewer are for later.

**Top risks:**
- Kindle may have no menu entry at all.
- Kindle's Share format on this phone is unverified.
- One UI may hide third-party entries (one report on a Galaxy S24 Ultra).
- Every lookup costs an extra drag to select the sentence.
- ReadEra's dictionary list may not include our app.
- Android sideloading rules tighten in 2027; USB (ADB) installs stay exempt.
