// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 TextCollapsingProperties.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Describes a range of collapsed characters and their original total width.</summary>
public sealed class TextCollapsedRange
{
    /// <summary>Stores the first collapsed character index.</summary>
    private readonly int _cp;

    /// <summary>Stores the number of collapsed characters.</summary>
    private readonly int _length;

    /// <summary>Stores the original width of the collapsed characters.</summary>
    private readonly double _width;

    /// <summary>Initializes a new instance of the <see cref="TextCollapsedRange"/> class.</summary>
    /// <param name="cp">The first collapsed character index.</param>
    /// <param name="length">The number of collapsed characters.</param>
    /// <param name="width">The original total width of the collapsed characters.</param>
    [SuppressMessage("Style", "SST2241", Justification = "A primary constructor on the public class would expose the canonical internal constructor as public.")]
    internal TextCollapsedRange(int cp, int length, double width)
    {
        _cp = cp;
        _length = length;
        _width = width;
    }

    /// <summary>Gets the text source index of the first collapsed character.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public int TextSourceCharacterIndex => _cp;

    /// <summary>Gets the number of collapsed characters.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public int Length => _length;

    /// <summary>Gets the original total width of the collapsed character range.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessor preserves canonical metadata without CompilerGeneratedAttribute.")]
    public double Width => _width;
}

#nullable restore annotations
