// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon gallery item data automation peer.</summary>
public class RibbonGalleryItemDataAutomationPeer : ItemAutomationPeer, IScrollItemProvider, ISelectionItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryItemDataAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="itemsControlAutomationPeer">The items control automation peer.</param>
    /// <param name="parentCategoryDataAutomationPeer">The parent category data automation peer.</param>
    public RibbonGalleryItemDataAutomationPeer(
        object owner,
        ItemsControlAutomationPeer itemsControlAutomationPeer,
        RibbonGalleryCategoryDataAutomationPeer parentCategoryDataAutomationPeer)
        : base(owner, itemsControlAutomationPeer)
    {
        ParentCategoryDataAutomationPeer = parentCategoryDataAutomationPeer;
    }

    /// <summary>Gets the parent category data automation peer.</summary>
    public RibbonGalleryCategoryDataAutomationPeer ParentCategoryDataAutomationPeer { get; }

    /// <summary>Gets the automation control type core.</summary>
    /// <returns>The automation control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.GetAutomationControlTypeCore is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonGalleryItem";

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.ScrollIntoView is not implemented by RPF yet.");

    /// <inheritdoc/>
    bool ISelectionItemProvider.IsSelected
    {
        get => throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.IsSelected is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    IRawElementProviderSimple ISelectionItemProvider.SelectionContainer
    {
        get => throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.SelectionContainer is not implemented by RPF yet.");
    }

    /// <inheritdoc/>
    void ISelectionItemProvider.AddToSelection() => throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.AddToSelection is not implemented by RPF yet.");

    /// <inheritdoc/>
    void ISelectionItemProvider.RemoveFromSelection() => throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.RemoveFromSelection is not implemented by RPF yet.");

    /// <inheritdoc/>
    void ISelectionItemProvider.Select() => throw new NotSupportedException("RibbonGalleryItemDataAutomationPeer.Select is not implemented by RPF yet.");
}
