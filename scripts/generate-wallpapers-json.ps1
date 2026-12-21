<#
.SYNOPSIS
    Generates wallpapers.json from Themes/DesktopBackground/ for silent wallpaper updates.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$wallpapersDir = Join-Path $repoRoot 'Themes\DesktopBackground'
$outPath = Join-Path $repoRoot 'wallpapers.json'

function Get-FriendlyTitle {
    param([string]$FileName)
    $lower = $FileName.ToLowerInvariant()
    if ($lower.Contains('1st_science')) { return 'First Science Building' }
    if ($lower.Contains('main_gate')) { return 'Main Gate (Motihar)' }
    if ($lower.Contains('admin_building_night')) { return 'Administration Building (Night)' }
    if ($lower.Contains('admin_building')) { return 'Administration Building' }
    if ($lower.Contains('shahid_minar')) { return 'Shaheed Minar' }
    if ($lower.Contains('bijoy_71')) { return "Bijoy '71 Hall" }
    $base = [System.IO.Path]::GetFileNameWithoutExtension($FileName)
    $base = $base -replace '^\d+[\s_-]*', ''
    $base = $base -replace '[_-]+', ' '
    $ti = (Get-Culture).TextInfo
    return $ti.ToTitleCase($base.Trim())
}

$files = @(Get-ChildItem -Path $wallpapersDir -File | Where-Object { $_.Extension -match '^\.(jpg|jpeg|png|bmp)$' } | Sort-Object Name)
$items = New-Object System.Collections.Generic.List[object]

foreach ($f in $files) {
    $sha = (Get-FileHash -Path $f.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $items.Add([ordered]@{
        file   = $f.Name
        title  = Get-FriendlyTitle -FileName $f.Name
        size   = $f.Length
        sha256 = $sha
        url    = "https://raw.githubusercontent.com/salimshohan/ru-campus-windows-theme/main/Themes/DesktopBackground/$([Uri]::EscapeDataString($f.Name))"
    })
}

$payload = [ordered]@{
    version    = 1
    updatedUtc = (Get-Date).ToUniversalTime().ToString('yyyy-MM-ddTHH:mm:ssZ')
    wallpapers = $items
}

$json = $payload | ConvertTo-Json -Depth 4
[System.IO.File]::WriteAllText($outPath, $json + "`n", [System.Text.UTF8Encoding]::new($false))
Write-Host "Generated $outPath with $($items.Count) wallpaper(s)."
