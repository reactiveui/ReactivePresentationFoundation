// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedElement.cs.
namespace System.Windows.Documents;

/// <summary>
/// An element of the flow view of a fixed page: a container that holds elements, or a leaf that spans some of the text runs of the page in reading order.
/// It maps the structure of the page (from its structure part or from its layout) to the flow elements of WPF, as <c>FixedFlowMap</c> does.
/// </summary>
/// <param name="kind">The kind of the element.</param>
internal sealed class FixedFlowNode(FixedFlowKind kind)
{
    /// <summary>Gets the kind of the element.</summary>
    internal FixedFlowKind Kind { get; } = kind;

    /// <summary>Gets the elements of a container; empty for a leaf.</summary>
    internal List<FixedFlowNode> Children { get; } = [];

    /// <summary>Gets or sets the index of the first text run of a leaf, in the runs of the page in reading order.</summary>
    internal int FirstRun { get; set; }

    /// <summary>Gets or sets the number of text runs of a leaf.</summary>
    internal int RunCount { get; set; }

    /// <summary>Gets or sets the number of columns that a table cell spans.</summary>
    internal int ColumnSpan { get; set; } = 1;

    /// <summary>Gets or sets how many table rows a cell covers.</summary>
    internal int RowSpan { get; set; } = 1;

    /// <summary>Gets or sets the destination of a link element.</summary>
    internal Uri? NavigateUri { get; set; }

    /// <summary>Gets or sets the automation name of a link element.</summary>
    internal string? Name { get; set; }

    /// <summary>Gets or sets the automation help text of a link element.</summary>
    internal string? HelpText { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the element takes the language of its page (<see cref="FixedFlowPage.Language"/>): the section of a page that is
    /// read from its layout (<c>FixedSOMPage.SetRTFProperties</c>) and each element of a page structure (<c>FixedDSBuilder</c>).
    /// </summary>
    internal bool TakesPageLanguage { get; set; }

    /// <summary>Gets or sets a value indicating whether a paragraph read from the layout of a page flows from right to left (<c>FixedSOMFixedBlock.SetRTFProperties</c>).</summary>
    internal bool IsRightToLeft { get; set; }

    /// <summary>Gets a value indicating whether the element holds text runs itself and not other elements.</summary>
    internal bool IsLeaf => Kind is FixedFlowKind.Paragraph or FixedFlowKind.Image;

    /// <summary>Adds an element to a container.</summary>
    /// <param name="child">The element.</param>
    /// <returns>The element that was added, for chaining.</returns>
    internal FixedFlowNode Add(FixedFlowNode child)
    {
        Children.Add(child);
        return child;
    }
}
