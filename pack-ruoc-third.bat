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

set "THIRD_PROJ=%ROOT%backend\ruoc.third\ruoc.third.csproj"

for /f "tokens=2 delims=<> " %%v in ('findstr /r /c:"<Version>.*</Version>" "%THIRD_PROJ%"') do set "VERSION=%%v"
if "%VERSION%"=="" set "VERSION=0.2.0"

echo ======================================================
echo 开始合并并打包 Sevencat.Ruoc.Third...
echo 版本：%VERSION%
echo ======================================================

dotnet pack "%THIRD_PROJ%" -c Release -o "%NUGET_DIR%" --nologo
if errorlevel 1 goto :failed

echo ======================================================
echo 打包完成：%NUGET_DIR%\Sevencat.Ruoc.Third.%VERSION%.nupkg
echo 第三方依赖已合并到单个 DLL：ruoc.third.dll
echo ======================================================
exit /b 0

:failed
echo ======================================================
echo 合并或打包失败，请检查上方错误信息
echo ======================================================
exit /b 1
