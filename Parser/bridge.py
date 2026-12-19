import os
import sys
import json
import tempfile, shutil

# Делаем это ДО импорта Camoufox
_real_out = os.fdopen(os.dup(1), "w", buffering=1, encoding="utf-8")
os.dup2(2, 1)             # всё, что пишут в fd 1, уходит в stderr
sys.stdout = sys.stderr   # обычный print тоже

def send(obj):
    _real_out.write(json.dumps(obj, ensure_ascii=False) + "\n")
    _real_out.flush()

import pathlib
from parser import PageParser
from camoufox.sync_api import Camoufox


class Bridge:

    @staticmethod
    def transfer():
        PROFILE = tempfile.mkdtemp(prefix="wk-profile-")
        try:
            with Camoufox(headless="virtual", geoip=True, persistent_context=True,
                user_data_dir=str(PROFILE), os="linux", locale="de-DE",
                canvas_noise=False, humanize=True,
                firefox_user_prefs={"browser.cache.disk.enable": False,
                                    "browser.cache.memory.enable": False}) as context:
                for line in sys.stdin:
                    request = json.loads(line)
                    response = {"url": request["url"], "path": request["path"], "status": True}
                    try:
                        PageParser(request["url"], request["path"]).download_page(context)
                    except Exception as error:
                        print(repr(error), file=sys.stderr)
                        response["status"] = False
                    send(response)
        finally:
            shutil.rmtree(PROFILE, ignore_errors=True)

if __name__ == "__main__":
    Bridge.transfer()