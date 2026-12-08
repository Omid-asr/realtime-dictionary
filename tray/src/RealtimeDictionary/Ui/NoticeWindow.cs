using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using RealtimeDictionary.ReadingSide;

namespace RealtimeDictionary.Ui;

/// <summary>
/// A short notice by the pointer over the reading apps, such as «حالت دیکشنری روشن شد»
/// (Dictionary Mode is on), shaped as the pages' own (page-notice.js): white words on a
/// dark rounded strip, in Windows' Segoe UI, which has Persian letters too, rather than the
/// pages' Vazirmatn, which only the panel's page carries. It stands just under the pointer, whole on the pointer's monitor, never
/// takes the focus, is not on the taskbar or in Alt+Tab, lets the mouse through to the window
/// under it, and goes away by itself after a moment.
/// </summary>
/// <remarks>Every member is used on the window's own thread.</remarks>
internal sealed class NoticeWindow : Form
{
    /// <summary>How long a notice stays, as on the pages.</summary>
    private const int ShownMs = 1800;

    /// <summary>The notice's measures in CSS pixels, as on the pages: its text's size and line, and the room round the text.</summary>
    private const float TextCss = 14, LineCss = 14 * 1.6f, AcrossCss = 18, DownCss = 6;

    /// <summary>How far under the pointer's tip the notice stands, in CSS pixels: clear of the arrow.</summary>
    private const float UnderPointerCss = 26;

    /// <summary>The strip's colour, as on the pages: rgba(32, 36, 43, .94).</summary>
    private static readonly Color Strip = Color.FromArgb(240, 32, 36, 43);

    private readonly System.Windows.Forms.Timer _hideAfterAMoment = new() { Interval = ShownMs };

    public NoticeWindow()
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        _hideAfterAMoment.Tick += (_, _) => HideNotice();
        _ = Handle;
    }

    /// <summary>Shows a notice by the pointer, in place of one on show, for a moment.</summary>
    public void ShowNotice(PointerNotice notice)
    {
        _hideAfterAMoment.Stop();
        var pointer = new Point(notice.Pointer.X, notice.Pointer.Y);
        var monitor = MonitorFromPoint(pointer, 2);   // MONITOR_DEFAULTTONEAREST
        var scale = monitor != 0 && GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 ? dpi / 96f : 1f;
        var area = Screen.FromPoint(pointer).WorkingArea;

        using var font = new Font("Segoe UI", TextCss * scale, FontStyle.Regular, GraphicsUnit.Pixel);
        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            FormatFlags = StringFormatFlags.NoWrap | (notice.RightToLeft ? StringFormatFlags.DirectionRightToLeft : 0),
        };
        SizeF textSize;
        using (var measuring = Graphics.FromHwnd(0))
        {
            measuring.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            textSize = measuring.MeasureString(notice.Text, font, int.MaxValue, format);
        }
        var size = new Size(
            (int)Math.Ceiling(textSize.Width + 2 * AcrossCss * scale),
            (int)Math.Ceiling(LineCss * scale + 2 * DownCss * scale));

        // Just under the pointer, its middle under the pointer's tip; above it where there is no room below.
        var left = pointer.X - size.Width / 2;
        var top = pointer.Y + (int)Math.Round(UnderPointerCss * scale);
        if (top + size.Height > area.Bottom) top = pointer.Y - (int)Math.Round(DownCss * scale) - size.Height;
        left = Math.Clamp(left, area.Left, Math.Max(area.Left, area.Right - size.Width));
        top = Math.Clamp(top, area.Top, Math.Max(area.Top, area.Bottom - size.Height));

        using var picture = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
        using (var drawing = Graphics.FromImage(picture))
        {
            drawing.SmoothingMode = SmoothingMode.AntiAlias;
            drawing.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            drawing.Clear(Color.Transparent);
            using var strip = Rounded(new RectangleF(0, 0, size.Width - 1, size.Height - 1), (size.Height - 1) / 2f);
            using var stripBrush = new SolidBrush(Strip);
            drawing.FillPath(stripBrush, strip);
            drawing.DrawString(notice.Text, font, Brushes.White, new RectangleF(0, 0, size.Width, size.Height), format);
        }
        Put(picture, new Point(left, top));

        const int ShowNoActivate = 4;   // SW_SHOWNOACTIVATE
        ShowWindow(Handle, ShowNoActivate);
        const uint NoMove = 0x2, NoSize = 0x1, NoActivate = 0x10;
        SetWindowPos(Handle, -1, 0, 0, 0, 0, NoMove | NoSize | NoActivate);   // HWND_TOPMOST
        _hideAfterAMoment.Start();
    }

    public void HideNotice()
    {
        _hideAfterAMoment.Stop();
        const int Hide = 0;   // SW_HIDE
        if (IsHandleCreated) ShowWindow(Handle, Hide);
    }

    /// <summary>A rectangle with round ends, as the pages' strip is.</summary>
    private static GraphicsPath Rounded(RectangleF box, float radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(box.Left, box.Top, diameter, diameter, 90, 180);
        path.AddArc(box.Right - diameter, box.Top, diameter, diameter, 270, 180);
        path.CloseFigure();
        return path;
    }

    /// <summary>Puts the picture on the screen as the window, its see-through parts see-through, at a place.</summary>
    private void Put(Bitmap picture, Point at)
    {
        var screen = GetDC(0);
        var memory = CreateCompatibleDC(screen);
        var bitmap = picture.GetHbitmap(Color.FromArgb(0));
        var old = SelectObject(memory, bitmap);
        try
        {
            var size = new NativeSize { Width = picture.Width, Height = picture.Height };
            var place = new NativePoint { X = at.X, Y = at.Y };
            var from = new NativePoint();
            var blend = new Blend { Op = 0, Flags = 0, SourceAlpha = 255, AlphaFormat = 1 };   // AC_SRC_OVER, AC_SRC_ALPHA
            const uint ByAlpha = 2;   // ULW_ALPHA
            UpdateLayeredWindow(Handle, screen, ref place, ref size, memory, ref from, 0, ref blend, ByAlpha);
        }
        finally
        {
            SelectObject(memory, old);
            DeleteObject(bitmap);
            DeleteDC(memory);
            ReleaseDC(0, screen);
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            const int NoActivate = 0x08000000;   // WS_EX_NOACTIVATE: never the active window
            const int ToolWindow = 0x80;         // WS_EX_TOOLWINDOW: not in Alt+Tab
            const int Topmost = 0x8;             // WS_EX_TOPMOST
            const int Layered = 0x80000;         // WS_EX_LAYERED: drawn see-through, by its picture
            const int Transparent = 0x20;        // WS_EX_TRANSPARENT: with Layered, the mouse goes through it
            var parameters = base.CreateParams;
            parameters.ExStyle |= NoActivate | ToolWindow | Topmost | Layered | Transparent;
            return parameters;
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int MouseActivate = 0x21, NoActivateAnswer = 3;   // WM_MOUSEACTIVATE → MA_NOACTIVATE
        if (m.Msg == MouseActivate)
        {
            m.Result = NoActivateAnswer;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _hideAfterAMoment.Dispose();
        base.Dispose(disposing);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize
    {
        public int Width, Height;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct Blend
    {
        public byte Op, Flags, SourceAlpha, AlphaFormat;
    }

    [DllImport("user32.dll")]
    private static extern bool UpdateLayeredWindow(
        nint window, nint screen, ref NativePoint place, ref NativeSize size, nint source, ref NativePoint from, int key, ref Blend blend, uint flags);

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint context);

    [DllImport("gdi32.dll")]
    private static extern nint CreateCompatibleDC(nint context);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(nint context);

    [DllImport("gdi32.dll")]
    private static extern nint SelectObject(nint context, nint thing);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint thing);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(nint window, int how);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(Point point, uint flags);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint monitor, int type, out uint dpiX, out uint dpiY);
}
