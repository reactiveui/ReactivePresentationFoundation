// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Separator"/> to automation clients.</summary>
public class SeparatorAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="SeparatorAutomationPeer"/> class.</summary>
    /// <param name="owner">The separator.</param>
    public SeparatorAutomationPeer(Separator owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Separator;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Separator);

    /// <inheritdoc/>
    protected override bool IsContentElementCore() => false;
}
