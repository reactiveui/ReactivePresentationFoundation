// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextTrailingWordEllipsis.cs.
#nullable disable annotations

namespace System.Windows.Media.TextFormatting;

/// <summary>Describes word-level trailing collapse using an ellipsis symbol.</summary>
public class TextTrailingWordEllipsis : TextCollapsingProperties
{
    /// <summary>The horizontal ellipsis character.</summary>
    private const string StringHorizontalEllipsis = "\x2026";

    /// <summary>The requested collapse width.</summary>
    private readonly double _width;

    /// <summary>The retained ellipsis character run.</summary>
    private readonly TextRun _ellipsis;

    /// <summary>Initializes a new instance of the <see cref="TextTrailingWordEllipsis"/> class.</summary>
    /// <param name="width">The width constraint for collapsing.</param>
    /// <param name="textRunProperties">The formatting properties for the ellipsis symbol.</param>
    public TextTrailingWordEllipsis(double width, TextRunProperties textRunProperties)
    {
        _width = width;
        _ellipsis = new TextCharacters(StringHorizontalEllipsis, textRunProperties);
    }

    /// <inheritdoc />
    public sealed override double Width => _width;

    /// <inheritdoc />
    public sealed override TextRun Symbol => _ellipsis;

    /// <inheritdoc />
    public sealed override TextCollapsingStyle Style => TextCollapsingStyle.TrailingWord;
}
