@echo off
setlocal
chcp 65001 >nul

set "ROOT=%~dp0"
set "NUGET_DIR=%~1"
if "%NUGET_DIR%"=="" set "NUGET_DIR=%LOCAL_NUGET_DIR%"
if "%NUGET_DIR%"=="" set "NUGET_DIR=E:\program\nuget\mynuget"

if not exist "%NUGET_DIR%" (
    echo 本地 NuGet 目录不存在，请先创建：%NUGET_DIR%
    exit /b 1
)

echo ======================================================
echo 开始打包 RuoyiSharp NuGet 包到：%NUGET_DIR%
echo ======================================================

dotnet pack "%ROOT%backend\ruoc.common\ruoc.common.csproj" -c Release -o "%NUGET_DIR%" --nologo
if errorlevel 1 goto :failed

dotnet pack "%ROOT%backend\ruoc.sys\ruoc.sys.csproj" -c Release -o "%NUGET_DIR%" --nologo
if errorlevel 1 goto :failed

call "%ROOT%pack-ruoc-third.bat" "%NUGET_DIR%"
if errorlevel 1 goto :failed

dotnet pack "%ROOT%backend\ruoc.config\ruoc.config.csproj" -c Release -o "%NUGET_DIR%" --nologo
if errorlevel 1 goto :failed

echo ======================================================
echo 打包完成：Sevencat.Ruoc.Common / Sevencat.Ruoc.Sys / Sevencat.Ruoc.Third / Sevencat.Ruoc.Config
echo 输出目录：%NUGET_DIR%
echo ======================================================
exit /b 0

:failed
echo ======================================================
echo 打包失败，请检查上方错误信息
echo ======================================================
exit /b 1
