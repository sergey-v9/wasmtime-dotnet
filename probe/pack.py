"""Builds a throwaway set of split packages from the two packages that were packed for the Alpine branch.

usage: pack.py <Wasmtime.nupkg> <Static.nupkg> <output folder> <version> [--tiny]
--tiny replaces the native libraries with empty files; only good for testing how NuGet resolves versions.
"""
import os, re, sys, zipfile

full, static, out, version = sys.argv[1:5]
tiny = "--tiny" in sys.argv
os.makedirs(out, exist_ok=True)
P = "BytecodeAlliance.Wasmtime"

def nuspec(id, groups):
    deps = "".join(
        f'<group targetFramework="{tfm}">' + "".join(f'<dependency id="{i}" version="{v}" {x}/>' for i, v, x in d) + "</group>"
        for tfm, d in groups)
    return (f'<?xml version="1.0" encoding="utf-8"?><package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata>'
            f"<id>{id}</id><version>{version}</version><authors>prototype</authors><description>prototype</description>"
            f"<dependencies>{deps}</dependencies></metadata></package>")

def write(id, groups, files):
    path = os.path.join(out, f"{id}.{version}.nupkg")
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
        z.writestr(f"{id}.nuspec", nuspec(id, groups))
        for name, data in files:
            z.writestr(name, data)
    print(f"{os.path.getsize(path)/1e6:8.2f} MB  {id}")

exact = f"[{version}]"
ns = ".NETStandard2.0"
z = zipfile.ZipFile(full)
libs = {n.split("/")[1]: n for n in z.namelist() if n.startswith("runtimes/")}
frameworks = [("net10.0", []),
              (".NETStandard2.0", [("IndexRange", "1.0.2", 'exclude="Build,Analyzers" '), ("System.Memory", "4.5.5", 'exclude="Build,Analyzers" ')]),
              (".NETStandard2.1", [])]

# The .NET library on its own.
write(P, frameworks, [(n, z.read(n)) for n in z.namelist() if n.startswith("lib/")])

# One package per platform, one for all of them, and the old name on top.
for rid, name in libs.items():
    write(f"{P}.Native.{rid}", [(ns, [(P, exact, "")])], [(name, b"" if tiny else z.read(name)), ("lib/netstandard2.0/_._", b"")])
write(f"{P}.Native", [(ns, [(f"{P}.Native.{r}", exact, "") for r in libs])], [("lib/netstandard2.0/_._", b"")])
write("Wasmtime", [(ns, [(P, exact, ""), (f"{P}.Native", exact, "")])], [("lib/netstandard2.0/_._", b"")])

# The same for the static libraries. Every platform's targets only act when the application is published for that platform.
s = zipfile.ZipFile(static)
targets = s.read(f"build/{P}.Static.targets").decode("utf-8-sig")
for name in [n for n in s.namelist() if n.startswith("staticlibs/")]:
    rid = name.split("/")[1]
    id = f"{P}.Static.{rid}"
    own = targets.replace("'$(PublishAot)'=='true'", f"'$(PublishAot)'=='true' And '$(RuntimeIdentifier)'=='{rid}'")
    assert own.count(f"=='{rid}'") == 4, own.count(f"=='{rid}'")
    # Every platform's package brings its own copy, so the targets need their own names too.
    suffix = rid.replace("-", "_")
    own = own.replace('Name="_WasmtimeCheckStaticLibrary"', f'Name="_WasmtimeCheckStaticLibrary_{suffix}"')
    own = own.replace('Name="_WasmtimeRemoveSharedLibraryFromPublish"', f'Name="_WasmtimeRemoveSharedLibraryFromPublish_{suffix}"')
    write(id, [(ns, [(f"{P}.Native.{rid}", exact, "")])],
          [(name, b"" if tiny else s.read(name)), (f"build/{id}.targets", own), (f"buildTransitive/{id}.targets", own), ("lib/netstandard2.0/_._", b"")])
write(f"{P}.Static", [(ns, [(f"{P}.Static.{r}", exact, "") for r in libs])], [("lib/netstandard2.0/_._", b"")])
