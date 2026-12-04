# Notebook model

Type: grilling
Status: open
Blocked by: 01, 02
Map: [Realtime Dictionary v1](../map.md)

## Question

How does the Notebook save and group lookups?

- What a Reading Source is (book, PDF, web page, article, whole website?), and how its name is found on each platform: exact page title in the browser, the cleaned-up window title on Windows (Acrobat, Foxit, Thorium), and an Active Source the user picks when no title arrives (the Kindle app on Windows, and Android).
- What each saved Lookup holds: the Expression, the sentence, the Explanation, the Explanation Language, any Examples opened, the time, and where in the source.
- Duplicates: the same Expression looked up twice, in the same or a different source.
- Reviewing: where on the PC the Notebook is opened, and how it is grouped, sorted and searched.
- Export: CSV and/or Anki.
- What it needs now so it can sync between PC and phone in part 3 without converting old lookups.

Hard to change once data exists: likely an ADR.

Phone facts that bear on the Reading Source: [Check the phone: selection menu, Share and pointing](09-check-phone-selection-menu.md). On the phone, Kindle and ReadEra are read by OCR, which brings no title. Kindle's Share text carries the full title, the author and a short Amazon link to the exact book.
