<#
.SYNOPSIS
    Validates, builds, and packages RU Campus Windows Theme into a Windows .deskthemepack and MSIX package.

.PARAMETER OutputDir
    Output directory for generated .deskthemepack and .msix files. Defaults to "<repo>\dist".

.PARAMETER SkipMsix
    Build and verify only the .deskthemepack archive (useful when Windows SDK makeappx.exe is not installed).
#>
[CmdletBinding()]
param(
    [string]$OutputDir,
    [switch]$SkipMsix
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $OutputDir) {
    $OutputDir = Join-Path $repoRoot 'dist'
}

$manifestPath = Join-Path $repoRoot 'AppxManifest.xml'
$assetsDir = Join-Path $repoRoot 'Assets'
$themesSrcDir = Join-Path $repoRoot 'Themes'
$themeFilePath = Join-Path $themesSrcDir 'RU_Campus.theme'
$wallpapersDir = Join-Path $themesSrcDir 'DesktopBackground'

$stagingDir = Join-Path $repoRoot 'PackageBuild'
$tempWorkDir = Join-Path $repoRoot 'build-temp'

function Assert-Condition {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "VALIDATION FAILED: $Message"
    }
}

Write-Host '=== [1/5] Validating AppxManifest.xml ==='
Assert-Condition (Test-Path $manifestPath) "Missing AppxManifest.xml at $manifestPath"

[xml]$manifest = Get-Content -Path $manifestPath -Raw -Encoding UTF8
$nsMgr = New-Object System.Xml.XmlNamespaceManager($manifest.NameTable)
$nsMgr.AddNamespace('def', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10')
$nsMgr.AddNamespace('uap', 'http://schemas.microsoft.com/appx/manifest/uap/windows10')
$nsMgr.AddNamespace('uap3', 'http://schemas.microsoft.com/appx/manifest/uap/windows10/3')

$identityNode = $manifest.SelectSingleNode('/def:Package/def:Identity', $nsMgr)
Assert-Condition ($null -ne $identityNode) 'Missing <Identity> node.'
$version = $identityNode.GetAttribute('Version')
Assert-Condition ($version -match '^\d+\.\d+\.\d+\.\d+$') "Invalid Identity Version '$version'. Expected a.b.c.d."

$appNode = $manifest.SelectSingleNode('/def:Package/def:Applications/def:Application', $nsMgr)
Assert-Condition ($null -ne $appNode) 'Missing <Application> node.'
Assert-Condition (-not $appNode.HasAttribute('StartPage')) '<Application> must NOT set StartPage (causes Windows/Store to treat the theme pack as an app).'

$visualNode = $appNode.SelectSingleNode('uap:VisualElements', $nsMgr)
Assert-Condition ($null -ne $visualNode) 'Missing <uap:VisualElements> node.'
Assert-Condition ($visualNode.GetAttribute('AppListEntry') -eq 'none') 'VisualElements AppListEntry must be "none".'

$extNode = $appNode.SelectSingleNode('def:Extensions/uap3:Extension[@Category="windows.appExtension"]/uap3:AppExtension', $nsMgr)
Assert-Condition ($null -ne $extNode) 'Missing <uap3:AppExtension> under Category="windows.appExtension".'
$extName = $extNode.GetAttribute('Name')
$publicFolder = $extNode.GetAttribute('PublicFolder')
Assert-Condition ($extName -eq 'com.microsoft.windows.deskthemepack') "AppExtension Name must be 'com.microsoft.windows.deskthemepack', found '$extName'."
Assert-Condition (-not [string]::IsNullOrWhiteSpace($publicFolder)) 'AppExtension PublicFolder must not be empty.'

Write-Host "  Package: $($identityNode.GetAttribute('Name')) v$version"
Write-Host "  Extension: $extName (PublicFolder='$publicFolder')"

Write-Host '=== [2/5] Validating Assets and Theme files ==='
Add-Type -AssemblyName System.Drawing
$expectedLogos = @{
    'StoreLogo.png'         = @(50, 50)
    'Square44x44Logo.png'   = @(44, 44)
    'Square150x150Logo.png' = @(150, 150)
}
$pngSignature = [byte[]](0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)

foreach ($logoName in $expectedLogos.Keys) {
    $logoPath = Join-Path $assetsDir $logoName
    Assert-Condition (Test-Path $logoPath) "Missing logo asset: $logoPath"
    $logoBytes = [System.IO.File]::ReadAllBytes($logoPath)
    Assert-Condition ($logoBytes.Length -ge 8) "Logo file is too small: $logoName"
    for ($i = 0; $i -lt 8; $i++) {
        Assert-Condition ($logoBytes[$i] -eq $pngSignature[$i]) "$logoName is not a valid PNG (bad header bytes)."
    }
    $ms = [System.IO.MemoryStream]::new($logoBytes)
    try {
        $img = [System.Drawing.Image]::FromStream($ms)
        try {
            $expW = $expectedLogos[$logoName][0]
            $expH = $expectedLogos[$logoName][1]
            Assert-Condition ($img.Width -eq $expW -and $img.Height -eq $expH) "$logoName must be ${expW}x${expH}, found $($img.Width)x$($img.Height)."
        } finally {
            $img.Dispose()
        }
    } finally {
        $ms.Dispose()
    }
    Write-Host "  OK: Assets\$logoName ($($expectedLogos[$logoName][0])x$($expectedLogos[$logoName][1]) PNG)"
}

Assert-Condition (Test-Path $themeFilePath) "Missing theme file: $themeFilePath"
$themeBytes = [System.IO.File]::ReadAllBytes($themeFilePath)
Assert-Condition ($themeBytes.Length -ge 2 -and $themeBytes[0] -eq 0xFF -and $themeBytes[1] -eq 0xFE) 'RU_Campus.theme must be encoded as UTF-16 LE with BOM (FF FE).'
$themeText = [System.IO.File]::ReadAllText($themeFilePath, [System.Text.Encoding]::Unicode)

Assert-Condition ($themeText -match '(?m)^\[Theme\]\r?$') 'Missing [Theme] section.'
Assert-Condition ($themeText -match '(?m)^DisplayName=.+\r?$') 'Missing DisplayName in [Theme].'
Assert-Condition ($themeText -match '(?m)^ThemeId=\{[0-9A-Fa-f-]{36}\}\r?$') 'Missing valid GUID ThemeId in [Theme].'
Assert-Condition ($themeText -match '(?m)^\[Control Panel\\Desktop\]\r?$') 'Missing [Control Panel\Desktop] section.'
Assert-Condition ($themeText -match '(?m)^\[Slideshow\]\r?$') 'Missing [Slideshow] section.'
Assert-Condition ($themeText -match '(?m)^ImagesRootPath=DesktopBackground\r?$') 'Slideshow ImagesRootPath must be DesktopBackground.'

$wallpaperMatch = [regex]::Match($themeText, '(?m)^Wallpaper=([^\r\n]+)')
Assert-Condition $wallpaperMatch.Success 'Missing Wallpaper entry in [Control Panel\Desktop].'
$wallpaperRel = $wallpaperMatch.Groups[1].Value.Trim()
$wallpaperFull = Join-Path $themesSrcDir $wallpaperRel
Assert-Condition (Test-Path $wallpaperFull) "Wallpaper referenced in RU_Campus.theme does not exist: $wallpaperRel"

$wallpapers = @(Get-ChildItem -Path $wallpapersDir -File | Where-Object { $_.Extension -match '^\.(jpg|jpeg|png|bmp)$' } | Sort-Object Name)
Assert-Condition ($wallpapers.Count -gt 0) "No wallpaper images found in $wallpapersDir"
Write-Host "  OK: Themes\RU_Campus.theme (UTF-16 LE BOM, default='$wallpaperRel', $($wallpapers.Count) wallpapers)"

Write-Host '=== [3/5] Building RU_Campus.deskthemepack (CAB / LZX:21) ==='
if (Test-Path $OutputDir) {
    Remove-Item -Path $OutputDir -Recurse -Force
}
if (Test-Path $stagingDir) {
    Remove-Item -Path $stagingDir -Recurse -Force
}
if (Test-Path $tempWorkDir) {
    Remove-Item -Path $tempWorkDir -Recurse -Force
}

$themeOutDir = Join-Path $stagingDir $publicFolder
$extractCheckDir = Join-Path $tempWorkDir 'cab-check'
New-Item -ItemType Directory -Path $OutputDir, $themeOutDir, $tempWorkDir, $extractCheckDir -Force | Out-Null

$ddfPath = Join-Path $tempWorkDir 'theme.ddf'
$ddfLines = New-Object System.Collections.Generic.List[string]
$ddfLines.Add('.OPTION EXPLICIT')
$ddfLines.Add('.Set Cabinet=on')
$ddfLines.Add('.Set Compress=on')
$ddfLines.Add('.Set CompressionType=LZX')
$ddfLines.Add('.Set CompressionMemory=21')
$ddfLines.Add('.Set CabinetNameTemplate=RU_Campus.deskthemepack')
$ddfLines.Add(".Set DiskDirectory1=`"$OutputDir`"")
$ddfLines.Add('.Set MaxDiskSize=0')
$ddfLines.Add('.Set UniqueFiles=OFF')
$ddfLines.Add('.Set InfFileName=NUL')
$ddfLines.Add('.Set RptFileName=NUL')
$ddfLines.Add('.Set DestinationDir=')
$ddfLines.Add("`"$themeFilePath`" `"$([System.IO.Path]::GetFileName($themeFilePath))`"")
$ddfLines.Add('.Set DestinationDir=DesktopBackground')
foreach ($wp in $wallpapers) {
    $ddfLines.Add("`"$($wp.FullName)`" `"$($wp.Name)`"")
}

# Write DDF in ASCII/ANSI (makecab.exe expects non-BOM single-byte encoding)
[System.IO.File]::WriteAllLines($ddfPath, $ddfLines, [System.Text.Encoding]::Default)

$makecab = Get-Command 'makecab.exe' -ErrorAction SilentlyContinue
Assert-Condition ($null -ne $makecab) 'makecab.exe not found on PATH.'
& $makecab.Source /F $ddfPath
Assert-Condition ($LASTEXITCODE -eq 0) "makecab.exe failed with exit code $LASTEXITCODE"

$deskThemePackPath = Join-Path $OutputDir 'RU_Campus.deskthemepack'
Assert-Condition (Test-Path $deskThemePackPath) 'RU_Campus.deskthemepack was not generated.'
$cabHeader = [System.IO.File]::ReadAllBytes($deskThemePackPath)[0..3]
$cabMagic = [System.Text.Encoding]::ASCII.GetString($cabHeader)
Assert-Condition ($cabMagic -eq 'MSCF') "Generated .deskthemepack is not a valid CAB archive (magic='$cabMagic')."

# Verify CAB contents by expanding into a temporary folder
& expand.exe -F:* $deskThemePackPath $extractCheckDir | Out-Null
Assert-Condition ($LASTEXITCODE -eq 0) "expand.exe failed with exit code $LASTEXITCODE"
Assert-Condition (Test-Path (Join-Path $extractCheckDir 'RU_Campus.theme')) 'RU_Campus.theme missing inside .deskthemepack.'
foreach ($wp in $wallpapers) {
    $extractedWp = Join-Path (Join-Path $extractCheckDir 'DesktopBackground') $wp.Name
    Assert-Condition (Test-Path $extractedWp) "Wallpaper missing inside .deskthemepack: DesktopBackground\$($wp.Name)"
    $extractedLen = (Get-Item $extractedWp).Length
    Assert-Condition ($extractedLen -eq $wp.Length) "Size mismatch for DesktopBackground\$($wp.Name): expected $($wp.Length), got $extractedLen"
}
$packSizeMB = [Math]::Round((Get-Item $deskThemePackPath).Length / 1MB, 2)
Write-Host "  OK: $deskThemePackPath ($packSizeMB MB, 1 theme file + $($wallpapers.Count) wallpapers verified)"

if ($SkipMsix) {
    Write-Host '=== [4/5] Skipping MSIX build (-SkipMsix specified) ==='
    Write-Host '=== [5/5] Cleaning temporary build files ==='
    Remove-Item -Path $stagingDir, $tempWorkDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Done! Built: $deskThemePackPath"
    exit 0
}

Write-Host '=== [4/5] Staging and packing MSIX ==='
Copy-Item -Path $manifestPath -Destination (Join-Path $stagingDir 'AppxManifest.xml')
Copy-Item -Path $assetsDir -Destination (Join-Path $stagingDir 'Assets') -Recurse
Copy-Item -Path $deskThemePackPath -Destination (Join-Path $themeOutDir 'RU_Campus.deskthemepack')

$kitsRoot = 'C:\Program Files (x86)\Windows Kits\10\bin'
$makeappx = $null
if (Test-Path $kitsRoot) {
    $makeappx = Get-ChildItem -Path $kitsRoot -Recurse -Filter 'makeappx.exe' -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match '\\x64\\makeappx\.exe$' } |
        Sort-Object FullName -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $makeappx) {
    $cmd = Get-Command 'makeappx.exe' -ErrorAction SilentlyContinue
    if ($cmd) { $makeappx = $cmd.Source }
}
Assert-Condition (-not [string]::IsNullOrWhiteSpace($makeappx)) 'makeappx.exe not found. Install the Windows SDK or pass -SkipMsix.'

$msixPath = Join-Path $OutputDir "RU_Campus_Windows_Theme_$version.msix"
Write-Host "  Using: $makeappx"
& $makeappx pack /d $stagingDir /p $msixPath /o
Assert-Condition ($LASTEXITCODE -eq 0) "makeappx.exe failed with exit code $LASTEXITCODE"
Assert-Condition (Test-Path $msixPath) 'MSIX file was not generated.'

# Verify MSIX entries (MSIX is a ZIP package)
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($msixPath)
try {
    $entryNames = @($zip.Entries | ForEach-Object { $_.FullName.Replace('\', '/') })
    Assert-Condition ($entryNames -contains 'AppxManifest.xml') 'MSIX missing AppxManifest.xml.'
    Assert-Condition ($entryNames -contains "$publicFolder/RU_Campus.deskthemepack") "MSIX missing $publicFolder/RU_Campus.deskthemepack."
    foreach ($logoName in $expectedLogos.Keys) {
        Assert-Condition ($entryNames -contains "Assets/$logoName") "MSIX missing Assets/$logoName."
    }
    $looseThemes = @($entryNames | Where-Object { $_ -like 'Themes/*' })
    Assert-Condition ($looseThemes.Count -eq 0) "MSIX must not contain loose Themes/ files: $($looseThemes -join ', ')"
    Write-Host "  OK: MSIX entries verified ($($entryNames.Count) total entries):"
    foreach ($e in ($entryNames | Sort-Object)) {
        Write-Host "    - $e"
    }
} finally {
    $zip.Dispose()
}

$msixSizeMB = [Math]::Round((Get-Item $msixPath).Length / 1MB, 2)
Write-Host "  OK: $msixPath ($msixSizeMB MB)"

Write-Host '=== [5/5] Cleaning temporary build files ==='
Remove-Item -Path $stagingDir, $tempWorkDir -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Done! Artifacts written to: $OutputDir"
