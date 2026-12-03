# Site content import (v1 → v2)

The v2 site ships with the content of the live v1 site (https://visitkailashtreks.com/)
as static data, so a fresh database has real packages, destinations, Kailash booking
packages, reviews, team, blogs and contact details.

| What | Where |
| --- | --- |
| Content (JSON) | `src/Web/SeedData/visitkailashtreks.json` |
| Images | `src/Web/wwwroot/uploads/seed/**` |
| Importer (runs at start-up) | `src/Infrastructure/Seeding/SiteContentSeeder.cs` |
| Contact details (phones, email, WhatsApp, social links) | `SiteInfo` in `src/Web/appsettings.json` |

## Flags

`SeedData` in `appsettings.json`:

```json
"SeedData": {
  "Enabled": true,
  "FilePath": "SeedData/visitkailashtreks.json",
  "TrekkingTypes": true,
  "Packages": true,
  "Destinations": true,
  "KailashYatraPackages": true,
  "Reviews": true,
  "Team": true,
  "BlogPosts": true,
  "WhyWithUs": true,
  "WhoWeAre": true,
  "Certificates": true,
  "Banners": true
}
```

* `Enabled: false` turns the whole import off.
* Each section flag: `true` adds the rows that are missing, `false` skips that section.
* The import is add-only and idempotent: rows are matched by slug / name / title and existing
  rows are never changed, so edits made in the admin are kept across restarts.
* Flags can be overridden per environment, e.g. `SeedData__Enabled=false`.

## Refreshing the data

```bash
pip install beautifulsoup4 lxml pillow
python3 tools/site-import/build_seed.py --cache /tmp/vkt-cache
```

The script reads the WooCommerce Store API, the WordPress REST API and the trip pages, writes
the JSON and downloads the images (large photos are scaled to 1600px wide). Data that the site
only publishes as PDF brochures (the 2027 Kailash fixed departure dates and the six 2027 Yatra
packages) lives in the `MANUAL_*` constants at the top of the script.

Prices: the live site only shows prices for a few trips (`KNOWN_PRICES_USD`); every other
package is imported as "price on request". The 2027 Kailash Yatra brochure says
"Yatra cost: to be provided", so those booking packages have price 0, which the booking page
shows as "On request". Set the prices in the admin once they are published.
