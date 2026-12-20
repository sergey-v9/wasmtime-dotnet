# How it fits together

Five types do most of the work.

```mermaid
flowchart LR
    Config --> Engine
    Engine --> Module
    Engine --> Linker
    Engine --> Store
    Module --> Instance
    Linker --> Instance
    Store --> Instance
```

- An <xref:Wasmtime.Engine> compiles and runs WebAssembly. It is created from a <xref:Wasmtime.Config>, and one engine per process is usually enough.
- A <xref:Wasmtime.Module> is compiled WebAssembly code. Compiling is the expensive step, so keep the module and instantiate it as often as you need. A compiled module can also be saved with `Serialize` and loaded again with `Deserialize`.
- A <xref:Wasmtime.Store> owns everything that exists while code runs: instances, memories, globals, tables and host functions. Disposing the store frees them. Limits such as fuel are set per store.
- A <xref:Wasmtime.Linker> is where the host defines what a module imports.
- An <xref:Wasmtime.Instance> is a module instantiated in a store. Its exports are how the host calls into the guest.

The module, linker and store used together must come from the same engine.

## Threads

An engine and its modules can be shared between threads. A store can be moved to another thread, but it and everything that belongs to it must only be used by one thread at a time.

A common pattern is one engine and one compiled module for the process, and a new store and instance for each request.

## Versions

A package has the version of Wasmtime it contains: package 51.0.2 ships Wasmtime 51.0.2. A new major version of Wasmtime can change the API, and so can a new major version of this package.

## Reading more

Many of the options on <xref:Wasmtime.Config> link to Wasmtime's own documentation. For background on Wasmtime itself, see the [Wasmtime book](https://docs.wasmtime.dev/).
