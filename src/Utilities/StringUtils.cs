using UnityEngine;

namespace SkeletonOverhaul.Utilities;

internal static class StringUtils
{
    internal static string Size(this string str, float size) => $"<size={size}%>{str}</size>";
    internal static string ToColor(this string str, Color color) => $"<{color.ToHex()}>{str}</color>";
    internal static string ToColor(this string str, string hex) => $"<{hex}>{str}</color>";
}
