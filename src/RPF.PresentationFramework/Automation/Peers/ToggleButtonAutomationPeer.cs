// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ToggleButton"/> to automation clients.</summary>
public class ToggleButtonAutomationPeer : ButtonBaseAutomationPeer, IToggleProvider
{
    /// <summary>Initializes a new instance of the <see cref="ToggleButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The toggle button.</param>
    public ToggleButtonAutomationPeer(ToggleButton owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public ToggleState ToggleState => ((ToggleButton)Owner).IsChecked switch
    {
        true => ToggleState.On,
        false => ToggleState.Off,
        _ => ToggleState.Indeterminate,
    };

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Toggle ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public void Toggle()
    {
        EnsureEnabled();
        ((ToggleButton)Owner).OnToggle();
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ToggleButton);
}
