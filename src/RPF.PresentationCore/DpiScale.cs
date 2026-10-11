// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.0; retained source and license:
// validation/COHORTS.md (cohort DpiScaleParityV1482); license: third-party/dotnet-wpf/LICENSE.TXT.
namespace System.Windows;

/// <summary>Stores the DPI scale at which a visual is rendered.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1014", Justification = "Canonical WPF metadata declares a nonreadonly struct.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Preserve canonical nonreadonly member metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005", Justification = "Preserve inherited ValueType.Equals and canonical internal equality.")]
public struct DpiScale
{
    /// <summary>The number of pixels per inch at the default DPI scale.</summary>
    private const double DefaultPixelsPerInch = 96.0;

    /// <summary>Stores the horizontal DPI scale.</summary>
    private readonly double _dpiScaleX;

    /// <summary>Stores the vertical DPI scale.</summary>
    private readonly double _dpiScaleY;

    /// <summary>Initializes a new instance of the <see cref="DpiScale"/> struct.</summary>
    /// <param name="dpiScaleX">The scale along the X axis.</param>
    /// <param name="dpiScaleY">The scale along the Y axis.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves canonical explicit constructor and accessor metadata.")]
    public DpiScale(double dpiScaleX, double dpiScaleY)
    {
        _dpiScaleX = dpiScaleX;
        _dpiScaleY = dpiScaleY;
    }

    /// <summary>Gets the DPI scale along the X axis.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata.")]
    public double DpiScaleX => _dpiScaleX;

    /// <summary>Gets the DPI scale along the Y axis.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata.")]
    public double DpiScaleY => _dpiScaleY;

    /// <summary>Gets the number of pixels per device-independent pixel for text.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata.")]
    public double PixelsPerDip => _dpiScaleY;

    /// <summary>Gets the pixels per inch along the X axis.</summary>
    public double PixelsPerInchX => DefaultPixelsPerInch * _dpiScaleX;

    /// <summary>Gets the pixels per inch along the Y axis.</summary>
    public double PixelsPerInchY => DefaultPixelsPerInch * _dpiScaleY;

    /// <summary>Compares the horizontal and vertical DPI scales.</summary>
    /// <param name="other">The scale to compare.</param>
    /// <returns>Whether both scale components are equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "Canonical exact comparison treats NaN as unequal.")]
    internal bool Equals(DpiScale other) => _dpiScaleX == other._dpiScaleX && _dpiScaleY == other._dpiScaleY;
}
