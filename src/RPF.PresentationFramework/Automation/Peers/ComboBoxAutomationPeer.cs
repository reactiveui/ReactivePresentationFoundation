// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ComboBox"/> to automation clients.</summary>
public class ComboBoxAutomationPeer : SelectorAutomationPeer, IValueProvider, IExpandCollapseProvider
{
    /// <summary>The message of the exception thrown when the combo box cannot take the keyboard focus.</summary>
    private const string SetFocusFailed = "The element could not receive the keyboard focus.";

    /// <summary>Initializes a new instance of the <see cref="ComboBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The combo box.</param>
    public ComboBoxAutomationPeer(ComboBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    ExpandCollapseState IExpandCollapseProvider.ExpandCollapseState => ((ComboBox)Owner).IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    bool IValueProvider.IsReadOnly => !Owner.IsEnabled || ((ComboBox)Owner).IsReadOnly;

    /// <inheritdoc/>
    string IValueProvider.Value => ((ComboBox)Owner).Text;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Value => ((ComboBox)Owner).IsEditable ? this : null,
        PatternInterface.ExpandCollapse => this,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    void IExpandCollapseProvider.Collapse()
    {
        EnsureEnabled();
        ((ComboBox)Owner).SetCurrentValue(ComboBox.IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    void IExpandCollapseProvider.Expand()
    {
        EnsureEnabled();
        ((ComboBox)Owner).SetCurrentValue(ComboBox.IsDropDownOpenProperty, true);
    }

    /// <inheritdoc/>
    void IValueProvider.SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        EnsureEnabled();
        if (((IValueProvider)this).IsReadOnly)
        {
            throw new InvalidOperationException("The combo box is read-only.");
        }

        ((ComboBox)Owner).SetCurrentValue(ComboBox.TextProperty, value);
    }

    /// <summary>Raises the property change of the text.</summary>
    /// <param name="oldValue">The previous text.</param>
    /// <param name="newValue">The new text.</param>
    internal void RaiseValuePropertyChangedEvent(string oldValue, string newValue)
    {
        if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
        }
    }

    /// <summary>Raises the property change of the expanded state.</summary>
    /// <param name="oldValue">Whether the drop-down was open.</param>
    /// <param name="newValue">Whether the drop-down is open.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => new ListBoxItemAutomationPeer(item, this);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ComboBox);

    /// <summary>Gets the children, with the peer of the text box of an editable combo box first.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var children = base.GetChildrenCore();
        if (((ComboBox)Owner).EditableTextBoxSite is { } textBox && CreatePeerForElement(textBox) is { } peer)
        {
            children.Insert(0, peer);
        }

        return children;
    }

    /// <summary>Moves the keyboard focus to the combo box, or to its text box when it is editable.</summary>
    /// <exception cref="InvalidOperationException">The combo box cannot take the focus.</exception>
    protected override void SetFocusCore()
    {
        var owner = (ComboBox)Owner;
        if (!owner.Focusable)
        {
            throw new InvalidOperationException(SetFocusFailed);
        }

        if (owner.Focus() || (owner.IsEditable && owner.EditableTextBoxSite is { IsKeyboardFocused: true }))
        {
            return;
        }

        throw new InvalidOperationException(SetFocusFailed);
    }

    /// <summary>Throws when the combo box is disabled.</summary>
    /// <exception cref="ElementNotEnabledException">The combo box is disabled.</exception>
    private void EnsureEnabled()
    {
        if (IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }
}
