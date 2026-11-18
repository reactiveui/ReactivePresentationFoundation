// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups bold inline content.</summary>
public class Bold : Span
{
    /// <summary>Initializes static members of the <see cref="Bold"/> class: its default style key.</summary>
    static Bold() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Bold), new FrameworkPropertyMetadata(typeof(Bold)));

    /// <summary>Initializes a new instance of the <see cref = "Bold"/> class.</summary>
    public Bold() => FontWeight = FontWeights.Bold;

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref = "Bold"/> class.</summary>
    /// <param name = "childInline">The child inline, or null for empty bold content.</param>
    public Bold(Inline childInline)
        : base(childInline) => FontWeight = FontWeights.Bold;

    /// <summary>Initializes a new instance of the <see cref="Bold"/> class at a document position.</summary>
    /// <param name="childInline">The child inline, or null for empty content.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    public Bold(Inline childInline, TextPointer insertionPosition)
        : this() => InitializeContent(childInline, insertionPosition);
#nullable restore annotations

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Bold"/> class around existing inline content.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The last position of the range.</param>
    public Bold(TextPointer start, TextPointer end)
        : this() => InitializeRange(start, end);
#nullable restore annotations
}
