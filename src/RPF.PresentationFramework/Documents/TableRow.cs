// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds the cells of one table row.</summary>
[ContentProperty("Cells")]
public class TableRow : TextElement
{
    /// <summary>Stores the cells of the row.</summary>
    private TableCellCollection _cells;

    /// <summary>Gets the cells of the row.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableCellCollection Cells => _cells ??= new(this);

    /// <summary>Gets the content of the row, which is its cells.</summary>
    internal override IEnumerable<TextElement> Children => Cells;

    /// <summary>Gets the owning document, which is found through the logical parent because the collections of the table elements do not set a physical parent.</summary>
    internal override FlowDocument RootDocument => ((PhysicalParent ?? Parent) as TextElement)?.RootDocument;

    /// <summary>Reports whether the cells of the row should be serialized.</summary>
    /// <returns>Whether the row has cells.</returns>
    public bool ShouldSerializeCells() => Cells.Count > 0;
}

#nullable restore annotations
