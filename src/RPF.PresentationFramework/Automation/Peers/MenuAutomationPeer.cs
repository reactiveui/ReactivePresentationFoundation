// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Menu"/> to automation clients. Its children are the peers of the elements in its visual tree, which are the peers of its menu items.</summary>
public class MenuAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="MenuAutomationPeer"/> class.</summary>
    /// <param name="owner">The menu.</param>
    public MenuAutomationPeer(Menu owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Menu;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Menu);

    /// <summary>Reports that the menu is not a content element, as UI Automation requires of the menu control type.</summary>
    /// <returns>Always false.</returns>
    protected override bool IsContentElementCore() => false;
}
