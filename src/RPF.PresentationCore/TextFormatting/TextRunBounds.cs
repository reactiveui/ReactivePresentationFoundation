// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextBounds.cs.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Describes a bounded text run.</summary>
public sealed class TextRunBounds
{
    /// <summary>The rectangle.</summary>
    private readonly Rect _bounds;

    /// <summary>The source index.</summary>
    private readonly int _startIndex;

    /// <summary>The character count.</summary>
    private readonly int _length;

    /// <summary>The retained run.</summary>
    private readonly TextRun _textRun;

    /// <summary>Initializes a new instance of the <see cref="TextRunBounds"/> class.</summary>
    /// <param name="bounds">The rectangle.</param>
    /// <param name="startIndex">The start index.</param>
    /// <param name="endIndex">The end index.</param>
    /// <param name="textRun">The run.</param>
    [SuppressMessage("Style", "SST2241", Justification = "A primary constructor would expose WPF's internal construction publicly.")]
    internal TextRunBounds(Rect bounds, int startIndex, int endIndex, TextRun textRun)
    {
        _bounds = bounds;
        _startIndex = startIndex;
        _length = unchecked(endIndex - startIndex);
        _textRun = textRun;
    }

    /// <summary>Gets the source index.</summary>
    public int TextSourceCharacterIndex => _startIndex;

    /// <summary>Gets the character count.</summary>
    public int Length => _length;

    /// <summary>Gets the rectangle.</summary>
    public Rect Rectangle => _bounds;

    /// <summary>Gets the retained run.</summary>
    public TextRun TextRun => _textRun;
}
