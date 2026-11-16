// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds the content of one item of a list.</summary>
[ContentProperty("Blocks")]
public class ListItem : TextElement
{
    /// <summary>Identifies the BorderBrush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush),
        typeof(Brush),
        typeof(ListItem),
        new(null));

    /// <summary>Identifies the BorderThickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(ListItem),
        new(default(Thickness)));

    /// <summary>Identifies the FlowDirection dependency property.</summary>
    public static readonly DependencyProperty FlowDirectionProperty = DependencyProperty.Register(
        nameof(FlowDirection),
        typeof(FlowDirection),
        typeof(ListItem),
        new(FlowDirection.LeftToRight));

    /// <summary>Identifies the LineHeight dependency property.</summary>
    public static readonly DependencyProperty LineHeightProperty = DependencyProperty.Register(
        nameof(LineHeight),
        typeof(double),
        typeof(ListItem),
        new(double.NaN));

    /// <summary>Identifies the LineStackingStrategy dependency property.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = DependencyProperty.Register(
        nameof(LineStackingStrategy),
        typeof(LineStackingStrategy),
        typeof(ListItem),
        new(LineStackingStrategy.BlockLineHeight));

    /// <summary>Identifies the Margin dependency property.</summary>
    public static readonly DependencyProperty MarginProperty = DependencyProperty.Register(
        nameof(Margin),
        typeof(Thickness),
        typeof(ListItem),
        new(default(Thickness)));

    /// <summary>Identifies the Padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(ListItem),
        new(default(Thickness)));

    /// <summary>Identifies the TextAlignment dependency property.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = DependencyProperty.Register(
        nameof(TextAlignment),
        typeof(TextAlignment),
        typeof(ListItem),
        new(TextAlignment.Left));

    /// <summary>Stores the blocks of the list item.</summary>
    private BlockCollection _blocks;

    /// <summary>Initializes a new instance of the <see cref="ListItem"/> class.</summary>
    public ListItem()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ListItem"/> class that holds a paragraph.</summary>
    /// <param name="paragraph">The paragraph of the list item.</param>
    public ListItem(Paragraph paragraph)
    {
        Blocks.Add(paragraph);
    }

    /// <summary>Gets the blocks of the list item.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => _blocks ??= new(this);

    /// <summary>Gets or sets the brush of the border around the list item.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the border around the list item.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the direction in which the list item content flows.</summary>
    public FlowDirection FlowDirection
    {
        get => (FlowDirection)GetValue(FlowDirectionProperty);
        set => SetValue(FlowDirectionProperty, value);
    }

    /// <summary>Gets or sets the height of each line of the list item.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    /// <summary>Gets or sets how the lines of the list item are stacked.</summary>
    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    /// <summary>Gets the list that contains this list item.</summary>
    public List List => Parent as List;

    /// <summary>Gets or sets the margin around the list item.</summary>
    public Thickness Margin
    {
        get => (Thickness)GetValue(MarginProperty);
        set => SetValue(MarginProperty, value);
    }

    /// <summary>Gets the list item that follows this one in the same list, or null when there is none.</summary>
    public ListItem NextListItem => FindSibling(1);

    /// <summary>Gets or sets the padding inside the list item.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets the list item that precedes this one in the same list, or null when there is none.</summary>
    public ListItem PreviousListItem => FindSibling(-1);

    /// <summary>Gets the list items of the list that contains this one.</summary>
    public ListItemCollection SiblingListItems => List?.ListItems;

    /// <summary>Gets or sets the alignment of the list item text.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets the content of the list item, which is its blocks.</summary>
    internal override IEnumerable<TextElement> Children => _blocks ??= new(this);

    /// <summary>Reports whether the blocks of the list item should be serialized.</summary>
    /// <param name="manager">The serialization manager.</param>
    /// <returns>Whether the list item has blocks.</returns>
    public bool ShouldSerializeBlocks(XamlDesignerSerializationManager manager)
    {
        _ = manager;
        return Blocks.Count > 0;
    }

    /// <summary>Finds the list item at an offset from this one in the same list.</summary>
    /// <param name="offset">The offset, where a negative value looks backwards.</param>
    /// <returns>The list item at the offset, or null when there is none.</returns>
    private ListItem FindSibling(int offset)
    {
        var siblings = SiblingListItems;
        if (siblings is null)
        {
            return null;
        }

        var index = siblings.IndexOf(this) + offset;
        return index >= 0 && index < siblings.Count ? siblings[index] : null;
    }
}

#nullable restore annotations
