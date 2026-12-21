# Changelog

All notable changes to **RU Campus Windows Theme** are documented in this file.

## [1.4.0.0] - 2026-12-21

### Fixed
- **AppExtension contract (`AppxManifest.xml`):** Changed `Name` from `com.microsoft.windows.theme` to `com.microsoft.windows.deskthemepack`, `Id` to `1.0`, and `PublicFolder` to `Theme` to match the official Microsoft Store theme package format so Windows Settings (`Personalization > Themes`) and the Microsoft Store properly display the theme with the **Apply** button and auto-setup behavior.
- **Theme payload format:** Updated packaging to compile `Themes/RU_Campus.theme` and `Themes/DesktopBackground/*.jpg` into a proper LZX:21-compressed Cabinet archive at `Theme/RU_Campus.deskthemepack` inside the MSIX instead of shipping loose files under `Themes/`.
- **Hosted web app misconfiguration:** Removed `StartPage="http://microsoft.com"` from `<Application>` and changed `Id` to `App`, preventing Windows from registering the theme package like a regular app.
- **Manifest cleanup:** Removed unused `xmlns:desktop` namespace and updated `MaxVersionTested` to `10.0.26100.0` (Windows 11 24H2).
- **Asset file formats:** Converted `Assets/StoreLogo.png`, `Assets/Square44x44Logo.png`, and `Assets/Square150x150Logo.png` from JPEG data misnamed as `.png` into genuine PNG files with exact dimensions (50×50, 44×44, 150×150).
- **Theme configuration formatting (`Themes/RU_Campus.theme`):** Normalized `key=value` formatting, added `Composition=1` under `[VisualStyles]`, updated the header comment, and preserved UTF-16 LE with BOM (`FF FE`) and CRLF line endings.

### Added
- `scripts/build-package.ps1` to validate manifest/assets/theme encoding, build `RU_Campus.deskthemepack` via `makecab.exe`, verify archive integrity, and pack/verify the MSIX via `makeappx.exe`.
- `.github/workflows/build-msix.yml` enhancements: automated validation, artifact uploads for both `.msix` and `.deskthemepack`, tag-to-manifest version checks, and automatic GitHub Releases on `v*` tags.
- `README.md`, `CHANGELOG.md`, `.gitattributes`, and `.gitignore`.

## [1.3.0.0] - 2026-12-20
- Restored original UTF-16 LE `Themes/RU_Campus.theme`, aligned wallpaper filenames (`01_ru_1st_science_building.jpg`, `04_ru_admin_building.jpg`), and bumped manifest version to `1.3.0.0`.
- Still shipped loose files under `Themes/` with `com.microsoft.windows.theme` and `StartPage="http://microsoft.com"`.

## [1.1.0.0] - [1.1.1.1] - 2026-12-20
- Iterative manifest and theme configuration adjustments.

## [1.0.0.0] - [1.0.2.0] - 2026-12-19 to 2026-12-20
- Initial GitHub repository, campus wallpapers, `AppxManifest.xml`, and GitHub Actions MSIX build workflow.
