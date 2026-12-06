using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Spreadsheet;

namespace RealtimeDictionary.Tests.Support;

/// <summary>An Excel workbook as a reader sees it: each sheet, by name, as rows of cell texts.</summary>
public sealed class WorkbookFile
{
    /// <summary>The sheets' names, in their order in the workbook.</summary>
    public IReadOnlyList<string> SheetNames { get; }

    /// <summary>What in the file breaks the Open XML rules: Excel would offer to repair a file with any.</summary>
    public IReadOnlyList<string> Faults { get; }

    private readonly Dictionary<string, List<Dictionary<string, string>>> _sheets = [];
    private readonly Dictionary<string, bool> _rightToLeft = [];

    public WorkbookFile(string path)
    {
        using var document = SpreadsheetDocument.Open(path, isEditable: false);
        Faults = [.. new OpenXmlValidator().Validate(document).Select(fault => $"{fault.Path?.XPath}: {fault.Description}")];
        var book = document.WorkbookPart!;
        var names = new List<string>();
        foreach (var sheet in book.Workbook!.Sheets!.Elements<Sheet>())
        {
            var name = sheet.Name!.Value!;
            names.Add(name);
            var part = (WorksheetPart)book.GetPartById(sheet.Id!.Value!);
            var worksheet = part.Worksheet!;
            var rows = worksheet.GetFirstChild<SheetData>()!.Elements<Row>().ToList();
            var headings = rows[0].Elements<Cell>().Select(TextOf).ToList();
            _sheets[name] = [.. rows.Skip(1).Select(row => row.Elements<Cell>()
                .ToDictionary(cell => headings[ColumnAt(cell.CellReference!.Value!)], TextOf))];
            _rightToLeft[name] = worksheet.Descendants<SheetView>().Single().RightToLeft?.Value == true;
        }
        SheetNames = names;
    }

    /// <summary>A sheet's rows under its headings, each as heading → text; an empty cell is missing.</summary>
    public IReadOnlyList<Dictionary<string, string>> Rows(string sheet) => _sheets[sheet];

    public bool RightToLeft(string sheet) => _rightToLeft[sheet];

    /// <summary>A cell's text as Excel shows it: "_x0041_" in a cell's text is the code of a character ("A").</summary>
    private static string TextOf(Cell cell) => cell.InlineString?.InnerText is { } text
        ? Regex.Replace(text, "_x([0-9A-Fa-f]{4})_", code => ((char)Convert.ToInt32(code.Groups[1].Value, 16)).ToString())
        : cell.CellValue?.Text ?? "";

    /// <summary>The place of a cell's column: A is 0.</summary>
    private static int ColumnAt(string reference)
    {
        var at = 0;
        foreach (var c in reference.TakeWhile(char.IsLetter)) at = at * 26 + (c - 'A' + 1);
        return at - 1;
    }
}
