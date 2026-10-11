// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextEndOfSegment.cs.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Specialized text run that marks the end of a modified segment.</summary>
public class TextEndOfSegment : TextRun
{
    /// <summary>Stores the number of characters in this segment ending.</summary>
    private readonly int _length;

    /// <summary>Initializes a new instance of the <see cref="TextEndOfSegment"/> class.</summary>
    /// <param name="length">The number of characters in the run.</param>
    public TextEndOfSegment(int length)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);
        _length = length;
    }

    /// <summary>Gets the empty character buffer reference for this control run.</summary>
    public sealed override CharacterBufferReference CharacterBufferReference => default;

    /// <summary>Gets the number of characters represented by this run.</summary>
    public sealed override int Length => _length;

    /// <summary>Gets the absent properties for this control run.</summary>
    public sealed override TextRunProperties Properties => null;
}
