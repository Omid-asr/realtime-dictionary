"""PROTOTYPE, throwaway. Read-only probe of one reader window.

For the window of a given program it reports: the window title, display
affinity (does it hide from screen capture?), a PrintWindow capture checked
for blackness, Windows OCR of that capture (with timing), and what UI
Automation exposes (Text pattern, document text, selection, and the
LegacyIAccessible value at the window centre). It never clicks or types.

    .venv\\Scripts\\python.exe probe.py Thorium.exe
"""
import ctypes
import sys
import time
from ctypes import wintypes

ctypes.windll.user32.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))  # Per-Monitor V2

import psutil
import win32con
import win32gui
import win32process
import win32ui
from PIL import Image

import ocr_util

user32 = ctypes.windll.user32


def find_window(exe):
    found = []

    def cb(h, _):
        if win32gui.IsWindowVisible(h) and win32gui.GetWindowText(h):
            _, pid = win32process.GetWindowThreadProcessId(h)
            try:
                if psutil.Process(pid).name().lower() == exe.lower():
                    l, t, r, b = win32gui.GetWindowRect(h)
                    found.append(((r - l) * (b - t), h))
            except psutil.Error:
                pass

    win32gui.EnumWindows(cb, None)
    return max(found)[1] if found else None


def capture_printwindow(h):
    l, t, r, b = win32gui.GetWindowRect(h)
    w, hgt = r - l, b - t
    hdc = win32gui.GetWindowDC(h)
    src = win32ui.CreateDCFromHandle(hdc)
    mem = src.CreateCompatibleDC()
    bmp = win32ui.CreateBitmap()
    bmp.CreateCompatibleBitmap(src, w, hgt)
    mem.SelectObject(bmp)
    ok = user32.PrintWindow(h, mem.GetSafeHdc(), 2)  # PW_RENDERFULLCONTENT
    info = bmp.GetInfo()
    img = Image.frombuffer("RGB", (info["bmWidth"], info["bmHeight"]),
                           bmp.GetBitmapBits(True), "raw", "BGRX", 0, 1)
    mem.DeleteDC(); src.DeleteDC(); win32gui.ReleaseDC(h, hdc)
    win32gui.DeleteObject(bmp.GetHandle())
    return ok, img


def dark_share(img):
    g = img.convert("L").resize((200, 200))
    px = g.tobytes()
    return sum(1 for p in px if p < 12) / len(px)


def uia_report(h):
    import comtypes
    import comtypes.client
    try:
        comtypes.CoInitializeEx(comtypes.COINIT_MULTITHREADED)
    except OSError:
        pass  # COM already initialised by winrt
    comtypes.client.GetModule("UIAutomationCore.dll")
    from comtypes.gen import UIAutomationClient as U
    uia = comtypes.client.CreateObject(U.CUIAutomation8, interface=U.IUIAutomation6)
    uia.ConnectionTimeout = 2000
    uia.TransactionTimeout = 2000
    root = uia.ElementFromHandle(h)
    # Chromium/Electron switch accessibility on when a client shows up: ask twice.
    for attempt in (1, 2):
        cond = uia.CreatePropertyCondition(U.UIA_IsTextPatternAvailablePropertyId, True)
        t0 = time.perf_counter()
        els = root.FindAll(U.TreeScope_Subtree, cond)
        dt = time.perf_counter() - t0
        n = els.Length if els else 0
        print(f"  UIA attempt {attempt}: {n} element(s) with a Text pattern ({dt:.2f}s)")
        if n:
            break
        time.sleep(2)
    for i in range(min(n, 4)):
        el = els.GetElement(i)
        tp = el.GetCurrentPattern(U.UIA_TextPatternId).QueryInterface(U.IUIAutomationTextPattern)
        txt = tp.DocumentRange.GetText(400).replace("\n", " ")
        sel = tp.GetSelection()
        stxt = sel.GetElement(0).GetText(200) if sel and sel.Length else ""
        print(f"   [{i}] {el.CurrentControlType} '{el.CurrentName[:60]}'")
        print(f"       text: {txt[:300]!r}")
        print(f"       selection: {stxt!r}")
    # Page-like elements (Acrobat/Foxit expose the page through MSAA, if at all).
    pid = win32process.GetWindowThreadProcessId(h)[1]
    allc = root.FindAll(U.TreeScope_Subtree, uia.CreateTrueCondition())
    shown = 0
    for i in range(allc.Length if allc else 0):
        el = allc.GetElement(i)
        if el.CurrentProcessId != pid:
            continue
        cls = el.CurrentClassName or ""
        if el.CurrentControlType in (50030, 50033) or "page" in cls.lower() or "view" in cls.lower():
            try:
                la = el.GetCurrentPattern(U.UIA_LegacyIAccessiblePatternId).QueryInterface(
                    U.IUIAutomationLegacyIAccessiblePattern)
                val = la.CurrentValue or ""
            except Exception:  # noqa: BLE001
                val = "(no legacy pattern)"
            print(f"   page-like: type={el.CurrentControlType} class={cls!r} name={el.CurrentName[:50]!r} legacy value={val[:150]!r}")
            shown += 1
            if shown >= 8:
                break
    print(f"  elements in the reader's UIA tree: {allc.Length if allc else 0}")

def main():
    exe = sys.argv[1]
    h = find_window(exe)
    if not h:
        print(f"{exe}: no visible window"); return
    if win32gui.IsIconic(h):
        user32.ShowWindow(h, 4)  # SW_SHOWNOACTIVATE: restore without taking focus
        time.sleep(1.5)
    proc = psutil.Process(win32process.GetWindowThreadProcessId(h)[1])
    print(f"== {exe}  hwnd={h:#x}")
    print(f"  title: {win32gui.GetWindowText(h)!r}")
    print(f"  class: {win32gui.GetClassName(h)!r}")
    aff = wintypes.DWORD()
    user32.GetWindowDisplayAffinity(h, ctypes.byref(aff))
    print(f"  display affinity: {aff.value} (0 = capture allowed)")
    ok, img = capture_printwindow(h)
    img.save(f"probe-{exe}.png")
    print(f"  PrintWindow ok={ok}, size={img.size}, near-black share={dark_share(img):.0%}  -> probe-{exe}.png")
    t0 = time.perf_counter()
    lines = ocr_util.ocr_image(img)
    dt = time.perf_counter() - t0
    words = sum(len(l["words"]) for l in lines)
    print(f"  OCR: {len(lines)} lines, {words} words in {dt:.2f}s")
    for l in lines[:12]:
        print("   |", l["text"][:110])
    proc.cpu_percent(None)
    if '--no-uia' in sys.argv:
        return
    uia_report(h)
    time.sleep(3)
    print(f"  reader CPU over the 3 s after UIA: {proc.cpu_percent(None):.0f}%")
    # Did the reader open a dialog (e.g. Acrobat's untagged-document prompt)?
    wins = []
    win32gui.EnumWindows(lambda w, _: wins.append(w) if win32gui.IsWindowVisible(w) and
                         win32process.GetWindowThreadProcessId(w)[1] == proc.pid else None, None)
    print(f"  reader's visible windows now: {[win32gui.GetWindowText(w) for w in wins]}")


if __name__ == "__main__":
    main()
