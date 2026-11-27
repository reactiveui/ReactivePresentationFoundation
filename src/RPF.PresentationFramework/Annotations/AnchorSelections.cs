// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace MS.Internal.Annotations;

/// <summary>Finds the selection of the viewers that annotations work in.</summary>
internal static class AnchorSelections
{
    /// <summary>Gets the selection of a viewer.</summary>
    /// <param name="viewer">The viewer: a flow document viewer, a flow document reader, or a document viewer with a fixed document.</param>
    /// <returns>The selection, or null when the viewer has none for annotations.</returns>
    internal static IAnchorSelection? Get(DependencyObject? viewer) => viewer switch
    {
        FlowDocumentReader { ActiveViewer: { } active } => Get(active),
        FlowDocumentScrollViewer { Selection: { } scroll } => new FlowAnchorSelection(scroll),
        FlowDocumentPageViewer { Document: not null, Selection: { } page } => new FlowAnchorSelection(page),
        DocumentViewer documentViewer when documentViewer.FlowSelection?.Selection is { } flowSelection => new FlowAnchorSelection(flowSelection),
        DocumentViewer { FixedText: { } container } => new FixedAnchorSelection(container),
        _ => null,
    };
}
