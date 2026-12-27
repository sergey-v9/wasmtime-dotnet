#!/bin/sh
# Publishes the repository's example with native AOT, with Wasmtime linked in.
dotnet build src/Wasmtime.csproj -c release > /tmp/src.log 2>&1 || { tail -20 /tmp/src.log; exit 1; }
dotnet publish examples/hello -c release -p:WasmtimeStaticLink=true -o /tmp/aot > /tmp/hello.log 2>&1 || { tail -40 /tmp/hello.log; exit 1; }
grep -i -E "warning" /tmp/hello.log | sort -u | head
ls -l /tmp/aot; ldd /tmp/aot/hello; cd /tmp/aot && ./hello
