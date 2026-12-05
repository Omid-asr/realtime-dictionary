"""PROTOTYPE, throwaway. Checks word + sentence capture without the mouse.

Captures a reader window, OCRs a band around a few chosen words, and prints
what capture_test would show if those words were Ctrl+clicked.

    .venv\\Scripts\\python.exe selftest.py Acrobat.exe word1 word2 ...
"""
import sys
import time

import win32gui
from PIL import Image

import capture_test as ct
import ocr_util
from probe import capture_printwindow, find_window

exe, targets = sys.argv[1], [w.lower() for w in sys.argv[2:]]
h = find_window(exe)
l, t, r, b = win32gui.GetWindowRect(h)
ok, img = capture_printwindow(h)
# Full-window OCR (×2) just to locate the chosen words.
full = ocr_util.ocr_image(img.resize((img.width * 2, img.height * 2), Image.LANCZOS), scale=2, offset=(l, t))
import statistics
th = statistics.median(w["box"][3] - w["box"][1] for ln in full for w in ln["words"])
SC = 1 if th >= 20 else 2 if th >= 15 else 3  # same rule as do_lookup
print(f"median text height {th:.1f} px -> OCR x{SC}")
seen = set()
for ln in full:
    for w in ln["words"]:
        key = ct.clean(w["text"]).lower()
        if key in targets and key not in seen:
            seen.add(key)
            x = int((w["box"][0] + w["box"][2]) / 2); y = int((w["box"][1] + w["box"][3]) / 2)
            # same steps as do_lookup
            t0 = time.perf_counter()
            cy = y - t
            crop_box = (0, max(0, cy - 320), img.width, min(img.height, cy + 320))
            crop = img.crop(crop_box)
            crop = crop.resize((crop.width * SC, crop.height * SC), Image.LANCZOS)
            lines = ocr_util.ocr_image(crop, scale=SC, offset=(l + crop_box[0], t + crop_box[1]))
            res = ct.word_and_sentence(lines, x, y, (l, t + crop_box[1], r, t + crop_box[3]))
            ms = (time.perf_counter() - t0) * 1000
            print(f"--- target {key!r} at ({x},{y})  [{ms:.0f} ms]")
            if res:
                print(f"  word: {res['word']!r}   flags: {res['flags']}")
                print(f"  sentence: {res['sentence']}")
            else:
                print("  nothing found")
missing = set(targets) - seen
if missing:
    print("not on screen:", missing)
