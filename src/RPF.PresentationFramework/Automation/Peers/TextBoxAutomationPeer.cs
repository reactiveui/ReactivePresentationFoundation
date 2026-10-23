// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;
using RPF.Presentation.Automation;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TextBox"/> to automation clients.</summary>
public class TextBoxAutomationPeer : FrameworkElementAutomationPeer, IValueProvider, IAutomationTextCaretProvider
{
    /// <summary>Initializes a new instance of the <see cref="TextBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The text box.</param>
    public TextBoxAutomationPeer(TextBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public bool IsReadOnly => ((TextBox)Owner).IsReadOnly;

    /// <inheritdoc/>
    public string Value => ((TextBox)Owner).Text;

    /// <inheritdoc/>
    string IAutomationTextCaretProvider.Text => ((TextBox)Owner).Text;

    /// <inheritdoc/>
    int IAutomationTextCaretProvider.CaretOffset => ((TextBox)Owner).CaretIndex;

    /// <inheritdoc/>
    int IAutomationTextCaretProvider.SelectionStart => ((TextBox)Owner).SelectionStart;

    /// <inheritdoc/>
    int IAutomationTextCaretProvider.SelectionLength => ((TextBox)Owner).SelectionLength;

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        if (IsReadOnly)
        {
            throw new InvalidOperationException("The text box is read-only.");
        }

        ((TextBox)Owner).Text = value;
    }

    /// <inheritdoc/>
    bool IAutomationTextCaretProvider.SetCaretOffset(int offset)
    {
        var box = (TextBox)Owner;
        if (offset < 0 || offset > box.Text.Length)
        {
            return false;
        }

        box.Select(offset, 0);
        return true;
    }

    /// <inheritdoc/>
    bool IAutomationTextCaretProvider.SetSelection(int start, int length)
    {
        var box = (TextBox)Owner;
        if (start < 0 || length < 0 || start + length > box.Text.Length)
        {
            return false;
        }

        box.Select(start, length);
        return true;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(TextBox);
}
