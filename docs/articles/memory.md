# Using linear memory

A host function reaches the memory of the instance that called it through <xref:Wasmtime.Caller>. Here the guest passes the address and length of a string, and the host reads it out of the guest's memory with <xref:Wasmtime.Memory>.

## Wasm source

[!code-wasm[](../../examples/memory/memory.wat)]

## Host source

[!code-csharp[](../../examples/memory/Program.cs)]

## Output

```text
Message from WebAssembly: Hello World
```

The program is in the repository as [examples/memory](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/memory).
