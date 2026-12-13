from pathlib import Path
import re

base = Path(r"f:\AI\tool\rucha_zip\tools\easycrypt\extracted")
for name in ["EasyCryptEx.exe", "EasyCrypt.exe", "maybe_dll.bin"]:
    p = base / name
    if not p.exists():
        continue
    data = p.read_bytes()
    print("====", name, "size", len(data))
    for needle in [b"$EZC", b".ezc", b"EZC\x00", b"ezc"]:
        hits = [hex(m.start()) for m in re.finditer(re.escape(needle), data)]
        print(needle, hits[:10])
    # print context around $EZC
    idx = data.find(b"$EZC")
    if idx >= 0:
        print("context", data[idx : idx + 64])
