#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
dotnet_bin="$(realpath "${DOTNET_BIN:-$(command -v dotnet)}")"
sdk="${DOTNET_ROOT:-$(dirname "$dotnet_bin")}"
csc="$(find "$sdk/sdk" -name csc.dll | sort -V | tail -1)"
ref="$(find "$sdk/packs/Microsoft.NETCore.App.Ref" -path '*/ref/net8.0' -type d | sort -V | tail -1)"
[[ -f "$csc" && -d "$ref" ]] || { echo 'A .NET 8 SDK/targeting pack is required.' >&2; exit 2; }
out="$(mktemp -d)"
trap 'rm -r -- "$out"' EXIT
refs=()
for dll in "$ref"/*.dll; do refs+=("-reference:$dll"); done
"$dotnet_bin" exec "$csc" -nologo -langversion:5 -target:exe -out:"$out/controller.dll" "${refs[@]}" src/{ControllerIdle,MoviePlacement,MovieBeat,ChitogeWardrobe}.cs tests/ControllerYieldChecks.cs
printf '%s\n' '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > "$out/controller.runtimeconfig.json"
"$dotnet_bin" "$out/controller.dll"
# Parse the Windows-only wiring as C# 5 without attempting to run it on Linux.
roslyn="$(dirname "$csc")"
cat > "$out/WindowsSyntax.cs" <<'CS'
using System;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
class WindowsSyntax {
  static int Main(string[] paths) {
    foreach(string path in paths){
      var tree=CSharpSyntaxTree.ParseText(File.ReadAllText(path),new CSharpParseOptions(LanguageVersion.CSharp5));
      foreach(var error in tree.GetDiagnostics().Where(d=>d.Severity==DiagnosticSeverity.Error)){
        Console.Error.WriteLine(path+": "+error); return 1;
      }
    }
    Console.WriteLine("PASS C# 5 syntax for "+paths.Length+" source files, including Windows wiring (not a WPF build)");
    return 0;
  }
}
CS
cp "$roslyn"/Microsoft.CodeAnalysis{,.CSharp}.dll "$out/"
cp "$out/controller.runtimeconfig.json" "$out/syntax.runtimeconfig.json"
"$dotnet_bin" exec "$csc" -nologo -target:exe -out:"$out/syntax.dll" "${refs[@]}" "-reference:$out/Microsoft.CodeAnalysis.dll" "-reference:$out/Microsoft.CodeAnalysis.CSharp.dll" "$out/WindowsSyntax.cs"
"$dotnet_bin" "$out/syntax.dll" src/{ControllerIdle,ControllerYield,PetWindow}.cs tests/ControllerYieldChecks.cs
