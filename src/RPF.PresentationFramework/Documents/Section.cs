// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Groups document blocks.</summary>
[Markup.ContentProperty(nameof(Blocks))]
public class Section : Block
{
    /// <summary>Stores the lazily initialized block children.</summary>
    private BlockCollection? _blocks;

    /// <summary>Initializes a new instance of the <see cref = "Section"/> class.</summary>
    public Section()
    {
    }

    #nullable disable annotations
    /// <summary>Initializes a new instance of the <see cref = "Section"/> class.</summary>
    /// <param name = "block">The block value.</param>
    public Section(Block block)
        : this()
    #nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(block);
        Blocks.Add(block);
    }

    /// <summary>Gets or sets whether the last paragraph break in serialized clipboard content is included when pasted.</summary>
    /// <remarks>
    /// This property applies only to the wrapping root <see cref="Section"/> used for clipboard serialization.
    /// Setting it on regular <see cref="Section"/> elements in documents has no effect.
    /// This is a CLR property because data binding, animation, and styling do not apply to it.
    /// </remarks>
    [ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Hidden)]
    [ComponentModel.DefaultValue(true)]
    public bool HasTrailingParagraphBreakOnPaste
    {
        get => !field;
        set => field = !value;
    }

    #nullable disable annotations
    /// <summary>Gets the grouped blocks.</summary>
    [ComponentModel.DesignerSerializationVisibility(ComponentModel.DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => (_blocks ??= new(this)).CreateView(this);
    #nullable restore annotations

    /// <summary>Gets the grouped blocks without a view of their own.</summary>
    internal BlockCollection BlockItems => _blocks ??= new(this);

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => _blocks ??= new(this);

    /// <summary>Determines whether the designer should serialize this section's block collection.</summary>
    /// <param name="manager">The designer serialization manager, which may be null.</param>
    /// <returns>Whether the manager requests serialization without an XML writer.</returns>
    [ComponentModel.EditorBrowsable(ComponentModel.EditorBrowsableState.Never)]
#nullable disable annotations
    public bool ShouldSerializeBlocks(Markup.XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;
#nullable restore annotations
}
