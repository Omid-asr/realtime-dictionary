using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RealtimeDictionary.Ui;

/// <summary>
/// A window drawn over a reading app (the highlight, the box's outline): on top of the others,
/// see-through where it draws nothing. It never takes the focus, is not on the taskbar or in
/// Alt+Tab, and every click and turn of the wheel goes through it to the window under it. It
/// stands where it is put, in the screen's own pixels on any monitor's scaling.
/// </summary>
/// <remarks>Every member is used on the window's own thread.</remarks>
internal abstract class OverlayWindow : Form
{
    /// <summary>The colour of where it draws nothing: Windows draws none of it.</summary>
    protected static readonly Color Nothing = Color.FromArgb(1, 2, 3);

    /// <summary>Where it stands now; null while it is hidden.</summary>
    private Rectangle? _at;

    protected OverlayWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Nothing;
        TransparencyKey = Nothing;
        Bounds = new Rectangle(-32000, -32000, 10, 10);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
    }

    /// <summary>
    /// Stands at this place, in place of where it stood, drawn anew, and shows over every other
    /// window, or just under one that is always on top too; never taking the focus.
    /// </summary>
    /// <param name="under">The window to show just under; 0 for none.</param>
    protected void ShowAt(Rectangle at, nint under = 0)
    {
        _at = at;
        Bounds = at;
        Invalidate();
        if (!Visible) Show();
        const uint NoMove = 0x2, NoSize = 0x1, NoActivate = 0x10;
        SetWindowPos(Handle, under != 0 ? under : -1, 0, 0, 0, 0, NoMove | NoSize | NoActivate);   // -1: HWND_TOPMOST
    }

    protected void HideOverlay()
    {
        _at = null;
        Hide();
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
        // Put over a monitor of another scaling, Windows sizes the window for it: its place is the screen's own pixels already.
        if (m.Msg == DpiChanged && _at is { } at) Bounds = at;
    }

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
}
