// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a document content element to automation clients.</summary>
public class DocumentAutomationPeer : ContentTextAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DocumentAutomationPeer"/> class.</summary>
    /// <param name="owner">The document content element.</param>
    public DocumentAutomationPeer(FrameworkContentElement owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;
}
