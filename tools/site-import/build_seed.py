#!/usr/bin/env python3
"""
Builds the static seed data for the v2 site from the live v1 site
(https://visitkailashtreks.com/).

Output (relative to the repository root):
  src/Web/SeedData/visitkailashtreks.json   - all content (packages, destinations, Kailash
                                              booking packages, reviews, team, blogs, ...)
  src/Web/wwwroot/uploads/seed/**           - every image referenced by the JSON

The JSON is read at start-up by SiteContentSeeder when "SeedData:Enabled" is true in
appsettings. Re-run this script whenever the live site changes, review the diff and commit.

Usage:
  pip install beautifulsoup4 lxml
  python3 tools/site-import/build_seed.py [--cache DIR] [--no-images]

Data that is not on the website as structured content (the Kailash 2027 fixed departure
dates and the six 2027 Yatra packages, which are only published as PDF brochures) is kept
in MANUAL_* constants below - update them when a new brochure is published.
"""
from __future__ import annotations

import argparse
import hashlib
import html
import json
import os
import re
import sys
import time
import urllib.parse
import urllib.request
from datetime import datetime, timezone

from bs4 import BeautifulSoup, NavigableString

SITE = "https://visitkailashtreks.com"
UA = "Mozilla/5.0 (compatible; vkt-seed-builder/1.0)"
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_JSON = os.path.join(ROOT, "src", "Web", "SeedData", "visitkailashtreks.json")
WWWROOT = os.path.join(ROOT, "src", "Web", "wwwroot")
IMG_DIR_REL = "uploads/seed"

# ---------------------------------------------------------------------------------------------
# Manual data (published only as PDF brochures on the live site)
# ---------------------------------------------------------------------------------------------

# Source: wp-content/uploads/2026/09/visit-kailash-treks-fixed-departure-dates-2027-.pdf
# (the PDF prints "19 Aug 2027" as the final date of the Sep I batches - it is 19 Sep 2027).
MANUAL_KAILASH_DEPARTURES_2027 = {
    "nyalam": [
        ("May Batch (Full Moon)", "2027-05-09", "2027-05-23", 15),
        ("June I Batch", "2027-05-31", "2027-06-15", 16),
        ("June II Batch (Full Moon)", "2027-06-06", "2027-06-21", 16),
        ("June III Batch", "2027-06-14", "2027-06-29", 16),
        ("July I Batch", "2027-07-05", "2027-07-20", 16),
        ("July II Batch (Full Moon)", "2027-07-11", "2027-07-26", 16),
        ("Aug I Batch", "2027-08-02", "2027-08-17", 16),
        ("Aug II Batch (Full Moon)", "2027-08-10", "2027-08-25", 16),
        ("Sep I Batch (Full Moon)", "2027-09-05", "2027-09-19", 15),
        ("Sep II Batch", "2027-09-13", "2027-09-28", 16),
        ("Sep III Batch", "2027-09-20", "2027-10-05", 16),
        ("Oct Batch", "2027-09-27", "2027-10-12", 16),
    ],
    "lhasa": [
        ("May Batch (Full Moon)", "2027-05-09", "2027-05-23", 15),
        ("June I Batch", "2027-05-30", "2027-06-15", 17),
        ("June II Batch (Full Moon)", "2027-06-06", "2027-06-21", 16),
        ("June III Batch", "2027-06-13", "2027-06-29", 17),
        ("July I Batch", "2027-07-04", "2027-07-20", 17),
        ("July II Batch (Full Moon)", "2027-07-11", "2027-07-26", 16),
        ("Aug I Batch", "2027-08-01", "2027-08-17", 17),
        ("Aug II Batch (Full Moon)", "2027-08-09", "2027-08-25", 17),
        ("Sep I Batch (Full Moon)", "2027-09-05", "2027-09-19", 15),
        ("Sep II Batch", "2027-09-12", "2027-09-28", 17),
        ("Sep III Batch", "2027-09-19", "2027-10-05", 17),
        ("Oct Batch", "2027-09-26", "2027-10-12", 17),
    ],
}
# Which package slugs get which departure list.
KAILASH_DEPARTURE_ROUTE = {
    "kailash-manasarovar-yatra-via-nylam": "nyalam",
    "lhasa-kailash-manasarovar": "lhasa",
    "kailash-manasarovar-muktinath": "lhasa",
    "kailash-manasarovar-yatra-with-muktinath-via-lhasa": "lhasa",
    "kailash-manasarovar-yatra-with-barahakshetra-janakpur-valmiki-ashram-lumbini-and-muktinath-via-lhasa": "lhasa",
}

# Source: wp-content/uploads/2026/11/Kailash-Manasarovar-Yatra-Package-2027.pdf
# Every package says "YATRA COST: TO BE PROVIDED", so price is 0 (= price on request).
# Batches run May-October; Full Moon batches in May, June, July, August and September.
_KMY_MONTHS = [5, 6, 7, 8, 9, 10]
_KMY_FULL_MOON = [5, 6, 7, 8, 9]
MANUAL_KAILASH_YATRA_PACKAGES = [
    "Kailash Manasarovar Yatra via Nyalam - 15 Nights / 16 Days Overland Journey",
    "Kailash Manasarovar Yatra via Lhasa - 16 Nights / 17 Days (Fly in Lhasa & Drive out via Nyalam)",
    "Kailash Manasarovar Yatra via Lhasa - 15 Nights / 16 Days (Fly in Lhasa & Drive out via Nyalam)",
    "Kailash Manasarovar Yatra via Lhasa - 16 Nights / 17 Days (Fly in Lhasa & Fly out from Lhasa)",
    "Kailash Manasarovar Yatra via Lhasa - 14 Nights / 15 Days (Fly in Lhasa & Fly out from Lhasa)",
    "Kailash Manasarovar Yatra via Lhasa - 9 Nights / 10 Days (Fly in & out of Lhasa, L Category Visa Holders only)",
]

# Prices that the live site shows (variation dropdowns / date tables). Everything else is
# "price on request" because the site does not publish a price.
KNOWN_PRICES_USD = {
    "everest-basecamp-trek": 1999,
    "everest-three-high-passes-trek": 2299,
    "koshi-birdwatching-tour": 1199,
    "phulchowki-birdwatching": 150,
    "kailash-manasarovar-yatra-with-barahakshetra-janakpur-valmiki-ashram-lumbini-and-muktinath-via-lhasa": 6549,
}

# Trekking types (v2 "tour types") and how WooCommerce categories map onto them.
TREKKING_TYPES = [
    # key, title, country, hasRegions, source category for description/image
    ("trekking", "Trekking & Adventure", "Nepal", True, "trekking-adventure"),
    ("nepal-pilgrimage", "Pilgrimage Tours", "Nepal", False, "pilgrimage-tours"),
    ("wildlife", "Wildlife Safari Tours", "Nepal", False, "wildlife-safari-tours"),
    ("birdwatching", "Birdwatching Holidays", "Nepal", False, "birdwatching-holidays"),
    ("nature-culture", "Nature & Culture Tours", "Nepal", False, "nature-culture-tour"),
    ("hiking", "Hiking Trips Near Kathmandu", "Nepal", False, "hiking-trip-near-kathmandu"),
    ("day-tours", "Day Tours", "Nepal", False, "maharishi-day-tours"),
    ("kailash", "Kailash Manasarovar Yatra", "Tibet", True, "kailash"),
    ("tibet", "Tibet Tours", "Tibet", False, "tibet"),
    ("india", "India Pilgrimage Tours", "India", False, "india"),
]

REGION_RULES = [
    (r"^(everest|sherpa-culture)", "Everest Region"),
    (r"^(annapurna|tilicho|nar-phu|mardi|ghorepani)", "Annapurna Region"),
    (r"^langtang", "Langtang Region"),
    (r"^kanchenjunga", "Eastern Himalaya"),
    (r"^(upper-dolpo|lower-dolpo|damodar|manaslu|limi-valley)", "Restricted Area Trekking"),
    (r"via-nylam", "Via Nyalam"),
    (r"(via-lhasa|^lhasa-kailash|kailash-manasarovar-muktinath$)", "Via Lhasa"),
    (r"(kerung)", "Via Kerung"),
    (r"helicopter", "By Helicopter"),
]

DESTINATIONS = [
    # name, category slug (description), image from /destinations/ page
    ("Nepal", "nepal", "2023/01/Nepal-Image.webp"),
    ("Kailash", "kailash", "2023/11/kailash-manasarovar-yatra-2024-2.webp"),
    ("India", "india", "2024/12/India-Image.webp"),
    ("Tibet", "tibet", "2024/12/potala-palace-lhasa-tibet.webp"),
    ("Bhutan", None, "2024/12/Bhutan-Image.webp"),
]
DESTINATION_SHORT = {  # homepage "Destinations" teaser texts
    "Kailash": "Mount Kailash is the ultimate sacred site for Hindu, Buddhist, Jain and Bon adherents.",
    "Nepal": "Nepal is the land of mighty Himalayas, World Heritage Sites, ever smiling people and ancient temples",
    "India": "Explore the vibrant colors, flavors, and sounds of India. From the stunning Taj Mahal to the bustling streets of Delhi, there's so much to see and experience.",
}

FEATURED = {
    "everest-basecamp-trek", "annapurna-basecamp-trek", "annapurna-circuit-trek",
    "kailash-manasarovar-yatra-via-nylam", "lhasa-kailash-manasarovar",
    "kailash-manasarovar-yatra-by-helicopter", "char-dham-of-nepal", "manaslu-round-trek",
}

# ---------------------------------------------------------------------------------------------
# helpers
# ---------------------------------------------------------------------------------------------


def clean(t: str | None) -> str:
    return re.sub(r"\s+", " ", (t or "").replace("\xa0", " ")).strip()


class Fetcher:
    def __init__(self, cache: str | None):
        self.cache = cache
        if cache:
            os.makedirs(cache, exist_ok=True)

    def get(self, url: str, binary: bool = False) -> bytes | str:
        key = hashlib.sha1(url.encode()).hexdigest()
        path = os.path.join(self.cache, key) if self.cache else None
        if path and os.path.exists(path) and os.path.getsize(path) > 0:
            data = open(path, "rb").read()
        else:
            data = b""
            for attempt in range(6):
                try:
                    req = urllib.request.Request(url, headers={"User-Agent": UA})
                    with urllib.request.urlopen(req, timeout=60) as r:
                        data = r.read()
                    if not binary and b"<title>One moment, please...</title>" in data[:3000]:
                        # The host's bot check page: wait and retry instead of parsing it.
                        data = b""
                        raise RuntimeError("bot-check interstitial")
                    break
                except Exception as e:  # noqa: BLE001
                    if attempt == 5:
                        print(f"  ! failed {url}: {e}", file=sys.stderr)
                    time.sleep(3 * (attempt + 1))
            if path and data:
                open(path, "wb").write(data)
        return data if binary else data.decode("utf-8", "replace")

    def json(self, url: str):
        raw = self.get(url)
        try:
            return json.loads(raw or "null")
        except json.JSONDecodeError:
            print(f"  ! not JSON: {url}", file=sys.stderr)
            return None


class Images:
    """Downloads images into wwwroot/uploads/seed and returns the web path."""

    def __init__(self, fetcher: Fetcher, enabled: bool):
        self.f = fetcher
        self.enabled = enabled
        self.map: dict[str, str] = {}

    def local(self, url: str | None, folder: str) -> str | None:
        if not url:
            return None
        url = html.unescape(url.strip())
        if url.startswith("//"):
            url = "https:" + url
        if url in self.map:
            return self.map[url]
        parsed = urllib.parse.urlparse(url)
        if parsed.netloc not in ("visitkailashtreks.com", "www.visitkailashtreks.com"):
            return None  # broken localhost links / third-party avatars are not copied
        name = os.path.basename(parsed.path) or hashlib.sha1(url.encode()).hexdigest()[:12]
        name = re.sub(r"[^A-Za-z0-9._-]", "-", name).lower()
        if "." not in name:
            name += ".jpg"
        rel = f"{IMG_DIR_REL}/{folder}/{name}"
        dest = os.path.join(WWWROOT, *rel.split("/"))
        if self.enabled and not os.path.exists(dest):
            data = self.f.get(url, binary=True)
            if not data:
                return None
            os.makedirs(os.path.dirname(dest), exist_ok=True)
            open(dest, "wb").write(optimize(data, name))
        self.map[url] = rel
        return rel


MAX_IMAGE_WIDTH = 1600


def optimize(data: bytes, name: str) -> bytes:
    """Downscales very large photos so the repository stays small. Needs Pillow; optional."""
    try:
        import io
        from PIL import Image
    except ImportError:
        return data
    try:
        im = Image.open(io.BytesIO(data))
        fmt = im.format
        if fmt not in ("JPEG", "PNG", "WEBP") or (im.width <= MAX_IMAGE_WIDTH and len(data) < 400_000):
            return data
        if im.width > MAX_IMAGE_WIDTH:
            im = im.resize((MAX_IMAGE_WIDTH, round(im.height * MAX_IMAGE_WIDTH / im.width)), Image.LANCZOS)
        out = io.BytesIO()
        if fmt == "JPEG":
            im.convert("RGB").save(out, "JPEG", quality=82, optimize=True, progressive=True)
        elif fmt == "WEBP":
            im.save(out, "WEBP", quality=80)
        else:
            im.save(out, "PNG", optimize=True)
        return out.getvalue() if out.tell() < len(data) else data
    except Exception:  # noqa: BLE001
        return data


# ---------------------------------------------------------------------------------------------
# parsing
# ---------------------------------------------------------------------------------------------


def parse_int(s: str | None) -> int | None:
    if not s:
        return None
    m = re.search(r"\d[\d,]*", s)
    return int(m.group(0).replace(",", "")) if m else None


def parse_duration_days(s: str) -> int:
    s = (s or "").lower()
    m = re.search(r"(\d+)\s*day", s)
    if m:
        return int(m.group(1))
    m = re.search(r"(\d+)\s*night", s)
    if m:
        return int(m.group(1)) + 1
    return 1 if ("day" in s or "full" in s) else 0


def parse_altitude(s: str) -> tuple[int, int | None]:
    s = (s or "").replace(" ", "")
    meters = None
    m = re.search(r"([\d,]+(?:\.\d+)?)m", s, re.I)
    if m:
        meters = int(float(m.group(1).replace(",", "")))
    feet = None
    f = re.search(r"([\d,]+)ft", s, re.I)
    if f:
        feet = int(f.group(1).replace(",", ""))
    if meters is None:
        return 0, feet
    if feet is None or abs(feet - meters * 3.28084) > meters * 0.5:  # fix site typos
        feet = round(meters * 3.28084)
    return meters, feet


def map_difficulty(s: str) -> str | None:
    s = (s or "").lower()
    if "easy" in s:
        return "Easy"
    if "moderate" in s:
        return "Moderate"
    if "strenuous" in s or "challeng" in s or "difficult" in s:
        return "Difficult"
    return None


def pick_type(slug: str, cats: list[str]) -> str:
    c = set(cats)
    if "kailash" in c:
        return "kailash"
    if "tibet" in c or slug.startswith("tibet-"):
        return "tibet"
    if "india" in c:
        return "india"
    if "hiking-trip-near-kathmandu" in c:
        return "hiking"
    if "maharishi-day-tours" in c:
        return "day-tours"
    if "birdwatching-holidays" in c:
        return "birdwatching"
    if c & {"wildlife-safari-tours", "wild-life-safari-tours", "red-panda-watching-tour"}:
        return "wildlife"
    if c & {"trekking-adventure", "trekking-in-himalayas"}:
        return "trekking"
    if "pilgrimage-tours" in c:
        return "nepal-pilgrimage"
    return "nature-culture"


def pick_region(slug: str) -> str | None:
    for pattern, region in REGION_RULES:
        if re.search(pattern, slug):
            return region
    return None


def sanitize_html(fragment: str, images: Images, folder: str) -> str:
    """Keeps the overview markup but drops inline styles/scripts and localises images."""
    soup = BeautifulSoup(fragment or "", "lxml")
    for t in soup(["script", "style", "iframe", "form", "noscript"]):
        t.decompose()
    for t in soup.find_all(True):
        for attr in list(t.attrs):
            if attr in ("style", "class", "id", "width", "height", "srcset", "sizes", "data-id", "loading", "decoding"):
                del t[attr]
        if t.name == "img":
            local = images.local(t.get("src"), folder)
            if local:
                t["src"] = "/" + local
            else:
                t.decompose()
        elif t.name == "a" and t.get("href", "").startswith(SITE + "/activities/"):
            t["href"] = "/packages/" + t["href"].rstrip("/").split("/")[-1]
    # Drop paragraphs that only contain a stray dot/nbsp.
    for p in soup.find_all("p"):
        if not clean(p.get_text()) and not p.find("img"):
            p.decompose()
    body = soup.body
    return "".join(str(x) for x in body.contents).strip() if body else ""


def text_html(text: str) -> str:
    return f"<p>{html.escape(text)}</p>" if text else ""


def parse_product(p: dict, page_html: str, images: Images) -> dict:
    slug = p["slug"]
    s = BeautifulSoup(page_html, "lxml")
    for t in s(["script", "style", "noscript", "svg"]):
        t.decompose()

    hero = None
    sec = s.find("section", style=re.compile("background-image"))
    if sec:
        urls = re.findall(r"url\(([^)]+)\)", sec["style"])
        hero = urls[-1].strip("'\"") if urls else None
    if not hero and p.get("images"):
        hero = p["images"][0]["src"]
    if not hero:
        first = BeautifulSoup(p.get("description") or "", "lxml").find("img", src=re.compile("visitkailashtreks"))
        hero = first.get("src") if first else None

    facts: dict[str, str] = {}
    for lab in s.find_all("div", class_="ct-text-block"):
        t = clean(lab.get_text())
        if t.endswith(":") and t[:-1] in ("Duration", "Altitude", "Difficulty", "Holiday Style", "Starts/Ends"):
            v = lab.find_next_sibling("div")
            if v and t[:-1] not in facts:
                facts[t[:-1]] = clean(v.get_text())

    sections: dict[str, list] = {}
    for h2 in s.find_all("h2", class_="heading-activities"):
        title = clean(h2.get_text())
        if title in sections:
            continue
        nodes = []
        for sib in h2.next_siblings:
            if getattr(sib, "name", None) == "h2" and "heading-activities" in (sib.get("class") or []):
                break
            nodes.append(sib)
        sections[title] = nodes

    def lis(nodes) -> list[str]:
        out = []
        for n in nodes:
            if isinstance(n, NavigableString):
                continue
            for li in n.find_all("li"):
                t = clean(li.get_text(" "))
                if t:
                    out.append(t)
        return out

    def paras(nodes) -> list[str]:
        out = []
        for n in nodes:
            if isinstance(n, NavigableString):
                continue
            for b in n.find_all(["p", "li"]) or [n]:
                t = clean(b.get_text(" "))
                if t:
                    out.append(t)
        return out

    includes, excludes, extensions = [], [], []
    for title, nodes in sections.items():
        tl = title.lower()
        if "not included" in tl:
            excludes = lis(nodes) or paras(nodes)
        elif "included" in tl:
            includes = lis(nodes) or paras(nodes)
        elif "extension" in tl:
            extensions = paras(nodes)

    days = []
    used = set()
    for row in s.find_all("div", class_="oxel_accordion__row"):
        labels = [clean(x.get_text()) for x in row.find_all(class_="oxel_accordion__row__label")]
        if not labels or not re.match(r"^(day\s*)?\d", labels[0].lower()):
            continue
        num = parse_int(labels[0]) or (len(days) + 1)
        while num in used:
            num += 1
        used.add(num)
        title = labels[1] if len(labels) > 1 else ""
        kv, desc = {}, []
        content = row.find_next_sibling("div", class_="oxel_accordion__content")
        if content:
            blocks = content.find_all("div", class_="ct-text-block")
            for b in blocks:
                t = clean(b.get_text())
                if t.endswith(":") and t[:-1] in ("Duration", "Altitude", "Destination"):
                    v = b.find_next_sibling("div")
                    if v and clean(v.get_text()):
                        kv[t[:-1]] = clean(v.get_text())
            for b in blocks:
                t = clean(b.get_text(" "))
                if t and not t.endswith(":") and t not in kv.values():
                    desc.append(t)
        facts_line = " · ".join(f"<strong>{k}:</strong> {html.escape(v)}" for k, v in kv.items())
        description = (f"<p>{facts_line}</p>" if facts_line else "") + text_html(desc[-1] if desc else "")
        days.append({"dayNumber": num, "title": title[:480], "descriptionHtml": description})
    days.sort(key=lambda d: d["dayNumber"])

    desc_html = p.get("description") or ""
    dsoup = BeautifulSoup(desc_html, "lxml")
    highlights = []
    for hd in dsoup.find_all(["h1", "h2", "h3", "h4", "p", "strong"]):
        if "highlight" in clean(hd.get_text()).lower():
            ul = hd.find_next("ul")
            if ul:
                highlights = [clean(li.get_text(" ")) for li in ul.find_all("li") if clean(li.get_text())]
            break
    long_paras = [clean(x.get_text(" ")) for x in dsoup.find_all("p") if len(clean(x.get_text(" "))) > 60]
    short = long_paras[0] if long_paras else clean(p.get("short_description") or "")
    # The v2 detail page shows this as the headline, so keep it to the first sentence.
    first_sentence = re.match(r"(.{40,}?[.!?])(\s|$)", short)
    if first_sentence:
        short = first_sentence.group(1)
    if len(short) > 220:
        short = short[:217].rsplit(" ", 1)[0] + "..."

    folder = f"packages/{slug}"
    hero_local = images.local(hero, folder)
    gallery = []
    for img in p.get("images", []):
        loc = images.local(img["src"], folder)
        if loc and loc != hero_local and loc not in gallery:
            gallery.append(loc)
    overview_html = sanitize_html(desc_html, images, folder)
    for m in re.findall(r'src="/(uploads/seed/[^"]+)"', overview_html):
        if m not in gallery and m != hero_local:
            gallery.append(m)

    cats = [c["slug"] for c in p.get("categories", [])]
    type_key = pick_type(slug, cats)
    country = next(t[2] for t in TREKKING_TYPES if t[0] == type_key)
    if type_key == "india" and "nepal" in cats and slug.startswith("swamy"):
        country = "India"
    meters, feet = parse_altitude(facts.get("Altitude", ""))
    price = KNOWN_PRICES_USD.get(slug)

    departures = []
    route = KAILASH_DEPARTURE_ROUTE.get(slug)
    if route:
        for title, start, end, n in MANUAL_KAILASH_DEPARTURES_2027[route]:
            departures.append({"title": title, "startDate": start, "endDate": end, "days": n})

    if extensions:
        ext = "".join(f"<li>{html.escape(e)}</li>" for e in extensions if not e.lower().startswith("the following"))
        if ext:
            overview_html += f"<h4>Holiday Extensions</h4><ul>{ext}</ul>"

    return {
        "slug": slug,
        "name": html.unescape(p["name"]),
        "trekkingType": next(t[1] for t in TREKKING_TYPES if t[0] == type_key),
        "country": country,
        "region": pick_region(slug),
        "shortDescription": short,
        "overviewHtml": overview_html,
        "durationText": facts.get("Duration", ""),
        "durationDays": parse_duration_days(facts.get("Duration", "")) or len(days) or (1 if type_key in ("day-tours", "hiking") else 0),
        "maxAltitudeMeters": meters,
        "maxAltitudeFeet": feet,
        "difficulty": map_difficulty(facts.get("Difficulty", "")),
        "holidayStyle": facts.get("Holiday Style") or None,
        "startsEnds": facts.get("Starts/Ends") or None,
        "bestSeason": "Summer" if type_key == "kailash" else None,
        "price": price,
        "currencyCode": "USD",
        "priceOnRequest": price is None,
        "featured": slug in FEATURED,
        "heroImage": hero_local,
        "gallery": gallery[:12],
        "highlights": highlights,
        "includes": includes,
        "excludes": excludes,
        "itinerary": days,
        "fixedDepartures": departures,
        "sourceUrl": p["permalink"],
        "categories": cats,
    }


# ---------------------------------------------------------------------------------------------
# main
# ---------------------------------------------------------------------------------------------


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--cache", default=None, help="directory to cache HTTP responses")
    ap.add_argument("--no-images", action="store_true", help="do not download images")
    args = ap.parse_args()

    f = Fetcher(args.cache)
    images = Images(f, not args.no_images)

    print("Fetching products ...")
    products = []
    for page in range(1, 10):
        batch = f.json(f"{SITE}/wp-json/wc/store/v1/products?per_page=100&page={page}") or []
        products += batch
        if len(batch) < 100:
            break
    categories = {c["slug"]: c for c in (f.json(f"{SITE}/wp-json/wc/store/v1/products/categories?per_page=100") or [])}

    def cat_text(slug: str | None) -> str:
        if not slug or slug not in categories:
            return ""
        return clean(BeautifulSoup(html.unescape(categories[slug].get("description") or ""), "lxml").get_text(" "))

    packages = []
    for i, p in enumerate(products):
        print(f"  [{i + 1}/{len(products)}] {p['slug']}")
        page = f.get(p["permalink"])
        pkg = parse_product(p, page, images)
        pkg["ordering"] = i + 1
        packages.append(pkg)
    # Oldest products first: they are the site's flagship trips.
    packages.sort(key=lambda x: (not x["featured"], x["ordering"]))
    for i, pkg in enumerate(packages):
        pkg["ordering"] = i + 1

    print("Trekking types / destinations ...")
    trekking_types = []
    for i, (key, title, country, has_regions, cat) in enumerate(TREKKING_TYPES):
        c = categories.get(cat) or {}
        trekking_types.append({
            "title": title,
            "country": country,
            "hasRegions": has_regions,
            "shortDescription": (cat_text(cat) or title)[:590],
            "description": cat_text(cat) or None,
            "imagePath": images.local((c.get("image") or {}).get("src"), "types"),
            "ordering": i + 1,
        })

    destinations = []
    for i, (name, cat, img) in enumerate(DESTINATIONS):
        desc = cat_text(cat) if cat else (
            "Visit Kailash Treks organizes holidays in Nepal, India, Tibet and Bhutan. "
            "Contact us to plan your Bhutan tour.")
        destinations.append({
            "name": name,
            "shortDescription": DESTINATION_SHORT.get(name, desc)[:590],
            "description": desc,
            "heroImage": images.local(f"{SITE}/wp-content/uploads/{img}", "destinations"),
            "ordering": i + 1,
        })

    print("Reviews ...")
    reviews = []
    seen = set()
    for url in (f"{SITE}/testimonials/", f"{SITE}/"):
        soup = BeautifulSoup(f.get(url), "lxml")
        for it in soup.find_all(class_="ti-review-item"):
            name = clean(it.find(class_="ti-name").get_text()) if it.find(class_="ti-name") else ""
            if not name or name in seen:
                continue
            seen.add(name)
            date = clean(it.find(class_="ti-date").get_text()) if it.find(class_="ti-date") else None
            content = it.find(class_="ti-review-content")
            img = it.find("img")
            stars = len(it.select(".ti-star.f")) or 5
            reviews.append({
                "reviewerName": name,
                "reviewText": clean(content.get_text(" ")) if content else "",
                "rating": min(stars, 5),
                "reviewedOn": date,
                "sourceName": "Google",
                "reviewerImage": images.local(img.get("src"), "reviews") if img else None,
            })

    print("Team ...")
    team_page = BeautifulSoup(f.get(f"{SITE}/our-team/"), "lxml")
    team = []
    for im in team_page.find_all("img", src=re.compile(r"uploads/2023/05")):
        node = im
        for _ in range(5):
            node = node.parent
            parts = [clean(x) for x in node.get_text("|").split("|") if clean(x)]
            if len(parts) >= 3:
                break
        name, role = parts[0], parts[1]
        bio = clean(" ".join(parts[2:]))
        team.append({
            "fullName": re.sub(r"\s+", " ", name),
            "role": role,
            "biography": bio,
            "imagePath": images.local(im["src"], "team"),
            "ordering": len(team) + 1,
        })

    print("Blogs ...")
    blogs = []
    for x in f.json(f"{SITE}/wp-json/wp/v2/posts?per_page=100") or []:
        img = None
        if x.get("featured_media"):
            media = f.json(f"{SITE}/wp-json/wp/v2/media/{x['featured_media']}") or {}
            img = media.get("source_url")
        folder = f"blogs/{x['slug'][:60]}"
        summary = clean(BeautifulSoup(x["excerpt"]["rendered"], "lxml").get_text(" "))
        summary = re.sub(r"\[…\]|\[&hellip;\]", "...", summary)
        blogs.append({
            "title": clean(html.unescape(x["title"]["rendered"])),
            "slug": x["slug"],
            "summary": summary[:1000],
            "contentHtml": sanitize_html(x["content"]["rendered"], images, folder),
            "imagePath": images.local(img, folder),
            "publishedOn": x["date"][:10],
        })

    print("Pages ...")
    pages = {x["slug"]: x for x in (f.json(f"{SITE}/wp-json/wp/v2/pages?per_page=100") or [])}
    why = []
    why_soup = BeautifulSoup(pages.get("why-with-us", {}).get("content", {}).get("rendered", ""), "lxml")
    current = None
    for el in why_soup.find_all(["li", "p", "h2", "h3", "h4"]):
        txt = clean(el.get_text(" "))
        strong = el.find("strong") or el.find("b")
        head = clean(strong.get_text(" ")) if strong else ""
        if head.rstrip(" :").strip() and txt.startswith(head):
            current = {"title": head.rstrip(" :").strip(), "description": clean(txt[len(head):]).lstrip(": ").strip()}
            why.append(current)
        elif current and txt and not current["description"]:
            current["description"] = txt
        elif current and txt and txt != "Welcome to the Himalayas!":
            current["description"] = clean(current["description"] + " " + txt)
    why = [w for w in why if w["title"] and w["description"]]

    legal = []
    legal_soup = BeautifulSoup(pages.get("legal-documents", {}).get("content", {}).get("rendered", ""), "lxml")
    titles = [clean(x.get_text()) for x in legal_soup.find_all(["figcaption", "p", "h3", "h4"]) if clean(x.get_text())]
    for i, im in enumerate(legal_soup.find_all("img")):
        legal.append({
            "title": titles[i] if i < len(titles) else f"Document {i + 1}",
            "category": "Legal Documents",
            "imagePath": images.local(im.get("src"), "legal"),
            "ordering": i + 1,
        })
    iso = images.local(f"{SITE}/wp-content/uploads/2024/12/iso-certificate.jpg", "legal")
    if iso:
        legal.append({"title": "ISO Certificate", "category": "Certificates", "imagePath": iso, "ordering": len(legal) + 1})

    home = BeautifulSoup(f.get(f"{SITE}/"), "lxml")

    def home_section(prefix: str) -> str:
        for sec in home.find_all("section"):
            t = clean(sec.get_text(" | "))
            if t.startswith(prefix):
                return t
        return ""

    welcome = home_section("Namaste and welcome")
    quality = home_section("Committed for the finest service")
    who_we_are = {
        "hero": {
            "header": "You Dream, We Plan",
            "title": "Namaste and welcome to Visit Kailash Treks!",
            "description": welcome.split(" | ")[-1] if welcome else "",
            "backgroundImage": images.local(f"{SITE}/wp-content/uploads/2024/02/Home-section-photo.jpg", "home"),
        },
        "items": [{
            "title": "Quality Matters the Most !",
            "subDescription": "Committed for the finest service, putting our all into every step!",
            "description": quality.split(" | ")[2] if quality.count(" | ") >= 2 else "",
            "imagePath": images.local(f"{SITE}/wp-content/uploads/2023/12/Visit-Kailash-Team1-1.jpg", "home"),
        }],
    }

    banners = [
        {
            "title": "Kailash Manasarovar Yatra 2027",
            "subDescription": "Fixed departures via Nyalam and Lhasa, May to October 2027",
            "description": "Mount Kailash is the ultimate sacred site for Hindu, Buddhist, Jain and Bon adherents.",
            "images": [images.local(f"{SITE}/wp-content/uploads/2023/09/holy-mt-kailash-7-1.webp", "banners")],
        },
        {
            "title": "You Dream, We Plan",
            "subDescription": "Trekking, pilgrimage and nature tours in Nepal, Tibet, India and Bhutan",
            "description": "Namaste and welcome to Visit Kailash Treks!",
            "images": [images.local(f"{SITE}/wp-content/uploads/2022/12/Everest-BC-2-1.webp", "banners")],
        },
    ]

    contact = {
        "companyName": "Visit Kailash Treks Pvt. Ltd.",
        "address": "Kathmandu-26, Nepal",
        "landline": "+977 1 5912501",
        "mobiles": [
            {"name": "Tanka", "number": "+977 9851008008"},
            {"name": "Ramesh", "number": "+977 9851210987"},
            {"name": "Rajendra", "number": "+977 9851210733"},
            {"name": "Kiran", "number": "+977 9863588171"},
        ],
        "email": "visitkailashtreks@gmail.com",
        "whatsApp": "9779851008008",
        "social": {
            "facebook": "https://www.facebook.com/profile.php?id=100083020912760",
            "instagram": "https://www.instagram.com/visit__kailash/",
            "twitter": "https://twitter.com/kailashtreks",
            "youtube": "https://www.youtube.com/@visitkailashtreks",
        },
    }

    data = {
        "source": SITE,
        "generatedAtUtc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "contact": contact,
        "trekkingTypes": trekking_types,
        "packages": packages,
        "destinations": destinations,
        "kailashYatraPackages": [
            {"name": n, "availableMonths": _KMY_MONTHS, "fullMoonMonths": _KMY_FULL_MOON, "price": 0, "ordering": i + 1}
            for i, n in enumerate(MANUAL_KAILASH_YATRA_PACKAGES)
        ],
        "reviews": reviews,
        "team": team,
        "blogPosts": blogs,
        "whyWithUs": {
            "hero": {
                "header": "Because we are the best",
                "title": "Why with us?",
                "description": "Visit Kailash Treks is a government-registered, licensed and tax-paying trekking and tour operator, associated with the Trekking Agencies Association of Nepal (TAAN).",
            },
            "items": why,
        },
        "whoWeAre": who_we_are,
        "certificates": legal,
        "banners": banners,
    }
    os.makedirs(os.path.dirname(OUT_JSON), exist_ok=True)
    with open(OUT_JSON, "w", encoding="utf-8") as fh:
        json.dump(data, fh, indent=2, ensure_ascii=False)
        fh.write("\n")
    print(f"Wrote {OUT_JSON}: {len(packages)} packages, {len(reviews)} reviews, {len(team)} team, "
          f"{len(blogs)} blogs, {len(why)} why-with-us, {len(legal)} certificates, {len(images.map)} images")


if __name__ == "__main__":
    main()
