// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMElement.cs.
namespace System.Windows.Documents;

/// <summary>
/// The place in the fixed order of the text that a <see cref="FlowNode"/> stands for: the characters of one glyph run element, or one image, of a page.
/// It is the link between the flow order and the fixed order, as <c>FixedSOMElement</c> is in WPF.
/// </summary>
/// <param name="fixedNode">The node that identifies the element on its page.</param>
/// <param name="startIndex">The index in the Unicode string of the element of the first character.</param>
/// <param name="endIndex">The index in the Unicode string of the element behind the last character.</param>
/// <param name="runIndex">The index of the text run of the element in the runs of its page in reading order.</param>
internal sealed class FixedSomElement(FixedNode fixedNode, int startIndex, int endIndex, int runIndex)
{
    /// <summary>Gets the node that identifies the element on its page.</summary>
    internal FixedNode FixedNode { get; } = fixedNode;

    /// <summary>Gets the index in the Unicode string of the element of the first character.</summary>
    internal int StartIndex { get; } = startIndex;

    /// <summary>Gets the index in the Unicode string of the element behind the last character.</summary>
    internal int EndIndex { get; } = endIndex;

    /// <summary>Gets the index of the text run of the element in the runs of its page in reading order.</summary>
    internal int RunIndex { get; } = runIndex;

    /// <summary>Gets or sets the flow node that holds the text of the element.</summary>
    internal FlowNode? FlowNode { get; set; }

    /// <summary>Gets or sets the offset in the flow node of the first character of the element.</summary>
    internal int OffsetInFlowNode { get; set; }
}
