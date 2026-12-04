// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="FlowDocumentPageViewer"/> to automation clients.</summary>
public class FlowDocumentPageViewerAutomationPeer : DocumentViewerBaseAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="FlowDocumentPageViewerAutomationPeer"/> class.</summary>
    /// <param name="owner">The page viewer.</param>
    public FlowDocumentPageViewerAutomationPeer(FlowDocumentPageViewer owner)
        : base(owner)
    {
    }

    /// <summary>Gets the children without the peer of the document, which a flow document viewer exposes through the text pattern only.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        if (children.Count > 0 && children[^1] is DocumentAutomationPeer)
        {
            children.RemoveAt(children.Count - 1);
        }

        return children;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(FlowDocumentPageViewer);
}
