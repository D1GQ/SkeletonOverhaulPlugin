
using UnityEngine;

namespace SkeletonOverhaul.Utilities;

/// <summary>
/// Provides extension methods for formatting strings with rich text tags.
/// </summary>
internal static class StringUtils
{
    /// <summary>
    /// Wraps a string in a size tag using the specified percentage.
    /// </summary>
    /// <param name="str">The string to format.</param>
    /// <param name="size">The font size percentage to apply.</param>
    /// <returns>The string wrapped in a size tag.</returns>
    internal static string Size(this string str, float size) => $"<size={size}%>{str}</size>";

    /// <summary>
    /// Wraps a string in a color tag using the specified Unity color.
    /// </summary>
    /// <param name="str">The string to format.</param>
    /// <param name="color">The color to apply.</param>
    /// <returns>The string wrapped in a color tag.</returns>
    internal static string ToColor(this string str, Color color) => $"<{color.ToHex()}>{str}</color>";

    /// <summary>
    /// Wraps a string in a color tag using the specified hexadecimal color value.
    /// </summary>
    /// <param name="str">The string to format.</param>
    /// <param name="hex">The hexadecimal color value to apply.</param>
    /// <returns>The string wrapped in a color tag.</returns>
    internal static string ToColor(this string str, string hex) => $"<{hex}>{str}</color>";
}
