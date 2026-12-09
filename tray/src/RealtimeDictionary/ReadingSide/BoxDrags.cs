namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// The box the reader drags round text in a reading app, holding Ctrl: a Ctrl+click's press
/// that the pointer moves on from far enough is a box, whose outline follows the pointer; back
/// near the press, it is a click again. Esc while it is dragged cancels it, and its release then
/// starts nothing.
/// </summary>
/// <remarks>The hooks' thread's own: every member is used there, and answers at once.</remarks>
internal sealed class BoxDrags(IDesktop desktop)
{
    /// <summary>Esc, as the hooks hear it.</summary>
    private const int VkEscape = 0x1B;

    /// <summary>The box dragged now, while its outline is shown; null while the press is no box.</summary>
    private ScreenRect? _box;

    /// <summary>Whether the reader cancelled the box dragged now, with Esc.</summary>
    private bool _cancelled;

    /// <summary>Whether the Esc held now cancelled a box: its repeats and its release are the box's too.</summary>
    private bool _escapeHeld;

    /// <summary>
    /// The box between a Ctrl+click's press and a point the pointer has come to: the rectangle
    /// they are two corners of; null while the pointer is as near the press as a click's, across
    /// and down, as far as a drag that selects (a slightly shaky click is still a click).
    /// </summary>
    public static ScreenRect? Between(ScreenPoint pressed, ScreenPoint now) =>
        Math.Abs(now.X - pressed.X) > SelectionSigns.DragDistance || Math.Abs(now.Y - pressed.Y) > SelectionSigns.DragDistance
            ? new ScreenRect(Math.Min(pressed.X, now.X), Math.Min(pressed.Y, now.Y), Math.Max(pressed.X, now.X), Math.Max(pressed.Y, now.Y))
            : null;

    /// <summary>The pointer moved with a Ctrl+click's press held: the outline shows the box, or goes while the press is no box. A box cancelled shows no more.</summary>
    public void Moved(ScreenPoint pressed, ScreenPoint now)
    {
        if (_cancelled) return;
        var box = Between(pressed, now);
        if (box == _box) return;
        _box = box;
        if (box is { } shown) desktop.ShowBox(shown);
        else desktop.HideBox();
    }

    /// <summary>
    /// A key, as the hooks hear it; true when it is the box's, which the reading app doesn't
    /// see: Esc pressed while a box is dragged, which cancels it, with Ctrl held or not (Ctrl+Esc
    /// would open the Start menu); and its repeats while it is held, and its release.
    /// </summary>
    public bool OnKey(KeyEvent e)
    {
        if (e.Key != VkEscape)
        {
            // Windows repeats only the key pressed last; a release the hooks never heard holds up no later Esc.
            if (e.Down) _escapeHeld = false;
            return false;
        }
        if (!e.Down)
        {
            var held = _escapeHeld;
            _escapeHeld = false;
            return held;
        }
        if (_escapeHeld) return true;
        if (_box is null) return false;
        desktop.HideBox();
        _box = null;
        _cancelled = true;
        _escapeHeld = true;
        return true;
    }

    /// <summary>The press is over (let go, or a new one came): its outline goes. True when its box was cancelled.</summary>
    public bool End()
    {
        var cancelled = _cancelled;
        if (_box is not null) desktop.HideBox();
        _box = null;
        _cancelled = false;
        return cancelled;
    }
}
