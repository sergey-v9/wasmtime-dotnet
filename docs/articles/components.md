# Components

The types in <xref:Wasmtime.Components> load and call WebAssembly components.

This component imports a `name` function from the host and exports a `greet` function. The host defines `name` in a <xref:Wasmtime.Components.ComponentLinker>, instantiates the component and calls `greet`. Arguments and results are passed as <xref:Wasmtime.Components.ComponentValue>.

## Wasm source

[!code-wasm[](../../examples/component/greeter.wat)]

## Host source

[!code-csharp[](../../examples/component/Program.cs)]

## Output

[!code-text[](../../examples/component/output.txt)]

The program is in the repository as [examples/component](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/component).
