// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextEndOfLine.cs.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Specialized text run used to mark the end of a line.</summary>
public class TextEndOfLine : TextRun
{
    /// <summary>Stores the number of characters in this line break.</summary>
    private readonly int _length;

    /// <summary>Stores the optional properties shared by this run.</summary>
    private readonly TextRunProperties _textRunProperties;

    /// <summary>Initializes a new instance of the <see cref="TextEndOfLine"/> class. Omits text properties.</summary>
    /// <param name="length">The number of characters in the run.</param>
    public TextEndOfLine(int length)
        : this(length, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextEndOfLine"/> class. Retains optional text properties.</summary>
    /// <param name="length">The number of characters in the run.</param>
    /// <param name="textRunProperties">The optional properties for the run.</param>
    public TextEndOfLine(int length, TextRunProperties textRunProperties)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(length);

        if (textRunProperties is not null && textRunProperties.Typeface is null)
        {
            throw new ArgumentNullException("textRunProperties.Typeface");
        }

        _length = length;
        _textRunProperties = textRunProperties;
    }

    /// <summary>Gets the empty character buffer reference for this control run.</summary>
    public sealed override CharacterBufferReference CharacterBufferReference => default;

    /// <summary>Gets the number of characters represented by this run.</summary>
    public sealed override int Length => _length;

    /// <summary>Gets the optional properties shared by this run.</summary>
    public sealed override TextRunProperties Properties => _textRunProperties;
}
