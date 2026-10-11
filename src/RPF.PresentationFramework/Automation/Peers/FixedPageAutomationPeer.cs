// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="FixedPage"/> to automation clients.</summary>
public class FixedPageAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="FixedPageAutomationPeer"/> class.</summary>
    /// <param name="owner">The fixed page.</param>
    public FixedPageAutomationPeer(FixedPage owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(FixedPage);
}
