// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ContextMenu"/> to automation clients.</summary>
public class ContextMenuAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ContextMenuAutomationPeer"/> class.</summary>
    /// <param name="owner">The context menu.</param>
    public ContextMenuAutomationPeer(ContextMenu owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ContextMenu);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;
}
