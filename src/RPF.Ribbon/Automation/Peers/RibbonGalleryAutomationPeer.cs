// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGalleryAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonGallery"/> to UI Automation as a list of categories, with the selected items of the gallery as its selection.</summary>
public class RibbonGalleryAutomationPeer : ItemsControlAutomationPeer, ISelectionProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryAutomationPeer"/> class.</summary>
    /// <param name="owner">The gallery.</param>
    public RibbonGalleryAutomationPeer(RibbonGallery owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    bool ISelectionProvider.CanSelectMultiple => false;

    /// <inheritdoc/>
    bool ISelectionProvider.IsSelectionRequired => false;

    /// <inheritdoc/>
    public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.Selection ? this : base.GetPattern(patternInterface);

    /// <summary>Gets the peers of the containers of the selected items, as the peers of their data items when the items have such peers.</summary>
    /// <returns>The selected items; none when nothing is selected, where WPF returns null.</returns>
    IRawElementProviderSimple[] ISelectionProvider.GetSelection()
    {
        var selectedProviders = new List<IRawElementProviderSimple>();
        var selectedContainers = ((RibbonGallery)Owner).SelectedContainers;
        for (var index = 0; index < selectedContainers.Count; index++)
        {
            var peer = UIElementAutomationPeer.FromElement(selectedContainers[index]);

            // A client sees the peer of the data item, which a container hands over to as its events source.
            if (peer?.EventsSource is { } eventsSource)
            {
                peer = eventsSource;
            }

            if (peer is not null)
            {
                selectedProviders.Add(ProviderFromPeer(peer));
            }
        }

        return [.. selectedProviders];
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonGallery";

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) && ((RibbonGallery)Owner).ToolTip is RibbonToolTip toolTip ? toolTip.Description : helpText;
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

    /// <summary>Gets the categories, and the filter as the first child when the gallery can be filtered.</summary>
    /// <returns>The children.</returns>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var owner = (RibbonGallery)Owner;
        var children = owner.IsGrouping ? [] : base.GetChildrenCore() ?? [];
        if (!owner.CanUserFilter)
        {
            return children;
        }

        // The filter is the filter pane when the user supplied one, otherwise the menu button.
        UIElement filterHost = owner.FilterPaneContent is not null || owner.FilterPaneContentTemplate is not null ? owner.FilterContentPane : owner.FilterMenuButton;
        if (filterHost is null)
        {
            return children;
        }

        children.Insert(0, RibbonHelper.CreatePeer(filterHost));
        return children;
    }

    /// <inheritdoc/>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) => new RibbonGalleryCategoryDataAutomationPeer(item, this);
}
