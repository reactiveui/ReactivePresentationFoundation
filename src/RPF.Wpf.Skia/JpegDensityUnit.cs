// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia;

/// <summary>Represents a JPEG resolution unit.</summary>
internal enum JpegDensityUnit
{
    /// <summary>There is no physical density.</summary>
    Unspecified,
    /// <summary>Density is measured per inch.</summary>
    Inch,
    /// <summary>Density is measured per centimeter.</summary>
    Centimeter,
}
