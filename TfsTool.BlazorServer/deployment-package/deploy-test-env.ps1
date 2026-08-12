<#
.SYNOPSIS
    TfsTool Test Environment Deployment Script (Run on test machine)
.DESCRIPTION
    Pull Docker images from internal registry, configure TfsService Windows Service, start all container services.
.PARAMETER TfsServiceHost
    TfsService host address. Default: host.docker.internal (local machine)
.PARAMETER TfsServiceBinPath
    Full path to TfsService.exe. Default: .\TfsTool.TfsService\TfsTool.TfsService.exe
.PARAMETER ServiceAccount
    Windows Service logon account (domain format: DOMAIN\username). Interactive prompt if not specified.
.PARAMETER ServicePassword
    Windows Service logon password. Interactive prompt if not specified.
.PARAMETER Registry
    Internal Docker registry address. Default: 10.10.11.194:1000
.PARAMETER SkipTfsService
    Skip TfsService configuration (if already configured)
.PARAMETER SkipPull
    Skip Docker image pulling (if already pulled)
.EXAMPLE
    .\deploy-test-env.ps1
    .\deploy-test-env.ps1 -TfsServiceHost "10.10.10.100"
    .\deploy-test-env.ps1 -ServiceAccount "CORP\deployuser" -ServicePassword "xxx"
    .\deploy-test-env.ps1 -SkipTfsService
    .\deploy-test-env.ps1 -Registry "10.10.11.194:1000"
#>
param(
    [string]$TfsServiceHost = "host.docker.internal",
    [string]$TfsServiceBinPath = "",
    [string]$ServiceAccount = "",
    [string]$ServicePassword = "",
    [string]$Registry = "10.10.11.194:1000",
    [switch]$SkipTfsService,
    [switch]$SkipPull
)

$ErrorActionPreference = "Stop"
$DeployDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$ServiceName = "TfsTool.TfsService"
$ServiceDisplayName = "TfsTool TFS Operation Service"

# Check for Administrator privileges
$isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host ""
    Write-Host "[ERROR] This script requires Administrator privileges!" -ForegroundColor Red
    Write-Host "Please right-click PowerShell and select 'Run as Administrator', then run this script again." -ForegroundColor Yellow
    Write-Host ""
    exit 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  TfsTool Test Environment Deployment" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Deploy directory: $DeployDir" -ForegroundColor Gray
Write-Host "TfsService address: $TfsServiceHost :9001" -ForegroundColor Gray
Write-Host "Docker registry: $Registry" -ForegroundColor Gray
Write-Host ""

# ---------- 1. Pull Docker Images from Registry ----------
if (-not $SkipPull) {
    Write-Host "[1/4] Pulling Docker images from registry..." -ForegroundColor Green

    $imagesToPull = @(
        "$Registry/tfstool/api-service:latest",
        "$Registry/tfstool/web-frontend:latest",
        "$Registry/tfstool/angular-frontend:latest",
        "$Registry/tfstool/mcp-service:latest"
    )

    foreach ($img in $imagesToPull) {
        Write-Host "  Pulling $img..." -ForegroundColor Gray
        cmd /c "docker pull `"$img`" 2>&1" | ForEach-Object { Write-Host "    $_" }
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  [ERROR] Failed to pull $img" -ForegroundColor Red
            exit 1
        }
    }
} else {
    Write-Host "[1/4] Skipping Docker image pull" -ForegroundColor Yellow
}

# ---------- 2. Configure TfsService ----------
if (-not $SkipTfsService) {
    Write-Host "[2/4] Configuring TfsService Windows Service..." -ForegroundColor Green

    # Determine TfsService.exe path
    if (-not $TfsServiceBinPath) {
        $TfsServiceBinPath = Join-Path $DeployDir "TfsTool.TfsService\TfsTool.TfsService.exe"
    }

    if (-not (Test-Path $TfsServiceBinPath)) {
        Write-Host "  [ERROR] TfsService.exe not found: $TfsServiceBinPath" -ForegroundColor Red
        Write-Host "  Please ensure TfsTool.TfsService folder is copied to deployment package" -ForegroundColor Red
        exit 1
    }

    # Check if service already exists
    $existingService = Get-Service -Name $ServiceName -ErrorAction SilentlyContinue
    if ($existingService) {
        Write-Host "  Service already exists, stopping and removing old service..." -ForegroundColor Yellow
        sc.exe stop $ServiceName 2>&1 | Out-Null
        Start-Sleep -Seconds 2
        sc.exe delete $ServiceName 2>&1 | Out-Null
        Start-Sleep -Seconds 1
    }

    # Configure URL reservation
    Write-Host "  Configuring URL reservation (port 9001)..." -ForegroundColor Gray
    netsh http add urlacl url=http://+:9001/ user=Everyone 2>&1 | Out-Null

    # Create service
    Write-Host "  Creating Windows Service..." -ForegroundColor Gray
    $createResult = sc.exe create $ServiceName binPath= "`"$TfsServiceBinPath`"" start= auto DisplayName= "`"$ServiceDisplayName`"" 2>&1
    Write-Host "  sc.exe create result: $createResult" -ForegroundColor Gray
    if ($LASTEXITCODE -ne 0) {
        Write-Host "  [ERROR] Failed to create service. Output: $createResult" -ForegroundColor Red
        Write-Host "  Hint: Make sure you run this script as Administrator" -ForegroundColor Yellow
        exit 1
    }

    # Configure logon account (optional - only needed for accessing other Windows auth resources)
    if (-not $ServiceAccount) {
        Write-Host ""
        Write-Host "  ==========================================" -ForegroundColor Yellow
        Write-Host "  Service logon account (optional)" -ForegroundColor Yellow
        Write-Host "  TFS auth is handled by DPAPI credentials." -ForegroundColor Yellow
        Write-Host "  Only set a domain account if the service needs" -ForegroundColor Yellow
        Write-Host "  access to other Windows auth network resources." -ForegroundColor Yellow
        Write-Host "  (Press Enter to skip, service runs as Local System)" -ForegroundColor Yellow
        Write-Host "  ==========================================" -ForegroundColor Yellow
        $ServiceAccount = Read-Host "  Domain account (e.g., CORP\username)"
    }

    if ($ServiceAccount) {
        if (-not $ServicePassword) {
            $securePwd = Read-Host "  Account password" -AsSecureString
            $ServicePassword = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto(
                [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePwd)
            )
        }

        Write-Host "  Configuring service logon account: $ServiceAccount" -ForegroundColor Gray
        $configResult = sc.exe config $ServiceName obj= $ServiceAccount password= $ServicePassword 2>&1
        Write-Host "  sc.exe config result: $configResult" -ForegroundColor Gray
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  [ERROR] Failed to configure service account. Check account name and password." -ForegroundColor Red
            exit 1
        }
    } else {
        Write-Host "  Service runs as Local System (TFS auth via DPAPI credentials)" -ForegroundColor Gray
    }

    # Configure TFS credentials (DPAPI encrypted, stored in credentials.json)
    # TFS credentials are required regardless of service logon account
    $tfsUser = $ServiceAccount
    $tfsPass = $ServicePassword
    if (-not $tfsUser) {
        Write-Host ""
        Write-Host "  ==========================================" -ForegroundColor Yellow
        Write-Host "  TFS credentials (required)" -ForegroundColor Yellow
        Write-Host "  Enter domain account for TFS authentication." -ForegroundColor Yellow
        Write-Host "  Credentials will be DPAPI encrypted." -ForegroundColor Yellow
        Write-Host "  ==========================================" -ForegroundColor Yellow
        $tfsUser = Read-Host "  TFS username (e.g., CORP\username)"
        if ($tfsUser) {
            $securePwd = Read-Host "  TFS password" -AsSecureString
            $tfsPass = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto(
                [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePwd)
            )
        }
    }

    if ($tfsUser) {
        Write-Host "  Saving TFS credentials (DPAPI encrypted)..." -ForegroundColor Gray
        & $TfsServiceBinPath --set-credential $tfsUser $tfsPass
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  [ERROR] Failed to save TFS credentials" -ForegroundColor Red
            exit 1
        }
    } else {
        Write-Host "  [WARN] TFS credentials not configured!" -ForegroundColor Yellow
        Write-Host "  [WARN] Run: & `"$TfsServiceBinPath`" --set-credential `"DOMAIN\user`" `"pass`"" -ForegroundColor Yellow
        Write-Host "  [WARN] TFS connection will fail without credentials." -ForegroundColor Yellow
    }

    # Configure crash recovery
    sc.exe failure $ServiceName reset= 86400 actions= restart/60000/restart/60000/restart/60000 2>&1 | Out-Null

    # Start service
    Write-Host "  Starting TfsService..." -ForegroundColor Gray
    $startResult = sc.exe start $ServiceName 2>&1
    Write-Host "  sc.exe start result: $startResult" -ForegroundColor Gray
    Start-Sleep -Seconds 3

    # Verify
    try {
        $health = Invoke-RestMethod -Uri "http://localhost:9001/api/tfs/health" -Method GET -TimeoutSec 10
        Write-Host "  TfsService health check: $($health.Status)" -ForegroundColor Green
    } catch {
        Write-Host "  [WARN] TfsService health check failed: $($_.Exception.Message)" -ForegroundColor Yellow
        Write-Host "  Service may still be starting. Check later: http://localhost:9001/api/tfs/health" -ForegroundColor Yellow
    }
} else {
    Write-Host "[2/4] Skipping TfsService configuration" -ForegroundColor Yellow
}

# ---------- 3. Prepare Data Directory & Environment ----------
Write-Host "[3/4] Preparing data directory and environment..." -ForegroundColor Green
$dataDir = "C:\Data"
if (-not (Test-Path $dataDir)) {
    New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
    Write-Host "  Created directory: $dataDir" -ForegroundColor Gray
} else {
    Write-Host "  Directory already exists: $dataDir" -ForegroundColor Gray
}

# Create .env from template if not exists
$envFile = Join-Path $DeployDir ".env"
$envTemplate = Join-Path $DeployDir ".env.deploy"
if (-not (Test-Path $envFile)) {
    if (Test-Path $envTemplate) {
        Copy-Item $envTemplate $envFile -Force
        Write-Host "  [WARN] Created .env from template. Please edit: $envFile" -ForegroundColor Yellow
        Write-Host "  [WARN] Fill in DINGTALK_WEBHOOK_URL and DINGTALK_SECRET before first run!" -ForegroundColor Yellow
    } else {
        Write-Host "  [WARN] No .env or .env.deploy found. Using default config." -ForegroundColor Yellow
    }
} else {
    Write-Host "  Using existing .env file" -ForegroundColor Gray
}

# ---------- 4. Start Docker Containers ----------
Write-Host "[4/4] Starting Docker containers..." -ForegroundColor Green
Set-Location $DeployDir

$env:TFS_SERVICE_HOST = $TfsServiceHost
$env:REGISTRY = $Registry
Write-Host "  TFS_SERVICE_HOST = $TfsServiceHost" -ForegroundColor Gray
Write-Host "  REGISTRY = $Registry" -ForegroundColor Gray

cmd /c "docker compose -f docker-compose.deploy.yml up -d 2>&1" | ForEach-Object { Write-Host "  $_" }
if ($LASTEXITCODE -ne 0) {
    Write-Host "  [ERROR] Docker containers failed to start" -ForegroundColor Red
    exit 1
}

Start-Sleep -Seconds 5

# ---------- Verification ----------
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Deployment Complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Container status
Write-Host "Container Status:" -ForegroundColor Yellow
cmd /c "docker compose -f docker-compose.deploy.yml ps 2>&1" | ForEach-Object { Write-Host "  $_" }

Write-Host ""
Write-Host "Access URLs:" -ForegroundColor Yellow
Write-Host "  Blazor Frontend:    http://localhost:5000/" -ForegroundColor White
Write-Host "  Angular Frontend:   http://localhost:5001/" -ForegroundColor White
Write-Host "  API Gateway:        http://localhost:9000/" -ForegroundColor White
Write-Host "  MCP Service:        http://localhost:8808/mcp" -ForegroundColor White

# API health check
Write-Host ""
Write-Host "Health Check:" -ForegroundColor Yellow
try {
    $health = Invoke-RestMethod -Uri "http://localhost:9000/api/tfs/health" -Method GET -TimeoutSec 10
    Write-Host "  ApiService: $($health.Status)" -ForegroundColor Green
    Write-Host "  TfsService: $($health.TfsService)" -ForegroundColor Green
} catch {
    Write-Host "  [WARN] API health check failed: $($_.Exception.Message)" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Firewall configuration (for remote access):" -ForegroundColor Yellow
Write-Host '  New-NetFirewallRule -DisplayName "TfsTool Web" -Direction Inbound -Protocol TCP -LocalPort 5000,5001 -Action Allow' -ForegroundColor Gray
Write-Host '  New-NetFirewallRule -DisplayName "TfsTool API" -Direction Inbound -Protocol TCP -LocalPort 9000 -Action Allow' -ForegroundColor Gray
Write-Host '  New-NetFirewallRule -DisplayName "TfsTool MCP" -Direction Inbound -Protocol TCP -LocalPort 8808 -Action Allow' -ForegroundColor Gray
Write-Host ""
