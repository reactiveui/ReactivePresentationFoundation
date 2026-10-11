// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The normalized encoding of the profile connection space at a lookup-table boundary.</summary>
internal enum IccPcsEncoding
{
    /// <summary>XYZ encoded as unsigned fixed point with one integer bit.</summary>
    Xyz,

    /// <summary>Lab as encoded by version 4 lutAToB and lutBToA tags and by eight-bit lookup tables.</summary>
    LabV4,

    /// <summary>Lab as encoded by sixteen-bit lookup tables, which keep the version 2 encoding.</summary>
    LabLegacy,
}
