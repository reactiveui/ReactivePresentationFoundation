// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGalleryCategoryDataAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the data item of a category to UI Automation as a group that can be scrolled into view.</summary>
public class RibbonGalleryCategoryDataAutomationPeer : ItemAutomationPeer, IScrollItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryCategoryDataAutomationPeer"/> class.</summary>
    /// <param name="owner">The data item of the category.</param>
    /// <param name="itemsControlAutomationPeer">The peer of the gallery.</param>
    public RibbonGalleryCategoryDataAutomationPeer(object owner, ItemsControlAutomationPeer itemsControlAutomationPeer)
        : base(owner, itemsControlAutomationPeer)
    {
    }

    /// <summary>Gets the scroll item pattern for itself, and the other patterns from the peer of the category.</summary>
    /// <param name="patternInterface">The pattern.</param>
    /// <returns>The pattern; null when there is none.</returns>
    public override object GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ScrollItem)
        {
            return this;
        }

        return GetWrapperPeer() is RibbonGalleryCategoryAutomationPeer wrapperPeer ? wrapperPeer.GetPattern(patternInterface) : null;
    }

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => (GetWrapper() as RibbonGalleryCategory)?.BringIntoView();

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonGalleryCategory";

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;
}
