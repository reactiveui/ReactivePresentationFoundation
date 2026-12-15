// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Contains a paragraph of inline content.</summary>
[Markup.ContentProperty(nameof(Inlines))]
public partial class Paragraph : Block
{
    /// <summary>Stores the lazily initialized inline children.</summary>
    private InlineCollection? _inlines;

    /// <summary>Initializes static members of the <see cref="Paragraph"/> class: its default style key.</summary>
    static Paragraph() => DefaultStyleKeyProperty.OverrideMetadata(typeof(Paragraph), new FrameworkPropertyMetadata(typeof(Paragraph)));

    /// <summary>Initializes a new instance of the <see cref = "Paragraph"/> class.</summary>
    public Paragraph()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Paragraph"/> class.</summary>
    /// <param name = "inline">The inline value.</param>
    public Paragraph(Inline inline)
        : this() => Inlines.Add(inline);

    /// <summary>Gets the paragraph's inline content.</summary>
    [ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines => (_inlines ??= new(this)).CreateView(this);

    /// <summary>Gets the inline content without a view of its own.</summary>
    internal InlineCollection InlineItems => _inlines ??= new(this);

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => _inlines ??= new(this);
}
