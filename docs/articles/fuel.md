# Limiting execution with fuel

Fuel is a way to stop a guest that runs for too long. When fuel consumption is on, the guest burns fuel as it runs and traps when the store has none left.

Turn it on with <xref:Wasmtime.Config.WithFuelConsumption(System.Boolean)> and give the store some fuel through <xref:Wasmtime.Store.Fuel>. A host function can also charge for its own work through <xref:Wasmtime.Caller.Fuel>.

Here the host charges 1000 units of fuel for each call. The store starts with 5000 and the guest's own instructions use a little as well, so the fifth call fails.

## Wasm source

[!code-wasm[](../../examples/consumefuel/consumefuel.wat)]

## Host source

[!code-csharp[](../../examples/consumefuel/Program.cs)]

## Output

```text
Added 5000 units of fuel
Called an expensive function which consumed 1000 fuel. 3998 units of fuel remaining.
Called an expensive function which consumed 1000 fuel. 2996 units of fuel remaining.
Called an expensive function which consumed 1000 fuel. 1994 units of fuel remaining.
Called an expensive function which consumed 1000 fuel. 992 units of fuel remaining.
Calling the expensive function one more time, which will throw an exception.
Exception caught with the following message:
...
```

The program is in the repository as [examples/consumefuel](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/consumefuel).
