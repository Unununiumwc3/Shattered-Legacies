#!/usr/bin/env bash
# 0.89.2: the real C# -> Lua conversion WITHOUT NuGet, and a search for variables that do not exist in the result.
#
# compile_check.sh proves that the C# compiles; it cannot see what CSharp.lua makes of it. This script builds the same
# converter the map build uses (github.com/Drake53/CSharp.lua = War3Net.CSharpLua) from its source with the compiler
# library of the .NET SDK, converts the map's code and WCSharp in one go, and checks the Lua:
#   - it parses (more than 200 locals, more than 60 upvalues ... = "map unavailable or corrupted" in the game)
#   - lua_globals.py: every global that is read exists (common.j, blizzard.j, the core system). CSharp.lua declares an
#     `out var x` behind || && ?: inside that branch; a later use reads a global that is nil (OP-5, OP-6 in 0.89.1).
#
#   tools/shattered-legacies/lua_build_check.sh [work dir, default /tmp/sl-lua]
#
# Needs: dotnet SDK 10, luac5.3, git, network access to github.com. About 2 minutes, later runs 1. The Lua: <work dir>/out.lua
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
W="${1:-/tmp/sl-lua}"
mkdir -p "$W/tool" "$W/wc"
[ -d "$W/CSharp.lua" ] || git clone -q --depth 1 https://github.com/Drake53/CSharp.lua.git "$W/CSharp.lua"
[ -d "$W/WCSharp" ] || git clone -q --depth 50 https://github.com/Orden4/WCSharp.git "$W/WCSharp"
for l in Api Shared Events Timers Dummies Buffs Effects Json Lightnings Missiles SaveLoad Sync W3MMD; do
  if [ -d "$W/WCSharp/WCSharp.$l" ] && [ ! -d "$W/wc/$l" ]; then
    cp -r "$W/WCSharp/WCSharp.$l" "$W/wc/$l"
  fi
done

ROSLYN="$(dirname "$(dotnet --list-sdks | tail -1 | sed 's/.*\[\(.*\)\]/\1/')/x")/$(dotnet --version)/Roslyn/bincore"
S='../CSharp.lua/CSharp.lua'
cat > "$W/tool/tool.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><LangVersion>latest</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems><RootNamespace>CSharpLua</RootNamespace><NoWarn>\$(NoWarn);CS0612;CS0618;CS8632;CS1591;SYSLIB0001;CS8600;CS8602;CS8604;CS8620;CS0168</NoWarn></PropertyGroup>
<ItemGroup><Compile Include="Main.cs"/><Compile Include="$S/**/*.cs" Exclude="$S/ContentReference.cs;$S/SourceProvider.cs;$S/LuaSyntaxGeneratorFactory.cs;$S/MSBuildHelper.cs;$S/NuGetHelper.cs;$S/PackageHelper.cs;$S/ProjectHelper.cs;$S/Compiler.cs;$S/obj/**;$S/Properties/**"/>
<EmbeddedResource Include="$S/MetaResources.resx" LogicalName="CSharpLua.MetaResources.resources"/>
<Reference Include="Microsoft.CodeAnalysis"><HintPath>$ROSLYN/Microsoft.CodeAnalysis.dll</HintPath></Reference>
<Reference Include="Microsoft.CodeAnalysis.CSharp"><HintPath>$ROSLYN/Microsoft.CodeAnalysis.CSharp.dll</HintPath></Reference></ItemGroup></Project>
EOF
cat > "$W/tool/Main.cs" <<'EOF'
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using CSharpLua;
static class Program {
  static int Main(string[] a) { // out.lua, then the source folders; the settings of AdvancedMapBuilder.AddCSharpCode
    var files = new List<string>();
    var set = new LuaSyntaxGenerator.SettingInfo { IsExportMetadata = true, IsModule = false, IsInlineSimpleProperty = false, IsPreventDebugObject = true, IsCommentsDisabled = true };
    foreach (var d in a.Skip(1)) {
      set.AddBaseFolder(d, false);
      files.AddRange(Directory.EnumerateFiles(d, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("/obj/") && !f.Contains("/bin/")).OrderBy(x => x, StringComparer.Ordinal));
    }
    set.LuaModuleLibs = new HashSet<string>();
    var libs = new List<string>();
    foreach (var p in Directory.EnumerateFiles(Path.GetDirectoryName(typeof(object).Assembly.Location), "*.dll")) { try { AssemblyName.GetAssemblyName(p); libs.Add(p); } catch { } }
    try {
      var g = new LuaSyntaxGenerator(files.Select(f => (File.ReadAllText(f), f)), libs, Array.Empty<string>(), Array.Empty<string>(), set);
      using var fs = File.Create(a[0]); g.GenerateSingleFile(fs, Array.Empty<string>()); return 0;
    } catch (CompilationErrorException e) {
      if (e.EmitResult == null) Console.WriteLine(e.Message);
      else foreach (var d in e.EmitResult.Diagnostics.Where(x => x.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error).Take(40)) Console.WriteLine(d);
      return 1;
    }
  }
}
EOF
(cd "$W/tool" && dotnet build -nologo -v q 2>&1 | grep -E " error |Build FAILED" | sort -u | head -20) || true
dotnet "$W/tool/bin/Debug/net10.0/tool.dll" "$W/out.lua" "$W/wc" "$ROOT/src/MacroTools.Shared" "$ROOT/src/MacroTools" \
  "$ROOT/src/WarcraftLegacies.Shared" "$ROOT/src/WarcraftLegacies.Source"
python3 "$ROOT/tools/shattered-legacies/ai/lua_globals.py" "$W/out.lua"
