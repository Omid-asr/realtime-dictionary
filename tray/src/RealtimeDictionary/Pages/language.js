// The language of the app's two windows. The pages are written in Persian. When the reader
// chooses English as the Explanation Language, the tray app serves them with lang="en"
// dir="ltr", and this script, loaded before the others, puts the page's words in English
// before it is first shown; the scripts' own words go through t(). Every Persian text of the
// pages is a key of ENGLISH: a tray test checks that none is missing.
"use strict";

/** The windows' Persian words and their English. An English "one|many" is said by its number, {n}. */
const ENGLISH = {
  "دیکشنری": "Dictionary",
  "نمای کلی": "Overview",
  "دفترچه‌ی کلمه‌ها": "Notebook",
  "جست‌وجو": "Lookup",
  "جست‌وجوهای این ماه": "lookups",
  "پنل": "Panel",
  "سایت‌های خاموش": "Sites turned off",
  "برنامه‌های خواندن": "Reading apps",
  "برنامه": "App",
  "وارد کردن کلید": "Enter the key",
  "این ماه": "This month",
  "معنیِ ردشده": "meanings rejected",
  "«جواب خوب نبود»": "“Not a good answer”",
  "دلار هزینه": "dollars spent",
  "جست‌وجو در دفترچه…": "Search the Notebook…",
  "جست‌وجو در دفترچه": "Search the Notebook",
  "ترتیب": "Order",
  "تازه‌ترین": "Newest",
  "بر اساس منبع": "By source",
  "الفبا": "A–Z",
  "فقط:": "Only:",
  "عمومی": "General",
  "بلدم": "I know it",
  "انتخاب چند کلمه": "Choose several",
  "کلمه‌هایی که هنوز به Anki نرفته‌اند و «بلدم» نخورده‌اند، در یک فایل": "The words not yet sent to Anki and not marked “I know it”, in one file",
  "خروجی برای": "Export for",
  "همه‌ی دفترچه در یک فایل Excel": "The whole Notebook in one Excel file",
  "پشتیبان کامل": "Full backup",
  "کلمه‌های بیشتر": "More words",
  "انتخاب همه": "Choose all",
  "انتقال به منبع دیگر…": "Move to another source…",
  "پاک کردن": "Delete",
  "تمام": "Done",
  "+ کلیک روی کلمه": "+ click on a word",
  "راه اصلی. همیشه کار می‌کند، حتی وقتی دو راه پایین روشن‌اند. در برنامه‌های خواندن ویندوز هم کار می‌کند.": "The main way. It always works, even when the two below are on. It works in the Windows reading apps too.",
  "همیشه روشن": "Always on",
  "دوبار کلیک روی کلمه": "Double-click on a word",
  "وقتی روشن است، دوبار کلیک برای انتخاب کردن کلمه هم یک جست‌وجوی پولی حساب می‌شود.": "While it is on, a double-click to select a word is also a paid Lookup.",
  "حالت دیکشنری": "Dictionary Mode",
  "تا وقتی روشن است، مکث کوتاه روی هر کلمه یک جست‌وجوی پولی است. با دو بار زدن": "While it is on, a short rest on any word is a paid Lookup. Pressing",
  "هم روشن و خاموش می‌شود.": "twice also turns it on and off.",
  "خاموش کردن موقت": "Pause",
  "تا دوباره روشنش نکنید، هیچ جست‌وجویی انجام نمی‌شود.": "Until you turn it back on, no Lookup is made.",
  "زبان توضیح": "Explanation Language",
  "زبان معنی‌ها، و زبان پنجره‌ها، منوی کنار ساعت و پنل. کلمه‌های ذخیره‌شده به زبان خودشان می‌مانند.": "The language of the meanings, and of the windows, the tray menu and the panel. Saved words stay in their own language.",
  "فارسی": "فارسی",
  "مدل": "Model",
  "Sonnet پیش‌فرض است. Haiku خیلی ارزان‌تر است، ولی در آزمایش فقط حدود نیمی از جواب‌های فارسی‌اش طبیعی بود. Opus تقریباً هم‌کیفیت Sonnet است، با حدود دو برابر هزینه.": "Sonnet is the default. Haiku is far cheaper, but in testing only about half of its Persian answers read as native. Opus is about as good as Sonnet, at about twice the cost.",
  "اندازه‌ی نوشته": "Text size",
  "از پنل بعدی دیده می‌شود.": "It shows from the next panel.",
  "کوچک": "Small",
  "متوسط": "Medium",
  "بزرگ": "Large",
  "جای پنل": "Where the panel sits",
  "اگر پنل را با ماوس جابه‌جا کرده‌اید، پنل بعدی دوباره خودش جایی باز می‌شود که پاراگراف را نپوشاند.": "If you have dragged the panel, the next one finds its own place again, where it doesn't cover the paragraph.",
  "برگرداندن به جای اول": "Put the panel back",
  "پنل به جای اول برگشت.": "The panel is back in its own place.",
  "در این سایت‌ها": "On these sites,",
  "+ کلیک هیچ کاری نمی‌کند و چیزی هم ذخیره نمی‌شود. با ✕ دوباره روشن می‌شود.": "+ click does nothing, and nothing is saved. ✕ turns a site back on.",
  "هیچ سایتی خاموش نیست.": "No site is turned off.",
  "نشانی سایت": "The site's address",
  "افزودن": "Add",
  "راه دیگر: وقتی در همان سایت هستید، از پایین پنل «در این سایت خاموش شود» را بزنید.": "Another way: while you are on the site, click “Turn off on this site” at the bottom of the panel.",
  "در این برنامه‌های ویندوز هم": "In these Windows programs too,",
  "+ کلیک روی کلمه معنی‌اش را نشان می‌دهد. در برنامه‌ای که خاموش است، کلیک به خود برنامه می‌رسد.": "+ click on a word shows its meaning. In a program turned off, the click is the program's own.",
  "ویندوزِ این کامپیوتر متن انگلیسی را نمی‌خواند.": "Windows on this PC can't read English text.",
  "تا آن را اضافه نکنید، دیکشنری در این برنامه‌ها کاری نمی‌کند. در تنظیمات ویندوز، در «زمان و زبان» ← «زبان و منطقه»، زبان English (United States) را اضافه کنید، بعد دیکشنری را ببندید و دوباره باز کنید.": "Until you add it, the dictionary does nothing in these programs. In Windows' Settings, under “Time & language” → “Language & region”, add English (United States), then close the dictionary and open it again.",
  "+ افزودن برنامه": "+ Add a program",
  "راه دیگر: وقتی در همان برنامه هستید، از پایین پنل «در این برنامه خاموش شود» را بزنید.": "Another way: while you are in the program, click “Turn off in this program” at the bottom of the panel.",
  "امتحان‌شده": "Tried",
  "امتحان‌نشده": "Not tried",
  "دیکشنری در این‌ها هنوز آزموده نشده است. اگر در یکی درست کار نکرد، خاموشش کنید.": "The dictionary hasn't been tried in these yet. If it doesn't work well in one, turn it off.",
  "افزوده‌ی شما": "Added by you",
  "برداشتن از فهرست": "Take off the list",
  "برداشتن از فهرست: {app}": "Take off the list: {app}",
  "کدام برنامه؟": "Which program?",
  "برنامه‌هایی که الان پنجره‌ای باز دارند. اگر برنامه‌ای که می‌خواهید اینجا نیست، اول بازش کنید.": "The programs with a window open now. If the one you want isn't here, open it first.",
  "هیچ برنامه‌ی دیگری الان پنجره‌ای باز ندارد. اول برنامه را باز کنید، بعد دوباره «افزودن برنامه» را بزنید.": "No other program has a window open now. Open the program first, then click “Add a program” again.",
  "اجرا با روشن شدن ویندوز": "Start with Windows",
  "برنامه بی‌صدا کنار ساعت می‌نشیند.": "The app sits quietly by the clock.",
  "کلید حساب Anthropic": "Anthropic API key",
  "تغییر": "Change",
  "بستن کامل برنامه": "Exit the app",
  "تا دوباره بازش نکنید، دیکشنری کار نمی‌کند.": "Until you open it again, the dictionary doesn't work.",
  "بستن برنامه": "Exit",
  "دیکشنری معنی کلمه‌ها را از Claude می‌گیرد و برای این کار کلید حساب Anthropic شما را لازم دارد. کلید را از کنسول Anthropic بردارید و اینجا بچسبانید.": "The dictionary gets the meanings of words from Claude, and for that it needs your Anthropic API key. Copy the key from the Anthropic Console and paste it here.",
  "کلید رمزشده و فقط روی همین کامپیوتر نگه داشته می‌شود. بعد از ذخیره، فقط چهار حرف آخرش نشان داده می‌شود.": "The key is kept encrypted, on this PC only. Once it is saved, only its last four characters are shown.",
  "ذخیره‌ی کلید": "Save the key",
  "انصراف": "Cancel",
  "بستن پنجره (برنامه کنار ساعت می‌ماند)": "Close the window (the app stays by the clock)",
  "بستن پنجره": "Close the window",
  "📖 دیکشنری": "📖 Dictionary",
  "📒 دفترچه‌ی کلمه‌ها": "📒 Notebook",
  "⚙ تنظیمات و پنجره‌ی اصلی": "⚙ Settings and the main window",
  "←": "→",

  "کلید حساب Anthropic وارد نشده است": "The Anthropic API key isn't entered",
  "تا کلید را وارد نکنید، معنی کلمه‌های تازه نمی‌آید.": "Until you enter the key, no new meanings come.",
  "متوقف": "Stopped",
  "Anthropic کلید واردشده را قبول نکرد": "Anthropic didn't accept the key",
  "کلید ممکن است باطل یا اشتباه باشد. کلید درست را از کنسول Anthropic بردارید و دوباره وارد کنید.": "The key may be revoked or wrong. Copy the right key from the Anthropic Console and enter it again.",
  "دیکشنری موقتاً خاموش است": "The dictionary is paused",
  "موقتاً خاموش": "Paused",
  "آماده": "Ready",
  "یادآوری": "reminder",
  "توقف": "stop",
  "{n} دلار: {what}": "${n}: {what}",
  "جست‌وجو تا اول ماه بعد متوقف است": "Lookups are stopped until the first of next month",
  "هزینه‌ی این ماه به {stop} دلار رسید. دفترچه و کلمه‌هایی که قبلاً دیده‌اید مثل همیشه کار می‌کنند.": "This month's cost reached ${stop}. The Notebook and the words you have looked up before work as always.",
  "سقف ماهانه‌ی حساب Anthropic پر شده است، هرچند شمارنده‌ی این برنامه کمتر نشان می‌دهد. دفترچه مثل همیشه کار می‌کند.": "The Anthropic account's monthly limit is reached, though this app's count shows less. The Notebook works as always.",
  "به اینترنت وصل نیست": "Not connected to the internet",
  "معنی کلمه‌های تازه نمی‌آید. دفترچه و کلمه‌هایی که قبلاً دیده‌اید بدون اینترنت کار می‌کنند.": "No new meanings come. The Notebook and the words you have looked up before work without the internet.",
  "بدون اینترنت": "No internet",
  "دوباره امتحان کن": "Try again",
  "هنوز به اینترنت وصل نیست.": "Still not connected to the internet.",
  "وصل شد.": "Connected.",
  "هزینه‌ی این ماه از {reminder} دلار گذشت": "This month's cost passed ${reminder}",
  "مصرف عادی حدود ۵ دلار در ماه است. در {stop} دلار، جست‌وجو تا آخر ماه متوقف می‌شود.": "Normal use is about $5 a month. At ${stop}, Lookups stop until the end of the month.",

  "جواب‌های بد: این ماه هیچ.": "Bad answers: none this month.",
  "جواب‌های بد: حدود ۱ از هر {n} جست‌وجو.": "Bad answers: about 1 in every {n} Lookups.",
  " میانگین زمان تا دیدن معنی: {n} ثانیه.": " Average time to see the meaning: {n} seconds.",
  "این نسخه‌ی آزمایشی نمی‌تواند خودش همراه ویندوز روشن شود. نسخه‌ی نصب‌شده می‌تواند.": "This test copy can't start with Windows by itself. The installed copy can.",
  "وارد نشده": "Not entered",
  "✕ پذیرفته نشد": "✕ Not accepted",
  "✓ وارد شده، پایانش ": "✓ Entered, ending ",
  "وارد کردن": "Enter",
  "برنامه‌ی دیکشنری جواب نداد.": "The dictionary app didn't answer.",
  "تنظیم ذخیره نشد. دوباره امتحان کنید.": "The setting wasn't saved. Try again.",
  "برنامه بسته نشد. از منوی کنار ساعت «خروج» را بزنید.": "The app didn't close. Choose “Exit” in the menu by the clock.",
  "کلید خالی است. آن را اینجا بچسبانید.": "The key is empty. Paste it here.",
  "کلید ذخیره شد.": "The key is saved.",
  "کلید ذخیره نشد. دوباره امتحان کنید.": "The key wasn't saved. Try again.",
  "روشن کردن دوباره": "Turn back on",
  "روشن کردن دوباره: {site}": "Turn back on: {site}",
  "نشانی سایت را بنویسید.": "Write the site's address.",
  "این نشانی یک سایت نیست.": "That isn't a site's address.",
  "{n} دلار": "${n}",
  "{lookups} جست‌وجو · {rejected} معنیِ ردشده · {flagged} «جواب خوب نبود»": "{lookups} Lookups · {rejected} meanings rejected · {flagged} “Not a good answer”",

  "هنوز کلمه‌ای در دفترچه نیست. معنی هر کلمه‌ای که در مرورگر ببینید، اینجا ذخیره می‌شود.": "No words in the Notebook yet. The meaning of every word you look up in the browser is saved here.",
  "چیزی پیدا نشد.": "Nothing found.",
  "انجام نشد. دوباره امتحان کنید.": "That didn't work. Try again.",
  "دفترچه باز نشد. دوباره امتحان کنید.": "The Notebook didn't open. Try again.",
  "{shown} تا از {n} کلمه": "{shown} of {n} words",
  "{n} کلمه": "{n} word|{n} words",
  "تغییر نام": "Rename",
  "پاک کردن همه": "Delete all",
  "انتخاب {word}": "Choose {word}",
  "{n} بار دیده‌شده": "seen {n} time|seen {n} times",
  "یک بار دیده‌شده": "seen once",
  "جواب خوب نبود": "Not a good answer",
  "✓ بلدم": "✓ I know it",
  "برگرداندن به فهرست اصلی": "Back to the main list",
  "این کلمه را بلدم: از فهرست اصلی برود": "I know this word: take it off the main list",
  "یادداشت یا برداشتن علامت": "A note, or take the mark off",
  "علامت بزنید تا برای بررسی کیفیت جمع شود": "Mark it, to collect it for the quality check",
  "امروز": "Today",
  "دیروز": "Yesterday",
  "{n} روز پیش": "{n} days ago",
  "هفته‌ی پیش": "Last week",
  "این کلمه باز نشد. دوباره امتحان کنید.": "This word didn't open. Try again.",
  "به «بلدم» رفت. با «بلدم» در بالای دفترچه پیدا می‌شود.": "Moved to “I know it”. Find it with “I know it” at the top of the Notebook.",
  "از «بلدم» درآمد و به فهرست برگشت.": "Taken out of “I know it”, and back on the list.",
  "مثلاً: معادل‌ها طبیعی نیستند": "For example: the meaning is too vague",
  "یادداشت کوتاه": "Short note",
  "چه چیزی خوب نبود؟ یک یادداشت کوتاه، اگر بخواهید. جواب‌های علامت‌خورده برای بررسی کیفیت جمع می‌شوند.": "What wasn't good? A short note, if you like. Marked answers are collected for the quality check.",
  "علامت «جواب خوب نبود» خورد.": "Marked “Not a good answer”.",
  "علامت «جواب خوب نبود» برداشته شد.": "The “Not a good answer” mark is off.",
  "ثبت": "Save",
  "برداشتن علامت": "Take the mark off",
  "منبع": "Source",
  " · همین‌جاست": " · it's here",
  "منبع تازه، مثلاً نام یک کتاب": "A new source, such as the name of a book",
  "نام منبع تازه": "Name of the new source",
  "این کلمه به کدام منبع برود؟": "Which source should this word go to?",
  "این {n} کلمه به کدام منبع بروند؟": "Which source should these {n} words go to?",
  "انتقال به منبع دیگر": "Move to another source",
  "انتقال": "Move",
  "نام منبع تازه را بنویسید.": "Write the name of the new source.",
  "منتقل شد.": "Moved.",
  "{n} کلمه منتقل شد.": "{n} words moved.",
  "{name} در این جمله از دفترچه پاک شود؟": "Delete {name} in this sentence from the Notebook?",
  "{n} کلمه از دفترچه پاک شود؟": "Delete {n} words from the Notebook?",
  "پاک شد.": "Deleted.",
  "{n} کلمه پاک شد.": "{n} words deleted.",
  "همه‌ی {n} کلمه‌ی «{name}» از دفترچه پاک شود؟": "Delete the {n} word of “{name}” from the Notebook?|Delete all {n} words of “{name}” from the Notebook?",
  "هزینه‌ی این جست‌وجوها در حساب هزینه‌ها می‌ماند.": "What these Lookups cost stays in the cost record.",
  "پاک کردن از دفترچه": "Delete from the Notebook",
  "پاک شود": "Delete",
  "نام تازه": "New name",
  "تغییر نام منبع": "Rename the source",
  "ذخیره": "Save",
  "نام منبع عوض شد.": "The source is renamed.",
  "{n} کلمه انتخاب شده": "{n} word chosen|{n} words chosen",
  "روی کلمه‌ها بزنید تا انتخاب شوند.": "Click words to choose them.",
  "پشتیبان ذخیره شد.": "The backup is saved.",
  "کلمه‌ی تازه‌ای برای Anki نیست.": "No new words for Anki.",
  "{n} کارت در فایل ذخیره شد. در Anki با Import واردش کنید.": "{n} card saved in the file. Bring it into Anki with Import.|{n} cards saved in the file. Bring them into Anki with Import.",
  "فایل ذخیره نشد. دوباره یا در جای دیگری امتحان کنید.": "The file wasn't saved. Try again, or somewhere else.",

  "مدل‌ها": "Models",
  "مدل‌های شرکت‌های دیگر را در بخش «مدل‌ها» اضافه کنید.": "Add models from other companies in the Models section.",
  "برای مدل‌های Claude. رمزشده، فقط روی همین کامپیوتر نگه داشته می‌شود.": "For Claude's models. Kept encrypted, on this PC only.",
  "+ افزودن مدل": "+ Add a model",
  "دستورهای دیکشنری فقط روی Sonnet آزموده شده‌اند. کیفیت جواب‌های مدل‌های دیگر معلوم نیست.": "The dictionary's instructions were checked on Sonnet only. How well other models answer is unknown.",
  "جمله‌هایی که جست‌وجو می‌کنید برای شرکتی فرستاده می‌شوند که مدلش انتخاب شده است.": "The sentences you look up are sent to the company whose model is chosen.",
  "این برنامه هزینه‌ی همه‌ی شرکت‌ها را با هم حساب می‌کند، ولی سقف خرج حساب Anthropic فقط مدل‌های Claude را نگه می‌دارد. در حساب هر شرکت دیگر هم سقف خرج بگذارید.": "This app counts every company's cost together, but the Anthropic account's spending limit holds only Claude's models. Set a spending limit in each other company's account too.",
  "کلید حساب {name}": "{name} API key",
  "+ مدل دیگری از {name}": "+ Another model from {name}",
  "برداشتن": "Remove",
  "برداشتن: {name}": "Remove: {name}",
  "هر میلیون توکن: ورودی {input} دلار، خروجی {output} دلار": "Per million tokens: input ${input}, output ${output}",
  " (قیمتی که خودتان نوشتید)": " (the price you typed)",
  "شرکت دیگر": "Another company",
  "افزودن مدل": "Add a model",
  "مدل از کدام شرکت؟": "A model from which company?",
  "«شرکت دیگر» یعنی هر شرکتی که رابط برنامه‌نویسی‌اش به سبک OpenAI است. نام و نشانی‌اش را خودتان می‌نویسید.": "“Another company” is any company whose API is in the OpenAI style. You write its name and address.",
  "وصل کردن {name}": "Connect {name}",
  "وصل کردن شرکت دیگر": "Connect another company",
  "کلید تازه برای {name}": "A new key for {name}",
  "نام شرکت": "The company's name",
  "نشانی رابط شرکت": "The address of the company's API",
  "نشانی را از راهنمای همان شرکت بردارید: نشانی‌ای که برای ابزارهای سازگار با OpenAI می‌دهد.": "Take the address from the company's own documentation: the one it gives for OpenAI-compatible tools.",
  "کلید را اینجا بچسبانید": "Paste the key here",
  "وصل شدن": "Connect",
  "در حال وصل شدن…": "Connecting…",
  "نام و نشانی شرکت را بنویسید.": "Write the company's name and address.",
  "این نشانی درست نیست. نشانی کامل را بنویسید، مثلاً https://api.example.com/v1": "That address isn't right. Write the whole address, such as https://api.example.com/v1",
  "یک مدل از {name}": "A model from {name}",
  "در حال گرفتن فهرست مدل‌ها…": "Getting the list of models…",
  "این شرکت هیچ مدلی برای نوشتن جواب نداد.": "This company listed no model that answers in words.",
  "اضافه شده": "added",
  "قیمتش را برنامه نمی‌داند": "the app doesn't know its price",
  "ورودی": "Input",
  "خروجی": "Output",
  "قیمت این مدل را برنامه نمی‌داند، و بی‌قیمت نمی‌شود هزینه را نگه داشت. قیمت‌ها را از صفحه‌ی قیمت‌های همان شرکت بنویسید، به دلار برای هر میلیون توکن:": "The app doesn't know this model's price, and without one it can't keep count of the cost. Write its prices from the company's price page, in dollars per million tokens:",
  "جست‌وجو در مدل‌ها…": "Search the models…",
  "جست‌وجو در مدل‌ها": "Search the models",
  "امتحان، توضیح یک کلمه در یک جمله است. هزینه‌اش، معمولاً کمتر از یک سنت، در حساب هزینه‌ها می‌آید.": "The trial explains one word in one sentence. What it costs, usually less than a cent, goes in the cost record.",
  "امتحان و افزودن": "Try it and add it",
  "یک مدل انتخاب کنید.": "Choose a model.",
  "هر دو قیمت را به دلار بنویسید، مثلاً ۰٫۵.": "Write both prices in dollars, such as 0.5.",
  "امتحان {name}": "Trying {name}",
  "در حال توضیح یک کلمه…": "Explaining one word…",
  "✓ اضافه شد. حالا در بخش «جست‌وجو» می‌شود انتخابش کرد.": "✓ Added. It can be chosen in the Lookup section now.",
  "اضافه نشد.": "Not added.",
  "جمله‌ی امتحان:": "The sentence tried:",
  "{seconds} ثانیه، {cost} دلار": "{seconds} seconds, ${cost}",
  "همین مدل جواب بدهد": "Answer with this model",
  "امتحان مدل دیگر": "Try another model",
  "بستن": "Close",
  "{name} اضافه شد.": "{name} is added.",
  "حالا {name} جواب می‌دهد.": "{name} answers now.",
  "{name} از فهرست مدل‌ها برداشته شود؟": "Remove {name} from the models?",
  "این مدل الان جواب می‌دهد. بعد از برداشتن، Sonnet جواب می‌دهد.": "This model answers now. Once it is removed, Sonnet answers.",
  "برداشتن مدل": "Remove the model",
  "کلید {name} و مدل‌هایش برداشته شود؟": "Remove the {name} key and its models?",
  "کلید از این کامپیوتر پاک می‌شود. هزینه‌ی جست‌وجوهای قبلی در حساب هزینه‌ها می‌ماند.": "The key is deleted from this PC. What earlier Lookups cost stays in the cost record.",
  "برداشتن شرکت": "Remove the company",
  "برداشته شد.": "Removed.",
  "این شرکت کلید را قبول نکرد. کلید درست را از حساب‌تان در سایت همان شرکت بردارید.": "The company didn't accept the key. Copy the right key from your account on its website.",
  "کلید این شرکت روی این کامپیوتر پیدا نشد. کلید را دوباره وارد کنید.": "This company's key wasn't found on this PC. Enter the key again.",
  "حساب شما در این شرکت اعتبار ندارد. اول در سایت همان شرکت اعتبار بخرید.": "Your account at this company has no credit. Buy credit on its website first.",
  "این شرکت چنین مدلی ندارد، یا در این نشانی رابطی پیدا نشد.": "The company has no such model, or no API was found at that address.",
  "به این شرکت وصل نشد. اینترنت و نشانی را ببینید.": "Couldn't reach the company. Check the internet connection and the address.",
  "این شرکت الان جواب نمی‌دهد یا درخواست‌ها زیاد بوده. کمی بعد دوباره امتحان کنید.": "The company isn't answering now, or had too many requests. Try again in a little while.",
  "مدل جواب داد، ولی نه به شکلی که دیکشنری لازم دارد. این مدل به کار دیکشنری نمی‌آید.": "The model answered, but not in the form the dictionary needs. This model won't do for the dictionary.",
  "قیمت این مدل را بنویسید. بی‌قیمت نمی‌شود هزینه را نگه داشت.": "Write this model's prices. Without them, the cost can't be kept count of.",
  "هزینه‌ی این ماه به {stop} دلار رسیده است. تا اول ماه بعد امتحان هم انجام نمی‌شود.": "This month's cost reached ${stop}. Until the first of next month, no trial is made either.",
  "شرکت دیگری همین نام را دارد. نام دیگری بنویسید.": "Another company has that name. Write another name."
};

/** Whether the windows speak English: the tray app serves the page with lang="en" then. */
const IN_ENGLISH = document.documentElement.lang === "en";

/** A number as the windows write it: in Persian, in Persian digits with the Persian decimal point. */
const figure = value => IN_ENGLISH ? String(value) : String(value).replace(/\d/g, d => "۰۱۲۳۴۵۶۷۸۹"[Number(d)]).replace(/\./g, "٫");

/**
 * A text of the windows in the reader's language. Each {name} in it is filled from values, a
 * number as figure() writes it. An English "one|many" is "one" when values.n is 1.
 * @param {string} persian
 * @param {Record<string, string | number>} values
 */
function t(persian, values = {}) {
  let text = IN_ENGLISH ? ENGLISH[persian] ?? persian : persian;
  if (IN_ENGLISH && text.includes("|")) {
    const [one, many] = text.split("|");
    text = values.n === 1 ? one : many;
  }
  return text.replace(/\{(\w+)\}/g, (whole, name) => {
    const value = values[name];
    return value === undefined ? whole : typeof value === "number" ? figure(value) : value;
  });
}

/** A date as the windows write it: in Persian, by the Persian calendar. */
function dateText(/** @type {Date} */ date) {
  return date.toLocaleDateString(IN_ENGLISH ? "en-GB" : "fa-IR", { day: "numeric", month: "long", year: "numeric" });
}

/**
 * A text with a name in it, such as a page's or an Expression's, at its {name}: the name is
 * kept as one piece, whichever way it reads.
 * @param {string} persian
 * @param {string} name
 * @param {Record<string, string | number>} values
 * @returns {(Node | string)[]}
 */
function withName(persian, name, values = {}) {
  const [before, after = ""] = t(persian, values).split("{name}");
  const kept = document.createElement("bdi");
  kept.textContent = name;
  return [before, kept, after];
}

/**
 * Whether the page is in another language than the one the reader has chosen: then it is read
 * again, and the tray app serves it in the new one.
 */
function inOtherLanguage(/** @type {{ explanationLanguage?: string }} */ settings) {
  return (settings.explanationLanguage === "English") !== IN_ENGLISH;
}

// In English, the page's own words: an element marked data-key by the text of ENGLISH it
// names (its Persian has another English elsewhere: «جست‌وجو» is "Lookup" in the side list,
// "lookups" under the month's count); an element marked data-whole as one text (its words
// are in another order in English); every other text and the attributes that are read out,
// each on its own. Then the page is shown (see windows.css).
if (IN_ENGLISH) {
  for (const element of /** @type {NodeListOf<HTMLElement>} */ (document.querySelectorAll("[data-key]")))
    element.textContent = t(/** @type {string} */ (element.dataset.key));
  for (const element of document.querySelectorAll("[data-whole]"))
    element.textContent = t(/** @type {string} */ (element.textContent).replace(/\s+/g, " ").trim());
  const texts = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  for (let node = texts.nextNode(); node; node = texts.nextNode()) {
    const text = /** @type {string} */ (node.nodeValue).trim();
    if (Object.hasOwn(ENGLISH, text)) node.nodeValue = /** @type {string} */ (node.nodeValue).replace(text, ENGLISH[text]);
  }
  for (const element of document.querySelectorAll("[title], [aria-label], [placeholder]")) {
    for (const name of ["title", "aria-label", "placeholder"]) {
      const value = element.getAttribute(name);
      if (value !== null && Object.hasOwn(ENGLISH, value)) element.setAttribute(name, ENGLISH[value]);
    }
  }
  document.title = t(document.title);
  document.documentElement.classList.add("in-english");
}
