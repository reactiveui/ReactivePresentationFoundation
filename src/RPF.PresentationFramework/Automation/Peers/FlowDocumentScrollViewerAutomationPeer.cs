// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="FlowDocumentScrollViewer"/> to automation clients.</summary>
public class FlowDocumentScrollViewerAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>The adaptor that exposes the text of the document, created when it is first asked for.</summary>
    private FlowTextAdaptor? _textPattern;

    /// <summary>Initializes a new instance of the <see cref="FlowDocumentScrollViewerAutomationPeer"/> class.</summary>
    /// <param name="owner">The scroll viewer.</param>
    public FlowDocumentScrollViewerAutomationPeer(FlowDocumentScrollViewer owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Scroll => GetHostPeer()?.GetPattern(patternInterface),
        PatternInterface.Text => GetDocumentTextPattern(),
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(FlowDocumentScrollViewer);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = new List<AutomationPeer>();
        var host = GetHostPeer();
        if (host is not null)
        {
            children.Add(host);
        }

        return children;
    }

    /// <summary>Gets the text pattern of the document that the viewer shows.</summary>
    /// <returns>The pattern, or null when the viewer has no document.</returns>
    private object? GetDocumentTextPattern()
    {
        var viewer = (FlowDocumentScrollViewer)Owner;
        return viewer.Document is null ? null : _textPattern ??= new(this, new RichTextBoxTextSurface(viewer.Host));
    }

    /// <summary>Gets the peer of the composed text host.</summary>
    /// <returns>The host peer.</returns>
    private AutomationPeer? GetHostPeer() => CreatePeerForElement(((FlowDocumentScrollViewer)Owner).Host);
}
