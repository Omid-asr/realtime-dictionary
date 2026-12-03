# Prior art: what existing pop-up dictionaries teach us

Research for ticket [03-prior-art](../issues/03-prior-art.md). Checked on 2026-12-03.

**How to read this.** Each claim links to its source. The labels show what kind of source it is:
- **[docs]**: the product's own site, help pages or store listing.
- **[code]**: the product's own source code or issue tracker. This applies to the open-source products, GoldenDict-ng and Yomitan.
- **[user report]**: a review, a forum post or an issue opened by a user. These are individual opinions, not measured facts.
- **[press]**: a news or blog write-up.

The goal is lessons to copy or avoid, not full product reviews. The "copy this / avoid this" lists are at the end.

---

## At a glance

| Product | How a Lookup starts | Popup | Multi-word Expressions | Saving and review |
|---|---|---|---|---|
| GoldenDict-ng (Windows desktop) | Watches the clipboard, or Ctrl+C+C | Frameless card next to the cursor. Hides when the mouse leaves it. Can be pinned. | Only what you select | History and Favorites folders. Optional Anki card. No sentence or source saved. |
| Lingoes (Windows desktop, old) | Point at a word and press a hotkey, or select text | Small window at the cursor | Only what you select | Not documented |
| ABBYY Lingvo (Windows desktop, old) | Ctrl+C+C, or hover in x6 | Main window (v8) or a small pop-up (x6) | Only what you select | Lingvo Tutor: a word list with scheduled lessons |
| Yomitan (browser extension) | Hold Shift and hover. On phones, tap. | Card below the text. Pop-ups can open inside pop-ups. Esc closes it. | Longest dictionary match. Has English phrasal-verb rules. | Sends cards to Anki with the sentence, page title and URL |
| Readlang (web reader) | Turn it on per page, then click a word or drag across a phrase | Translation shown in place | You drag across the phrase (up to 12 words) | Every translation becomes a flashcard with its sentence |
| Language Reactor (Netflix/YouTube) | Click a word. Right-click saves it. | Dictionary panel | Phrases saved by starring a subtitle | Saved items with context, learning stage and tags. Exports to Anki, CSV and JSON. |
| LingQ (reader) | Click a word | Side panel with suggested meanings | You drag across a phrase (up to 8 words) | Each LingQ is saved with the phrase it came from. Reviewed by spaced repetition. |
| Kindle (device and apps) | Press and hold a word | Swipeable cards: dictionary, Wikipedia, translation | Not documented. Word Wise guesses which meaning fits. | Vocabulary Builder saves each word with its sentence and book |
| Google Translate Tap to Translate (Android) | Copy text, then tap a floating icon | Floating bubble | Translates the whole selection | History and starred translations |
| Mate Translate (browser, Mac, iOS) | Button next to the selection, Shift+T, double-click if turned on, or right-click | Tooltip that closes when you click outside it | Translates the whole selection. AI mode adds idiom notes. | Phrasebook lists that sync across devices |
| DeepL (Windows app and browser extension) | Ctrl+C+C, or a floating icon | Small window on top | Translates the whole selection | Not in the help pages we read |
| Google Dictionary extension (close equivalent) | Double-click | Small bubble | Single words | Optional history, downloadable as CSV |

---

## Product notes

### GoldenDict-ng (open-source desktop dictionary)
- **Trigger.** The scan popup opens "when copying text" once clipboard monitoring is on ([docs](https://xiaoyifang.github.io/goldendict-ng/ui_popup/)). A global hotkey "to translate a word from clipboard" defaults to Ctrl+C+C ([code: preferences.ui](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/ui/preferences.ui), [config.cc](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/config.cc)). Selection tracking works only on Linux ([docs](https://xiaoyifang.github.io/goldendict-ng/ui_popup/)).
- **Avoiding accidental popups.** Several settings help ([code: preferences.ui](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/ui/preferences.ui)):
  - "Only track selection when all selected keys are kept pressed" (Alt, Ctrl, Shift or Win).
  - "Show scan flag when word is selected": a small flag appears first, and the popup opens only when you click it. The flag hides itself after 1 second ([code: scanflag.cc](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/ui/scanflag.cc)).
  - "Ignore GoldenDict's own selection and clipboard changes".
- **Word-under-cursor on Windows was dropped.** The maintainer removed it on purpose and pointed users to Ctrl+C+C, clipboard tracking or an outside OCR tool instead ([code: issue #130](https://github.com/xiaoyifang/goldendict-ng/issues/130)). The docs now say the "legacy technique is outdated and not cross-platform compatible" ([docs](https://xiaoyifang.github.io/goldendict-ng/howto/ocr/)).
- **Ctrl+C+C broke normal copying.** With the hotkey on, plain Ctrl+C sometimes stopped working on Windows unless GoldenDict ran as administrator ([code: issue #2095](https://github.com/xiaoyifang/goldendict-ng/issues/2095)). The November 2026 fix uses a low-level keyboard hook. The first Ctrl+C reaches the reader app untouched. Only a second C within 500 ms is held back and opens the popup ([code: PR #3142](https://github.com/xiaoyifang/goldendict-ng/pull/3142)).
- **Popup.** Unpinned, it is a frameless, always-on-top tool window ([code: scanpopup.cc](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/ui/scanpopup.cc)):
  - It appears 4 px right of and 15 px below the cursor, and flips side near a screen edge.
  - It hides 400 ms after the mouse leaves it, unless it is pinned.
  - **It takes focus** (`activateWindow()`) when opened from the clipboard. That pulls the keyboard away from the reader app.
  - The pin turns it into a normal window that can be moved and resized, and it remembers its place ([code: toolbar](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/ui/scanpopup_toolbar.ui)).
  - Esc closes it ([docs](https://xiaoyifang.github.io/goldendict-ng/ui_shortcuts/)).
- **Saving.** An optional history keeps up to a set number of entries, 500 by default ([code: preferences.ui](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/ui/preferences.ui), [config.cc](https://github.com/xiaoyifang/goldendict-ng/blob/staged/src/config.cc)). Favorites are saved by hand with the star or Ctrl+E, sorted into nested folders, and exported as text or XML ([docs](https://xiaoyifang.github.io/goldendict-ng/ui_favorites/)). An Anki card holds the word, the definition and an optional "sentence" ([docs](https://xiaoyifang.github.io/goldendict-ng/topic_anki/)). Neither history nor favorites record where the word was read.

### Lingoes (old freeware desktop dictionary)
- **Trigger.** The "cursor translator" works like this: point at text, then press a hotkey (Shift, or Ctrl plus the right mouse button). It also has a "translate selected text" mode ([docs](http://lingoes.net/en/translator/index.html)).
- **Lesson.** Some apps "use special text rendering technique so that Lingoes cannot capture text". Lingoes needed a separate plugin for each of Chrome, Firefox, 360 Browser and Adobe Acrobat ([docs](http://lingoes.net/en/translator/plugins.htm)). The newest Chrome capture extension listed is v3.2 from 2018-03-12 ([docs](http://lingoes.net/en/translator/plugins_chrome.htm)). Word-under-cursor capture needs constant per-app upkeep, and these plugins look abandoned.

### ABBYY Lingvo (old commercial desktop dictionary)
- **Trigger.** In Lingvo 8, you select text in any app and press CTRL+C+C or CTRL+INS+INS ("Magic Keys"). The full main window opens. The options let you turn the Magic Keys off, keep only one combination, or block them when Lingvo isn't running ([docs: Lingvo 8 help, mirrored copy](https://documentation.help/ABBYY-Lingvo8/G_translate_fromText.htm)). Lingvo is where the Ctrl+C+C habit comes from.
- **x6 (2014).** You put the mouse pointer over a word and a "small pop-up window" shows its translations. Lingvo Tutor builds a word list "including words from pop-up translations", with lesson scheduling ([press release](https://prnewswire.com/news-releases/abbyy-releases-lingvo-x6-with-near-instant-results-272691201.html)).

### Yomitan (open-source browser extension, the reference for learner pop-ups)
- **Trigger.** The default is to hold Shift and move the mouse over a word. Ctrl, Alt or "No Key" can replace Shift, and "No Key" opens a popup on every word. On phones, you touch the word ([docs](https://yomitan.wiki/getting-started/)). The default inputs also ignore scanning while the left mouse button is held ([code: options schema](https://github.com/yomidevs/yomitan/blob/master/ext/data/schemas/options-schema.json)).
- **Accidental popups (user reports).** Users get "random popups" while typing with Shift ([issue #2513](https://github.com/yomidevs/yomitan/issues/2513)) and ask for a site exclusion list ([issue #2447](https://github.com/yomidevs/yomitan/issues/2447), still open). Scanning while typing in text boxes was later blocked ([issue #958](https://github.com/yomidevs/yomitan/issues/958)).
- **Multi-word Expressions.** It scans up to 16 characters from the cursor and shows the longest dictionary match. The matched text is highlighted on the page (`selectText`) ([code: options schema](https://github.com/yomidevs/yomitan/blob/master/ext/data/schemas/options-schema.json)). English has phrasal-verb rules, including an "interposed object" rule ([code: english-transforms.js](https://github.com/yomidevs/yomitan/blob/master/ext/js/language/en/english-transforms.js), [PR #1179](https://github.com/yomidevs/yomitan/pull/1179)). So "turned it down" finds "turn down".
- **Popup.** These are the defaults ([code: options schema](https://github.com/yomidevs/yomitan/blob/master/ext/data/schemas/options-schema.json)):
  - 400×250 px, placed below the text.
  - Its theme follows the page's own theme.
  - Up to 32 results.
  - Words inside the popup can be looked up in turn, up to 10 popups deep.
  - Esc closes it. Alt+E or Alt+R adds a card.
  - It does not hide when the cursor leaves it, unless you turn that on.

  One user asked for it to close when Shift is released ([issue #1882](https://github.com/yomidevs/yomitan/issues/1882)). The Add button is now disabled for 2.5 s after a click, to stop double-clicks creating duplicate cards ([PR #2279](https://github.com/yomidevs/yomitan/pull/2279)).
- **Saving.** Clicking Add sends a card to Anki ([docs](https://yomitan.wiki/getting-started/)). A card can include `{sentence}`, the sentence split around the word as `{cloze-prefix}`/`{cloze-body}`/`{cloze-suffix}`, `{document-title}`, `{url}` and a screenshot. A duplicate check marks words already saved ([docs](https://yomitan.wiki/anki/)).
- **PDFs.** Yomitan "may not work on PDFs", so it ships its own PDF viewer ([docs](https://yomitan.wiki/advanced/)).

### Readlang (web reader for language learners)
- **Trigger.** On a web page you first click the "R" button to switch Readlang on. Then you "click on any word, or drag across any phrase to translate" ([docs: store listing](https://chromewebstore.google.com/detail/readlang-web-reader/odpdkefpnfejbfnmdilmfhephfffmfoh)). Nothing pops up until you turn it on for that page.
- **Explanations.** It offers AI context explanations of a word in its sentence, 10 a day on the free plan ([docs](https://readlang.com/)).
- **Saving and review.** Every translated word becomes a flashcard. A card shows the original sentence with the word underlined or blanked out. Reviews use spaced repetition "inspired by SuperMemo 2", with four recall grades, and a Delete button for words not worth keeping ([docs: help forum](https://forum.readlang.com/t/learn-words-with-flashcards/54)). Paid accounts can practice or export the cards from one book ([docs](https://readlang.com/)).
- **Complaints:**
  - Phrases are capped at 12 words. The developer says the design assumes short translations ([user report + staff reply](https://forum.readlang.com/t/why-12-word-per-phrase/2569)).
  - The saved sentence is sometimes cut off, or turns into a huge run-on block when the text has no sentence breaks. In November 2025 the cap became 300 words ([user report + staff reply](https://forum.readlang.com/t/the-context-of-a-word-is-sometimes-cut-off-if-the-sentence-is-very-long/4704)).
  - Users want to "choose which translation suits the context best" ([user report](https://forum.readlang.com/t/reflecting-on-improvements-translations-general-ux/618)).

### Language Reactor (subtitles and text, browser extension)
- **Trigger and popup.** "Click a word for its definition. Right-click to save it." Its own help warns that machine translations "show literal meaning" and that human translations "better handle idioms and expressions" ([docs](https://www.languagereactor.com/help/basic)).
- **Saving.** There are three kinds of saved item: a phrase (a starred subtitle), a word with context, and a word without context. The help says "it is more desirable to save a word with an example" ([docs](https://languagereactor.com/help/export)). The JSON export is a useful model to borrow ([docs](https://languagereactor.com/help/export)). Each item carries:
  - its context, with the word's position in it;
  - a reference to the source (title, URL, timestamps);
  - a `learningStage` (`LEARNING` / `KNOWN` / `SKIPPED`);
  - `tags`, and a modified time.
- **Complaints.** An exported card can leave the word itself out ([user report, Nov 2024](https://forum.languagelearningwithnetflix.com/t/how-do-i-export-saved-words-actually-including-the-words/24938)). The help itself says the CSV export "hasn't been reviewed in a while" ([docs](https://languagereactor.com/help/export)).

### LingQ (reader and vocabulary tracker)
- **Trigger and Expressions.** New words show in blue. Choosing a meaning turns a word into a yellow "LingQ". You can make phrase LingQs of up to 8 words by "tapping and dragging", and they show in orange ([docs](https://www.lingq.com/en/ios-app-support/)). The chosen meaning is saved "along with the phrase where you first found the word" ([docs](https://lingq-support.groovehq.com/help/how-do-i-create-lingqs)).
- **Review.** Spaced repetition. A term moves up a status level after two correct answers in a session ([docs](https://www.lingq.com/en/ios-app-support/)).
- **Biggest complaint.** "As you page, all words you have left blue will be considered known" ([docs](https://www.lingq.com/en/ios-app-support/)). Users say this silently fills their known list with words they don't know. They ask for it to be off by default, and note the setting is stored per device ([user reports, 2023](https://forum.lingq.com/t/paging-moves-to-known-should-be-set-to-off-by-default/75364)). Finishing a lesson does the same thing by accident ([user report](https://forum.lingq.com/t/very-often-i-accidentally-add-new-words-that-i-dont-actually-yet-know-due-to-accidentally-clicking-finish-lesson-button/226355)).

### Kindle: dictionary, Word Wise, Vocabulary Builder
- **Trigger and popup.** You press and hold a word, and a card shows its definition. Smart Lookup adds X-Ray, Wikipedia and Bing Translate cards; you swipe between them ([docs: Kindle User's Guide, 2nd ed.](https://images-na.ssl-images-amazon.com/images/I/91r6awkZtRS.pdf)).
- **Choosing the right meaning.** Word Wise puts short hints above hard words. When a word has several possible meanings, it shows "our best guess", and tapping it lets you pick the meaning "most helpful in the given sentence" ([docs: same guide](https://images-na.ssl-images-amazon.com/images/I/91r6awkZtRS.pdf)).
- **Saving and review.** "Words you look up in the dictionary are automatically added to Vocabulary Builder." You can browse by word or by book, see a usage example, and use flashcards with a learning/mastered count. One switch turns saving off ([docs: same guide](https://images-na.ssl-images-amazon.com/images/I/91r6awkZtRS.pdf)). Amazon began removing the Flashcards feature in 2024. Vocabulary Builder stayed, so looked-up words can still be reviewed ([press](https://blog.the-ebook-reader.com/2024/09/06/amazon-removing-kindle-flashcards-feature/)).
- **Data model.** Open-source exporters read the device's `vocab.db` ([code: third-party exporter](https://github.com/wzyboy/kindle_vocab_anki/blob/master/convert_vocab.py)). Its shape is a good model for the Notebook:
  - `WORDS` holds each word and its stem.
  - Each word links to many `LOOKUPS`, and each Lookup stores the `usage` sentence and a timestamp.
  - Each Lookup links to `BOOK_INFO`, which holds the book title.

  The definition shown is not stored, so exporters have to pull it from a separate dictionary file.
- **Complaints.** With about 2,000 saved words, lookups slowed down, and there was no way to mass-delete ([user report](https://www.amazonforum.com/s/question/0D54P00006zJbtySAC/vocabulary-builder-stalling-kindle-paperwhite)). There is no official export, which is why third-party tools read `vocab.db` straight off the device ([code: exporter above](https://github.com/wzyboy/kindle_vocab_anki)).

### Google Translate "Tap to Translate" (Android)
- **Trigger.** You highlight text and tap Copy, then tap the Translate icon that appears. On Android 10 and later you also tap Paste. Text is sent "only after you tap Google Translate". To get rid of the bubble you drag it to the bottom of the screen. Pixel 6 and newer phones have an "always show floating icon" option ([docs](https://support.google.com/translate/answer/6350658?hl=en)).
- **Why it works that way.** Since Android 10, an app that isn't in focus (and isn't the keyboard) can't read the clipboard ([docs: Android](https://developer.android.com/about/versions/10/privacy/changes)). Watching the clipboard is therefore not a workable trigger on a phone.
- **Complaints (2019).** After an update the bubble stayed on screen. One user wrote it "remains on screen with seemingly no way to get rid of it" ([press, quoting user reports](https://piunikaweb.com/2019/09/13/google-translate-update-to-v6-2-fixes-tap-to-translate-on-android-10-but-brings-another-annoying-bug); [press](https://9to5google.com/2019/09/11/google-translate-6-2-apk-insight-teardown/)).
- **Saving.** History syncs only when you're signed in with Web & App Activity on ([docs](https://support.google.com/translate/answer/6142480?hl=en)). The sentence around the text and the app it came from are not mentioned.

### Mate Translate (browser extension, Mac, iOS; no Windows app)
- **Triggers** ([docs, updated 2026-09-06](https://matetranslate.com/en/help/translate-selected-text-on-any-web-page)):
  - A floating button appears next to the selection for 2 seconds; clicking it opens the translation. It can be switched off.
  - Shift+T, which can be changed.
  - Double-click, which is **"off by default because double-click is also how you select words"**.
  - The right-click menu.
- **PDFs.** In Chrome's built-in PDF viewer only the right-click route works ([docs, same page](https://matetranslate.com/en/help/translate-selected-text-on-any-web-page)).
- **Popup.** A tooltip with the translation, up to three synonyms, pronunciation, Copy and Save. Clicking outside closes it ([docs, same page](https://matetranslate.com/en/help/translate-selected-text-on-any-web-page)). The home page promises "the panel closes itself". Its AI mode adds usage notes and handles slang and idioms ([docs](https://matetranslate.com/en)).
- **Saving.** The Phrasebook holds named lists ("Lisbon trip", "work German") and syncs across devices ([docs](https://matetranslate.com/en)).

### DeepL (Windows app and browser extension)
- **Trigger.** You select text and press Ctrl+C+C, or click the floating DeepL icon. The result appears "in a small window on top of the app you're using". You can choose a small floating window or the full app, and you can hide the floating icon ([docs](https://support.deepl.com/hc/en-us/articles/360020613059-Use-DeepL-shortcuts-for-desktop-apps)).
- **Privacy rule worth copying.** A plain Ctrl+C sends nothing to DeepL. Text is sent only on Ctrl+C+C ([docs, same page](https://support.deepl.com/hc/en-us/articles/360020613059-Use-DeepL-shortcuts-for-desktop-apps)).
- **Per-site off switch.** In the browser extension, you hover the floating icon and choose "Turn off", then pick "current site or all sites". Settings lists the blocked sites as "Never show…" entries, which you can remove ([docs](https://support.deepl.com/hc/en-us/articles/4407573357330)).

### Close equivalent: Google Dictionary (by Google) extension
- You double-click a word to see "its definition in a small pop-up bubble". If you opt in, it stores "a history of all your looked-up words and their definitions", which you can download as CSV or let other extensions read ([docs: store listing](https://chromewebstore.google.com/detail/google-dictionary-by-goog/mgijmajocgfcbeboacabfgobmjgjcoja)).
- It is rated 3.8 stars from 13.7K ratings, has 3 million users, and was last updated 2026-02-09. It doesn't work in tabs that were open before it was installed ([same listing](https://chromewebstore.google.com/detail/google-dictionary-by-goog/mgijmajocgfcbeboacabfgobmjgjcoja)).

---

## Patterns across products

1. **Explicit triggers win over hover.** Every tool that pops up on hover or on every copy has needed escape hatches: modifier keys, scan flags, per-site lists. The modern tools (Mate, DeepL, Readlang) default to select-then-act.
2. **Windows word-under-cursor capture is a dead end.** Lingoes needed per-app plugins, and GoldenDict-ng removed the feature as outdated. Both now rely on selection plus a hotkey, with OCR as the fallback. This matches our planned approach (UI Automation, then simulated Ctrl+C, then OCR).
3. **Ctrl+C+C works, but only if it never breaks normal copying.** GoldenDict-ng's 2026 fix lets the first Ctrl+C through. DeepL promises that plain copies stay local.
4. **Chrome's built-in PDF viewer blocks extension pop-ups.** Mate falls back to the right-click menu there, and Yomitan ships its own PDF viewer.
5. **The sentence and the source are what make a saved Lookup worth reviewing.** Kindle, Yomitan, Language Reactor, LingQ and Readlang all keep the sentence. Language Reactor says outright that words without context are worse.
6. **Changing what the reader saved, without being asked, makes users angry.** LingQ's "paging moves to known" and Kindle's undeletable lists are the two clear examples.
7. **Choosing the right meaning is the unsolved part.** Readlang users ask to pick the meaning that fits the sentence. Kindle's Word Wise guesses and lets the reader correct it. Language Reactor warns that machine translations are literal for idioms. This is exactly what our Meaning Engine is meant to do better.

---

## Copy this / avoid this

### The popup
**Copy**
- A small, frameless, always-on-top card next to the selection that flips side near screen edges and **never takes focus** (GoldenDict-ng's placement, without its focus grab).
- Several ways to close it: Esc, clicking outside, and closing a moment after the mouse leaves. A **pin** keeps it open and lets you move or resize it (GoldenDict-ng, Yomitan, Mate).
- Show which words were treated as the Expression, the way Yomitan highlights the matched text.
- Show the best-guess Sense, and let the reader say "not this meaning" (Kindle Word Wise).
- Match the page's light or dark look (Yomitan `popupTheme: site`).
- Make Save and Add buttons ignore a second click, so one double-click can't create two entries (Yomitan's 2.5 s guard).

**Avoid**
- Taking keyboard focus from the reader app (GoldenDict-ng does this).
- A bubble or icon that won't go away (Google Translate, 2019).
- Literal word-by-word meanings for idioms (Language Reactor's own warning).
- Listing every meaning when only one fits the sentence (Readlang complaint).

### Capture (triggers, avoiding accidental popups)
**Copy**
- Select first, then press one shortcut. Offer double-click only as an opt-in, because double-click is how people select words (Mate).
- If you use Ctrl+C+C, let the first Ctrl+C through untouched and act only on a second C within about 500 ms. Send nothing on a plain copy (GoldenDict-ng PR #3142, DeepL).
- A per-site "never on this site" switch, plus a quick global on/off (DeepL; Yomitan users asking for one).
- Never trigger inside text boxes (Yomitan #958).
- Capture the sentence, the page title and the URL with every Lookup (Yomitan `{sentence}`, `{document-title}`, `{url}`). Cap the sentence length for pages with no sentence breaks (Readlang).
- Handle phrasal verbs that are split by an object, like "turned it down" (Yomitan's "interposed object" rule).
- A right-click menu entry as a fallback where pop-ups can't run, such as Chrome's PDF viewer (Mate).

**Avoid**
- Hover with a common modifier such as Shift. It causes random popups while typing (Yomitan reports).
- Popping up on every clipboard change (GoldenDict-ng clipboard mode). On Android 10+ an app can't read the clipboard in the background anyway.
- Word-under-cursor hooks and per-app plugins on Windows (Lingoes, old GoldenDict).
- Registering Ctrl+C as a global hotkey (it broke copying in GoldenDict-ng #2095).

### The Notebook (saving and reviewing)
**Copy**
- Save every Lookup automatically, with one switch to pause saving (Kindle Vocabulary Builder).
- Store one Expression with many Lookups. Each Lookup keeps its sentence, its Reading Source title or URL, and the time (Kindle `WORDS` → `LOOKUPS` → `BOOK_INFO`; Language Reactor's export).
- **Store the Explanation that was shown.** Kindle doesn't, so its exporters need the dictionary file.
- Browse by Reading Source as well as by word (Kindle "Books" view; Readlang per-book practice).
- Mark where the Expression sits in the sentence (prefix / Expression / suffix), so review can bold it or blank it out (Yomitan's cloze fields, Readlang's cards).
- A simple status (learning / known / skipped) and tags (Language Reactor). Flag duplicates (Yomitan).
- A full export to Anki or CSV: word, sentence, Explanation and source (Yomitan, Language Reactor).

**Avoid**
- Changing the status of saved items in bulk without being asked (LingQ's "paging moves to known").
- No bulk delete, or a Notebook that slows down as it grows (Kindle at about 2,000 words).
- Data that can't be exported, or a review feature that can be withdrawn (Kindle Flashcards were removed in 2024).
- Exports that drop the word (Language Reactor), and saving words without their sentence.
