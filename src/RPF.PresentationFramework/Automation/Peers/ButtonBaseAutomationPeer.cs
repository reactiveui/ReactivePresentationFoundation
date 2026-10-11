// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace System.Windows.Automation.Peers;

/// <summary>Provides the automation behavior shared by button peers.</summary>
public abstract class ButtonBaseAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ButtonBaseAutomationPeer"/> class.</summary>
    /// <param name="owner">The button.</param>
    protected ButtonBaseAutomationPeer(ButtonBase owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    internal override bool NameIsContentText => true;

    /// <summary>Clicks the button, as a client invoking it would.</summary>
    /// <exception cref="ElementNotEnabledException">The button is disabled.</exception>
    internal void PerformClick()
    {
        EnsureEnabled();
        ((ButtonBase)Owner).PerformAutomationClick();
    }

    /// <summary>Gets the class name, which each concrete button peer supplies.</summary>
    /// <returns>The class name.</returns>
    protected abstract override string GetClassNameCore();

    /// <inheritdoc/>
    protected override string GetAcceleratorKeyCore()
    {
        var acceleratorKey = base.GetAcceleratorKeyCore();
        return acceleratorKey.Length == 0 && ((ButtonBase)Owner).Command is RoutedUICommand { Text: { Length: > 0 } text } ? text : acceleratorKey;
    }

    /// <inheritdoc/>
    protected override string GetAutomationIdCore()
    {
        var id = base.GetAutomationIdCore();
        return id.Length == 0 && ((ButtonBase)Owner).Command is RoutedCommand { Name: { Length: > 0 } name } ? name : id;
    }

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        if (base.GetNameCore() is { Length: > 0 } name)
        {
            return name;
        }

        var button = (ButtonBase)Owner;
        if (button.Content is string text)
        {
            return AutomationText.RemoveAccessKeyMarker(text);
        }

        var content = AutomationText.FromContent(button.Content);
        return content.Length == 0 && button.Command is RoutedUICommand { Text: { Length: > 0 } commandText } ? commandText : content;
    }

    /// <summary>Throws when the button is disabled.</summary>
    /// <exception cref="ElementNotEnabledException">The button is disabled.</exception>
    private protected void EnsureEnabled()
    {
        if (IsEnabled())
        {
            return;
        }

        throw new ElementNotEnabledException();
    }
}
