using System.Runtime.InteropServices;

namespace RealtimeDictionary.ReadingSide;

/// <summary>
/// Windows' clipboard, read whole and put back whole: every format whose data is a block of
/// memory or an enhanced metafile is kept; those held as other handles (a bitmap, which Windows
/// makes again from a picture's other format, a palette, an old metafile, a program's private
/// handles) are left out. What is put back is marked so that the clipboard history (Win+V), the
/// cloud clipboard and other clipboard watchers leave it out.
/// </summary>
/// <remarks>
/// Another program may hold the clipboard open for a moment (the reading app writing its copy, a
/// clipboard watcher reading it): opening it is tried again for a short while. Each call opens
/// and closes it on its own thread, which needs no window of its own; the window given only owns
/// what is put back.
/// </remarks>
internal static class WindowsClipboard
{
    /// <summary>How long the clipboard is tried, while another program holds it open.</summary>
    private static readonly TimeSpan OpenWait = TimeSpan.FromMilliseconds(500);

    private const uint EnhancedMetafile = 14;

    /// <summary>The formats Windows marks a clipboard's contents with to keep them out of its history and the cloud.</summary>
    private static readonly string[] Marks = ["ExcludeClipboardContentFromMonitorProcessing", "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard"];

    public static uint Sequence => GetClipboardSequenceNumber();

    /// <summary>Everything the clipboard holds that can be kept; null when it can't be opened in time.</summary>
    public static ClipboardContents? Read(nint owner)
    {
        if (!Open(owner)) return null;
        try
        {
            var formats = new List<ClipboardFormat>();
            for (var format = EnumClipboardFormats(0); format != 0; format = EnumClipboardFormats(format))
                if (IsKept(format) && DataOf(format) is { } data) formats.Add(new ClipboardFormat(format, data));
            return new ClipboardContents(formats);
        }
        finally
        {
            CloseClipboard();
        }
    }

    /// <summary>Puts contents on the clipboard in place of what it holds, marked to stay out of its history; false when it can't be opened in time.</summary>
    /// <param name="owner">A window of this app's, which owns what is put there.</param>
    public static bool PutBack(nint owner, ClipboardContents contents)
    {
        if (!Open(owner)) return false;
        try
        {
            if (!EmptyClipboard()) return false;
            foreach (var format in contents.Formats.Where(f => !IsMark(f.Format))) Put(format.Format, format.Data);
            // Any data at all in the first; in the other two, a 32-bit 0: "no".
            foreach (var mark in Marks) Put(RegisterClipboardFormat(mark), BitConverter.GetBytes(0));
            return true;
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static bool IsMark(uint format) => Marks.Any(mark => RegisterClipboardFormat(mark) == format);

    private static bool Open(nint owner)
    {
        var until = DateTime.UtcNow + OpenWait;
        while (!OpenClipboard(owner))
        {
            if (DateTime.UtcNow > until) return false;
            Thread.Sleep(15);
        }
        return true;
    }

    /// <summary>
    /// Whether a format's data can be kept as bytes: not a bitmap, an old metafile or a palette
    /// (handles of other kinds), what the program that put it there draws itself, nor a
    /// program's private handles.
    /// </summary>
    private static bool IsKept(uint format) => format switch
    {
        2 or 3 or 9 or 0x80 or 0x82 or 0x83 or 0x8E => false,
        >= 0x200 and <= 0x3FF => false,
        _ => true,
    };

    private static byte[]? DataOf(uint format)
    {
        var handle = GetClipboardData(format);
        if (handle == 0) return null;
        if (format == EnhancedMetafile)
        {
            var size = GetEnhMetaFileBits(handle, 0, null);
            if (size == 0) return null;
            var bits = new byte[size];
            return GetEnhMetaFileBits(handle, size, bits) == size ? bits : null;
        }
        var length = (long)GlobalSize(handle);
        if (length is <= 0 or > int.MaxValue) return null;
        var memory = GlobalLock(handle);
        if (memory == 0) return null;
        try
        {
            var data = new byte[length];
            Marshal.Copy(memory, data, 0, data.Length);
            return data;
        }
        finally
        {
            GlobalUnlock(handle);
        }
    }

    /// <summary>Puts one format's data on the open clipboard, which then owns it; what it refuses is freed.</summary>
    private static void Put(uint format, byte[] data)
    {
        if (format == EnhancedMetafile)
        {
            var metafile = SetEnhMetaFileBits((uint)data.Length, data);
            if (metafile != 0 && SetClipboardData(format, metafile) == 0) DeleteEnhMetaFile(metafile);
            return;
        }
        const uint Moveable = 0x0002;
        var handle = GlobalAlloc(Moveable, (nuint)Math.Max(1, data.Length));
        if (handle == 0) return;
        var memory = GlobalLock(handle);
        if (memory == 0)
        {
            GlobalFree(handle);
            return;
        }
        Marshal.Copy(data, 0, memory, data.Length);
        GlobalUnlock(handle);
        if (SetClipboardData(format, handle) == 0) GlobalFree(handle);
    }

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(nint owner);

    [DllImport("user32.dll")]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll")]
    private static extern uint EnumClipboardFormats(uint format);

    [DllImport("user32.dll")]
    private static extern nint GetClipboardData(uint format);

    [DllImport("user32.dll")]
    private static extern nint SetClipboardData(uint format, nint data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterClipboardFormat(string name);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalAlloc(uint flags, nuint bytes);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalFree(nint memory);

    [DllImport("kernel32.dll")]
    private static extern nint GlobalLock(nint memory);

    [DllImport("kernel32.dll")]
    private static extern bool GlobalUnlock(nint memory);

    [DllImport("kernel32.dll")]
    private static extern nuint GlobalSize(nint memory);

    [DllImport("gdi32.dll")]
    private static extern uint GetEnhMetaFileBits(nint metafile, uint size, byte[]? data);

    [DllImport("gdi32.dll")]
    private static extern nint SetEnhMetaFileBits(uint size, byte[] data);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteEnhMetaFile(nint metafile);
}
