import sys, json, pathlib
from playwright.sync_api import sync_playwright
from camoufox.sync_api import Camoufox

ARCHIVE = pathlib.Path(sys.argv[1])          # папка снимка (index.json + bodies/)
DROP = {"content-encoding", "content-length", "transfer-encoding"}

entries = json.loads((ARCHIVE / "index.json").read_text(encoding="utf-8"))

# для каждого (метод, URL) берём последнюю запись по seq
index = {}
for e in sorted(entries, key=lambda x: x["seq"]):
    index[(e["method"], e["url"])] = e

main_url = next(e["url"] for e in entries if e["type"] == "document")
missed = []

def handler(route, request):
    rec = index.get((request.method, request.url))
    if rec is None:
        missed.append(request.url)
        return route.fulfill(status=404, body="not in archive")

    headers = {k: v for k, v in rec["headers"].items() if k.lower() not in DROP}
    body = b""
    if rec["body_file"]:
        body = (ARCHIVE / "bodies" / rec["body_file"]).read_bytes()
    elif rec["status"] == 304:
        # тела нет, браузер взял его из кэша при захвате: ответить нечем
        missed.append(request.url + "  (304 без тела)")
        return route.fulfill(status=404, body="no body")

    route.fulfill(status=rec["status"], headers=headers, body=body)


with Camoufox(headless=True, os="linux", locale="de-DE", humanize=False) as browser:
    context = browser.new_context(service_workers="block")
    context.route("**/*", handler)
    page = context.new_page()
    page.on("console", lambda m: m.type == "error" and print("console:", m.text[:200]))
    page.on("pageerror", lambda e: print("pageerror:", str(e)[:200]))
    reqs = []
    page.on("request", lambda r: reqs.append(r.resource_type))
    page.goto(main_url, wait_until="domcontentloaded")
    page.wait_for_timeout(3000)
    page.evaluate("window.scrollTo(0, document.body.scrollHeight)")
    page.wait_for_timeout(3000)
    page.evaluate("window.scrollTo(0, 0)")
    page.wait_for_timeout(1000)
    page.screenshot(path=str(ARCHIVE / "replay.png"), full_page=True)
    print("image-запросов:", reqs.count("image"))
    browser.close()

print(f"промахов: {len(missed)}")
for u in missed[:30]:
    print("  ", u)