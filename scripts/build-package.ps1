<#
.SYNOPSIS
    Validates, builds, and packages RU Campus Windows Theme (Theme Manager App + standalone .deskthemepack + MSIX).

.PARAMETER OutputDir
    Output directory for generated artifacts. Defaults to "<repo>\dist".

.PARAMETER SkipMsix
    Compile the app and build/verify only the .deskthemepack (useful when Windows SDK makeappx.exe is not installed).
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
$srcDir = Join-Path $repoRoot 'src'
$appSourcePath = Join-Path $srcDir 'RUCampusThemeApp.cs'
$appManifestPath = Join-Path $srcDir 'app.manifest'

$stagingDir = Join-Path $repoRoot 'PackageBuild'
$tempWorkDir = Join-Path $repoRoot 'build-temp'

function Assert-Condition {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "VALIDATION FAILED: $Message"
    }
}

function New-IconFromPng {
    param([string]$PngPath, [string]$IcoPath, [int]$Size = 64)
    Add-Type -AssemblyName System.Drawing
    $srcImg = [System.Drawing.Image]::FromFile($PngPath)
    try {
        $bmp = New-Object System.Drawing.Bitmap($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            try {
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.DrawImage($srcImg, 0, 0, $Size, $Size)
            } finally {
                $g.Dispose()
            }
            $pngMs = New-Object System.IO.MemoryStream
            try {
                $bmp.Save($pngMs, [System.Drawing.Imaging.ImageFormat]::Png)
                $pngBytes = $pngMs.ToArray()
            } finally {
                $pngMs.Dispose()
            }
        } finally {
            $bmp.Dispose()
        }
    } finally {
        $srcImg.Dispose()
    }

    $fs = [System.IO.File]::Create($IcoPath)
    $bw = New-Object System.IO.BinaryWriter($fs)
    try {
        # ICONDIR
        $bw.Write([UInt16]0)   # reserved
        $bw.Write([UInt16]1)   # type = icon
        $bw.Write([UInt16]1)   # count = 1
        # ICONDIRENTRY
        $wByte = if ($Size -ge 256) { [byte]0 } else { [byte]$Size }
        $bw.Write($wByte)
        $bw.Write($wByte)
        $bw.Write([byte]0)     # palette
        $bw.Write([byte]0)     # reserved
        $bw.Write([UInt16]1)   # color planes
        $bw.Write([UInt16]32)  # bpp
        $bw.Write([UInt32]$pngBytes.Length)
        $bw.Write([UInt32]22)  # offset = 6 + 16
        # PNG image payload
        $bw.Write($pngBytes)
    } finally {
        $bw.Dispose()
        $fs.Dispose()
    }
}

Write-Host '=== [1/6] Validating AppxManifest.xml ==='
Assert-Condition (Test-Path $manifestPath) "Missing AppxManifest.xml at $manifestPath"

[xml]$manifest = Get-Content -Path $manifestPath -Raw -Encoding UTF8
$nsMgr = New-Object System.Xml.XmlNamespaceManager($manifest.NameTable)
$nsMgr.AddNamespace('def', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10')
$nsMgr.AddNamespace('uap', 'http://schemas.microsoft.com/appx/manifest/uap/windows10')
$nsMgr.AddNamespace('uap3', 'http://schemas.microsoft.com/appx/manifest/uap/windows10/3')
$nsMgr.AddNamespace('rescap', 'http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities')

$identityNode = $manifest.SelectSingleNode('/def:Package/def:Identity', $nsMgr)
Assert-Condition ($null -ne $identityNode) 'Missing <Identity> node.'
$version = $identityNode.GetAttribute('Version')
Assert-Condition ($version -match '^\d+\.\d+\.\d+\.\d+$') "Invalid Identity Version '$version'. Expected a.b.c.d."

$appNode = $manifest.SelectSingleNode('/def:Package/def:Applications/def:Application', $nsMgr)
Assert-Condition ($null -ne $appNode) 'Missing <Application> node.'
Assert-Condition (-not $appNode.HasAttribute('StartPage')) '<Application> must NOT set StartPage.'
$exeName = $appNode.GetAttribute('Executable')
Assert-Condition ($exeName -eq 'RUCampusThemeApp.exe') "Application Executable must be 'RUCampusThemeApp.exe', found '$exeName'."
Assert-Condition ($appNode.GetAttribute('EntryPoint') -eq 'Windows.FullTrustApplication') 'Application EntryPoint must be Windows.FullTrustApplication.'

$reservedExt = $manifest.SelectSingleNode('//uap3:AppExtension[@Name="com.microsoft.windows.deskthemepack"]', $nsMgr)
Assert-Condition ($null -eq $reservedExt) 'AppxManifest.xml must NOT declare reserved extension com.microsoft.windows.deskthemepack.'

$runFullTrust = $manifest.SelectSingleNode('/def:Package/def:Capabilities/rescap:Capability[@Name="runFullTrust"]', $nsMgr)
Assert-Condition ($null -ne $runFullTrust) 'Missing <rescap:Capability Name="runFullTrust" />.'

Write-Host "  Package: $($identityNode.GetAttribute('Name')) v$version"
Write-Host "  Entry:   $exeName (Windows.FullTrustApplication, runFullTrust)"

Write-Host '=== [2/6] Validating Assets and Theme files ==='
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

$wallpaperMatch = [regex]::Match($themeText, '(?m)^Wallpaper=([^\r\n]+)')
Assert-Condition $wallpaperMatch.Success 'Missing Wallpaper entry in [Control Panel\Desktop].'
$wallpaperRel = $wallpaperMatch.Groups[1].Value.Trim()
Assert-Condition (Test-Path (Join-Path $themesSrcDir $wallpaperRel)) "Wallpaper referenced in RU_Campus.theme does not exist: $wallpaperRel"

$wallpapers = @(Get-ChildItem -Path $wallpapersDir -File | Where-Object { $_.Extension -match '^\.(jpg|jpeg|png|bmp)$' } | Sort-Object Name)
Assert-Condition ($wallpapers.Count -gt 0) "No wallpaper images found in $wallpapersDir"
Write-Host "  OK: Themes\RU_Campus.theme (UTF-16 LE BOM, default='$wallpaperRel', $($wallpapers.Count) wallpapers)"

Write-Host '=== [3/6] Preparing build folders & compiling RUCampusThemeApp.exe ==='
Assert-Condition (Test-Path $appSourcePath) "Missing app source: $appSourcePath"
Assert-Condition (Test-Path $appManifestPath) "Missing app manifest: $appManifestPath"

if (Test-Path $OutputDir) { Remove-Item -Path $OutputDir -Recurse -Force }
if (Test-Path $stagingDir) { Remove-Item -Path $stagingDir -Recurse -Force }
if (Test-Path $tempWorkDir) { Remove-Item -Path $tempWorkDir -Recurse -Force }

$extractCheckDir = Join-Path $tempWorkDir 'cab-check'
New-Item -ItemType Directory -Path $OutputDir, $stagingDir, $tempWorkDir, $extractCheckDir -Force | Out-Null

$icoPath = Join-Path $tempWorkDir 'app.ico'
New-IconFromPng -PngPath (Join-Path $assetsDir 'Square150x150Logo.png') -IcoPath $icoPath -Size 64

$fxDir = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$cscPath = Join-Path $fxDir 'csc.exe'
$wpfDir = Join-Path $fxDir 'WPF'
Assert-Condition (Test-Path $cscPath) "csc.exe not found at $cscPath"

$builtExe = Join-Path $stagingDir $exeName
$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    "/out:$builtExe",
    "/win32icon:$icoPath",
    "/win32manifest:$appManifestPath",
    "/r:$wpfDir\PresentationFramework.dll",
    "/r:$wpfDir\PresentationCore.dll",
    "/r:$wpfDir\WindowsBase.dll",
    "/r:$fxDir\System.Xaml.dll",
    "/r:$fxDir\System.dll",
    "/r:$fxDir\System.Core.dll",
    $appSourcePath
)

& $cscPath @cscArgs
Assert-Condition ($LASTEXITCODE -eq 0) "csc.exe failed with exit code $LASTEXITCODE"
Assert-Condition (Test-Path $builtExe) "Compiled executable not found at $builtExe"
$exeKB = [Math]::Round((Get-Item $builtExe).Length / 1KB, 1)
Write-Host "  OK: Built $exeName ($exeKB KB, .NET Framework 4.x AnyCPU WPF)"

Write-Host '=== [4/6] Building standalone RU_Campus.deskthemepack (CAB / LZX:21) ==='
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
[System.IO.File]::WriteAllLines($ddfPath, $ddfLines, [System.Text.Encoding]::Default)

$makecab = Get-Command 'makecab.exe' -ErrorAction SilentlyContinue
Assert-Condition ($null -ne $makecab) 'makecab.exe not found on PATH.'
& $makecab.Source /F $ddfPath | Out-Null
Assert-Condition ($LASTEXITCODE -eq 0) "makecab.exe failed with exit code $LASTEXITCODE"

$deskThemePackPath = Join-Path $OutputDir 'RU_Campus.deskthemepack'
Assert-Condition (Test-Path $deskThemePackPath) 'RU_Campus.deskthemepack was not generated.'
$cabMagic = [System.Text.Encoding]::ASCII.GetString([System.IO.File]::ReadAllBytes($deskThemePackPath)[0..3])
Assert-Condition ($cabMagic -eq 'MSCF') "Generated .deskthemepack is not a valid CAB archive (magic='$cabMagic')."

& expand.exe -F:* $deskThemePackPath $extractCheckDir | Out-Null
Assert-Condition ($LASTEXITCODE -eq 0) "expand.exe failed with exit code $LASTEXITCODE"
Assert-Condition (Test-Path (Join-Path $extractCheckDir 'RU_Campus.theme')) 'RU_Campus.theme missing inside .deskthemepack.'
foreach ($wp in $wallpapers) {
    $extractedWp = Join-Path (Join-Path $extractCheckDir 'DesktopBackground') $wp.Name
    Assert-Condition (Test-Path $extractedWp) "Wallpaper missing inside .deskthemepack: DesktopBackground\$($wp.Name)"
    Assert-Condition ((Get-Item $extractedWp).Length -eq $wp.Length) "Size mismatch for DesktopBackground\$($wp.Name)"
}
$packSizeMB = [Math]::Round((Get-Item $deskThemePackPath).Length / 1MB, 2)
Write-Host "  OK: $deskThemePackPath ($packSizeMB MB, verified)"

if ($SkipMsix) {
    Write-Host '=== [5/6] Skipping MSIX build (-SkipMsix specified) ==='
    Copy-Item -Path $builtExe -Destination (Join-Path $OutputDir $exeName) -Force
    Write-Host '=== [6/6] Cleaning temporary build files ==='
    Remove-Item -Path $stagingDir, $tempWorkDir -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "Done! Built: $deskThemePackPath and $(Join-Path $OutputDir $exeName)"
    exit 0
}

Write-Host '=== [5/6] Staging and packing MSIX ==='
Copy-Item -Path $builtExe -Destination (Join-Path $OutputDir $exeName) -Force
Copy-Item -Path $manifestPath -Destination (Join-Path $stagingDir 'AppxManifest.xml')
Copy-Item -Path $assetsDir -Destination (Join-Path $stagingDir 'Assets') -Recurse
Copy-Item -Path $themesSrcDir -Destination (Join-Path $stagingDir 'Themes') -Recurse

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

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($msixPath)
try {
    $entryNames = @($zip.Entries | ForEach-Object { $_.FullName.Replace('\', '/') })
    Assert-Condition ($entryNames -contains 'AppxManifest.xml') 'MSIX missing AppxManifest.xml.'
    Assert-Condition ($entryNames -contains $exeName) "MSIX missing $exeName."
    Assert-Condition ($entryNames -contains 'Themes/RU_Campus.theme') 'MSIX missing Themes/RU_Campus.theme.'
    foreach ($logoName in $expectedLogos.Keys) {
        Assert-Condition ($entryNames -contains "Assets/$logoName") "MSIX missing Assets/$logoName."
    }
    foreach ($wp in $wallpapers) {
        Assert-Condition ($entryNames -contains "Themes/DesktopBackground/$($wp.Name)") "MSIX missing Themes/DesktopBackground/$($wp.Name)."
    }
    Write-Host "  OK: MSIX entries verified ($($entryNames.Count) total entries):"
    foreach ($e in ($entryNames | Sort-Object)) {
        Write-Host "    - $e"
    }
} finally {
    $zip.Dispose()
}

$msixSizeMB = [Math]::Round((Get-Item $msixPath).Length / 1MB, 2)
Write-Host "  OK: $msixPath ($msixSizeMB MB)"

Write-Host '=== [6/6] Cleaning temporary build files ==='
Remove-Item -Path $stagingDir, $tempWorkDir -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Done! Artifacts written to: $OutputDir"
