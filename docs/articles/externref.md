# Passing .NET objects with externref

An `externref` lets a .NET object travel through WebAssembly without the guest being able to look inside it. Here two strings go into the guest and come back to a host function that joins them.

Only reference types can be passed this way. To pass a struct, box it and use `object` as the parameter type.

## Wasm source

[!code-wasm[](../../examples/externref/externref.wat)]

## Host source

[!code-csharp[](../../examples/externref/Program.cs)]

## Output

[!code-text[](../../examples/externref/output.txt)]

The program is in the repository as [examples/externref](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/externref).
