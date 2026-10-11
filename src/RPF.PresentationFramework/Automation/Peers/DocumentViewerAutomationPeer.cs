// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Automation/Peers/DocumentViewerAutomationPeer.cs.
using System.Windows.Controls;
using MS.Internal.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DocumentViewer"/> to automation clients.</summary>
public class DocumentViewerAutomationPeer : DocumentViewerBaseAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DocumentViewerAutomationPeer"/> class.</summary>
    /// <param name="owner">The document viewer.</param>
    public DocumentViewerAutomationPeer(DocumentViewer owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Scroll ? ScrollPatternSource.Get(this, ((DocumentViewer)Owner).ScrollViewer) : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DocumentViewer);
}
