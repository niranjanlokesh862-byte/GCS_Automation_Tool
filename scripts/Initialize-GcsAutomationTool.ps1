<#
.SYNOPSIS
    Idempotent enterprise solution scaffolding script for the GCS Automation Tool.

.DESCRIPTION
    Creates the complete Angular 21 + .NET 9 solution structure, project references,
    domain and feature folder skeletons, documentation placeholders, initial database
    configuration template, package restore, build, and baseline test verification.

    Strictly avoids hardcoded credentials, business constants, customer data, or
    overwriting existing project files.

.PARAMETER SolutionRoot
    Root directory for the solution. Defaults to the parent of the scripts folder.

.PARAMETER SolutionName
    Name of the .NET solution file (without .sln). Defaults to 'GCS-Automation-Tool'.

.PARAMETER DryRun
    Logs all actions that would be performed without modifying files or running commands.

.PARAMETER SkipTests
    Skips running baseline dotnet test at the end of initialization.

.EXAMPLE
    .\scripts\Initialize-GcsAutomationTool.ps1
    .\scripts\Initialize-GcsAutomationTool.ps1 -DryRun
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $false)]
    [string]$SolutionRoot = "",

    [Parameter(Mandatory = $false)]
    [string]$SolutionName = "GCS-Automation-Tool",

    [Parameter(Mandatory = $false)]
    [switch]$DryRun,

    [Parameter(Mandatory = $false)]
    [switch]$SkipTests
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($SolutionRoot)) {
    $scriptDir = if (-not [string]::IsNullOrWhiteSpace($PSScriptRoot)) { $PSScriptRoot } else { Split-Path -Parent $MyInvocation.MyCommand.Path }
    $SolutionRoot = Split-Path -Parent $scriptDir
}

# ---------------------------------------------------------------------------
# Logging Helpers
# ---------------------------------------------------------------------------
$LogsDir = Join-Path $SolutionRoot "logs"
$Timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$LogFile = Join-Path $LogsDir "initialize-$Timestamp.log"

if (-not $DryRun) {
    if (-not (Test-Path $LogsDir)) {
        New-Item -ItemType Directory -Path $LogsDir -Force | Out-Null
    }
}

function Write-Log {
    param(
        [Parameter(Mandatory = $true)][string]$Message,
        [ValidateSet("INFO", "WARN", "ERROR", "DRYRUN", "SUCCESS")]
        [string]$Level = "INFO"
    )
    $line = "[{0}] [{1}] {2}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $Level, $Message
    Write-Host $line
    if (-not $DryRun -and (Test-Path $LogsDir)) {
        Add-Content -Path $LogFile -Value $line -Encoding UTF8
    }
}

function Invoke-CheckedCommand {
    param(
        [Parameter(Mandatory = $true)][string]$Description,
        [Parameter(Mandatory = $true)][string]$Executable,
        [Parameter(Mandatory = $false)][string[]]$Arguments = @(),
        [Parameter(Mandatory = $false)][string]$WorkingDirectory = $SolutionRoot
    )

    $displayCmd = "$Executable $($Arguments -join ' ')"
    if ($DryRun) {
        Write-Log "Would run ($Description): $displayCmd [in $WorkingDirectory]" "DRYRUN"
        return
    }

    Write-Log "Running ($Description): $displayCmd" "INFO"
    Push-Location $WorkingDirectory
    try {
        & $Executable @Arguments
        $exitCode = $LASTEXITCODE
        if ($exitCode -ne 0) {
            throw "Command failed with exit code ${exitCode}: $displayCmd"
        }
    }
    catch {
        Write-Log "FAILED ($Description): $displayCmd" "ERROR"
        Write-Log "Error Details: $($_.Exception.Message)" "ERROR"
        throw
    }
    finally {
        Pop-Location
    }
}

function Ensure-Directory {
    param([Parameter(Mandatory = $true)][string]$Path)
    if (Test-Path $Path) {
        Write-Log "Directory exists (skipped): $Path" "INFO"
        return
    }
    if ($DryRun) {
        Write-Log "Would create directory: $Path" "DRYRUN"
        return
    }
    New-Item -ItemType Directory -Path $Path -Force | Out-Null
    Write-Log "Created directory: $Path" "INFO"
}

function Ensure-File {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Content
    )
    if (Test-Path $Path) {
        Write-Log "File exists (preserved): $Path" "INFO"
        return
    }
    $parent = Split-Path -Parent $Path
    if (-not $DryRun -and -not (Test-Path $parent)) {
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
    }
    if ($DryRun) {
        Write-Log "Would create file: $Path" "DRYRUN"
        return
    }
    Set-Content -Path $Path -Value $Content -Encoding UTF8
    Write-Log "Created file: $Path" "INFO"
}

# ---------------------------------------------------------------------------
# Step 1-4: Prerequisites Check
# ---------------------------------------------------------------------------
Write-Log "=== GCS Automation Tool Initialization Started ===" "INFO"
Write-Log "SolutionRoot: $SolutionRoot | DryRun: $DryRun" "INFO"

try {
    # 1. Check .NET 9 SDK
    $dotnetSdks = & dotnet --list-sdks 2>$null
    if ($LASTEXITCODE -ne 0 -or -not ($dotnetSdks | Where-Object { $_ -match "^9\." })) {
        throw ".NET 9 SDK (9.x) is required but was not detected in 'dotnet --list-sdks'."
    }
    $dotnet9Version = ($dotnetSdks | Where-Object { $_ -match "^9\." } | Select-Object -First 1)
    Write-Log "Verified .NET 9 SDK: $dotnet9Version" "SUCCESS"

    # 2. Check Node.js and npm
    $nodeVersion = (& node -v 2>$null).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($nodeVersion)) {
        throw "Node.js is required but was not found on PATH."
    }
    $npmVersion = (& npm -v 2>$null).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($npmVersion)) {
        throw "npm is required but was not found on PATH."
    }
    Write-Log "Verified Node.js $nodeVersion and npm $npmVersion" "SUCCESS"

    # 3. Check Angular CLI compatibility with Angular 21
    $globalNgOutput = (& ng version 2>$null) -join "`n"
    if ($globalNgOutput -match "Angular CLI\s*:\s*(\d+)\.") {
        $globalMajor = [int]$Matches[1]
        if ($globalMajor -ne 21) {
            Write-Log "Global Angular CLI major version is $globalMajor. Script will enforce '@angular/cli@21' via npx to guarantee Angular 21." "WARN"
        } else {
            Write-Log "Verified global Angular CLI v21." "SUCCESS"
        }
    } else {
        Write-Log "Global Angular CLI not detected; script will use 'npx --yes @angular/cli@21'." "INFO"
    }

    # 4. Check Git availability
    $gitVersion = (& git --version 2>$null).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($gitVersion)) {
        throw "Git is required but was not found on PATH."
    }
    Write-Log "Verified $gitVersion" "SUCCESS"

    # -----------------------------------------------------------------------
    # Step 5: Create Solution Directory & .NET Solution
    # -----------------------------------------------------------------------
    Ensure-Directory -Path $SolutionRoot

    $backendRoot = Join-Path $SolutionRoot "backend"
    $frontendRoot = Join-Path $SolutionRoot "frontend"
    $testsRoot = Join-Path $SolutionRoot "tests"
    $databaseRoot = Join-Path $SolutionRoot "database"
    $docsRoot = Join-Path $SolutionRoot "docs"

    Ensure-Directory -Path $backendRoot
    Ensure-Directory -Path $frontendRoot
    Ensure-Directory -Path $testsRoot
    Ensure-Directory -Path $databaseRoot
    Ensure-Directory -Path $docsRoot

    $slnPath = Join-Path $SolutionRoot "$SolutionName.sln"
    if (-not (Test-Path $slnPath)) {
        Invoke-CheckedCommand -Description "Create .NET solution" -Executable "dotnet" -Arguments @("new", "sln", "--name", $SolutionName, "--output", $SolutionRoot)
    } else {
        Write-Log "Solution already exists (preserved): $slnPath" "INFO"
    }

    # -----------------------------------------------------------------------
    # Step 7: Create Backend Projects (.NET 9)
    # -----------------------------------------------------------------------
    $backendProjects = @(
        @{ Name = "GcsAutomation.Domain"; Template = "classlib" },
        @{ Name = "GcsAutomation.Application"; Template = "classlib" },
        @{ Name = "GcsAutomation.Infrastructure"; Template = "classlib" },
        @{ Name = "GcsAutomation.WebApi"; Template = "webapi" },
        @{ Name = "GcsAutomation.AutomationWorker"; Template = "worker" }
    )

    foreach ($proj in $backendProjects) {
        $projDir = Join-Path $backendRoot $proj.Name
        $csproj = Join-Path $projDir "$($proj.Name).csproj"
        if (-not (Test-Path $csproj)) {
            $args = @("new", $proj.Template, "--name", $proj.Name, "--output", $projDir, "--framework", "net9.0")
            if ($proj.Template -eq "webapi") {
                $args += "--use-controllers"
            }
            Invoke-CheckedCommand -Description "Create backend project $($proj.Name)" -Executable "dotnet" -Arguments $args
        } else {
            Write-Log "Project already exists (preserved): $csproj" "INFO"
        }
        Invoke-CheckedCommand -Description "Add $($proj.Name) to solution" -Executable "dotnet" -Arguments @("sln", $slnPath, "add", $csproj, "--solution-folder", "backend")
    }

    # -----------------------------------------------------------------------
    # Step 8: Create Test Projects (.NET 9)
    # -----------------------------------------------------------------------
    $testProjects = @(
        "GcsAutomation.UnitTests",
        "GcsAutomation.IntegrationTests",
        "GcsAutomation.ArchitectureTests",
        "GcsAutomation.AutomationTests"
    )

    foreach ($testProj in $testProjects) {
        $projDir = Join-Path $testsRoot $testProj
        $csproj = Join-Path $projDir "$testProj.csproj"
        if (-not (Test-Path $csproj)) {
            Invoke-CheckedCommand -Description "Create test project $testProj" -Executable "dotnet" -Arguments @("new", "xunit", "--name", $testProj, "--output", $projDir, "--framework", "net9.0")
        } else {
            Write-Log "Test project already exists (preserved): $csproj" "INFO"
        }
        Invoke-CheckedCommand -Description "Add $testProj to solution" -Executable "dotnet" -Arguments @("sln", $slnPath, "add", $csproj, "--solution-folder", "tests")
    }

    # -----------------------------------------------------------------------
    # Step 9: Add Project References (Clean Architecture)
    # -----------------------------------------------------------------------
    $domainCsproj = Join-Path $backendRoot "GcsAutomation.Domain\GcsAutomation.Domain.csproj"
    $appCsproj = Join-Path $backendRoot "GcsAutomation.Application\GcsAutomation.Application.csproj"
    $infraCsproj = Join-Path $backendRoot "GcsAutomation.Infrastructure\GcsAutomation.Infrastructure.csproj"
    $webApiCsproj = Join-Path $backendRoot "GcsAutomation.WebApi\GcsAutomation.WebApi.csproj"
    $workerCsproj = Join-Path $backendRoot "GcsAutomation.AutomationWorker\GcsAutomation.AutomationWorker.csproj"

    $unitTestCsproj = Join-Path $testsRoot "GcsAutomation.UnitTests\GcsAutomation.UnitTests.csproj"
    $intTestCsproj = Join-Path $testsRoot "GcsAutomation.IntegrationTests\GcsAutomation.IntegrationTests.csproj"
    $archTestCsproj = Join-Path $testsRoot "GcsAutomation.ArchitectureTests\GcsAutomation.ArchitectureTests.csproj"
    $autoTestCsproj = Join-Path $testsRoot "GcsAutomation.AutomationTests\GcsAutomation.AutomationTests.csproj"

    $refPairs = @(
        @($appCsproj, $domainCsproj),
        @($infraCsproj, $appCsproj),
        @($infraCsproj, $domainCsproj),
        @($webApiCsproj, $appCsproj),
        @($webApiCsproj, $infraCsproj),
        @($workerCsproj, $appCsproj),
        @($workerCsproj, $infraCsproj),
        @($unitTestCsproj, $domainCsproj),
        @($unitTestCsproj, $appCsproj),
        @($intTestCsproj, $webApiCsproj),
        @($intTestCsproj, $infraCsproj),
        @($archTestCsproj, $domainCsproj),
        @($archTestCsproj, $appCsproj),
        @($archTestCsproj, $infraCsproj),
        @($archTestCsproj, $webApiCsproj),
        @($archTestCsproj, $workerCsproj),
        @($autoTestCsproj, $workerCsproj)
    )

    foreach ($pair in $refPairs) {
        Invoke-CheckedCommand -Description "Add reference $(Split-Path -Leaf $pair[1]) -> $(Split-Path -Leaf $pair[0])" `
            -Executable "dotnet" -Arguments @("add", $pair[0], "reference", $pair[1])
    }

    # -----------------------------------------------------------------------
    # Step 10: Create Angular 21 Application
    # -----------------------------------------------------------------------
    $angularAppDir = Join-Path $frontendRoot "gcs-automation-ui"
    $angularPackageJson = Join-Path $angularAppDir "package.json"

    if (-not (Test-Path $angularPackageJson)) {
        $env:NG_CLI_ANALYTICS = "false"
        Invoke-CheckedCommand -Description "Create Angular 21 application (gcs-automation-ui)" `
            -Executable "npx" `
            -Arguments @("--yes", "@angular/cli@21", "new", "gcs-automation-ui", "--defaults", "--interactive=false", "--routing", "--style=scss", "--strict", "--ssr=false", "--skip-git", "--skip-install") `
            -WorkingDirectory $frontendRoot
    } else {
        Write-Log "Angular application already exists (preserved): $angularAppDir" "INFO"
    }

    # -----------------------------------------------------------------------
    # Step 11: Create Required Feature & Domain Folders
    # -----------------------------------------------------------------------
    $angularFeatures = @(
        "core", "shared", "dashboard", "update-jobs", "ticket-analysis",
        "tracker-management", "region-management", "studio-connection",
        "pre-check", "template-backup", "subformat-resync", "rule-group-resync",
        "japan-workflow", "approvals", "evidence", "reports", "administration"
    )
    $ngAppSrc = Join-Path $angularAppDir "src\app"
    foreach ($feature in $angularFeatures) {
        Ensure-Directory -Path (Join-Path $ngAppSrc $feature)
    }

    $backendDomains = @(
        "Customers", "UpdateJobs", "Tickets", "Trackers", "Regions",
        "StudioSessions", "PreChecks", "Backups", "SubformatResync",
        "RuleGroupResync", "JapanWorkflow", "Approvals", "Evidence",
        "Audit", "Reports"
    )
    foreach ($proj in @("GcsAutomation.Domain", "GcsAutomation.Application", "GcsAutomation.Infrastructure")) {
        foreach ($domain in $backendDomains) {
            Ensure-Directory -Path (Join-Path (Join-Path $backendRoot $proj) $domain)
        }
    }

    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.WebApi\Controllers")
    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.WebApi\Hubs")
    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.WebApi\Middleware")
    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.WebApi\Configuration")

    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.AutomationWorker\Workers")
    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.AutomationWorker\PageObjects")
    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.AutomationWorker\Orchestration")
    Ensure-Directory -Path (Join-Path $backendRoot "GcsAutomation.AutomationWorker\Services")

    foreach ($dbSub in @("migrations", "schema", "seed")) {
        Ensure-Directory -Path (Join-Path $databaseRoot $dbSub)
    }

    # -----------------------------------------------------------------------
    # Step 12: Create Documentation Placeholders (Preserving Existing Docs)
    # -----------------------------------------------------------------------
    $docPlaceholders = @(
        "Business-Workflow-Analysis.md",
        "Requirements-Specification.md",
        "Architecture.md",
        "Business-Rules.md",
        "Tracker-Data-Dictionary.md",
        "Studio-Navigation-Mapping.md",
        "Security-Requirements.md",
        "API-Documentation.md",
        "Implementation-Plan.md",
        "Implementation-Status.md",
        "Open-Questions.md",
        "Test-Plan.md"
    )
    foreach ($doc in $docPlaceholders) {
        $docPath = Join-Path $docsRoot $doc
        $title = ($doc -replace "\.md$", "") -replace "-", " "
        Ensure-File -Path $docPath -Content "# $title`n`n> Placeholder created by Initialize-GcsAutomationTool.ps1. Populate in the corresponding implementation phase.`n"
    }

    # -----------------------------------------------------------------------
    # Step 13: Create Initial Database Configuration Template (No Secrets)
    # -----------------------------------------------------------------------
    $dbConfigTemplate = @'
{
  "ConnectionStrings": {
    "GcsAutomationDb": "Server=<COMPANY_SQL_SERVER>;Database=<GCS_AUTOMATION_DB>;Trusted_Connection=True;Encrypt=True;TrustServerCertificate=False;"
  },
  "Authentication": {
    "Provider": "<COMPANY_APPROVED_IDP>",
    "Authority": "<COMPANY_IDP_AUTHORITY_URL>",
    "Audience": "<COMPANY_API_AUDIENCE>"
  },
  "StudioSecurity": {
    "AllowedHostPatterns": [],
    "AllowApprovedPrivateAddresses": true,
    "RejectUnlistedDestinations": true
  },
  "Storage": {
    "ImmutableUploadsRoot": "<COMPANY_SECURE_UPLOADS_PATH>",
    "EvidenceArtifactsRoot": "<COMPANY_SECURE_EVIDENCE_PATH>",
    "MalwareScannerEndpoint": "<COMPANY_MALWARE_SCANNER_ENDPOINT>"
  },
  "WorkflowPolicy": {
    "RequireExplicitJapanApproval": true,
    "AllowAutoForceResync": false,
    "MaxActiveJobsPerEnvironment": 1
  }
}
'@
    Ensure-File -Path (Join-Path $backendRoot "GcsAutomation.WebApi\Configuration\appsettings.Template.json") -Content $dbConfigTemplate
    Ensure-File -Path (Join-Path $databaseRoot "schema\README.md") -Content "# Database Schema`n`nEF Core 9 migrations and SQL scripts will be maintained here. Never store Studio passwords, OTPs, cookies, or tokens.`n"

    # -----------------------------------------------------------------------
    # Step 14 & 15: Restore .NET Packages & Install Frontend Dependencies
    # -----------------------------------------------------------------------
    Invoke-CheckedCommand -Description "Restore .NET solution packages" -Executable "dotnet" -Arguments @("restore", $slnPath)

    if (-not (Test-Path (Join-Path $angularAppDir "node_modules"))) {
        Invoke-CheckedCommand -Description "Install Angular 21 npm dependencies" -Executable "npm" -Arguments @("install") -WorkingDirectory $angularAppDir
    } else {
        Write-Log "Frontend node_modules exists (skipped npm install)." "INFO"
    }

    # -----------------------------------------------------------------------
    # Step 16: Build Solution & Frontend
    # -----------------------------------------------------------------------
    Invoke-CheckedCommand -Description "Build .NET 9 solution" -Executable "dotnet" -Arguments @("build", $slnPath, "--no-restore", "--configuration", "Release")
    Invoke-CheckedCommand -Description "Build Angular 21 frontend" -Executable "npm" -Arguments @("run", "build") -WorkingDirectory $angularAppDir

    # -----------------------------------------------------------------------
    # Step 17: Run Baseline Tests
    # -----------------------------------------------------------------------
    if (-not $SkipTests) {
        Invoke-CheckedCommand -Description "Run baseline .NET tests" -Executable "dotnet" -Arguments @("test", $slnPath, "--no-build", "--configuration", "Release")
    } else {
        Write-Log "Baseline tests skipped via -SkipTests switch." "WARN"
    }

    # -----------------------------------------------------------------------
    # Step 18: Completion Report
    # -----------------------------------------------------------------------
    Write-Log "============================================================" "SUCCESS"
    Write-Log "GCS Automation Tool Initialization Completed Successfully!" "SUCCESS"
    Write-Log "Solution File : $slnPath" "INFO"
    Write-Log "Frontend Path : $angularAppDir" "INFO"
    Write-Log "Docs Path     : $docsRoot" "INFO"
    Write-Log "Log File      : $LogFile" "INFO"
    Write-Log "Reminder      : Review appsettings.Template.json and Open-Questions.md before Phase 1 coding." "WARN"
    Write-Log "============================================================" "SUCCESS"
}
catch {
    Write-Log "Initialization aborted due to error: $($_.Exception.Message)" "ERROR"
    exit 1
}
