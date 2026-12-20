# Globals

The host can create a <xref:Wasmtime.Global> and give it to a module as an import. Here the guest changes a mutable global in a loop and calls back into the host, which prints the value each time.

## Wasm source

[!code-wasm[](../../examples/global/global.wat)]

## Host source

[!code-csharp[](../../examples/global/Program.cs)]

## Output

[!code-text[](../../examples/global/output.txt)]

The program is in the repository as [examples/global](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/global).
