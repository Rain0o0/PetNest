# PetNest echo loopback: isolated stdout pipe with a silent RIFF response.
import base64
import json
import os
from pathlib import Path
import sys
import time

out = Path(sys.argv[1]) / "received.txt"
for line in sys.stdin:
    value = json.loads(line)["text"]
    if not value:
        time.sleep(17)
    else:
        with out.open("a", encoding="utf-8") as file:
            file.write(value + "\n")
    wav = base64.b64encode(b"RIFF" + bytes(128)).decode("ascii")
    print(json.dumps(dict(ok=True, pid=os.getpid(), wav=wav)), flush=True)
