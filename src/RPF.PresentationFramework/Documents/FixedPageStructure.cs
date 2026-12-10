// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedPageStructure.cs.
namespace System.Windows.Documents;

/// <summary>
/// What is known of one page of a fixed document: where its text lies in the flow order and the lines of its text. A page that was not read yet has one
/// virtual flow node and no lines.
/// </summary>
internal sealed class FixedPageStructure
{
    /// <summary>The lines of a page that has none.</summary>
    private static readonly FixedLineResult[] NoLines = [];

    /// <summary>The lines of the page, in reading order.</summary>
    private FixedLineResult[] _lineResults = NoLines;

    /// <summary>Initializes a new instance of the <see cref="FixedPageStructure"/> class for a page that was not read yet.</summary>
    /// <param name="pageIndex">The page index.</param>
    internal FixedPageStructure(int pageIndex)
    {
        PageIndex = pageIndex;
        FlowStart = new(FixedFlowMap.FlowOrderVirtualScopeId, FlowNodeType.Virtual, pageIndex);
        FlowEnd = FlowStart;
    }

    /// <summary>Gets the page index.</summary>
    internal int PageIndex { get; }

    /// <summary>Gets a value indicating whether the page was read, so that its flow nodes replace the virtual node.</summary>
    internal bool Loaded => FlowStart.Type != FlowNodeType.Virtual;

    /// <summary>Gets the first flow node of the page, or the virtual node of a page that was not read.</summary>
    internal FlowNode FlowStart { get; private set; }

    /// <summary>Gets the last flow node of the page, or the virtual node of a page that was not read.</summary>
    internal FlowNode FlowEnd { get; private set; }

    /// <summary>Gets the number of lines of text of the page.</summary>
    internal int LineCount => _lineResults.Length;

    /// <summary>Gets the nodes of the first line of the page.</summary>
    /// <value>The nodes; null when the page has no text.</value>
    internal FixedNode[]? FirstLine => _lineResults.Length > 0 ? _lineResults[0].Nodes : null;

    /// <summary>Sets the flow nodes of the page after they were put in the flow order.</summary>
    /// <param name="flowStart">The first node.</param>
    /// <param name="flowEnd">The last node.</param>
    internal void SetFlowBoundary(FlowNode flowStart, FlowNode flowEnd)
    {
        FlowStart = flowStart;
        FlowEnd = flowEnd;
    }

    /// <summary>Sets the lines of the page.</summary>
    /// <param name="lineResults">The lines in reading order.</param>
    internal void SetupLineResults(FixedLineResult[] lineResults) => _lineResults = lineResults;

    /// <summary>Makes the page one virtual node again, so that it is read again.</summary>
    /// <param name="virtualNode">The virtual node that is in the flow order in place of the nodes of the page.</param>
    internal void Unload(FlowNode virtualNode)
    {
        FlowStart = virtualNode;
        FlowEnd = virtualNode;
        _lineResults = NoLines;
    }

    /// <summary>Gets the nodes of the line that lies some lines away from a line of the page.</summary>
    /// <param name="line">The index of the line to start from.</param>
    /// <param name="forward">Whether to go to the lines behind the line.</param>
    /// <param name="count">The number of lines to go; receives the number that the page has no line for.</param>
    /// <returns>The nodes of the line; null when the page has not enough lines, and then <paramref name="count"/> is positive.</returns>
    internal FixedNode[]? GetNextLine(int line, bool forward, ref int count)
    {
        if (forward)
        {
            while (line < _lineResults.Length - 1 && count > 0)
            {
                line++;
                count--;
            }
        }
        else
        {
            while (line > 0 && count > 0)
            {
                line--;
                count--;
            }
        }

        if (count <= 0)
        {
            line = Math.Max(0, Math.Min(line, _lineResults.Length - 1));
            return _lineResults[line].Nodes;
        }

        return null;
    }
}
