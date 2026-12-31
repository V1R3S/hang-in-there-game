#!/bin/sh
# Build and run the game rules without Unity: tools/sim.sh check
D="$(cd "$(dirname "$0")" && pwd)"
DOTNET="/c/Program Files/Unity/Hub/Editor/6000.6.9f1/Editor/Data/DotNetSdk/dotnet.exe"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
"$DOTNET" build "$(cygpath -w "$D/sim/sim.csproj")" -c Release -v q 2>&1 | grep -E "error|warn" | sort -u
"$DOTNET" "$(cygpath -w "$D/sim/bin/Release/net8.0/sim.dll")" "$@"
