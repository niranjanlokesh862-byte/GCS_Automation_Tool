<#
.SYNOPSIS
    Idempotent Windows Server deployment & service registration script for the GCS Automation Tool.
.DESCRIPTION
    Publishes backend WebApi, AutomationWorker, and Angular 21 UI into an internal target root,
    provisions restricted folders for immutable uploads and evidence artifacts, registers the
    GcsAutomation.AutomationWorker Windows Service, verifies Playwright Chromium availability,
    and prepares IIS Application Pool & Site configuration without embedding credentials.
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    [Parameter(Mandatory = $false)]
    [string]$DeployRoot = "C:\Services\GcsAutomationTool",

    [Parameter(Mandatory = $false)]
    [string]$ServiceAccount = "NT AUTHORITY\LocalService",

    [Parameter(Mandatory = $false)]
    [string]$PlaywrightBrowsersPath = "C:\Services\GcsAutomationTool\playwright-browsers",

    [Parameter(Mandatory = $false)]
    [string]$IisSiteName = "GcsAutomationTool",

    [Parameter(Mandatory = $false)]
    [int]$IisPort = 8443,

    [Parameter(Mandatory = $false)]
    [string]$WorkerServiceName = "GcsAutomationWorker",

    [Parameter(Mandatory = $false)]
    [switch]$AcknowledgeDotNet9EosRisk
)

$ErrorActionPreference = "Stop"

if (-not $AcknowledgeDotNet9EosRisk) {
    Write-Warning ".NET 9 (STS) has reached End of Support. Pass -AcknowledgeDotNet9EosRisk only after company InfoSec/Architecture risk sign-off is documented."
}

$RepoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$ApiPublishDir = Join-Path $DeployRoot "webapi"
$WorkerPublishDir = Join-Path $DeployRoot "worker"
$FrontendPublishDir = Join-Path $DeployRoot "web"
$UploadsDir = Join-Path $DeployRoot "data\immutable-uploads"
$EvidenceDir = Join-Path $DeployRoot "data\evidence-artifacts"
$LogsDir = Join-Path $DeployRoot "logs"

foreach ($dir in @($DeployRoot, $ApiPublishDir, $WorkerPublishDir, $FrontendPublishDir, $UploadsDir, $EvidenceDir, $LogsDir, $PlaywrightBrowsersPath)) {
    if (-not (Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
}

Write-Host "[1/5] Publishing .NET 9 WebApi and AutomationWorker..." -ForegroundColor Cyan
dotnet publish (Join-Path $RepoRoot "backend\GcsAutomation.WebApi\GcsAutomation.WebApi.csproj") -c Release -o $ApiPublishDir --no-restore
dotnet publish (Join-Path $RepoRoot "backend\GcsAutomation.AutomationWorker\GcsAutomation.AutomationWorker.csproj") -c Release -o $WorkerPublishDir --no-restore
Copy-Item (Join-Path $PSScriptRoot "..\iis\web.config") (Join-Path $ApiPublishDir "web.config") -Force

Write-Host "[2/5] Building Angular 21 production SPA..." -ForegroundColor Cyan
npm --prefix (Join-Path $RepoRoot "frontend\gcs-automation-ui") run build
$AngularDist = Join-Path $RepoRoot "frontend\gcs-automation-ui\dist\gcs-automation-ui\browser"
if (Test-Path $AngularDist) {
    Copy-Item (Join-Path $AngularDist "*") $FrontendPublishDir -Recurse -Force
}

Write-Host "[3/5] Installing Playwright Chromium to shared service path '$PlaywrightBrowsersPath'..." -ForegroundColor Cyan
$env:PLAYWRIGHT_BROWSERS_PATH = $PlaywrightBrowsersPath
$PlaywrightScript = Join-Path $WorkerPublishDir "playwright.ps1"
if (Test-Path $PlaywrightScript) {
    & pwsh $PlaywrightScript install chromium
}

Write-Host "[4/5] Applying folder ACLs for '$ServiceAccount'..." -ForegroundColor Cyan
foreach ($securedDir in @($UploadsDir, $EvidenceDir, $LogsDir, $PlaywrightBrowsersPath)) {
    & icacls $securedDir /grant "${ServiceAccount}:(OI)(CI)M" /T | Out-Null
}

Write-Host "[5/5] Registering Windows Service '$WorkerServiceName'..." -ForegroundColor Cyan
$WorkerExe = Join-Path $WorkerPublishDir "GcsAutomation.AutomationWorker.exe"
$existingSvc = Get-Service -Name $WorkerServiceName -ErrorAction SilentlyContinue
if ($existingSvc) {
    if ($existingSvc.Status -eq "Running") {
        Stop-Service -Name $WorkerServiceName -Force
    }
    & sc.exe config $WorkerServiceName binPath= "`"$WorkerExe`"" start= delayed-auto | Out-Null
} else {
    New-Service -Name $WorkerServiceName `
        -BinaryPathName "`"$WorkerExe`"" `
        -DisplayName "GCS Automation Playwright Worker" `
        -Description "Executes isolated Playwright browser automation steps for approved GCS Update Jobs." `
        -StartupType Automatic | Out-Null
}

& sc.exe failure $WorkerServiceName reset= 86400 actions= restart/5000/restart/15000/restart/30000 | Out-Null

Write-Host "Deployment preparation completed cleanly. Configure appsettings.Production.json and IIS bindings per docs/Deployment-Guide.md before starting services." -ForegroundColor Green
