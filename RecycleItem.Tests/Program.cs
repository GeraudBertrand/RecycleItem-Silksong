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

// Quest order: one step at a time, in order, never past the end.
var step = QuestProgress.Parse(0);
foreach (QuestStep from in Enum.GetValues<QuestStep>())
{
    Check(step == from, $"quest is at {step}, expected {from}");
    foreach (QuestStep other in Enum.GetValues<QuestStep>())
        if (other != step) Check(QuestProgress.Advance(step, other) == step, $"{other} moved the quest from {step}");
    step = QuestProgress.Advance(step, from);
}
Check(step == QuestStep.Done, $"quest ends at {step}");
Check(QuestProgress.Parse(-1) == QuestStep.NotStarted && QuestProgress.Parse(99) == QuestStep.Done, "bad saved values");
// Recolour: brown turns green, eyes, antennae and outline stay as they are.
var (r, g, b) = Recolor.Pixel(106, 68, 50);
Check(g > b && b > r, $"brown became {r},{g},{b}");
foreach (var p in new (byte, byte, byte)[] { (255, 255, 255), (0, 0, 0), (190, 185, 172) })
    Check(Recolor.Pixel(p.Item1, p.Item2, p.Item3) == p, $"{p} changed");
Console.WriteLine($"OK mean={mean:F3}");
