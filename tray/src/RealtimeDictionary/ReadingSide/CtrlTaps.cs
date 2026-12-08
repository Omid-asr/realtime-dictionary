namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Hears Ctrl twice: two presses of Ctrl alone, as Windows counts a double-click of the mouse.
/// The second is pressed within Windows' double-click time of the first, and each is let go
/// within that time of its press. Ctrl held for another key (Ctrl+C), for a click or for the
/// wheel (zoom) is no press of Ctrl alone, and whatever comes between the two presses makes them
/// no Ctrl twice. It only listens: every key reaches the program in front.
/// </summary>
/// <remarks>The hooks' thread's own: every member is used there, and answers at once.</remarks>
internal sealed class CtrlTaps(IDesktop desktop)
{
    /// <summary>Ctrl, by either side's key; and each side's own, as the hooks hear them.</summary>
    private const int VkControl = 0x11, VkLeftControl = 0xA2, VkRightControl = 0xA3;

    /// <summary>The keys that make a press of Ctrl no press of Ctrl alone: Shift, Alt and the two Windows keys.</summary>
    private static readonly int[] OtherModifiers = [0x10, 0x12, 0x5B, 0x5C];

    /// <summary>Whether Ctrl is held, as the hooks heard it; whether nothing else came with it so far; and when it was pressed.</summary>
    private bool _held, _alone;
    private TimeSpan _pressedAt;

    /// <summary>When the first of two taps of Ctrl alone was pressed; null when no tap is waiting for a second.</summary>
    private TimeSpan? _firstTapPressedAt;

    /// <summary>Whether a key the hooks heard is Ctrl, of either side.</summary>
    public static bool IsCtrl(int key) => key is VkControl or VkLeftControl or VkRightControl;

    /// <summary>A key, as the hooks hear it; true when it is the release that makes Ctrl twice.</summary>
    public bool OnKey(KeyEvent e)
    {
        if (!IsCtrl(e.Key))
        {
            if (e.Down) Forget();
            return false;
        }
        if (e.Down)
        {
            // Windows repeats a key held down, and has it down already: only its first press counts.
            // Asked of Windows, not counted here: a Ctrl let go on the lock screen is up, though the hooks never heard it.
            if (_held && desktop.IsKeyDown(VkControl)) return false;
            _held = true;
            _pressedAt = e.Time;
            _alone = !OtherModifiers.Any(desktop.IsKeyDown);
            return false;
        }
        if (!_held) return false;
        _held = false;
        var quick = desktop.DoubleClickTime;
        var tapped = _alone && e.Time - _pressedAt <= quick;
        var twice = tapped && _firstTapPressedAt is { } first && _pressedAt - first <= quick;
        _alone = false;
        _firstTapPressedAt = tapped && !twice ? _pressedAt : null;
        return twice;
    }

    /// <summary>Something besides Ctrl came (a click, the wheel): the taps so far make no Ctrl twice, and Ctrl held now is no tap.</summary>
    public void Forget()
    {
        _alone = false;
        _firstTapPressedAt = null;
    }
}
