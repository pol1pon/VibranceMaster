$ErrorActionPreference = "Stop"

$projectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$outDir = Join-Path $projectDir "bin\Release"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$outExe = Join-Path $outDir "VibranceMaster.exe"
$fwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpfDir = Join-Path $fwDir "WPF"
$csc = Join-Path $fwDir "csc.exe"

if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$sources = @(
    (Join-Path $projectDir "Program.cs"),
    (Join-Path $projectDir "Models\AppSettings.cs"),
    (Join-Path $projectDir "Gpu\DisplayDevice.cs"),
    (Join-Path $projectDir "Gpu\NvidiaVibranceBackend.cs"),
    (Join-Path $projectDir "Gpu\AmdVibranceBackend.cs"),
    (Join-Path $projectDir "Gpu\GammaRampController.cs"),
    (Join-Path $projectDir "Gpu\VibranceManager.cs"),
    (Join-Path $projectDir "Services\WindowMonitorService.cs"),
    (Join-Path $projectDir "Services\AutoStartService.cs"),
    (Join-Path $projectDir "Services\TrayIconService.cs"),
    (Join-Path $projectDir "Services\Localization.cs"),
    (Join-Path $projectDir "Services\UpdateCheckerService.cs"),
    (Join-Path $projectDir "UI\Theme.cs"),
    (Join-Path $projectDir "UI\ProcessPickerWindow.cs"),
    (Join-Path $projectDir "UI\MainWindow.cs")
)

$refs = @(
    "$fwDir\System.dll",
    "$fwDir\System.Core.dll",
    "$fwDir\System.Drawing.dll",
    "$fwDir\System.Runtime.Serialization.dll",
    "$fwDir\System.Windows.Forms.dll",
    "$fwDir\System.Xaml.dll",
    "$fwDir\System.Xml.dll",
    "$wpfDir\WindowsBase.dll",
    "$wpfDir\PresentationCore.dll",
    "$wpfDir\PresentationFramework.dll"
)

$iconPath = Join-Path $projectDir "Assets\app.ico"
$manifestPath = Join-Path $projectDir "Assets\app.manifest"

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/out:$outExe"
)

if (Test-Path $iconPath) {
    $argsList += "/win32icon:$iconPath"
}

if (Test-Path $manifestPath) {
    $argsList += "/win32manifest:$manifestPath"
}

foreach ($r in $refs) {
    $argsList += "/r:$r"
}
$argsList += $sources

Write-Host "Building VibranceMaster.exe..." -ForegroundColor Cyan
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

$sizeKb = [Math]::Round((Get-Item $outExe).Length / 1KB, 1)
Write-Host "Build succeeded: $outExe ($sizeKb KB)" -ForegroundColor Green
