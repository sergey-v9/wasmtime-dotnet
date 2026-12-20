# Wasmtime for .NET

[Wasmtime](https://github.com/bytecodealliance/wasmtime) is a standalone runtime for [WebAssembly](https://webassembly.org/). This package lets .NET code load WebAssembly modules and components and call them in-process.

```text
dotnet add package Wasmtime
```

The package targets .NET Standard 2.0, .NET Standard 2.1 and .NET 10, and includes Wasmtime for Windows, Linux and macOS on x64 and Arm64.

## A first look

[!code-csharp[](../examples/hello/Program.cs)]

## Where to go next

- [Getting started](articles/intro.md) walks through loading a module, giving it a host function and calling it.
- [How it fits together](articles/concepts.md) explains engines, modules, stores, linkers and instances, and which of them can be shared between threads.
- [Examples](articles/memory.md) are short programs for memory, globals, tables, references, store data, fuel and components.
- The [API reference](api/Wasmtime.yml) lists every public type in the package.
