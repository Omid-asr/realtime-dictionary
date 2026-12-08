namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Hears the reader make a selection in a window: a drag, a double- or triple-click, Shift with
/// a click, or Shift with the arrow keys (and Home, End, Page Up and Page Down). A plain click
/// in a window takes its selection away, as the reading apps do. A selection colour under a
/// Ctrl+click counts only in a window where a selection was made since its last plain click: a
/// reader's own coloured highlight is no selection. It only listens: every event reaches the
/// program it was meant for.
/// </summary>
/// <remarks>The hooks' thread's own: every member is used there, and answers at once.</remarks>
internal sealed class SelectionSigns(IDesktop desktop)
{
    /// <summary>Shift, by either side's key.</summary>
    private const int VkShift = 0x10;

    /// <summary>Page Up, Page Down, End, Home and the four arrows: the keys that, with Shift, select.</summary>
    private const int VkPageUp = 0x21, VkDown = 0x28;

    /// <summary>How far the pointer moves with the button held, in the screen's pixels, before a press is a drag, as Windows counts one by default.</summary>
    private const int DragDistance = 4;

    /// <summary>The most windows remembered: past it, all are forgotten (a selection there is a Lookup until the next is made).</summary>
    private const int MostWindows = 64;

    /// <summary>The windows a selection was made in since their last plain click.</summary>
    private readonly HashSet<nint> _selectedIn = [];

    /// <summary>A plain press whose button is still held, which becomes a selection if the pointer moves far enough.</summary>
    private (nint Window, ScreenPoint At)? _held;

    /// <summary>The last press of the left button, and the window it was in, which a second soon after makes a double-click.</summary>
    private (nint Window, MouseEvent Press)? _lastPress;

    /// <summary>Whether the reader made a selection in a window since their last plain click there.</summary>
    public bool SeenIn(nint window) => _selectedIn.Contains(window);

    /// <summary>A mouse event the hooks let through to the window under the pointer.</summary>
    public void OnMouse(MouseEvent e)
    {
        switch (e.Action)
        {
            case MouseAction.LeftDown when desktop.WindowAt(e.Point) is { } window:
                var again = _lastPress is var (lastWindow, last) && lastWindow == window.Window && desktop.IsDoubleClick(last, e);
                _lastPress = (window.Window, e);
                _held = null;
                if (again || desktop.IsKeyDown(VkShift)) Seen(window.Window);
                else
                {
                    _selectedIn.Remove(window.Window);
                    _held = (window.Window, e.Point);
                }
                break;
            case MouseAction.Move when _held is var (heldIn, from)
                && (Math.Abs(e.Point.X - from.X) > DragDistance || Math.Abs(e.Point.Y - from.Y) > DragDistance):
                Seen(heldIn);
                _held = null;
                break;
            case MouseAction.LeftUp:
                _held = null;
                break;
        }
    }

    /// <summary>A key the hooks let through to the window in front.</summary>
    public void OnKey(KeyEvent e)
    {
        if (e.Down && e.Key is >= VkPageUp and <= VkDown && desktop.IsKeyDown(VkShift) && desktop.WindowInFront() is { } front) Seen(front.Window);
    }

    private void Seen(nint window)
    {
        if (_selectedIn.Count >= MostWindows) _selectedIn.Clear();
        _selectedIn.Add(window);
    }
}
