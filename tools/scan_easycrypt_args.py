from pathlib import Path
import re

for name in ["EasyCryptEx.exe", "EasyCrypt.dll"]:
    data = Path(rf"f:\AI\tool\rucha_zip\tools\easycrypt\install\{name}").read_bytes()
    strs = re.findall(rb"[\x20-\x7e]{4,}", data)
    interesting = []
    for s in strs:
        t = s.decode("ascii", "ignore")
        low = t.lower()
        if any(k in low for k in ["encrypt", "decrypt", "password", "argv", "-", "/", "ezc", "outfile", "infile", "mode"]):
            if len(t) < 120:
                interesting.append(t)
    print("====", name)
    for t in interesting[:100]:
        print(t)
