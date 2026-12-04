"""PROTOTYPE (throwaway): a tiny local web server for rating the answers.

    python rate.py        then open http://localhost:8765

Answers are shown blind: each gets an opaque key, so the page never learns which setup wrote it.
Every rating is saved straight away to ratings.json.
"""
import hashlib
import json
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

HERE = Path(__file__).resolve().parent
RATINGS = HERE / "ratings.json"
PORT = 8765


def blind_key(setup, sid, lang):
    return hashlib.sha1(f"{setup}|{sid}|{lang}|meaning-quality-test".encode()).hexdigest()[:10]


def latest_results():
    """The newest record for each (setup, sentence, language)."""
    latest = {}
    path = HERE / "results.jsonl"
    if path.exists():
        for line in path.read_text(encoding="utf-8").splitlines():
            r = json.loads(line)
            latest[(r["setup"], r["id"], r["lang"])] = r
    return latest


def load_ratings():
    return json.loads(RATINGS.read_text(encoding="utf-8")) if RATINGS.exists() else {}


def page_data():
    sentences = json.loads((HERE / "sentences.json").read_text(encoding="utf-8"))
    answers = []
    for (setup, sid, lang), r in latest_results().items():
        if setup not in ("A", "B", "C"):
            continue  # later rounds are rated separately
        ok = "error" not in r and r.get("stop_reason") == "end_turn"
        answers.append({"key": blind_key(setup, sid, lang), "id": sid, "lang": lang,
                        "text": r.get("text", "") if ok else "",
                        "problem": None if ok else (r.get("error") or f"stopped: {r.get('stop_reason')}")})
    answers.sort(key=lambda a: a["key"])  # the opaque key gives a fixed, setup-blind order
    return {"sentences": sentences, "answers": answers, "ratings": load_ratings()}


class Handler(BaseHTTPRequestHandler):
    def _send(self, body, ctype):
        data = body.encode("utf-8")
        self.send_response(200)
        self.send_header("Content-Type", ctype)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        if self.path == "/data":
            self._send(json.dumps(page_data(), ensure_ascii=False), "application/json; charset=utf-8")
        else:
            self._send((HERE / "rate.html").read_text(encoding="utf-8"), "text/html; charset=utf-8")

    def do_POST(self):
        if self.path != "/save":
            self.send_error(404)
            return
        update = json.loads(self.rfile.read(int(self.headers["Content-Length"])).decode("utf-8"))
        ratings = load_ratings()
        for key, value in update.items():
            ratings[key] = {**ratings.get(key, {}), **value}
        tmp = RATINGS.with_suffix(".tmp")
        tmp.write_text(json.dumps(ratings, ensure_ascii=False, indent=1), encoding="utf-8")
        tmp.replace(RATINGS)
        self._send('{"saved": true}', "application/json")

    def log_message(self, *args):
        pass


if __name__ == "__main__":
    print(f"Rating page: http://localhost:{PORT}", flush=True)
    ThreadingHTTPServer(("127.0.0.1", PORT), Handler).serve_forever()
