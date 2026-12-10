// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontCache/FontFaceLayoutInfo.cs.

namespace System.Windows.Media;

/// <summary>The OpenType layout features of a face that decide whether the simple text line can show it with nominal glyphs.</summary>
[Flags]
internal enum TypographyAvailabilities
{
    /// <summary>No required feature is available.</summary>
    None = 0,

    /// <summary>Some lookup of a required feature is available.</summary>
    Available = 1,

    /// <summary>A lookup of a required feature is available for ideographs.</summary>
    IdeoTypographyAvailable = 2,

    /// <summary>A lookup of a required feature is available for fast text.</summary>
    FastTextTypographyAvailable = 4,

    /// <summary>A localized form for a major language is available for fast text.</summary>
    FastTextMajorLanguageLocalizedFormAvailable = 8,

    /// <summary>A localized form for another language is available for fast text.</summary>
    FastTextExtraLanguageLocalizedFormAvailable = 16,
}
