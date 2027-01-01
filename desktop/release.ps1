param(
    [Parameter(Mandatory=$true)][string]$Version,
    [Parameter(Mandatory=$true)][string]$Tag,
    [string]$Message = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$mwPath = Join-Path $PSScriptRoot "MainWindow.cs"

$content = Get-Content $mwPath -Raw -Encoding UTF8
$newContent = [regex]::Replace($content, 'public const string AppVersion = "[^"]+";', "public const string AppVersion = `"$Version`";")
if ($newContent -eq $content) { Write-Host "Note: AppVersion unchanged ($Version)" }
else { [System.IO.File]::WriteAllText($mwPath, $newContent, (New-Object System.Text.UTF8Encoding($false))) }

& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot "build_native.ps1")
if ($LASTEXITCODE -ne 0) { throw "Build failed!" }

$desktop = [Environment]::GetFolderPath("Desktop")
Copy-Item (Join-Path $root "kiruyhadraft.exe") (Join-Path $desktop "kiruyhadraft.exe") -Force
Write-Host "Copied kiruyhadraft.exe to $desktop"

Push-Location $root
try {
    git add -A
    $msg = if ($Message) { $Message } else { "Release $Tag" }
    git commit -m $msg
    git tag -a $Tag -m $msg
    git push origin main
    git push origin $Tag
    Write-Host "Pushed $Tag! GitHub Actions will build and publish the Release automatically."
} finally {
    Pop-Location
}
