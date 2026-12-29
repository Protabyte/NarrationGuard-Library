#!/bin/sh
# Builds offline and runs every check. Needs the .NET 10 SDK; no packages.
#   ./check.sh             the runner's self-test, the native checks, then every case against the library
#   ./check.sh self-test   the runner's self-test only
set -eu
cd "$(dirname "$0")"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
dotnet build tests/Protabyte.NarrationGuard.Cases --disable-build-servers -v q
program=tests/Protabyte.NarrationGuard.Cases/bin/Debug/net10.0/Protabyte.NarrationGuard.Cases.dll
dotnet "$program" self-test
[ "${1:-}" = "self-test" ] && exit 0
dotnet "$program" checks
DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 dotnet "$program" invariant
exec dotnet "$program"
