# TfsTool Quick Start Script
# Automatically find and start services based on current path

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# Get current directory
$CurrentDir = Get-Location

Write-Host ""
Write-Host "==============================================" -ForegroundColor Cyan
Write-Host "    TfsTool Quick Start" -ForegroundColor Cyan
Write-Host "==============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Current Path: $CurrentDir" -ForegroundColor Gray
Write-Host ""

# Auto find project directories
$ApiPath = $null
$WebPath = $null

# Check current directory structure
if (Test-Path "$CurrentDir\TfsTool.ApiService.exe") {
    $ApiPath = $CurrentDir
} elseif (Test-Path "$CurrentDir\net472\TfsTool.ApiService.exe") {
    $ApiPath = "$CurrentDir\net472"
} elseif (Test-Path "$CurrentDir\TfsTool.ApiService\TfsTool.ApiService.exe") {
    $ApiPath = "$CurrentDir\TfsTool.ApiService"
}

if (Test-Path "$CurrentDir\TfsTool.Web.exe") {
    $WebPath = $CurrentDir
} elseif (Test-Path "$CurrentDir\publish\TfsTool.Web.exe") {
    $WebPath = "$CurrentDir\publish"
} elseif (Test-Path "$CurrentDir\net8.0\publish\TfsTool.Web.exe") {
    $WebPath = "$CurrentDir\net8.0\publish"
} elseif (Test-Path "$CurrentDir\net8.0\TfsTool.Web.exe") {
    $WebPath = "$CurrentDir\net8.0"
} elseif (Test-Path "$CurrentDir\TfsTool.Web\TfsTool.Web.exe") {
    $WebPath = "$CurrentDir\TfsTool.Web"
}

# If not found, try parent directory
if (-not $ApiPath -or -not $WebPath) {
    $ParentDir = Split-Path -Parent $CurrentDir
    if (-not $ApiPath) {
        if (Test-Path "$ParentDir\TfsTool.ApiService\net472\TfsTool.ApiService.exe") {
            $ApiPath = "$ParentDir\TfsTool.ApiService\net472"
        } elseif (Test-Path "$ParentDir\net472\TfsTool.ApiService.exe") {
            $ApiPath = "$ParentDir\net472"
        }
    }
    if (-not $WebPath) {
        if (Test-Path "$ParentDir\TfsTool.Web\publish\TfsTool.Web.exe") {
            $WebPath = "$ParentDir\TfsTool.Web\publish"
        } elseif (Test-Path "$ParentDir\TfsTool.Web\net8.0\publish\TfsTool.Web.exe") {
            $WebPath = "$ParentDir\TfsTool.Web\net8.0\publish"
        } elseif (Test-Path "$ParentDir\TfsTool.Web\net8.0\TfsTool.Web.exe") {
            $WebPath = "$ParentDir\TfsTool.Web\net8.0"
        } elseif (Test-Path "$ParentDir\net8.0\publish\TfsTool.Web.exe") {
            $WebPath = "$ParentDir\net8.0\publish"
        } elseif (Test-Path "$ParentDir\net8.0\TfsTool.Web.exe") {
            $WebPath = "$ParentDir\net8.0"
        }
    }
}

# Check if found
if (-not $ApiPath) {
    Write-Host "Error: TfsTool.ApiService.exe not found" -ForegroundColor Red
    Write-Host "Please run this script in the correct directory" -ForegroundColor Yellow
    exit 1
}

if (-not $WebPath) {
    Write-Host "Error: TfsTool.Web.exe not found" -ForegroundColor Red
    Write-Host "Please run this script in the correct directory" -ForegroundColor Yellow
    exit 1
}

Write-Host "Backend Path: $ApiPath" -ForegroundColor Gray
Write-Host "Frontend Path: $WebPath" -ForegroundColor Gray
Write-Host ""

# Find and close existing processes
Write-Host "Checking and closing existing processes..." -ForegroundColor Cyan
Get-Process -Name "TfsTool.ApiService" -ErrorAction SilentlyContinue | Stop-Process -Force
Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowTitle -like "*TfsTool*" } | Stop-Process -Force
Start-Sleep -Seconds 1

# Start backend API service
Write-Host ""
Write-Host "Starting Backend API Service (Port 9000)..." -ForegroundColor Cyan
$ApiExe = "$ApiPath\TfsTool.ApiService.exe"
Start-Process -FilePath $ApiExe -WorkingDirectory $ApiPath
Write-Host "Backend Started" -ForegroundColor Green

# Wait for backend to start
Start-Sleep -Seconds 2

# Start frontend Web service
Write-Host ""
Write-Host "Starting Frontend Web Service (Port 5000)..." -ForegroundColor Cyan
$WebDll = "$WebPath\TfsTool.Web.dll"
Start-Process -FilePath "dotnet" -ArgumentList $WebDll, "--urls", "http://*:5000" -WorkingDirectory $WebPath
Write-Host "Frontend Started" -ForegroundColor Green

# Wait for frontend to start
Start-Sleep -Seconds 3

# Start MCP HTTP Server (optional)
$McpPath = "$CurrentDir\mcp-server"
if (-not (Test-Path "$McpPath\tfs_health_mcp.js")) {
    $McpPath = "$CurrentDir\..\mcp-server"
}

if (Test-Path "$McpPath\tfs_health_mcp.js") {
    $nodeCmd = Get-Command "node" -ErrorAction SilentlyContinue
    if ($nodeCmd) {
        Write-Host ""
        Write-Host "Starting MCP HTTP Server (Port 8808)..." -ForegroundColor Cyan
        $env:MCP_TRANSPORT = "httpStream"
        $env:MCP_PORT = "8808"
        Start-Process -FilePath "node" `
            -ArgumentList "tfs_health_mcp.js" `
            -WorkingDirectory $McpPath `
            -WindowStyle Normal
        Start-Sleep -Seconds 2
        Write-Host "MCP Server Started" -ForegroundColor Green
    } else {
        Write-Host ""
        Write-Host "Warning: node.js not found, skipping MCP server" -ForegroundColor Yellow
    }
} else {
    Write-Host ""
    Write-Host "Warning: mcp-server not found, skipping MCP server" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "==============================================" -ForegroundColor Green
Write-Host "    Startup Complete!" -ForegroundColor Green
Write-Host "==============================================" -ForegroundColor Green
Write-Host ""
Write-Host "Access URLs:" -ForegroundColor Cyan
Write-Host "  Frontend: http://localhost:5000/" -ForegroundColor White
Write-Host "  Backend:  http://localhost:9000/" -ForegroundColor White
Write-Host "  MCP HTTP: http://localhost:8808/mcp" -ForegroundColor White
Write-Host "  MCP SSE:  http://localhost:8808/sse" -ForegroundColor White
Write-Host ""
Write-Host "Stop Services:" -ForegroundColor Yellow
Write-Host "  Close this window or run stop-simple.ps1" -ForegroundColor Gray
Write-Host ""

# Keep running
Write-Host "Press Ctrl+C to exit..." -ForegroundColor Gray
while ($true) {
    Start-Sleep -Seconds 5
}
