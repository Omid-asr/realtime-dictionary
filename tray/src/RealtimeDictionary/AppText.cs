namespace RealtimeDictionary;

/// <summary>
/// The app's own words outside its pages: the tray menu, the icon's tooltip, the windows'
/// titles and Windows' "Save as" windows, in the language the reader chose. The pages carry
/// their own (Pages/language.js).
/// </summary>
internal sealed record AppText
{
    public required string AppName { get; init; }
    public required string WhilePaused { get; init; }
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

    /// <summary>Whether these words read right to left.</summary>
    public required bool RightToLeft { get; init; }

    public static AppText In(AppChoicesNow choices) => choices.InEnglish ? English : Persian;

    private static readonly AppText Persian = new()
    {
        AppName = "دیکشنری",
        WhilePaused = "دیکشنری: موقتاً خاموش",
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
        RightToLeft = true,
    };

    private static readonly AppText English = new()
    {
        AppName = "Dictionary",
        WhilePaused = "Dictionary: paused",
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
        RightToLeft = false,
    };
}
