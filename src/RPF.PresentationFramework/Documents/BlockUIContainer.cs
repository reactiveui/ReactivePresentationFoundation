// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds a user interface element as a block of a flow document.</summary>
[ContentProperty("Child")]
public class BlockUIContainer : Block
{
    /// <summary>The stand-in paragraph of the text segment of this container.</summary>
    private Paragraph _segmentParagraph;

    /// <summary>Initializes a new instance of the <see cref="BlockUIContainer"/> class with no child.</summary>
    public BlockUIContainer()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BlockUIContainer"/> class that holds an element.</summary>
    /// <param name="uiElement">The element to hold.</param>
    public BlockUIContainer(UIElement uiElement)
    {
        Child = uiElement;
    }

    /// <summary>Gets or sets the element that the block holds.</summary>
    public UIElement Child { get; set; }

    /// <summary>Gets the paragraph that the text segment of this container names as its paragraph, which is never part of the document tree.</summary>
    internal Paragraph SegmentParagraph => _segmentParagraph ??= new();

    /// <summary>Gets the content of the block. A user interface element is not a text element, so there are no text children.</summary>
    internal override IEnumerable<TextElement> Children => [];
}

#nullable restore annotations
