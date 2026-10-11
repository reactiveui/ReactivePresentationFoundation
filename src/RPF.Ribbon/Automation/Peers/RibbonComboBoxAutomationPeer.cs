// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonComboBoxAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>An automation peer for <see cref="RibbonComboBox"/>: a menu button whose text can be read and set.</summary>
public class RibbonComboBoxAutomationPeer : RibbonMenuButtonAutomationPeer, IValueProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonComboBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The combo box.</param>
    public RibbonComboBoxAutomationPeer(RibbonComboBox owner)
        : base(owner)
    {
    }

    /// <summary>Gets a value indicating whether the text cannot be set: it cannot while the combo box is disabled.</summary>
    public bool IsReadOnly => !OwningComboBox.IsEnabled;

    /// <summary>Gets the text of the combo box.</summary>
    public string Value => OwningComboBox.Text;

    /// <summary>Gets the combo box the peer automates.</summary>
    private RibbonComboBox OwningComboBox => (RibbonComboBox)Owner;

    /// <summary>Sets the text of the combo box.</summary>
    /// <param name="value">The text.</param>
    /// <exception cref="ElementNotEnabledException">The combo box is not enabled.</exception>
    public void SetValue(string value)
    {
        var owner = OwningComboBox;
        if (!owner.IsEnabled)
        {
            throw new ElementNotEnabledException();
        }

        ArgumentNullException.ThrowIfNull(value);
        owner.Text = value;
    }

    /// <summary>Gets the pattern the peer supports: the value pattern, which it adds to those of the menu button.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The provider of the pattern, or null.</returns>
    public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);

    /// <summary>Raises the property changed event for the value, when the text changed.</summary>
    /// <param name="oldValue">The old text.</param>
    /// <param name="newValue">The new text.</param>
    internal void RaiseValuePropertyChangedEvent(string oldValue, string newValue)
    {
        if (string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            return;
        }

        RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    /// <summary>Gets the children of the combo box: those of the menu button, with the text box of an editable combo box first.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        if (OwningComboBox is not { IsEditable: true, EditableTextBoxSite: { } textBox } || CreatePeerForElement(textBox) is not { } peer)
        {
            return children;
        }

        children ??= [with(1)];
        children.Insert(0, peer);
        return children;
    }

    /// <summary>Gives the focus to the combo box, or to its text box when that is where the focus goes.</summary>
    /// <exception cref="InvalidOperationException">The focus cannot be set.</exception>
    protected override void SetFocusCore()
    {
        var owner = OwningComboBox;
        if (!owner.Focusable)
        {
            throw new InvalidOperationException(RibbonStrings.SetFocusFailed);
        }

        // The focus might have gone to the text box of an editable combo box.
        if (owner.Focus() || (owner.IsEditable && owner.EditableTextBoxSite is { IsKeyboardFocused: true }))
        {
            return;
        }

        throw new InvalidOperationException(RibbonStrings.SetFocusFailed);
    }
}
