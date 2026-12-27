using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Wasmtime;

const string Wat = """
(module
  (import "" "callback" (func $callback))
  (memory (export "memory") 1 1)
  (table 1 funcref)
  (func (export "add") (param i32 i32) (result i32) (i32.add (local.get 0) (local.get 1)))
  (func (export "div") (param i32 i32) (result i32) (i32.div_s (local.get 0) (local.get 1)))
  (func (export "load") (param i32) (result i32) (i32.load (local.get 0)))
  (func (export "unreachable") unreachable)
  (func (export "null_call") (call_indirect (i32.const 0)))
  (func $recurse (export "recurse") (call $recurse))
  (func (export "callback") (call $callback))
)
""";

using var engine = new Engine();
using var module = Module.FromText(engine, "probe", Wat);
var watch = Stopwatch.StartNew();
var step = args[0];

switch (step)
{
    case "library":
        Traps(overflow: false);
        Console.WriteLine($"  {RuntimeInformation.RuntimeIdentifier}, .NET {Environment.Version}, {Library()}");
        break;
    case "main":
        Traps();
        DotnetSignals();
        break;
    case "pool":
        Task.Run(() => { Traps(); DotnetSignals(); }).Wait();
        break;
    case "thread":
        OnThread(() => { Traps(); DotnetSignals(); });
        break;
    case "threads":
        // Every thread gets its own signal stack, which has to be given back when the thread ends.
        for (var i = 0; i < 300; i++) OnThread(() => Traps());
        break;
    case "parallel":
        // Pool threads trap at the same time while the garbage collector keeps stopping them.
        using (var stop = new CancellationTokenSource())
        {
            var collector = Task.Run(() => { while (!stop.IsCancellationRequested) { GC.Collect(); Thread.Sleep(1); } });
            ThreadPool.SetMinThreads(32, 32);
            Parallel.For(0, 1000, new ParallelOptions { MaxDegreeOfParallelism = 32 }, _ => { Traps(); DotnetSignals(); });
            stop.Cancel();
            collector.Wait();
        }
        break;
    case "nested":
        Task.Run(Nested).Wait();
        break;
    default:
        throw new ArgumentException(step);
}

Console.WriteLine($"  {step}: ok, {watch.ElapsedMilliseconds} ms");

void Traps(bool overflow = true, Action? callback = null)
{
    using var linker = new Linker(engine);
    using var store = new Store(engine);
    linker.Define("", "callback", Function.FromCallback(store, callback ?? (() => { })));
    var instance = linker.Instantiate(store, module);
    var add = instance.GetFunction<int, int, int>("add")!;
    var div = instance.GetFunction<int, int, int>("div")!;
    var load = instance.GetFunction<int, int>("load")!;

    if (overflow) Expect(TrapCode.StackOverflow, instance.GetAction("recurse")!);
    Expect(TrapCode.IntegerDivisionByZero, () => div(1, 0));
    Expect(TrapCode.MemoryOutOfBounds, () => load(65536));
    Expect(TrapCode.Unreachable, instance.GetAction("unreachable")!);
    Expect(TrapCode.IndirectCallToNull, instance.GetAction("null_call")!);
    instance.GetAction("callback")!();
    if (add(40, 2) != 42) throw new Exception("add returned something else");
}

void Expect(TrapCode code, Action action)
{
    try { action(); }
    catch (TrapException e) when (e.Type == code) { return; }
    throw new Exception($"no trap, expected {code}");
}

// A guest calls the host, which runs another guest that traps, and then fails itself.
void Nested()
{
    var inner = 0;
    try
    {
        Traps(callback: () => { Traps(); GC.Collect(); inner++; throw new InvalidOperationException("from the host"); });
    }
    catch (WasmtimeException e) when (inner == 1 && e.InnerException is InvalidOperationException) { return; }
    throw new Exception("the host's exception got lost");
}

// .NET turns the same signals into exceptions, so its handlers still have to work after Wasmtime's.
void DotnetSignals()
{
    try { _ = Volatile.Read(ref Holder.Text)!.Length; throw new Exception("no NullReferenceException"); } catch (NullReferenceException) { }
    try { _ = 1 / Volatile.Read(ref Holder.Zero); throw new Exception("no DivideByZeroException"); } catch (DivideByZeroException) { }
}

void OnThread(Action action)
{
    Exception? error = null;
    var thread = new Thread(() => { try { action(); } catch (Exception e) { error = e; } });
    thread.Start();
    thread.Join();
    if (error is not null) throw new Exception("failed on a new thread", error);
}

string Library()
{
    var path = File.ReadLines("/proc/self/maps").Where(l => l.Contains("wasmtime")).Select(l => l[l.IndexOf('/')..]).FirstOrDefault(p => p.EndsWith(".so"));
    return path is null ? "no shared library loaded" : $"{path} sha256 {Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)))[..16]}";
}

static class Holder { public static string? Text; public static int Zero; }
