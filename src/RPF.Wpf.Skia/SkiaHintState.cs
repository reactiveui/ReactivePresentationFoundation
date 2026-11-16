// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Tracks the rendering hints in effect for the visual being drawn on the current thread.</summary>
internal static class SkiaHintState
{
    /// <summary>The hints of the visual being rendered.</summary>
    [ThreadStatic]
    private static SkiaRenderHints _current;

    /// <summary>Gets or sets the hints in effect for the visual currently being rendered on this thread.</summary>
    internal static SkiaRenderHints Current
    {
        get => _current;
        set => _current = value;
    }

    /// <summary>Gets a value indicating whether geometry should be antialiased.</summary>
    internal static bool Antialias => _current.EdgeMode != EdgeMode.Aliased;

    /// <summary>Gets the image sampling selected by the current bitmap scaling mode.</summary>
    internal static SKSamplingOptions ImageSampling => _current.BitmapScalingMode switch
    {
        BitmapScalingMode.NearestNeighbor => new(SKFilterMode.Nearest),
        BitmapScalingMode.Fant => new(SKFilterMode.Linear, SKMipmapMode.Linear),
        _ => new(SKFilterMode.Linear),
    };

    /// <summary>Applies the current text rendering and hinting hints to a font about to be drawn.</summary>
    /// <param name="font">The font to configure; left untouched when every hint is automatic.</param>
    internal static void ApplyToFont(SKFont font)
    {
        var hints = _current;
        font.Edging = hints.TextRenderingMode switch
        {
            TextRenderingMode.Aliased => SKFontEdging.Alias,
            TextRenderingMode.Grayscale => SKFontEdging.Antialias,
            TextRenderingMode.ClearType => SKFontEdging.SubpixelAntialias,
            _ => hints.ClearTypeHint == ClearTypeHint.Enabled ? SKFontEdging.SubpixelAntialias : font.Edging,
        };
        if (hints.TextHintingMode == TextHintingMode.Fixed)
        {
            font.Hinting = SKFontHinting.Full;
            font.Subpixel = false;
        }
        else if (hints.TextHintingMode == TextHintingMode.Animated)
        {
            font.Hinting = SKFontHinting.None;
            font.Subpixel = true;
        }
    }
}
