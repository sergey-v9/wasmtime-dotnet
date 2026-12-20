# Function references

The host passes a C# callback to the guest. The guest then passes one of its own functions back to the host.

## Call a function by reference

The guest calls each <xref:Wasmtime.Function> it receives. When the guest passes a function to the host, C# calls it with `Invoke()`.

## Run the example

In a local copy of [wasmtime-dotnet](https://github.com/bytecodealliance/wasmtime-dotnet), run these commands from the repository root.

```text
cd examples/funcref
dotnet run
```

[View examples/funcref on GitHub](https://github.com/bytecodealliance/wasmtime-dotnet/tree/main/examples/funcref)

<div class="sample-files">

<a id="host-source"></a>

## Program.cs

[!code-csharp[](../../examples/funcref/Program.cs)]

<a id="wasm-source"></a>

## funcref.wat

[!code-wasm[](../../examples/funcref/funcref.wat)]

<a id="output"></a>

## Expected output

[!code-text[](../../examples/funcref/output.txt)]

</div>
