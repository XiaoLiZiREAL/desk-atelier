#!/usr/bin/env bash
set -euo pipefail
ulimit -c 0
cd "$(dirname "$0")/../.."
dotnet_bin="$(realpath "${DOTNET_BIN:-$(command -v dotnet)}")"
sdk="${DOTNET_ROOT:-$(dirname "$dotnet_bin")}"
csc="$(find "$sdk/sdk" -name csc.dll | sort -V | tail -1)"
ref="$(find "$sdk/packs/Microsoft.NETCore.App.Ref" -path '*/ref/net8.0' -type d | sort -V | tail -1)"
out="$(mktemp -d)"
trap 'rm -r -- "$out"' EXIT
refs=()
for dll in "$ref"/*.dll; do refs+=("-reference:$dll"); done
"${CC:-cc}" -std=c99 -shared -fPIC -o "$out/libcontroller-boundary.so" tests/controller-boundary/shim.c
"$dotnet_bin" exec "$csc" -nologo -nowarn:0649,0414 -langversion:5 -define:CONTROLLER_TEST -target:exe -out:"$out/boundary.dll" "${refs[@]}" src/{ControllerIdle,ControllerYield,MoviePlacement,MovieBeat,ChitogeWardrobe}.cs tests/controller-boundary/Checks.cs
printf '%s\n' '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > "$out/boundary.runtimeconfig.json"
"$dotnet_bin" "$out/boundary.dll" "$out/libcontroller-boundary.so"
