// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedLineResult.cs.
namespace System.Windows.Documents;

/// <summary>
/// The elements of one line of text of a fixed page, in reading order. WPF measures the layout box of a line when the page is read; RPF measures it
/// when it is first asked for, from the bounds of the runs of the line.
/// </summary>
/// <param name="nodes">The nodes of the elements of the line; an element that holds several runs of the line is listed once.</param>
/// <param name="firstRun">The index on the page of the first text run of the line.</param>
/// <param name="lastRun">The index on the page of the last text run of the line.</param>
/// <param name="structure">The structure of the page, which measures the runs.</param>
internal sealed class FixedLineResult(FixedNode[] nodes, int firstRun, int lastRun, FixedPageStructure structure)
{
    /// <summary>Gets the nodes of the elements of the line.</summary>
    internal FixedNode[] Nodes { get; } = nodes;

    /// <summary>Gets the node of the first element of the line.</summary>
    internal FixedNode Start => Nodes[0];

    /// <summary>Gets the node of the last element of the line.</summary>
    internal FixedNode End => Nodes[^1];

    /// <summary>Gets the bottom of the layout box.</summary>
    internal double BaseLine => LayoutBox.Bottom;

    /// <summary>Gets the area that the runs of the line cover, in the coordinates of the page.</summary>
    internal Rect LayoutBox
    {
        get
        {
            if (!field.IsEmpty)
            {
                return field;
            }

            var box = Rect.Empty;
            for (var index = firstRun; index <= lastRun; index++)
            {
                box.Union(structure.GetRunBounds(index));
            }

            field = box;
            return box;
        }
    }
    = Rect.Empty;
}
