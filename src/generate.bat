@echo off
echo === Swagger C# API 客户端代码生成器 ===
echo.

:: 检查是否存在 swagger.json 文件
if not exist "swagger.json" (
    echo 错误: 找不到 swagger.json 文件
    echo 请确保 swagger.json 文件存在于当前目录中
    pause
    exit /b 1
)

:: 构建并运行代码生成器
echo 正在构建代码生成器...
dotnet build --configuration Release

if %ERRORLEVEL% NEQ 0 (
    echo 构建失败
    pause
    exit /b 1
)

echo.
echo 正在生成 C# API 客户端代码...
dotnet run --configuration Release

echo.
echo 生成完成！检查 Generated 文件夹以查看生成的代码。
echo.

:: 如果存在 Generated 目录，复制项目模板文件
if exist "Generated" (
    echo 正在复制项目文件...
    copy "Templates\ApiClient.csproj.template" "Generated\ApiClient.csproj" >nul
    echo 项目文件已复制到 Generated\ApiClient.csproj
    echo.
    echo 要测试生成的代码，请运行:
    echo   cd Generated
    echo   dotnet build
    echo.
)

pause