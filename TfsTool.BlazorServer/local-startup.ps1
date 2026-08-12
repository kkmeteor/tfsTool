# TfsTool Local Startup Script
# 一键启动前后端项目（本地开发用）

[CmdletBinding()]
param(
    [switch]$NoBuild,
    [switch]$NoApi,
    [switch]$NoWeb,
    [switch]$NoMcp,
    [switch]$NoTfsSvc
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$ApiProject = "$ProjectRoot\TfsTool.ApiService\TfsTool.ApiService.csproj"
$WebProject = "$ProjectRoot\TfsTool.Web\TfsTool.Web.csproj"

function Write-Step {
    param([string]$Message, [string]$Color = "Cyan")
    Write-Host ""
    Write-Host ">> $Message" -ForegroundColor $Color
}

function Test-Command {
    param([string]$Command)
    return $null -ne (Get-Command $Command -ErrorAction SilentlyContinue)
}

function Stop-ProcessSafe {
    param([string]$Name, [string]$DisplayName)
    $procs = Get-Process -Name $Name -ErrorAction SilentlyContinue
    if ($procs) {
        Write-Host "  正在停止 $DisplayName ..." -ForegroundColor Yellow
        $procs | Stop-Process -Force -ErrorAction SilentlyContinue
        Start-Sleep -Milliseconds 500
        $remaining = Get-Process -Name $Name -ErrorAction SilentlyContinue
        if ($remaining) {
            Write-Host "  [WARN] 无法停止 $DisplayName (权限不足)，请以管理员身份运行此脚本" -ForegroundColor Red
        } else {
            Write-Host "  [OK] $DisplayName 已停止" -ForegroundColor Green
        }
    } else {
        Write-Host "  [ - ] $DisplayName 未在运行" -ForegroundColor Gray
    }
}

# ---- Prerequisites Check ----

Write-Step "检查环境..."

if (-not (Test-Command "dotnet")) {
    Write-Host "错误: 未找到 dotnet 命令，请安装 .NET SDK" -ForegroundColor Red
    exit 1
}

$dotnetVersion = dotnet --version
Write-Host "  .NET SDK 版本: $dotnetVersion" -ForegroundColor Gray

# ---- Stop Existing Services ----

Write-Step "停止已有服务..."

Stop-ProcessSafe -Name "TfsTool.ApiService" -DisplayName "后端 API 服务"
Stop-ProcessSafe -Name "TfsTool.TfsService" -DisplayName "TFS 操作服务"
Stop-ProcessSafe -Name "dotnet" -DisplayName "前端 Web 服务 (dotnet)"

# Stop MCP server (node process running tfs_health_mcp.js)
$mcpExisting = Get-Process -Name "node" -ErrorAction SilentlyContinue |
    Where-Object { $_.CommandLine -like "*tfs_health_mcp.js*" }
if ($mcpExisting) {
    Write-Host "  正在停止 MCP 服务 ..." -ForegroundColor Yellow
    $mcpExisting | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Milliseconds 500
    Write-Host "  [OK] MCP 服务已停止" -ForegroundColor Green
} else {
    Write-Host "  [ - ] MCP 服务未在运行" -ForegroundColor Gray
}
Start-Sleep -Seconds 1

# ---- URL Reservation Configuration ----

Write-Step "检查 URL 预留配置..."

$urlCheck = netsh http show urlacl url=http://+:9000/ 2>&1
if ($urlCheck -match "http://\+:9000/") {
    Write-Host "  [OK] URL 预留已配置: http://+:9000/" -ForegroundColor Green
} else {
    Write-Host "  [WARN] URL 预留未配置，尝试自动配置..." -ForegroundColor Yellow
    $result = netsh http add urlacl url=http://+:9000/ user=Everyone 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "  [OK] URL 预留配置成功" -ForegroundColor Green
    } else {
        Write-Host "  [WARN] URL 预留配置失败，请以管理员身份运行此脚本" -ForegroundColor Red
        Write-Host "    或手动执行: netsh http add urlacl url=http://+:9000/ user=Everyone" -ForegroundColor Gray
    }
}

$urlCheck9001 = netsh http show urlacl url=http://+:9001/ 2>&1
if ($urlCheck9001 -match "http://\+:9001/") {
    Write-Host "  [OK] URL 预留已配置: http://+:9001/" -ForegroundColor Green
} else {
    Write-Host "  [WARN] URL 预留 9001 未配置，尝试自动配置..." -ForegroundColor Yellow
    $result = netsh http add urlacl url=http://+:9001/ user=Everyone 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "  [OK] URL 预留 9001 配置成功" -ForegroundColor Green
    } else {
        Write-Host "  [WARN] URL 预留 9001 配置失败" -ForegroundColor Red
    }
}

# ---- Build Solution ----

if (-not $NoBuild) {
    Write-Step "构建解决方案..."
    Write-Host "  正在编译，请稍候..." -ForegroundColor Gray

    $buildOutput = dotnet build "$ProjectRoot\TfsTool.slnx" -c Debug 2>&1
    $buildSuccess = $LASTEXITCODE -eq 0

    if (-not $buildSuccess) {
        Write-Host "错误: 构建失败！" -ForegroundColor Red
        Write-Host $buildOutput -ForegroundColor Red
        exit 1
    }

    $warnings = ($buildOutput | Select-String "warning" | Measure-Object).Count
    if ($warnings -gt 0) {
        Write-Host "  [OK] 构建成功（$warnings 个警告）" -ForegroundColor Green
    } else {
        Write-Host "  [OK] 构建成功（无警告）" -ForegroundColor Green
    }
} else {
    Write-Step "跳过构建 (-NoBuild)..."
}

# ---- Start TFS Service (.NET Framework 4.7.2) ----

if (-not $NoTfsSvc) {
    Write-Step "启动 TFS 操作服务 (端口 9001)..."

    $tfsExe = "$ProjectRoot\TfsTool.TfsService\bin\Debug\net472\TfsTool.TfsService.exe"
    $tfsWorkDir = "$ProjectRoot\TfsTool.TfsService\bin\Debug\net472"

    if (-not (Test-Path $tfsExe)) {
        Write-Host "  错误: 未找到 $tfsExe" -ForegroundColor Red
        Write-Host "  请先构建项目（移除 -NoBuild 参数）" -ForegroundColor Yellow
        exit 1
    }

    $tfsProcess = Start-Process -FilePath $tfsExe -WorkingDirectory $tfsWorkDir -PassThru -WindowStyle Normal
    if ($tfsProcess) {
        Write-Host "  [OK] TFS 操作服务已启动（PID: $($tfsProcess.Id)）" -ForegroundColor Green
    }
    Start-Sleep -Seconds 2
} else {
    Write-Host "  [ - ] 跳过启动 TFS 服务 (-NoTfsSvc)" -ForegroundColor Gray
}

# ---- Start Backend API Service (.NET 8) ----

if (-not $NoApi) {
    Write-Step "启动后端 API 服务 (端口 9000)..."

    $apiArgs = "run --project `"$ApiProject`" --urls `"http://0.0.0.0:9000`""
    $apiProcess = Start-Process -FilePath "dotnet" -ArgumentList $apiArgs -WorkingDirectory $ProjectRoot -PassThru -WindowStyle Normal
    if ($apiProcess) {
        Write-Host "  [OK] 后端 API 服务已启动（PID: $($apiProcess.Id)）" -ForegroundColor Green
    }
} else {
    Write-Host "  [ - ] 跳过启动后端 (-NoApi)" -ForegroundColor Gray
}

# Wait for backend to initialize
Write-Host "  等待后端服务就绪..." -ForegroundColor Gray
Start-Sleep -Seconds 3

# Verify backend is running
$apiRunning = Get-Process -Name "TfsTool.ApiService" -ErrorAction SilentlyContinue
if ($apiRunning) {
    Write-Host "  [OK] 后端服务进程运行中" -ForegroundColor Green
} else {
    Write-Host "  [WARN] 后端服务可能未启动，请检查日志" -ForegroundColor Yellow
}

# ---- Start Frontend Web Service ----

if (-not $NoWeb) {
    Write-Step "启动前端 Web 服务 (端口 5000)..."

    $webArgs = "run --project `"$WebProject`" --urls `"http://0.0.0.0:5000`""
    $webProcess = Start-Process -FilePath "dotnet" -ArgumentList $webArgs -WorkingDirectory $ProjectRoot -PassThru -WindowStyle Normal

    if ($webProcess) {
        Write-Host "  [OK] 前端 Web 服务已启动（PID: $($webProcess.Id)）" -ForegroundColor Green
    }
} else {
    Write-Host "  [ - ] 跳过启动前端 (-NoWeb)" -ForegroundColor Gray
}

# ---- Start MCP HTTP Server ----

if (-not $NoMcp) {
    Write-Step "启动 MCP HTTP 服务 (端口 8808)..."

    $McpPath = "$ProjectRoot\mcp-server"
    if (Test-Path "$McpPath\tfs_health_mcp.js") {
        if (Test-Command "node") {
            $env:MCP_TRANSPORT = "httpStream"
            $env:MCP_PORT = "8808"
            $mcpProcess = Start-Process -FilePath "node" `
                -ArgumentList "tfs_health_mcp.js" `
                -WorkingDirectory $McpPath `
                -PassThru -WindowStyle Normal
            Start-Sleep -Seconds 2
            if ($mcpProcess) {
                Write-Host "  [OK] MCP HTTP 服务已启动（PID: $($mcpProcess.Id)）" -ForegroundColor Green
            }
        } else {
            Write-Host "  [WARN] 未找到 node 命令，跳过 MCP 服务" -ForegroundColor Yellow
        }
    } else {
        Write-Host "  [WARN] 未找到 mcp-server 目录，跳过 MCP 服务" -ForegroundColor Yellow
    }
} else {
    Write-Host "  [ - ] 跳过启动 MCP 服务 (-NoMcp)" -ForegroundColor Gray
}

# ---- Summary ----

Write-Step "启动信息"
Write-Host ""
Write-Host "==============================================" -ForegroundColor Cyan
Write-Host "  TfsTool 本地开发环境" -ForegroundColor Cyan
Write-Host "==============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "  访问地址:" -ForegroundColor White
Write-Host "    前端 Web:     http://localhost:5000/" -ForegroundColor Green
Write-Host "    后端 API:     http://localhost:9000/" -ForegroundColor Green
Write-Host "    TFS 服务:     http://localhost:9001/" -ForegroundColor Green
Write-Host "    API 健康检查: http://localhost:9000/api/tfs/health" -ForegroundColor Gray
if (-not $NoMcp) {
    Write-Host "    MCP HTTP:     http://localhost:8808/mcp" -ForegroundColor Green
    Write-Host "    MCP SSE:      http://localhost:8808/sse" -ForegroundColor Green
}
Write-Host ""
Write-Host "  项目路径:" -ForegroundColor White
Write-Host "    解决方案:   $ProjectRoot\TfsTool.slnx" -ForegroundColor Gray
Write-Host "    API 项目:   $ApiProject" -ForegroundColor Gray
Write-Host "    TFS 服务:   $ProjectRoot\TfsTool.TfsService\TfsTool.TfsService.csproj" -ForegroundColor Gray
Write-Host "    Web 项目:   $WebProject" -ForegroundColor Gray
Write-Host ""
Write-Host "  停止服务:" -ForegroundColor Yellow
Write-Host "    - 按 Ctrl+C 关闭本脚本" -ForegroundColor Gray
Write-Host "    - 运行 stop-simple.ps1" -ForegroundColor Gray
Write-Host "    - 或运行: taskkill /f /im TfsTool.ApiService.exe & taskkill /f /im TfsTool.TfsService.exe & taskkill /f /im dotnet.exe" -ForegroundColor Gray
Write-Host ""

# ---- Keep Running ----

Write-Host "等待中... 按 Ctrl+C 停止所有服务" -ForegroundColor Gray
Write-Host ""

while ($true) {
    $apiAlive = Get-Process -Name "TfsTool.ApiService" -ErrorAction SilentlyContinue
    if (-not $apiAlive -and -not $NoApi) {
        Write-Host "  [WARN] 后端 API 服务已停止" -ForegroundColor Red
    }
    $tfsAlive = Get-Process -Name "TfsTool.TfsService" -ErrorAction SilentlyContinue
    if (-not $tfsAlive -and -not $NoTfsSvc) {
        Write-Host "  [WARN] TFS 操作服务已停止" -ForegroundColor Red
    }
    Start-Sleep -Seconds 10
}
