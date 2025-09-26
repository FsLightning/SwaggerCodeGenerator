# Swagger C# API 客户端代码生成器

Write-Host "=== Swagger C# API 客户端代码生成器 ===" -ForegroundColor Green
Write-Host ""

# 检查是否存在 swagger.json 文件
if (-not (Test-Path "swagger.json")) {
    Write-Host "错误: 找不到 swagger.json 文件" -ForegroundColor Red
    Write-Host "请确保 swagger.json 文件存在于当前目录中" -ForegroundColor Yellow
    Read-Host "按回车键退出"
    exit 1
}

try {
    # 构建代码生成器
    Write-Host "正在构建代码生成器..." -ForegroundColor Yellow
    dotnet build --configuration Release

    if ($LASTEXITCODE -ne 0) {
        Write-Host "构建失败" -ForegroundColor Red
        Read-Host "按回车键退出"
        exit 1
    }

    Write-Host ""
    Write-Host "正在生成 C# API 客户端代码..." -ForegroundColor Yellow
    dotnet run --configuration Release

    Write-Host ""
    Write-Host "生成完成！" -ForegroundColor Green
    Write-Host ""

    # 如果存在 Generated 目录，复制项目模板文件
    if (Test-Path "Generated") {
        Write-Host "正在复制项目文件..." -ForegroundColor Yellow
        Copy-Item "Templates\ApiClient.csproj.template" "Generated\ApiClient.csproj" -Force
        Write-Host "项目文件已复制到 Generated\ApiClient.csproj" -ForegroundColor Green
        Write-Host ""
        
        Write-Host "要测试生成的代码，请运行:" -ForegroundColor Cyan
        Write-Host "  cd Generated" -ForegroundColor White
        Write-Host "  dotnet build" -ForegroundColor White
        Write-Host ""
        
        Write-Host "生成的文件结构:" -ForegroundColor Cyan
        Get-ChildItem "Generated" -Recurse | ForEach-Object {
            $relativePath = $_.FullName.Replace((Get-Location).Path + "\Generated\", "")
            if ($_.PSIsContainer) {
                Write-Host "  📁 $relativePath/" -ForegroundColor Blue
            } else {
                Write-Host "  📄 $relativePath" -ForegroundColor Gray
            }
        }
    }
}
catch {
    Write-Host "生成过程中发生错误: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host $_.Exception.StackTrace -ForegroundColor DarkRed
}

Write-Host ""
Read-Host "按回车键退出"