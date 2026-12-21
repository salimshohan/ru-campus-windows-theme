# RU Campus Windows Theme

A clean Windows 10/11 desktop theme featuring photography of the **University of Rajshahi (RU)** campus, packaged both as a standalone `.deskthemepack` and as a Microsoft Store-ready `.msix` theme extension.

- **Package Name:** `SalimHosenShohan.RUCampusWindowsTheme`
- **Publisher:** `Salim Hosen Shohan`
- **Current Version:** `1.4.0.0`
- **Supported OS:** Windows 10 (1809 / 17763+) & Windows 11 (tested through 24H2 / 26100)

## Included Wallpapers

All wallpapers live in `Themes/DesktopBackground/` and rotate automatically in a slideshow (every 60 seconds by default):

| # | File | Resolution |
|---|------|------------|
| 1 | `01_ru_1st_science_building.jpg` | 1344 × 756 (16:9) |
| 2 | `02_ru_main_gate.jpg` | 4096 × 2304 (16:9) |
| 3 | `03_ru_admin_building_night.jpg` | 4096 × 2304 (16:9) |
| 4 | `04_ru_admin_building.jpg` | 4096 × 2304 (16:9) |
| 5 | `05_ru_shahid_minar.jpg` | 1344 × 756 (16:9) |
| 6 | `06_ru_bijoy_71_hall.jpg` | 1344 × 756 (16:9) |

## Repository Structure

```text
.
├── .github/workflows/build-msix.yml   # CI build, validation, and tagged GitHub Release automation
├── Assets/                            # Store/package PNG icons (44x44, 50x50, 150x150)
├── Themes/
│   ├── RU_Campus.theme                # Theme config (UTF-16 LE with BOM, CRLF)
│   └── DesktopBackground/             # Campus wallpaper images
├── scripts/build-package.ps1          # Validates assets, builds .deskthemepack & .msix
├── AppxManifest.xml                   # MSIX manifest (com.microsoft.windows.deskthemepack)
├── CHANGELOG.md                       # Version history and bug fix notes
├── .gitattributes                     # Protects UTF-16 LE .theme files from line-ending corruption
└── .gitignore                         # Excludes build outputs and certificates
```

## Installing the Theme

### Option 1: Standalone `.deskthemepack` (Easiest for local use)
1. Download `RU_Campus.deskthemepack` from the [GitHub Releases](../../releases) page.
2. Double-click `RU_Campus.deskthemepack`.
3. Windows immediately installs and applies the theme and adds it to **Settings > Personalization > Themes**.

### Option 2: Microsoft Store (`.msix`)
The `RU_Campus_Windows_Theme_<version>.msix` produced by CI is **unsigned** intentionally for **Microsoft Partner Center** submission (the Store re-signs it automatically during ingestion).

> **Note:** For sideloading the `.msix` directly on a PC without the Store, Windows requires signing it with a trusted certificate (e.g., via `signtool.exe`). For everyday local installation, use `RU_Campus.deskthemepack` above.

## Why Versions 1.0.x – 1.3.0.0 Stopped Appearing as a Theme

Previous builds showed up like a regular app with no **Apply** button, did not auto-apply on install, and were missing from **Settings > Personalization > Themes** because of three packaging defects:

| Issue | Previous (Broken) | Fixed (v1.4.0.0) |
|-------|-------------------|------------------|
| AppExtension contract | `com.microsoft.windows.theme` | `com.microsoft.windows.deskthemepack` (matches official Store themes) |
| Package payload | Loose files inside `Themes/` | Proper LZX-compressed CAB archive `Theme/RU_Campus.deskthemepack` |
| `<Application>` element | `StartPage="http://microsoft.com"` (treated as a hosted web app) | Clean `<Application Id="App">` with `AppListEntry="none"` |
| Logo assets | JPEG bytes saved with `.png` extension | Genuine PNG files (`StoreLogo`, `Square44x44Logo`, `Square150x150Logo`) |

## Building Locally (Windows)

Requires Windows 10/11 (`makecab.exe` and `expand.exe` are built in). Packing the `.msix` also requires the Windows SDK (`makeappx.exe`).

```powershell
# Build both .deskthemepack and .msix (requires Windows SDK)
.\scripts\build-package.ps1

# Build and verify only .deskthemepack (no Windows SDK needed)
.\scripts\build-package.ps1 -SkipMsix
```

Outputs are written to `dist/`:
- `dist/RU_Campus.deskthemepack`
- `dist/RU_Campus_Windows_Theme_<version>.msix`

## Updating & Releasing a New Version

1. Add or replace images in `Themes/DesktopBackground/` (if you rename/remove the default first wallpaper, update `Wallpaper=DesktopBackground\<filename>` in `Themes/RU_Campus.theme`).
2. Keep `Themes/RU_Campus.theme` saved as **UTF-16 LE with BOM** and **CRLF** line endings. (`.gitattributes` marks `*.theme` as binary to protect it.)
   - To change the slideshow interval, edit `Interval=` under `[Slideshow]` (value is in milliseconds: `60000` = 1 min, `900000` = 15 min, `1800000` = 30 min, `3600000` = 1 hr).
3. Bump `Version` in `AppxManifest.xml` (e.g., `1.5.0.0`). **Do not** change `Identity.Name` or `Identity.Publisher` or Microsoft Partner Center will reject the update.
4. Commit and push to `main`, then tag and push the matching version:
   ```powershell
   git tag v1.5.0.0
   git push origin v1.5.0.0
   ```
5. GitHub Actions validates the manifest, assets, `.deskthemepack`, and `.msix`, then creates a GitHub Release with both files attached.
6. Upload the **unsigned** `RU_Campus_Windows_Theme_<version>.msix` to your existing app submission in **Microsoft Partner Center** and submit for certification.

## Microsoft Partner Center Checklist

- Keep `Identity.Name` = `SalimHosenShohan.RUCampusWindowsTheme`
- Keep `Identity.Publisher` = `CN=72AB197A-3FCD-471C-BF75-2622C744D26B`
- Upload the **unsigned** `.msix` from the GitHub Release (Microsoft Store signs it automatically)
- Set the Store category to **Personalization** (subcategory **Themes** if available)
- Ensure `Version` is strictly higher than the previously published Store version
