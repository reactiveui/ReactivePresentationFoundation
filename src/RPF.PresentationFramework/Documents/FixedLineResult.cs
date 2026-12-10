// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedLineResult.cs.
namespace System.Windows.Documents;

/// <summary>The elements of one line of text of a fixed page, in reading order.</summary>
/// <param name="nodes">The nodes of the elements of the line; an element that holds several runs of the line is listed once.</param>
internal sealed class FixedLineResult(FixedNode[] nodes)
{
    /// <summary>Gets the nodes of the elements of the line.</summary>
    internal FixedNode[] Nodes { get; } = nodes;
}
