# Store data

A <xref:Wasmtime.Store> can carry one object of your own. Host functions get at it through <xref:Wasmtime.Caller>, so they don't need to capture state themselves.

## Wasm source

[!code-wasm[](../../examples/storedata/storedata.wat)]

## Host source

[!code-csharp[](../../examples/storedata/Program.cs)]

## Output

```text
ID 0: Hello, WASM
ID 1: Store data replaced
ID 2: Properties changed
```

The program is in the repository as [examples/storedata](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/storedata).
