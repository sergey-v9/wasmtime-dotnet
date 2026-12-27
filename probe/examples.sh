#!/bin/sh
# Runs the examples like the CI job does and compares what they print.
bad=0
dotnet build src/Wasmtime.csproj -c release > /tmp/src.log 2>&1 || { tail -20 /tmp/src.log; exit 1; }
for e in add externref funcref global hello memory table consumefuel component storedata; do
  dotnet build examples/$e -c release > /tmp/$e.log 2>&1 || { echo "$e: build failed"; tail -20 /tmp/$e.log; bad=1; continue; }
  if (cd examples/$e && dotnet run -c release --no-build > /tmp/$e.txt 2>&1; diff output.txt /tmp/$e.txt); then echo "$e: ok"; else echo "$e: FAILED"; bad=1; fi
done
exit $bad
