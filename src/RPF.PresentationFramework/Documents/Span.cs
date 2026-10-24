// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups formatted inline content.</summary>
[Markup.ContentProperty(nameof(Inlines))]
public class Span : Inline
{
    /// <summary>Stores the lazily initialized inline children.</summary>
    private InlineCollection? _inlines;

    /// <summary>Initializes a new instance of the <see cref = "Span"/> class.</summary>
    public Span()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "Span"/> class.</summary>
    /// <param name = "childInline">The childInline value.</param>
    public Span(Inline childInline)
        : this() => Inlines.Add(childInline);

    /// <summary>Gets the child inlines.</summary>
    [ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines => _inlines ??= new(this);

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => Inlines;
}
