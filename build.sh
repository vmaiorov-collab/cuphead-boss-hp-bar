#!/bin/sh
# Builds build/BossHPBar.dll with the C# compiler from the .NET SDK.
#   MANAGED  - the game's Managed folder (contains Assembly-CSharp.dll)
#   BEPINEX  - BepInEx/core folder (contains BepInEx.dll)
#   DOTNET   - path to the dotnet executable (default: dotnet)
# Example (macOS):
#   MANAGED=~/Cuphead.app/Contents/Resources/Data/Managed BEPINEX=~/Games/Cuphead/BepInEx/core ./build.sh
set -e
cd "$(dirname "$0")"
: "${MANAGED:?set MANAGED to the game Managed folder}"
: "${BEPINEX:?set BEPINEX to the BepInEx/core folder}"
DOTNET="${DOTNET:-dotnet}"
# "9.0.321 [/usr/local/share/dotnet/sdk]" -> /usr/local/share/dotnet/sdk/9.0.321
SDK="$("$DOTNET" --list-sdks | tail -1 | sed 's/^\([^ ]*\) \[\(.*\)\]$/\2\/\1/')"
CSC="$SDK/Roslyn/bincore/csc.dll"

mkdir -p build
: > build/refs.rsp
for f in "$MANAGED"/mscorlib.dll "$MANAGED"/System*.dll "$MANAGED"/UnityEngine*.dll "$MANAGED"/Assembly-CSharp.dll "$BEPINEX"/BepInEx.dll; do
    echo "-r:\"$f\"" >> build/refs.rsp
done

DOTNET_CLI_TELEMETRY_OPTOUT=1 "$DOTNET" "$CSC" -nologo -noconfig -nostdlib -target:library \
    -langversion:7.3 -optimize -nowarn:1701,1702 -out:build/BossHPBar.dll @build/refs.rsp src/BossHPBar.cs
echo "Built build/BossHPBar.dll"
