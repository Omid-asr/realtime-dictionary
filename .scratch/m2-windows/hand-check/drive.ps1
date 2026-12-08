# Drives the real desktop for hand checks: sent mouse and key input, window places, screenshots.
# Dot-source it:  . .\drive.ps1
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public static class Drive
{
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; public override string ToString() { return Left + "," + Top + "," + Right + "," + Bottom; } }

    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr window, out RECT rect);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder text, int size);
    // A delegate type of its own: a generic Func can't be handed to Windows.
    public delegate bool EachWindow(IntPtr window, IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(EachWindow each, IntPtr data);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);

    static Drive() { SetProcessDpiAwarenessContext(new IntPtr(-4)); }

    const uint Move = 0x0001, LeftDown = 0x0002, LeftUp = 0x0004, Absolute = 0x8000, VirtualDesk = 0x4000, KeyUp = 0x0002;

    static void Send(INPUT input) { SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT))); Thread.Sleep(15); }

    public static void MoveTo(int x, int y)
    {
        int left = GetSystemMetrics(76), top = GetSystemMetrics(77), width = GetSystemMetrics(78), height = GetSystemMetrics(79);
        var input = new INPUT { type = 0 };
        input.u.mi.dx = (int)Math.Round((x - left) * 65535.0 / (width - 1));
        input.u.mi.dy = (int)Math.Round((y - top) * 65535.0 / (height - 1));
        input.u.mi.dwFlags = Move | Absolute | VirtualDesk;
        Send(input);
    }

    public static void Button(bool down) { var input = new INPUT { type = 0 }; input.u.mi.dwFlags = down ? LeftDown : LeftUp; Send(input); }

    /// One notch of the wheel where the pointer is: 120 away from the reader (up), -120 towards (down).
    public static void Wheel(int delta) { var input = new INPUT { type = 0 }; input.u.mi.dwFlags = 0x0800; input.u.mi.mouseData = unchecked((uint)delta); Send(input); }

    /// A part of the screen at its own size, in screen pixels.
    public static void ScreenshotPart(string path, int x, int y, int width, int height)
    {
        using (var picture = new Bitmap(width, height))
        {
            using (var g = Graphics.FromImage(picture)) g.CopyFromScreen(x, y, 0, 0, new Size(width, height));
            picture.Save(path, ImageFormat.Png);
        }
    }

    /// With its scan code too: without one, Thorium's shortcuts (Ctrl+F11) never fire. The arrows,
    /// Page Up, Page Down, Home, End, Insert and Delete are sent as the extended keys they are:
    /// without that, Chromium apps (Thorium) take them for the number pad's keys.
    public static void Key(ushort vk, bool down)
    {
        var input = new INPUT { type = 1 };
        input.u.ki.wVk = vk;
        input.u.ki.wScan = (ushort)MapVirtualKey(vk, 0);
        input.u.ki.dwFlags = (down ? 0 : KeyUp) | (vk >= 0x21 && vk <= 0x28 || vk == 0x2D || vk == 0x2E ? 0x1u : 0u);
        Send(input);
    }

    public static void Click(int x, int y) { MoveTo(x, y); Thread.Sleep(60); Button(true); Thread.Sleep(60); Button(false); }

    public static void CtrlClick(int x, int y)
    {
        MoveTo(x - 3, y); Thread.Sleep(150); MoveTo(x, y); Thread.Sleep(150);
        Key(0xA2, true); Thread.Sleep(60); Button(true); Thread.Sleep(80); Button(false); Thread.Sleep(60); Key(0xA2, false);
    }

    public static void Press(ushort vk) { Key(vk, true); Thread.Sleep(60); Key(vk, false); }

    public static void DragFromTo(int x, int y, int toX, int toY, int steps)
    {
        MoveTo(x, y); Thread.Sleep(150); Button(true); Thread.Sleep(250);
        for (int i = 1; i <= steps; i++) { MoveTo(x + (toX - x) * i / steps, y + (toY - y) * i / steps); Thread.Sleep(25); }
        Thread.Sleep(150); Button(false);
    }

    public static void AltTab() { Key(0xA4, true); Thread.Sleep(60); Press(0x09); Thread.Sleep(60); Key(0xA4, false); }

    /// The visible top-level windows of a class, with their places: "handle|class|title|rect".
    public static string Windows(string classPart)
    {
        var found = new StringBuilder();
        EnumWindows((window, _) =>
        {
            var name = new StringBuilder(256); GetClassName(window, name, 256);
            if (!IsWindowVisible(window) || name.ToString().IndexOf(classPart, StringComparison.OrdinalIgnoreCase) < 0) return true;
            var title = new StringBuilder(256); GetWindowText(window, title, 256);
            RECT rect; GetWindowRect(window, out rect);
            found.AppendLine(window + "|" + name + "|" + title + "|" + rect);
            return true;
        }, IntPtr.Zero);
        return found.ToString();
    }

    /// The visible top-level windows of a process.
    public static string WindowsOf(int processId)
    {
        var found = new StringBuilder();
        EnumWindows((window, _) =>
        {
            uint process; GetWindowThreadProcessId(window, out process);
            if (process != processId || !IsWindowVisible(window)) return true;
            var name = new StringBuilder(256); GetClassName(window, name, 256);
            var title = new StringBuilder(256); GetWindowText(window, title, 256);
            RECT rect; GetWindowRect(window, out rect);
            found.AppendLine(window + "|" + name + "|" + title + "|" + rect);
            return true;
        }, IntPtr.Zero);
        return found.ToString();
    }

    public static string Place(IntPtr window) { RECT rect; GetWindowRect(window, out rect); return rect.ToString(); }

    public static void Screenshot(string path)
    {
        int left = GetSystemMetrics(76), top = GetSystemMetrics(77), width = GetSystemMetrics(78), height = GetSystemMetrics(79);
        using (var picture = new Bitmap(width, height))
        {
            using (var g = Graphics.FromImage(picture)) g.CopyFromScreen(left, top, 0, 0, new Size(width, height));
            using (var small = new Bitmap(picture, new Size(width / 2, height / 2))) small.Save(path, ImageFormat.Png);
        }
    }
}
'@
