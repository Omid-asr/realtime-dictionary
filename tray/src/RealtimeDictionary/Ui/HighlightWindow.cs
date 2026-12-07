using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Ui;

/// <summary>
/// The highlight over a reading app: a window on top of the others, under the panel, that
/// draws a see-through colour over the Expression's words and nothing elsewhere. It never takes
/// the focus, is not on the taskbar or in Alt+Tab, and every click and turn of the wheel goes
/// through it to the window under it. It stands where the reading side lights words up
/// (<see cref="ReadingHighlight"/>), in the screen's own pixels on any monitor's scaling.
/// </summary>
/// <remarks>Every member is used on the window's own thread.</remarks>
internal sealed class HighlightWindow : Form
{
    /// <summary>The colour drawn over the words, as a page's highlight: the text shows through it.</summary>
    private static readonly Color Colour = Color.FromArgb(255, 200, 0);

    /// <summary>How much of the colour is seen over the text: a little, so the text stays as dark.</summary>
    private const double ColourSeen = 0.38;

    /// <summary>The colour of where nothing is lit: Windows draws none of it.</summary>
    private static readonly Color Unlit = Color.FromArgb(1, 2, 3);

    /// <summary>The places lit, from the window's top left.</summary>
    private Rectangle[] _places = [];

    /// <summary>Where it stands now; null while it is hidden.</summary>
    private Rectangle? _at;

    public HighlightWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Unlit;
        TransparencyKey = Unlit;
        Opacity = ColourSeen;
        Bounds = new Rectangle(-32000, -32000, 10, 10);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    /// <summary>
    /// Lights up these places, in place of what was lit, and shows the window just under the
    /// panel (another window that is always on top), never taking the focus.
    /// </summary>
    public void LightUp(IReadOnlyList<ScreenRect> places, nint under)
    {
        if (places.Count == 0)
        {
            HideHighlight();
            return;
        }
        var around = ScreenRect.Around(places);
        _places = [.. places.Select(p => new Rectangle(p.Left - around.Left, p.Top - around.Top, p.Width, p.Height))];
        _at = new Rectangle(around.Left, around.Top, around.Width, around.Height);
        Bounds = _at.Value;
        Invalidate();
        if (!Visible) Show();
        // Under the panel, which may stand over the text too, and over every other window.
        const uint NoMove = 0x2, NoSize = 0x1, NoActivate = 0x10;
        SetWindowPos(Handle, under != 0 ? under : -1, 0, 0, 0, 0, NoMove | NoSize | NoActivate);
    }

    public void HideHighlight()
    {
        _at = null;
        _places = [];
        Hide();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Unlit);
        using var brush = new SolidBrush(Colour);
        foreach (var place in _places) e.Graphics.FillRectangle(brush, place);
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int NoActivate = 0x08000000;   // WS_EX_NOACTIVATE: never the active window
            const int ToolWindow = 0x80;         // WS_EX_TOOLWINDOW: not in Alt+Tab
            const int Topmost = 0x8;             // WS_EX_TOPMOST
            const int Layered = 0x80000;         // WS_EX_LAYERED: drawn see-through
            const int Transparent = 0x20;        // WS_EX_TRANSPARENT: with Layered, the mouse goes through it
            var parameters = base.CreateParams;
            parameters.ExStyle |= NoActivate | ToolWindow | Topmost | Layered | Transparent;
            return parameters;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int MouseActivate = 0x21, NoActivateAnswer = 3;   // WM_MOUSEACTIVATE → MA_NOACTIVATE
        const int DpiChanged = 0x02E0;                           // WM_DPICHANGED
        if (m.Msg == MouseActivate)
        {
            m.Result = NoActivateAnswer;
            return;
        }
        base.WndProc(ref m);
        // Put over a monitor of another scaling, Windows sizes the window for it: its places are the screen's own pixels already.
        if (m.Msg == DpiChanged && _at is { } at) Bounds = at;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
