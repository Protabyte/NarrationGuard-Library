#!/bin/sh
# Compare the pinned ordinary cases first, then stress context-sensitive rules.
set -eu
cd "$(dirname "$0")"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1
dotnet build reference --disable-build-servers -v q
(cd go && go test . && go build -o "$tmp/go-cases" ./cmd/cases)
(cd rust && cargo build --locked --example cases --target-dir target)
check() {
    printf '%s ' "$1"
    python3 verify.py "$@"
}
check dotnet reference/bin/Debug/net10.0/Reference.dll
check python3 python/run.py
check node js/run.mjs
check "$tmp/go-cases"
check rust/target/debug/examples/cases
python3 crosscheck.py "$tmp/go-cases"
