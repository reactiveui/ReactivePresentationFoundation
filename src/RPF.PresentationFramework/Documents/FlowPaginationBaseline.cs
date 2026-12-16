// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// What a pagination of a document keeps so that the pagination of a later revision can start from it: the editor that laid out a copy of the document,
/// the plan of its columns and where the units of each top level block start.
/// </summary>
/// <param name="Host">The editor that laid out the copy of the document, which holds the layout with the state before each top level block.</param>
/// <param name="Trace">What the planner needs to continue from the columns.</param>
/// <param name="BlockUnitStarts">The index of the first unit of each top level block, followed by the number of units.</param>
/// <param name="Hints">The cuts of floaters that the layout was made with, or null when no floater is cut; a later layout starts with them.</param>
internal sealed record FlowPaginationBaseline(RichTextBox Host, FlowPaginationPlanner.Trace Trace, int[] BlockUnitStarts, FlowFigureHints? Hints = null)
{
    /// <summary>Gets the page that the layout and the plan were made for, without hints.</summary>
    internal FlowPageContext Page { get; init; }

    /// <summary>
    /// Gets the layouts of every pass of a document whose figures moved, in the order of the passes, or null when the layout of the host is the only one. The first pass
    /// started without hints, and <see cref="Trace"/> and <see cref="BlockUnitStarts"/> are those of it. A later pagination of the document continues its pass from the layout
    /// of the pass with the same number.
    /// </summary>
    internal List<RichTextBox.KeptLayout?>? Passes { get; init; }

    /// <summary>Gets the number of top level blocks of the document.</summary>
    internal int BlockCount => BlockUnitStarts.Length - 1;
}
