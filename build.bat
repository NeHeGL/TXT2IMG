@echo off
setlocal
title TXT2IMG - Build

cd /d "%~dp0"

rem -- the .NET 10 SDK: if it is missing, offer to install it with winget --
dotnet --list-sdks 2>nul | findstr /b "10." >nul
if errorlevel 1 if not defined CI (
    echo The .NET 10 SDK was not found.
    choice /m "Install it now with winget"
    if not errorlevel 2 winget install -e --id Microsoft.DotNet.SDK.10 --accept-package-agreements --accept-source-agreements
    set "PATH=%ProgramFiles%\dotnet;%PATH%"
)


echo.
echo  ============================================================
echo   TXT2IMG - Build
echo  ============================================================
echo.

where dotnet >nul 2>&1
if errorlevel 1 (
    echo  [ERROR] .NET SDK not found. Install the .NET 10 SDK from:
    echo          https://dotnet.microsoft.com/download/dotnet/10.0
    if not defined CI pause
    exit /b 1
)

echo  [INFO] Publishing Release build (win-x64)...
dotnet publish TXT2IMG.csproj -c Release -r win-x64 --self-contained true -p:WindowsAppSDKSelfContained=false -p:WindowsPackageType=None -o publish
if errorlevel 1 (
    echo.
    echo  [ERROR] Build failed. See errors above.
    if not defined CI pause
    exit /b 1
)

rem Debug symbols and import libraries are not needed to run the app
powershell -NoProfile -Command "Get-ChildItem publish -Recurse -Include *.pdb,*.Debug.dll,*.lib | Remove-Item -Force"

echo.
echo  [OK] Build complete. TXT2IMG.exe is in the publish folder.
if not defined CI pause
