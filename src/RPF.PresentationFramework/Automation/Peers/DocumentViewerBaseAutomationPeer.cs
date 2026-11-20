// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/DocumentViewerBaseAutomationPeer.cs.
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DocumentViewerBase"/> to automation clients.</summary>
public class DocumentViewerBaseAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The peer of the hosted document, which gives the viewer its text pattern.</summary>
    private DocumentAutomationPeer? _documentPeer;

    /// <summary>Initializes a new instance of the <see cref="DocumentViewerBaseAutomationPeer"/> class.</summary>
    /// <param name="owner">The document viewer.</param>
    public DocumentViewerBaseAutomationPeer(DocumentViewerBase owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface != PatternInterface.Text)
        {
            return base.GetPattern(patternInterface);
        }

        _ = GetChildren();
        if (_documentPeer is null)
        {
            return null;
        }

        _documentPeer.EventsSource = this;
        return _documentPeer.GetPattern(patternInterface);
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        var documentPeer = GetDocumentAutomationPeer();
        if (!ReferenceEquals(_documentPeer, documentPeer))
        {
            _documentPeer?.OnDisconnected();
            _documentPeer = documentPeer as DocumentAutomationPeer;
        }

        if (documentPeer is null)
        {
            return children;
        }

        children ??= [];
        children.Add(documentPeer);
        return children;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DocumentViewerBase);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <summary>Gets the peer of the hosted document.</summary>
    /// <returns>The peer, or null when the viewer has no document or the document has no peer.</returns>
    private AutomationPeer? GetDocumentAutomationPeer() => ((DocumentViewerBase)Owner).Document switch
    {
        UIElement element => UIElementAutomationPeer.CreatePeerForElement(element),
        ContentElement element => ContentElementAutomationPeer.CreatePeerForElement(element),
        _ => null,
    };
}
