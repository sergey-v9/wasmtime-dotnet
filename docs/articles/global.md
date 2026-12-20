# Globals

The host creates a mutable integer. The guest doubles it on each pass through a loop and calls the host to print the new value.

## Share a global

The linker supplies a <xref:Wasmtime.Global> initialized to `1`. Both sides use the same global, so the host sees the new value as soon as the guest writes it.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root.

```text
cd examples/global
dotnet run
```

[View examples/global on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/global)

<div class="sample-files">

<a id="host-source"></a>

## Program.cs

[!code-csharp[](../../examples/global/Program.cs)]

<a id="wasm-source"></a>

## global.wat

[!code-wasm[](../../examples/global/global.wat)]

<a id="output"></a>

## Expected output

[!code-text[](../../examples/global/output.txt)]

</div>
