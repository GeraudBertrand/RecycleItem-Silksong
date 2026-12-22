using System;

namespace RecycleItem;

/// <summary>Pure drop logic, kept free of game types so it can be tested.</summary>
public static class Roll
{
    /// <summary>Shards to grant for one hit; 0 if no drop. Never exceeds <paramref name="remainingCap"/> (negative cap = unlimited).</summary>
    public static int Shards(Random rng, double chance, int min, int max, int remainingCap)
    {
        if (remainingCap == 0 || rng.NextDouble() >= chance) return 0;
        int lo = Math.Max(0, Math.Min(min, max)), hi = Math.Max(min, max);
        int n = rng.Next(lo, hi + 1);
        return remainingCap < 0 ? n : Math.Min(n, remainingCap);
    }
}
