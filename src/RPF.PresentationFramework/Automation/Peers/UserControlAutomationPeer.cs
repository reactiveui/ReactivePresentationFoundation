// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="UserControl"/> to automation clients.</summary>
public class UserControlAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="UserControlAutomationPeer"/> class.</summary>
    /// <param name="owner">The user control.</param>
    public UserControlAutomationPeer(UserControl owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;
}
