// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups formatted inline content.</summary>
[Markup.ContentProperty(nameof(Inlines))]
[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]
public class Span : Inline
{
    /// <summary>Stores the lazily initialized inline children.</summary>
    private InlineCollection? _inlines;

    /// <summary>Initializes a new instance of the <see cref = "Span"/> class.</summary>
    public Span()
    {
    }

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref = "Span"/> class.</summary>
    /// <param name = "childInline">The child inline, or null for an empty span.</param>
    public Span(Inline childInline)
        : this(childInline, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Span"/> class at a document position.</summary>
    /// <param name="childInline">The child inline, or null for an empty span.</param>
    /// <param name="insertionPosition">The insertion position, or null for detached content.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("StyleSharp", "SST2403", Justification = "The WPF constructor inserts at the requested document position before adding child content.")]
    public Span(Inline childInline, TextPointer insertionPosition)
#nullable restore annotations
        => InitializeContent(childInline, insertionPosition);

#nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref="Span"/> class around existing inline content.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The last position of the range.</param>
    public Span(TextPointer start, TextPointer end) => InitializeRange(start, end);
#nullable restore annotations

#nullable disable annotations
    /// <summary>Gets the child inlines.</summary>
    [ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Content)]
    public InlineCollection Inlines => (_inlines ??= new(this)).CreateView(this);
#nullable restore annotations

    /// <summary>Gets the child inlines without a view of their own.</summary>
    internal InlineCollection InlineItems => _inlines ??= new(this);

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => _inlines ??= new(this);

    /// <summary>Determines whether the designer should serialize this span's inline collection.</summary>
    /// <param name="manager">The designer serialization manager, which may be null.</param>
    /// <returns>Whether the manager requests serialization without an XML writer.</returns>
    [ComponentModel.EditorBrowsable(ComponentModel.EditorBrowsableState.Never)]
#nullable disable annotations
    public bool ShouldSerializeInlines(Markup.XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;
#nullable restore annotations

    /// <summary>Attaches this initialized formatting element around existing inline content.</summary>
    /// <param name="start">The first position of the range.</param>
    /// <param name="end">The last position of the range.</param>
    internal void InitializeRange(TextPointer start, TextPointer end) => TextPointer.WrapRange(this, start, end);

    /// <summary>Inserts initialized inline formatting before assigning optional child content.</summary>
    /// <param name="childInline">The optional child.</param>
    /// <param name="insertionPosition">The optional insertion position.</param>
    internal void InitializeContent(Inline? childInline, TextPointer? insertionPosition)
    {
        var document = insertionPosition?.Document;
        document?.BeginChange();
        try
        {
            if (insertionPosition is not null)
            {
                insertionPosition.Document.InsertInline(insertionPosition, this);
            }

            if (childInline is not null)
            {
                Inlines.Add(childInline);
            }
        }
        finally
        {
            document?.EndChange();
        }
    }
}
