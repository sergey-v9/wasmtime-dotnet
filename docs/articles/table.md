# Tables

A <xref:Wasmtime.Table> holds references that the guest can call by index. Here the host fills a table with four C# functions, and the guest's `call_indirect` picks one of them.

## Wasm source

[!code-wasm[](../../examples/table/table.wat)]

## Host source

[!code-csharp[](../../examples/table/Program.cs)]

## Output

```text
100 + 25 = 125
100 - 25 = 75
100 * 25 = 2500
100 / 25 = 4
```

The program is in the repository as [examples/table](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/table).
