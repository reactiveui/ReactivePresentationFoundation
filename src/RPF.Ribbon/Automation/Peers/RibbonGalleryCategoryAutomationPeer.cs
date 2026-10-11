// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGalleryCategoryAutomationPeer.cs.
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes a <see cref="RibbonGalleryCategory"/> to UI Automation as a group of the items of the category.</summary>
public class RibbonGalleryCategoryAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryCategoryAutomationPeer"/> class.</summary>
    /// <param name="owner">The category.</param>
    public RibbonGalleryCategoryAutomationPeer(RibbonGalleryCategory owner)
        : base(owner)
    {
    }

    /// <summary>Gets the peers of the items, unless the items are grouped.</summary>
    /// <returns>The children; none when the items are grouped, where WPF returns null.</returns>
    protected override List<AutomationPeer> GetChildrenCore() => ((ItemsControl)Owner).IsGrouping ? [] : base.GetChildrenCore();

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonGalleryCategory";

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) =>
        new RibbonGalleryItemDataAutomationPeer(item, this, EventsSource as RibbonGalleryCategoryDataAutomationPeer);
}
