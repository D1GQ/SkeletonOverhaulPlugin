using UnityEngine;

namespace SkeletonOverhaul.Utilities;

/// <summary>
/// Provides utility methods for working with Untiy Colors.
/// </summary>
internal static class ColorUtils
{
    internal static Color LerpColor(this Color[] colors, float t, bool reverse = false)
    {
        if (colors.Length == 0)
            return Color.white;

        if (colors.Length == 1)
            return colors[0];

        t = Mathf.Clamp01(t);
        if (reverse)
            t = 1f - t;

        float scaled = t * (colors.Length - 1);
        int index = Mathf.Min((int)scaled, colors.Length - 2);

        return Color.Lerp(colors[index], colors[index + 1], scaled - index);
    }
}
