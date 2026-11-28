"""Download the attributed Travel catalog photos from Wikimedia Commons."""
from html import unescape
from io import BytesIO
from pathlib import Path
import json
import re
from urllib.parse import urlsplit, urlunsplit

import requests
from PIL import Image, ImageOps

SOURCES = {
    "bangkok": ("Bangkok", "Sunset at Wat Arun, Bangkok (2026) - IMG 02.jpg"),
    "bangkok-skyline": ("Bangkok", "Skyscrapers of Bangkok during a sunset from Mahanakhon terrace.jpg"),
    "halong": ("Hạ Long Bay", "Ha Long Bay, Vietnam.jpg"),
    "hoian": ("Hội An", "Hoi An Ancient Town, Vietnam (6944560052).jpg"),
    "ninhbinh": ("Tràng An Scenic Landscape Complex", "Trang An - 04.jpg"),
    "sapa": ("Sa Pa", "Rice terraces in Sapa, Vietnam.jpg"),
    "kyoto": ("Fushimi Inari-taisha", "Fushimi-Inari-Shrine-Senbon-Torii-2016-Luka-Peternel.jpg"),
    "singapore": ("Singapore", "Marina Bay Sands and the skyline of the Central Business District, Singapore, at night - 20120723.jpg"),
    "bali": ("Pura Ulun Danu Bratan", "Ulun Danu Bratan Bali.jpg"),
}
OUTPUT = Path(__file__).resolve().parents[1] / "FE_Travel" / "public" / "travel"
COMMONS = "https://commons.wikimedia.org/w/api.php"
SESSION = requests.Session()
SESSION.headers["User-Agent"] = "KrungTravelMedia/1.0 (OnePortal catalog photo attribution)"

def query(endpoint, **params):
    response = SESSION.get(endpoint, params={"action": "query", "format": "json", "redirects": 1, **params}, timeout=25)
    response.raise_for_status()
    return list(response.json()["query"]["pages"].values())

def plain(text):
    return unescape(re.sub(r"<[^>]+>", "", str(text))).strip()

def candidates(article, preferred):
    if preferred:
        yield preferred
    for page in query("https://en.wikipedia.org/w/api.php", titles=article, prop="pageimages|images", piprop="name", pilicense="free", imlimit=40):
        if page.get("pageimage"):
            yield page["pageimage"]
        for item in page.get("images", []):
            if item["title"].lower().endswith((".jpg", ".jpeg", ".png")):
                yield item["title"][5:]

def select_photo(article, preferred):
    for candidate in candidates(article, preferred):
        pages = query(COMMONS, titles="File:" + candidate, prop="imageinfo", iiprop="url|extmetadata|size")
        for page in pages:
            if not page.get("imageinfo"):
                continue
            info = page["imageinfo"][0]
            metadata = {key: plain(value["value"]) for key, value in info["extmetadata"].items()}
            license_name = metadata.get("LicenseShortName", "")
            license_url = metadata.get("LicenseUrl", "").replace("http://creativecommons.org/", "https://creativecommons.org/", 1)
            author = metadata.get("Artist", "")
            reusable = re.fullmatch(r"CC(?:0| BY(?:-SA)? \d\.\d)", license_name)
            if info["width"] >= 950 and info["width"] / info["height"] >= 1.14 and author and reusable and license_url.startswith("https://creativecommons.org/"):
                return page["title"][5:], info, license_name, license_url, author
    raise RuntimeError("No suitable licensed photograph for " + article)

def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    credits = []
    for slug, (article, preferred) in SOURCES.items():
        title, info, license_name, license_url, author = select_photo(article, preferred)
        target = OUTPUT / (slug + ".webp")
        if not target.exists():
            url = urlsplit(info["url"])
            download = SESSION.get(urlunsplit((url.scheme, url.netloc, url.path, "", "")), timeout=45)
            download.raise_for_status()
            with Image.open(BytesIO(download.content)) as original:
                photo = ImageOps.exif_transpose(original).convert("RGB")
                photo.thumbnail((1640, 1120), Image.Resampling.LANCZOS)
                photo.save(target, "WEBP", quality=82, method=6)
        credits.append(dict(file=slug + ".webp", title=title, author=author, source=info["descriptionurl"],
                            license=license_name, licenseUrl=license_url, changes="Resized and converted to WebP"))
        print(slug, title, license_name, flush=True)
    (OUTPUT / "credits.json").write_text(json.dumps(credits, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

if __name__ == "__main__":
    main()
