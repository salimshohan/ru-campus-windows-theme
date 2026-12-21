# Changelog

All notable changes to **RU Campus Windows Theme** are documented in this file.

## [1.5.0.2] - 2026-12-22

### Fixed & Changed
- **Swapped building names fixed:** Corrected `01_ru_1st_science_building.jpg` → **Administration Building** and `04_ru_admin_building.jpg` → **First Science Building** across `src/RUCampusThemeApp.cs`, `scripts/generate-wallpapers-json.ps1`, and `wallpapers.json`.
- **New Midnight Navy UI matching demo design:** Custom dark title bar, left royal-blue sidebar (`Home`, `Themes`, `Wallpapers`, `Settings`, `About`), top search bar + glowing `Apply Theme` pill button, Hero banner with crossfade slideshow & dots, category filter pills, and 3-column wallpaper card grid.
- **Auto-dismissing Apply popup:** Clicking `Apply Theme` now displays a brief floating toast popup showing the theme name (`RU Campus Windows Theme Applied!`) that smoothly fades out after ~1.8 seconds.

## [1.5.0.1] - 2026-12-21

### Changed & Added
- **Redesigned UI:** Switched to a bright, modern theme inspired by the Teletalk Jobs Firefox extension (`#4f46e5 → #7c3aed → #0ea5e9` gradient header, `#f8fafc → #eef2ff → #e0f2fe` background, crisp white card gallery with hover effects).
- **Live Slideshow Preview:** Added smooth crossfade animation with Prev / Pause / Next controls and slide counter badge.
- **Slideshow Interval Fix:** Writes selected `Interval` and `Shuffle` directly to `HKCU\Control Panel\Personalization\Desktop Slideshow` (and color mode to `Personalize`) using full local paths so changes apply immediately.
- **Silent Wallpaper Sync:** Added `wallpapers.json` and `scripts/generate-wallpapers-json.ps1`; the app silently downloads newly added wallpapers from GitHub into `%LOCALAPPDATA%\Microsoft\Windows\Themes\RU Campus\DesktopBackground\`.
- **Removed** the `Export .deskthemepack` button for a cleaner interface.
- **Updated `PRIVACY.md`** to transparently document read-only wallpaper downloads from GitHub.
- GitHub Releases now also attach standalone `RUCampusThemeApp.exe` alongside the Store-ready `.msix` and `.deskthemepack`.

## [1.5.0.0] - 2026-12-21

### Fixed
- **Partner Center validation block:** Removed the reserved `com.microsoft.windows.deskthemepack` app extension that caused Partner Center to reject v1.4.0.0 (`"is a reserved extension type"`).

### Added
- **RU Campus Theme Manager App (`src/RUCampusThemeApp.cs`, `src/app.manifest`):** Lightweight native WPF app compiled against built-in Windows .NET Framework 4.x (`AnyCPU`, ~40 KB, zero external runtime downloads):
  - Large hero wallpaper preview + 6 clickable campus thumbnail cards
  - Slideshow interval picker (1 min, 10 min, 30 min, 1 hr, 6 hr, 1 day, or single wallpaper)
  - Windows Color Mode selector (Dark Taskbar + Light Apps, Full Dark, Full Light)
  - Shuffle slideshow & Auto-match accent color checkboxes
  - **1-Click `Apply Theme`** button that installs `RU Campus` into `%LOCALAPPDATA%\Microsoft\Windows\Themes\RU Campus\`, applies it immediately, and registers it in **Settings > Personalization > Themes**
  - **`Open Themes Settings`** button (`ms-settings:themes`)
  - **`Export .deskthemepack`** button (generates a shareable LZX:21 CAB theme pack with the user's selected settings)
- Updated `AppxManifest.xml` to standard `runFullTrust` desktop app packaging (`Executable="RUCampusThemeApp.exe"`, `EntryPoint="Windows.FullTrustApplication"`).
- Updated `scripts/build-package.ps1` to generate `app.ico`, compile `RUCampusThemeApp.exe`, validate there is no reserved extension, build/verify `RU_Campus.deskthemepack`, and pack/verify the MSIX.

## [1.4.0.0] - 2026-12-21
- Switched manifest to `com.microsoft.windows.deskthemepack`, packed LZX:21 CAB `RU_Campus.deskthemepack`, removed `StartPage`, converted logos to genuine PNGs, and added build/CI scripts and docs.
- Note: Blocked by Partner Center because `com.microsoft.windows.deskthemepack` is a reserved extension type. Standalone `RU_Campus.deskthemepack` works directly on Windows 10/11.

## [1.3.0.0] - 2026-12-20
- Restored original UTF-16 LE `Themes/RU_Campus.theme`, aligned wallpaper filenames, and bumped manifest version to `1.3.0.0`.

## [1.0.0.0] - [1.1.1.1] - 2026-12-19 to 2026-12-20
- Initial repository, campus wallpapers, `AppxManifest.xml`, and GitHub Actions workflow.
