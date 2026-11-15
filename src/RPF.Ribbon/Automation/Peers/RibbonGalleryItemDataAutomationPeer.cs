// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Automation/Peers/RibbonGalleryItemDataAutomationPeer.cs.
using System.Windows.Automation.Provider;
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Exposes the data item of a gallery item to UI Automation as a list item that can be scrolled into view and selected.</summary>
public class RibbonGalleryItemDataAutomationPeer : ItemAutomationPeer, IScrollItemProvider, ISelectionItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryItemDataAutomationPeer"/> class.</summary>
    /// <param name="owner">The data item.</param>
    /// <param name="itemsControlAutomationPeer">The peer of the category that holds the item.</param>
    /// <param name="parentCategoryDataAutomationPeer">The peer of the data item of the category.</param>
    public RibbonGalleryItemDataAutomationPeer(
        object owner,
        ItemsControlAutomationPeer itemsControlAutomationPeer,
        RibbonGalleryCategoryDataAutomationPeer parentCategoryDataAutomationPeer)
        : base(owner, itemsControlAutomationPeer)
    {
        ParentCategoryDataAutomationPeer = parentCategoryDataAutomationPeer;
    }

    /// <summary>Gets the peer of the data item of the category that holds the item.</summary>
    public RibbonGalleryCategoryDataAutomationPeer ParentCategoryDataAutomationPeer { get; }

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected => GetWrapper() is RibbonGalleryItem item ? item.IsSelected : throw new ElementNotAvailableException();

    /// <inheritdoc/>
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer =>
        ParentCategoryDataAutomationPeer?.GetParent() is RibbonGalleryAutomationPeer galleryPeer ? ProviderFromPeer(galleryPeer) : null;

    /// <inheritdoc/>
    public override object GetPattern(PatternInterface patternInterface) =>
        patternInterface is PatternInterface.ScrollItem or PatternInterface.SelectionItem ? this : null;

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => (GetWrapper() as RibbonGalleryItem)?.BringIntoView();

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection() => throw new InvalidOperationException();

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection()
    {
        if (GetWrapper() is not RibbonGalleryItem item)
        {
            throw new ElementNotAvailableException();
        }

        item.IsSelected = false;
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.Select()
    {
        if (GetWrapper() is not RibbonGalleryItem item)
        {
            throw new ElementNotAvailableException();
        }

        item.IsSelected = true;
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "RibbonGalleryItem";

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
}
