// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Holds the rendering hints that apply to one visual and are inherited by its subtree.</summary>
/// <param name="EdgeMode">The edge rendering mode.</param>
/// <param name="BitmapScalingMode">The bitmap scaling mode.</param>
/// <param name="TextRenderingMode">The text rendering mode.</param>
/// <param name="TextHintingMode">The text hinting mode.</param>
/// <param name="ClearTypeHint">The ClearType hint.</param>
internal readonly record struct SkiaRenderHints(
    EdgeMode EdgeMode,
    BitmapScalingMode BitmapScalingMode,
    TextRenderingMode TextRenderingMode,
    TextHintingMode TextHintingMode,
    ClearTypeHint ClearTypeHint)
{
    /// <summary>Combines the hints of a visual with the inherited hints; unspecified values inherit.</summary>
    /// <param name="visual">The visual whose own hints are read.</param>
    /// <param name="inherited">The hints of the parent.</param>
    /// <returns>The hints in effect for the visual.</returns>
    internal static SkiaRenderHints Resolve(Visual visual, SkiaRenderHints inherited)
    {
        var edge = VisualTreeHelper.GetEdgeMode(visual);
        var result = edge == EdgeMode.Unspecified ? inherited : inherited with { EdgeMode = edge };
        if (visual is not UIElement element)
        {
            return result;
        }

        var scaling = RenderOptions.GetBitmapScalingMode(element);
        var rendering = TextOptions.GetTextRenderingMode(element);
        var hinting = TextOptions.GetTextHintingMode(element);
        var clearType = RenderOptions.GetClearTypeHint(element);
        return result with
        {
            BitmapScalingMode = scaling == BitmapScalingMode.Unspecified ? result.BitmapScalingMode : scaling,
            TextRenderingMode = rendering == TextRenderingMode.Auto ? result.TextRenderingMode : rendering,
            TextHintingMode = hinting == TextHintingMode.Auto ? result.TextHintingMode : hinting,
            ClearTypeHint = clearType == ClearTypeHint.Auto ? result.ClearTypeHint : clearType,
        };
    }
}
