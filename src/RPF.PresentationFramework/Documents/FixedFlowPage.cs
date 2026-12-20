// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedFlowMap.cs.
namespace System.Windows.Documents;

/// <summary>The text of a fixed page in reading order, with the flow elements that divide it: paragraphs, tables, lists, figures and images.</summary>
internal sealed class FixedFlowPage
{
    /// <summary>Gets the text runs in reading order.</summary>
    internal List<FixedTextRun> Runs { get; } = [];

    /// <summary>Gets or sets the language that the elements which take the language of the page are given, or null when they keep the default.</summary>
    internal Markup.XmlLanguage? Language { get; set; }

    /// <summary>Gets the section that holds all elements of the page.</summary>
    internal FixedFlowNode Root { get; } = new(FixedFlowKind.Section);

    /// <summary>Gets or sets the index of the last paragraph that was added.</summary>
    internal int Paragraph { get; set; } = -1;

    /// <summary>Gets or sets the index of the last line that was added.</summary>
    internal int Line { get; set; } = -1;

    /// <summary>Adds a block of text runs, or an image, to a container as a leaf that spans the runs it adds.</summary>
    /// <param name="parent">The container.</param>
    /// <param name="block">The block.</param>
    /// <returns>The leaf, or null when the block has no runs.</returns>
    internal FixedFlowNode? AddBlock(FixedFlowNode parent, FixedSomBlock block)
    {
        var first = Runs.Count;
        Paragraph++;
        var line = Line;
        FixedTextFlow.AddBlock(block, Paragraph, Runs, ref line);
        Line = line;
        if (Runs.Count == first)
        {
            Paragraph--;
            return null;
        }

        return parent.Add(new(block.Image is null ? FixedFlowKind.Paragraph : FixedFlowKind.Image) { FirstRun = first, RunCount = Runs.Count - first });
    }
}
