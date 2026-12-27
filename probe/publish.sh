#!/bin/sh
# usage: publish.sh <jit|aot> <rid> <new version>
# Runs in the SDK container. Publishes every variant from its own copy, all at the same time.
mode=$1 rid=$2 new=$3
publish() {
  name=$1 version=$2; shift 2
  cp -r /probe/app "/tmp/$name"
  if dotnet publish "/tmp/$name" -c Release -o "/probe/out/$name" -p:WasmtimePackage="$version" -p:RestoreAdditionalProjectSources=/probe/feed "$@" > "/tmp/$name.log" 2>&1
  then echo "published $name"; grep -E "warning (IL|NU)" "/tmp/$name.log" | sort -u
  else echo "PUBLISH FAILED $name"; tail -30 "/tmp/$name.log"; fi
}
mkdir -p /probe/out
dotnet msbuild /probe/app/app.csproj -getProperty:NETCoreSdkRuntimeIdentifier -getProperty:NETCoreSdkPortableRuntimeIdentifier -getProperty:NETCoreSdkVersion
if [ "$mode" = jit ]; then
  publish old-portable 51.0.2 &
  publish old-rid 51.0.2 -r "$rid" --no-self-contained &
  publish new-portable "$new" &
  publish new-rid "$new" -r "$rid" --no-self-contained &
  publish new-selfcontained "$new" -r "$rid" --self-contained &
  publish new-net8 "$new" -p:ProbeFramework=net8.0 &
else
  publish aot-shared "$new" -r "$rid" -p:PublishAot=true &
  publish aot-static "$new" -r "$rid" -p:PublishAot=true -p:UseStatic=true &
  publish aot-static-executable "$new" -r "$rid" -p:PublishAot=true -p:UseStatic=true -p:StaticExecutable=true &
fi
wait
chmod -R a+rwX /probe/out
cd /probe/out && find . -name '*wasmtime.*' ! -name '*.dll' -exec ls -l {} \; | awk '{print $5, $9}' | sort -k2
