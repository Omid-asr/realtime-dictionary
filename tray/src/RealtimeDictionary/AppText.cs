using System.Globalization;

namespace RealtimeDictionary;

/// <summary>
/// The app's own words outside its pages: the tray menu, the icon's tooltip, the windows'
/// titles, Windows' "Save as" windows, the app's Windows notifications and the notice by the
/// pointer over the reading apps, in the language the reader chose. The pages carry their own
/// (Pages/language.js).
/// </summary>
internal sealed record AppText
{
    public required string AppName { get; init; }
    public required string WhilePaused { get; init; }
    public required string WhileStopped { get; init; }
    public required string WhileOffline { get; init; }

    /// <summary>The notification when the month's cost passes $10. The amounts are <see cref="ModelAccess"/>'s own.</summary>
    public required string ReminderTitle { get; init; }
    public required string ReminderText { get; init; }

    /// <summary>The notification when Lookups stop: at $20, or at Anthropic's spend limit.</summary>
    public required string StopTitle { get; init; }
    public required string MonthLimitText { get; init; }
    public required string SpendLimitText { get; init; }

    public required string OpenMainWindow { get; init; }
    public required string DictionaryMode { get; init; }
    public required string DoubleClick { get; init; }
    public required string Pause { get; init; }
    public required string Exit { get; init; }
    public required string SaveAnkiTitle { get; init; }
    public required string AnkiFileKind { get; init; }
    public required string SaveBackupTitle { get; init; }
    public required string BackupFileKind { get; init; }
    public required string NoWebView { get; init; }

    /// <summary>The notice by the pointer when Ctrl twice turns Dictionary Mode on or off, in the pages' own words (DICTIONARY_MODE_NOTICES in the extension's main.js).</summary>
    public required string DictionaryModeOn { get; init; }
    public required string DictionaryModeOnButPaused { get; init; }
    public required string DictionaryModeOff { get; init; }

    /// <summary>Whether these words read right to left.</summary>
    public required bool RightToLeft { get; init; }

    public static AppText In(AppChoicesNow choices) => choices.InEnglish ? English : Persian;

    /// <summary>The Windows notification for an <see cref="ModelAccess.Announced"/>: its title and its line.</summary>
    public (string Title, string Text) Notification(Announcement announced) => announced switch
    {
        Announcement.CostReminder => (ReminderTitle, ReminderText),
        Announcement.MonthLimit => (StopTitle, MonthLimitText),
        Announcement.SpendLimit => (StopTitle, SpendLimitText),
        _ => throw new ArgumentOutOfRangeException(nameof(announced), announced, null),
    };

    /// <summary>A whole number in Persian digits.</summary>
    private static string InPersianDigits(int number) =>
        string.Concat(number.ToString(CultureInfo.InvariantCulture).Select(digit => (char)('۰' + (digit - '0'))));

    private static readonly AppText Persian = new()
    {
        AppName = "دیکشنری",
        WhilePaused = "دیکشنری: موقتاً خاموش",
        WhileStopped = "دیکشنری: متوقف",
        WhileOffline = "دیکشنری: بدون اینترنت",
        ReminderTitle = $"هزینه‌ی این ماه از {InPersianDigits(ModelAccess.ReminderAtUsd)} دلار گذشت",
        ReminderText = $"مصرف عادی حدود ۵ دلار در ماه است. در {InPersianDigits(ModelAccess.StopAtUsd)} دلار، جست‌وجو تا آخر ماه متوقف می‌شود.",
        StopTitle = "جست‌وجو تا اول ماه بعد متوقف شد",
        MonthLimitText = $"هزینه‌ی این ماه به {InPersianDigits(ModelAccess.StopAtUsd)} دلار رسید. دفترچه‌ی کلمه‌ها مثل همیشه کار می‌کند.",
        SpendLimitText = "سقف ماهانه‌ی حساب پر شده است. دفترچه‌ی کلمه‌ها مثل همیشه کار می‌کند.",
        OpenMainWindow = "باز کردن پنجره‌ی اصلی",
        DictionaryMode = "حالت دیکشنری",
        DoubleClick = "دوبار کلیک روی کلمه",
        Pause = "خاموش کردن موقت",
        Exit = "خروج از برنامه",
        SaveAnkiTitle = "ذخیره‌ی فایل برای Anki",
        AnkiFileKind = "فایل متنی (*.txt)|*.txt",
        SaveBackupTitle = "ذخیره‌ی پشتیبان کامل",
        BackupFileKind = "فایل Excel (*.xlsx)|*.xlsx",
        NoWebView = "این پنجره باز نشد، چون بخشِ نمایشِ صفحه‌ی ویندوز (WebView2) روی این کامپیوتر نیست. دیکشنری همچنان کار می‌کند.",
        DictionaryModeOn = "حالت دیکشنری روشن شد",
        DictionaryModeOnButPaused = "حالت دیکشنری روشن شد، ولی دیکشنری موقتاً خاموش است",
        DictionaryModeOff = "حالت دیکشنری خاموش شد",
        RightToLeft = true,
    };

    private static readonly AppText English = new()
    {
        AppName = "Dictionary",
        WhilePaused = "Dictionary: paused",
        WhileStopped = "Dictionary: stopped",
        WhileOffline = "Dictionary: no internet",
        ReminderTitle = $"This month's cost passed ${ModelAccess.ReminderAtUsd}",
        ReminderText = $"Normal use is about $5 a month. At ${ModelAccess.StopAtUsd}, Lookups stop until the end of the month.",
        StopTitle = "Lookups stopped until next month",
        MonthLimitText = $"This month's cost reached ${ModelAccess.StopAtUsd}. The Notebook works as always.",
        SpendLimitText = "The account's monthly limit is reached. The Notebook works as always.",
        OpenMainWindow = "Open the main window",
        DictionaryMode = "Dictionary Mode",
        DoubleClick = "Double-click on a word",
        Pause = "Pause",
        Exit = "Exit",
        SaveAnkiTitle = "Save the file for Anki",
        AnkiFileKind = "Text file (*.txt)|*.txt",
        SaveBackupTitle = "Save the full backup",
        BackupFileKind = "Excel file (*.xlsx)|*.xlsx",
        NoWebView = "This window didn't open: Windows' part that shows pages (WebView2) isn't on this PC. The dictionary still works.",
        DictionaryModeOn = "Dictionary Mode is on",
        DictionaryModeOnButPaused = "Dictionary Mode is on, but the dictionary is paused",
        DictionaryModeOff = "Dictionary Mode is off",
        RightToLeft = false,
    };
}
