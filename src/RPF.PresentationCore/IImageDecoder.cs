// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Decodes portable bitmap snapshots.</summary>
public interface IImageDecoder
{
    /// <summary>Decodes the first frame of an encoded image.</summary>
    /// <param name="encodedBytes">Encoded image data.</param>
    /// <returns>The decoded snapshot.</returns>
    Imaging.BitmapSource Decode(ReadOnlySpan<byte> encodedBytes);
}
