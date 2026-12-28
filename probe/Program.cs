using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Wasmtime;

static class Program
{
    static int Main()
    {
        using var engine = new Engine();
        using var module = Module.FromText(engine, "app",
            "(module (import \"\" \"host\" (func $host (param i32) (result i32))) (func (export \"run\") (param i32) (result i32) (call $host (i32.add (local.get 0) (i32.const 1)))))");
        using var linker = new Linker(engine);
        using var store = new Store(engine);
        linker.Define("", "host", Function.FromCallback(store, (int x) => x * 2));
        var run = linker.Instantiate(store, module).GetFunction<int, int>("run");
        if (run == null || run(20) != 42) throw new Exception("wrong result");
        string library;
        if (File.Exists("/proc/self/maps"))
            library = File.ReadLines("/proc/self/maps").Where(l => l.Contains("wasmtime")).Select(l => l.Substring(l.IndexOf('/'))).FirstOrDefault(l => l.EndsWith(".so"));
        else
            library = Process.GetCurrentProcess().Modules.Cast<ProcessModule>().Select(m => m.FileName).FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant() == "wasmtime.dll");
        Console.WriteLine("ok, " + (library == null ? "no shared library loaded" : "loaded " + library));
        return 0;
    }
}
