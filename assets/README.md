# Brand & Icon Assets

All icons in `Shmuelie.Zio` use **SVG as the master source format** and follow a unified visual language consistent with newer `Shmuelie.*` packages:

- **Base motif**: An emerald-to-teal rounded-square plate (`128×128` viewBox, transparent background) with three stacked virtual filesystem layers, designed for legibility on both light and dark surfaces and down to `16×16` / `32×32`.
- **Distinct package badges**: Each NuGet package carries a complementary bottom-right circular badge with a simple geometric glyph (no text) so packages are immediately recognizable both as part of the `Shmuelie.Zio` family and as individual packages in NuGet Gallery search results.

## Directory Layout

| Path | Purpose |
| --- | --- |
| `assets/logo.svg` | Documentation website navbar logo (`_appLogoPath` in DocFX `modern` template). |
| `assets/logo.png` | `128×128` rasterized website logo fallback. |
| `assets/favicon.svg` | Simplified high-contrast favicon optimized for `16×16` clarity. |
| `assets/favicon.ico` | Multi-size ICO container (`16×16`, `32×32`, `48×48`) for browsers (`_appFaviconPath`). |
| `assets/apple-touch-icon.png` | Generated `180×180` PNG served at `images/apple-touch-icon.png` for iOS home-screen bookmarks. |
| `assets/social-preview.svg` | Master SVG source for the `1200×630` Open Graph / Twitter Card social preview image. |
| `assets/social-preview.png` | Generated `1200×630` PNG served at `images/social-preview.png` on the DocFX site. |
| `assets/packages/<PackageId>.svg` | Master SVG source for each NuGet package icon. |
| `assets/packages/<PackageId>.png` | Generated `128×128` PNG (`PackageIcon`) packed into each `.nupkg`. |

## Package Icons

| Package | Badge Accent | Glyph |
| --- | --- | --- |
| `Shmuelie.Zio.FileSystems` | Emerald (`#4ADE80` → `#15803D`) | Rounded folder silhouette |
| `Shmuelie.Zio.Glob` | Sky Blue (`#38BDF8` → `#0284C7`) | Magnifying glass |
| `Shmuelie.Zio.Windows` | Windows Blue (`#60A5FA` → `#1D4ED8`) | Four-pane window grid |

## Regenerating Icons

Run the rasterization script from the repository root after editing any SVG:

```powershell
./eng/assets/Build-Icons.ps1
```

The script automatically discovers `resvg`, `rsvg-convert`, `inkscape`, ImageMagick (`magick`), or headless Microsoft Edge / Chrome to render exact transparent `128×128` PNGs for `assets/logo.svg` and every `assets/packages/*.svg`, a `180×180` `assets/apple-touch-icon.png`, a `1200×630` `assets/social-preview.png`, and a multi-size (`16`, `32`, `48`) `assets/favicon.ico` from `assets/favicon.svg`.
