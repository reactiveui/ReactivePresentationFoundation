// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGalleryItemAutomationPeer.cs.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonGalleryItem"/> to UI Automation as a list item.</summary>
public class RibbonGalleryItemAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryItemAutomationPeer"/> class.</summary>
    /// <param name="owner">The item.</param>
    public RibbonGalleryItemAutomationPeer(RibbonGalleryItem owner)
        : base(owner)
    {
    }

    /// <summary>Tells the automation clients that the item was selected or unselected.</summary>
    /// <param name="isSelected">Whether the item is selected now.</param>
    internal void RaiseAutomationIsSelectedChanged(bool isSelected) =>
        EventsSource?.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !isSelected, isSelected);

    /// <summary>Raises a selection event for the peer that stands in for the item.</summary>
    /// <param name="eventId">The event.</param>
    internal void RaiseAutomationSelectionEvent(AutomationEvents eventId) => EventsSource?.RaiseAutomationEvent(eventId);

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonGalleryItem";

    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        var accessKey = ((RibbonGalleryItem)Owner).KeyTip;
        return string.IsNullOrEmpty(accessKey) ? base.GetAccessKeyCore() : accessKey;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) && ((RibbonGalleryItem)Owner).ToolTip is RibbonToolTip toolTip ? toolTip.Description : helpText;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
}
