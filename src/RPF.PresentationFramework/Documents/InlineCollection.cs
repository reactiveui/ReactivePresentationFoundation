// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Maintains inline ownership.</summary>
public class InlineCollection : TextElementCollection<Inline>
{
    /// <summary>Initializes a new instance of the <see cref = "InlineCollection"/> class.</summary>
    /// <param name = "owner">The owner value.</param>
    internal InlineCollection(TextElement owner)
        : base(owner)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="InlineCollection"/> class for a text display owner.</summary>
    /// <param name="owner">The logical text block owner.</param>
    internal InlineCollection(TextBlock owner)
        : base(owner)
    {
    }

    /// <summary>Gets the first inline, or null when the collection is empty.</summary>
#nullable disable annotations
    public Inline FirstInline => Count == 0 ? null : this[0];

    /// <summary>Gets the last inline, or null when the collection is empty.</summary>
    public Inline LastInline => Count == 0 ? null : this[Count - 1];
#nullable restore annotations

    /// <summary>Appends a text run.</summary>
    /// <param name = "text">The text.</param>
    public void Add(string text) => Add(new Run(text));

    /// <summary>Appends an implicit inline container and assigns its embedded element.</summary>
    /// <param name="uiElement">The embedded element.</param>
#nullable disable annotations
    public void Add(UIElement uiElement)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(uiElement);
        var container = new InlineUIContainer();
        Add(container);
        container.Child = uiElement;
    }
}
