# Android capture: Kindle, a PDF app and Chrome

Research for ticket [02 Android capture](../issues/02-android-capture.md). Written 2026-12-03. The target phone is a Samsung Galaxy S23 on One UI.

Every claim links to a source in the [Sources](#sources) list at the end, for example [S1].

- Android source code, Android docs, Chromium source code, reader source code and vendor help pages are **primary** sources.
- Forum posts, blogs and news are marked **(user report)** or **(news)**. They are weaker evidence.
- Confidence levels:
  - **High** means read in source code or official docs.
  - **Medium** means indirect official evidence, or several consistent user reports.
  - **Low** means one user report, or my own inference.

---

## 1. Short answer

1. **Kindle is the hard case.** Kindle draws its own selection menu, and no source shows other apps' "Process Text" entries in it: not directly, not under ⋮ and not under "More" (Medium) [S37][S38][S39].
   - Kindle doesn't support external dictionary apps either. Its Look Up panel uses Amazon's own dictionary, Wikipedia and Translate tabs [S37][S38].
   - **Kindle's Share button is the most useful door.** The shared text has this shape: `“<selected text>” (from “<Book title>” by “<Author>”). Start reading it for free: <link>` [S41][S42]. If our app is a share target, it gets the **selection, the book title and the author** in one go.
   - **Copy** also works, within the publisher's copy limit [S44].
2. **Chrome works well.** Chrome builds its own menu and adds every app that handles Process Text [S16]. On a phone these entries usually sit under **⋮** in the floating toolbar.
   - Only the selected text arrives [S17][S18].
   - Our app can tell that the request came from Chrome [S5][S20].
   - The page URL doesn't arrive through Process Text. Chrome's **Share** does send a link to the highlighted text [S21].
3. **A floating card over the reader is easy.** Make our card a translucent, dialog-style activity. The reader app stays visible behind it, only paused, and is exactly where it was when the card closes [S6]. No special permission is needed.
4. **Only the selected text ever arrives. No app sends the surrounding sentence.** The framework sends only the selection [S1][S2]. So do Chrome [S17] and Librera [S22], and so does every external-dictionary convention [S34][S35]. The most realistic way to get the sentence is to **let the user select the whole sentence and then tap the unknown word in our card**. Other routes are in section 6.
5. **Title and source information.**
   - Kindle gives title and author only through Share.
   - Chrome gives the URL only through Share.
   - With Process Text from Chrome or from a standard text view, our app can read **which app called it** (`getCallingPackage()`) [S5]. That lets the card pre-select the right **Active Source** ("Kindle", "Chrome", "ReadEra").
   - No reader sends a book title through Process Text or a dictionary intent. **The Active Source plan stands.**
6. **Recommended PDF app: ReadEra.** It is free, has no ads, reads PDF well, and lets you translate with "any dictionary or translator from the list of apps on your device" [S24][S25].
   - How ReadEra finds those apps isn't documented. Part C of the phone checklist confirms it.
   - Fallback: **Librera**. Its source code proves that it lists Process Text, Share, Search and ColorDict handlers [S22][S23].
   - The PDF apps we checked that **don't** work: Google's PDF viewer [S33], Adobe Acrobat [S29][S30] and Xodo [S31]. Samsung's own viewer (Samsung Notes) is unknown.
7. **Samsung adds a risk.** One UI lets the user choose which apps appear in the text-selection menu (⋮ › "choose apps to use"). One S24 Ultra owner on One UI 8 reports that enabled apps still didn't appear [S46]. On One UI 6.1 and later, Samsung's own Translate replaced Google Translate there [S45]. The phone check must confirm that a third-party entry appears at all.

### What this changes in BUILD-GUIDE's Android hypothesis

BUILD-GUIDE says: "Process Text 'Define' entry opens floating card; e-readers support external dictionary intents; title not passed, so use Active Source". Three corrections:

- **Kindle: use Share as the main path, not Process Text.** Kindle almost certainly shows no Process Text entries. Its Share gives us the title for free.
- **E-readers: true for ReadEra, Moon+ and Librera. False for Acrobat, Xodo, Google's PDF viewer and Kindle.** Pick the reader to fit the app, not the other way round.
- **Active Source: still needed, but we can pre-fill it.** We usually know the calling app (from Chrome and standard text views). Kindle Share even gives the exact book.

---

## 2. Per-app table (the deliverable)

"Our entry" means an entry such as "Define" that our app adds to the text-selection menu through Android's `ACTION_PROCESS_TEXT` [S2].

| App | Our entry in the selection menu? Where? | External-dictionary intents (ColorDict / GoldenDict / Aard style) | Floating card over the reader | What arrives | Title / source | Confidence |
|---|---|---|---|---|---|---|
| **Kindle** (`com.amazon.kindle`) | **Probably not.** Kindle draws its own menu (highlight colours, Note, Share, Copy, Search, Look Up/Translate) [S37][S38]. No source shows third-party entries. Amazon even folded its own Translate into Look Up in 2025 [S37]. | **No.** Look Up has only Amazon's tabs: Dictionary, Wikipedia, Translate [S38]. | Not from the menu. **Yes from Share** (we receive `ACTION_SEND`). | **Share:** the selection wrapped in quote marks, plus title, author and a link [S41]. **Copy:** the selection, within the publisher's limit [S44]. | **Yes via Share:** title and author are in the text. Through Process Text: n/a. | Medium (menu). Low–Medium (exact Android share text). |
| **Chrome** | **Yes.** Each handler is added with `SHOW_AS_ACTION_IF_ROOM`, so on a phone it usually goes under **⋮** in the floating toolbar [S16]. Chrome can see all apps (`QUERY_ALL_PACKAGES`) [S19]. | n/a (a browser) | **Yes.** Chrome starts us with `startActivityForResult` [S17][S20]. | Only the selection, cut to 100,000 characters, marked read-only [S17][S18]. | No title or URL with Process Text. Caller = `com.android.chrome` [S5]. **Share** sends text plus a link to the highlight [S21]. | High |
| **Samsung Notes** (the PDF viewer that One UI 8.5's My Files used by default [S47]) | Unknown | Unknown (none found) | Unknown | Unknown | Unknown | Low; checklist Part F |
| **Google's PDF viewer** (Files / Drive; Jetpack `androidx.pdf`) | **No**, in the library's default menu: Copy, Select all, and "smart actions" such as call or open link [S33]. No Process Text. An app using the library can add its own items [S32][S33]. | No | n/a | Copy only | No | Medium. This is the library code; Google's apps may customise it. |
| **Adobe Acrobat Reader** | **No.** Copy, Highlight, Underline, Strikethrough, Comment [S30]. Users asking for a translate option were told it isn't there [S29] (user report, community expert answer). | No | n/a | Copy only | No | Medium |
| **Xodo** | **No external apps found.** Xodo has its own **Define** and **Translate** in its quick menu (under its ⋮), shown inside Xodo [S31]. | No evidence | n/a | Copy only | No | Low–Medium |
| **ReadEra** (recommended) | It has its own **Dictionary/Translate** button that offers "any dictionary or translator from the list of apps on your device" [S24]. Unknown whether that list uses Process Text or Share handlers. | Probably (installed dictionary apps); unverified | Likely yes | Probably only the selection | Probably none. Caller only via `getReferrer()` [S5]. | Medium; checklist Part C |
| **Moon+ Reader** | It has its own dictionary button. "Customize dictionary" picks an installed dictionary app (ColorDict, GoldenDict and others), and "Share" sends to any app [S26][S27][S28]. | **Yes**, ColorDict style; users say ColorDict opens as a pop-up [S28] (user report) | Yes | Only the selection | None | Medium. The free version has ads; whether the dictionary works on PDF pages is unverified. |
| **Librera** | It has its own **Dictionary** button that lists every app handling Process Text, Share (`SEND`) and `SEARCH`, plus ColorDict-style apps, and remembers the one you pick [S22][S23]. | **Yes.** Sends `colordict.intent.action.SEARCH` with `EXTRA_QUERY`, a height of ¾ of the screen and gravity bottom [S22]. | Yes (see the "new task" note in section 8) | Only the selection [S22] | None. Caller only via `getReferrer()`. | High (read in source code) |

---

## 3. How the Android selection menu works (platform facts)

### 3.1 The host app builds the menu, not the system

- In a standard Android text view, the framework's `Editor` class asks the package manager for every activity that handles `ACTION_PROCESS_TEXT` with `text/plain` [S1]:
  - It skips entries that aren't exported.
  - It adds the rest with `SHOW_AS_ACTION_NEVER`, so they go into the **overflow (⋮)**, not onto the main bar.
  - It sends `EXTRA_PROCESS_TEXT`, which holds the selected text only, and `EXTRA_PROCESS_TEXT_READONLY`.
  - It starts the chosen app with `startActivityForResult`.
- This code is unchanged in Android 14, 15, 16 and 17 (`android-17.0.0_r2`) and in `main` [S1]. A flag experiment called `ignore_process_text` ("Do not resolve ACTION_PROCESS_TEXT") never shipped in any of those release tags. I compared the tags directly (High).
- Apps that draw their own text (Kindle, Chrome, PDF apps) get **none of this for free**. The entries appear only if the app adds them itself. Chrome does [S16]. Librera, ReadEra and Moon+ use their own dictionary buttons instead [S22][S24][S26].
- **Package visibility.** Since Android 11, the host app only sees our app if one of these is true [S3][S4]:
  - its manifest declares a matching `<queries>` entry, or
  - it holds `QUERY_ALL_PACKAGES`.

  The framework's lookup runs in the host app's process, with the host's package manager [S1]. A host app that targets Android 11+ without either of these shows no third-party entries at all, even in plain text views (inference from source; High for the mechanism). Chrome holds `QUERY_ALL_PACKAGES` [S19]. Librera declares `<queries>` for Process Text, `SEND` and `SEARCH` [S23].
- Visibility is granted **per app, not per intent**. Once one of our filters matches a host's `<queries>`, the host can see all our other activities too. For example, Librera can then also list our ColorDict-style entry [S3][S22] (inference; High).

### 3.2 Who called us

- **`getCallingPackage()`** returns the caller's package when we were started with `startActivityForResult` [S5]. Text views and Chrome both start us that way [S1][S17][S20].
- **`getLaunchedFromPackage()`** (API 34+) normally needs the caller to opt in to sharing its identity. From Android 17 it also works for direct `startActivityForResult` launches [S5].
- **`getReferrer()`** returns `android-app://<package>` for ordinary `startActivity` launches, as used by Librera and share sheets. Another app can fake it, which is acceptable for a personal app.
- Any app that starts us with `startActivityForResult` automatically becomes visible to our app [S3].

### 3.3 The floating card

- A translucent, dialog-style activity only partly covers the reader. The reader is paused, not stopped, and stays visible behind the card [S6]. When the card closes, the reader is exactly where it was. No permission is needed (High).
- The alternative is an overlay window: a bubble, using "Display over other apps" (`SYSTEM_ALERT_WINDOW`). It is only needed for the Copy route in section 6. On Android 15, an app with this permission may start a foreground service from the background only while its overlay window is visible [S11].

### 3.4 Clipboard, accessibility and screen capture (for getting the sentence)

- **Clipboard.** Since Android 10, only the default keyboard or the app that has focus can read the clipboard [S7].
  - Google Translate's "Tap to Translate" works around this. It shows a floating icon, the user taps **Paste**, and it asks for "Display over other apps" [S40].
  - A Google product expert confirmed in 2019 that selecting text in Kindle, tapping **Copy** and then using Tap to Translate works [S39] (user report).
- **Accessibility service.**
  - It can read on-screen text and the selection range (`getTextSelectionStart/End`) [S8].
  - It can take screenshots, but not of secure windows. The screenshot returns a "secure window" error [S8].
  - For a sideloaded app, Android 13+ keeps accessibility locked until the user opens App info, taps ⋮ and taps **"Allow restricted settings"** [S9]. Google's help page gives the steps; the link to sideloading comes from news coverage [S50].
  - Android 15 tightened this further [S50] (news).
  - On Android 17, the opt-in **Advanced Protection Mode** blocks accessibility services that aren't real accessibility tools [S51] (news).
  - Kindle says it supports TalkBack [S43], so its page text is probably exposed to accessibility services (Low–Medium).
- **Screen capture (MediaProjection).**
  - The user must agree in each session [S10].
  - Android 14 added single-app capture.
  - Android 15 QPR1 added a status-bar chip and stops capture when the phone locks [S10].
  - Windows marked `FLAG_SECURE` are excluded from screenshots [S53].

### 3.5 Android 15–17 changes that touch this design

- **Android 15, "safer intents"** [S11]. Apps that target 15 and send an explicit intent must match the target's declared filter, and StrictMode can flag unsafe launches. This matters only for callers. Librera's intents match our filters (section 8).
- **Android 16, receiving side** [S12]. Apps may opt in to strict matching with `android:intentMatchingFlags="enforceIntentFilter"`. **Don't opt in** until the phone test passes: a caller that sends a sloppy intent would be silently blocked.
- **Android 16, other changes** [S12]:
  - edge-to-edge is mandatory for apps that target 16;
  - predictive back is on by default, and `onBackPressed` is no longer called.
  - Both affect the card's layout and how it closes.
- **The Galaxy S23 is now getting One UI 9 (Android 17).** The rollout started in October 2026 and is global [S48][S49] (news). The phone may still be on One UI 8.5 (Android 16). Checklist Part G records the version.

### 3.6 Installing our own app (sideloading)

- **Developer verification** [S13][S14][S15].
  - **Now:** applies from 30 September 2026, for apps from participating stores in Brazil, Indonesia, Singapore and Thailand [S13].
  - **2027:** rolls out globally [S13].
  - **Installing over a USB cable (ADB) stays exempt** [S14].
  - A free **limited distribution** account is meant for small, non-public apps [S15].
  - Google is also rolling out an "advanced flow" for power users: a setting in Developer options, a restart and a 24-hour wait [S52] (news).
- For a personal app on one phone: install over a USB cable from the PC (High).

---

## 4. Reader-by-reader evidence

### 4.1 Kindle for Android (most important)

- **Selection menu.**
  - Kindle shows its own pop-up: highlight colours, Note, Share, Copy, Search, and a **Look Up** panel with Dictionary, Wikipedia and Translate tabs [S37][S38] (user reports).
  - Kindle draws its own text, so the framework's Process Text code doesn't apply [S1]. Entries appear only if Amazon adds them. No source shows that it does.
  - An Amazon forum thread from June 2025 says Kindle for Android and iOS removed **Translate** from the highlight menu: you must use **Look Up** instead [S37] (user report; possibly a staff reply).
  - The Google Translate forum's answer for Kindle is "tap Copy, then use Tap to Translate", not a menu entry [S39] (user report).
  - **Conclusion:** other apps' Process Text entries most likely do **not** appear in Kindle's selection menu, under any menu item (Medium). Checklist Part B settles it.
- **External dictionaries.** None. The Look Up dictionaries are Amazon's own [S38] (user report). Medium.
- **Share.**
  - Kindle's share produces a quote card. As plain text, it has the shape `“<selection>” (from “<Title>” by “<Author>”). Start reading it for free: https://read.amazon…/kp/kshare?asin=…` [S41]. This format was seen in a shared quote in Feb 2025 (user report).
  - Kindle has offered "share to any app" on Android since 2015 [S42] (news).
  - If our app accepts `ACTION_SEND` with `text/plain`, it should get the selection, the title and the author, plus an ASIN in the link that identifies the book exactly (Low–Medium until tested).
- **Copy.** Works. Publishers can cap how much can be copied or clipped from a book [S44] (user report).
- **Screenshots.** Unknown whether Kindle blocks screenshots. Checklist step B3 tests it.

### 4.2 Chrome

- **Menu.** Chrome's `SelectActionMenuHelper`:
  - queries all Process Text handlers;
  - skips non-exported ones;
  - adds each with `SHOW_AS_ACTION_IF_ROOM`;
  - sends `EXTRA_PROCESS_TEXT_READONLY` [S16].

  On a phone, Copy, Share, Select all and Web search fill the bar, so the entries usually land under **⋮** (Medium for exact placement; High for presence).
- **What arrives.** Only the selected text, cut to 100,000 characters [S17][S18]. Chrome starts us with `startActivityForResult` [S20], so `getCallingPackage()` returns Chrome [S5].
- **Share.** Chrome's Share on selected text sends the text **and a link to the highlight** (a URL that scrolls to that text). There is a "Link" toggle to drop the link [S21].
- **Samsung.** One user reports that Google Translate stayed visible in Chrome's menu after Samsung Translate took over elsewhere [S45] (user report).

### 4.3 Samsung's PDF viewer (Samsung Notes)

- With One UI 8.5, the My Files app opened PDFs in **Samsung Notes** and wouldn't let other viewers open them. A later Files update added the toggle "Use in-app viewer for supported files" [S47] (user report).
- No source says whether Samsung Notes' PDF selection menu shows Process Text entries. **Unknown** (Low). Checklist Part F tests it.

### 4.4 Google's PDF viewer (androidx.pdf)

- The Jetpack PDF library reached **1.0.0-beta01** on 26 August 2026 [S32].
- Its default text-selection menu has only **Copy**, **Select all**, and Android's TextClassifier "smart actions" (call a number, open a link and so on). It has no Process Text entries [S33] (High for the library).
- Google's own viewer apps are built on similar code, so they likely behave the same (Medium).
- The library lets an app add its own menu items and read the document text. That makes an **in-app PDF viewer** possible later (section 6, route E).

### 4.5 Adobe Acrobat Reader

- Adobe's help shows the selection actions: Copy, plus Highlight, Underline, Strikethrough and Comment [S30].
- In 2023, an Android user asked for a translate option in this menu, and the community answer was that it isn't available [S29] (user report).
- No Process Text, no external dictionary. Medium.

### 4.6 Xodo

- Xodo is built on the Apryse (formerly PDFTron) SDK.
- The SDK's text-selection tool has its own quick-menu items, including **Define** and **Translate**, handled inside the app [S31].
- No evidence of Process Text or external dictionary support. Low–Medium.

### 4.7 ReadEra

- ReadEra's site says: "Translate text in books with any dictionary or translator from the list of apps on your device" [S24]. It is free, without ads or registration, and reads PDF, EPUB, MOBI/AZW3, DjVu, DOCX and more [S24][S25].
- The mechanism isn't documented. Most likely it lists apps that handle Process Text and/or Share (Medium). Checklist Part C confirms whether Google Translate and Wikipedia appear in its list.

### 4.8 Moon+ Reader

- Moon+ supports ColorDict, GoldenDict and other dictionary apps through its dictionary settings [S27]. Users report that ColorDict opens as a pop-up over the page [S28] (user report).
- PDF is supported. The Pro version adds PDF annotations [S26].
- The free version shows ads. Medium.

### 4.9 Librera (read in source code)

- `DictsHelper` builds the list of dictionary apps from three kinds of intent [S22]:
  1. ColorDict-style `colordict.intent.action.SEARCH` with `EXTRA_QUERY`, `EXTRA_HEIGHT` = ¾ of the screen, `EXTRA_GRAVITY` = bottom and `EXTRA_FULLSCREEN` = false;
  2. `ACTION_PROCESS_TEXT`;
  3. `ACTION_SEARCH` and `ACTION_SEND`.
- It remembers the chosen app as the default [S22].
- It starts that app with `NEW_TASK | NO_HISTORY` and sends only the selected text [S22].
- **Small bug:** Librera puts the text into `EXTRA_PROCESS_TEXT_READONLY`, where a true/false value belongs [S22]. Our app must read that extra defensively.
- The manifest declares `<queries>` for Process Text, `SEND` and `SEARCH` [S23]. High.

---

## 5. PDF app recommendation: ReadEra

**Why ReadEra:**

- It is built for exactly this: a dictionary or translator button that offers the user's installed apps [S24].
- It is free, has no ads and needs no account. It is mature and widely used [S24][S25].
- It reads PDF well, including cropping margins, and also reads EPUB and MOBI. Non-Kindle books can live in the same app [S24].

**Check first.** This depends on ReadEra listing our app. Checklist Part C tests it with Google Translate and Wikipedia before we build anything.

**Fallback: Librera.**

- Its source code proves that our app would appear, and can be set as the default dictionary [S22][S23].
- It is less polished, and the Play version shows ads.

**Avoid for this app:** Adobe Acrobat, Xodo, Google's PDF viewer and probably Samsung Notes. None of them offers other apps in its selection menu (section 4).

**Later option:** our own PDF viewer, built on Jetpack `androidx.pdf` [S32][S33]. It would know the page text, so it could send the sentence, and the file name, so it could send the title. It's more work, so it is a v2 idea, not v1.

---

## 6. Getting the sentence: realistic routes

No reader sends the sentence. Ranked by how realistic each route is for v1:

| Route | How it works | Works in | Effort / risk | Confidence |
|---|---|---|---|---|
| **A. Select the sentence, then tap the word** | The user drags the selection over the whole sentence, then taps our entry or Share. The card shows the sentence as tappable words, and the user taps the unknown word. If the selection is a single word, the card explains the word and offers "Add sentence". | Everywhere our entry or Share appears: Chrome, ReadEra/Librera/Moon+, **Kindle via Share** | Lowest. One extra drag. No permissions. | High |
| **B. Kindle Share** | Same as A, but from Kindle's **Share** button. The shared text also carries **title and author** [S41]. | Kindle | Low. Format must be confirmed on the phone. | Low–Medium |
| **C. Chrome Share + page fetch** | Share gives the selection and a link to the highlight [S21]. The backend fetches the page and finds the sentence that contains the selection. Also gives the page title and URL. | Chrome | Medium. Fails on pages behind logins. | Medium |
| **D. Copy + floating bubble** | The user taps Copy in the reader, then our floating bubble. The bubble's window takes focus, so it may read the clipboard [S7][S40][S39]. Gives only the copied text, so the user must still copy the whole sentence (as in A). | Any app with Copy, including Kindle | Medium. Needs "Display over other apps". Two taps. | Medium |
| **E. Our own PDF viewer** | Open PDFs in our app (androidx.pdf). We know the page text and the file name [S32][S33]. | Our PDFs only | High effort. Best quality. | High (feasibility) |
| **F. Accessibility service** | Read the on-screen text around the selection [S8]. | Chrome and standard text views; Kindle maybe [S43] | High risk: "Allow restricted settings" [S9], Android 17 Advanced Protection [S51], privacy-heavy | Low–Medium |
| **G. Screenshot + OCR** | Capture the screen (accessibility screenshot or MediaProjection) and run OCR around the word [S8][S10]. | Anything not marked secure [S53] | High effort. Consent or permission friction. Kindle may block it. | Low–Medium |

**Recommendation for v1:** route **A** everywhere, using **B** for Kindle and, optionally, **C** for Chrome. Keep D as a backup if Kindle's Share turns out to be awkward. Leave E, F and G for later.

---

## 7. Title and source: what arrives, and the Active Source

| Source | What we can know automatically | Needs Active Source? |
|---|---|---|
| Kindle via Share | Book title, author and an ASIN link [S41] | No: pre-fill it from the shared text |
| Chrome via Process Text | Caller = Chrome [S5]; no URL | Yes, or switch to Share |
| Chrome via Share | Link to the highlight [S21]; the page title possibly in the subject line (unverified) | Usually no |
| ReadEra / Librera / Moon+ | Calling app via `getReferrer()` (Librera, share sheets); no book title [S22] | **Yes**: pre-select the reader, and the user picks the book once per session |
| Copy + bubble | Nothing | Yes |

**The Active Source plan stands.** The card can suggest the source from the caller, and Kindle's Share fills it completely.

---

## 8. What our app should register (implementation notes)

The card is one activity that accepts all the routes:

```xml
<!-- Lets host apps on Android 11+ see us; harmless to declare in our own app too -->
<queries>
  <intent>
    <action android:name="android.intent.action.PROCESS_TEXT"/>
    <data android:mimeType="text/plain"/>
  </intent>
</queries>

<activity
    android:name=".CardActivity"
    android:exported="true"
    android:theme="@style/Theme.Card.Translucent"
    android:excludeFromRecents="true"
    android:taskAffinity=""
    android:label="Define">
  <!-- Selection menu entry (Chrome, standard text views, Librera, probably ReadEra) -->
  <intent-filter>
    <action android:name="android.intent.action.PROCESS_TEXT"/>
    <category android:name="android.intent.category.DEFAULT"/>
    <data android:mimeType="text/plain"/>
  </intent-filter>
  <!-- Share target (Kindle, Chrome, Moon+, Librera) -->
  <intent-filter>
    <action android:name="android.intent.action.SEND"/>
    <category android:name="android.intent.category.DEFAULT"/>
    <data android:mimeType="text/plain"/>
  </intent-filter>
  <!-- Old-style dictionary lookup (Fora, older ColorDict callers, Librera) -->
  <intent-filter>
    <action android:name="android.intent.action.SEARCH"/>
    <category android:name="android.intent.category.DEFAULT"/>
  </intent-filter>
  <!-- ColorDict / GoldenDict convention (Librera, Moon+, many e-readers) -->
  <intent-filter>
    <action android:name="colordict.intent.action.SEARCH"/>
    <category android:name="android.intent.category.DEFAULT"/>
  </intent-filter>
  <!-- Aard 2 convention -->
  <intent-filter>
    <action android:name="aard2.lookup"/>
    <category android:name="android.intent.category.DEFAULT"/>
  </intent-filter>
</activity>
```

Notes:

- **Where to read the text.** Take it from the first of these extras that is present:
  - `EXTRA_PROCESS_TEXT` [S2]
  - `EXTRA_TEXT` (Share)
  - `EXTRA_QUERY` (ColorDict) [S34]
  - `SearchManager.QUERY` (`SEARCH`, Aard 2) [S35]
- **Reading the READONLY extra.** Read `EXTRA_PROCESS_TEXT_READONLY` defensively. Librera sends a string there [S22]. `getBooleanExtra` returns the default value on a type mismatch.
- **Never send text back.** If we return `EXTRA_PROCESS_TEXT` in the result, an editable host replaces the user's selection with it [S2]. Just `finish()`.
- **Kindle share format.** Parse `“…” (from “Title” by “Author”)` into selection, title and author. Keep the raw text in case the format differs [S41].
- **ColorDict layout extras.** Optionally honour `EXTRA_HEIGHT`, `EXTRA_GRAVITY` and `EXTRA_FULLSCREEN` [S34]. Librera asks for a bottom sheet ¾ of the screen high [S22].
- **New-task launches.** Librera starts dictionaries with `NEW_TASK` [S22]. Give the card activity its own empty `taskAffinity`, as above, and `excludeFromRecents`. Otherwise, a running copy of our main app can come forward behind the card and hide the reader (standard task behaviour; Medium).
- **Caller identity.** Use `getCallingPackage()` first [S5], then `getReferrer()`, to suggest the Active Source.

---

## 9. Top risks

1. **Kindle shows no Process Text entry** (likely). Mitigation: the Share route (B), with the Copy + bubble route (D) as backup.
2. **Kindle's Share format or behaviour differs on Android.** For example, it may share only an image card or only a link. This is unverified on this phone [S41][S42]. Checklist B9–B18 settles it.
3. **Samsung hides or filters third-party entries.**
   - One UI's "choose apps" list might hide our entry [S46] (user report).
   - Since One UI 6.1, Samsung Translate takes the translate spot [S45] (user report).
4. **No sentence arrives anywhere.** Route A adds a drag for every lookup, which may feel slow. Measure it during real use.
5. **ReadEra's dictionary list might not include our app.** Fallback: Librera.
6. **Accessibility and OCR routes are fragile:** restricted settings [S9], Android 17 Advanced Protection [S51], screenshot blocking [S53]. That is why they are not in v1.
7. **Sideloading tightens in 2027** [S13]. ADB installs stay exempt [S14].
8. **Kindle copy limits** may cut long selections [S44].

---

## 10. Phone checklist: "Check the phone's selection menu"

Use this for ticket 09. It uses two free apps as stand-ins for our future app:

- **Wikipedia.** Its entry is called **"Search Wikipedia"**, which is easy to spot [S36].
- **Google Translate.** Its entry is called **"Translate"**. Samsung's own Translate uses the same word, so look for Google's logo.

Do one step at a time. After each step, write down what you saw, or take a screenshot. To take a screenshot, press the **side button and volume down** together.

### Part A: Get ready

1. Open the **Play Store**.
2. Search for **Wikipedia** and tap **Install**.
3. Search for **Google Translate** and tap **Install**. If it says **Open**, it is already installed. Go to the next step.
4. Search for **ReadEra** and tap **Install**.
5. Have one PDF ready that has real text, not a scanned photo. If you don't have one, ask Claude for one.

### Part B: Kindle

1. Open **Kindle** and open any book.
2. Press and hold one word until it is highlighted and a menu appears.
3. Take a screenshot. Afterwards, check that it isn't black. A black screenshot means Kindle blocks screenshots.
4. Write down every button in the menu, from left to right.
5. If the menu has **⋮** or **More**, tap it.
6. Take a screenshot of what appears.
7. Write down whether you see **Search Wikipedia** or **Translate**, and where: in the first menu, under ⋮, under More, or nowhere.
8. Tap outside the menu to close it.
9. Press and hold one word again.
10. Tap **Share**.
11. If Kindle asks how to share (for example "as text" or "as image"), write down the choices, then choose the text option.
12. In the list of apps, tap **Samsung Notes**. If you don't see it, tap **More** first.
13. Take a screenshot of the new note. Check whether it shows the book title and author.
14. Go back to the book.
15. Press and hold the first word of a sentence.
16. Drag the end handle to the last word of the sentence.
17. Tap **Share**, then **Samsung Notes** again.
18. Take a screenshot of the new note. Check whether the whole sentence is there.

### Part C: ReadEra (the PDF app)

1. Open **ReadEra**.
2. Open your PDF.
3. Press and hold one word.
4. Take a screenshot of the menu.
5. Tap the **dictionary** or **translate** button in that menu.
6. Take a screenshot of what appears.
7. Write down whether **Wikipedia** and **Google Translate** are in the list.
8. Tap **Google Translate** in the list.
9. Write down whether a small card appears with the PDF still visible behind it, or whether Google Translate fills the whole screen.
10. Go back to the PDF.
11. Press and hold one word again.
12. If the menu has **⋮** or **More**, tap it, and write down whether **Search Wikipedia** is there.

### Part D: Chrome

1. Open **Chrome** and open any English article, for example a news page.
2. Press and hold one word.
3. Take a screenshot of the menu.
4. If the menu has **⋮**, tap it.
5. Take a screenshot. Write down whether **Search Wikipedia** and **Translate** are there.
6. Tap **Translate**.
7. Write down whether a small card appears with the page still visible behind it, and whether it shows Google's or Samsung's logo.
8. Go back to the page.
9. Press and hold one word again.
10. Tap **Share**.
11. Tap **Samsung Notes**.
12. Take a screenshot of the new note. Check whether a web link is included.

### Part E: Samsung's app list in the selection menu

1. In Chrome, press and hold one word.
2. Tap **⋮** in the menu.
3. Look for an option such as **Manage apps** or **Choose apps to use**. Tap it if it is there.
4. Take a screenshot of the list.
5. Write down whether **Wikipedia** and **Google Translate** are switched on.

### Part F: Samsung's own PDF viewer (optional)

1. Open **My Files**.
2. Tap your PDF.
3. Write down which app opened it.
4. Press and hold one word.
5. Take a screenshot of the menu. If the menu has **⋮**, tap it and take another screenshot.

### Part G: Phone version

1. Open **Settings**.
2. Tap **About phone**.
3. Tap **Software information**.
4. Write down the **One UI version** and the **Android version**.

You can delete the test notes in Samsung Notes afterwards.

---

## 11. Not verified (left for the phone check)

- Kindle's real selection menu and its ⋮ or More contents on this phone (B2–B7).
- Kindle's exact Android share text, and whether it lists third-party apps (B9–B18).
- Whether Kindle blocks screenshots (B3).
- How ReadEra builds its dictionary list (C5–C7).
- Samsung Notes' PDF menu (Part F).
- Whether One UI 8.5/9 hides third-party entries (Part E).
- Whether Chrome's Share includes the page title in the subject line.

---

## Sources

**Android platform (primary)**

- [S1] AOSP `frameworks/base` `Editor.java` (`ProcessTextIntentActionsHandler`). Read at tag `android-17.0.0_r2` and compared with `android-14.0.0_r1`, `android-15.0.0_r1`, `android-16.0.0_r1` and `main`. https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/widget/Editor.java
- [S2] Android reference, `Intent.ACTION_PROCESS_TEXT`, `EXTRA_PROCESS_TEXT`, `EXTRA_PROCESS_TEXT_READONLY`. https://developer.android.com/reference/android/content/Intent#ACTION_PROCESS_TEXT
- [S3] Android docs, "Package visibility: apps that are visible automatically". https://developer.android.com/training/package-visibility/automatic
- [S4] Android docs, `<queries>` element and package-visibility use cases. https://developer.android.com/guide/topics/manifest/queries-element and https://developer.android.com/training/package-visibility/use-cases
- [S5] AOSP `Activity.java` at `android-17.0.0_r2`: `getCallingPackage()`, `getLaunchedFromPackage()`, `getLaunchedFromUid()` (Android 17 / CINNAMON_BUN rule for `startActivityForResult`). https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/app/Activity.java
- [S6] Android docs, "Handle activity state changes" (an activity that is partly covered is paused). https://developer.android.com/guide/components/activities/state-changes
- [S7] Android docs, Android 10 privacy changes: clipboard data. https://developer.android.com/about/versions/10/privacy/changes#clipboard-data
- [S8] AOSP `AccessibilityService.java` (`takeScreenshot`, secure-window error) and `AccessibilityNodeInfo.java` (`getTextSelectionStart/End`) at `android-17.0.0_r2`. https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/accessibilityservice/AccessibilityService.java
- [S9] Google Android Help, "Allow restricted settings". https://support.google.com/android/answer/12623953
- [S10] Android docs, Media projection (Android 14 app screen sharing; Android 15 QPR1 status-bar chip and auto-stop). https://developer.android.com/media/grow/media-projection
- [S11] Android docs, Android 15 behaviour changes (safer intents; `SYSTEM_ALERT_WINDOW` foreground-service rule). https://developer.android.com/about/versions/15/behavior-changes-15
- [S12] Android docs, Android 16 behaviour changes (Safer Intents `intentMatchingFlags`; edge-to-edge; predictive back). https://developer.android.com/about/versions/16/behavior-changes-16
- [S13] Android docs, Android developer verification (timeline). https://developer.android.com/developer-verification
- [S14] Android docs, Developer verification FAQ (ADB installs). https://developer.android.com/developer-verification/guides/faq
- [S15] Android docs, Limited distribution accounts. https://developer.android.com/developer-verification/guides/limited-distribution

**Chrome (primary)**

- [S16] Chromium `SelectActionMenuHelper.java` (Process Text items, `SHOW_AS_ACTION_IF_ROOM`, exported check, READONLY extra). https://chromium.googlesource.com/chromium/src/+/HEAD/content/public/android/java/src/org/chromium/content/browser/selection/SelectActionMenuHelper.java
- [S17] Chromium `SelectionPopupControllerImpl.java` (`processText`: only the selection, cut to the limit). https://chromium.googlesource.com/chromium/src/+/HEAD/content/public/android/java/src/org/chromium/content/browser/selection/SelectionPopupControllerImpl.java
- [S18] Chromium `SelectionUtils.java` (`MAX_SHARE_QUERY_LENGTH = 100000`). https://chromium.googlesource.com/chromium/src/+/HEAD/content/public/android/java/src/org/chromium/content_public/browser/selection/SelectionUtils.java
- [S19] Chrome `AndroidManifest.xml` (`QUERY_ALL_PACKAGES`). https://chromium.googlesource.com/chromium/src/+/HEAD/chrome/android/java/AndroidManifest.xml
- [S20] Chromium `ActivityIntentRequestTrackerDelegate.java` (`startActivityForResult`). https://chromium.googlesource.com/chromium/src/+/HEAD/ui/android/java/src/org/chromium/ui/base/ActivityIntentRequestTrackerDelegate.java
- [S21] Google Chrome Help, "Share a link to highlighted text" (Android). https://support.google.com/chrome/answer/10256233?hl=en&co=GENIE.Platform%3DAndroid

**Readers (primary unless marked)**

- [S22] Librera `DictsHelper.java`. https://github.com/foobnix/LibreraReader/blob/master/app/src/main/java/com/foobnix/pdf/info/DictsHelper.java
- [S23] Librera `AndroidManifest.xml` (`<queries>`). https://github.com/foobnix/LibreraReader/blob/master/app/src/main/AndroidManifest.xml
- [S24] ReadEra website. https://readera.org/
- [S25] ReadEra on Google Play. https://play.google.com/store/apps/details?id=org.readera
- [S26] Moon+ Reader website and FAQ. https://www.moondownload.com/ and https://www.moondownload.com/faq.html
- [S27] Moon+ Reader on Google Play (dictionary support). https://play.google.com/store/apps/details?id=com.flyersoft.moonreader
- [S28] Readest issue #170, Nov 2025 – Feb 2026 (user report: Moon+ opens ColorDict as a pop-up). https://github.com/readest/readest/issues/170
- [S29] Adobe Community, "option translate", Acrobat Reader Mobile, Android, Mar 2023 (user report with community answer). https://community.adobe.com/questions-15/option-translate-3827
- [S30] Adobe Help, Acrobat mobile, "Copy text". https://helpx.adobe.com/acrobat/mobile/edit-text-images/copy-text.html
- [S31] Apryse (PDFTron) Android SDK reference, `TextSelect` tool (Xodo's engine). https://sdk.apryse.com/api/android/javadoc/reference/com/pdftron/pdf/tools/TextSelect.html
- [S32] Android Jetpack `androidx.pdf` release notes (1.0.0-beta01, 26 Aug 2026). https://developer.android.com/jetpack/androidx/releases/pdf
- [S33] `androidx.pdf` `TextSelectionMenuProvider.kt` and `DefaultSelectionMenuProvider.kt` (Copy, Select all, smart actions). https://github.com/androidx/androidx/blob/66ea9cc404a424fed77dbc050d7e6d3143ec8a6f/pdf/pdf-viewer/src/main/kotlin/androidx/pdf/selection/TextSelectionMenuProvider.kt

**Dictionary conventions (primary)**

- [S34] ColorDict, "ColorDict API for 3rd-party developers" (2011): `colordict.intent.action.SEARCH`, `EXTRA_QUERY`, `EXTRA_HEIGHT`, `EXTRA_GRAVITY`, margins, `PICK_RESULT`. http://blog.socialnmobile.com/2011/01/colordict-api-for-3rd-party-developers.html
- [S35] CoolReader `Dictionaries.java` (Fora/ColorDict `ACTION_SEARCH`; Aard 2 `aard2.lookup` with `SearchManager.QUERY`). https://github.com/buggins/coolreader/blob/master/android/src/org/coolreader/Dictionaries.java
- [S36] Wikipedia Android app: `AndroidManifest.xml` (Process Text and `SEND` filters) and `strings.xml` (`search_hint` = "Search Wikipedia"). https://github.com/wikimedia/apps-android-wikipedia/blob/main/app/src/main/AndroidManifest.xml and https://github.com/wikimedia/apps-android-wikipedia/blob/main/app/src/main/res/values/strings.xml

**Kindle**

- [S37] Amazon Forum, "Translation no longer works", 2025 (user report; reply says Translate moved to Look Up). https://amazonforum.my.site.com/s/question/0D56Q0000DyPd0FSQS/translation-no-longer-works
- [S38] Amazon Forum, "Dictionary on Android Kindle app" (user report: Look Up tabs). https://amazonforum.my.site.com/s/question/0D56Q0000DC5JbdSQF/dictionary-on-android-kindle-app
- [S39] Google Translate Community, "Use with kindle app", 2019 (user report; product expert: Copy in Kindle, then Tap to Translate). https://support.google.com/translate/thread/4409207/use-with-kindle-app
- [S40] Google Translate Help, "Tap to Translate" (Android 10+: tap Paste; "Display over other apps"). https://support.google.com/translate/answer/6350658?hl=en&co=GENIE.Platform%3DAndroid
- [S41] Blog post that pasted a Kindle-shared quote, Feb 2025 (user report; shows the `“…” (from “Title” by “Author”). Start reading it for free: …/kp/kshare?asin=…` format). https://adonis.blue/2025/02/
- [S42] 9to5Google, "Kindle for Android adds sharing with previews to any app", June 2015 (news). https://9to5google.com/2015/06/25/kindle-android-share-previews/
- [S43] Amazon Help, "Accessibility on Kindle Reading Apps" (TalkBack support). https://www.amazon.com/gp/help/customer/display.html?nodeId=GKSCA6TNSXKSYGQJ
- [S44] Burningbird, "Kindle clipping limits" (user report). https://burningbird.net/kindle-clipping-limits/

**Samsung and phone software**

- [S45] Samsung Community (UK), "One UI 6.1 forcing Samsung translate", Galaxy S23 (user report). https://community.samsung.com/uk/conversations/galaxy-s23-series/one-ui-6-1-forcing-samsung-translate/eu_9724638
- [S46] Samsung Community (US), "Enabled apps aren't shown in selecting text context menu", S24 Ultra on One UI 8 (user report: "select a text > click 3 dots > choose apps to use"). https://community.samsung.com/us/conversations/galaxy-s24/Enabled-apps-aren-t-shown-in-selecting-text-context-menu/us_3421914
- [S47] Samsung Community (India), "Files app fixed" (user report: One UI 8.5 My Files opened PDFs in Samsung Notes; the "Use in-app viewer for supported files" toggle). https://community.samsung.com/in/conversations/tech-talk/Files-app-fixed/r2_22427784
- [S48] SamMobile, "Galaxy S23 stable One UI 9.0 (Android 17) update goes global", Oct 2026 (news). https://www.sammobile.com/news/galaxy-s23-stable-one-ui-9-0-android-17-update-goes-global/
- [S49] 9to5Google, "Samsung just released Android 17 updates for Galaxy S23 and several more devices", 15 Oct 2026 (news). https://9to5google.com/2026/10/15/samsung-just-released-android-17-updates-for-galaxy-s23-and-several-more-devices/

**Security changes (news)**

- [S50] Android Authority, "Android 15 enhanced confirmation mode" (news). https://www.androidauthority.com/android-15-enhanced-confirmation-mode-3436697
- [S51] The Hacker News, "Android 17 blocks non-accessibility apps from accessibility services under Advanced Protection", Mar 2026 (news). https://thehackernews.com/2026/03/android-17-blocks-non-accessibility.html
- [S52] 9to5Google, "Google gradually rolling out Android's advanced sideloading ahead of developer verification", 18 Aug 2026 (news). https://9to5google.com/2026/08/18/google-gradually-rolling-out-androids-advanced-sideloading-ahead-of-developer-verification/
- [S53] Android reference, `WindowManager.LayoutParams.FLAG_SECURE`. https://developer.android.com/reference/android/view/WindowManager.LayoutParams#FLAG_SECURE
