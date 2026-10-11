// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="CheckBox"/> to automation clients.</summary>
public class CheckBoxAutomationPeer : ToggleButtonAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="CheckBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The check box.</param>
    public CheckBoxAutomationPeer(CheckBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.CheckBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(CheckBox);
}
