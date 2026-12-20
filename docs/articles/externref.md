# Passing .NET objects

An `externref` lets a guest hold a reference to a .NET object. The guest can pass it back to C# without inspecting its contents.

## Pass the references back

The guest passes two strings to a [C# callback](xref:Wasmtime.Function.FromCallback*) that joins them. Only reference types can travel this way. To pass a struct, box it and use `object` as the parameter type.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root.

```text
cd examples/externref
dotnet run
```

[View examples/externref on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/externref)

<div class="sample-files">

<a id="host-source"></a>

## Program.cs

[!code-csharp[](../../examples/externref/Program.cs)]

<a id="wasm-source"></a>

## externref.wat

[!code-wasm[](../../examples/externref/externref.wat)]

<a id="output"></a>

## Expected output

[!code-text[](../../examples/externref/output.txt)]

</div>
