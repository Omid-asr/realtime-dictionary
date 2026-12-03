# Android: point at a word without selecting

Research for ticket [14 Android: point at a word](../issues/14-android-point-at-a-word.md). Written 2026-12-03. The target phone is a Samsung Galaxy S23 on One UI 8.5 (Android 16) or One UI 9 (Android 17). The app is personal and sideloaded.

This builds on [android-capture.md](android-capture.md) (ticket 02). That ticket covered the selection menu, Share and dictionary intents. This one covers **pointing**: the user points at a word, and the app finds the word, the text around it and the Expression by itself.

Every claim links to a source in the [Sources](#sources) list at the end, for example [S1].

- Android and Chromium source code, Android, Google, Samsung and Amazon docs, and Google Play policy pages are **primary** sources.
- Blogs, forums and news are marked **(user report)** or **(news)**. They are weaker evidence.
- Confidence levels:
  - **High** means read in source code or official docs.
  - **Medium** means indirect official evidence, or several consistent user reports.
  - **Low** means one user report, or my own inference.

---

## 1. Short answer

1. **One accessibility service can do the pointing in all three apps.** Recommended flow, 2 taps per lookup:
   1. The user taps a floating button.
   2. The user taps the word. A see-through layer catches that tap, so the reader app never gets it and doesn't turn the page.
   3. The app first reads the text under the finger from the screen's accessibility information (the "text tree").
   4. If the text tree doesn't say exactly which word is under the finger, the app takes a screenshot of the reader window and runs on-device OCR (ML Kit) around the finger.
   5. The popup appears over the reader.

   No per-session consent dialog and no extra overlay permission are needed [S1][S4][S6] (High for the mechanism).
2. **Chrome: best case (High).** Chrome puts the page text into the text tree. It also answers "where on screen is each character?" requests [S19][S3]. So the app gets the **exact word and the whole paragraph** without OCR.
3. **Kindle: promising, two facts still unknown.**
   - **Text tree:** Amazon documents TalkBack support in Kindle for Android [S23]:
     - TalkBack reads a book paragraph by paragraph.
     - It can move through the text by character, word or line.
     - It can select a single word.

     So Kindle does build a text tree with the book text (**High for TalkBack**). Whether our own, non-screen-reader service gets the same text is **Medium**. Kindle could expose it only to TalkBack, or mark it "accessibility tools only" [S5]. Print-replica and image-based books (comics, manga) have no readable text at all [S24].
   - **Screen capture:** **No primary source says whether Kindle for Android blocks screenshots.** Amazon's docs don't mention it. One 2026 SEO blog claims Kindle uses `FLAG_SECURE` on book pages, but gives no test or evidence [S26] (**Low**). It must be tested on the phone (checklist Part A). Samsung gives a ready-made test: Circle to Search "is not supported in apps that prohibit screen capture" [S27].
4. **ReadEra: OCR route (Medium).** I found no sign that ReadEra puts PDF page text into the text tree. There is also no sign that it blocks screenshots. Screenshot plus OCR should work. Checklist Part E confirms both.
5. **Screen capture with MediaProjection plus a floating bubble works, but it is the worse twin of the accessibility screenshot.**
   - Since Android 14, the user must agree again for each capture session [S11].
   - Since Android 15 QPR1, capture stops whenever the phone locks, and a large status-bar chip shows while it runs [S11].
   - In practice, that means one consent dialog after every unlock.
   - It also needs a foreground service and "Display over other apps".
   - Keep it only as the route for a future Play Store version (section 6).
6. **Samsung and Google built-ins can't be hooked into. We can only learn from them.**
   - Circle to Search is built on a system-only API, behind a `signature|privileged` permission that ordinary apps can't get [S16].
   - Circle to Search is the model to copy: hold the bar, tap a word, translate [S27][S28].
   - Chrome's Touch to Search does the same inside Chrome [S22].
7. **Setup cost (one time).**
   - Install over a USB cable.
   - Possibly tap **Allow restricted settings**. Since Android 15, sideloaded apps have both accessibility and "Display over other apps" locked until the user allows them [S9][S10].
   - Turn on the service.
   - Choose the floating Accessibility button.
   - Set the app's battery use to Unrestricted. Samsung may otherwise switch the service off [S31] (user report via the vendor).
8. **If the app is sold later**, the accessibility route is allowed on Google Play only with an in-app disclosure, a Play Console declaration and a video. It is not eligible for the "accessibility tool" flag. It must not read content from windows that block capture (`FLAG_SECURE`) [S34][S35][S36]. Section 6 has the details.

---

## 2. Per-approach × per-app table (the deliverable)

Terms:

- **Text tree:** the accessibility information an app gives the system [S6].
- **Window screenshot:** the accessibility service's own screenshot of one window [S1].
- **2 taps:** tap the floating button, then tap the word.
- **Play?:** whether the approach would be allowed in a Google Play listing (section 6).

| App | Approach | Word under the finger | Surrounding text | Title / source | Taps per lookup | Speed (estimate) | Confidence | Play? |
|---|---|---|---|---|---|---|---|---|
| **Chrome** | A. Accessibility text tree | **Yes, exact.** Chrome answers character-location requests [S19][S3]. | **Yes:** the paragraph's text. Neighbouring nodes are joined when links split a sentence. | URL bar text when the toolbar is visible [S21] (Medium). Otherwise Active Source pre-set to "Chrome". | 2 | Under 0.1 s | **High** (read in source); confirm with the probe app | Yes, with conditions ① |
| Chrome | B. Window screenshot + ML Kit OCR | Yes (OCR word boxes [S17]) | Visible lines only | OCR of the URL bar if visible | 2 | 0.2–0.6 s | Medium-High | Yes, with conditions ① |
| Chrome | C. MediaProjection + OCR + bubble | Yes | Visible lines only | No | 2, plus a consent dialog after every unlock [S11] | 0.2–0.6 s | Medium | Yes ② |
| Chrome | D. Be the "digital assistant" app | Yes (screenshot) [S15] | Possibly the page text (assist data) [S15] | Possibly | 2 (hold the nav bar, tap) | ~0.5 s | Low | Unverified ③ |
| Chrome | E. Built-ins (Touch to Search, Circle to Search) | Google's own UI only [S22][S28] | Not to us | No | n/a | n/a | High (can't hook) | n/a |
| **Kindle** | A. Accessibility text tree | **Unknown.** Needs character locations, which Kindle may not provide. Otherwise combine with B. | **Likely:** paragraph text, as TalkBack reads it [S23]. Medium for our non-TalkBack service. | **No.** Active Source, pre-set to "Kindle". One Share per book can fill in the title (ticket 02). | 2. Or 3 if the user must tap the word inside our card. | Under 0.1 s | **Medium** | Yes, with conditions ①. Not if Kindle uses `FLAG_SECURE` [S36]. |
| Kindle | B. Window screenshot + ML Kit OCR | Yes, **if Kindle allows screenshots (unknown)** | Visible lines only. A sentence may start on the previous page. | No | 2 | 0.2–0.6 s | **Low-Medium** until checklist Part A | Same as above |
| Kindle | **A + B combined (recommended)** | OCR finds the word; the text tree gives the full paragraph | Paragraph, from the text tree | No | 2 | ~0.5 s | Medium | Same as above |
| Kindle | C. MediaProjection + OCR + bubble | Same as B, plus Kindle could hide just the capture [S4] | Visible lines | No | 2, plus consent after every unlock | 0.2–0.6 s | Low-Medium | Yes ② |
| Kindle | D. Digital assistant | Blocked if Kindle uses `FLAG_SECURE` [S15] | Possibly, through the same accessibility data [S15] | No | 2 | ~0.5 s | Low | Unverified ③ |
| Kindle | E. Circle to Search | Google's UI only. Refuses apps that block capture [S27]. | Not to us | No | n/a | n/a | High (can't hook) | n/a |
| **ReadEra** (PDF) | A. Accessibility text tree | **Probably not:** no evidence that ReadEra exposes PDF page text (Low) | Probably not | File name only if the toolbar is visible (Low). Active Source. | 2 | Under 0.1 s | Low | Yes, with conditions ① |
| ReadEra | **B. Window screenshot + ML Kit OCR (recommended)** | Yes | Visible lines (columns and hyphens need care) | No | 2 | 0.2–0.6 s | **Medium**; checklist Part E | Yes, with conditions ① |
| ReadEra | C. MediaProjection + OCR + bubble | Yes | Visible lines | No | 2, plus consent after every unlock | 0.2–0.6 s | Medium | Yes ② |
| **All three** | For comparison: select + Share / Process Text (ticket 02) | Yes, the selection | Only if the user selects the whole sentence | Kindle Share: title and author | 3–5 (hold, drag, Share, pick app) | Instant | High (Chrome), Medium (Kindle) | Yes ④ |

Speeds are my estimates for an S23-class phone and must be measured (Low). They are small next to the Meaning Engine, whose first words take about 1–4 seconds ([meaning-engine-options.md](meaning-engine-options.md), section 1).

**Play key** (section 6):

- ① Allowed only with all of these: in-app prominent disclosure and consent, a Play Console declaration with a video, and use documented in the listing [S34][S35]. Not eligible for `isAccessibilityTool` [S34]. Must not read `FLAG_SECURE` content [S36]. Precedent: Universal Copy reads on-screen text through accessibility, has 10M+ installs and is on Play [S31].
- ② Allowed with the `mediaProjection` foreground-service declaration and a video [S38]. Capture of `FLAG_SECURE` windows is black anyway. Precedent: Kaku, a Japanese pop-up dictionary that uses MediaProjection and OCR, is on Play [S32].
- ③ No Play rule found either way.
- ④ No special declaration needed.

---

## 3. Recommendation

### 3.1 What to build (v1, personal)

**One accessibility service, "Point mode", with a text-first, OCR-second pipeline.**

1. **Trigger.** The user taps a floating button. Two options:
   - **Android's own floating Accessibility button.** Our service asks for it with `flagRequestAccessibilityButton` and is told when it is tapped [S6][S7]. Samsung offers it under Settings › Accessibility › Accessibility shortcuts › Accessibility button [S8] (menu names vary by version).
   - **Our own small bubble**, drawn as an accessibility overlay. Accessibility overlays need no "Display over other apps" permission (section 4.1).
2. **Catch one tap.** The service shows a full-screen, see-through accessibility overlay.
   - The user taps the word. The overlay records the point and disappears.
   - The reader app never receives that tap, so Kindle won't turn the page.
   - The overlay doesn't hide the reader's text tree from us [S4].
3. **Text tree first.**
   - Find the deepest node with text whose on-screen box contains the point.
   - Ask for character locations (`EXTRA_DATA_TEXT_CHARACTER_LOCATION_KEY`) [S3].
   - If they come back (Chrome does [S19]), we have the exact word and its paragraph. Done.
4. **OCR second.**
   - Otherwise, take a screenshot of the reader's window only (`takeScreenshotOfWindow`, Android 14+). This leaves our own overlay out of the picture [S1].
   - Run ML Kit text recognition on a band around the tap. ML Kit returns every word with its box [S17].
   - Pick the word under the finger.
   - If step 3 gave a paragraph, find the OCR word in that paragraph's text. That gives the full sentence even where it wraps or crosses the visible edge.
   - Otherwise, rebuild the sentence from the OCR lines: join lines and remove line-end hyphens.
5. **Show the card.**
   - The sentence appears with the chosen word highlighted.
   - If the finger landed on the wrong word, the user taps the right word in the card. Fingers are imprecise on small text (Low, inference).
   - The Meaning Engine finds the full Expression ("turned it down") from the sentence. This is the same contract as on the PC.
6. **If both routes fail** (Kindle blocks screenshots and exposes no text): fall back to ticket 02's **Kindle Share** route.

**Why this and not MediaProjection:**

- The accessibility screenshot needs no consent dialog, no foreground service, no status-bar chip and no "Display over other apps".
- The service must be enabled anyway for the text tree, which is the only route that gives Chrome's exact word and Kindle's full paragraph.
- MediaProjection's consent is needed again after every phone lock on Android 15 QPR1 and later [S11].

**Privacy settings for the service:**

- Limit its events to Kindle, Chrome and ReadEra with `android:packageNames` (standard attribute [S6]).
- Read the screen only when the button is tapped.
- Don't subscribe to `typeAllMask`. Google warns that it is "resource intensive" [S6].

**Next step before building:** a tiny **probe app**, a throwaway prototype that Claude builds and installs over USB. It does only steps 1–4 and shows on screen:

- the node text it found;
- whether character locations came back;
- whether the window screenshot worked;
- what OCR read.

One short session in Kindle, ReadEra and Chrome then settles every "unknown" in the table. The checklist in section 8 is the no-code version of the same checks. It uses Universal Copy, a Play Store app that works the same way, as a stand-in.

### 3.2 Per app

| App | Recommended route | Taps | Confidence | Fallback |
|---|---|---|---|---|
| **Chrome** | Text tree with character locations | 2 | High | OCR (B) |
| **Kindle** | Text tree for the paragraph, plus window-screenshot OCR for the word (A+B) | 2 | Medium; depends on checklist Parts A and D | If screenshots are blocked: text tree only, and the user taps the word in the card (3 taps). If both are blocked: Share route (ticket 02). |
| **ReadEra** | Window-screenshot OCR (B) | 2 | Medium | Ticket 02's dictionary button |

**Optional 1-gesture variant (idea, untested):** drag our bubble onto the word and let go. The drop point is the word. The bubble's tip sits above the fingertip, so the finger doesn't hide the word. This is my design idea (Low). Try it in the probe app.

---

## 4. Approach details

### 4.1 Accessibility service

**What it can read.**

- A service that declares `canRetrieveWindowContent` can walk every window's tree of text and boxes [S6]. Its tools are `getWindows()`, `getRootInActiveWindow()` and `getBoundsInScreen()`.
- Character-level boxes: a service calls `refreshWithExtraData(EXTRA_DATA_TEXT_CHARACTER_LOCATION_KEY, start, length)` and receives one screen rectangle per character (up to 20,000 characters). "Null for characters that … are off the screen" [S3]. This only works if the app implements it.
  - Chrome implements it: `WebContentsAccessibilityImpl` handles both character-location keys [S19] (High).
  - Standard Android text views do too.
  - Kindle and ReadEra: unknown.
- `FLAG_SECURE` blocks screenshots, not the text tree. A window screenshot of a secure window fails with `ERROR_TAKE_SCREENSHOT_SECURE_WINDOW` [S1]. Play's policy exempts true accessibility tools from respecting `FLAG_SECURE`, which shows that the text stays reachable through accessibility [S36].
- **Apps can hide views from non-tools.**
  - Since Android 14, a view marked `accessibilityDataSensitive` is shown only to services that declare `isAccessibilityTool="true"` [S5].
  - The system reads that flag straight from the service's XML [S2]. Google Play is what polices it [S34].
  - For a sideloaded personal app this is technically a workaround if Kindle hides its text this way. It would not be allowed in a Play version (section 6).

**Catching the pointing tap.**

- A `TYPE_ACCESSIBILITY_OVERLAY` window can be created only by an enabled accessibility service. Even a full-screen, touchable one leaves the windows below "introspectable" [S4]. It needs no `SYSTEM_ALERT_WINDOW`; the service's own window token is used [S1].
- From Android 15, a service can also take raw touchscreen events with `setMotionEventSources(SOURCE_TOUCHSCREEN)`. These events "are not sent to the rest of the system" while it listens [S1][S2]. Touchscreen is in the allowed sources from the `android-15.0.0_r1` tag onward, not in 14 [S2].
  - The "observe without consuming" variant is a test-only API [S2], so an always-on "watch for a special gesture" design isn't available to normal apps.
  - The overlay is simpler.
- The Accessibility button can be a floating button with either navigation style. Gesture users also get a two-finger swipe up, and holding both volume keys is another shortcut [S7].

**Screenshots by the service.**

- `takeScreenshot` (Android 11+) and `takeScreenshotOfWindow` (Android 14+) need `canTakeScreenshot` in the service's XML [S1].
- Rate limit: one call per 333 ms. It was 1,000 ms in Android 11 [S1].
- No consent dialog. `takeScreenshotOfWindow` exists for "visual screen understanding" when an overlay covers the target window [S1].
- Android 14's screenshot-detection API reports only hardware-button screenshots, so reader apps aren't told about ours [S14] (Medium; the docs list what is detected, not accessibility screenshots by name).

**Sideloading and "restricted settings".**

- Android 13+ may lock an app's accessibility switch until the user opens App info › ⋮ › **Allow restricted settings** [S9].
- From Android 15, the Enhanced Confirmation module guards both **accessibility** and **"Display over other apps"** (`SYSTEM_ALERT_WINDOW`), among others [S10]. An app is guarded if:
  - it came from a local or downloaded file; or
  - the app that installed it isn't preinstalled or on the trusted-installer list [S10].
- **USB (ADB) installs:** by my reading of the code, an app installed with no installer package may still be guarded on a phone that has a trusted-installer list (Low; inference from source).
- Either way, the fix is the one-time "Allow restricted settings". Claude can also flip it during the USB install with the standard `adb shell appops set <package> ACCESS_RESTRICTED_SETTINGS allow` (Medium; untested on Samsung).
- During a phone call with an unknown number, the module can also block turning accessibility on [S10]. This doesn't matter for setup.

**Other gates.**

- **Android 17 Advanced Protection Mode** blocks accessibility services that aren't declared accessibility tools [S39] (news). It is an opt-in mode. Leave it off.
- **Google Play Protect's enhanced fraud protection** blocks apps that ask for accessibility when they were sideloaded from browsers, messaging apps or file managers. It only runs in pilot regions: first Singapore, Thailand, Brazil and India, later more, including Malaysia from April 2026 [S40]. A USB install isn't one of those sources (Medium).
- **Samsung's Auto Blocker** "blocks commands by USB cable" and apps from unauthorized sources. It is on by default only on phones that shipped with One UI 6.1.1 [S30]. The S23 shipped earlier, so it keeps its previous setting. Checklist Part G checks it.

**Battery and privacy.**

- The service costs almost nothing while idle if it subscribes to few events. Google warns that `typeAllMask` is "resource intensive" [S6].
- Chrome starts building its page text tree whenever any accessibility service is on. It tunes the work to the running services' needs and has an auto-disable path [S19][S20]. Some extra CPU while browsing is likely (Low; not measured).
- Samsung may switch accessibility services off to save battery. Universal Copy tells users to allow background running and turn off battery optimisation [S31] (vendor note).
- Privacy: the service *could* read any screen, and Android warns about this when the user turns it on [S9]. Mitigations:
  - the `packageNames` filter;
  - reading only on demand;
  - sending only the sentence to the Meaning Engine.

### 4.2 Screen capture + OCR

**On-device OCR (ML Kit text recognition v2).**

- Results come as blocks › lines › elements (words) › symbols, each with "bounding boxes, corner points, rotation information, confidence score" [S17].
- Latin script, which covers English, is the default. Real-time speed is expected "on most devices for Latin script" [S18].
- Size cost: the bundled model adds about 4 MB per architecture. The Play-services version adds about 260 KB but downloads the model on first use [S18].
- Characters should be at least 16×16 pixels [S18]. Book text on an S23 screen is well above that (inference).
- Sentence rebuilding and line-end hyphens are our job.
- Two-column PDFs need block order. ML Kit's blocks map to "a paragraph or column" [S17].

**Accessibility window screenshot vs MediaProjection:**

| | Accessibility `takeScreenshotOfWindow` [S1] | MediaProjection [S11] |
|---|---|---|
| Consent | Once, when the service is turned on | Before **each session**. A token can be used once (Android 14+). |
| Session ends | Never | When the phone locks, or from the status-bar chip (Android 15 QPR1+) |
| Visible signs | None | Large status-bar chip; foreground-service notification |
| Extra permissions | None | `FOREGROUND_SERVICE_MEDIA_PROJECTION`; an overlay for the bubble, which is itself a restricted setting for sideloaded apps [S10] |
| Blocked by `FLAG_SECURE` | Yes (secure-window error) | Yes (black) [S4] |
| Can an app hide only from this? | Not known | **Yes:** since Android 15, `setContentSensitivity` makes a window secure **during projection only** [S4]. Apps can also detect that they are being recorded [S13]. |
| Our own overlay in the picture | No (window-only capture) | Yes, unless we hide it first |

- **ADB shortcut for MediaProjection (if ever needed).** In Android's own code, the system's consent screen skips the dialog when the app holds the `PROJECT_MEDIA` app-op [S12]. `adb shell appops set <package> PROJECT_MEDIA allow` would remove the dialog. Read in source; untested on Samsung, which may change that screen (Low-Medium). The status-bar chip and the stop-on-lock would remain.
- **The bubble for MediaProjection.** This route needs a normal overlay ("Display over other apps"), which is guarded for sideloaded apps on Android 15+ [S10]. Proven pattern: Kaku uses `MediaProjection`, an `ImageReader`, Tesseract OCR and an overlay [S32].

### 4.3 Be the "digital assistant" app (worth knowing, not recommended)

- Any app can offer a `VoiceInteractionService` and be picked as the default assistant in Settings [S15].
- When summoned, it receives:
  - the screen's text structure (`onHandleAssist`);
  - a screenshot (`onHandleScreenshot`).
- Windows with `FLAG_SECURE` are left out [S15]. The assist text comes from the same accessibility data: "implementing accessibility support enables the assistant to obtain the information it needs" [S15].
- **Benefits:** no accessibility service, no restricted setting (the assistant role isn't in the guarded list [S10]) and no per-session consent.
- **Costs:**
  - It replaces Gemini or Google Assistant.
  - Circle to Search requires Google as the default digital assistant [S28], so the user would lose it.
  - How One UI's "hold the navigation bar" gesture behaves then is untested.
- Confidence **Low**. Not for v1.

### 4.4 Samsung and Google built-ins

- **Circle to Search** (Galaxy phones on Android 14 / One UI 6.1 and later [S27]):
  - Hold the Home button or navigation handle.
  - Tap or circle text.
  - "Select text" lets you **Copy** or **Translate** [S27].
  - It needs the internet [S27].
  - "Not supported in apps that prohibit screen capture due to security and copyright issues" [S27]. That makes it a free Kindle screenshot test.
  - Google's version also offers Translate and "Scroll and translate", and "may not work in some apps, such as banking" [S28].
  - **Hook:** none. Its platform API (`ContextualSearchManager`) is a system API behind `ACCESS_CONTEXTUAL_SEARCH`, a `signature|privileged` permission [S16].
  - **Lesson:** this is the gesture-and-tap feel the user is asking for. Its Translate uses Google Translate, not our Explanation.
- **Chrome Touch to Search:** tap a word in Chrome to see a Google panel. Pages can control whether it triggers [S22]. Same lesson; no hook.
- **Samsung text extraction:**
  - From One UI 8.5, the keyboard's "Extract text" is removed. Samsung points to the Camera's "Scan text" instead [S29].
  - The screenshot and Gallery "T" text extraction is for images. It takes many taps for a lookup.
  - Learn only.
- **Google Select to Speak:** tap the Accessibility button, then tap text, and it reads it aloud [S33]. It is Google's own "tap text on screen" accessibility tool, the same interaction we propose. It "only works on text that can be read" [S33].

### 4.5 What existing apps prove

| App | How it points | Shows that | Source |
|---|---|---|---|
| **Universal Copy** (Camel Corp, 10M+ installs, updated 21 Nov 2026) | Accessibility service. Launched from the notification, a tile, or a long press on Back or Home (Android 12–16). "Normal mode" picks text areas from the text tree. "Scanner mode" uses OCR. | Reading other apps' on-screen text through accessibility is a shipped, Play-approved pattern. Samsung battery settings can turn the service off. | [S31] |
| **Kaku** (open source, on Play and F-Droid) | Overlay plus `MediaProjection` plus Tesseract OCR. A pop-up Japanese dictionary over any app. | Screen capture + OCR + floating window works for a pop-up dictionary. | [S32] |
| **Select to Speak** (Google) | Accessibility button, then tap or drag over text | Google's own "tap on screen" accessibility pattern | [S33] |
| **Circle to Search** (Google/Samsung) | Hold the nav bar, tap a word | The target feel. It is also blocked by capture-blocking apps. | [S27][S28] |

---

## 5. App by app

### 5.1 Kindle (most important)

- **Accessibility: Kindle exposes book text to TalkBack** (High) [S23]. Amazon's table of TalkBack gestures:
  - "Read continuously and have the pages turn automatically".
  - Swipe to "the next content element … Usually … the next paragraph".
  - Navigate by characters, words or lines.
  - "Select text … To select a specific word, first navigate by words".

  Book support depends on the book's **"Nonvisual reading"** label [S24]:
  - Most reflowable books are "Readable in read aloud and braille".
  - "Print replica and image-based fixed layout Kindle books aren't readable". Those books need OCR.
- **Our non-TalkBack service: Medium.** Two ways Kindle could still hide the text from us:
  - building the tree only when TalkBack is on; or
  - marking the book view "data sensitive" [S5].

  Checklist Part D (Universal Copy, normal mode) tests exactly this.
- **Screen capture: unknown (no primary source).**
  - Amazon documents nothing either way.
  - The only explicit claim (Kindle uses `FLAG_SECURE`) comes from a 2026 SEO blog with no evidence [S26] (Low).
  - The ticket 01 research found the old Windows app reportedly didn't block capture (see [windows-capture.md](windows-capture.md)). That is a different app.
  - Checklist Parts A and B settle it in a minute.
  - Even if ordinary screenshots work, Kindle could hide its pages from MediaProjection only (Android 15 `setContentSensitivity`) [S4]. That is another reason to prefer the accessibility screenshot.
- **Title:** not shown while reading. Use the Active Source; our service knows the foreground app is Kindle. One Share per book (ticket 02) can supply the exact title and author.
- **Sentence across a page turn:** only the visible part is available, whether from OCR or, probably, from the text tree. Low impact; the card can say "sentence continues on the previous page".

### 5.2 ReadEra

- I found no ReadEra documentation about TalkBack or screen readers. PDF pages are most likely drawn as pictures, so expect **no page text in the text tree** (Low; inference).
- I found nothing suggesting it blocks screenshots. These are the user's own files.
- **Plan: OCR (B).** Checklist Part E checks both points.
- Ticket 02's dictionary-button route stays as the fallback.

### 5.3 Chrome

- **Text tree:**
  - Full page text, with character locations [S19][S3].
  - Chrome adjusts how much tree work it does to the accessibility services that are running. It detects "accessibility tools" through the same `isAccessibilityTool` flag [S20].
  - Expect it to work for our service (High mechanism; Medium until the probe app runs).
- **Title / URL:** Chrome's address bar is a standard text field in its toolbar layout [S21]. When the toolbar is visible, its text is readable (Medium).
- **Alternative, outside the ticket:** Firefox for Android runs desktop-style extensions [S41]. The part 1 browser extension could then give tap-a-word on web pages without any accessibility service. Worth a look in part 3 if Chrome's text tree disappoints.

---

## 6. If the app is sold later: Google Play and Kindle's terms

v1 stays personal and sideloaded, so none of this blocks v1. It matters only if the app is sold.

**Google Play:**

- **Accessibility service (routes A and B):** allowed for a non-accessibility app only with all of the following [S34][S35]:
  - in-app prominent disclosure and affirmative consent;
  - a Play Console declaration plus a video showing the disclosure and the feature;
  - the use documented in the listing.

  Also:
  - **`isAccessibilityTool` is only for apps whose primary purpose is supporting people with disabilities.** A language-learning dictionary doesn't qualify [S34].
  - Play says apps "must use more narrowly scoped APIs … in lieu of the Accessibility API when possible" [S35]. A reviewer could point to Process Text or Share (ticket 02). This is a review risk (Medium).
  - Universal Copy's approval shows that screen-text reading can pass [S31].
- **`FLAG_SECURE`:** Play requires every app "to respect the FLAG_SECURE declaration of other apps" and not to "create workarounds to bypass" it. True accessibility tools are exempt only if they don't send protected content off the device [S36][S37].
  - **If Kindle turns out to use `FLAG_SECURE`, a Play version must not read Kindle pages by any route**, because our Meaning Engine sends the sentence to a server.
  - If Kindle doesn't use it, this rule doesn't bite.
- **MediaProjection (route C):** allowed. Declare the `mediaProjection` foreground-service type, which Play describes as "Media or Content Projection and streaming or recording with MediaProjection API", and provide a video [S38]. Overlays are a special permission that the user grants in Settings [S35]. Precedent: Kaku [S32]. This is the **safer Play route**. It respects `FLAG_SECURE` automatically.
- **Assistant route (D):** no specific Play rule found.

**Kindle Store Terms of Use (updated 21 Oct 2026) [S25]:**

- Kindle Content is licensed "solely through Kindle Software … and solely for your personal, non-commercial use".
- "You may not attempt to bypass, modify, defeat, or otherwise circumvent any digital rights management system or other content protection or features used as part of the Service."
- **My reading, not legal advice:**
  - Using the text Kindle itself gives accessibility services, or OCR of a page Kindle lets be captured, isn't bypassing a protection.
  - **Working around a capture block would be.**
  - Sending one sentence per lookup to our own server is the user's personal use. A commercial product doing this at scale is a grey area to check before selling.

---

## 7. Top risks

1. **Kindle hides its text from non-TalkBack services** (unknown).
   - Mitigation: OCR, if screenshots are allowed.
   - For the personal build only, declaring our service an accessibility tool would get past "data sensitive" views [S5][S2]. It is not allowed on Play [S34].
2. **Kindle blocks screen capture** (unknown). Then all OCR routes, including Circle to Search, fail in Kindle.
   - Mitigation: text tree only, with the user tapping the word in the card (3 taps).
   - If both are blocked: the Share route (ticket 02).
3. **No character locations in Kindle.** The text tree then gives a paragraph but not the word. OCR (if allowed) or a tap in the card fills the gap.
4. **Setup friction for a sideloaded accessibility app:**
   - restricted settings [S9][S10];
   - Samsung switching the service off [S31];
   - Android 17 Advanced Protection if it is ever turned on [S39].

   Each needs one simple step, covered in the checklist or by Claude over USB.
5. **Finger precision.** Small text plus a fingertip means wrong-word hits. Mitigations: re-pick the word in the card, and possibly a pointer tip on the bubble.
6. **OCR edge cases:** two-column PDFs, hyphenation, italics, dark themes, sentences cut at the page edge. ML Kit gives boxes and confidence, so low-confidence results can fall back to "tap the word in the card" [S17].
7. **Privacy and trust.** A service that can read every screen. Keep it package-limited and on-demand, and never log screen text.
8. **Selling later.** The accessibility route carries Play review risk, and Play's `FLAG_SECURE` rule could rule out Kindle entirely. MediaProjection is the fallback design for a store version (section 6).

---

## 8. Phone checklist: "Can the phone point at a word?"

For ticket 09. One action per step. After each step, write down what you saw, or take a screenshot. To take a screenshot, press the **side button and volume down** together.

**What we're finding out:** does Kindle allow screenshots, and can an app like ours read Kindle's book text? We use a free Play Store app called **Universal Copy** as a stand-in for our future app, because it works the same way. It shows ads. You will remove it at the end.

### Part A: Does Kindle allow screenshots?

1. Open **Kindle**.
2. Open any book on a page with normal text.
3. Press the **side button and volume down** together.
4. Write down whether a message appeared, for example "Screenshots aren't allowed".
5. Open the **Gallery** app.
6. Open the newest picture.
7. Write down what it shows: the book page, a black picture, or nothing new.

### Part B: Circle to Search in Kindle

1. Go back to the Kindle book.
2. Touch and hold the **bar or Home button at the bottom of the screen**.
3. Write down what happens: a search screen, or a message that it isn't supported in this app.
4. If the search screen opened, tap one word in the book.
5. Write down whether just that word was chosen.
6. Swipe down or press Back to close it.

### Part C: Set up Universal Copy

1. Open the **Play Store**.
2. Search for **Universal Copy** (by Camel Corporation).
3. Tap **Install**.
4. Tap **Open**.
5. Follow its screens until it asks you to turn on its **accessibility** switch.
6. Turn the switch on, and tap **Allow** in the warning.
7. Write down whether Android showed a message about **restricted settings**.

### Part D: Can an app read Kindle's text?

1. Open the Kindle book again.
2. Swipe down from the top of the screen to open the notifications.
3. Tap **Universal Copy** in the notifications.
4. If it asks for a mode, tap **Normal** (not Scanner).
5. Take a screenshot.
6. Write down whether boxes appeared around the book's paragraphs or lines, or only around the buttons at the top and bottom.
7. Tap one paragraph of the book.
8. Write down what text Universal Copy shows. Is it the paragraph you tapped?
9. Press **Back** until you're in the book again.
10. Start Universal Copy again from the notifications.
11. This time tap **Scanner**.
12. If Android asks whether to share one app or the entire screen, choose **entire screen**.
13. If Android then shows a **Start** button, tap it.
14. Write down whether it found the book's text, or showed a black or empty screen.

### Part E: The same in ReadEra

1. Open **ReadEra**.
2. Open your test PDF.
3. Take a screenshot, then check in **Gallery** that it shows the page.
4. Start **Universal Copy** from the notifications.
5. Tap **Normal**.
6. Write down whether boxes appeared around the PDF's text.
7. Press **Back**.
8. Start Universal Copy again and tap **Scanner**.
9. Write down whether it found the PDF's text.

### Part F: The same in Chrome

1. Open **Chrome** and open any English article.
2. Start **Universal Copy** from the notifications.
3. Tap **Normal**.
4. Write down whether boxes appeared around the article's paragraphs.

### Part G: Two phone settings

1. Open **Settings**.
2. Tap **Display**, then **Navigation bar**.
3. Write down whether it says **Buttons** or **Swipe gestures**.
4. Go back to the main **Settings** page.
5. Tap **Security and privacy**.
6. Tap **Auto Blocker**.
7. Write down whether it is **on** or **off**. Don't change it.

### Part H: Clean up

1. Open **Settings**.
2. Tap **Apps**.
3. Tap **Universal Copy**.
4. Tap **Uninstall**, then **OK**.

**How to read the results** (for Claude):

| Result | Meaning |
|---|---|
| A: black picture or a block message | Kindle blocks capture. OCR is out for Kindle. |
| B: "not supported" message | Same conclusion as above. |
| D6: boxes around the paragraphs | Kindle gives its text to non-TalkBack services. Route A works for Kindle. |
| D6: buttons only | Kindle hides its text from us. |
| D14, E9: text found | OCR works there. |
| C7: restricted message | Our app will need "Allow restricted settings" too, unless the ADB command works. |

---

## 9. Not verified (left for the phone check or the probe app)

- Whether Kindle for Android blocks screenshots or screen capture (Parts A, B).
- Whether Kindle's text reaches a non-TalkBack service, and whether Kindle provides character locations. The character locations need the probe app.
- Whether ReadEra exposes PDF text, and whether it allows screenshots (Part E).
- Whether a USB-installed app still hits "restricted settings" on this phone, and whether the `appops` commands work on One UI.
- The real speed of window screenshot plus ML Kit OCR on the S23.
- Whether the drag-the-bubble-onto-the-word gesture feels better than tap-then-tap.
- How One UI's nav-bar hold behaves if a non-Google assistant is the default (route D).

---

## Sources

**Android platform (primary)**

- [S1] AOSP `AccessibilityService.java` at `android-17.0.0_r2`: `takeScreenshot`, `takeScreenshotOfWindow` ("machine learning-based visual screen understanding"), `ERROR_TAKE_SCREENSHOT_SECURE_WINDOW`, `ACCESSIBILITY_TAKE_SCREENSHOT_REQUEST_INTERVAL_TIMES_MS = 333`, `onMotionEvent`, overlay window token. Compared with tags `android-11.0.0_r1` (1000 ms, no window screenshot), `android-13.0.0_r1` and `android-14.0.0_r1` (window screenshot added). https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/accessibilityservice/AccessibilityService.java
- [S2] AOSP `AccessibilityServiceInfo.java` at `android-14.0.0_r1`, `android-15.0.0_r1`, `android-16.0.0_r1` and `android-17.0.0_r2`: `SOURCE_TOUCHSCREEN` allowed in motion-event sources from 15; `setObservedMotionEventSources` is `@TestApi`; `isAccessibilityTool` read from the service XML. https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/accessibilityservice/AccessibilityServiceInfo.java
- [S3] AOSP `AccessibilityNodeInfo.java` at `android-17.0.0_r2`: `EXTRA_DATA_TEXT_CHARACTER_LOCATION_KEY` (RectF per character, null off screen, max 20,000). https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/view/accessibility/AccessibilityNodeInfo.java
- [S4] AOSP `WindowManager.java` at `android-17.0.0_r2`: `TYPE_ACCESSIBILITY_OVERLAY` (windows below stay introspectable); `FLAG_SECURE` and `View#setContentSensitivity` (secure during media projection). https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/view/WindowManager.java
- [S5] AOSP `View.java` at `android-17.0.0_r2`: `setAccessibilityDataSensitive` ("only allow interactions from AccessibilityServices with the isAccessibilityTool property set to true"). https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/view/View.java
- [S6] Android docs, "Create your own accessibility service" (`canRetrieveWindowContent`, `flagRequestAccessibilityButton`, `AccessibilityButtonController`, "typeAllMask can be resource intensive"). https://developer.android.com/guide/topics/ui/accessibility/service
- [S7] Google Android Accessibility Help, accessibility button and shortcuts (floating button, two-finger swipe, volume keys). https://support.google.com/accessibility/android/answer/7650693?hl=en
- [S8] Samsung US, "Advanced accessibility settings and apps on your Galaxy phone" (Accessibility shortcuts › Accessibility button; Installed apps). https://www.samsung.com/us/support/answer/ANS10001906/
- [S9] Google Android Help, "Allow restricted settings". https://support.google.com/android/answer/12623953?hl=en
- [S10] AOSP Permission module `EnhancedConfirmationService.java` at `android-15.0.0_r1`, `android-16.0.0_r1` and `android-17.0.0_r2`: protected settings include `BIND_ACCESSIBILITY_SERVICE` and `SYSTEM_ALERT_WINDOW`; guarded install sources; untrusted-call restriction. https://android.googlesource.com/platform/packages/modules/Permission/+/refs/tags/android-17.0.0_r2/service/java/com/android/ecm/EnhancedConfirmationService.java
- [S11] Android docs, Media projection (consent per session, token used once, status-bar chip and stop on lock in Android 15 QPR1). https://developer.android.com/media/grow/media-projection
- [S12] AOSP SystemUI `MediaProjectionPermissionActivity.java` and `MediaProjectionManagerService.java` at `android-17.0.0_r2` (`hasProjectionPermission` = `PROJECT_MEDIA` app-op allowed means no dialog). https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/packages/SystemUI/src/com/android/systemui/mediaprojection/permission/MediaProjectionPermissionActivity.java
- [S13] Android 15 features, "Screen recording detection". https://developer.android.com/about/versions/15/features#screen-recording-detection
- [S14] Android 14, screenshot detection (hardware-button screenshots only). https://developer.android.com/about/versions/14/features/screenshot-detection
- [S15] Android docs, "Optimizing contextual content for the Assistant" (assist structure and screenshot, `FLAG_SECURE` exclusion, implementing your own assistant). https://developer.android.com/training/articles/assistant
- [S16] AOSP `ContextualSearchManager.java` (`@SystemApi`) and core `AndroidManifest.xml` (`ACCESS_CONTEXTUAL_SEARCH`, `signature|privileged`) at `android-17.0.0_r2`. https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r2/core/java/android/app/contextualsearch/ContextualSearchManager.java

**ML Kit (primary)**

- [S17] ML Kit Text Recognition v2 overview (blocks, lines, elements, symbols; boxes, rotation, confidence). https://developers.google.com/ml-kit/vision/text-recognition/v2
- [S18] ML Kit Text Recognition v2 for Android (bundled vs unbundled size; 16×16 px per character; real-time for Latin). https://developers.google.com/ml-kit/vision/text-recognition/v2/android

**Chrome (primary)**

- [S19] Chromium `WebContentsAccessibilityImpl.java` (handles `EXTRA_DATA_TEXT_CHARACTER_LOCATION_KEY` and `…_IN_WINDOW_KEY`; AX mode from running services; auto-disable). https://chromium.googlesource.com/chromium/src/+/HEAD/content/public/android/java/src/org/chromium/content/browser/accessibility/WebContentsAccessibilityImpl.java
- [S20] Chromium `AccessibilityState.java` (heuristics for screen readers, "complex user interaction" services, password managers; `isAccessibilityToolPresent`). https://chromium.googlesource.com/chromium/src/+/HEAD/ui/accessibility/android/java/src/org/chromium/ui/accessibility/AccessibilityState.java
- [S21] Chromium `location_bar.xml` (includes the `url_bar` layout). https://chromium.googlesource.com/chromium/src/+/HEAD/chrome/browser/ui/android/omnibox/java/res/layout/location_bar.xml
- [S22] Chrome for Developers, "Manage the triggering of touch to search". https://developer.chrome.com/blog/tap-to-search

**Kindle (primary unless marked)**

- [S23] Amazon Help, "Use TalkBack with the Kindle App on Android" (paragraph elements; characters, words, lines; select a word). https://www.amazon.com/gp/help/customer/display.html?nodeId=GFEDJC3YY98GPZW7
- [S24] Amazon Help, "Learn About Accessibility Information for Kindle Books" (nonvisual reading labels; print replica and image-based books not readable). https://www.amazon.com/gp/help/customer/display.html?nodeId=TzZzGnAX8N8zL1qWfT
- [S25] Amazon, Kindle Store Terms of Use (last updated 21 Oct 2026). https://www.amazon.com/gp/help/customer/display.html?nodeId=201014950
- [S26] TextMuncher blog, "Kindle Android Copy Text Blocked?" (May 2026, updated Oct 2026; claims `FLAG_SECURE` without evidence) **(user report / SEO blog)**. https://textmuncher.com/blog/kindle-android-copy-text-blocked

**Samsung and Google built-ins (primary)**

- [S27] Samsung US, "How to use Circle to Search on your Galaxy phone or tablet" (One UI 6.1+; Select text, Copy, Translate; not supported in apps that prohibit screen capture). https://www.samsung.com/us/support/answer/ANS10000939/
- [S28] Google Search Help, Circle to Search (Google must be the default digital assistant; Translate; may not work in some apps). https://support.google.com/websearch/answer/14508957?hl=en
- [S29] Samsung (UAE), "I cannot see the Extract text menu in the Samsung Keyboard" (removed from One UI 8.5; use Camera's Scan text). https://www.samsung.com/ae/support/mobile-devices/i-cannot-see-the-extract-text-menu-in-the-samsung-keyboard-on-my-galaxy-s26-series/
- [S30] Samsung US, "Use Auto Blocker to protect apps and data on your Galaxy phone". https://www.samsung.com/us/support/answer/ANS10003636

**Existing apps**

- [S31] Universal Copy on Google Play (accessibility service; Normal and Scanner/OCR modes; triggers; battery note; 10M+ installs; updated 21 Nov 2026). https://play.google.com/store/apps/details?id=com.camel.corp.universalcopy
- [S32] Kaku: README and `MainService.java` (`MediaProjection`, `ImageReader`) and `OcrRunnable.kt` (Tesseract), plus the F-Droid listing (overlay permission; on Play). https://github.com/0xbad1d3a5/Kaku and https://f-droid.org/en/packages/ca.fuwafuwa.kaku/
- [S33] Google Android Accessibility Help, Select to Speak. https://support.google.com/accessibility/android/answer/7349565?hl=en

**Google Play policy (primary)**

- [S34] Play Console Help, "Use of the AccessibilityService API" (disclosure and consent, declaration and video, `isAccessibilityTool` eligibility, examples of non-tools). https://support.google.com/googleplay/android-developer/answer/10964491?hl=en
- [S35] Play Policy, "Permissions and APIs that Access Sensitive Information" (Accessibility API rules; "use more narrowly scoped APIs"; special permissions such as `SYSTEM_ALERT_WINDOW`). https://support.google.com/googleplay/android-developer/answer/9888170?hl=en
- [S36] Play Policy, "Device and Network Abuse" (Flag Secure requirements; accessibility-tool exemption only if content isn't sent off the device). https://support.google.com/googleplay/android-developer/answer/9888379?hl=en
- [S37] Play Console Help, "Protect your app … with security flags FLAG_SECURE and REQUIRE_SECURE_ENV". https://support.google.com/googleplay/android-developer/answer/14638385?hl=en
- [S38] Play Console Help, foreground service types (`mediaProjection` use case and video). https://support.google.com/googleplay/android-developer/answer/13392821?hl=en

**News and other**

- [S39] The Hacker News, "Android 17 blocks non-accessibility apps from accessibility services under Advanced Protection", Mar 2026 **(news)**. https://thehackernews.com/2026/03/android-17-blocks-non-accessibility.html
- [S40] Google India blog, "Launching enhanced fraud protection pilot in India", Oct 2024 (blocks sideloaded apps requesting accessibility from internet-sideloading sources; earlier pilots in Singapore, Thailand and Brazil), and Google Malaysia blog, Apr 2026 (rollout to Malaysia). https://blog.google/intl/en-in/products/launching-enhanced-fraud-protection-pilot-in-india/ and https://malaysia.googleblog.com/2026/04/google-launches-enhanced-protection-in.html
- [S41] Mozilla Add-ons blog, "A new world of open extensions on Firefox for Android has arrived", 14 Dec 2023. https://blog.mozilla.org/addons/2023/12/14/a-new-world-of-open-extensions-on-firefox-for-android-has-arrived/
