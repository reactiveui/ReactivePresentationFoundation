// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups underlined inline content.</summary>
public class Underline : Span
{
    /// <summary>Initializes static members of the <see cref="Underline"/> class: its default style key.</summary>
    static Underline() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Underline), new FrameworkPropertyMetadata(typeof(Underline)));

    /// <summary>Initializes a new instance of the <see cref = "Underline"/> class.</summary>
    public Underline() => TextDecorations = System.Windows.TextDecorations.Underline;

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref = "Underline"/> class.</summary>
    /// <param name = "childInline">The child inline, or null for empty underlined content.</param>
    public Underline(Inline childInline)
        : base(childInline) => TextDecorations = System.Windows.TextDecorations.Underline;

    /// <summary>Initializes a new instance of the <see cref="Underline"/> class at a document position.</summary>
    /// <param name="childInline">The child inline, or null for empty content.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    public Underline(Inline childInline, TextPointer insertionPosition)
        : this() => InitializeContent(childInline, insertionPosition);
#nullable restore annotations

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Underline"/> class around existing inline content.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The last position of the range.</param>
    public Underline(TextPointer start, TextPointer end)
        : this() => InitializeRange(start, end);
#nullable restore annotations
}
