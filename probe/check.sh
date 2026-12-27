#!/usr/bin/env bash
# usage: check.sh <jit|aot> <x64|arm64>  Runs on the host.
mode=$1 arch=$2 rid=linux-musl-$2 new=51.0.2-musl.1 bad=0
images=mcr.microsoft.com/dotnet
cd "$(dirname "$0")"
in_image() { docker run --rm -v "$PWD:/probe" -w /tmp "$@"; }
works() { local name=$1; shift; echo "== $name: should work"; "$@" || { echo "!! $name FAILED"; bad=1; }; }
fails() {
  local name=$1 log; shift
  log=$("$@" 2>&1)
  if grep -q DllNotFoundException <<<"$log"; then echo "== $name: DllNotFoundException, as expected"; grep -m1 DllNotFoundException <<<"$log" | cut -c1-200
  else echo "!! $name did not fail as expected"; echo "$log" | head; bad=1; fi
}
sdk=$images/sdk:10.0-alpine; [ "$mode" = aot ] && sdk+=-aot
in_image "$sdk" sh /probe/publish.sh "$mode" "$rid" "$new" | tee publish.txt
grep -q "PUBLISH FAILED" publish.txt && bad=1
if [ "$mode" = jit ]; then
  fails "Alpine, published 51.0.2, framework-dependent" in_image $images/runtime:10.0-alpine dotnet /probe/out/old-portable/app.dll library
  fails "Alpine, published 51.0.2, $rid" in_image $images/runtime:10.0-alpine /probe/out/old-rid/app library
  works "Alpine, new, framework-dependent" in_image $images/runtime:10.0-alpine sh /probe/steps.sh dotnet /probe/out/new-portable/app.dll
  works "Alpine, new, $rid" in_image $images/runtime:10.0-alpine sh /probe/steps.sh /probe/out/new-rid/app
  works "Alpine, new, $rid self-contained" in_image $images/runtime-deps:10.0-alpine sh /probe/steps.sh /probe/out/new-selfcontained/app
  works "Alpine 3.18, .NET 8, new, framework-dependent" in_image $images/runtime:8.0-alpine3.18 sh /probe/steps.sh dotnet /probe/out/new-net8/app.dll
  system='apk add -q --repository=https://dl-cdn.alpinelinux.org/alpine/edge/community --repository=https://dl-cdn.alpinelinux.org/alpine/edge/testing libwasmtime && apk info -v libwasmtime && ls -l /usr/lib/libwasmtime.so*'
  works "Alpine with libwasmtime from apk, new" in_image $images/runtime:10.0-alpine sh -c "$system && sh /probe/steps.sh dotnet /probe/out/new-portable/app.dll"
  echo "== Alpine with libwasmtime from apk, published 51.0.2 (for comparison)"; in_image $images/runtime:10.0-alpine sh -c "$system > /dev/null; dotnet /probe/out/old-portable/app.dll library" 2>&1 | head -8
  works "glibc host, the same framework-dependent output" sh steps.sh dotnet out/new-portable/app.dll
  cp -r app /tmp/glibc && dotnet publish /tmp/glibc -c Release -o out/new-glibc -r "linux-$arch" --no-self-contained -p:WasmtimePackage=$new -p:RestoreAdditionalProjectSources="$PWD/feed" > glibc.log 2>&1 || cat glibc.log
  works "glibc host, new, linux-$arch" sh steps.sh out/new-glibc/app
else
  for name in aot-shared aot-static aot-static-executable; do
    works "Alpine, native AOT, $name" in_image $images/runtime-deps:10.0-alpine sh /probe/steps.sh /probe/out/$name/app
    ls -l out/$name | awk 'NR>1 {print "   ", $5, $9}'
  done
fi
echo; [ $bad = 0 ] && echo "ALL AS EXPECTED" || echo "SOMETHING IS WRONG"
exit $bad
