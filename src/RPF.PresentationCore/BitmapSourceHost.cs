// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation;

/// <summary>Provides bitmap snapshot services for RPF image decoder hosts.</summary>
/// <remarks>This is an additive RPF host extension, not a WPF API.</remarks>
public static class BitmapSourceHost
{
    /// <summary>Combines original encoded bytes with an independently owned native pixel snapshot.</summary>
    /// <param name="encodedBytes">The original encoded image.</param>
    /// <param name="decodedPixels">The initialized native pixel snapshot.</param>
    /// <returns>An independent bitmap preserving both encoded bytes and native pixels.</returns>
    public static BitmapSource CreateEncodedSnapshot(ReadOnlySpan<byte> encodedBytes, BitmapSource decodedPixels) =>
        BitmapSource.CreateEncodedSnapshot(encodedBytes, decodedPixels);
}
