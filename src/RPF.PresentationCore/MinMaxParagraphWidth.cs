// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 MinMaxParagraphWidth.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Describes the smallest and largest paragraph widths that can contain specified text content.</summary>
[SuppressMessage("Performance", "PSH1014", Justification = "Pinned WPF metadata declares a nonreadonly struct.")]
public struct MinMaxParagraphWidth : IEquatable<MinMaxParagraphWidth>
{
    /// <summary>Stores the smallest paragraph width.</summary>
    private readonly double _minWidth;

    /// <summary>Stores the largest paragraph width.</summary>
    private readonly double _maxWidth;

    /// <summary>Initializes a new instance of the <see cref="MinMaxParagraphWidth"/> struct.</summary>
    /// <param name="minWidth">The smallest paragraph width.</param>
    /// <param name="maxWidth">The largest paragraph width.</param>
    [SuppressMessage("Style", "SST2241", Justification = "A primary constructor on the public struct would expose the canonical internal constructor as public.")]
    internal MinMaxParagraphWidth(double minWidth, double maxWidth)
    {
        _minWidth = minWidth;
        _maxWidth = maxWidth;
    }

    /// <summary>Gets the smallest paragraph width.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF accessor has no IsReadOnlyAttribute.")]
    public double MinWidth => _minWidth;

    /// <summary>Gets the largest paragraph width.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF accessor has no IsReadOnlyAttribute.")]
    public double MaxWidth => _maxWidth;

    /// <summary>Compares both stored widths using floating-point operator equality.</summary>
    /// <param name="left">The first width pair.</param>
    /// <param name="right">The second width pair.</param>
    /// <returns>Whether both components compare equal.</returns>
    [SuppressMessage("Reliability", "SST1473", Justification = "Canonical exact comparison treats NaN as unequal and both signed zeros as equal.")]
    public static bool operator ==(MinMaxParagraphWidth left, MinMaxParagraphWidth right) =>
        left._minWidth == right._minWidth && left._maxWidth == right._maxWidth;

    /// <summary>Compares two width pairs for inequality.</summary>
    /// <param name="left">The first width pair.</param>
    /// <param name="right">The second width pair.</param>
    /// <returns>Whether either component compares unequal.</returns>
    public static bool operator !=(MinMaxParagraphWidth left, MinMaxParagraphWidth right) => !left.Equals(right);

    /// <summary>Compares this width pair with another pair.</summary>
    /// <param name="value">The width pair to compare.</param>
    /// <returns>Whether both components compare equal.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF typed equality has no IsReadOnlyAttribute.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserve the canonical public parameter name value.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserve the canonical public parameter name value.")]
    public bool Equals(MinMaxParagraphWidth value) => this == value;

    /// <summary>Compares this width pair with an object.</summary>
    /// <param name="obj">The object to compare.</param>
    /// <returns>Whether the object is a width pair whose components compare equal.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF object equality has no IsReadOnlyAttribute.")]
    public override bool Equals(object obj) => obj is MinMaxParagraphWidth other && this == other;

    /// <summary>Returns the exclusive OR of the component hash codes.</summary>
    /// <returns>The hash code.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Pinned WPF hash method has no IsReadOnlyAttribute.")]
    public override int GetHashCode() => _minWidth.GetHashCode() ^ _maxWidth.GetHashCode();
}

#nullable restore annotations
