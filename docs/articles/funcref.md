# Function references

Functions can be passed as values in both directions. Here the host hands the guest a <xref:Wasmtime.Function> to call, and the guest hands the host a reference to one of its own functions.

## Wasm source

[!code-wasm[](../../examples/funcref/funcref.wat)]

## Host source

[!code-csharp[](../../examples/funcref/Program.cs)]

## Output

```text
First callback: Hello
Second callback: Hello
Called via a function reference!
```

The program is in the repository as [examples/funcref](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/funcref).
