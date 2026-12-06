using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using RealtimeDictionary.MeaningEngine;
using RealtimeDictionary.Storage;
using Font = DocumentFormat.OpenXml.Spreadsheet.Font;
using SheetColumn = DocumentFormat.OpenXml.Spreadsheet.Column;

namespace RealtimeDictionary.Export;

/// <summary>
/// The full backup: one Excel workbook with a sheet each for the Lookups, their answers, the
/// Reading Sources and the Known Expressions, so the reader's data is never locked in the app.
/// The sheets read right to left with Persian headings; times are in this PC's time, as dates
/// Excel can sort. Written with Microsoft's Open XML library (MIT licence).
/// </summary>
public static partial class BackupWorkbook
{
    /// <summary>The sheet of the saved Lookups, the first in the workbook.</summary>
    public const string LookupsSheet = "کلمه‌ها";

    /// <summary>The sheet of every answer the Lookups got, the rejected ones too.</summary>
    public const string AnswersSheet = "جواب‌ها";

    /// <summary>The sheet of the Reading Sources.</summary>
    public const string SourcesSheet = "منبع‌ها";

    /// <summary>The sheet of the Expressions marked Known.</summary>
    public const string KnownSheet = "بلدم";

    /// <summary>The most characters Excel holds in one cell.</summary>
    private const int MostInACell = 32_767;

    // The cell styles of the stylesheet below, by their place in it.
    private const uint Plain = 0;
    private const uint Heading = 1;
    private const uint Time = 2;
    private const uint Dollars = 3;

    /// <summary>What started a Lookup, as the reader calls it.</summary>
    private static readonly IReadOnlyDictionary<string, string> StartedBy = new Dictionary<string, string>
    {
        ["ctrl-click"] = "Ctrl+کلیک",
        ["double-click"] = "دوبار کلیک",
        ["dictionary-mode"] = "حالت دیکشنری",
    };

    /// <param name="zone">The time zone the reader's times are shown in: this PC's.</param>
    public static void Write(NotebookBackup backup, Stream to, TimeZoneInfo zone)
    {
        using var document = SpreadsheetDocument.Create(to, SpreadsheetDocumentType.Workbook);
        var book = document.AddWorkbookPart();
        book.Workbook = new Workbook();
        var sheets = book.Workbook.AppendChild(new Sheets());
        book.AddNewPart<WorkbookStylesPart>().Stylesheet = Styles();
        DateTime Local(string utc) => LocalTime(utc, zone);

        AddSheet(book, sheets, LookupsSheet, backup.Lookups,
        [
            new("زمان", 17, l => Local(l.CreatedAt)),
            new("عبارت", 24, l => l.DictionaryForm),
            new("جمله", 60, l => l.Sentence),
            new("معنی", 50, l => Answer(l.AnswerOnShow).Line("MEANING")),
            new("معادل‌ها", 30, l => Answer(l.AnswerOnShow).Line("EQUIVALENTS")),
            new("منبع", 30, l => l.SourceId == Notebook.GeneralId ? AnkiFile.GeneralName : l.SourceName),
            new("وب‌سایت", 20, l => l.Website),
            new("بلدم", 8, l => YesNo(l.Known)),
            new("جواب خوب نبود", 12, l => YesNo(l.Flagged)),
            new("یادداشت", 30, l => l.FlagNote),
            new("دفعه‌های دیده‌شدن", 10, l => l.Seen),
            new("فرستاده به Anki", 12, l => YesNo(l.SentToAnki)),
            new("هزینه (دلار)", 11, l => l.CostNanoUsd / 1_000_000_000m),
            new("عبارت در جمله", 20, l => l.Expression),
            new("کلمه‌ی اشاره‌شده", 14, l => l.PointedWord),
            new("کلمه‌های پررنگ", 20, l => l.Highlight),
            new("بخش نشان‌داده‌شده", 40, l => l.ShownPart),
            new("متن فرستاده‌شده", 40, l => l.SentText),
            new("زبان توضیح", 10, l => Language(l.ExplanationLanguage)),
            new("برنامه‌ی خواندن", 12, l => l.ReadingApp),
            new("شروع با", 12, l => StartedBy.GetValueOrDefault(l.StartedBy, l.StartedBy)),
            new("تا اولین کلمه‌ها (میلی‌ثانیه)", 14, l => l.FirstWordsMs),
            new("تا دیدن معنی (میلی‌ثانیه)", 14, l => l.FirstViewMs),
            new("شناسه", 38, l => l.Id.ToString("D")),
            new("شناسه‌ی منبع", 38, l => l.SourceId.ToString("D")),
        ]);

        // Each answer with its lines in columns, and as the model wrote them.
        var lookups = backup.Lookups.ToDictionary(lookup => lookup.Id);
        AddSheet(book, sheets, AnswersSheet, backup.Answers,
        [
            new("شناسه‌ی کلمه", 38, a => a.LookupId.ToString("D")),
            new("شماره", 7, a => a.Position),
            new("زمان", 17, a => Local(a.CreatedAt)),
            new("نشان داده می‌شود", 10, a => YesNo(a.OnShow)),
            new("ردشده", 8, a => YesNo(a.Rejected)),
            new("عبارت", 24, a => Answer(a.Lines).DictionaryForm),
            new("تلفظ", 16, a => Answer(a.Lines).Line("PRONUNCIATION")),
            new("نوع", 14, a => KindLabels.In(lookups.TryGetValue(a.LookupId, out var l) ? l.ExplanationLanguage : "", Answer(a.Lines).Line("KIND"))),
            new("معنی", 50, a => Answer(a.Lines).Line("MEANING")),
            new("معادل‌ها", 30, a => Answer(a.Lines).Line("EQUIVALENTS")),
            new("همه‌ی خط‌ها", 50, a => a.Lines),
            new("مثال و توضیح بیشتر", 50, a => a.More),
            new("شرکت", 14, a => a.Company),
            new("مدل", 18, a => a.Model),
            new("سطح تلاش مدل", 10, a => a.Effort),
            new("نسخه‌ی دستور", 10, a => a.PromptVersion),
        ]);

        AddSheet(book, sheets, SourcesSheet, backup.Sources,
        [
            new("نام", 40, s => s.General ? AnkiFile.GeneralName : s.Name),
            new("وب‌سایت", 20, s => s.Website),
            new("کلمه‌ها", 8, s => s.Lookups),
            new("نشانی", 50, s => s.Address),
            new("زمان", 17, s => Local(s.CreatedAt)),
            new("شناسه", 38, s => s.Id.ToString("D")),
        ]);

        AddSheet(book, sheets, KnownSheet, backup.Known,
        [
            new("عبارت", 30, k => k.DictionaryForm),
            new("زمان علامت", 17, k => Local(k.MarkedAt)),
        ]);

        book.Workbook.Save();
    }

    private sealed record Column<T>(string Name, double Width, Func<T, object?> Value);

    /// <summary>A sheet: its headings on a first row that stays in view, then a row for each item.</summary>
    private static void AddSheet<T>(WorkbookPart book, Sheets sheets, string name, IEnumerable<T> items, IReadOnlyList<Column<T>> columns)
    {
        var part = book.AddNewPart<WorksheetPart>();
        var data = new SheetData();
        var row = 1u;
        data.Append(RowOf(row, columns.Select(column => (object?)column.Name), Heading));
        foreach (var item in items)
            data.Append(RowOf(++row, columns.Select(column => column.Value(item)), Plain));

        var view = new SheetView { WorkbookViewId = 0, RightToLeft = true };
        view.Append(new Pane { VerticalSplit = 1, TopLeftCell = "A2", ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen });
        var widths = new Columns(columns.Select((column, at) =>
            new SheetColumn { Min = (uint)at + 1, Max = (uint)at + 1, Width = column.Width, CustomWidth = true }));
        part.Worksheet = new Worksheet(new SheetViews(view), widths, data);

        sheets.Append(new Sheet { Id = book.GetIdOfPart(part), SheetId = (uint)sheets.ChildElements.Count + 1, Name = name });
    }

    private static Row RowOf(uint number, IEnumerable<object?> values, uint style)
    {
        var row = new Row { RowIndex = number };
        var at = 0;
        foreach (var value in values)
        {
            var place = $"{ColumnName(at++)}{number}";
            switch (value)
            {
                case null:
                    break;
                case int whole:
                    row.Append(new Cell { CellReference = place, CellValue = new CellValue(whole), DataType = CellValues.Number, StyleIndex = style });
                    break;
                case decimal money:
                    row.Append(new Cell { CellReference = place, CellValue = new CellValue(money), DataType = CellValues.Number, StyleIndex = Dollars });
                    break;
                case DateTime time:
                    row.Append(new Cell { CellReference = place, CellValue = new CellValue(time.ToOADate().ToString(CultureInfo.InvariantCulture)), StyleIndex = Time });
                    break;
                default:
                    if (Fit(value.ToString() ?? "") is not { Length: > 0 } text) break;
                    row.Append(new Cell
                    {
                        CellReference = place,
                        DataType = CellValues.InlineString,
                        InlineString = new InlineString(new Text(text) { Space = SpaceProcessingModeValues.Preserve }),
                        StyleIndex = style,
                    });
                    break;
            }
        }
        return row;
    }

    /// <summary>A column's name in Excel: A to Z, then AA and on.</summary>
    private static string ColumnName(int at) => at < 26 ? ((char)('A' + at)).ToString() : ColumnName(at / 26 - 1) + (char)('A' + at % 26);

    /// <summary>
    /// Text as a cell can hold it: without the few characters the workbook's XML can't carry,
    /// no longer than Excel takes, and with any "_x0041_" kept as written: Excel would read it
    /// as the code of a character.
    /// </summary>
    private static string Fit(string text)
    {
        var kept = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                kept.Append(c).Append(text[++i]);
            else if (!char.IsSurrogate(c) && (c >= ' ' || c is '\t' or '\n' or '\r') && c is not '￾' and not '￿')
                kept.Append(c);
        }
        // Cut where no character is split in two.
        var length = Math.Min(kept.Length, MostInACell);
        if (length < kept.Length && char.IsHighSurrogate(kept[length - 1])) length--;
        return CharacterCode().Replace(kept.ToString(0, length), "_x005F_");
    }

    /// <summary>An underscore that starts what Excel reads as the code of a character, such as "_x0041_".</summary>
    [GeneratedRegex("_(?=x[0-9A-Fa-f]{4}_)")]
    private static partial Regex CharacterCode();

    /// <summary>A time from the file (UTC) in the reader's time zone, as Excel keeps dates.</summary>
    private static DateTime LocalTime(string utc, TimeZoneInfo zone) => TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.Parse(utc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal), zone);

    private static string YesNo(bool yes) => yes ? "بله" : "نه";

    private static string Language(string language) => language switch
    {
        "Persian" => "فارسی",
        "English" => "انگلیسی",
        _ => language,
    };

    private static Explanation Answer(string lines) => new(LabelledAnswer.LinesFrom(lines));

    /// <summary>The styles the cells use: plain, the headings in bold, times as date and hour, and dollars.</summary>
    private static Stylesheet Styles() => new(
        new NumberingFormats(
            new NumberingFormat { NumberFormatId = 164, FormatCode = "yyyy-mm-dd hh:mm" },
            new NumberingFormat { NumberFormatId = 165, FormatCode = "0.0000" }) { Count = 2 },
        new Fonts(
            new Font(new FontSize { Val = 11 }, new FontName { Val = "Calibri" }),
            new Font(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" })) { Count = 2 },
        new Fills(
            new Fill(new PatternFill { PatternType = PatternValues.None }),
            new Fill(new PatternFill { PatternType = PatternValues.Gray125 })) { Count = 2 },
        new Borders(new Border(new LeftBorder(), new RightBorder(), new TopBorder(), new BottomBorder(), new DiagonalBorder())) { Count = 1 },
        new CellStyleFormats(new CellFormat { NumberFormatId = 0, FontId = 0, FillId = 0, BorderId = 0 }) { Count = 1 },
        new CellFormats(
            new CellFormat { NumberFormatId = 0, FontId = 0, FillId = 0, BorderId = 0, FormatId = 0 },
            new CellFormat { NumberFormatId = 0, FontId = 1, FillId = 0, BorderId = 0, FormatId = 0, ApplyFont = true },
            new CellFormat { NumberFormatId = 164, FontId = 0, FillId = 0, BorderId = 0, FormatId = 0, ApplyNumberFormat = true },
            new CellFormat { NumberFormatId = 165, FontId = 0, FillId = 0, BorderId = 0, FormatId = 0, ApplyNumberFormat = true }) { Count = 4 },
        new CellStyles(new CellStyle { Name = "Normal", FormatId = 0, BuiltinId = 0 }) { Count = 1 });
}
