using System.Diagnostics;
using System.Runtime.CompilerServices;
using Wasmtime;

const string Wat = """
(module
  (import "" "pair" (func $pair (param i32) (result i32 i32)))
  (import "" "quad" (func $quad (result i32 i64 f32 f64)))
  (import "" "mixed" (func $mixed (param externref) (result externref i32)))
  (func (export "call_pair") (param i32) (result i32 i32) local.get 0 call $pair)
  (func (export "call_quad") (result i32 i64 f32 f64) call $quad)
  (func (export "call_mixed") (param externref) (result externref i32) local.get 0 call $mixed)
  (func (export "one") (param i32) (result i32) local.get 0)
  (func (export "t2") (param i32) (result i32 i32) local.get 0 local.get 0 i32.const 1 i32.add)
  (func (export "t3") (result i32 i64 f32) i32.const 1 i64.const 2 f32.const 3)
  (func (export "t4") (result i32 i64 f32 f64) i32.const 1 i64.const 2 f32.const 3 f64.const 4)
  (func (export "t5") (result i32 i64 f32 f64 i32) i32.const 1 i64.const 2 f32.const 3 f64.const 4 i32.const 5)
  (func (export "t6") (result i32 i64 f32 f64 i32 i32) i32.const 1 i64.const 2 f32.const 3 f64.const 4 i32.const 5 i32.const 6)
  (func (export "t7") (result i32 i64 f32 f64 i32 i32 i32) i32.const 1 i64.const 2 f32.const 3 f64.const 4 i32.const 5 i32.const 6 i32.const 7)
  (func (export "t8") (result i32 i64 f32 f64 i32 i32 i32 i32) i32.const 1 i64.const 2 f32.const 3 f64.const 4 i32.const 5 i32.const 6 i32.const 7 i32.const 8)
  (func (export "refs") (param externref i32) (result i32 externref) local.get 1 local.get 0)
  (func (export "v") (result v128 i32) v128.const i64x2 1 2 i32.const 9)
  (func (export "trap") (result i32 i32) unreachable)
  (func (export "trap0") unreachable)
)
""";

void Section(string name, Func<string> body)
{
    try { Console.WriteLine($"ok    {name}: {body()}"); }
    catch (Exception e) { Console.WriteLine($"FAIL  {name}: {e.GetType().Name}: {e.Message.Split('\n')[0]}"); }
}

Console.WriteLine($"IsDynamicCodeSupported={RuntimeFeature.IsDynamicCodeSupported} IsDynamicCodeCompiled={RuntimeFeature.IsDynamicCodeCompiled}");

// Run with the argument "register" to register every result type the probe uses ahead of time.
if (args.Contains("register"))
{
    ReturnTypes.RegisterTuple<int, int>();
    ReturnTypes.RegisterTuple<int, long>();
    ReturnTypes.RegisterTuple<string, int>();
    ReturnTypes.RegisterTuple<int, string>();
    ReturnTypes.RegisterTuple<int, object?>();
    ReturnTypes.RegisterTuple<V128, int>();
    ReturnTypes.RegisterTuple<int, long, float>();
    ReturnTypes.RegisterTuple<int, long, float, double>();
    ReturnTypes.RegisterTuple<int, long, float, double, int>();
    ReturnTypes.RegisterTuple<int, long, float, double, int, int>();
    ReturnTypes.RegisterTuple<int, long, float, double, int, int, int>();
    ReturnTypes.RegisterFunctionResult<int>();
    ReturnTypes.RegisterFunctionResult<(int, int)>();
    ReturnTypes.RegisterActionResult<MyAction, MyActionBuilder>();
    ReturnTypes.RegisterFunctionResult<MyResult, int, MyResultBuilder>();
    Console.WriteLine("result types registered");
}

using Engine engine = new(new Config().WithReferenceTypes(true).WithSIMD(true));
using Module module = Module.FromText(engine, "probe", Wat);
using Linker linker = new(engine);
using Store store = new(engine);
// Callbacks whose tuple result is hidden behind a single type argument (the path added in #285).
void Define<TA, TOut>(string name, Func<TA, TOut> f) => linker.DefineFunction("", name, f);
Section("define callback, hidden (int, int)", () => { Define("pair", (int a) => (a, a + 1)); return "defined"; });
Section("define callback, hidden 4-tuple", () => { linker.DefineFunction<(int, long, float, double)>("", "quad", () => (1, 2L, 3f, 4d)); return "defined"; });
Section("define callback, hidden (string, int)", () => { Define("mixed", (string s) => (s + "!", s.Length)); return "defined"; });
Instance instance = null!;
Section("instantiate", () => { instance = linker.Instantiate(store, module); return "done"; });
Section("call hidden (int, int) callback", () => instance.GetFunction<int, (int, int)>("call_pair")!(7).ToString());
Section("call hidden 4-tuple callback", () => instance.GetFunction<(int, long, float, double)>("call_quad")!().ToString());
Section("call hidden (string, int) callback", () => instance.GetFunction<string, (string, int)>("call_mixed")!("abc").ToString());

Section("int", () => instance.GetFunction<int, int>("one")!(5).ToString());
Section("(int, int)", () => instance.GetFunction<int, (int, int)>("t2")!(5).ToString());
Section("(int, long, float)", () => instance.GetFunction<(int, long, float)>("t3")!().ToString());
Section("4", () => instance.GetFunction<(int, long, float, double)>("t4")!().ToString());
Section("5", () => instance.GetFunction<(int, long, float, double, int)>("t5")!().ToString());
Section("6", () => instance.GetFunction<(int, long, float, double, int, int)>("t6")!().ToString());
Section("7", () => instance.GetFunction<(int, long, float, double, int, int, int)>("t7")!().ToString());
Section("8 is rejected", () => instance.GetFunction<(int, long, float, double, int, int, int, int)>("t8") is null ? "null" : "not null");
Section("(int, string) externref", () => instance.GetFunction<string, int, (int, string)>("refs")!("hello", 3).ToString());
Section("(int, object) externref, null", () => instance.GetFunction<object?, int, (int, object?)>("refs")!(null, 3).ToString());
Section("(V128, int)", () => { var r = instance.GetFunction<(V128, int)>("v")!(); return $"{r.Item1.AsSpan()[0]},{r.Item2}"; });
Section("wrong element type gives null", () => instance.GetFunction<int, (int, long)>("t2") is null ? "null" : "not null");
Section("trap", () => { try { instance.GetFunction<(int, int)>("trap")!(); return "no trap"; } catch (TrapException e) { return "trapped: " + e.Type; } });
Section("WrapFunc on Function", () => instance.GetFunction("t2")!.WrapFunc<int, (int, int)>()!(1).ToString());
Section("Result<(int,int)> builder", () => instance.GetFunction<int, FunctionResult<(int, int)>>("t2")!(5).Value.ToString());
Section("ActionResult builder", () => instance.GetFunction<ActionResult>("trap0")!().Type.ToString());
Section("FunctionResult<int>", () => instance.GetFunction<int, FunctionResult<int>>("one")!(5).Value.ToString());
Section("custom action result", () => instance.GetFunction<MyAction>("trap0")!().Text);
Section("custom function result", () => instance.GetFunction<int, MyResult>("one")!(5).Text);

// timing
var one = instance.GetFunction<int, int>("one")!;
Func<int, (int, int)>? two = null;
try { two = instance.GetFunction<int, (int, int)>("t2"); } catch { }
long sink = 0;
double Time(Action<int> a)
{
    const int N = 2_000_000;
    for (int i = 0; i < 200_000; i++) a(i);
    double best = double.MaxValue;
    for (int r = 0; r < 5; r++)
    {
        long a0 = GC.GetAllocatedBytesForCurrentThread();
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < N; i++) a(i);
        best = Math.Min(best, sw.Elapsed.TotalMilliseconds * 1e6 / N);
        if (r == 4) Console.Write($"[{(GC.GetAllocatedBytesForCurrentThread() - a0) / (double)N:F0} B/call] ");
    }
    return best;
}
Console.WriteLine($"int result:        {Time(i => sink += one(i)):F1} ns/call");
if (two != null) Console.WriteLine($"(int, int) result: {Time(i => sink += two(i).Item2):F1} ns/call");
Console.WriteLine(sink);

readonly struct MyAction : IActionResult<MyAction, MyActionBuilder>
{
    public readonly string Text;
    public MyAction(string text) => Text = text;
}

struct MyActionBuilder : IActionResultBuilder<MyAction>
{
    public MyAction Create() => new("ok");
    public MyAction Create(TrapAccessor accessor) => new("trap: " + accessor.TrapCode);
}

readonly struct MyResult : IFunctionResult<MyResult, int, MyResultBuilder>
{
    public readonly string Text;
    public MyResult(string text) => Text = text;
}

struct MyResultBuilder : IFunctionResultBuilder<MyResult, int>
{
    public MyResult Create(int value) => new("value: " + value);
    public MyResult Create(TrapAccessor accessor) => new("trap: " + accessor.TrapCode);
}
