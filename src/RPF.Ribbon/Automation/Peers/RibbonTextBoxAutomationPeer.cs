// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonTextBoxAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon text box automation peer.</summary>
public class RibbonTextBoxAutomationPeer : TextBoxAutomationPeer, IInvokeProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonTextBoxAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonTextBoxAutomationPeer(RibbonTextBox owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        var textBox = (RibbonTextBox)Owner;
        if (!textBox.IsEnabled)
        {
            throw new ElementNotEnabledException();
        }

        // Running the command after the call returns lets the client continue while the command runs.
        _ = textBox.Dispatcher.BeginInvoke(textBox.ExecuteCommand, DispatcherPriority.Input);
    }

    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        var accessKey = ((RibbonTextBox)Owner).KeyTip;
        return string.IsNullOrEmpty(accessKey) ? base.GetAccessKeyCore() : accessKey;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonTextBox";

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((RibbonTextBox)Owner).Label : name;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) && ((RibbonTextBox)Owner).ToolTip is RibbonToolTip toolTip ? toolTip.Description : helpText;
    }

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore()
    {
        var acceleratorKey = base.GetAcceleratorKeyCore();
        return string.IsNullOrEmpty(acceleratorKey) && ((RibbonTextBox)Owner).Command is RoutedUICommand uiCommand ? uiCommand.Text : acceleratorKey;
    }
}
