// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides WPF-compatible rectangle-dependent grayscale conversion.</summary>
public sealed partial class FormatConvertedBitmap
{
    /// <inheritdoc/>
    internal override byte[]? GetCopyPixelsOverride(Int32Rect region) => _ditherSource?.Convert(region, Format.BitsPerPixel);
}
