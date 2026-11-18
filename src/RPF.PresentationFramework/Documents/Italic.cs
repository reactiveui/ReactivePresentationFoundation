// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups italic inline content.</summary>
public class Italic : Span
{
    /// <summary>Initializes static members of the <see cref="Italic"/> class: its default style key.</summary>
    static Italic() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Italic), new FrameworkPropertyMetadata(typeof(Italic)));

    /// <summary>Initializes a new instance of the <see cref = "Italic"/> class.</summary>
    public Italic() => FontStyle = FontStyles.Italic;

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref = "Italic"/> class.</summary>
    /// <param name = "childInline">The child inline, or null for empty italic content.</param>
    public Italic(Inline childInline)
        : base(childInline) => FontStyle = FontStyles.Italic;

    /// <summary>Initializes a new instance of the <see cref="Italic"/> class at a document position.</summary>
    /// <param name="childInline">The child inline, or null for empty content.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    public Italic(Inline childInline, TextPointer insertionPosition)
        : this() => InitializeContent(childInline, insertionPosition);
#nullable restore annotations

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Italic"/> class around existing inline content.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The last position of the range.</param>
    public Italic(TextPointer start, TextPointer end)
        : this() => InitializeRange(start, end);
#nullable restore annotations
}
