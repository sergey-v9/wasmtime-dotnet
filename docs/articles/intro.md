# Getting started

This walkthrough loads a small WebAssembly module, gives it a function implemented in C#, and calls it.

## The module

The module imports a `hello` function from the host and exports a `run` function that calls it. Save it as `hello.wat`:

[!code-wasm[](../../examples/hello/hello.wat)]

## The project

Create a console project and add the [Wasmtime package](https://www.nuget.org/packages/Wasmtime):

```text
mkdir hello
cd hello
dotnet new console
dotnet add package Wasmtime
```

Copy `hello.wat` to the output directory by adding this to the project file:

```xml
<ItemGroup>
  <None Update="hello.wat" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

## The code

Replace the contents of `Program.cs` with:

[!code-csharp[](../../examples/hello/Program.cs)]

An <xref:Wasmtime.Engine> holds the compiler settings and is shared by everything else. A <xref:Wasmtime.Module> is the compiled code. A <xref:Wasmtime.Store> owns the state of the instances created in it. The <xref:Wasmtime.Linker> is where the host defines what the module imports, here a `hello` function that prints a message.

`Instantiate` creates an <xref:Wasmtime.Instance> of the module. `GetAction` looks up the exported `run` function and returns it as a delegate, or `null` if there is no export with that name and signature.

## Running it

```text
dotnet run
```

It prints:

[!code-text[](../../examples/hello/output.txt)]

The same program is in the repository as [examples/hello](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/hello).
