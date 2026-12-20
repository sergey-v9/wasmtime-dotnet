# Limiting execution with fuel

Fuel is a way to stop a guest that runs for too long. When fuel consumption is on, the guest burns fuel as it runs and traps when the store has none left.

Turn it on with <xref:Wasmtime.Config.WithFuelConsumption(System.Boolean)> and give the store some fuel through <xref:Wasmtime.Store.Fuel>. A host function can also charge for its own work through <xref:Wasmtime.Caller.Fuel>.

Here the host function takes 1000 units of fuel on each call. When less than that is left, its `checked` subtraction throws, and the call fails with a <xref:Wasmtime.WasmtimeException>.

## Wasm source

[!code-wasm[](../../examples/consumefuel/consumefuel.wat)]

## Host source

[!code-csharp[](../../examples/consumefuel/Program.cs)]

## Output

[!code-text[](../../examples/consumefuel/output.txt)]

The program is in the repository as [examples/consumefuel](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/consumefuel).
