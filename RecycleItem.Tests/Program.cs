using System;
using RecycleItem;

static void Check(bool ok, string msg) { if (!ok) { Console.Error.WriteLine("FAIL: " + msg); Environment.Exit(1); } }

var rng = new Random(42);
const int N = 200_000;
long total = 0; int min = int.MaxValue, max = 0;
for (int i = 0; i < N; i++) { int s = Roll.Shards(rng, 0.2, 3, 5, -1); total += s; if (s > 0) { min = Math.Min(min, s); max = Math.Max(max, s); } }
double mean = (double)total / N;
Check(Math.Abs(mean - 0.8) < 0.02, $"mean {mean} != ~0.8");
Check(min == 3 && max == 5, $"range {min}-{max}");
Check(Roll.Shards(rng, 1.0, 3, 5, 0) == 0, "cap 0 must give nothing");
for (int i = 0; i < 1000; i++) Check(Roll.Shards(rng, 1.0, 3, 5, 2) <= 2, "cap 2 exceeded");
Check(Roll.Shards(rng, 0.0, 3, 5, -1) == 0, "chance 0");
Console.WriteLine($"OK mean={mean:F3}");
