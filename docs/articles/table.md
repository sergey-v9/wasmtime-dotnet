# Tables

The guest chooses a C# function by its position in a WebAssembly table.

## Choose an operation

The host fills four <xref:Wasmtime.Table> slots with callbacks for addition, subtraction, multiplication and division. The guest uses `call_indirect` to invoke the selected slot.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root.

```text
cd examples/table
dotnet run
```

[View examples/table on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/table)

<div class="sample-files">

<a id="host-source"></a>

## Program.cs

[!code-csharp[](../../examples/table/Program.cs)]

<a id="wasm-source"></a>

## table.wat

[!code-wasm[](../../examples/table/table.wat)]

<a id="output"></a>

## Expected output

[!code-text[](../../examples/table/output.txt)]

</div>
