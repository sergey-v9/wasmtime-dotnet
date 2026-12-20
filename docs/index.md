---
_disableAffix: true
---

<div class="p-4 p-md-5 pb-md-4 mb-5 bg-body-tertiary rounded-3 text-center">

# Wasmtime for .NET

<p class="lead">Run WebAssembly modules and components inside your .NET application, with the <a href="https://github.com/bytecodealliance/wasmtime">Wasmtime</a> runtime.</p>

<div class="install col-md-7 col-lg-5 mx-auto mt-4 text-start">

```text
dotnet add package Wasmtime
```

</div>

</div>

<div class="home-cards row row-cols-1 row-cols-md-2 row-cols-xl-4 g-4 mb-5">
<div class="col"><div class="card h-100"><div class="card-body">
<h5 class="card-title"><i class="bi bi-play-circle me-2"></i>Getting started</h5>
<p class="card-text">Load a module, give it a host function and call it.</p>
<a class="stretched-link" href="articles/intro.md" aria-label="Getting started"></a>
</div></div></div>
<div class="col"><div class="card h-100"><div class="card-body">
<h5 class="card-title"><i class="bi bi-diagram-3 me-2"></i>How it fits together</h5>
<p class="card-text">Engines, modules, stores, linkers and instances, and which of them can be shared between threads.</p>
<a class="stretched-link" href="articles/concepts.md" aria-label="How it fits together"></a>
</div></div></div>
<div class="col"><div class="card h-100"><div class="card-body">
<h5 class="card-title"><i class="bi bi-code-slash me-2"></i>Examples</h5>
<p class="card-text">Short programs that each show one feature.</p>
<a class="stretched-link" href="articles/memory.md" aria-label="Examples"></a>
</div></div></div>
<div class="col"><div class="card h-100"><div class="card-body">
<h5 class="card-title"><i class="bi bi-book me-2"></i>API reference</h5>
<p class="card-text">Every public type in the package.</p>
<a class="stretched-link" href="api/Wasmtime.yml" aria-label="API reference"></a>
</div></div></div>
</div>

## A first look

A WebAssembly module imports a `hello` function and exports `run`. The host defines `hello` in C# and calls `run`.

<div class="row g-4">
<div class="col-lg-5">

[!code-wasm[](../examples/hello/hello.wat)]

</div>
<div class="col-lg-7">

[!code-csharp[](../examples/hello/Program.cs)]

</div>
</div>
