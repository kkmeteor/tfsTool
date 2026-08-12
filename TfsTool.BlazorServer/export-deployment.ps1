<#
.SYNOPSIS
    TfsTool Deployment Package Export Script (Run on dev machine)
.DESCRIPTION
    Build Docker images, push application images to internal registry, and publish TfsService.
    The test machine pulls application images from the internal registry during deployment.
    Base images (dotnet, node, nginx, alpine) are pulled from public sources and cached locally by Docker.
.PARAMETER Registry
    Internal Docker registry address. Default: 10.10.11.194:1000
.PARAMETER OutputDir
    Output directory for deployment package (TfsService + config files). Default: .\deployment-package
.PARAMETER SkipBuild
    Skip Docker image build and push, use existing local images
.EXAMPLE
    .\export-deployment.ps1
    .\export-deployment.ps1 -Registry "10.10.11.194:1000"
    .\export-deployment.ps1 -SkipBuild
#>
param(
    [string]$Registry = "10.10.11.194:1000",
    [string]$OutputDir = ".\deployment-package",
    [switch]$SkipBuild
)

$ErrorActionPreference = "Stop"
$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  TfsTool Deployment Package Export" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Registry: $Registry" -ForegroundColor Gray
Write-Host ""

# ---------- 1. Prepare Output Directory ----------
$OutputDir = Resolve-Path $OutputDir -ErrorAction SilentlyContinue
if (-not $OutputDir) {
    $OutputDir = Join-Path $ProjectRoot "deployment-package"
}
if (Test-Path $OutputDir) {
    Write-Host "[WARN] Output directory already exists, cleaning: $OutputDir" -ForegroundColor Yellow
    Remove-Item -Recurse -Force $OutputDir
}
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
Write-Host "[1/4] Output directory: $OutputDir" -ForegroundColor Green

# ---------- 2. Build & Push Docker Images ----------
if (-not $SkipBuild) {
    Write-Host "[2/4] Building Docker images..." -ForegroundColor Green
    Set-Location $ProjectRoot
    cmd /c "docker compose build 2>&1" | ForEach-Object { Write-Host "  $_" }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[ERROR] Docker image build failed" -ForegroundColor Red
        exit 1
    }

    # Tag and push application images to internal registry
    Write-Host ""
    Write-Host "  Pushing images to $Registry/tfstool/..." -ForegroundColor Gray

    $appImages = @(
        @{ ComposeName = "tfstoolblazorserver-api-service";        AppName = "api-service" },
        @{ ComposeName = "tfstoolblazorserver-web-frontend";      AppName = "web-frontend" },
        @{ ComposeName = "tfstoolblazorserver-angular-frontend";  AppName = "angular-frontend" },
        @{ ComposeName = "tfstoolblazorserver-mcp-service";       AppName = "mcp-service" }
    )

    foreach ($img in $appImages) {
        $localName  = "$($img.ComposeName):latest"
        $remoteName = "$Registry/tfstool/$($img.AppName):latest"

        # Verify local image exists
        $exists = docker images --format "{{.Repository}}:{{.Tag}}" 2>$null | Select-String -Pattern "^$($img.ComposeName):" -Quiet
        if (-not $exists) {
            Write-Host "  [ERROR] Image $localName not found" -ForegroundColor Red
            exit 1
        }

        docker tag "$localName" "$remoteName"
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  [ERROR] Failed to tag $remoteName" -ForegroundColor Red
            exit 1
        }

        Write-Host "  Push: $remoteName" -ForegroundColor Gray
        cmd /c "docker push `"$remoteName`" 2>&1" | ForEach-Object { Write-Host "    $_" }
        if ($LASTEXITCODE -ne 0) {
            Write-Host "  [ERROR] Failed to push $remoteName" -ForegroundColor Red
            exit 1
        }
    }
} else {
    Write-Host "[2/4] Skipping Docker image build and push" -ForegroundColor Yellow
}

# ---------- 3. Publish TfsService ----------
Write-Host ""
Write-Host "[3/4] Publishing TfsService (.NET Framework 4.7.2)..." -ForegroundColor Green
$tfsSvcPublishDir = Join-Path $OutputDir "TfsTool.TfsService"
cmd /c "dotnet publish `"$ProjectRoot/TfsTool.TfsService/TfsTool.TfsService.csproj`" -c Release -o `"$tfsSvcPublishDir`" 2>&1" | ForEach-Object { Write-Host "  $_" }
if ($LASTEXITCODE -ne 0) {
    Write-Host "[ERROR] TfsService publish failed" -ForegroundColor Red
    exit 1
}

# ---------- 4. Copy Config Files and Scripts ----------
Write-Host "[4/4] Copying deployment files..." -ForegroundColor Green

$filesToCopy = @(
    "docker-compose.deploy.yml",
    "deploy-test-env.ps1",
    ".env.deploy"
)

foreach ($f in $filesToCopy) {
    $src = Join-Path $ProjectRoot $f
    if (Test-Path $src) {
        Copy-Item $src $OutputDir -Force
        Write-Host "  Copied $f" -ForegroundColor Gray
    } else {
        Write-Host "  [SKIP] $f not found" -ForegroundColor Yellow
    }
}

# ---------- Done ----------
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Export Complete!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Deployment package location: $OutputDir" -ForegroundColor White
Write-Host ""
Write-Host "Images pushed to registry:" -ForegroundColor Yellow
Write-Host "  $Registry/tfstool/api-service:latest" -ForegroundColor Gray
Write-Host "  $Registry/tfstool/web-frontend:latest" -ForegroundColor Gray
Write-Host "  $Registry/tfstool/angular-frontend:latest" -ForegroundColor Gray
Write-Host "  $Registry/tfstool/mcp-service:latest" -ForegroundColor Gray
Write-Host ""
Write-Host "Package contents (TfsService + config):" -ForegroundColor Yellow
Get-ChildItem $OutputDir | ForEach-Object {
    if ($_.PSIsContainer) {
        Write-Host "  [DIR] $($_.Name)/" -ForegroundColor Gray
    } else {
        $size = [math]::Round($_.Length / 1MB, 1)
        Write-Host "  $($_.Name) (${size}MB)" -ForegroundColor Gray
    }
}
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Copy the deployment-package folder to the test machine"
Write-Host "  2. On the test machine, run: .\deploy-test-env.ps1 (as Administrator)"
Write-Host "     (Application images will be pulled from $Registry automatically)"
Write-Host ""
