// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Identifies what a laid out flow block box shows.</summary>
internal enum FlowBlockKind
{
    /// <summary>The whole document.</summary>
    Document,

    /// <summary>A paragraph.</summary>
    Paragraph,

    /// <summary>A section.</summary>
    Section,

    /// <summary>A list.</summary>
    List,

    /// <summary>A list item.</summary>
    ListItem,

    /// <summary>A table.</summary>
    Table,

    /// <summary>The background of a table column.</summary>
    Column,

    /// <summary>A table row group.</summary>
    RowGroup,

    /// <summary>A table row.</summary>
    Row,

    /// <summary>A table cell.</summary>
    Cell,

    /// <summary>A block that holds a user interface element.</summary>
    UIContainer,

    /// <summary>A floater anchored in a paragraph.</summary>
    Floater,

    /// <summary>A figure anchored in a paragraph.</summary>
    Figure,
}
