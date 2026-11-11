// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="ComboBox"/> to automation clients.</summary>
public class ComboBoxAutomationPeer : SelectorAutomationPeer, IValueProvider, IExpandCollapseProvider
{
    /// <summary>Initializes a new instance of the <see cref="ComboBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The combo box.</param>
    public ComboBoxAutomationPeer(ComboBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => ((ComboBox)Owner).IsDropDownOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public bool IsReadOnly => !((ComboBox)Owner).IsEditable || ((ComboBox)Owner).IsReadOnly;

    /// <inheritdoc/>
    public string Value => ((ComboBox)Owner).Text is { Length: > 0 } text ? text : AutomationText.FromContent(((ComboBox)Owner).SelectionBoxItem);

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Value or PatternInterface.ExpandCollapse => this,
        _ => base.GetPattern(patternInterface),
    };

    /// <inheritdoc/>
    public void Collapse()
    {
        EnsureEnabled();
        ((ComboBox)Owner).IsDropDownOpen = false;
    }

    /// <inheritdoc/>
    public void Expand()
    {
        EnsureEnabled();
        ((ComboBox)Owner).IsDropDownOpen = true;
    }

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        EnsureEnabled();
        if (IsReadOnly)
        {
            throw new InvalidOperationException("The combo box is not editable.");
        }

        ((ComboBox)Owner).Text = value;
    }

    /// <inheritdoc/>
    protected override ItemAutomationPeer? CreateItemAutomationPeer(object item) => new ListBoxItemAutomationPeer(item, this);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ComboBox);

    /// <summary>Throws when the combo box is disabled.</summary>
    private void EnsureEnabled()
    {
        if (IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }
}
