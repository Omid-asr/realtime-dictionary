// Builds a Word document from the public-domain test book, in a hidden Word of its own:
// a heading, a paragraph with a footnote, one with a link, a picture with text in it, a table, quotes.
// cscript //nologo make-word-test.js <out.docx> <picture.png>
var out = WScript.Arguments(0), picture = WScript.Arguments(1);
var word = new ActiveXObject("Word.Application");
word.Visible = false;
word.DisplayAlerts = 0;
try {
    var doc = word.Documents.Add();
    var sel = word.Selection;
    sel.Style = doc.Styles.Item(-2);   // Heading 1
    sel.TypeText("The Adventure of the Noble Bachelor");
    sel.TypeParagraph();
    sel.Style = doc.Styles.Item(-1);   // Normal
    sel.TypeText("The Lord St. Simon marriage, and its curious termination, have long ceased to be a subject of interest in those exalted circles in which the unfortunate bridegroom");
    doc.Footnotes.Add(sel.Range).Range.Text = "The bridegroom was Lord Robert St. Simon, second son of the Duke of Balmoral.";
    sel.EndKey(6);
    sel.TypeText(" moves. Fresh scandals have eclipsed it, and their more piquant details have drawn the gossips away from this four-year-old drama.");
    sel.TypeParagraph();
    sel.TypeText("It was a few weeks before my own marriage, during the days when I was still sharing rooms with Holmes in ");
    doc.Hyperlinks.Add(sel.Range, "https://en.wikipedia.org/wiki/Baker_Street", "", "", "Baker Street");
    sel.TypeText(", that he came home from an afternoon stroll to find a letter on the table waiting for him.");
    sel.TypeParagraph();
    sel.InlineShapes.AddPicture(picture);
    sel.TypeParagraph();
    var table = doc.Tables.Add(sel.Range, 2, 2);
    table.Borders.Enable = 1;
    table.Cell(1, 1).Range.Text = "The jezail bullet throbbed with dull persistence.";
    table.Cell(1, 2).Range.Text = "Here is a very fashionable epistle, I remarked.";
    table.Cell(2, 1).Range.Text = "My dear fellow, I congratulate you.";
    table.Cell(2, 2).Range.Text = "Not social, then? No, distinctly professional.";
    sel.EndKey(6);
    sel.TypeParagraph();
    // The curly quotes as escapes: cscript reads a script in the PC's ANSI code page, not UTF-8.
    sel.TypeText("\u201CYour morning letters, if I remember right, were from a fish-monger and a tide-waiter.\u201D \u201CYes, my correspondence has certainly the charm of variety,\u201D he answered, smiling.");
    doc.SaveAs2(out, 16);
    doc.Close(0);
    WScript.Echo("made " + out);
} finally {
    word.Quit(0);
}
