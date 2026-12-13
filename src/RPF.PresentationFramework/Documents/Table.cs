// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Shows content in rows and columns of cells.</summary>
[ContentProperty("RowGroups")]
public class Table : Block
{
    /// <summary>Identifies the CellSpacing dependency property.</summary>
    public static readonly DependencyProperty CellSpacingProperty = DependencyProperty.Register(
        nameof(CellSpacing),
        typeof(double),
        typeof(Table),
        new(DefaultCellSpacing));

    /// <summary>The space between cells when none is set.</summary>
    private const double DefaultCellSpacing = 2;

    /// <summary>Stores the columns of the table.</summary>
    private TableColumnCollection _columns;

    /// <summary>Stores the row groups of the table.</summary>
    private TableRowGroupCollection _rowGroups;

    /// <summary>Gets or sets the space between the cells of the table.</summary>
    [TypeConverter(typeof(LengthConverter))]
    public double CellSpacing
    {
        get => (double)GetValue(CellSpacingProperty);
        set => SetValue(CellSpacingProperty, value);
    }

    /// <summary>Gets the columns of the table.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableColumnCollection Columns => _columns ??= new();

    /// <summary>Gets the row groups of the table.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableRowGroupCollection RowGroups => _rowGroups ??= new(this);

    /// <summary>Gets or sets the grid of the cells that was made last, which is used again while the document and the spans of the cells are unchanged.</summary>
    internal FlowTableGrid GridCache { get; set; }

    /// <summary>Gets the content of the table, which is its row groups.</summary>
    internal override IEnumerable<TextElement> Children => RowGroups;

    /// <inheritdoc/>
    protected internal override IEnumerator LogicalChildren => RowGroups.GetEnumerator();

    /// <summary>Signals that the table is about to be initialized.</summary>
    public override void BeginInit()
    {
    }

    /// <summary>Signals that the table has been initialized.</summary>
    public override void EndInit()
    {
    }

    /// <summary>Reports whether the columns of the table should be serialized.</summary>
    /// <returns>Whether the table has columns.</returns>
    public bool ShouldSerializeColumns() => Columns.Count > 0;

    /// <summary>Creates the automation peer of the table.</summary>
    /// <returns>The table peer.</returns>
    protected override AutomationPeer OnCreateAutomationPeer() => new TableAutomationPeer(this);
}

#nullable restore annotations
