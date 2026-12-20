using System.Diagnostics;
using Wasmtime;

// Memory-bound work (bubble sort of N i32 in linear memory) and arithmetic-bound work (division loop),
// with signals-based traps on (default) and off.
const string Wat = """
(module
  (memory (export "memory") 1)
  (func (export "fill") (param $n i32)
    (local $i i32)
    (loop $l
      (i32.store (i32.shl (local.get $i) (i32.const 2)) (i32.sub (local.get $n) (local.get $i)))
      (br_if $l (i32.lt_u (local.tee $i (i32.add (local.get $i) (i32.const 1))) (local.get $n)))))
  (func (export "sort") (param $n i32)
    (local $i i32) (local $j i32) (local $a i32) (local $b i32) (local $p i32)
    (loop $outer
      (local.set $j (i32.const 0))
      (loop $inner
        (local.set $p (i32.shl (local.get $j) (i32.const 2)))
        (local.set $a (i32.load (local.get $p)))
        (local.set $b (i32.load offset=4 (local.get $p)))
        (if (i32.gt_s (local.get $a) (local.get $b))
          (then (i32.store (local.get $p) (local.get $b)) (i32.store offset=4 (local.get $p) (local.get $a))))
        (br_if $inner (i32.lt_u (local.tee $j (i32.add (local.get $j) (i32.const 1))) (i32.sub (i32.sub (local.get $n) (local.get $i)) (i32.const 1)))))
      (br_if $outer (i32.lt_u (local.tee $i (i32.add (local.get $i) (i32.const 1))) (i32.sub (local.get $n) (i32.const 1))))))
  (func (export "div") (param $n i32) (result i32)
    (local $i i32) (local $acc i32)
    (local.set $i (i32.const 1))
    (loop $l
      (local.set $acc (i32.add (local.get $acc) (i32.div_u (local.get $n) (local.get $i))))
      (br_if $l (i32.lt_u (local.tee $i (i32.add (local.get $i) (i32.const 1))) (local.get $n))))
    (local.get $acc))
  (func (export "nop"))
)
""";

(double sort, double div, double call) Run(bool signals)
{
    using var engine = new Engine(new Config().WithSignalsBasedTraps(signals));
    using var module = Module.FromText(engine, "b", Wat);
    using var store = new Store(engine);
    var instance = new Linker(engine).Instantiate(store, module);
    var fill = instance.GetAction<int>("fill")!;
    var sort = instance.GetAction<int>("sort")!;
    var div = instance.GetFunction<int, int>("div")!;
    var nop = instance.GetAction("nop")!;
    double Best(Action a) { double best = double.MaxValue; for (int r = 0; r < 7; r++) { var sw = Stopwatch.StartNew(); a(); best = Math.Min(best, sw.Elapsed.TotalMilliseconds); } return best; }
    var s = Best(() => { fill(7680); sort(7680); });
    var d = Best(() => div(20_000_000));
    var c = Best(() => { for (int i = 0; i < 5_000_000; i++) nop(); }) * 1e6 / 5_000_000;
    return (s, d, c);
}

for (int round = 0; round < 2; round++)
foreach (var signals in new[] { true, false })
{
    var (s, d, c) = Run(signals);
    Console.WriteLine($"signals={signals,-5}  sort {s,7:F2} ms   div {d,7:F2} ms   empty call {c,5:F1} ns");
}
