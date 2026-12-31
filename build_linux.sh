#!/bin/sh
# build_linux.sh - builds TXT2IMG as one program on Linux (and macOS): ./TXT2IMG
# Needs the .NET 10 SDK. On Ubuntu and Debian anything missing is installed for you.
# The image engine downloaded on first use is built for Ubuntu 26.04 and runs on the graphics card through Vulkan.
# Tested on Ubuntu only; the Windows build is build_windows.bat.
cd "$(dirname "$0")" || exit 1
export DOTNET_CLI_TELEMETRY_OPTOUT=1 AVALONIA_TELEMETRY_OPTOUT=1

if command -v apt-get >/dev/null 2>&1; then
    need=""
    for p in libfontconfig1 libice6 libsm6 libx11-6 libvulkan1 mesa-vulkan-drivers libgomp1 xclip fonts-noto-color-emoji; do
        dpkg -s "$p" >/dev/null 2>&1 || need="$need $p"
    done
    dotnet --list-sdks 2>/dev/null | grep -q '^10\.' || need="$need dotnet-sdk-10.0"
    if [ -n "$need" ]; then
        echo "Installing:$need"
        sudo apt-get install -y $need || echo "Could not install. Run: sudo apt update && sudo apt install$need"
    fi
fi
if ! command -v dotnet >/dev/null 2>&1; then
    echo "The .NET 10 SDK is needed: https://dotnet.microsoft.com/download (Fedora: sudo dnf install dotnet-sdk-10.0)"
    exit 1
fi

case "$(uname -s)-$(uname -m)" in
    Darwin-arm64) rid=osx-arm64 ;;
    Linux-x86_64) rid=linux-x64 ;;
    *) echo "The image engine is only published for x86-64 Linux and Apple silicon Macs."; exit 1 ;;
esac
dotnet publish TXT2IMG.csproj -c Release -r "$rid" --self-contained -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none \
    -o "build/$rid" --nologo -v q || exit 1
cp "build/$rid/TXT2IMG" ./TXT2IMG || exit 1
echo "Built: ./TXT2IMG"
