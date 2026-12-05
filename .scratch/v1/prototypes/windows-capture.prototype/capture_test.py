"""PROTOTYPE, throwaway: the Windows capture test (ticket 08).

A tray app. In Acrobat, Foxit, Thorium, the Kindle app (and Kindle for Web in a
browser) it does what part 2 will do, minus the meaning:

  Ctrl+click a word  ->  the click is swallowed (the reader never sees it)
                      ->  the reader window is captured (PrintWindow) and OCR'd
                      ->  the word under the pointer, its sentence and the title
                      ->  a side panel at the screen edge, shown WITHOUT focus
                      ->  a click-through overlay: the word filled yellow, the
                          sentence underlined, on the reader's page

Closing: Esc (seen by a keyboard hook, swallowed only while the panel is open),
a plain click anywhere outside the panel, or the x on the panel. The overlay
clears itself on scroll (wheel or paging keys). Tray menu: Dictionary Mode
(also Ctrl pressed twice), double-click trigger, UI Automation comparison.

Everything is logged to runs/log.jsonl, with the captured crop per lookup.
It never uses the clipboard.

    run.bat        (or: .venv\\Scripts\\python.exe capture_test.py)
"""
import ctypes
import http.server
import json
import os
import queue
import re
import statistics
import sys
import threading
import time
import traceback
from ctypes import wintypes

user32 = ctypes.windll.user32
user32.SetProcessDpiAwarenessContext(ctypes.c_void_p(-4))  # Per-Monitor V2

import tkinter as tk  # noqa: E402

import psutil  # noqa: E402
import pystray  # noqa: E402
import win32gui  # noqa: E402
import win32process  # noqa: E402
from PIL import Image, ImageDraw  # noqa: E402

import ocr_util  # noqa: E402
from probe import capture_printwindow, dark_share  # noqa: E402

HERE = os.path.dirname(os.path.abspath(__file__))
RUNS = os.path.join(HERE, "runs")
os.makedirs(RUNS, exist_ok=True)
LOG = os.path.join(RUNS, "log.jsonl")

# ---------------------------------------------------------------- settings
SETTINGS = {"dictionary_mode": False, "double_click": False, "uia": True}
DWELL_S = 0.7  # the user tried it in Foxit (2026-12-05): "the time was right"
PANEL_W = 430  # logical px

READERS = {
    "acrobat.exe": "Acrobat",
    "acrord32.exe": "Acrobat",
    "foxitpdfreader.exe": "Foxit",
    "thorium.exe": "Thorium",
    "kindle.exe": "Kindle",
}
BROWSERS = {"chrome.exe", "msedge.exe"}


def reader_of(hwnd):
    """(reader name, process name) if hwnd is a supported reader window, else None."""
    try:
        pid = win32process.GetWindowThreadProcessId(hwnd)[1]
        exe = psutil.Process(pid).name().lower()
    except Exception:  # noqa: BLE001
        return None
    if exe in READERS:
        return READERS[exe], exe
    if exe in BROWSERS and "kindle" in win32gui.GetWindowText(hwnd).lower():
        return "Kindle for Web", exe
    return None


def root_window_at(x, y):
    h = user32.WindowFromPoint(wintypes.POINT(x, y))
    return user32.GetAncestor(h, 2) if h else 0  # GA_ROOT


# ---------------------------------------------------------------- shared state
ui_q = queue.Queue()      # messages to the tk thread
job_q = queue.Queue()     # lookups for the worker
state = {
    "panel_open": False, "overlay_open": False, "panel_rect": (0, 0, 0, 0),
    "panel_hwnd": 0, "overlay_hwnd": 0, "lookup_n": 0,
    "last_move": (0, 0, 0.0), "dwell_fired_at": None,
    "text_height": {},    # hwnd -> median OCR word height (screen px)
    "last": None,
}


def log(entry):
    with open(LOG, "a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


# ---------------------------------------------------------------- titles
TITLE_RULES = {
    "Acrobat": lambda t: re.sub(r"\s+-\s+Adobe Acrobat.*$", "", t),
    "Foxit": lambda t: re.sub(r"\s+-\s+Foxit PDF Reader$", "", t),
    "Thorium": lambda t: re.sub(r"^Thorium(\s*[-–]\s*)?", "", t),
    "Kindle for Web": lambda t: re.sub(r"\s+-\s+(Google Chrome|Microsoft​? Edge|Personal - Microsoft Edge).*$", "", t),
}


def title_of(reader, hwnd, uia_ctx):
    raw = win32gui.GetWindowText(hwnd)
    if reader == "Kindle":
        t = uia_ctx.kindle_title(hwnd) if uia_ctx else None
        return (t, "UI Automation (book element)", raw) if t else (None, "none", raw)
    t = TITLE_RULES.get(reader, lambda s: s)(raw).strip()
    return (t, "window title", raw) if t else (None, "none", raw)


# ---------------------------------------------------------------- OCR -> word + sentence
ABBREV = {"mr", "mrs", "ms", "dr", "st", "mt", "no", "vs", "etc", "e.g", "i.e", "fig", "vol", "ch", "pp", "jr", "sr", "prof", "inc", "co"}
CLOSERS = "\"'”’)]»"


def clean(w):
    return re.sub(r"^[^\w]+|[^\w]+$", "", w)


def ends_sentence(tok):
    t = tok.rstrip(CLOSERS)
    if not t or t[-1] not in ".!?":
        return False
    if t[-1] == ".":
        core = t[:-1].lstrip("\"'“‘([").lower()
        if core in ABBREV or (len(core) == 1 and core.isalpha()):
            return False  # Mr. / A. Conan Doyle
    return True


def split_segments(lines):
    """OCR lines -> segments, cutting a line where there's a column-sized gap."""
    segs = []
    for ln in lines:
        words = ln["words"]
        if not words:
            continue
        h = statistics.median(w["box"][3] - w["box"][1] for w in words)
        cur = [words[0]]
        for prev, w in zip(words, words[1:]):
            if w["box"][0] - prev["box"][2] > max(2.5 * h, 25):
                segs.append(cur); cur = []
            cur.append(w)
        segs.append(cur)
    def seg(ws):
        return {"words": ws,
                "l": min(w["box"][0] for w in ws), "t": min(w["box"][1] for w in ws),
                "r": max(w["box"][2] for w in ws), "b": max(w["box"][3] for w in ws)}

    out = [seg(ws) for ws in segs]
    # OCR sometimes splits one printed line into two "lines": join pieces on the same
    # row that sit closer than a column gap.
    changed = True
    while changed:
        changed = False
        for a in out:
            for b in out:
                if a is b:
                    continue
                hgt = min(a["b"] - a["t"], b["b"] - b["t"])
                vov = min(a["b"], b["b"]) - max(a["t"], b["t"])
                gap = b["l"] - a["r"]
                # same yardstick as the column cut above: median word height
                wh = min(statistics.median(w["box"][3] - w["box"][1] for w in s["words"]) for s in (a, b))
                if vov > 0.5 * hgt and -2 <= gap <= max(2.5 * wh, 25):
                    out.remove(a); out.remove(b)
                    out.append(seg(sorted(a["words"] + b["words"], key=lambda w: w["box"][0])))
                    changed = True
                    break
            if changed:
                break
    return out


def find_target(segs, x, y):
    best, best_d = None, 1e9
    for si, s in enumerate(segs):
        for wi, w in enumerate(s["words"]):
            l, t, r, b = w["box"]
            dx = 0 if l - 3 <= x <= r + 3 else min(abs(x - l), abs(x - r))
            dy = 0 if t - 3 <= y <= b + 3 else min(abs(y - t), abs(y - b))
            d = dx + 3 * dy
            if d < best_d:
                best, best_d = (si, wi), d
    if best is None or best_d > 40:
        return None
    return best


def h_overlap(a, b):
    ov = min(a["r"], b["r"]) - max(a["l"], b["l"])
    return ov / max(1, min(a["r"] - a["l"], b["r"] - b["l"]))


def build_block(segs, si):
    """The lines of the target's paragraph, top to bottom.

    Walks up and down the target's column and stops at a paragraph or heading
    break: a top-to-top pitch clearly larger than the column's usual line pitch.
    """
    tgt = segs[si]
    lh = tgt["b"] - tgt["t"]
    block = [si]
    col = sorted((s for s in segs if h_overlap(s, tgt) > 0.3), key=lambda s: s["t"])
    pitches = [b["t"] - a["t"] for a, b in zip(col, col[1:]) if 0.6 * lh < b["t"] - a["t"] < 3 * lh]
    pitch = statistics.median(pitches) if pitches else 1.5 * lh

    def wh(s):  # tallest word ≈ the font's full height; a median misjudges one-word lines ("days.")
        return max(w["box"][3] - w["box"][1] for w in s["words"])

    tgt_wh = wh(tgt)

    def other_size(s):  # the reader's own toolbar or tab labels, a caption, a page header
        return abs(wh(s) - tgt_wh) > 0.3 * tgt_wh

    def walk(direction):
        cur = tgt
        for _ in range(14):
            if direction < 0:
                cands = [(i, s) for i, s in enumerate(segs) if s["b"] <= cur["t"] + lh * 0.3 and i not in block]
                cands = [(i, s) for i, s in cands if h_overlap(s, tgt) > 0.3]
                if not cands:
                    return
                i, s = max(cands, key=lambda c: c[1]["b"])
                if cur["t"] - s["b"] > 2.2 * lh or cur["t"] - s["t"] > 1.2 * pitch or other_size(s):
                    return
                block.insert(0, i)
            else:
                cands = [(i, s) for i, s in enumerate(segs) if s["t"] >= cur["b"] - lh * 0.3 and i not in block]
                cands = [(i, s) for i, s in cands if h_overlap(s, tgt) > 0.3]
                if not cands:
                    return
                i, s = min(cands, key=lambda c: c[1]["t"])
                if s["t"] - cur["b"] > 2.2 * lh or s["t"] - cur["t"] > 1.2 * pitch or other_size(s):
                    return
                block.append(i)
            cur = s

    walk(-1)
    walk(+1)
    return block


def word_and_sentence(lines, x, y, crop_box):
    segs = split_segments(lines)
    hit = find_target(segs, x, y)
    if not hit:
        return None
    si, wi = hit
    block = build_block(segs, si)
    # Token stream across the block, joining words hyphenated at line ends.
    toks = []  # (text, [boxes])
    target_idx = None
    for bi, s_i in enumerate(block):
        for w_i, w in enumerate(segs[s_i]["words"]):
            if toks and toks[-1][2] and w_i == 0:  # previous line ended "xxx-"
                prev = toks.pop()
                toks.append((prev[0][:-1] + w["text"], prev[1] + [w["box"]], False))
            else:
                last_in_line = w_i == len(segs[s_i]["words"]) - 1 and bi < len(block) - 1
                hyph = last_in_line and re.search(r"[A-Za-z]-$", w["text"]) is not None
                toks.append((w["text"], [w["box"]], hyph))
            if s_i == si and w_i == wi:
                target_idx = len(toks) - 1
    start = target_idx
    while start > 0 and not ends_sentence(toks[start - 1][0]):
        start -= 1
    end = target_idx
    while end < len(toks) - 1 and not ends_sentence(toks[end][0]):
        end += 1
    flags = []
    top_seg, bot_seg = segs[block[0]], segs[block[-1]]
    lh = segs[si]["b"] - segs[si]["t"]
    if start == 0 and top_seg["t"] - crop_box[1] < 1.5 * lh:
        flags.append("may continue above the captured area")
    if start == 0 and toks[0][0][:1].islower():
        flags.append("starts mid-sentence (the start is probably on the previous page or column)")
    if end == len(toks) - 1 and not ends_sentence(toks[end][0]):
        flags.append("no end found" + (" (reached the bottom of the captured area)"
                                         if crop_box[3] - bot_seg["b"] < 1.5 * lh else ""))
    sent = toks[start:end + 1]
    sb = [b for t in sent for b in t[1]]
    return {
        # the sentence's rectangle and its paragraph's column, so the panel can avoid them
        "sentence_rect": (min(b[0] for b in sb), min(b[1] for b in sb), max(b[2] for b in sb), max(b[3] for b in sb)),
        "column": (min(segs[i]["l"] for i in block), max(segs[i]["r"] for i in block)),
        "word": clean(toks[target_idx][0]),
        "word_raw": toks[target_idx][0],
        "word_boxes": toks[target_idx][1],
        "sentence": " ".join(t[0] for t in sent),
        "sentence_boxes": [b for t in sent for b in t[1]],
        "target_in_sentence": target_idx - start,
        "sentence_tokens": [t[0] for t in sent],
        "flags": flags,
        "line_height": lh,
    }


# ---------------------------------------------------------------- UI Automation (worker thread only)
class UIA:
    def __init__(self):
        import comtypes
        import comtypes.client
        try:
            comtypes.CoInitializeEx(comtypes.COINIT_MULTITHREADED)
        except OSError:
            pass
        comtypes.client.GetModule("UIAutomationCore.dll")
        from comtypes.gen import UIAutomationClient as U
        self.U = U
        self.uia = comtypes.client.CreateObject(U.CUIAutomation8, interface=U.IUIAutomation6)
        self.uia.ConnectionTimeout = 1500
        self.uia.TransactionTimeout = 1500
        self._titles = {}

    def kindle_title(self, hwnd):
        hit = self._titles.get(hwnd)
        if hit and time.time() - hit[1] < 20:
            return hit[0]
        U = self.U
        try:
            root = self.uia.ElementFromHandle(hwnd)
            el = root.FindFirst(U.TreeScope_Descendants,
                                self.uia.CreatePropertyCondition(U.UIA_ControlTypePropertyId, U.UIA_DocumentControlTypeId))
            name = el.CurrentName if el else None
        except Exception:  # noqa: BLE001
            name = None
        self._titles[hwnd] = (name, time.time())
        return name

    def at_point(self, x, y):
        """Word and paragraph through UIA TextPattern.RangeFromPoint, or why not."""
        U = self.U
        t0 = time.perf_counter()
        out = {"word": None, "paragraph": None, "note": ""}
        try:
            pt = U.tagPOINT(x, y)
            el = self.uia.ElementFromPoint(pt)
            try:
                out["element"] = f"{el.CurrentControlType} '{(el.CurrentName or '')[:60]}' in {psutil.Process(el.CurrentProcessId).name()}"
            except Exception:  # noqa: BLE001
                out["element"] = "?"
            walker = self.uia.ControlViewWalker
            e = el
            for _ in range(10):
                if e is None:
                    break
                if e.GetCurrentPropertyValue(U.UIA_IsTextPatternAvailablePropertyId):
                    break
                e = walker.GetParentElement(e)
            if e is None or not e.GetCurrentPropertyValue(U.UIA_IsTextPatternAvailablePropertyId):
                out["note"] = "no Text pattern at this point"
                try:
                    la = el.GetCurrentPattern(U.UIA_LegacyIAccessiblePatternId).QueryInterface(
                        U.IUIAutomationLegacyIAccessiblePattern)
                    if la.CurrentValue:
                        out["paragraph"] = la.CurrentValue[:600]
                        out["note"] += "; LegacyIAccessible value used"
                except Exception:  # noqa: BLE001
                    pass
            else:
                tp = e.GetCurrentPattern(U.UIA_TextPatternId).QueryInterface(U.IUIAutomationTextPattern)
                r = tp.RangeFromPoint(pt)
                r.ExpandToEnclosingUnit(U.TextUnit_Word)
                out["word"] = r.GetText(100).strip()
                r2 = tp.RangeFromPoint(pt)
                r2.ExpandToEnclosingUnit(U.TextUnit_Paragraph)
                out["paragraph"] = r2.GetText(1500).strip()
        except Exception as ex:  # noqa: BLE001
            out["note"] = f"error: {ex.args[1] if len(getattr(ex, 'args', ())) > 1 else ex}"
        out["ms"] = round((time.perf_counter() - t0) * 1000)
        return out


# ---------------------------------------------------------------- the lookup (worker thread)
def do_lookup(job, uia_ctx):
    x, y, hwnd, trigger = job["x"], job["y"], job["hwnd"], job["trigger"]
    reader, exe = job["reader"]
    state["lookup_n"] += 1
    n = state["lookup_n"]
    t0 = time.perf_counter()
    l, t, r, b = win32gui.GetWindowRect(hwnd)
    pre = state.get("precapture")
    if (trigger == "double-click" and pre and pre["hwnd"] == hwnd and pre["rect"] == (l, t, r, b)
            and time.time() - pre["time"] < 1.5):
        ok, img, method = True, pre["img"], "PrintWindow at the first click (before the reader's selection)"
    else:
        ok, img = capture_printwindow(hwnd)
        method = "PrintWindow"
    if not ok or dark_share(img) > 0.9:
        from PIL import ImageGrab
        img = ImageGrab.grab(bbox=(l, t, r, b), all_screens=True)
        method = "screen grab"
    t_cap = time.perf_counter()
    # A band around the pointer, the full width of the window.
    band = 320
    cy = y - t
    crop_box = (0, max(0, cy - band), img.width, min(img.height, cy + band))
    crop = img.crop(crop_box)
    th = state["text_height"].get(hwnd)
    # Small print (and the first lookup in a window, size unknown) gets ×3: at ×2,
    # ~13 px Times in Acrobat lost full stops ("door Then") and read "in" as "m".
    scale = 1 if (th and th >= 20) else 2 if (th and th >= 15) else 3
    if scale != 1:
        crop = crop.resize((crop.width * scale, crop.height * scale), Image.LANCZOS)
    lines = ocr_util.ocr_image(crop, scale=scale, offset=(l + crop_box[0], t + crop_box[1]))
    t_ocr = time.perf_counter()
    heights = [w["box"][3] - w["box"][1] for ln in lines for w in ln["words"]]
    if heights:
        state["text_height"][hwnd] = statistics.median(heights)
    screen_crop = (l + crop_box[0], t + crop_box[1], l + crop_box[2], t + crop_box[3])
    res = word_and_sentence(lines, x, y, screen_crop)
    t_parse = time.perf_counter()
    title, title_src, raw_title = title_of(reader, hwnd, uia_ctx)
    entry = {
        "n": n, "time": time.strftime("%H:%M:%S"), "trigger": trigger, "reader": reader, "exe": exe,
        "window_title": raw_title, "title": title or "General", "title_source": title_src,
        "point": [x, y], "capture": method, "ocr_scale": scale,
        "ms": {"capture": round((t_cap - t0) * 1000), "ocr": round((t_ocr - t_cap) * 1000),
               "parse": round((t_parse - t_ocr) * 1000), "to_panel": round((time.perf_counter() - t0) * 1000)},
        "word": res["word"] if res else None,
        "sentence": res["sentence"] if res else None,
        "flags": res["flags"] if res else ["no word under the pointer"],
    }
    if res or not trigger.startswith("Dictionary Mode"):
        ui_q.put(("show", entry, res, (l, t, r, b), (x, y)))
    else:
        entry["flags"].append("rest on empty space: no panel")
    # Save the crop with the pointer marked, for checking afterwards.
    dbg = img.crop(crop_box).convert("RGB")
    d = ImageDraw.Draw(dbg)
    px, py = x - l - crop_box[0], y - t - crop_box[1]
    d.ellipse((px - 5, py - 5, px + 5, py + 5), outline=(255, 0, 0), width=2)
    dbg.save(os.path.join(RUNS, f"{n:03d}-{reader.replace(' ', '_')}.png"))
    if SETTINGS["uia"] and uia_ctx:
        if root_window_at(x, y) == hwnd:
            entry["uia"] = uia_ctx.at_point(x, y)
        else:  # another window covers the reader here: don't read it
            entry["uia"] = {"word": None, "paragraph": None, "note": "reader covered at this point", "ms": 0}
        ui_q.put(("uia", n, entry["uia"]))
    entry["ms"]["total"] = round((time.perf_counter() - t0) * 1000)
    state["last"] = entry
    log(entry)


def worker():
    try:
        uia_ctx = UIA()
    except Exception:  # noqa: BLE001
        uia_ctx = None
        log({"error": "UIA init failed", "trace": traceback.format_exc()})
    while True:
        job = job_q.get()
        while not job_q.empty():  # only the latest lookup matters
            job = job_q.get()
        try:
            do_lookup(job, uia_ctx)
        except Exception:  # noqa: BLE001
            log({"error": "lookup failed", "trace": traceback.format_exc()})
            ui_q.put(("error", traceback.format_exc()))


def precapture(x, y):
    hwnd = root_window_at(x, y)
    if not hwnd or not reader_of(hwnd):
        return
    try:
        ok, img = capture_printwindow(hwnd)
        if ok:
            state["precapture"] = {"hwnd": hwnd, "img": img, "rect": win32gui.GetWindowRect(hwnd), "time": time.time()}
    except Exception:  # noqa: BLE001
        pass


def request_lookup(x, y, trigger):
    hwnd = root_window_at(x, y)
    if not hwnd or hwnd in (state["panel_hwnd"], state["overlay_hwnd"]):
        return False
    rd = reader_of(hwnd)
    if not rd:
        return False
    job_q.put({"x": x, "y": y, "hwnd": hwnd, "trigger": trigger, "reader": rd})
    return True


# ---------------------------------------------------------------- low-level hooks (hook thread)
LRESULT = ctypes.c_ssize_t
HOOKPROC = ctypes.WINFUNCTYPE(LRESULT, ctypes.c_int, wintypes.WPARAM, wintypes.LPARAM)
user32.SetWindowsHookExW.argtypes = [ctypes.c_int, HOOKPROC, wintypes.HINSTANCE, wintypes.DWORD]
user32.SetWindowsHookExW.restype = wintypes.HHOOK
user32.CallNextHookEx.argtypes = [wintypes.HHOOK, ctypes.c_int, wintypes.WPARAM, wintypes.LPARAM]
user32.CallNextHookEx.restype = LRESULT
user32.WindowFromPoint.argtypes = [wintypes.POINT]
user32.WindowFromPoint.restype = wintypes.HWND
user32.GetAncestor.argtypes = [wintypes.HWND, ctypes.c_uint]
user32.GetAncestor.restype = wintypes.HWND


class MSLL(ctypes.Structure):
    _fields_ = [("pt", wintypes.POINT), ("mouseData", wintypes.DWORD), ("flags", wintypes.DWORD),
                ("time", wintypes.DWORD), ("extra", ctypes.c_size_t)]


class KBLL(ctypes.Structure):
    _fields_ = [("vk", wintypes.DWORD), ("scan", wintypes.DWORD), ("flags", wintypes.DWORD),
                ("time", wintypes.DWORD), ("extra", ctypes.c_size_t)]


WM_MOUSEMOVE, WM_LBUTTONDOWN, WM_LBUTTONUP = 0x200, 0x201, 0x202
WM_RBUTTONDOWN, WM_MBUTTONDOWN, WM_MOUSEWHEEL, WM_MOUSEHWHEEL = 0x204, 0x207, 0x20A, 0x20E
WM_KEYDOWN, WM_KEYUP, WM_SYSKEYDOWN, WM_SYSKEYUP = 0x100, 0x101, 0x104, 0x105
VK_CONTROL, VK_LCONTROL, VK_RCONTROL, VK_ESCAPE = 0x11, 0xA2, 0xA3, 0x1B
SCROLL_KEYS = {0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x20}  # PgUp PgDn End Home arrows Space
hooks = {"mouse": None, "kbd": None, "swallow_up": False, "last_down": (0, 0, 0),
         "ctrl_taps": [], "other_key": False, "esc_down": False}


def in_panel(x, y):
    l, t, r, b = state["panel_rect"]
    return state["panel_open"] and l <= x < r and t <= y < b


def ctrl_held():
    return bool(user32.GetAsyncKeyState(VK_CONTROL) & 0x8000)


@HOOKPROC
def mouse_proc(code, wparam, lparam):
    if code == 0:
        m = ctypes.cast(lparam, ctypes.POINTER(MSLL)).contents
        x, y = m.pt.x, m.pt.y
        injected = m.flags & 1
        if wparam == WM_MOUSEMOVE:
            lx, ly, _ = state["last_move"]
            if abs(x - lx) > 2 or abs(y - ly) > 2:
                state["last_move"] = (x, y, time.time())
        elif wparam == WM_LBUTTONDOWN and not injected:
            hooks["ctrl_taps"].clear()
            if in_panel(x, y):
                pass
            elif ctrl_held() and request_lookup(x, y, "Ctrl+click"):
                hooks["swallow_up"] = True
                return 1  # the reader never sees this click
            else:
                if state["panel_open"] or state["overlay_open"]:
                    ui_q.put(("close", "click outside"))
                lt, lx, ly = hooks["last_down"]
                now = m.time
                if (SETTINGS["double_click"] and now - lt <= user32.GetDoubleClickTime()
                        and abs(x - lx) <= 4 and abs(y - ly) <= 4):
                    threading.Timer(0.15, request_lookup, (x, y, "double-click")).start()
                    hooks["last_down"] = (0, 0, 0)
                else:
                    hooks["last_down"] = (now, x, y)
                    if SETTINGS["double_click"]:
                        # The reader paints its own selection on the 2nd click and OCR then
                        # misreads the selected word ("mafi", "Bohemiå"): grab the page now.
                        threading.Thread(target=precapture, args=(x, y), daemon=True).start()
        elif wparam == WM_LBUTTONUP and hooks["swallow_up"]:
            hooks["swallow_up"] = False
            return 1
        elif wparam in (WM_RBUTTONDOWN, WM_MBUTTONDOWN):
            hooks["ctrl_taps"].clear()
        elif wparam in (WM_MOUSEWHEEL, WM_MOUSEHWHEEL):
            hooks["ctrl_taps"].clear()
            if state["overlay_open"] and not in_panel(x, y):
                ui_q.put(("clear_overlay", "scroll wheel"))
    return user32.CallNextHookEx(None, code, wparam, lparam)


@HOOKPROC
def kbd_proc(code, wparam, lparam):
    if code == 0:
        k = ctypes.cast(lparam, ctypes.POINTER(KBLL)).contents
        vk, injected = k.vk, k.flags & 0x10
        down = wparam in (WM_KEYDOWN, WM_SYSKEYDOWN)
        if not injected:
            if vk == VK_ESCAPE and state["panel_open"]:
                if down:
                    hooks["esc_down"] = True
                    ui_q.put(("close", "Esc"))
                    return 1
            if vk == VK_ESCAPE and not down and hooks["esc_down"]:
                hooks["esc_down"] = False
                return 1
            if vk in (VK_LCONTROL, VK_RCONTROL, VK_CONTROL):
                now = time.time()
                if down:
                    if not hooks.get("ctrl_down_at"):
                        hooks["ctrl_down_at"] = now
                else:
                    held = now - (hooks.get("ctrl_down_at") or now)
                    hooks["ctrl_down_at"] = None
                    taps = hooks["ctrl_taps"]
                    if held > 0.35:  # a held Ctrl (Ctrl+wheel, Ctrl+click) is not a tap
                        taps.clear()
                    else:
                        taps[:] = [tp for tp in taps if now - tp < 0.45] + [now]
                        if len(taps) >= 2:
                            taps.clear()
                            ui_q.put(("toggle_dict", None))
            elif down:
                hooks["ctrl_taps"].clear()
                if vk in SCROLL_KEYS and state["overlay_open"]:
                    ui_q.put(("clear_overlay", "paging key"))
    return user32.CallNextHookEx(None, code, wparam, lparam)


def hook_thread():
    hooks["mouse"] = user32.SetWindowsHookExW(14, mouse_proc, None, 0)
    hooks["kbd"] = user32.SetWindowsHookExW(13, kbd_proc, None, 0)
    msg = wintypes.MSG()
    while user32.GetMessageW(ctypes.byref(msg), None, 0, 0) > 0:
        user32.TranslateMessage(ctypes.byref(msg))
        user32.DispatchMessageW(ctypes.byref(msg))


# ---------------------------------------------------------------- windows without focus (tk thread)
GWL_EXSTYLE, GWLP_WNDPROC = -20, -4
WS_EX_TOPMOST, WS_EX_TOOLWINDOW, WS_EX_NOACTIVATE = 0x8, 0x80, 0x08000000
WS_EX_LAYERED, WS_EX_TRANSPARENT = 0x80000, 0x20
SW_HIDE, SW_SHOWNOACTIVATE = 0, 4
SWP_NOACTIVATE, SWP_SHOWWINDOW = 0x10, 0x40
HWND_TOPMOST = wintypes.HWND(-1)
user32.GetWindowLongPtrW.restype = ctypes.c_ssize_t
user32.GetWindowLongPtrW.argtypes = [wintypes.HWND, ctypes.c_int]
user32.SetWindowLongPtrW.restype = ctypes.c_ssize_t
user32.SetWindowLongPtrW.argtypes = [wintypes.HWND, ctypes.c_int, ctypes.c_ssize_t]
user32.CallWindowProcW.restype = LRESULT
user32.CallWindowProcW.argtypes = [ctypes.c_ssize_t, wintypes.HWND, ctypes.c_uint, wintypes.WPARAM, wintypes.LPARAM]
user32.SetWindowPos.argtypes = [wintypes.HWND, wintypes.HWND, ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_int, ctypes.c_uint]
WNDPROC = ctypes.WINFUNCTYPE(LRESULT, wintypes.HWND, ctypes.c_uint, wintypes.WPARAM, wintypes.LPARAM)
_keep = []


def no_activate(tkwin, click_through=False):
    tkwin.update_idletasks()
    hwnd = user32.GetParent(tkwin.winfo_id())
    ex = user32.GetWindowLongPtrW(hwnd, GWL_EXSTYLE)
    ex |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE
    if click_through:
        ex |= WS_EX_LAYERED | WS_EX_TRANSPARENT
    user32.SetWindowLongPtrW(hwnd, GWL_EXSTYLE, ex)
    old = user32.GetWindowLongPtrW(hwnd, GWLP_WNDPROC)

    def proc(h, msg, wp, lp):
        if msg == 0x21:  # WM_MOUSEACTIVATE
            return 3  # MA_NOACTIVATE
        return user32.CallWindowProcW(old, h, msg, wp, lp)

    cb = WNDPROC(proc)
    _keep.append(cb)
    user32.SetWindowLongPtrW(hwnd, GWLP_WNDPROC, ctypes.cast(cb, ctypes.c_void_p).value)
    return hwnd


def place(hwnd, x, y, w, h, tkwin=None):
    if tkwin is not None:
        tkwin.geometry(f"{int(w)}x{int(h)}+{int(x)}+{int(y)}")
        tkwin.update_idletasks()
    user32.SetWindowPos(hwnd, HWND_TOPMOST, int(x), int(y), int(w), int(h), SWP_NOACTIVATE | SWP_SHOWWINDOW)
    user32.ShowWindow(hwnd, SW_SHOWNOACTIVATE)


class MONITORINFO(ctypes.Structure):
    _fields_ = [("cbSize", wintypes.DWORD), ("rcMonitor", wintypes.RECT), ("rcWork", wintypes.RECT), ("dwFlags", wintypes.DWORD)]


def work_area(x, y):
    user32.MonitorFromPoint.restype = wintypes.HANDLE
    mon = user32.MonitorFromPoint(wintypes.POINT(x, y), 2)
    mi = MONITORINFO(); mi.cbSize = ctypes.sizeof(MONITORINFO)
    user32.GetMonitorInfoW(mon, ctypes.byref(mi))
    dpi, dpi_y = ctypes.c_uint(), ctypes.c_uint()
    ctypes.windll.shcore.GetDpiForMonitor(mon, 0, ctypes.byref(dpi), ctypes.byref(dpi_y))
    r = mi.rcWork
    return (r.left, r.top, r.right, r.bottom), dpi.value / 96


class App:
    KEY = "#ff00fe"

    def __init__(self):
        self.root = tk.Tk()
        self.root.overrideredirect(True)
        self.root.configure(bg="#fbfaf7")
        bar = tk.Frame(self.root, bg="#fbfaf7")
        bar.pack(fill="x", padx=14, pady=(10, 0))
        self.head = tk.Label(bar, text="Capture test", font=("Segoe UI", 10), fg="#777", bg="#fbfaf7")
        self.head.pack(side="left")
        x = tk.Label(bar, text="✕", font=("Segoe UI", 13), fg="#555", bg="#fbfaf7", cursor="hand2")
        x.pack(side="right")
        x.bind("<Button-1>", lambda e: self.close("x button"))
        self.text = tk.Text(self.root, wrap="word", bd=0, bg="#fbfaf7", fg="#1d1d1f", padx=14, pady=8,
                            font=("Segoe UI", 12), spacing1=2, spacing3=4, takefocus=0, cursor="arrow")
        self.text.pack(fill="both", expand=True)
        self.text.tag_configure("label", font=("Segoe UI", 9, "bold"), foreground="#8a8a8a", spacing1=12)
        self.text.tag_configure("word", font=("Segoe UI", 20, "bold"))
        self.text.tag_configure("hl", background="#ffe066")
        self.text.tag_configure("small", font=("Segoe UI", 10), foreground="#666")
        self.text.tag_configure("warn", font=("Segoe UI", 10), foreground="#b45309")
        for seq in ("<Double-Button-1>", "<Key>"):
            self.text.bind(seq, lambda e: "break")
        # Drag the panel anywhere by pressing on it (not the ✕); the next panels open where it was left.
        self.drag = None
        for wdg in (bar, self.head, self.text):
            wdg.bind("<Button-1>", self.drag_start)
            wdg.bind("<B1-Motion>", self.drag_move)
            wdg.bind("<ButtonRelease-1>", self.drag_end)
        bar.configure(cursor="fleur"); self.head.configure(cursor="fleur")
        self.panel_hwnd = no_activate(self.root)
        state["panel_hwnd"] = self.panel_hwnd
        user32.ShowWindow(self.panel_hwnd, SW_HIDE)

        self.ov = tk.Toplevel(self.root)
        self.ov.overrideredirect(True)
        self.ov.configure(bg=self.KEY)
        self.ov.attributes("-transparentcolor", self.KEY)
        self.ov.attributes("-alpha", 0.55)
        self.canvas = tk.Canvas(self.ov, bg=self.KEY, highlightthickness=0, bd=0)
        self.canvas.pack(fill="both", expand=True)
        self.ov_hwnd = no_activate(self.ov, click_through=True)
        state["overlay_hwnd"] = self.ov_hwnd
        user32.ShowWindow(self.ov_hwnd, SW_HIDE)
        self.current_n = None
        self.root.after(30, self.pump)
        self.root.after(100, self.dwell_check)

    # -- dragging the panel
    def drag_start(self, e):
        l, t, r, b = state["panel_rect"]
        self.drag = (e.x_root - l, e.y_root - t, r - l, b - t)
        self.dragged = False
        return "break"

    def drag_move(self, e):
        if self.drag:
            dx, dy, w, h = self.drag
            x, y = e.x_root - dx, e.y_root - dy
            state["panel_rect"] = (x, y, x + w, y + h)
            place(self.panel_hwnd, x, y, w, h, self.root)
            self.dragged = True
        return "break"

    def drag_end(self, e):
        if self.drag and self.dragged:
            state["panel_user_rect"] = state["panel_rect"]
            log({"event": "panel moved by the user", "rect": state["panel_rect"], "time": time.strftime("%H:%M:%S")})
        self.drag = None
        return "break"

    # -- panel
    def show(self, entry, res, wrect, pt):
        self.current_n = entry["n"]
        (wl, wt, wr, wb), s = work_area(*pt)
        w = int(PANEL_W * s)
        gap = int(16 * s)
        # Keep the paragraph readable: a full-height edge panel only where it misses the
        # paragraph's column; otherwise a card just below (or above) the sentence.
        if res:
            cl, cr = res["column"]
            _, st, _, sbm = res["sentence_rect"]
        else:
            cl = cr = pt[0]; st = sbm = pt[1]
        if wr - w >= cr + gap:
            px, py, ph, how = wr - w, wt, wb - wt, "right edge"
        elif wl + w <= cl - gap:
            px, py, ph, how = wl, wt, wb - wt, "left edge"
        else:
            ph = int(380 * s)
            px = int(min(max(wl, pt[0] - w // 2), wr - w))
            below, above = wb - (sbm + gap), (st - gap) - wt
            if below >= ph or below >= above:
                py, ph, how = int(sbm + gap), int(min(ph, below)), "card below the sentence"
            else:
                ph = int(min(ph, above)); py, how = int(st - gap - ph), "card above the sentence"
        if state.get("panel_user_rect"):  # the user dragged a panel before: open where they left it
            ul, ut, ur, ub = state["panel_user_rect"]
            w, ph = ur - ul, ub - ut
            px, py = min(max(wl, ul), wr - w), min(max(wt, ut), max(wt, wb - ph))
            ph = min(ph, wb - wt)
            how = "where the user left it"
        state["panel_rect"] = (px, py, px + w, py + ph)
        log({"event": "panel placed", "n": entry["n"], "how": how, "rect": state["panel_rect"],
             "column": res["column"] if res else None, "sentence_rect": res["sentence_rect"] if res else None})
        T = self.text
        T.configure(state="normal")
        T.delete("1.0", "end")
        T.insert("end", f"{entry['reader']}  ·  ", "small")
        T.insert("end", f"{entry['title']}\n", "small")
        T.insert("end", f"title from: {entry['title_source']}\n", "small")
        T.insert("end", "WORD\n", "label")
        T.insert("end", (entry["word"] or "—") + "\n", "word")
        T.insert("end", "SENTENCE (OCR)\n", "label")
        if res:
            toks = res["sentence_tokens"]
            for i, tok in enumerate(toks):
                T.insert("end", tok, "hl" if i == res["target_in_sentence"] else ())
                T.insert("end", " ")
            T.insert("end", "\n")
        else:
            T.insert("end", "—\n")
        for f in entry["flags"]:
            T.insert("end", f"⚠ {f}\n", "warn")
        T.insert("end", "UI AUTOMATION\n", "label")
        T.insert("end", ("asking…" if SETTINGS["uia"] else "off (tray menu)") + "\n", ("small", "uia"))
        ms = entry["ms"]
        T.insert("end", "TIMING\n", "label")
        T.insert("end", f"capture {ms['capture']} ms · OCR {ms['ocr']} ms (×{entry['ocr_scale']}) · "
                        f"panel after {ms['to_panel']} ms\n", "small")
        T.insert("end", f"\n#{entry['n']} · {entry['trigger']} · Dictionary Mode "
                        f"{'ON' if SETTINGS['dictionary_mode'] else 'off'}\n", "small")
        T.configure(state="disabled")
        place(self.panel_hwnd, px, py, w, ph, self.root)
        state["panel_open"] = True
        # overlay over the reader window
        wl2, wt2, wr2, wb2 = wrect
        self.canvas.delete("all")
        if res:
            for (l, t, r, b) in res["sentence_boxes"]:
                self.canvas.create_rectangle(l - wl2, b - wt2 + 1, r - wl2, b - wt2 + 4, fill="#f08c00", width=0)
            for (l, t, r, b) in res["word_boxes"]:
                self.canvas.create_rectangle(l - wl2 - 2, t - wt2 - 2, r - wl2 + 2, b - wt2 + 2, fill="#ffd43b", width=0)
            place(self.ov_hwnd, wl2, wt2, wr2 - wl2, wb2 - wt2, self.ov)
            state["overlay_open"] = True
        # keep the panel above the overlay
        place(self.panel_hwnd, px, py, w, ph)

    def show_uia(self, n, u):
        if n != self.current_n or not state["panel_open"]:
            return
        T = self.text
        T.configure(state="normal")
        rng = T.tag_ranges("uia")
        if rng:
            T.delete(rng[0], rng[1])
            if u.get("word") or u.get("paragraph"):
                txt = f"word: {u.get('word') or '—'}\nparagraph: {(u.get('paragraph') or '—')[:280]}\n"
            else:
                txt = "nothing"
            txt += f"({u.get('note') or 'ok'}; {u['ms']} ms)\n"
            T.insert(rng[0], txt, ("small", "uia"))
        T.configure(state="disabled")

    def close(self, why):
        if state["panel_open"] or state["overlay_open"]:
            log({"event": "close", "why": why, "n": self.current_n, "time": time.strftime("%H:%M:%S")})
        user32.ShowWindow(self.panel_hwnd, SW_HIDE)
        user32.ShowWindow(self.ov_hwnd, SW_HIDE)
        state["panel_open"] = state["overlay_open"] = False

    def clear_overlay(self, why):
        if state["overlay_open"]:
            user32.ShowWindow(self.ov_hwnd, SW_HIDE)
            state["overlay_open"] = False
            log({"event": "highlight cleared", "why": why, "n": self.current_n, "time": time.strftime("%H:%M:%S")})

    def pump(self):
        try:
            while True:
                msg = ui_q.get_nowait()
                kind = msg[0]
                if kind == "show":
                    self.show(*msg[1:])
                elif kind == "uia":
                    self.show_uia(*msg[1:])
                elif kind == "close":
                    self.close(msg[1])
                elif kind == "clear_overlay":
                    self.clear_overlay(msg[1])
                elif kind == "toggle_dict":
                    set_dict_mode(not SETTINGS["dictionary_mode"], "Ctrl twice")
                elif kind == "error":
                    pass
                elif kind == "quit":
                    self.root.destroy(); return
        except queue.Empty:
            pass
        self.root.after(30, self.pump)

    def dwell_check(self):
        if SETTINGS["dictionary_mode"]:
            x, y, t = state["last_move"]
            fired = state["dwell_fired_at"]
            if t and time.time() - t >= DWELL_S and fired != (x, y) and not in_panel(x, y) \
                    and not (user32.GetAsyncKeyState(0x01) & 0x8000):
                state["dwell_fired_at"] = (x, y)
                request_lookup(x, y, "Dictionary Mode (rest)")
        self.root.after(100, self.dwell_check)


# ---------------------------------------------------------------- tray
tray = {"icon": None}


def set_dict_mode(on, how):
    SETTINGS["dictionary_mode"] = on
    state["dwell_fired_at"] = state["last_move"][:2]
    log({"event": "Dictionary Mode " + ("on" if on else "off"), "how": how, "time": time.strftime("%H:%M:%S")})
    if tray["icon"]:
        tray["icon"].icon = make_icon(on)
        tray["icon"].update_menu()


def make_icon(on=False):
    im = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((4, 4, 60, 60), 12, fill=(230, 119, 0) if on else (40, 40, 48))
    d.text((19, 8), "D", fill="white", font_size=42)
    return im


def start_tray():
    def toggle(key):
        def f(icon, item):
            if key == "dictionary_mode":
                set_dict_mode(not SETTINGS[key], "tray menu")
            else:
                SETTINGS[key] = not SETTINGS[key]
                log({"event": f"{key} {'on' if SETTINGS[key] else 'off'}", "time": time.strftime("%H:%M:%S")})
        return f

    menu = pystray.Menu(
        pystray.MenuItem("Ctrl+click a word in Acrobat, Foxit, Thorium or Kindle", lambda i, it: None, enabled=False),
        pystray.Menu.SEPARATOR,
        pystray.MenuItem("Dictionary Mode (or press Ctrl twice)", toggle("dictionary_mode"),
                         checked=lambda i: SETTINGS["dictionary_mode"]),
        pystray.MenuItem("Double-click starts a lookup", toggle("double_click"),
                         checked=lambda i: SETTINGS["double_click"]),
        pystray.MenuItem("Also ask UI Automation", toggle("uia"), checked=lambda i: SETTINGS["uia"]),
        pystray.Menu.SEPARATOR,
        pystray.MenuItem("Open the results folder", lambda i, it: os.startfile(RUNS)),
        pystray.MenuItem("Quit", lambda i, it: (i.stop(), ui_q.put(("quit",)))),
    )
    icon = pystray.Icon("capture-test", make_icon(), "Realtime Dictionary: capture test", menu)
    tray["icon"] = icon
    icon.run_detached()


# ---------------------------------------------------------------- 127.0.0.1 status (firewall check)
class Status(http.server.BaseHTTPRequestHandler):
    def do_GET(self):  # noqa: N802
        body = json.dumps(state["last"] or {}, ensure_ascii=False, indent=1).encode()
        self.send_response(200)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *a):
        pass


def start_status():
    srv = http.server.ThreadingHTTPServer(("127.0.0.1", 47321), Status)
    threading.Thread(target=srv.serve_forever, daemon=True).start()


if __name__ == "__main__":
    if "--double-click" in sys.argv:  # same as ticking it in the tray menu
        SETTINGS["double_click"] = True
    log({"event": "start", "time": time.strftime("%Y-%m-%d %H:%M:%S"), "settings": dict(SETTINGS), "dwell_s": DWELL_S})
    app = App()
    threading.Thread(target=worker, daemon=True).start()
    threading.Thread(target=hook_thread, daemon=True).start()
    start_status()
    start_tray()
    app.root.mainloop()
    if tray["icon"]:
        tray["icon"].stop()
    log({"event": "quit", "time": time.strftime("%H:%M:%S")})
