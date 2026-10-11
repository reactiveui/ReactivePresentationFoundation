// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The data colour spaces of ICC profiles the managed colour module converts.</summary>
internal enum IccColorSpace
{
    /// <summary>One gray channel.</summary>
    Gray,

    /// <summary>Red, green and blue.</summary>
    Rgb,

    /// <summary>Cyan, magenta, yellow and black.</summary>
    Cmyk,
}
