# RU Campus Windows Theme

A clean Windows 10/11 desktop theme app featuring photography of the **University of Rajshahi (RU)** campus, packaged as:
1. A **Microsoft Store-ready `.msix`** with a lightweight **Theme Manager App** (no reserved extension required!).
2. A standalone **`.deskthemepack`** archive for one-click local installation and sharing.

- **Package Name:** `SalimHosenShohan.RUCampusWindowsTheme`
- **Publisher:** `Salim Hosen Shohan`
- **Current Version:** `1.5.0.1`
- **Supported OS:** Windows 10 (1809 / 17763+) & Windows 11 (tested through 24H2 / 26100)

## Features (v1.5.0.1)

- **Teletalk-inspired modern light UI** (Indigo → Violet → Sky Blue gradient header, soft light background, crisp white card gallery)
- **Live Slideshow Preview** with smooth crossfade animation and Prev / Pause / Next controls
- **Slideshow Interval** picker (1 min, 10 min, 30 min, 1 hr, 6 hr, 1 day, or single wallpaper) — writes directly to Windows Registry so changes take effect immediately
- **Windows Color Mode** picker (Dark Taskbar + Light Apps, Full Dark, or Full Light)
- **Shuffle** & **Auto-match accent color** toggles
- **1-Click `Apply Theme`** — installs all wallpapers + `RU_Campus.theme` into `%LOCALAPPDATA%\Microsoft\Windows\Themes\RU Campus\`, applies immediately, and saves the theme permanently in **Settings > Personalization > Themes**
- **Silent Wallpaper Sync** — automatically checks `wallpapers.json` on GitHub and downloads newly added campus photos into your local theme folder
- **`Open Themes Settings`** shortcut (`ms-settings:themes`)

## Included Wallpapers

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
├── src/
│   ├── RUCampusThemeApp.cs            # Lightweight WPF Theme Manager app (.NET Framework 4.x)
│   └── app.manifest                   # Per-Monitor DPI awareness & Windows 10/11 compatibility
├── Themes/
│   ├── RU_Campus.theme                # Base theme config (UTF-16 LE with BOM, CRLF)
│   └── DesktopBackground/             # Campus wallpaper images
├── scripts/build-package.ps1          # Validates, compiles .exe, builds .deskthemepack & .msix
├── AppxManifest.xml                   # Store-ready MSIX manifest (runFullTrust, no reserved extension)
├── CHANGELOG.md                       # Version history
├── .gitattributes                     # Protects UTF-16 LE .theme files from line-ending corruption
└── .gitignore                         # Excludes build outputs and certificates
```

## Installing the Theme

### Option 1: Standalone `.deskthemepack` (Easiest direct install)
1. Download `RU_Campus.deskthemepack` from the [GitHub Releases](../../releases) page.
2. Double-click `RU_Campus.deskthemepack`.
3. Windows immediately installs and applies the theme and adds it to **Settings > Personalization > Themes**.

### Option 2: Microsoft Store (`.msix`)
The `RU_Campus_Windows_Theme_<version>.msix` produced by CI is **unsigned** intentionally for **Microsoft Partner Center** submission (Microsoft Store re-signs it automatically during ingestion).

Because `com.microsoft.windows.deskthemepack` is a **reserved extension type** blocked in Partner Center without special Microsoft approval, v1.5.0.0 uses a standard `runFullTrust` desktop app entry (`RUCampusThemeApp.exe`) instead. On the Store, users see **Get → Open**, click **Apply Theme** once inside the app, and the theme is permanently added to **Settings > Personalization > Themes**.

## Building Locally (Windows)

Requires Windows 10/11 (`csc.exe`, `makecab.exe`, and `expand.exe` are built in). Packing the `.msix` also requires the Windows SDK (`makeappx.exe`).

```powershell
# Build app, .deskthemepack, and .msix (requires Windows SDK)
.\scripts\build-package.ps1

# Build app and .deskthemepack only (no Windows SDK needed)
.\scripts\build-package.ps1 -SkipMsix
```

Outputs are written to `dist/`:
- `dist/RU_Campus.deskthemepack`
- `dist/RU_Campus_Windows_Theme_<version>.msix`

## Microsoft Partner Center Checklist

- Keep `Identity.Name` = `SalimHosenShohan.RUCampusWindowsTheme`
- Keep `Identity.Publisher` = `CN=72AB197A-3FCD-471C-BF75-2622C744D26B`
- Upload the **unsigned** `RU_Campus_Windows_Theme_<version>.msix` from the GitHub Release
- If Partner Center asks for a justification for **`runFullTrust`**:
  > *"Lightweight desktop theme app that copies user-selected RU campus wallpapers and a .theme file into %LOCALAPPDATA%\Microsoft\Windows\Themes and applies the theme or opens ms-settings:themes upon user click."*
- Ensure `Version` is strictly higher than the previously published Store version
