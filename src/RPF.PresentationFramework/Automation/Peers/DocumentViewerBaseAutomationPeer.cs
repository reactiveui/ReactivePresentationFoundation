// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DocumentViewerBase"/> to automation clients.</summary>
public class DocumentViewerBaseAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DocumentViewerBaseAutomationPeer"/> class.</summary>
    /// <param name="owner">The document viewer.</param>
    public DocumentViewerBaseAutomationPeer(DocumentViewerBase owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DocumentViewerBase);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;
}
