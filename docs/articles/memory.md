# Linear memory

To send a string to C#, the guest passes its address in linear memory and its length in bytes.

## Read the bytes

In [memory.wat](#wasm-source), the guest writes `Hello World` at offset zero and calls `log` with the values `0` and `11`.

The <xref:Wasmtime.Caller> gives the host access to the exported <xref:Wasmtime.Memory> named `mem`. [Memory.ReadString](xref:Wasmtime.Memory.ReadString(System.Int64,System.Int32,System.Text.Encoding)) decodes those 11 bytes as UTF-8.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root.

```text
cd examples/memory
dotnet run
```

[View examples/memory on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/memory)

<div class="sample-files">

<a id="host-source"></a>

## Program.cs

[!code-csharp[](../../examples/memory/Program.cs)]

<a id="wasm-source"></a>

## memory.wat

[!code-wasm[](../../examples/memory/memory.wat)]

<a id="output"></a>

## Expected output

[!code-text[](../../examples/memory/output.txt)]

</div>
