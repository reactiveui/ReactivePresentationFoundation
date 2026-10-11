// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Maintains inline ownership.</summary>
public partial class InlineCollection : TextElementCollection<Inline>
{
    /// <summary>The text display owner, when present.</summary>
    private readonly TextBlock? _textBlockOwner;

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
        _textBlockOwner = owner;
    }

    /// <summary>Initializes a new instance of the <see cref="InlineCollection"/> class sharing a text display's physical content.</summary>
    /// <param name="owner">The logical text block owner.</param>
    /// <param name="items">The owner's live physical content.</param>
    private InlineCollection(TextBlock owner, IList<Inline> items)
        : base(owner, items)
    {
        _textBlockOwner = owner;
    }

    /// <summary>Initializes a new instance of the <see cref="InlineCollection"/> class sharing a document element's physical content.</summary>
    /// <param name="owner">The logical document owner.</param>
    /// <param name="items">The owner's live physical content.</param>
    private InlineCollection(TextElement owner, IList<Inline> items)
        : base(owner, items)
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
#nullable disable annotations
    public void Add(string text)
#nullable restore annotations
        => AddText(text, false);

    /// <summary>Appends an implicit inline container and assigns its embedded element.</summary>
    /// <param name="uiElement">The embedded element.</param>
#nullable disable annotations
    public void Add(UIElement uiElement)
#nullable restore annotations
        => AddUIElement(uiElement, false);

    /// <summary>Creates a distinct collection view over the same physical content.</summary>
    /// <param name="owner">The logical text block owner.</param>
    /// <returns>A live collection view.</returns>
    internal InlineCollection CreateView(TextBlock owner) => new(owner, Items);

    /// <summary>Creates a distinct collection view over the same physical document content.</summary>
    /// <param name="owner">The logical document owner.</param>
    /// <returns>A live collection view.</returns>
    internal InlineCollection CreateView(TextElement owner) => new(owner, Items);

    /// <inheritdoc/>
#nullable disable annotations
    internal override int OnAdd(object value)
#nullable restore annotations
        => value switch
    {
        string text => AddText(text, true),
        UIElement uiElement => AddUIElement(uiElement, true),
        _ => base.OnAdd(value),
    };

    /// <summary>Inserts an implicit run before assigning its text.</summary>
    /// <param name="text">The appended text.</param>
    /// <param name="returnIndex">Whether the caller needs the inserted index.</param>
    /// <returns>The inserted index, or minus one when it was not requested.</returns>
    private int AddText(string text, bool returnIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_textBlockOwner?.TryAppendSimpleText(text) == true)
        {
            return returnIndex ? 0 : -1;
        }

        var run = new Run();
        var index = AddImplicitInline(run, returnIndex);
        run.Text = text;
        return index;
    }

    /// <summary>Inserts an implicit container before assigning its embedded element.</summary>
    /// <param name="uiElement">The appended child.</param>
    /// <param name="returnIndex">Whether the caller needs the inserted index.</param>
    /// <returns>The inserted index, or minus one when it was not requested.</returns>
    private int AddUIElement(UIElement uiElement, bool returnIndex)
    {
        ArgumentNullException.ThrowIfNull(uiElement);
        var container = new InlineUIContainer();
        var index = AddImplicitInline(container, returnIndex);
        container.Child = uiElement;
        return index;
    }

    /// <summary>Adds the empty wrapper using the caller's requested index behavior.</summary>
    /// <param name="inline">The new wrapper.</param>
    /// <param name="returnIndex">Whether to calculate its inserted index.</param>
    /// <returns>The inserted index, or minus one when it was not requested.</returns>
    private int AddImplicitInline(Inline inline, bool returnIndex)
    {
        if (returnIndex)
        {
            return base.OnAdd(inline);
        }

        Add(inline);
        return -1;
    }
}
