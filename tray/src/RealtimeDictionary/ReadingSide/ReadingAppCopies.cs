namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Takes what the reader selected in a reading app the way a copy of theirs would: Ctrl+C sent
/// to the reading app, brought to the front first if it isn't there. What the clipboard held
/// before is kept, and put back after, whatever came, marked to stay out of the clipboard
/// history: the reading app's own copy is the one entry the reader's history gets.
/// </summary>
/// <remarks>Each copy waits on the reader's keys and on the reading app: never on the hooks' thread.</remarks>
internal sealed class ReadingAppCopies(IDesktop desktop, Action<string> log)
{
    /// <summary>What a copy brought: its text; null when it brought none (nothing came: the reading app refused it, or only a picture came).</summary>
    public sealed record Copied(string? Text);

    /// <summary>How long the reader's keys are waited for: Ctrl, held for the click, is let go a moment after it. Past it, there is no copy.</summary>
    private static readonly TimeSpan KeysWait = TimeSpan.FromSeconds(2);

    /// <summary>How long a reading app is given to put its copy on the clipboard: past it, nothing came. A copy still being written once it came is given as long again to finish.</summary>
    private static readonly TimeSpan CopyWait = TimeSpan.FromSeconds(1);

    /// <summary>
    /// How long the clipboard stays as it is before a copy is taken as done. A reading app may
    /// write its copy in steps: Acrobat empties the clipboard, puts its text there about 50 ms
    /// later, and more formats just after. Read at its first step, the copy would hold no text,
    /// and the clipboard put back would be written over by the next.
    /// </summary>
    private static readonly TimeSpan CopyQuiet = TimeSpan.FromMilliseconds(150);

    /// <summary>How often the keys and the clipboard are looked at again while waited for.</summary>
    private static readonly TimeSpan LookEvery = TimeSpan.FromMilliseconds(15);

    /// <summary>
    /// What a copy in a reading app's window brings: its text, or none when nothing came (the
    /// reading app refused) or what came holds no text (a picture). Null when no copy could be
    /// made: the reader still held a key that would make Ctrl+C another shortcut, another program
    /// held the clipboard, or Windows wouldn't bring the reading app to the front.
    /// </summary>
    public async Task<Copied?> CopyAsync(DesktopWindow window, string app)
    {
        var waiting = System.Diagnostics.Stopwatch.StartNew();
        if (!await WaitAsync(() => !desktop.AnyModifierDown(), KeysWait))
        {
            log($"{app}: no copy: a key still held");
            return null;
        }
        if (desktop.ReadClipboard() is not { } before)
        {
            log($"{app}: no copy: the clipboard is held by another program");
            return null;
        }
        var sequence = desktop.ClipboardSequence;
        try
        {
            if (desktop.WindowInFront()?.Window != window.Window && !desktop.BringToFront(window.Window))
            {
                log($"{app}: no copy: Windows wouldn't bring it to the front");
                return null;
            }
            desktop.SendCopy();
            var came = await WaitAsync(() => desktop.ClipboardSequence != sequence, CopyWait);
            if (came) await WaitUntilQuietAsync();
            var text = came ? desktop.ReadClipboard()?.Text : null;
            log($"{app}: copied in {waiting.ElapsedMilliseconds} ms: {(!came ? "nothing came" : text is null ? "no text" : $"{text.Length} characters")}");
            return new Copied(text);
        }
        finally
        {
            if (!desktop.PutBackClipboard(before)) log($"{app}: the clipboard couldn't be put back");
        }
    }

    /// <summary>
    /// Waits until the clipboard has stayed as it is for <see cref="CopyQuiet"/>, or for at most
    /// another <see cref="CopyWait"/>: a copy still being written past it is read as it then is.
    /// </summary>
    private Task WaitUntilQuietAsync()
    {
        var quiet = System.Diagnostics.Stopwatch.StartNew();
        var last = desktop.ClipboardSequence;
        return WaitAsync(() =>
        {
            if (desktop.ClipboardSequence is var now && now != last)
            {
                last = now;
                quiet.Restart();
            }
            return quiet.Elapsed >= CopyQuiet;
        }, CopyWait);
    }

    /// <summary>Waits until something is so, or a time has passed; false when it never came.</summary>
    private static async Task<bool> WaitAsync(Func<bool> condition, TimeSpan most)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (!condition())
        {
            if (waited.Elapsed > most) return false;
            await Task.Delay(LookEvery);
        }
        return true;
    }
}
