#!/bin/sh
# build_mac.sh - builds TXT2IMG on an Apple silicon Mac: ./TXT2IMG
# Needs the .NET 10 SDK (brew install --cask dotnet-sdk). Not tested: the author has no Mac.
# macOS builds the same way as Linux, so this runs that script: one set of build steps for both.
exec sh "$(dirname "$0")/build_linux.sh"
