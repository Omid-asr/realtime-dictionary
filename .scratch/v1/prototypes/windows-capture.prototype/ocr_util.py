"""PROTOTYPE, throwaway. Windows.Media.Ocr from Python.

ocr_image(pil_image, scale=1.0, offset=(0, 0)) -> list of lines:
    {"text": str, "words": [{"text": str, "box": (left, top, right, bottom)}]}
Boxes are in the image's pixels divided by `scale`, plus `offset`, so a caller
that captured a screen region and upscaled it gets screen coordinates back.
"""
import asyncio
import io

from winrt.windows.globalization import Language
from winrt.windows.graphics.imaging import BitmapDecoder
from winrt.windows.media.ocr import OcrEngine
from winrt.windows.storage.streams import DataWriter, InMemoryRandomAccessStream

_engine = None


def _get_engine():
    global _engine
    if _engine is None:
        _engine = OcrEngine.try_create_from_language(Language("en-GB")) or \
            OcrEngine.try_create_from_language(Language("en-US"))
    return _engine


async def _recognize(png_bytes):
    stream = InMemoryRandomAccessStream()
    writer = DataWriter(stream)
    writer.write_bytes(png_bytes)
    await writer.store_async()
    await writer.flush_async()
    writer.detach_stream()
    stream.seek(0)
    decoder = await BitmapDecoder.create_async(stream)
    bitmap = await decoder.get_software_bitmap_async()
    return await _get_engine().recognize_async(bitmap)


def ocr_image(img, scale=1.0, offset=(0, 0)):
    buf = io.BytesIO()
    img.convert("RGB").save(buf, format="BMP")
    result = asyncio.run(_recognize(buf.getvalue()))
    ox, oy = offset
    lines = []
    for line in result.lines:
        words = []
        for w in line.words:
            r = w.bounding_rect
            words.append({
                "text": w.text,
                "box": (ox + r.x / scale, oy + r.y / scale,
                        ox + (r.x + r.width) / scale, oy + (r.y + r.height) / scale),
            })
        lines.append({"text": line.text, "words": words})
    return lines
