// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Inserts a line break.</summary>
[TrimSurroundingWhitespace]
public class LineBreak : Inline
{
    /// <summary>Initializes a new instance of the <see cref="LineBreak"/> class.</summary>
    public LineBreak()
    {
    }

    #nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="LineBreak"/> class at a document position.</summary>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2403", Justification = "The WPF constructor inserts the line break at the requested document position.")]
    public LineBreak(TextPointer insertionPosition)
    #nullable restore annotations
    {
        var document = insertionPosition?.Document;
        document?.BeginChange();
        try
        {
            if (insertionPosition is not null)
            {
                insertionPosition.Document.InsertInline(insertionPosition, this);
            }
        }
        finally
        {
            document?.EndChange();
        }
    }

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => [];
}
