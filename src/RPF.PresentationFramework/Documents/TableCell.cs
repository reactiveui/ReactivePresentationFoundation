// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds the content of one cell of a table row.</summary>
[ContentProperty("Blocks")]
public class TableCell : TextElement
{
    /// <summary>Identifies the BorderBrush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(
        nameof(BorderBrush),
        typeof(Brush),
        typeof(TableCell),
        new(null));

    /// <summary>Identifies the BorderThickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(
        nameof(BorderThickness),
        typeof(Thickness),
        typeof(TableCell),
        new(default(Thickness)));

    /// <summary>Identifies the ColumnSpan dependency property.</summary>
    public static readonly DependencyProperty ColumnSpanProperty = DependencyProperty.Register(
        nameof(ColumnSpan),
        typeof(int),
        typeof(TableCell),
        new(DefaultSpan, OnSpanChanged));

    /// <summary>Identifies the FlowDirection dependency property.</summary>
    public static readonly DependencyProperty FlowDirectionProperty = Block.FlowDirectionProperty.AddOwner(typeof(TableCell));

    /// <summary>Identifies the LineHeight dependency property.</summary>
    public static readonly DependencyProperty LineHeightProperty = Block.LineHeightProperty.AddOwner(typeof(TableCell));

    /// <summary>Identifies the LineStackingStrategy dependency property.</summary>
    public static readonly DependencyProperty LineStackingStrategyProperty = Block.LineStackingStrategyProperty.AddOwner(typeof(TableCell));

    /// <summary>Identifies the Padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(TableCell),
        new(default(Thickness)));

    /// <summary>Identifies the RowSpan dependency property.</summary>
    public static readonly DependencyProperty RowSpanProperty = DependencyProperty.Register(
        nameof(RowSpan),
        typeof(int),
        typeof(TableCell),
        new(DefaultSpan, OnSpanChanged));

    /// <summary>Identifies the TextAlignment dependency property.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = Block.TextAlignmentProperty.AddOwner(typeof(TableCell));

    /// <summary>The number of columns or rows a cell spans when none is set.</summary>
    private const int DefaultSpan = 1;

    /// <summary>Stores the blocks of the cell.</summary>
    private BlockCollection _blocks;

    /// <summary>Initializes a new instance of the <see cref="TableCell"/> class.</summary>
    public TableCell()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TableCell"/> class that holds a block.</summary>
    /// <param name="blockItem">The block of the cell.</param>
    public TableCell(Block blockItem)
    {
        Blocks.Add(blockItem);
    }

    /// <summary>Gets the blocks of the cell.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public BlockCollection Blocks => _blocks ??= new(this);

    /// <summary>Gets or sets the brush of the border around the cell.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the thickness of the border around the cell.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets the number of columns the cell spans.</summary>
    public int ColumnSpan
    {
        get => (int)GetValue(ColumnSpanProperty);
        set => SetValue(ColumnSpanProperty, value);
    }

    /// <summary>Gets or sets the direction in which the cell content flows.</summary>
    public FlowDirection FlowDirection
    {
        get => (FlowDirection)GetValue(FlowDirectionProperty);
        set => SetValue(FlowDirectionProperty, value);
    }

    /// <summary>Gets or sets the height of each line of the cell.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double LineHeight
    {
        get => (double)GetValue(LineHeightProperty);
        set => SetValue(LineHeightProperty, value);
    }

    /// <summary>Gets or sets how the lines of the cell are stacked.</summary>
    public LineStackingStrategy LineStackingStrategy
    {
        get => (LineStackingStrategy)GetValue(LineStackingStrategyProperty);
        set => SetValue(LineStackingStrategyProperty, value);
    }

    /// <summary>Gets or sets the padding inside the cell.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets or sets the number of rows the cell spans.</summary>
    public int RowSpan
    {
        get => (int)GetValue(RowSpanProperty);
        set => SetValue(RowSpanProperty, value);
    }

    /// <summary>Gets or sets the alignment of the cell text.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets the content of the cell, which is its blocks.</summary>
    internal override IEnumerable<TextElement> Children => Blocks;

    /// <summary>Gets the owning document, which is found through the logical parent because the collections of the table elements do not set a physical parent.</summary>
    internal override FlowDocument RootDocument => ((PhysicalParent ?? Parent) as TextElement)?.RootDocument;

    /// <summary>Creates the automation peer of the cell.</summary>
    /// <returns>The table cell peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new TableCellAutomationPeer(this);

    /// <summary>Notes a change of the span of a cell, so that grids made before it are not used again.</summary>
    /// <param name="sender">The cell.</param>
    /// <param name="args">The change.</param>
    private static void OnSpanChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args) => FlowTableGrid.NoteChange();
}

#nullable restore annotations
