# Сборка автономного однофайлового kiruyhadraft.exe (всё вшито внутрь, включая 128 шаблонов героев и иконку)
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wm = "C:\Windows\System32\WinMetadata"
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $PSScriptRoot "DraftDeskApp.cs"
$ico = Join-Path $root "assets\dota.ico"
$out = Join-Path $root "kiruyhadraft.exe"

$refs = @(
  "/r:System.dll",
  "/r:System.Drawing.dll",
  "/r:System.Windows.Forms.dll",
  "/r:System.Web.Extensions.dll",
  "/r:System.Management.dll",
  "/r:$fw\System.Runtime.dll",
  "/r:$fw\System.Runtime.WindowsRuntime.dll",
  "/r:$fw\System.Runtime.InteropServices.WindowsRuntime.dll",
  "/r:$wm\Windows.Foundation.winmd",
  "/r:$wm\Windows.Globalization.winmd",
  "/r:$wm\Windows.Graphics.winmd",
  "/r:$wm\Windows.Media.winmd",
  "/r:$wm\Windows.Storage.winmd"
)

$resFiles = @(
  "index.html",
  "styles.css",
  "app.js",
  "data/generated.js",
  "data/knowledge.js",
  "engine/analyzer.js",
  "assets/dota-logo.svg",
  "assets/dota.ico"
)

$rspPath = Join-Path $env:TEMP "kiruyhadraft_build.rsp"
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("/nologo")
$lines.Add("/target:winexe")
$lines.Add("/optimize+")
$lines.Add("/win32icon:`"$ico`"")
$lines.Add("/out:`"$out`"")
foreach ($r in $refs) { $lines.Add($r) }
foreach ($rel in $resFiles) {
  $full = Join-Path $root ($rel.Replace('/', '\'))
  if (Test-Path $full) {
    $lines.Add("/resource:`"$full`",app/$rel")
  }
}
$tplDir = Join-Path $root "templates"
if (Test-Path $tplDir) {
  Get-ChildItem $tplDir -Filter "*.png" | ForEach-Object {
    $lines.Add("/resource:`"$($_.FullName)`",app/templates/$($_.Name)")
  }
}
$lines.Add("`"$src`"")
[System.IO.File]::WriteAllLines($rspPath, $lines, [System.Text.Encoding]::UTF8)

& $csc "@$rspPath"
$code = $LASTEXITCODE
Remove-Item $rspPath -ErrorAction SilentlyContinue
if ($code -eq 0) {
  Write-Host ("OK: {0} ({1} bytes)" -f $out, (Get-Item $out).Length)
} else {
  exit $code
}
