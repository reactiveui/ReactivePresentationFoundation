// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Groups the rows of a table.</summary>
[ContentProperty("Rows")]
public class TableRowGroup : TextElement
{
    /// <summary>Stores the rows of the group.</summary>
    private TableRowCollection _rows;

    /// <summary>Gets the rows of the group.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public TableRowCollection Rows => _rows ??= new(this);

    /// <summary>Gets the content of the group, which is its rows.</summary>
    internal override IEnumerable<TextElement> Children => Rows;

    /// <summary>Gets the owning document, which is found through the logical parent because the collections of the table elements do not set a physical parent.</summary>
    internal override FlowDocument RootDocument => ((PhysicalParent ?? Parent) as TextElement)?.RootDocument;

    /// <summary>Reports whether the rows of the group should be serialized.</summary>
    /// <returns>Whether the group has rows.</returns>
    public bool ShouldSerializeRows() => Rows.Count > 0;
}

#nullable restore annotations
