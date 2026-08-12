# TfsTool Quick Stop Script

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host ""
Write-Host "Stopping services..." -ForegroundColor Cyan

# Stop backend API service (.NET 8)
$apiProcess = Get-Process -Name "TfsTool.ApiService" -ErrorAction SilentlyContinue
if ($apiProcess) {
    $apiProcess | Stop-Process -Force
    Write-Host "Backend API service stopped" -ForegroundColor Green
} else {
    Write-Host "Backend API service not running" -ForegroundColor Gray
}

# Stop TFS operation service (.NET Framework 4.7.2)
$tfsProcess = Get-Process -Name "TfsTool.TfsService" -ErrorAction SilentlyContinue
if ($tfsProcess) {
    $tfsProcess | Stop-Process -Force
    Write-Host "TFS operation service stopped" -ForegroundColor Green
} else {
    Write-Host "TFS operation service not running" -ForegroundColor Gray
}

# Stop frontend service
$webProcesses = Get-Process -Name "dotnet" -ErrorAction SilentlyContinue
if ($webProcesses) {
    $webProcesses | Stop-Process -Force
    Write-Host "Frontend service stopped" -ForegroundColor Green
} else {
    Write-Host "Frontend service not running" -ForegroundColor Gray
}

# Stop MCP server (node process running tfs_health_mcp.js)
$mcpProcesses = Get-Process -Name "node" -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -like "*tfs_health_mcp.js*" }
if ($mcpProcesses) {
    $mcpProcesses | Stop-Process -Force
    Write-Host "MCP server stopped" -ForegroundColor Green
} else {
    Write-Host "MCP server not running" -ForegroundColor Gray
}

Write-Host ""
Write-Host "Done!" -ForegroundColor Green
Write-Host ""
