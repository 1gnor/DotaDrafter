# Сборка 100% нативного автономного WPF-приложения DotaDrafter.exe (без браузера, без HTML/JS, без локального сервера!)
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fw\WPF"
$wm = "C:\Windows\System32\WinMetadata"
$root = Split-Path -Parent $PSScriptRoot
$ico = Join-Path $root "assets\dota.ico"
$logoPng = Join-Path $root "assets\dotadrafter-logo.png"
$out = Join-Path $root "DotaDrafter.exe"

$refs = @(
  "/lib:$fw",
  "/lib:$wpf",
  "/lib:$wm",
  "/r:System.dll",
  "/r:System.Core.dll",
  "/r:System.Drawing.dll",
  "/r:System.Security.dll",
  "/r:System.Windows.Forms.dll",
  "/r:System.Web.Extensions.dll",
  "/r:System.Xaml.dll",
  "/r:WindowsBase.dll",
  "/r:PresentationCore.dll",
  "/r:PresentationFramework.dll",
  "/r:System.Runtime.dll",
  "/r:System.Runtime.WindowsRuntime.dll",
  "/r:System.Runtime.InteropServices.WindowsRuntime.dll",
  "/r:Windows.Foundation.winmd",
  "/r:Windows.Globalization.winmd",
  "/r:Windows.Graphics.winmd",
  "/r:Windows.Media.winmd",
  "/r:Windows.Storage.winmd"
)

$sources = @(
  (Join-Path $PSScriptRoot "Scanner.cs"),
  (Join-Path $PSScriptRoot "Engine.cs"),
  (Join-Path $PSScriptRoot "Updater.cs"),
  (Join-Path $PSScriptRoot "CloudSync.cs"),
  (Join-Path $PSScriptRoot "CaptainsMode.cs"),
  (Join-Path $PSScriptRoot "RuinerAnalyzer.cs"),
  (Join-Path $PSScriptRoot "MainWindow.cs")
)

$rspPath = Join-Path $env:TEMP "dotadrafter_native_build.rsp"
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("/nologo")
$lines.Add("/target:winexe")
$lines.Add("/optimize+")
$lines.Add("/win32icon:`"$ico`"")
$lines.Add("/out:`"$out`"")
foreach ($r in $refs) { $lines.Add($r) }

$lines.Add("/resource:`"$(Join-Path $root 'data\native_data.json')`",app/data/native_data.json")
$lines.Add("/resource:`"$ico`",app/assets/dota.ico")
if (Test-Path $logoPng) { $lines.Add("/resource:`"$logoPng`",app/assets/dotadrafter-logo.png") }

$tplDir = Join-Path $root "templates"
if (Test-Path $tplDir) {
  Get-ChildItem $tplDir -Filter "*.png" | ForEach-Object {
    $lines.Add("/resource:`"$($_.FullName)`",app/templates/$($_.Name)")
  }
}

$altTplDir = Join-Path $root "templates_alt"
if (Test-Path $altTplDir) {
  Get-ChildItem $altTplDir -Filter "*.png" | ForEach-Object {
    $lines.Add("/resource:`"$($_.FullName)`",app/templates_alt/$($_.Name)")
  }
}

foreach ($s in $sources) { $lines.Add("`"$s`"") }
[System.IO.File]::WriteAllLines($rspPath, $lines, [System.Text.Encoding]::UTF8)

& $csc "@$rspPath"
$code = $LASTEXITCODE
Remove-Item $rspPath -ErrorAction SilentlyContinue
if ($code -eq 0) {
  Write-Host ("OK: {0} ({1} bytes, {2:N2} MB)" -f $out, (Get-Item $out).Length, ((Get-Item $out).Length / 1MB))
} else {
  exit $code
}
