# Tables

A <xref:Wasmtime.Table> holds references, such as references to functions. Here the host fills a table with C# functions, and the guest calls one of them by its index with `call_indirect`.

## Wasm source

[!code-wasm[](../../examples/table/table.wat)]

## Host source

[!code-csharp[](../../examples/table/Program.cs)]

## Output

[!code-text[](../../examples/table/output.txt)]

The program is in the repository as [examples/table](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/table).
