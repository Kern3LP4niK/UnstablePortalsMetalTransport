#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
default_dotnet="dotnet"
if [[ -x "$repo_root/.tools/dotnet/dotnet" ]]; then
    default_dotnet="$repo_root/.tools/dotnet/dotnet"
fi
dotnet_cmd="${UPMT_DOTNET:-$default_dotnet}"
export DOTNET_CLI_HOME="${DOTNET_CLI_HOME:-$repo_root/.tools/dotnet-home}"
export NUGET_PACKAGES="${NUGET_PACKAGES:-$repo_root/.nuget/packages}"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
cd "$repo_root"

"$dotnet_cmd" restore tests/MockPortalFlow.csproj -p:UseNuGetReferences=true
"$dotnet_cmd" build tests/MockPortalFlow.csproj -c Release -p:UseNuGetReferences=true --no-restore
"$dotnet_cmd" tests/bin/Release/net8.0/MockPortalFlow.dll
"$dotnet_cmd" tests/bin/Release/net8.0/MockPortalFlow.dll --harmony
