using System;

namespace RecycleItem;

/// <summary>Turns Grindle's brown into verdigris. Kept free of game types so it can be tested.</summary>
public static class Recolor
{
    /// <summary>Only coloured pixels change: the white eyes, grey antennae and black outline have no saturation.</summary>
    public static (byte r, byte g, byte b) Pixel(byte r, byte g, byte b)
    {
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        if (max == 0) return (r, g, b);
        // Fades in between 20 % and 40 % saturation, so edges stay smooth.
        float weight = Math.Clamp(((max - min) / max - 0.2f) / 0.2f, 0f, 1f);
        byte Mix(byte from, float tint) => (byte)(from + (Math.Min(max * 1.15f * tint, 255f) - from) * weight);
        return (Mix(r, 0.35f), Mix(g, 0.85f), Mix(b, 0.72f));
    }
}
