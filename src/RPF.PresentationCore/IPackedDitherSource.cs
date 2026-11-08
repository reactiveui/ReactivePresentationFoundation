// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides immutable, region-dependent packed bitmap conversion.</summary>
internal interface IPackedDitherSource
{
    /// <summary>Converts a requested pixel region.</summary>
    /// <param name="region">The requested region.</param>
    /// <param name="bits">The destination bits per pixel.</param>
    /// <returns>The tightly packed rows.</returns>
    byte[] Convert(Int32Rect region, int bits);
}
