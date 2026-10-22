// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.13, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>
/// Supplies character data and formatting properties to a text formatting engine.
/// Text is retrieved through <see cref="GetTextRun(int)"/>, allowing derived classes to virtualize their text.
/// </summary>
public abstract class TextSource
{
    /// <summary>Stores the current pixels-per-DIP value.</summary>
    private double _pixelsPerDip = TextDpi.DefaultPixelsPerDip;

    /// <summary>Initializes a new instance of the <see cref="TextSource"/> class.</summary>
    protected TextSource()
    {
    }

    /// <summary>Gets or sets the pixels-per-DIP value at which text is rendered.</summary>
    /// <remarks>
    /// Derived classes should update this value when the display DPI changes. The initial value uses the
    /// system display scale supplied by the platform bootstrap, with a 96-DPI fallback when unavailable.
    /// </remarks>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves WPF's explicit get/set accessor metadata without compiler-generated accessor attributes.")]
    public double PixelsPerDip
    {
        get => _pixelsPerDip;
        set => _pixelsPerDip = value;
    }

    /// <summary>Gets the text run beginning at the specified source character index.</summary>
    /// <param name="textSourceCharacterIndex">The index at which text retrieval starts.</param>
    /// <returns>The text run corresponding to the specified source index.</returns>
    public abstract TextRun GetTextRun(int textSourceCharacterIndex);

    /// <summary>Gets the text span immediately before the specified source character index.</summary>
    /// <param name="textSourceCharacterIndexLimit">The index at which the preceding text retrieval ends.</param>
    /// <returns>The text span immediately before the specified source index.</returns>
    /// <remarks>
    /// Return an empty character buffer range when the span contains no text, such as for an inline object
    /// or hidden run. Return a zero-length text span when nothing precedes the specified index.
    /// </remarks>
    public abstract TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit);

    /// <summary>Maps a source character index to a text effect character index.</summary>
    /// <param name="textSourceCharacterIndex">The source character index to map.</param>
    /// <returns>The corresponding text effect character index.</returns>
    public abstract int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex);
}
