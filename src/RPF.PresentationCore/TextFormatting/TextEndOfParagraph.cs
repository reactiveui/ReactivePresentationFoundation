// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v10.0.13 TextEndOfParagraph.cs.
namespace System.Windows.Media.TextFormatting;

#nullable disable annotations

/// <summary>Specialized line break control used to mark the end of a paragraph.</summary>
public class TextEndOfParagraph : TextEndOfLine
{
    /// <summary>Initializes a new instance of the <see cref="TextEndOfParagraph"/> class. Omits text properties.</summary>
    /// <param name="length">The number of characters in the run.</param>
    public TextEndOfParagraph(int length)
        : base(length)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextEndOfParagraph"/> class. Retains optional text properties.</summary>
    /// <param name="length">The number of characters in the run.</param>
    /// <param name="textRunProperties">The optional properties for the run.</param>
    public TextEndOfParagraph(int length, TextRunProperties textRunProperties)
        : base(length, textRunProperties)
    {
    }
}
