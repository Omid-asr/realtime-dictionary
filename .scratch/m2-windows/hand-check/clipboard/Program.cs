// Hand-check helper: the clipboard history (Win+V) and the clipboard now.
//   history [n]   the newest n items of the history: when, and the start of their text
//   item <i>      the whole text of one item of the history, its line ends shown
//   now           the clipboard's formats, the start of its text, and its sequence number
//   set <text>    puts text on the clipboard, as a reader's copy would (it goes into the history)
//   watch <s>     for s seconds, every change of the clipboard: its sequence number, formats, and who has it open
//   restore <i>   puts item i of the history back on the clipboard (to leave the reader's clipboard as it was)
//   delete <i>    deletes item i from the history (the check's own samples)
// Build it with the user's own .NET (CLAUDE.md): & "$env:LOCALAPPDATA\Microsoft\dotnet\dotnet.exe" build <this folder>
// The built .exe needs DOTNET_ROOT set to that same folder, as CLAUDE.md says.
using System.Runtime.InteropServices;
using System.Text;
using Windows.ApplicationModel.DataTransfer;

static string Head(string? t) => t is null ? "(no text)" : (t.Length > 60 ? t[..60] + "…" : t).Replace("\r", "\\r").Replace("\n", "\\n");

switch (args.FirstOrDefault())
{
    case "history":
    {
        var n = args.Length > 1 ? int.Parse(args[1]) : 3;
        var result = await Clipboard.GetHistoryItemsAsync();
        Console.WriteLine($"status {result.Status}, {result.Items.Count} items");
        foreach (var item in result.Items.Take(n))
        {
            string? text = item.Content.Contains(StandardDataFormats.Text) ? await item.Content.GetTextAsync() : null;
            Console.WriteLine($"{item.Timestamp.ToLocalTime():HH:mm:ss} | {string.Join(",", item.Content.AvailableFormats.Take(4))} | {Head(text)}");
        }
        break;
    }
    case "item":
    {
        var result = await Clipboard.GetHistoryItemsAsync();
        var item = result.Items[int.Parse(args[1])];
        var text = item.Content.Contains(StandardDataFormats.Text) ? await item.Content.GetTextAsync() : null;
        Console.WriteLine(text is null ? "(no text)" : text.Replace("\r", "\\r").Replace("\n", "\\n\n"));
        break;
    }
    case "restore":
    case "delete":
    {
        var result = await Clipboard.GetHistoryItemsAsync();
        var item = result.Items[int.Parse(args[1])];
        object? outcome = null;
        var thread = new Thread(() => outcome = args[0] == "restore" ? Clipboard.SetHistoryItemAsContent(item) : Clipboard.DeleteItemFromHistory(item));
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Console.WriteLine($"{args[0]}: {outcome}");
        break;
    }
    case "now":
    {
        Console.WriteLine($"sequence {Native.GetClipboardSequenceNumber()}");
        if (!Native.OpenClipboard(0)) { Console.WriteLine("can't open"); break; }
        try
        {
            var names = new List<string>();
            for (var f = Native.EnumClipboardFormats(0); f != 0; f = Native.EnumClipboardFormats(f))
            {
                var name = new StringBuilder(128);
                names.Add(Native.GetClipboardFormatName(f, name, 128) > 0 ? name.ToString() : f.ToString());
            }
            Console.WriteLine("formats: " + string.Join(", ", names));
            var h = Native.GetClipboardData(13);
            if (h != 0) { var p = Native.GlobalLock(h); Console.WriteLine("text: " + Head(Marshal.PtrToStringUni(p))); Native.GlobalUnlock(h); }
        }
        finally { Native.CloseClipboard(); }
        break;
    }
    case "set":
    {
        if (!Native.OpenClipboard(0)) { Console.WriteLine("can't open"); break; }
        try
        {
            Native.EmptyClipboard();
            var bytes = Encoding.Unicode.GetBytes(args[1] + "\0");
            var handle = Native.GlobalAlloc(2, (nuint)bytes.Length);
            var memory = Native.GlobalLock(handle);
            Marshal.Copy(bytes, 0, memory, bytes.Length);
            Native.GlobalUnlock(handle);
            if (Native.SetClipboardData(13, handle) == 0) Console.WriteLine($"not set: error {Marshal.GetLastPInvokeError()}");
        }
        finally { Native.CloseClipboard(); }
        Console.WriteLine($"sequence {Native.GetClipboardSequenceNumber()}");
        break;
    }
    case "watch":
    {
        // Every 2 ms, without opening the clipboard: its sequence number, how many formats it holds,
        // whether text is among them, and which window holds it open. Each change is printed.
        var until = DateTime.Now.AddSeconds(double.Parse(args[1]));
        var clock = System.Diagnostics.Stopwatch.StartNew();
        string? last = null;
        while (DateTime.Now < until)
        {
            var now = $"seq {Native.GetClipboardSequenceNumber()}, {Native.CountClipboardFormats()} formats, text {Native.IsClipboardFormatAvailable(13)}, open by {Native.GetOpenClipboardWindow()}";
            if (now != last) Console.WriteLine($"{clock.ElapsedMilliseconds,6} ms  {now}");
            last = now;
            Thread.Sleep(2);
        }
        break;
    }
    default: Console.WriteLine("use: history [n] | item <i> | now | set <text> | watch <seconds> | restore <i> | delete <i>"); break;
}

static class Native
{
    [DllImport("user32.dll")] public static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll")] public static extern bool OpenClipboard(nint owner);
    [DllImport("user32.dll")] public static extern bool CloseClipboard();
    [DllImport("user32.dll")] public static extern uint EnumClipboardFormats(uint format);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClipboardFormatName(uint format, StringBuilder name, int size);
    [DllImport("user32.dll")] public static extern nint GetClipboardData(uint format);
    [DllImport("user32.dll")] public static extern bool EmptyClipboard();
    [DllImport("user32.dll")] public static extern int CountClipboardFormats();
    [DllImport("user32.dll")] public static extern bool IsClipboardFormatAvailable(uint format);
    [DllImport("user32.dll")] public static extern nint GetOpenClipboardWindow();
    [DllImport("user32.dll", SetLastError = true)] public static extern nint SetClipboardData(uint format, nint data);
    [DllImport("kernel32.dll")] public static extern nint GlobalAlloc(uint flags, nuint bytes);
    [DllImport("kernel32.dll")] public static extern nint GlobalLock(nint memory);
    [DllImport("kernel32.dll")] public static extern bool GlobalUnlock(nint memory);
}
