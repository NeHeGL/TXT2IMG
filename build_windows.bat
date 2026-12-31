@echo off
setlocal
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "AVALONIA_TELEMETRY_OPTOUT=1"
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
if exist publish rmdir /s /q publish
dotnet publish TXT2IMG.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o publish
if errorlevel 1 (
    echo.
    echo  [ERROR] Build failed. See errors above.
    if not defined CI pause
    exit /b 1
)

rem Debug symbols and import libraries are not needed to run the app
powershell -NoProfile -Command "Get-ChildItem publish -Recurse -Include *.pdb,*.Debug.dll,*.lib | Remove-Item -Force"

rem The image engine (stable-diffusion.cpp, downloaded on first use) needs the Visual C++
rem runtime. Ship Microsoft's redistributable DLLs with the app (app-local deployment) so nobody has to
rem install the VC++ Redistributable; the app copies them next to the engine. Needs Visual Studio or its
rem Build Tools (any edition) with the C++ workload, which GitHub's Windows runners have.
echo  [INFO] Adding the Visual C++ runtime...
powershell -NoProfile -Command "$vs = & \"${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe\" -latest -products * -property installationPath; if (-not $vs) { exit 1 }; $v = (Get-Content \"$vs\VC\Auxiliary\Build\Microsoft.VCRedistVersion.default.txt\").Trim(); $r = \"$vs\VC\Redist\MSVC\$v\x64\"; $dlls = @(Get-ChildItem \"$r\Microsoft.VC*.CRT\*.dll\", \"$r\Microsoft.VC*.OpenMP\vcomp140.dll\"); if ($dlls.Count -lt 5) { exit 1 }; $dlls | Copy-Item -Destination publish -Force; Write-Host \"         $($dlls.Count) DLLs from $r\""
if errorlevel 1 (
    echo  [ERROR] The Visual C++ runtime DLLs were not found. Install Visual Studio 2022 or its Build Tools
    echo          with the "Desktop development with C++" workload, then build again.
    if not defined CI pause
    exit /b 1
)

echo.
echo  [OK] Build complete. TXT2IMG.exe is in the publish folder.
if not defined CI pause
