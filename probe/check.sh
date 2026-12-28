#!/bin/sh
# usage: check.sh <rid>  Publishes one app per way of referencing the split packages, runs it and prints what it loaded.
rid=$1 v=51.0.2-split.1 b=BytecodeAlliance.Wasmtime here=$(cd "$(dirname "$0")" && pwd) work=$(mktemp -d) bad=$(mktemp -u)
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
app() { # app <name> <package> <publish options>
  name=$1 package=$2; shift 2
  mkdir -p "$work/$name" && cp "$here/Program.cs" "$work/$name/"
  cat > "$work/$name/$name.csproj" <<X
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><InvariantGlobalization>true</InvariantGlobalization><RestoreAdditionalProjectSources>$here/feed</RestoreAdditionalProjectSources></PropertyGroup>
  <ItemGroup><PackageReference Include="$package" Version="$v" /></ItemGroup>
</Project>
X
  if dotnet publish "$work/$name" -c Release -o "$work/out/$name" "$@" > "$work/$name.log" 2>&1; then
    result=$("$work/out/$name/$name" 2>&1); code=$?
    { echo "== $name ($package $*): exit $code, $(du -sm "$work/out/$name" | cut -f1) MB"; echo "$result" | head -3 | cut -c1-200
      (cd "$work/out/$name" && find . -name 'libwasmtime.*' -o -name wasmtime.dll | sort | sed 's/^/     /'); grep -E "warning" "$work/$name.log" | sort -u | head -3; }
    [ $code = 0 ] || touch "$bad"
  else echo "== $name: PUBLISH FAILED"; tail -20 "$work/$name.log"; touch "$bad"; fi
}
app everything Wasmtime > "$work/1" &
app one "$b.Native.$rid" > "$work/2" &
wait
app onerid "$b.Native.$rid" -r "$rid" --no-self-contained > "$work/3" &
app staticone "$b.Static.$rid" -r "$rid" -p:PublishAot=true > "$work/4" &
wait
app staticall "$b.Static" -r "$rid" -p:PublishAot=true > "$work/5" &
app aotshared "$b.Native.$rid" -r "$rid" -p:PublishAot=true > "$work/6" &
wait
cat "$work/1" "$work/2" "$work/3" "$work/4" "$work/5" "$work/6"
echo "== dotnet run without native AOT, only the static package"; dotnet run --project "$work/staticone" 2>&1 | tail -2
[ ! -e "$bad" ] && echo "ALL OK" || { echo "SOMETHING FAILED"; exit 1; }
