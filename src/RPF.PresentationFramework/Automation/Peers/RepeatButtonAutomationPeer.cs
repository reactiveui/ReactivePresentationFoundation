// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="RepeatButton"/> to automation clients.</summary>
public class RepeatButtonAutomationPeer : ButtonBaseAutomationPeer, IInvokeProvider
{
    /// <summary>Initializes a new instance of the <see cref="RepeatButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The repeat button.</param>
    public RepeatButtonAutomationPeer(RepeatButton owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke() => PerformClick();

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RepeatButton);
}
