// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonSplitButtonAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>An automation peer for <see cref="RibbonSplitButton"/>: it toggles when the button is checkable and invokes the header button otherwise.</summary>
public class RibbonSplitButtonAutomationPeer : RibbonMenuButtonAutomationPeer, IToggleProvider, IInvokeProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonSplitButtonAutomationPeer"/> class.</summary>
    /// <param name="owner">The split button.</param>
    public RibbonSplitButtonAutomationPeer(RibbonSplitButton owner)
        : base(owner)
    {
    }

    /// <summary>Gets the split button the peer automates.</summary>
    private RibbonSplitButton OwningSplitButton => (RibbonSplitButton)Owner;

    /// <inheritdoc/>
    ToggleState IToggleProvider.ToggleState => OwningSplitButton.IsChecked ? ToggleState.On : ToggleState.Off;

    /// <inheritdoc/>
    public override object GetPattern(PatternInterface patternInterface) =>
        patternInterface switch
        {
            // A checkable button uses the toggle pattern and the others use the invoke pattern.
            PatternInterface.Toggle when OwningSplitButton.IsCheckable => this,
            PatternInterface.Invoke when !OwningSplitButton.IsCheckable => this,
            _ => base.GetPattern(patternInterface),
        };

    /// <inheritdoc/>
    void IToggleProvider.Toggle()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        if (!OwningSplitButton.IsCheckable)
        {
            throw new InvalidOperationException(RibbonStrings.UiaOperationCannotBePerformed);
        }

        if (OwningSplitButton.HeaderButton is not { } headerButton || CreatePeerForElement(headerButton) is not ToggleButtonAutomationPeer headerButtonPeer)
        {
            return;
        }

        ((IToggleProvider)headerButtonPeer).Toggle();
    }

    /// <inheritdoc/>
    void IInvokeProvider.Invoke()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        // A checkable button uses the toggle pattern.
        if (OwningSplitButton.IsCheckable)
        {
            throw new InvalidOperationException(RibbonStrings.UiaOperationCannotBePerformed);
        }

        if (OwningSplitButton.HeaderButton is not { } headerButton || CreatePeerForElement(headerButton) is not ButtonAutomationPeer headerButtonPeer)
        {
            return;
        }

        ((IInvokeProvider)headerButtonPeer).Invoke();
    }

    /// <summary>Raises the property changed event for the toggle state of the button.</summary>
    /// <param name="oldValue">Whether the button was checked.</param>
    /// <param name="newValue">Whether the button is checked.</param>
    internal void RaiseToggleStatePropertyChangedEvent(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty, ConvertToToggleState(oldValue), ConvertToToggleState(newValue));

    /// <summary>Raises the event that tells the header button was invoked.</summary>
    internal void RaiseInvokeAutomationEvent() => RaiseAutomationEvent(AutomationEvents.InvokePatternOnInvoked);

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.SplitButton;

    /// <summary>Converts a checked state to a toggle state.</summary>
    /// <param name="value">The checked state.</param>
    /// <returns>The toggle state.</returns>
    private static ToggleState ConvertToToggleState(bool value) => value ? ToggleState.On : ToggleState.Off;
}
