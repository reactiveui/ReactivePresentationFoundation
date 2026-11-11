// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="DocumentPageView"/> to automation clients.</summary>
public class DocumentPageViewAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="DocumentPageViewAutomationPeer"/> class.</summary>
    /// <param name="owner">The page view.</param>
    public DocumentPageViewAutomationPeer(DocumentPageView owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(DocumentPageView);

    /// <inheritdoc/>
    protected override bool IsControlElementCore() => true;
}
