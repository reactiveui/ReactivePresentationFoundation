// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedElement.cs.
namespace System.Windows.Documents;

/// <summary>The kind of an element of the flow view of a fixed page, named after the flow element that WPF gives it.</summary>
internal enum FixedFlowKind
{
    /// <summary>A section, which holds blocks: the page itself or a section of the page structure.</summary>
    Section,

    /// <summary>A paragraph of text: a run of <c>Glyphs</c> elements.</summary>
    Paragraph,

    /// <summary>A list, which holds list items.</summary>
    List,

    /// <summary>An item of a list.</summary>
    ListItem,

    /// <summary>A table, which holds row groups.</summary>
    Table,

    /// <summary>A group of rows of a table.</summary>
    TableRowGroup,

    /// <summary>A row of a table, which holds cells.</summary>
    TableRow,

    /// <summary>A cell of a table, which holds blocks.</summary>
    TableCell,

    /// <summary>A figure, which holds the blocks and images drawn together.</summary>
    Figure,

    /// <summary>An image, which flow content holds in an inline UI container.</summary>
    Image,

    /// <summary>A hyperlink that no text run or image of the page matched: a paragraph that holds an empty hyperlink, at the end of the page.</summary>
    Link,
}
