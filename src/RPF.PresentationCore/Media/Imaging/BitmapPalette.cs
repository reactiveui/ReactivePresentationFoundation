// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Threading;

namespace System.Windows.Media.Imaging;

#nullable disable annotations

/// <summary>Holds the colors of an indexed bitmap palette, which has one to 256 colors.</summary>
public sealed class BitmapPalette : DispatcherObject
{
    /// <summary>The most colors a palette can hold.</summary>
    private const int MaxColorCount = 256;

    /// <summary>The message for a palette with an invalid number of colors.</summary>
    private const string InvalidCountMessage = "Cannot create a palette with less than 1 color or more than 256 colors.";

    /// <summary>Stores the colors of the palette, which cannot change.</summary>
    private readonly ReadOnlyCollection<Color> _colors;

    /// <summary>Initializes a new instance of the <see cref="BitmapPalette"/> class that holds a copy of the colors provided.</summary>
    /// <param name="colors">The colors of the palette, which must hold from one to 256 colors.</param>
    public BitmapPalette(IList<Color> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        if (!IsValidColorCount(colors.Count))
        {
            throw new InvalidOperationException(InvalidCountMessage);
        }

        _colors = new(new List<Color>(colors));
    }

    /// <summary>Initializes a new instance of the <see cref="BitmapPalette"/> class with the optimal colors of a bitmap, found by median cut.</summary>
    /// <param name="bitmapSource">The bitmap to read the palette from.</param>
    /// <param name="maxColorCount">The most colors the palette may hold, from one to 256.</param>
    public BitmapPalette(BitmapSource bitmapSource, int maxColorCount)
    {
        ArgumentNullException.ThrowIfNull(bitmapSource);
        if (!IsValidColorCount(maxColorCount))
        {
            throw new InvalidOperationException(InvalidCountMessage);
        }

        byte[] pixels = ColorConvertedBitmap.GetStraightPixels(bitmapSource, bitmapSource.PixelWidth, bitmapSource.PixelHeight);
        _colors = new(MedianCutQuantizer.CreatePalette(pixels, maxColorCount));
    }

    /// <summary>Gets the colors of the palette, which cannot be changed.</summary>
    public IList<Color> Colors => _colors;

    /// <summary>Reports whether a palette can hold a number of colors, which is from one to 256.</summary>
    /// <param name="count">The number of colors.</param>
    /// <returns>Whether the number of colors is valid.</returns>
    private static bool IsValidColorCount(int count) => count is >= 1 and <= MaxColorCount;
}

#nullable restore annotations
