@echo off
rem TXT2IMG: setup for Windows. Double-click for the menu, or name what you want: setup.bat app | build | shortcuts
rem It prepares what is needed the first time. The GitHub release is built with: setup.bat build
setlocal
cd /d "%~dp0"
set "DO=%~1"
if defined DO goto :go
echo.
echo   TXT2IMG
echo.
echo     1. Start app
echo     2. Build .exe
echo     3. Add to Start menu and desktop
echo.
choice /c 123Q /n /m "  Pick a number, or Q to quit: "
if errorlevel 4 exit /b 0
if errorlevel 3 set "DO=shortcuts" & goto :go
if errorlevel 2 set "DO=build" & goto :go
if errorlevel 1 set "DO=app" & goto :go
:go
call :dispatch %2
set RC=%errorlevel%
rem a double-clicked window must not vanish before the problem can be read
if not "%RC%"=="0" if "%~1"=="" if not defined CI (
    echo.
    echo Something did not work. The messages above say why.
    pause
)
exit /b %RC%

:dispatch
set "DO=%DO:-=_%"
if /i "%DO%"=="app" goto :do_app
if /i "%DO%"=="build" goto :do_build
if /i "%DO%"=="shortcuts" goto :do_shortcuts
echo Use: setup.bat app | build | shortcuts
exit /b 2

:do_app
if not exist "publish\TXT2IMG.exe" call :build
if not exist "publish\TXT2IMG.exe" exit /b 1
start "" "publish\TXT2IMG.exe"
exit /b 0

:do_build
call :build %1
set RC=%errorlevel%
exit /b %RC%

:do_shortcuts
goto :shortcuts

:shortcuts
if not exist "publish\TXT2IMG.exe" call :build
if not exist "publish\TXT2IMG.exe" exit /b 1
set "TARGET=%~dp0publish\TXT2IMG.exe"
set "ARGS="
powershell -NoProfile -Command "$w = New-Object -ComObject WScript.Shell; $to = if ($env:SETUP_SHORTCUT_DIR) { $env:SETUP_SHORTCUT_DIR } else { $null }; foreach ($p in 'Programs','Desktop') { $f = if ($to) { $to } else { [Environment]::GetFolderPath($p) }; $l = $w.CreateShortcut((Join-Path $f 'TXT2IMG.lnk')); $l.TargetPath = $env:TARGET; $l.Arguments = $env:ARGS; $l.WorkingDirectory = (Get-Location).Path; $l.Save() }; 'Shortcuts added: Start menu and desktop'"
if not defined CI pause
exit /b 0

rem ---- build the program ----
:build
setlocal
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "AVALONIA_TELEMETRY_OPTOUT=1"
title TXT2IMG - Build

cd /d "%~dp0"

rem -- Microsoft's C++ build tools supply the runtime DLLs packed with the program; offered when missing --
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
set "VSDIR="
if exist "%VSWHERE%" for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSDIR=%%i"
if not defined VSDIR if not defined CI (
    echo Microsoft's C++ build tools are needed to build the .exe.
    choice /m "Install them now with winget, about 2 GB"
    if not errorlevel 2 winget install -e --id Microsoft.VisualStudio.2022.BuildTools --accept-package-agreements --accept-source-agreements --override "--wait --passive --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"
)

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
exit /b %errorlevel%
