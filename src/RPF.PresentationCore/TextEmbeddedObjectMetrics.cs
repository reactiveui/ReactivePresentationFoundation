// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Describes the dimensions and baseline of an embedded text object.</summary>
/// <param name="width">The object width.</param>
/// <param name="height">The object height.</param>
/// <param name="baseline">The object baseline relative to the run height.</param>
public class TextEmbeddedObjectMetrics(double width, double height, double baseline)
{
    /// <summary>Stores the object width.</summary>
    private readonly double _width = width;

    /// <summary>Stores the object height.</summary>
    private readonly double _height = height;

    /// <summary>Stores the object baseline.</summary>
    private readonly double _baseline = baseline;

    /// <summary>Gets the object width.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public double Width => _width;

    /// <summary>Gets the object height.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public double Height => _height;

    /// <summary>Gets the object baseline relative to the run height.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Preserves canonical explicit getter metadata without compiler-generated accessor attributes.")]
    public double Baseline => _baseline;
}
