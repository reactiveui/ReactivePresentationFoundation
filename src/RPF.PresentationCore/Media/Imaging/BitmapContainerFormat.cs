// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Identifies a built-in bitmap container.</summary>
internal enum BitmapContainerFormat
{
    /// <summary>The container is not a built-in format.</summary>
    Unknown,

    /// <summary>Portable Network Graphics.</summary>
    Png,

    /// <summary>Windows bitmap.</summary>
    Bmp,

    /// <summary>Graphics Interchange Format.</summary>
    Gif,

    /// <summary>Joint Photographic Experts Group.</summary>
    Jpeg,

    /// <summary>Tagged Image File Format.</summary>
    Tiff,

    /// <summary>Windows icon.</summary>
    Icon,

    /// <summary>Windows Media Photo (JPEG XR).</summary>
    Wmp,
}
