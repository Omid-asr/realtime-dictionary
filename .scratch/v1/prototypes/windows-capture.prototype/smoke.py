"""PROTOTYPE, throwaway. Smoke test of the panel + overlay, without the mouse.

Starts the app's windows and worker (no hooks, no tray), looks up the word
`word` in the window of `exe` as if it were Ctrl+clicked, then reports whether
the foreground window changed and saves pictures of the panel and overlay.

    .venv\\Scripts\\python.exe smoke.py Kindle.exe Engineering
"""
import sys
import threading
import time

import win32gui
from PIL import Image

import capture_test as ct
import ocr_util
from probe import capture_printwindow, find_window

exe, word = sys.argv[1], sys.argv[2].lower()
h = find_window(exe)
l, t, r, b = win32gui.GetWindowRect(h)
ok, img = capture_printwindow(h)
pt = None
for ln in ocr_util.ocr_image(img.resize((img.width * 2, img.height * 2), Image.LANCZOS), scale=2, offset=(l, t)):
    for w in ln["words"]:
        if ct.clean(w["text"]).lower() == word:
            pt = (int((w["box"][0] + w["box"][2]) / 2), int((w["box"][1] + w["box"][3]) / 2))
            break
    if pt:
        break
print("target point:", pt)

app = ct.App()
threading.Thread(target=ct.worker, daemon=True).start()
fg_before = win32gui.GetForegroundWindow()
report = {}


def go():
    ct.job_q.put({"x": pt[0], "y": pt[1], "hwnd": h, "trigger": "smoke test", "reader": ct.reader_of(h)})
    app.root.after(4000, check)


def check():
    fg = win32gui.GetForegroundWindow()
    report["foreground unchanged"] = fg == fg_before
    report["foreground now"] = win32gui.GetWindowText(fg)[:60]
    report["panel visible"] = bool(win32gui.IsWindowVisible(app.panel_hwnd))
    report["panel rect"] = win32gui.GetWindowRect(app.panel_hwnd)
    report["overlay visible"] = bool(win32gui.IsWindowVisible(app.ov_hwnd))
    report["overlay rect"] = win32gui.GetWindowRect(app.ov_hwnd)
    report["panel exstyle"] = hex(ct.user32.GetWindowLongPtrW(app.panel_hwnd, -20))
    report["overlay exstyle"] = hex(ct.user32.GetWindowLongPtrW(app.ov_hwnd, -20))
    _, pimg = capture_printwindow(app.panel_hwnd)
    pimg.save("runs/smoke-panel.png")
    app.close("smoke test end")
    app.root.after(300, app.root.destroy)


app.root.after(500, go)
app.root.mainloop()
for k, v in report.items():
    print(f"{k}: {v}")
print("last lookup:", {k: ct.state["last"].get(k) for k in ("word", "sentence", "title", "title_source", "ms", "flags", "uia")} if ct.state["last"] else None)
