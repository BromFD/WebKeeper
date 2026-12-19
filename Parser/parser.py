from playwright.sync_api import TimeoutError as PWTimeout
import sys
import hashlib
import json
import pathlib

class PageParser:

    def __init__(self, URL, OUT):
        self.URL = URL
        self.OUT = pathlib.Path(OUT)
        self.contents = []
        self.SKIP_HEADERS = {"set-cookie", "authorization", "cookie"}

    @staticmethod
    def wait_idle(page):
        try:
            page.wait_for_load_state("networkidle", timeout=15_000)
        except PWTimeout:
            pass

    def response_catcher(self, response):
        try:
            request = response.request
            name = None

            if request.resource_type != "media":
                try:
                    body = response.body()
                except Exception:
                    body = None         
                if body:
                    name = hashlib.sha256(body).hexdigest()
                    path = self.OUT / "bodies" / name
                    if not path.exists():
                        path.write_bytes(body)

            self.contents.append({
                "seq": len(self.contents),
                "url": response.url,
                "status": response.status,
                "method": request.method,
                "type": request.resource_type,
                "content_type": response.headers.get("content-type"),
                "headers": {k: v for k, v in response.headers.items()
                            if k.lower() not in self.SKIP_HEADERS},
                "body_file": name,
            })
        except Exception as e:
            print(f"response error: {e}", file=sys.stderr)

    def download_page(self, context):
        self.contents = []
        (self.OUT / "bodies").mkdir(parents=True, exist_ok=True)

        page = context.new_page()
        try:
            page.on("response", self.response_catcher)
            page.goto(self.URL, wait_until="domcontentloaded")
            page.wait_for_function(
                "!/Just a moment|Un momento|Einen Moment|Nur einen Moment/.test(document.title)",
                timeout=45_000)
            self.wait_idle(page)
            page.evaluate("window.scrollTo(0, document.body.scrollHeight)")
            page.wait_for_timeout(2000)
            self.wait_idle(page)

            (self.OUT / "rendered.html").write_text(page.content(), encoding="utf-8")
            (self.OUT / "index.json").write_text(
                json.dumps(self.contents, ensure_ascii=False, indent=2), encoding="utf-8")
        finally:
            page.close()

        return self.contents