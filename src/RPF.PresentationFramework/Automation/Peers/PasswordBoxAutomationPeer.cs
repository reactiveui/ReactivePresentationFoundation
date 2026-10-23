// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="PasswordBox"/> to automation clients without revealing its text.</summary>
public class PasswordBoxAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="PasswordBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The password box.</param>
    public PasswordBoxAutomationPeer(PasswordBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(PasswordBox);

    /// <inheritdoc/>
    protected override bool IsPasswordCore() => true;
}
