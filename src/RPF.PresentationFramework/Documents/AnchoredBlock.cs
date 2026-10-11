// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds a block that is anchored at a position in the flow of a document.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "Preserves the genuine WPF abstract base class for flow anchors.")]
[ContentProperty("Blocks")]
public abstract class AnchoredBlock : Inline
{
    /// <summary>Identifies the BorderBrush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush),
        typeof(Brush),
        typeof(AnchoredBlock),
        new(null));

    /// <summary>Identifies the BorderThickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(AnchoredBlock),
        new(default(Thickness)));

    /// <summary>Identifies the LineHeight dependency property.</summary>
    public static readonly DependencyProperty LineHeightProperty = DependencyProperty.Register(
        nameof(LineHeight),
        typeof(double),
        typeof(AnchoredBlock),
        new(double.NaN));

    /// <summary>Identifies the LineStackingStrategy dependency property.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = DependencyProperty.Register(
        nameof(LineStackingStrategy),
        typeof(LineStackingStrategy),
        typeof(AnchoredBlock),
        new(LineStackingStrategy.BlockLineHeight));

    /// <summary>Identifies the Margin dependency property.</summary>
    public static readonly DependencyProperty MarginProperty = DependencyProperty.Register(
        nameof(Margin),
        typeof(Thickness),
        typeof(AnchoredBlock),
        new(default(Thickness)));

    /// <summary>Identifies the Padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(AnchoredBlock),
        new(default(Thickness)));

    /// <summary>Identifies the TextAlignment dependency property.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
        nameof(TextAlignment),
        typeof(TextAlignment),
        typeof(AnchoredBlock),
        new(TextAlignment.Left));

    /// <summary>Stores the blocks of the anchored block.</summary>
    private BlockCollection _blocks;

    /// <summary>Initializes a new instance of the <see cref="AnchoredBlock"/> class.</summary>
    /// <param name="block">The block to anchor, or null for none.</param>
    /// <param name="insertionPosition">The position in the flow where the block is anchored, or null for none.</param>
    protected AnchoredBlock(Block block, TextPointer insertionPosition)
    {
        if (block is not null)
        {
            Blocks.Add(block);
        }

        InsertionPosition = insertionPosition;
    }

    /// <summary>Gets the blocks of the anchored block.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => _blocks ??= new(this);

    /// <summary>Gets or sets the brush of the border around the anchored block.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the border around the anchored block.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the height of each line of the anchored block.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    /// <summary>Gets or sets how the lines of the anchored block are stacked.</summary>
    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    /// <summary>Gets or sets the margin around the anchored block.</summary>
    public Thickness Margin
    {
        get => (Thickness)GetValue(MarginProperty);
        set => SetValue(MarginProperty, value);
    }

    /// <summary>Gets or sets the padding inside the anchored block.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets or sets the alignment of the anchored block text.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets the position in the flow where the block is anchored, or null when none was given.</summary>
    internal TextPointer InsertionPosition { get; }

    /// <summary>Gets the content of the anchored block, which is its blocks.</summary>
    internal override IEnumerable<TextElement> Children => Blocks;

    /// <summary>Reports whether the blocks of the anchored block should be serialized.</summary>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>Whether the manager has no XML writer.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBlocks(XamlDesignerSerializationManager manager) => manager is not null && manager.XmlWriter is null;
}

#nullable restore annotations
