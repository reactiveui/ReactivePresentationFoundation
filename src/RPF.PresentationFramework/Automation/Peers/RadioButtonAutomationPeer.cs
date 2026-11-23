// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="RadioButton"/> to automation clients.</summary>
public class RadioButtonAutomationPeer : ToggleButtonAutomationPeer, ISelectionItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RadioButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The radio button.</param>
    public RadioButtonAutomationPeer(RadioButton owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public bool IsSelected => ((RadioButton)Owner).IsChecked == true;

    /// <inheritdoc/>
    public IRawElementProviderSimple SelectionContainer => null!;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.SelectionItem => this,
        PatternInterface.SynchronizedInput => base.GetPattern(patternInterface),
        _ => null,
    };

    /// <inheritdoc/>
    public void Select() => Toggle();

    /// <inheritdoc/>
    public void AddToSelection() => Select();

    /// <inheritdoc/>
    public void RemoveFromSelection()
    {
        if (!IsSelected)
        {
            return;
        }

        throw new InvalidOperationException("A radio button cannot be unselected directly.");
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.RadioButton;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RadioButton);
}
