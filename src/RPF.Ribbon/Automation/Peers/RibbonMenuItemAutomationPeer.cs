// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonMenuItemAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>An automation peer for <see cref="RibbonMenuItem"/>.</summary>
public class RibbonMenuItemAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonMenuItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The item.</param>
    public RibbonMenuItemAutomationPeer(RibbonMenuItem owner)
        : base(owner)
    {
    }

    /// <summary>Raises the property changed event for the state of the item that expands and collapses.</summary>
    /// <param name="oldValue">Whether the item was expanded.</param>
    /// <param name="newValue">Whether the item is expanded.</param>
    internal void RaiseExpandCollapseAutomationEvent(bool oldValue, bool newValue) =>
        EventsSource?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);

    /// <summary>Raises the property changed event for the toggle state of the item.</summary>
    /// <param name="oldValue">Whether the item was checked.</param>
    /// <param name="newValue">Whether the item is checked.</param>
    internal void RaiseToggleStatePropertyChangedEvent(bool oldValue, bool newValue) =>
        EventsSource?.RaisePropertyChangedEvent(TogglePatternIdentifiers.ToggleStateProperty, ConvertToToggleState(oldValue), ConvertToToggleState(newValue));

    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        var accessKey = ((RibbonMenuItem)Owner).KeyTip;
        return string.IsNullOrEmpty(accessKey) ? base.GetAccessKeyCore() : accessKey;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => Owner.GetType().Name;

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) && ((RibbonMenuItem)Owner).ToolTip is RibbonToolTip toolTip ? toolTip.Description : helpText;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.MenuItem;

    /// <inheritdoc/>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonMenuItemDataAutomationPeer(item, this);

    /// <summary>Converts a checked state to a toggle state.</summary>
    /// <param name="value">Whether the item is checked.</param>
    /// <returns>The toggle state.</returns>
    private static ToggleState ConvertToToggleState(bool value) => value ? ToggleState.On : ToggleState.Off;
}
