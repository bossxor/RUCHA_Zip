import re
import urllib.request

html = urllib.request.urlopen("https://copynull.tistory.com/96", timeout=30).read().decode("utf-8", "ignore")
links = re.findall(r"https?://[^\"'\s>]+\.(?:zip|exe)", html, re.I)
print("LINKS:")
for u in sorted(set(links)):
    print(u)
atts = re.findall(r"/attachment/cfile[^\"'\s>]+|/cfile/[^\"'\s>]+|https?://[^\"'\s>]*tistory[^\"'\s>]+\.(?:zip|exe)", html, re.I)
print("ATTS:")
for u in sorted(set(atts))[:40]:
    print(u)
# raw download buttons often use cfile download
for pat in [r"data-url=\"([^\"]+)\"", r"href=\"([^\"]*download[^\"]*)\"", r"href=\"([^\"]+\.zip)\""]:
    found = re.findall(pat, html, re.I)
    if found:
        print("PAT", pat, "->", found[:10])
